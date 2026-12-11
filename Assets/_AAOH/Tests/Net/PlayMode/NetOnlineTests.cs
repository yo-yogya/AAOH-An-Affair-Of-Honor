using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AAOH.AR;
using AAOH.AR.Targeting;
using AAOH.Core;
using AAOH.Data;
using AAOH.Net;
using AAOH.UI;
using NUnit.Framework;
using TMPro;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace AAOH.Tests.Net.PlayMode
{
    public sealed class NetOnlineTests
    {
        private sealed class FakeOnlineSessionHandle : IOnlineSessionHandle
        {
            public string Code { get; }
            public bool IsHost { get; }
            public int ReleaseCount { get; private set; }

            public event Action<string> SessionEndedExternally;

            public FakeOnlineSessionHandle(string code, bool isHost)
            {
                Code = code;
                IsHost = isHost;
            }

            public Task LeaveOrDeleteAsync()
            {
                ReleaseCount++;
                return Task.CompletedTask;
            }

            public void TriggerExternalEnd(string reason)
            {
                SessionEndedExternally?.Invoke(reason);
            }
        }

        private sealed class LoopbackOnlineSessionService : IOnlineSessionService
        {
            private readonly ushort _port;
            private readonly string _code;
            private readonly TaskCompletionSource<bool> _hostGate;
            private readonly bool _returnRealHandle;

            public FakeOnlineSessionHandle LastHostHandle { get; private set; }
            public FakeOnlineSessionHandle LastGuestHandle { get; private set; }
            public string LastJoinedNormalizedCode { get; private set; }

            public LoopbackOnlineSessionService(
                ushort port,
                string code = "AAOH55",
                TaskCompletionSource<bool> hostGate = null,
                bool returnRealHandle = true)
            {
                _port = port;
                _code = UnityOnlineSessionService.NormalizeJoinCode(code);
                _hostGate = hostGate;
                _returnRealHandle = returnRealHandle;
            }

            public async Task<IOnlineSessionHandle> CreateRelaySessionAsync(
                NetConnection connection,
                CancellationToken cancellationToken)
            {
                if (_hostGate != null)
                {
                    using (cancellationToken.Register(() => _hostGate.TrySetCanceled(cancellationToken)))
                    {
                        await _hostGate.Task;
                    }
                }
                else
                {
                    await Task.Yield();
                }

                cancellationToken.ThrowIfCancellationRequested();

                if (!_returnRealHandle)
                {
                    throw new SessionException("Simulated cloud outage.", SessionError.Unknown, null);
                }

                // Reuse NetConnection's LAN transport setup internally without changing IsOnlineTransport state externally
                // by starting transport via BeginRelayEndpoint? Keep NetworkManager directly via HostLan/JoinLan helper:
                Assert.IsTrue(StartDirectTransportWithoutClearingOnlineFlags(connection, asHost: true, "127.0.0.1", _port));

                LastHostHandle = new FakeOnlineSessionHandle(_code, isHost: true);
                return LastHostHandle;
            }

            public async Task<IOnlineSessionHandle> JoinRelaySessionAsync(
                NetConnection connection,
                string joinCode,
                CancellationToken cancellationToken)
            {
                await Task.Yield();
                cancellationToken.ThrowIfCancellationRequested();

                LastJoinedNormalizedCode = UnityOnlineSessionService.NormalizeJoinCode(joinCode);
                if (!UnityOnlineSessionService.AreJoinCodesEqual(LastJoinedNormalizedCode, _code))
                {
                    throw new SessionException("Join code mismatch.", SessionError.SessionNotFound, null);
                }

                Assert.IsTrue(StartDirectTransportWithoutClearingOnlineFlags(connection, asHost: false, "127.0.0.1", _port));

                LastGuestHandle = new FakeOnlineSessionHandle(_code, isHost: false);
                return LastGuestHandle;
            }

            private static bool StartDirectTransportWithoutClearingOnlineFlags(
                NetConnection conn,
                bool asHost,
                string ip,
                ushort port)
            {
                // Invoke private ShutdownNetworkManagerOnly / EnsureNetworkManager / _utp / StartHost/StartClient / RegisterNamedHandlers
                Type t = typeof(NetConnection);
                t.GetMethod("ShutdownNetworkManagerOnly", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(conn, null);
                t.GetMethod("EnsureNetworkManager", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(
                    conn, new object[] { asHost ? "AAOH_OnlineLoopHost" : "AAOH_OnlineLoopGuest" });

                var utp = t.GetField("_utp", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(conn)
                    as Unity.Netcode.Transports.UTP.UnityTransport;
                var nm = t.GetField("_nm", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(conn)
                    as Unity.Netcode.NetworkManager;
                Assert.IsNotNull(utp);
                Assert.IsNotNull(nm);

                if (asHost) utp.SetConnectionData("127.0.0.1", port, "0.0.0.0");
                else utp.SetConnectionData(ip, port);

                t.GetMethod("BindLifecycleCallbacks", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(conn, null);
                bool started = asHost ? nm.StartHost() : nm.StartClient();
                if (!started) return false;
                t.GetMethod("RegisterNamedHandlers", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(conn, null);
                return true;
            }
        }

        private sealed class PeerRig
        {
            public GameObject Root;
            public PreBattleSetupUI SetupUI;
            public BattleHUDController Hud;
            public SpellBarController SpellBar;
            public Button RematchButton;
            public Button PacingToggleButton;
            public BattleSessionController Session;
            public NetConnection Connection;
            public NetMatchAuthority Authority;
            public NetLobbyOverlay Overlay;
        }

        private static ushort _nextOnlinePort = 7831;
        private readonly List<UnityEngine.Object> _cleanup = new List<UnityEngine.Object>();
        private float _savedTimeScale = 1f;

        [SetUp]
        public void SetUp()
        {
            _savedTimeScale = Time.timeScale;
            Time.timeScale = 1f;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = _savedTimeScale;

            for (int i = 0; i < _cleanup.Count; i++)
            {
                if (_cleanup[i] is GameObject go && go != null)
                {
                    var auth = go.GetComponent<NetMatchAuthority>();
                    if (auth != null) auth.CancelLobby();

                    var conn = go.GetComponent<NetConnection>();
                    if (conn != null) conn.Disconnect("TearDown");
                }
            }

            for (int i = _cleanup.Count - 1; i >= 0; i--)
            {
                if (_cleanup[i] != null)
                {
                    UnityEngine.Object.Destroy(_cleanup[i]);
                }
            }
            _cleanup.Clear();
            GuildColorThemes.ClearCurrentOpponentGuild();
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            yield return null;
            yield return null;
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) _cleanup.Add(obj);
            return obj;
        }

        private static ushort NextPort() => _nextOnlinePort++;

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Field '{fieldName}' not found on {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static T LoadAsset<T>(string path) where T : UnityEngine.Object
        {
#if UNITY_EDITOR
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, $"Expected canonical asset at '{path}'.");
            return asset;
#else
            return null;
#endif
        }

        private static SpellSO FindHighestDamageSpellForSide(PeerRig rig)
        {
            CombatantState player = rig.Session.CombatManager.State.Player;
            SpellSO best = null;
            int bestDmg = -1;
            for (int i = 0; i < player.Loadout.Count; i++)
            {
                SpellSO sp = player.Loadout[i];
                if (sp != null && player.CanCastSpell(sp, CombatPacingMode.TurnBased, out _) && sp.BaseDamage > bestDmg)
                {
                    bestDmg = sp.BaseDamage;
                    best = sp;
                }
            }
            return best ?? player.FallbackSpell;
        }

        private PeerRig CreatePeerRig(
            string peerName,
            CombatConfigSO configOverride = null,
            bool attachOverlay = true)
        {
            CombatConfigSO config = configOverride != null
                ? configOverride
                : LoadAsset<CombatConfigSO>("Assets/_AAOH/DataAssets/Config/CombatConfig.asset");
            SpellDatabaseSO spellDb = LoadAsset<SpellDatabaseSO>("Assets/_AAOH/DataAssets/Spells/SpellDatabase.asset");
            CombatPathConfigSO pathConfig = LoadAsset<CombatPathConfigSO>("Assets/_AAOH/DataAssets/Paths/CombatPathConfig.asset");
            var guilds = new List<GuildSO>
            {
                LoadAsset<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_Aqua.asset"),
                LoadAsset<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_Gambit.asset"),
                LoadAsset<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_HolyTrinity.asset"),
                LoadAsset<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_Magma.asset"),
                LoadAsset<GuildSO>("Assets/_AAOH/DataAssets/Guilds/Guild_Plasma.asset")
            };
            var terrains = new List<TerrainSO>
            {
                LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_AncientBasin.asset"),
                LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_CelestialCourt.asset"),
                LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_FloodedTemple.asset"),
                LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_FrozenExpanse.asset"),
                LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_NullNexus.asset"),
                LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_Skyreach.asset"),
                LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_TempestSanctum.asset"),
                LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_UmbralHollow.asset"),
                LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_VerdantWilds.asset"),
                LoadAsset<TerrainSO>("Assets/_AAOH/DataAssets/Terrains/Terrain_VolcanicRuins.asset")
            };

            var rootGo = Track(new GameObject(peerName + "_OnlineRoot"));
            var canvasGo = new GameObject(peerName + "_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(rootGo.transform, false);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var setupGo = new GameObject("PreBattleSetupPanel", typeof(RectTransform), typeof(PreBattleSetupUI));
            setupGo.transform.SetParent(canvasGo.transform, false);
            var setupUi = setupGo.GetComponent<PreBattleSetupUI>();
            var setupGuildTxt = new GameObject("SetupGuildTxt", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            setupGuildTxt.transform.SetParent(setupGo.transform, false);
            var setupTerrainTxt = new GameObject("SetupTerrainTxt", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            setupTerrainTxt.transform.SetParent(setupGo.transform, false);
            SetPrivateField(setupUi, "combatConfig", config);
            SetPrivateField(setupUi, "spellDatabase", spellDb);
            SetPrivateField(setupUi, "pathConfig", pathConfig);
            SetPrivateField(setupUi, "guilds", guilds);
            SetPrivateField(setupUi, "terrains", terrains);
            SetPrivateField(setupUi, "guildNameText", setupGuildTxt);
            SetPrivateField(setupUi, "terrainNameText", setupTerrainTxt);

            var hudGo = new GameObject("BattleHUDPanel", typeof(RectTransform), typeof(BattleHUDController));
            hudGo.transform.SetParent(canvasGo.transform, false);
            var hud = hudGo.GetComponent<BattleHUDController>();

            var pHpSlider = new GameObject("PHp", typeof(RectTransform), typeof(Slider)).GetComponent<Slider>();
            var pEnSlider = new GameObject("PEn", typeof(RectTransform), typeof(Slider)).GetComponent<Slider>();
            var oHpSlider = new GameObject("OHp", typeof(RectTransform), typeof(Slider)).GetComponent<Slider>();
            var oEnSlider = new GameObject("OEn", typeof(RectTransform), typeof(Slider)).GetComponent<Slider>();
            var turnTxt = new GameObject("TurnTxt", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            var pacingBtnGo = new GameObject("PacingToggleBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            var pacingBtn = pacingBtnGo.GetComponent<Button>();
            var pacingBtnTxt = new GameObject("PacingTxt", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();

            pHpSlider.transform.SetParent(hudGo.transform, false);
            pEnSlider.transform.SetParent(hudGo.transform, false);
            oHpSlider.transform.SetParent(hudGo.transform, false);
            oEnSlider.transform.SetParent(hudGo.transform, false);
            turnTxt.transform.SetParent(hudGo.transform, false);
            pacingBtnGo.transform.SetParent(hudGo.transform, false);
            pacingBtnTxt.transform.SetParent(pacingBtnGo.transform, false);

            var slotPrefabGo = new GameObject("SpellSlotPrefab", typeof(RectTransform), typeof(LayoutElement), typeof(Image), typeof(CanvasGroup));
            slotPrefabGo.transform.SetParent(hudGo.transform, false);
            var radialOverlay = new GameObject("Radial", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            radialOverlay.transform.SetParent(slotPrefabGo.transform, false);
            var cdText = new GameObject("CdText", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            cdText.transform.SetParent(slotPrefabGo.transform, false);
            var spellTitle = new GameObject("NameText", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            spellTitle.transform.SetParent(slotPrefabGo.transform, false);
            var spellSlotPrefab = slotPrefabGo.AddComponent<SpellButtonUI>();
            SetPrivateField(spellSlotPrefab, "radialCooldownOverlay", radialOverlay);
            SetPrivateField(spellSlotPrefab, "cooldownCounterText", cdText);
            SetPrivateField(spellSlotPrefab, "spellNameText", spellTitle);
            SetPrivateField(spellSlotPrefab, "buttonCanvasGroup", slotPrefabGo.GetComponent<CanvasGroup>());
            slotPrefabGo.SetActive(false);

            var spellBarGo = new GameObject("SpellBar", typeof(RectTransform), typeof(SpellBarController));
            spellBarGo.transform.SetParent(hudGo.transform, false);
            var spellBar = spellBarGo.GetComponent<SpellBarController>();
            SetPrivateField(spellBar, "buttonContainer", spellBarGo.transform);
            SetPrivateField(spellBar, "spellButtonPrefab", spellSlotPrefab);

            var modalGo = new GameObject("ResultModal", typeof(RectTransform));
            modalGo.transform.SetParent(hudGo.transform, false);
            modalGo.SetActive(false);
            var modalTitle = new GameObject("ModalTitle", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            modalTitle.transform.SetParent(modalGo.transform, false);
            var rematchBtnGo = new GameObject("RematchBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            rematchBtnGo.transform.SetParent(modalGo.transform, false);
            var rematchBtn = rematchBtnGo.GetComponent<Button>();
            var modal = modalGo.AddComponent<BattleResultModalUI>();
            SetPrivateField(modal, "titleText", modalTitle);
            SetPrivateField(modal, "rematchButton", rematchBtn);
            modalGo.SetActive(true);

            SetPrivateField(hud, "playerHealthBar", pHpSlider);
            SetPrivateField(hud, "playerEnergyBar", pEnSlider);
            SetPrivateField(hud, "opponentHealthBar", oHpSlider);
            SetPrivateField(hud, "opponentEnergyBar", oEnSlider);
            SetPrivateField(hud, "turnBannerText", turnTxt);
            SetPrivateField(hud, "pacingToggleButton", pacingBtn);
            SetPrivateField(hud, "pacingToggleText", pacingBtnTxt);
            SetPrivateField(hud, "spellBar", spellBar);
            SetPrivateField(hud, "resultModal", modal);

            var coordGo = new GameObject(peerName + "_Session");
            coordGo.SetActive(false);
            coordGo.transform.SetParent(rootGo.transform, false);
            var session = coordGo.AddComponent<BattleSessionController>();
            SetPrivateField(session, "setupUI", setupUi);
            SetPrivateField(session, "battleHud", hud);
            coordGo.SetActive(true);

            var netGo = Track(new GameObject(peerName + "_Net", typeof(NetConnection), typeof(NetMatchAuthority)));
            var conn = netGo.GetComponent<NetConnection>();
            var auth = netGo.GetComponent<NetMatchAuthority>();
            NetLobbyOverlay overlay = null;
            if (attachOverlay)
            {
                overlay = netGo.AddComponent<NetLobbyOverlay>();
                overlay.Initialize(session, setupUi, conn, auth);
            }
            auth.Initialize(session, setupUi, hud, conn, overlay);

            return new PeerRig
            {
                Root = rootGo,
                SetupUI = setupUi,
                Hud = hud,
                SpellBar = spellBar,
                RematchButton = rematchBtn,
                PacingToggleButton = pacingBtn,
                Session = session,
                Connection = conn,
                Authority = auth,
                Overlay = overlay
            };
        }

        [UnityTest]
        public IEnumerator OnlineLobbyOverlay_DisplaysOnlineControlsAndJoinCodeFlows_AndHandlesEmptyCode()
        {
            PeerRig host = CreatePeerRig("OverlayHost", attachOverlay: true);
            yield return null;

            host.Overlay.OpenLobby();
            yield return null;

            Button hostOnlineBtn = GameObject.Find("HostOnlineBtn")?.GetComponent<Button>();
            Button joinOnlineBtn = GameObject.Find("JoinOnlineBtn")?.GetComponent<Button>();
            Button copyBtn = GameObject.Find("CopyJoinCodeBtn")?.GetComponent<Button>();
            TMP_InputField hostedCodeDisplay = GameObject.Find("HostedJoinCodeDisplay")?.GetComponent<TMP_InputField>();
            TMP_InputField joinCodeInput = GameObject.Find("JoinCodeInput")?.GetComponent<TMP_InputField>();
            Button hostLanBtn = GameObject.Find("HostLanBtn")?.GetComponent<Button>();

            Assert.IsNotNull(hostOnlineBtn);
            Assert.IsNotNull(joinOnlineBtn);
            Assert.IsNotNull(copyBtn);
            Assert.IsNotNull(hostedCodeDisplay);
            Assert.IsNotNull(joinCodeInput);
            Assert.IsNotNull(hostLanBtn);
            Assert.IsFalse(copyBtn.interactable, "Copy button must be disabled until a session code exists.");

            // Empty join code rejected before network
            joinCodeInput.text = "   ";
            joinOnlineBtn.onClick.Invoke();
            yield return null;
            Assert.IsFalse(host.Authority.IsOnlineSessionOpen);
            Assert.IsNotEmpty(host.Authority.LastErrorMessage);

            // Hosting online locks buttons while in-flight, surfaces join code & enables Copy button
            var gate = new TaskCompletionSource<bool>();
            var service = new LoopbackOnlineSessionService(NextPort(), "K9P4MX", hostGate: gate);
            host.Connection.SetOnlineSessionService(service);

            hostOnlineBtn.onClick.Invoke();
            yield return null;
            Assert.IsTrue(host.Authority.IsOnlineOperationInFlight);
            Assert.IsFalse(hostOnlineBtn.interactable);
            Assert.IsFalse(hostLanBtn.interactable);

            gate.TrySetResult(true);
            float dl = Time.realtimeSinceStartup + 3f;
            while (host.Authority.IsOnlineOperationInFlight && Time.realtimeSinceStartup < dl)
            {
                yield return null;
            }

            Assert.IsFalse(host.Authority.IsOnlineOperationInFlight);
            Assert.IsTrue(hostOnlineBtn.interactable);
            Assert.AreEqual("K9P4MX", host.Authority.CurrentJoinCode);
            Assert.AreEqual("K9P4MX", hostedCodeDisplay.text);
            Assert.IsTrue(copyBtn.interactable);

            copyBtn.onClick.Invoke();
            Assert.AreEqual("K9P4MX", GUIUtility.systemCopyBuffer);
        }

        [UnityTest]
        public IEnumerator OnlineLoopback_JoinCodeMatch_Rematch_Leave_AndOfflineAiWorkAfterward()
        {
            CombatConfigSO highPowerCfg = Track(UnityEngine.Object.Instantiate(
                LoadAsset<CombatConfigSO>("Assets/_AAOH/DataAssets/Config/CombatConfig.asset")));
            SetPrivateField(highPowerCfg, "baseAttackPower", 1200);

            ushort port = NextPort();
            var sharedBackend = new LoopbackOnlineSessionService(port, "AAOH77");

            PeerRig host = CreatePeerRig("OnlineHost", configOverride: highPowerCfg);
            PeerRig guest = CreatePeerRig("OnlineGuest", configOverride: highPowerCfg);
            yield return null;

            host.Connection.SetOnlineSessionService(sharedBackend);
            guest.Connection.SetOnlineSessionService(sharedBackend);

            host.SetupUI.CycleGuild(3); // Magma
            guest.SetupUI.CycleGuild(4); // Plasma

            Task<bool> hostTask = host.Authority.HostOnlineAsync();
            float waitHost = Time.realtimeSinceStartup + 4f;
            while (!hostTask.IsCompleted && Time.realtimeSinceStartup < waitHost)
            {
                yield return null;
            }
            Assert.IsTrue(hostTask.IsCompleted && hostTask.Result, "HostOnlineAsync should succeed cleanly.");
            Assert.AreEqual("AAOH77", host.Authority.CurrentJoinCode);

            // Guest joins with lowercase + padded join code -> normalizes cleanly
            Task<bool> guestTask = guest.Authority.JoinOnlineAsync("  aaoh77 ");
            float waitMatch = Time.realtimeSinceStartup + 5f;
            while ((!host.Authority.IsOnlineActive || !guest.Authority.IsOnlineActive) &&
                   Time.realtimeSinceStartup < waitMatch)
            {
                yield return null;
            }
            Assert.IsTrue(guestTask.IsCompleted && guestTask.Result);
            Assert.AreEqual("AAOH77", sharedBackend.LastJoinedNormalizedCode);
            Assert.IsTrue(host.Authority.IsOnlineActive);
            Assert.IsTrue(guest.Authority.IsOnlineActive);
            Assert.IsFalse(host.PacingToggleButton.interactable);
            Assert.IsFalse(guest.PacingToggleButton.interactable);

            // Play Match 1 to completion
            int match1Id = host.Authority.CurrentMatchId;
            bool match1HostFirst = host.Session.CombatManager.State.ActiveCombatantId == CombatantId.Player;
            float endDeadline = Time.realtimeSinceStartup + 6f;
            while ((host.Session.CombatManager.IsMatchActive || guest.Session.CombatManager.IsMatchActive) &&
                   Time.realtimeSinceStartup < endDeadline)
            {
                if (host.Session.CombatManager.IsMatchActive &&
                    host.Session.CombatManager.State.ActiveCombatantId == CombatantId.Player &&
                    host.Authority.IsGateOpen())
                {
                    host.Authority.SubmitLocalCast(FindHighestDamageSpellForSide(host));
                }
                else if (guest.Session.CombatManager.IsMatchActive &&
                         guest.Session.CombatManager.State.ActiveCombatantId == CombatantId.Player &&
                         guest.Authority.IsGateOpen())
                {
                    guest.Authority.SubmitLocalCast(FindHighestDamageSpellForSide(guest));
                }
                yield return null;
            }
            Assert.IsFalse(host.Session.CombatManager.IsMatchActive);
            Assert.IsFalse(guest.Session.CombatManager.IsMatchActive);

            // Mutual Rematch swaps starter
            guest.RematchButton.onClick.Invoke();
            host.RematchButton.onClick.Invoke();
            float rematchDeadline = Time.realtimeSinceStartup + 5f;
            while ((host.Authority.CurrentMatchId == match1Id || guest.Authority.CurrentMatchId == match1Id) &&
                   Time.realtimeSinceStartup < rematchDeadline)
            {
                yield return null;
            }
            Assert.Greater(host.Authority.CurrentMatchId, match1Id);
            Assert.AreNotEqual(match1HostFirst, host.Session.CombatManager.State.ActiveCombatantId == CombatantId.Player);

            // Leave online match -> releases both session handles & restores offline Play vs AI
            host.Authority.LeaveMatch();
            float leaveDeadline = Time.realtimeSinceStartup + 4f;
            while ((host.Authority.IsOnlineSessionOpen ||
                    guest.Authority.IsOnlineSessionOpen ||
                    host.Connection.IsListening ||
                    guest.Connection.IsListening) &&
                   Time.realtimeSinceStartup < leaveDeadline)
            {
                yield return null;
            }
            yield return null;

            Assert.IsFalse(host.Authority.IsOnlineSessionOpen);
            Assert.IsFalse(guest.Authority.IsOnlineSessionOpen);
            Assert.AreEqual(1, sharedBackend.LastHostHandle.ReleaseCount);
            Assert.AreEqual(1, sharedBackend.LastGuestHandle.ReleaseCount);
            Assert.IsTrue(host.PacingToggleButton.interactable);

            // Offline Play vs AI works immediately afterward
            host.SetupUI.ConfirmAndStartBattle();
            yield return null;
            Assert.IsNull(host.Session.MatchAuthority);
            Assert.IsTrue(host.Session.CombatManager.IsMatchActive);
            Assert.IsTrue(host.Session.SubmitPlayerSpellCast(FindHighestDamageSpellForSide(host)));
        }

        [UnityTest]
        public IEnumerator OnlineLoopback_CancelInFlightAndExternalSessionDelete_CleanUpWithoutStall()
        {
            PeerRig host = CreatePeerRig("CancelHost");
            yield return null;

            // 1. Cancel while CreateRelaySessionAsync is still pending
            var pendingGate = new TaskCompletionSource<bool>();
            var pendingService = new LoopbackOnlineSessionService(NextPort(), "CANC01", hostGate: pendingGate);
            host.Connection.SetOnlineSessionService(pendingService);

            Task<bool> hostTask = host.Authority.HostOnlineAsync();
            yield return null;
            Assert.IsTrue(host.Authority.IsOnlineOperationInFlight);

            host.Authority.CancelLobby();
            float dl = Time.realtimeSinceStartup + 3f;
            while (!hostTask.IsCompleted && Time.realtimeSinceStartup < dl)
            {
                yield return null;
            }
            Assert.IsTrue(hostTask.IsCompleted);
            Assert.IsFalse(hostTask.Result);
            Assert.IsFalse(host.Authority.IsOnlineSessionOpen);
            Assert.IsEmpty(host.Authority.LastErrorMessage);

            // 2. External session deletion (e.g. cloud session closed) aborts active online match cleanly
            var activeService = new LoopbackOnlineSessionService(NextPort(), "EXT999");
            host.Connection.SetOnlineSessionService(activeService);
            Task<bool> activeTask = host.Authority.HostOnlineAsync();
            float dl2 = Time.realtimeSinceStartup + 3f;
            while (!activeTask.IsCompleted && Time.realtimeSinceStartup < dl2)
            {
                yield return null;
            }
            Assert.IsTrue(activeTask.Result);

            activeService.LastHostHandle.TriggerExternalEnd("Online session closed.");
            yield return null;

            Assert.IsFalse(host.Authority.IsOnlineSessionOpen);
            Assert.AreEqual("Online session closed.", host.Authority.LastErrorMessage);
        }

        [UnityTest]
        public IEnumerator UnityOnlineSessionService_FormatsErrorsAndFailsSafelyWithoutBreakingLanOrAi()
        {
            Assert.AreEqual("ABC123", UnityOnlineSessionService.NormalizeJoinCode("  abc123 "));
            Assert.IsNotEmpty(UnityOnlineSessionService.FormatErrorMessage(
                new SessionException("missing", SessionError.SessionNotFound, null)));
            Assert.IsNotEmpty(UnityOnlineSessionService.FormatErrorMessage(
                new SessionException("qos", SessionError.QoSMeasurementFailed, null)));
            Assert.IsNotEmpty(UnityOnlineSessionService.FormatErrorMessage(
                new ServicesInitializationException("offline")));

            PeerRig peer = CreatePeerRig("RealServicePeer");
            yield return null;
            peer.SetupUI.CycleGuild(3);

            // Run real UnityOnlineSessionService path (never edits ProjectSettings):
            // Either cloud + Relay succeeds (we cleanly cancel & delete it) OR fails cleanly with a readable error.
            Task<bool> onlineTask = peer.Authority.HostOnlineAsync();
            float dl = Time.realtimeSinceStartup + 12f;
            while (!onlineTask.IsCompleted && Time.realtimeSinceStartup < dl)
            {
                yield return null;
            }

            if (onlineTask.IsCompleted && onlineTask.Result)
            {
                peer.Authority.CancelLobby();
                yield return null;
            }
            else if (onlineTask.IsCompleted)
            {
                Assert.IsFalse(peer.Authority.IsOnlineSessionOpen);
                Assert.IsNotEmpty(peer.Authority.LastErrorMessage);
            }
            else
            {
                peer.Authority.CancelLobby();
                yield return null;
            }

            // LAN hosting must still work cleanly afterward
            Assert.IsTrue(peer.Authority.HostLan(NextPort()));
            yield return null;
            peer.Authority.CancelLobby();
            yield return null;

            // Offline Play vs AI must still work cleanly afterward
            peer.SetupUI.ConfirmAndStartBattle();
            yield return null;
            Assert.IsNull(peer.Session.MatchAuthority);
            Assert.IsTrue(peer.Session.CombatManager.IsMatchActive);
        }

        [UnityTest]
        public IEnumerator OnlineLobbyInputsAndActiveMatchRematchGuard_BehaveSafely()
        {
            PeerRig host = CreatePeerRig("InputGuardHost", attachOverlay: true);
            PeerRig guest = CreatePeerRig("InputGuardGuest", attachOverlay: false);
            yield return null;

            // Verify TMP_InputFields have valid viewport, textComponent, placeholder, targetGraphic, and fontAsset
            host.Overlay.OpenLobby();
            yield return null;

            string[] inputNames = { "HostedJoinCodeDisplay", "JoinCodeInput", "IpInput", "PortInput" };
            for (int i = 0; i < inputNames.Length; i++)
            {
                GameObject inputGo = GameObject.Find(inputNames[i]);
                Assert.IsNotNull(inputGo, $"Expected TMP_InputField GameObject '{inputNames[i]}'.");
                TMP_InputField field = inputGo.GetComponent<TMP_InputField>();
                Assert.IsNotNull(field, $"Missing TMP_InputField on '{inputNames[i]}'.");
                Assert.IsNotNull(field.targetGraphic, $"Missing targetGraphic on '{inputNames[i]}'.");
                Assert.IsNotNull(field.textViewport, $"Missing textViewport on '{inputNames[i]}'.");
                Assert.IsNotNull(field.textComponent, $"Missing textComponent on '{inputNames[i]}'.");
                Assert.IsNotNull(field.placeholder, $"Missing placeholder on '{inputNames[i]}'.");
                if (TMP_Settings.defaultFontAsset != null)
                {
                    Assert.IsNotNull(field.fontAsset, $"Missing fontAsset on '{inputNames[i]}'.");
                }
            }

            Button closeBtn = GameObject.Find("LobbyCloseBtn")?.GetComponent<Button>();
            Assert.IsNotNull(closeBtn);
            closeBtn.onClick.Invoke();
            yield return null;

            // Start an active 1v1 online match via LoopbackOnlineSessionService
            var sharedBackend = new LoopbackOnlineSessionService(NextPort(), "GUARD1");
            host.Connection.SetOnlineSessionService(sharedBackend);
            guest.Connection.SetOnlineSessionService(sharedBackend);
            host.SetupUI.CycleGuild(3);
            guest.SetupUI.CycleGuild(4);

            Task<bool> hostTask = host.Authority.HostOnlineAsync();
            float dlHost = Time.realtimeSinceStartup + 4f;
            while (!hostTask.IsCompleted && Time.realtimeSinceStartup < dlHost)
            {
                yield return null;
            }
            Assert.IsTrue(hostTask.IsCompleted && hostTask.Result);

            Task<bool> guestTask = guest.Authority.JoinOnlineAsync("GUARD1");
            float dlMatch = Time.realtimeSinceStartup + 5f;
            while ((!host.Authority.IsOnlineActive || !guest.Authority.IsOnlineActive) &&
                   Time.realtimeSinceStartup < dlMatch)
            {
                yield return null;
            }
            Assert.IsTrue(guestTask.IsCompleted && guestTask.Result);
            Assert.IsTrue(host.Session.CombatManager.IsMatchActive);
            Assert.IsTrue(guest.Session.CombatManager.IsMatchActive);

            // Calling RestartLastMatch mid-duel must NOT request rematch or show "Waiting for opponent..."
            host.Session.RestartLastMatch();
            yield return null;
            yield return null;
            Assert.IsFalse(host.Authority.LocalRematchRequested);
            Assert.IsFalse(guest.Authority.RemoteRematchRequested);
            Assert.IsNull(GameObject.Find("NetRematchWaitingPanel"));
            Assert.IsTrue(host.Session.CombatManager.IsMatchActive);

            // Calling ReturnToSetup mid-duel must leave cleanly and restore setup/AI
            host.Session.ReturnToSetup();
            float dlLeave = Time.realtimeSinceStartup + 4f;
            while ((host.Authority.IsOnlineSessionOpen ||
                    guest.Authority.IsOnlineSessionOpen ||
                    host.Connection.IsListening ||
                    guest.Connection.IsListening) &&
                   Time.realtimeSinceStartup < dlLeave)
            {
                yield return null;
            }
            Assert.IsFalse(host.Authority.IsOnlineActive);
            Assert.IsFalse(guest.Authority.IsOnlineActive);
            Assert.IsNull(host.Session.MatchAuthority);
            Assert.IsNull(guest.Session.MatchAuthority);
        }

        [UnityTest]
        public IEnumerator TempOpponentWizard_AppliesSyncedGuildColorThemeAndSafeDefault_WithoutAlteringPlayer()
        {
            // 1. Verify central guild -> color theme mapping covers all 5 guilds and safe default fallback
            var seenPrimary = new HashSet<Color>();
            foreach (GuildType gt in (GuildType[])Enum.GetValues(typeof(GuildType)))
            {
                Assert.IsTrue(GuildColorThemes.IsDefinedGuildType(gt));
                GuildColorTheme theme = GuildColorThemes.GetTheme(gt);
                Assert.IsTrue(seenPrimary.Add(theme.PrimaryColor), $"Expected distinct primary color for {gt}.");
                Assert.AreNotEqual(Color.clear, theme.SecondaryColor);
                Assert.AreNotEqual(Color.clear, theme.AccentColor);
            }

            Assert.AreEqual(GuildColorThemes.DefaultTheme, GuildColorThemes.GetTheme((GuildSO)null));
            Assert.AreEqual(GuildColorThemes.DefaultTheme, GuildColorThemes.GetTheme((GuildType)999));
            Assert.AreEqual(GuildColorThemes.DefaultTheme, GuildColorThemes.GetThemeOrDefault("UNKNOWN_GUILD"));

            // 2. Build player and opponent anchor rigs matching scene structure (PlayerArcaneRune must stay unchanged)
            GameObject stageRoot = Track(new GameObject("WizardThemeStage"));
            GameObject playerAnchor = new GameObject("PlayerAnchor");
            playerAnchor.transform.SetParent(stageRoot.transform, false);
            GameObject playerRune = GameObject.CreatePrimitive(PrimitiveType.Quad);
            playerRune.name = "PlayerArcaneRune";
            playerRune.transform.SetParent(playerAnchor.transform, false);
            var playerRuneRenderer = playerRune.GetComponent<Renderer>();
            Color originalPlayerColor = new Color(0.36f, 0.68f, 0.92f, 0.52f);
            var playerMpb = new MaterialPropertyBlock();
            playerMpb.SetColor("_BaseColor", originalPlayerColor);
            playerMpb.SetColor("_Color", originalPlayerColor);
            playerRuneRenderer.SetPropertyBlock(playerMpb);

            GameObject opponentAnchor = new GameObject("OpponentAnchor");
            opponentAnchor.transform.SetParent(stageRoot.transform, false);
            GameObject opponentRune = GameObject.CreatePrimitive(PrimitiveType.Quad);
            opponentRune.name = "OpponentArcaneRune";
            opponentRune.transform.SetParent(opponentAnchor.transform, false);
            var opponentRuneRenderer = opponentRune.GetComponent<Renderer>();

            GameObject hitboxPrefab = LoadAsset<GameObject>("Assets/_AAOH/Prefabs/OpponentHitbox_StandIn.prefab");
            GameObject earlyWizardGo = Track(UnityEngine.Object.Instantiate(hitboxPrefab, opponentAnchor.transform));
            var earlyStandIn = earlyWizardGo.GetComponent<SpriteOpponentStandInSource>();
            Assert.IsNotNull(earlyStandIn);
            yield return null;

            // Starts un-tinted with DefaultTheme before any opponent guild arrives
            Assert.AreEqual(GuildColorThemes.DefaultTheme.PrimaryColor, earlyStandIn.SpriteRenderer.color);

            // 3. Sync Host (Magma) vs Guest (Aqua) over network: local scene applies opponent guild (Aqua on Host -> then Guest's enemy Magma)
            var sharedBackend = new LoopbackOnlineSessionService(NextPort(), "THM101");
            PeerRig host = CreatePeerRig("ThemeHost", attachOverlay: false);
            PeerRig guest = CreatePeerRig("ThemeGuest", attachOverlay: false);
            yield return null;

            host.Connection.SetOnlineSessionService(sharedBackend);
            guest.Connection.SetOnlineSessionService(sharedBackend);
            host.SetupUI.CycleGuild(3); // Magma
            // Guest picks Aqua (index 0 by default)

            Task<bool> hostTask = host.Authority.HostOnlineAsync();
            float dlHost = Time.realtimeSinceStartup + 4f;
            while (!hostTask.IsCompleted && Time.realtimeSinceStartup < dlHost)
            {
                yield return null;
            }
            Assert.IsTrue(hostTask.IsCompleted && hostTask.Result);

            Task<bool> guestTask = guest.Authority.JoinOnlineAsync("THM101");
            float dlMatch = Time.realtimeSinceStartup + 5f;
            while ((!host.Authority.IsOnlineActive || !guest.Authority.IsOnlineActive) &&
                   Time.realtimeSinceStartup < dlMatch)
            {
                yield return null;
            }
            Assert.IsTrue(guestTask.IsCompleted && guestTask.Result);
            Assert.AreEqual(GuildType.Aqua, host.Authority.SyncedOpponentGuild);
            Assert.AreEqual(GuildType.Magma, guest.Authority.SyncedOpponentGuild);

            // Explicitly verify Host's enemy stand-in receives Aqua (Guest's synced guild) cleanly on arrival,
            // keeping the wizard sprite itself untinted (Color.white) while theming rune + aura.
            earlyStandIn.ApplyGuildTheme(host.Authority.SyncedOpponentGuild);
            GuildColorTheme aquaTheme = GuildColorThemes.GetTheme(GuildType.Aqua);
            Assert.AreEqual(GuildType.Aqua, earlyStandIn.AppliedGuildType);
            Assert.AreEqual(aquaTheme, earlyStandIn.ActiveGuildTheme);
            Assert.AreEqual(Color.white, earlyStandIn.SpriteRenderer.color);
            Assert.IsNotNull(earlyStandIn.GuildAccentAuraRenderer);
            Assert.IsTrue(earlyStandIn.GuildAccentAuraRenderer.enabled);
            Assert.AreEqual(aquaTheme.AccentColor.r, earlyStandIn.GuildAccentAuraRenderer.color.r, 0.01f);
            Assert.AreEqual(aquaTheme.AccentColor.g, earlyStandIn.GuildAccentAuraRenderer.color.g, 0.01f);
            Assert.AreEqual(aquaTheme.AccentColor.b, earlyStandIn.GuildAccentAuraRenderer.color.b, 0.01f);

            var oppMpbRead = new MaterialPropertyBlock();
            opponentRuneRenderer.GetPropertyBlock(oppMpbRead);
            Color appliedRuneColor = oppMpbRead.GetColor("_BaseColor");
            Assert.AreEqual(aquaTheme.SecondaryColor.r, appliedRuneColor.r, 0.01f);
            Assert.AreEqual(aquaTheme.SecondaryColor.g, appliedRuneColor.g, 0.01f);
            Assert.AreEqual(aquaTheme.SecondaryColor.b, appliedRuneColor.b, 0.01f);

            // Spawn-after-data: instantiate a fresh TempOpponentWizard AFTER synced guild arrived (currently Magma from guest's BeginOnlineMatch)
            GameObject lateWizardGo = Track(UnityEngine.Object.Instantiate(hitboxPrefab, opponentAnchor.transform));
            var lateStandIn = lateWizardGo.GetComponent<SpriteOpponentStandInSource>();
            yield return null;

            GuildColorTheme expectedCurrentTheme = GuildColorThemes.CurrentOpponentTheme;
            Assert.AreEqual(GuildColorThemes.CurrentOpponentGuild, lateStandIn.AppliedGuildType);
            Assert.AreEqual(expectedCurrentTheme, lateStandIn.ActiveGuildTheme);
            Assert.AreEqual(Color.white, lateStandIn.SpriteRenderer.color);

            // Missing / unknown guild falls back safely without throwing or breaking wizard visuals
            lateStandIn.ApplyGuildTheme((GuildType)999);
            Assert.AreEqual(Color.white, lateStandIn.SpriteRenderer.color);
            lateStandIn.ApplyGuildTheme((GuildSO)null);
            Assert.AreEqual(Color.white, lateStandIn.SpriteRenderer.color);

            // Player arcane visual must remain completely untouched
            var playerMpbRead = new MaterialPropertyBlock();
            playerRuneRenderer.GetPropertyBlock(playerMpbRead);
            Assert.AreEqual(originalPlayerColor, playerMpbRead.GetColor("_BaseColor"));
        }

        [UnityTest]
        public IEnumerator JoinCodeInput_AutoCapitalisesTypingPasteCaretAndCaseInsensitiveLookup()
        {
            var lowerHostedBackend = new LoopbackOnlineSessionService(NextPort(), "ab9x2z");
            PeerRig host = CreatePeerRig("CaseHost", attachOverlay: true);
            PeerRig guest = CreatePeerRig("CaseGuest", attachOverlay: true);
            yield return null;

            host.Connection.SetOnlineSessionService(lowerHostedBackend);
            guest.Connection.SetOnlineSessionService(lowerHostedBackend);

            Task<bool> hostTask = host.Authority.HostOnlineAsync();
            float dlHost = Time.realtimeSinceStartup + 4f;
            while (!hostTask.IsCompleted && Time.realtimeSinceStartup < dlHost)
            {
                yield return null;
            }
            Assert.IsTrue(hostTask.IsCompleted && hostTask.Result);
            Assert.AreEqual("AB9X2Z", host.Authority.CurrentJoinCode, "Created room code should be normalized to uppercase.");

            guest.Overlay.OpenLobby();
            yield return null;

            TMP_InputField joinCodeInput = GameObject.Find("JoinCodeInput")?.GetComponent<TMP_InputField>();
            Button joinOnlineBtn = GameObject.Find("JoinOnlineBtn")?.GetComponent<Button>();
            Assert.IsNotNull(joinCodeInput);
            Assert.IsNotNull(joinOnlineBtn);
            Assert.AreEqual(16, joinCodeInput.characterLimit, "Code length limit must remain unchanged.");
            Assert.AreEqual(TMP_InputField.CharacterValidation.None, joinCodeInput.characterValidation, "Allowed characters must remain unchanged.");
            Assert.IsNotNull(joinCodeInput.onValidateInput);

            // Per-character validator converts typed/pasted letters to uppercase without restricting digits or punctuation
            Assert.AreEqual('X', joinCodeInput.onValidateInput("ab", 1, 'x'));
            Assert.AreEqual('9', joinCodeInput.onValidateInput("AB", 2, '9'));
            Assert.AreEqual('-', joinCodeInput.onValidateInput("AB", 2, '-'));

            // Simulated lowercase input / paste with mid-string caret preserves caret position instead of jumping to end
            joinCodeInput.SetTextWithoutNotify("ABEF");
            joinCodeInput.stringPosition = 2;
            joinCodeInput.text = "ABcdEF";
            Assert.AreEqual("ABCDEF", joinCodeInput.text);
            Assert.AreEqual(2, joinCodeInput.stringPosition, "Caret must stay at index 2 instead of jumping to the end.");

            // Submitting lowercase code normalizes the field and connects via case-insensitive room lookup
            joinCodeInput.text = "  ab9x2z ";
            Assert.AreEqual("  AB9X2Z ", joinCodeInput.text);
            joinOnlineBtn.onClick.Invoke();

            float dlJoin = Time.realtimeSinceStartup + 5f;
            while ((!host.Authority.IsOnlineActive || !guest.Authority.IsOnlineActive) &&
                   Time.realtimeSinceStartup < dlJoin)
            {
                yield return null;
            }

            Assert.AreEqual("AB9X2Z", joinCodeInput.text);
            Assert.AreEqual("AB9X2Z", lowerHostedBackend.LastJoinedNormalizedCode);
            Assert.IsTrue(host.Authority.IsOnlineActive);
            Assert.IsTrue(guest.Authority.IsOnlineActive);
            Assert.IsTrue(UnityOnlineSessionService.AreJoinCodesEqual("ab9x2z", "AB9X2Z"));
        }
    }
}
