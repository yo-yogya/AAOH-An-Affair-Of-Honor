using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using AAOH.Core;
using AAOH.Data;
using AAOH.Net;
using AAOH.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace AAOH.Tests.Net.PlayMode
{
    public sealed class NetLanLoopbackTests
    {
        private sealed class PeerRig
        {
            public GameObject Root;
            public Canvas Canvas;
            public PreBattleSetupUI SetupUI;
            public BattleHUDController Hud;
            public SpellBarController SpellBar;
            public BattleResultModalUI ResultModal;
            public Button RematchButton;
            public Button PacingToggleButton;
            public BattleSessionController Session;
            public BattleTurnSequenceDirector Director;
            public BattleLogPanelUI LogPanel;
            public NetConnection Connection;
            public NetMatchAuthority Authority;
            public NetLobbyOverlay Overlay;
        }

        private static ushort _nextPort = 7791;

        private readonly List<Object> _cleanup = new List<Object>();
        private float _savedTimeScale = 1f;
        private string _sceneToUnloadName;

        [SetUp]
        public void SetUp()
        {
            _savedTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            _sceneToUnloadName = null;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = _savedTimeScale;

            for (int i = 0; i < _cleanup.Count; i++)
            {
                if (_cleanup[i] is GameObject go && go != null)
                {
                    var directors = go.GetComponentsInChildren<BattleTurnSequenceDirector>(true);
                    for (int d = 0; d < directors.Length; d++)
                    {
                        if (directors[d] != null)
                        {
                            directors[d].UnbindCombatManager();
                        }
                    }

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
                    Object.Destroy(_cleanup[i]);
                }
            }
            _cleanup.Clear();
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            if (!string.IsNullOrEmpty(_sceneToUnloadName))
            {
                Scene loaded = SceneManager.GetSceneByName(_sceneToUnloadName);
                if (loaded.IsValid() && loaded.isLoaded)
                {
                    Scene fresh = SceneManager.CreateScene("AAOH_NetTestReset_" + System.Guid.NewGuid().ToString("N"));
                    SceneManager.SetActiveScene(fresh);
                    AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(loaded);
                    while (unloadOp != null && !unloadOp.isDone)
                    {
                        yield return null;
                    }
                }
                _sceneToUnloadName = null;
            }

            // Let NGO sockets and DontDestroyOnLoad NetworkManager shutdown complete cleanly.
            yield return null;
            yield return null;
        }

        private T Track<T>(T obj) where T : Object
        {
            if (obj != null) _cleanup.Add(obj);
            return obj;
        }

        private static ushort NextPort() => _nextPort++;

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Field '{fieldName}' not found on {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static T LoadAsset<T>(string path) where T : Object
        {
#if UNITY_EDITOR
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, $"Expected canonical asset at '{path}'.");
            return asset;
#else
            return null;
#endif
        }

        private static SpellButtonUI FindFirstCastableSlot(PeerRig rig)
        {
            for (int i = 0; i < rig.SpellBar.Slots.Count; i++)
            {
                SpellButtonUI slot = rig.SpellBar.Slots[i];
                if (slot != null &&
                    slot.gameObject.activeSelf &&
                    slot.BoundSpell != null &&
                    rig.Session.CombatManager != null &&
                    rig.Session.CombatManager.State.Player.CanCastSpell(slot.BoundSpell, CombatPacingMode.TurnBased, out _))
                {
                    return slot;
                }
            }
            return null;
        }

        private static SpellSO FindCastableSpellForSide(PeerRig rig)
        {
            CombatManager cm = rig.Session.CombatManager;
            CombatantState player = cm.State.Player;
            for (int i = 0; i < player.Loadout.Count; i++)
            {
                SpellSO sp = player.Loadout[i];
                if (sp != null && player.CanCastSpell(sp, CombatPacingMode.TurnBased, out _))
                {
                    return sp;
                }
            }
            return player.FallbackSpell;
        }

        private static SpellSO FindHighestDamageSpellForSide(PeerRig rig)
        {
            CombatManager cm = rig.Session.CombatManager;
            CombatantState player = cm.State.Player;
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
            return best ?? FindCastableSpellForSide(rig);
        }

        private PeerRig CreatePeerRig(
            string peerName,
            bool attachDeferredDirector,
            CombatConfigSO configOverride = null,
            BattleLogConfigSO logConfigOverride = null,
            bool attachOverlay = false)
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

            var rootGo = Track(new GameObject(peerName + "_Root"));
            var canvasGo = new GameObject(peerName + "_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(rootGo.transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            // PreBattleSetupUI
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

            // BattleHUDController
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

            // Session + optional deferred BattleTurnSequenceDirector
            var coordGo = new GameObject(peerName + "_Session");
            coordGo.SetActive(false);
            coordGo.transform.SetParent(rootGo.transform, false);
            var session = coordGo.AddComponent<BattleSessionController>();
            SetPrivateField(session, "setupUI", setupUi);
            SetPrivateField(session, "battleHud", hud);

            BattleTurnSequenceDirector director = null;
            BattleLogPanelUI logPanel = null;
            if (attachDeferredDirector)
            {
                BattleLogConfigSO logCfg = logConfigOverride != null
                    ? logConfigOverride
                    : LoadAsset<BattleLogConfigSO>("Assets/_AAOH/DataAssets/Config/BattleLogConfig.asset");

                var logGo = new GameObject("LogPanel", typeof(RectTransform), typeof(CanvasGroup), typeof(BattleLogPanelUI));
                logGo.transform.SetParent(hudGo.transform, false);
                var logRt = logGo.GetComponent<RectTransform>();
                logRt.sizeDelta = new Vector2(1600f, 200f);

                var logMsg = new GameObject("LogMsg", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                var logWait = new GameObject("LogWait", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                logMsg.transform.SetParent(logGo.transform, false);
                logWait.transform.SetParent(logGo.transform, false);
                logMsg.rectTransform.sizeDelta = new Vector2(1600f, 200f);
                logPanel = logGo.GetComponent<BattleLogPanelUI>();
                SetPrivateField(logPanel, "config", logCfg);
                SetPrivateField(logPanel, "canvasGroup", logGo.GetComponent<CanvasGroup>());
                SetPrivateField(logPanel, "messageText", logMsg);
                SetPrivateField(logPanel, "waitCursorText", logWait);
                SetPrivateField(hud, "battleLogPanel", logPanel);
                SetPrivateField(hud, "battleLogConfig", logCfg);

                director = coordGo.AddComponent<BattleTurnSequenceDirector>();
                SetPrivateField(director, "config", logCfg);
                SetPrivateField(director, "logPanel", logPanel);
                SetPrivateField(director, "battleHud", hud);
                SetPrivateField(session, "turnSequenceDirector", director);
            }

            coordGo.SetActive(true);

            // Net components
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
                Canvas = canvas,
                SetupUI = setupUi,
                Hud = hud,
                SpellBar = spellBar,
                ResultModal = modal,
                RematchButton = rematchBtn,
                PacingToggleButton = pacingBtn,
                Session = session,
                Director = director,
                LogPanel = logPanel,
                Connection = conn,
                Authority = auth,
                Overlay = overlay
            };
        }

        private IEnumerator StartLanMatch(PeerRig host, PeerRig guest, ushort port, float timeoutSec = 8f)
        {
            Assert.IsTrue(host.Authority.HostLan(port), "HostLan should succeed on loopback.");
            yield return null;
            Assert.IsTrue(guest.Authority.JoinLan("127.0.0.1", port), "JoinLan should succeed on loopback.");

            float deadline = Time.realtimeSinceStartup + timeoutSec;
            while ((!host.Authority.IsOnlineActive || !guest.Authority.IsOnlineActive) &&
                   Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.IsTrue(host.Authority.IsOnlineActive, $"Host did not enter active online match. Status={host.Connection.StatusText}, Err={host.Authority.LastErrorMessage}");
            Assert.IsTrue(guest.Authority.IsOnlineActive, $"Guest did not enter active online match. Status={guest.Connection.StatusText}, Err={guest.Authority.LastErrorMessage}");
            Assert.AreEqual(host.Authority.CurrentMatchId, guest.Authority.CurrentMatchId);
            Assert.IsFalse(host.PacingToggleButton.interactable, "Online v1 must lock pacing toggle on host.");
            Assert.IsFalse(guest.PacingToggleButton.interactable, "Online v1 must lock pacing toggle on guest.");
        }

        [UnityTest]
        public IEnumerator LanLoopback_FullTurnBasedMatch_AsymmetricDeferredPresentation_StaysInSync()
        {
            // Host = Magma / Aggressive / Volcanic Ruins (deferred TurnSequenceDirector on Host ONLY)
            // Guest = Aqua / Balanced (synchronous on Guest -> asymmetric presentation timing!)
            BattleLogConfigSO fastLogCfg = Track(Object.Instantiate(
                LoadAsset<BattleLogConfigSO>("Assets/_AAOH/DataAssets/Config/BattleLogConfig.asset")));
            SetPrivateField(fastLogCfg, "fastMsPerChar", 1);
            SetPrivateField(fastLogCfg, "fastAutoHoldMs", 60);
            SetPrivateField(fastLogCfg, "preAnimationPauseMs", 20);
            SetPrivateField(fastLogCfg, "panelSwapPauseMs", 20);

            PeerRig host = CreatePeerRig("Host", attachDeferredDirector: true, logConfigOverride: fastLogCfg);
            PeerRig guest = CreatePeerRig("Guest", attachDeferredDirector: false);
            yield return null;

            host.LogPanel.SetTextSpeed(BattleLogTextSpeed.Fast);
            host.SetupUI.CycleGuild(3); // Magma
            host.SetupUI.SelectPath(CombatPathType.Aggressive);
            host.SetupUI.CycleTerrain(9); // Volcanic Ruins

            guest.SetupUI.CycleGuild(0); // Aqua
            guest.SetupUI.SelectPath(CombatPathType.Balanced);

            yield return StartLanMatch(host, guest, NextPort());

            Time.timeScale = 10f;
            float matchDeadline = Time.realtimeSinceStartup + 30f;
            int totalCasts = 0;

            while ((host.Session.CombatManager.IsMatchActive || guest.Session.CombatManager.IsMatchActive) &&
                   Time.realtimeSinceStartup < matchDeadline)
            {
                if (host.LogPanel != null && host.LogPanel.IsWaitingForInput)
                {
                    host.LogPanel.OnPointerDown(null);
                }

                if (host.Session.CombatManager.IsMatchActive &&
                    host.Session.CombatManager.State.ActiveCombatantId == CombatantId.Player &&
                    host.Authority.IsGateOpen())
                {
                    SpellButtonUI slot = FindFirstCastableSlot(host);
                    if (slot != null && slot.SimulateTap()) totalCasts++;
                }
                else if (guest.Session.CombatManager.IsMatchActive &&
                         guest.Session.CombatManager.State.ActiveCombatantId == CombatantId.Player &&
                         guest.Authority.IsGateOpen())
                {
                    SpellButtonUI slot = FindFirstCastableSlot(guest);
                    if (slot != null && slot.SimulateTap()) totalCasts++;
                }

                Assert.IsEmpty(host.Authority.LastErrorMessage, $"Unexpected host error: {host.Authority.LastErrorMessage}");
                Assert.IsEmpty(guest.Authority.LastErrorMessage, $"Unexpected guest error: {guest.Authority.LastErrorMessage}");
                yield return null;
            }

            // Wait for any trailing deferred TurnSequence presentation to settle cleanly.
            float settleDeadline = Time.realtimeSinceStartup + 5f;
            while ((host.Session.IsTurnSequencePlaying || guest.Session.IsTurnSequencePlaying) &&
                   Time.realtimeSinceStartup < settleDeadline)
            {
                if (host.LogPanel != null && host.LogPanel.IsWaitingForInput)
                {
                    host.LogPanel.OnPointerDown(null);
                }
                yield return null;
            }
            yield return null;
            yield return null;

            Assert.IsFalse(host.Session.CombatManager.IsMatchActive, "Host match did not reach decisive end.");
            Assert.IsFalse(guest.Session.CombatManager.IsMatchActive, "Guest match did not reach decisive end.");
            Assert.GreaterOrEqual(totalCasts, 4);
            Assert.IsEmpty(host.Authority.LastErrorMessage);
            Assert.IsEmpty(guest.Authority.LastErrorMessage);

            BattleOutcome hOut = host.Session.CombatManager.State.Outcome;
            BattleOutcome gOut = guest.Session.CombatManager.State.Outcome;
            Assert.IsTrue(
                (hOut == BattleOutcome.PlayerVictory && gOut == BattleOutcome.OpponentVictory) ||
                (hOut == BattleOutcome.OpponentVictory && gOut == BattleOutcome.PlayerVictory) ||
                (hOut == BattleOutcome.Draw && gOut == BattleOutcome.Draw),
                $"Host outcome {hOut} and Guest outcome {gOut} must mirror exactly.");

            Assert.AreEqual(host.Authority.CurrentRngDraws, guest.Authority.CurrentRngDraws, "Mirrored RNG draw count diverged.");
            Assert.AreEqual(
                NetChecksum.Compute(host.Session.CombatManager.State, amHost: true, host.Authority.CurrentRngDraws),
                NetChecksum.Compute(guest.Session.CombatManager.State, amHost: false, guest.Authority.CurrentRngDraws),
                "Final NetChecksum must match identically.");
        }

        [UnityTest]
        public IEnumerator LanLoopback_DoubleTapSpell_CastOnlyOncePerTurn()
        {
            PeerRig host = CreatePeerRig("Host", attachDeferredDirector: false);
            PeerRig guest = CreatePeerRig("Guest", attachDeferredDirector: false);
            yield return null;

            host.SetupUI.CycleGuild(3); // Magma
            guest.SetupUI.CycleGuild(4); // Plasma
            yield return StartLanMatch(host, guest, NextPort());

            // Test double-tap on whichever side acts first cleanly.
            PeerRig active = host.Session.CombatManager.State.ActiveCombatantId == CombatantId.Player ? host : guest;
            PeerRig passive = ReferenceEquals(active, host) ? guest : host;

            int turnBefore = active.Session.CombatManager.State.TurnNumber;
            SpellSO spell = FindCastableSpellForSide(active);
            Assert.IsNotNull(spell);

            Assert.IsTrue(active.Authority.SubmitLocalCast(spell), "First tap must submit.");
            Assert.IsFalse(active.Authority.SubmitLocalCast(spell), "Second same-frame tap must be rejected.");

            float deadline = Time.realtimeSinceStartup + 4f;
            while ((host.Session.CombatManager.State.TurnNumber == turnBefore ||
                    guest.Session.CombatManager.State.TurnNumber == turnBefore) &&
                   Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.AreEqual(turnBefore + 1, host.Session.CombatManager.State.TurnNumber);
            Assert.AreEqual(turnBefore + 1, guest.Session.CombatManager.State.TurnNumber);
        }

        [UnityTest]
        public IEnumerator LanLoopback_FutureCastReqFromGuestHeldWhileHostPresentationPlays()
        {
            // Host uses a slow TurnSequenceDirector so its presentation keeps Host's turn gate closed
            // after Host casts while synchronous Guest immediately receives CMD and casts next turn.
            BattleLogConfigSO holdLogCfg = Track(Object.Instantiate(
                LoadAsset<BattleLogConfigSO>("Assets/_AAOH/DataAssets/Config/BattleLogConfig.asset")));
            SetPrivateField(holdLogCfg, "mediumMsPerChar", 10);
            SetPrivateField(holdLogCfg, "mediumAutoHoldMs", 250);
            SetPrivateField(holdLogCfg, "preAnimationPauseMs", 100);
            SetPrivateField(holdLogCfg, "panelSwapPauseMs", 50);

            PeerRig host = CreatePeerRig("Host", attachDeferredDirector: true, logConfigOverride: holdLogCfg);
            PeerRig guest = CreatePeerRig("Guest", attachDeferredDirector: false);
            yield return null;

            host.LogPanel.SetTextSpeed(BattleLogTextSpeed.Medium);
            host.SetupUI.CycleGuild(3); // Magma
            guest.SetupUI.CycleGuild(0); // Aqua
            yield return StartLanMatch(host, guest, NextPort());

            // If Guest goes first, have Guest execute Turn 1 cleanly so it becomes Host's turn.
            if (guest.Session.CombatManager.State.ActiveCombatantId == CombatantId.Player)
            {
                Assert.IsTrue(guest.Authority.SubmitLocalCast(FindCastableSpellForSide(guest)));
                float waitHostTurn = Time.realtimeSinceStartup + 4f;
                while ((host.Session.CombatManager.State.ActiveCombatantId != CombatantId.Player || !host.Authority.IsGateOpen()) &&
                       Time.realtimeSinceStartup < waitHostTurn)
                {
                    yield return null;
                }
            }

            int hostTurnNumber = host.Session.CombatManager.State.TurnNumber;
            Assert.AreEqual(CombatantId.Player, host.Session.CombatManager.State.ActiveCombatantId);

            // Host casts -> Host's TurnSequenceDirector opens Log mode (IsTurnSequencePlaying == true -> gate closed),
            // while Guest synchronously executes CMD and is immediately ready on turn (hostTurnNumber + 1)!
            Assert.IsTrue(host.Authority.SubmitLocalCast(FindCastableSpellForSide(host)));
            Assert.IsTrue(host.Session.IsTurnSequencePlaying, "Host should now be playing TurnSequence presentation.");
            Assert.IsFalse(host.Authority.IsGateOpen(), "Host gate must be closed during TurnSequence presentation.");

            float waitGuestTurn = Time.realtimeSinceStartup + 4f;
            while (guest.Session.CombatManager.State.TurnNumber != hostTurnNumber + 1 && Time.realtimeSinceStartup < waitGuestTurn)
            {
                yield return null;
            }
            Assert.AreEqual(hostTurnNumber + 1, guest.Session.CombatManager.State.TurnNumber);
            Assert.AreEqual(CombatantId.Player, guest.Session.CombatManager.State.ActiveCombatantId);

            // Assert Host STILL has presentation running when Guest submits early CAST_REQ!
            Assert.IsTrue(host.Session.IsTurnSequencePlaying, "Host should still be playing presentation when Guest submits early cast.");
            Assert.IsTrue(guest.Authority.SubmitLocalCast(FindCastableSpellForSide(guest)),
                "Guest should be allowed to send CAST_REQ as soon as Guest's own gate is open.");

            // Allow time for UDP packet arrival on Host & completion of Host's slow sequence at Time.timeScale = 1f.
            float waitNextTurn = Time.realtimeSinceStartup + 8f;
            while ((host.Session.CombatManager.State.TurnNumber < hostTurnNumber + 2 ||
                    guest.Session.CombatManager.State.TurnNumber < hostTurnNumber + 2) &&
                   Time.realtimeSinceStartup < waitNextTurn)
            {
                yield return null;
            }

            Assert.AreEqual(hostTurnNumber + 2, host.Session.CombatManager.State.TurnNumber, "Host must drain held Guest CAST_REQ after gate opens.");
            Assert.AreEqual(hostTurnNumber + 2, guest.Session.CombatManager.State.TurnNumber, "Guest must receive resulting CMD cleanly.");
            Assert.IsEmpty(host.Authority.LastErrorMessage);
        }

        [UnityTest]
        public IEnumerator LanLoopback_HostTurnTimeout_PausesGuestAt01ThenAdvancesBothInSync()
        {
            CombatConfigSO shortTurnCfg = Track(Object.Instantiate(
                LoadAsset<CombatConfigSO>("Assets/_AAOH/DataAssets/Config/CombatConfig.asset")));
            SetPrivateField(shortTurnCfg, "turnDurationSeconds", 0.5f);

            PeerRig host = CreatePeerRig("Host", attachDeferredDirector: false, configOverride: shortTurnCfg);
            PeerRig guest = CreatePeerRig("Guest", attachDeferredDirector: false, configOverride: shortTurnCfg);
            yield return null;

            host.SetupUI.CycleGuild(3);
            guest.SetupUI.CycleGuild(0);
            yield return StartLanMatch(host, guest, NextPort());

            int initialTurn = host.Session.CombatManager.State.TurnNumber;
            // Neither side casts. Guest HUD timer must hold >= 0.09f until Host's TurnDuration + 1f (= 1.5s) timeout CMD arrives.
            float minGuestRemaining = float.MaxValue;
            float deadline = Time.realtimeSinceStartup + 4f;
            while (guest.Session.CombatManager.State.TurnNumber == initialTurn && Time.realtimeSinceStartup < deadline)
            {
                if (guest.Session.CombatManager.State.RemainingTurnSeconds < minGuestRemaining)
                {
                    minGuestRemaining = guest.Session.CombatManager.State.RemainingTurnSeconds;
                }
                yield return null;
            }

            Assert.GreaterOrEqual(minGuestRemaining, 0.09f, "Guest local HUD countdown must pause at ~0.1s rather than auto-advancing early.");
            Assert.AreEqual(initialTurn + 1, host.Session.CombatManager.State.TurnNumber);
            Assert.AreEqual(initialTurn + 1, guest.Session.CombatManager.State.TurnNumber);
            Assert.AreEqual(
                NetChecksum.Compute(host.Session.CombatManager.State, amHost: true, host.Authority.CurrentRngDraws),
                NetChecksum.Compute(guest.Session.CombatManager.State, amHost: false, guest.Authority.CurrentRngDraws));
        }

        [UnityTest]
        public IEnumerator LanLoopback_ChecksumMismatch_AbortsBothPeersWithOutOfSyncNotice()
        {
            PeerRig host = CreatePeerRig("Host", attachDeferredDirector: false);
            PeerRig guest = CreatePeerRig("Guest", attachDeferredDirector: false);
            yield return null;

            host.SetupUI.CycleGuild(3);
            guest.SetupUI.CycleGuild(0);
            yield return StartLanMatch(host, guest, NextPort());

            // Advance one turn first, or send corrupt checksum for next turn from Guest over real UDP.
            int nextTurn = host.Session.CombatManager.State.TurnNumber + 1;
            guest.Connection.SendReady(new ReadyMessage
            {
                MatchId = host.Authority.CurrentMatchId,
                Turn = nextTurn,
                Checksum = 0xDEADBEEFu,
                IsFinal = false
            });

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Checksum mismatch"));

            // Now advance Turn 1 cleanly so Host computes Turn 2 checksum and catches Guest's corrupt checksum.
            PeerRig starter = host.Session.CombatManager.State.ActiveCombatantId == CombatantId.Player ? host : guest;
            Assert.IsTrue(starter.Authority.SubmitLocalCast(FindCastableSpellForSide(starter)));

            float deadline = Time.realtimeSinceStartup + 5f;
            while ((host.Authority.IsOnlineSessionOpen || guest.Authority.IsOnlineSessionOpen) &&
                   Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.IsFalse(host.Authority.IsOnlineSessionOpen);
            Assert.IsFalse(guest.Authority.IsOnlineSessionOpen);
            Assert.AreEqual("Match out of sync", host.Authority.LastErrorMessage);
            Assert.AreEqual("Match out of sync", guest.Authority.LastErrorMessage);
            Assert.IsNull(host.Session.MatchAuthority);
            Assert.IsNull(guest.Session.MatchAuthority);
            Assert.IsTrue(host.PacingToggleButton.interactable);
            Assert.IsTrue(guest.PacingToggleButton.interactable);
        }

        [UnityTest]
        public IEnumerator LanLoopback_MutualRematch_SwapsStarter_LeaveAndOfflineAiWorkAfterward()
        {
            CombatConfigSO highPowerCfg = Track(Object.Instantiate(
                LoadAsset<CombatConfigSO>("Assets/_AAOH/DataAssets/Config/CombatConfig.asset")));
            SetPrivateField(highPowerCfg, "baseAttackPower", 1200);

            PeerRig host = CreatePeerRig("Host", attachDeferredDirector: false, configOverride: highPowerCfg);
            PeerRig guest = CreatePeerRig("Guest", attachDeferredDirector: false, configOverride: highPowerCfg);
            yield return null;

            host.SetupUI.CycleGuild(3); // Magma
            guest.SetupUI.CycleGuild(4); // Plasma
            yield return StartLanMatch(host, guest, NextPort());

            int match1Id = host.Authority.CurrentMatchId;
            bool match1HostFirst = host.Session.CombatManager.State.ActiveCombatantId == CombatantId.Player;

            // Cast high-power spells until Match 1 finishes cleanly.
            float endDeadline = Time.realtimeSinceStartup + 8f;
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

            // Guest clicks Rematch first -> shows Waiting state; then Host agrees -> starts Match 2 with swapped starter.
            guest.RematchButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(guest.Authority.LocalRematchRequested);
            Assert.IsFalse(guest.Authority.RemoteRematchRequested);

            host.RematchButton.onClick.Invoke();
            float rematchDeadline = Time.realtimeSinceStartup + 5f;
            while ((host.Authority.CurrentMatchId == match1Id || guest.Authority.CurrentMatchId == match1Id) &&
                   Time.realtimeSinceStartup < rematchDeadline)
            {
                yield return null;
            }

            Assert.Greater(host.Authority.CurrentMatchId, match1Id);
            Assert.AreEqual(host.Authority.CurrentMatchId, guest.Authority.CurrentMatchId);
            Assert.IsTrue(host.Session.CombatManager.IsMatchActive);
            Assert.IsTrue(guest.Session.CombatManager.IsMatchActive);
            bool match2HostFirst = host.Session.CombatManager.State.ActiveCombatantId == CombatantId.Player;
            Assert.AreNotEqual(match1HostFirst, match2HostFirst, "Rematch must alternate who starts first.");

            // Simulate Android/mobile background disconnect on Guest -> aborts cleanly for both.
            guest.Authority.SimulateMobileBackgroundDisconnect();
            float abortDeadline = Time.realtimeSinceStartup + 5f;
            while ((host.Authority.IsOnlineSessionOpen || guest.Authority.IsOnlineSessionOpen) &&
                   Time.realtimeSinceStartup < abortDeadline)
            {
                yield return null;
            }

            Assert.IsFalse(host.Authority.IsOnlineSessionOpen);
            Assert.IsFalse(guest.Authority.IsOnlineSessionOpen);
            Assert.IsNull(host.Session.MatchAuthority);
            Assert.IsTrue(host.PacingToggleButton.interactable);

            // Immediately start a regular offline Play vs AI match on the former Host rig & verify zero interference.
            host.SetupUI.ConfirmAndStartBattle();
            yield return null;
            Assert.IsNull(host.Session.MatchAuthority);
            Assert.IsTrue(host.Session.CombatManager.IsMatchActive);
            Assert.IsTrue(host.PacingToggleButton.interactable);
            Assert.IsTrue(host.Session.SubmitPlayerSpellCast(FindCastableSpellForSide(host)));
        }

        [UnityTest]
        public IEnumerator LanLoopback_FrozenSkippedTurn_BothPeersSkipInSync()
        {
            CombatConfigSO lowDmgCfg = Track(Object.Instantiate(
                LoadAsset<CombatConfigSO>("Assets/_AAOH/DataAssets/Config/CombatConfig.asset")));
            SetPrivateField(lowDmgCfg, "baseAttackPower", 10);

            PeerRig host = CreatePeerRig("Host", attachDeferredDirector: false, configOverride: lowDmgCfg);
            PeerRig guest = CreatePeerRig("Guest", attachDeferredDirector: false, configOverride: lowDmgCfg);
            yield return null;

            host.SetupUI.CycleGuild(0); // Aqua (QUICK_FREEZE + BLIZZARD)
            host.SetupUI.CycleTerrain(3); // Frozen Expanse
            guest.SetupUI.CycleGuild(0); // Aqua
            yield return StartLanMatch(host, guest, NextPort());

            int hostSkips = 0;
            int guestSkips = 0;
            host.Session.CombatManager.OnActionSkipped += _ => hostSkips++;
            guest.Session.CombatManager.OnActionSkipped += _ => guestSkips++;

            static SpellSO PickFreezeOrCastable(PeerRig rig)
            {
                CombatantState p = rig.Session.CombatManager.State.Player;
                string[] preferred = { "QUICK_FREEZE", "BLIZZARD", "AQUA_IMPACT" };
                for (int k = 0; k < preferred.Length; k++)
                {
                    for (int i = 0; i < p.Loadout.Count; i++)
                    {
                        SpellSO sp = p.Loadout[i];
                        if (sp != null && sp.SpellId == preferred[k] && p.CanCastSpell(sp, CombatPacingMode.TurnBased, out _))
                        {
                            return sp;
                        }
                    }
                }
                return FindCastableSpellForSide(rig);
            }

            float deadline = Time.realtimeSinceStartup + 10f;
            while ((hostSkips == 0 || guestSkips < hostSkips || host.Session.CombatManager.State.TurnNumber != guest.Session.CombatManager.State.TurnNumber) &&
                   host.Session.CombatManager.IsMatchActive &&
                   Time.realtimeSinceStartup < deadline)
            {
                if (host.Session.CombatManager.State.ActiveCombatantId == CombatantId.Player && host.Authority.IsGateOpen())
                {
                    host.Authority.SubmitLocalCast(PickFreezeOrCastable(host));
                }
                else if (guest.Session.CombatManager.State.ActiveCombatantId == CombatantId.Player && guest.Authority.IsGateOpen())
                {
                    guest.Authority.SubmitLocalCast(PickFreezeOrCastable(guest));
                }
                yield return null;
            }

            Assert.GreaterOrEqual(hostSkips, 1, "Expected at least one Freeze turn-skip during Aqua vs Aqua casts.");
            Assert.AreEqual(hostSkips, guestSkips, "Host and Guest must record identical OnActionSkipped counts.");
            Assert.AreEqual(host.Session.CombatManager.State.TurnNumber, guest.Session.CombatManager.State.TurnNumber);
            Assert.IsEmpty(host.Authority.LastErrorMessage);
            Assert.IsEmpty(guest.Authority.LastErrorMessage);
            Assert.AreEqual(
                NetChecksum.Compute(host.Session.CombatManager.State, amHost: true, host.Authority.CurrentRngDraws),
                NetChecksum.Compute(guest.Session.CombatManager.State, amHost: false, guest.Authority.CurrentRngDraws));
        }

        [UnityTest]
        public IEnumerator LanLoopback_Leave_HostQuit_AndGuestQuit_EachAbortCleanly()
        {
            // 1. Graceful LeaveMatch() by Host
            PeerRig host1 = CreatePeerRig("Host1", attachDeferredDirector: false);
            PeerRig guest1 = CreatePeerRig("Guest1", attachDeferredDirector: false);
            yield return null;
            host1.SetupUI.CycleGuild(3);
            guest1.SetupUI.CycleGuild(4);

            yield return StartLanMatch(host1, guest1, NextPort());
            host1.Authority.LeaveMatch();
            float dl1 = Time.realtimeSinceStartup + 5f;
            while ((host1.Authority.IsOnlineSessionOpen || guest1.Authority.IsOnlineSessionOpen) && Time.realtimeSinceStartup < dl1)
            {
                yield return null;
            }
            Assert.IsFalse(host1.Authority.IsOnlineSessionOpen);
            Assert.IsFalse(guest1.Authority.IsOnlineSessionOpen);
            Assert.IsEmpty(host1.Authority.LastErrorMessage);
            Assert.AreEqual("Opponent left the match.", guest1.Authority.LastErrorMessage);
            Assert.IsNull(host1.Session.MatchAuthority);
            Assert.IsNull(guest1.Session.MatchAuthority);
            Assert.IsTrue(host1.PacingToggleButton.interactable);
            Assert.IsTrue(guest1.PacingToggleButton.interactable);

            // 2. Sudden Host Quit -> surviving Guest aborts cleanly back to setup
            PeerRig host2 = CreatePeerRig("Host2", attachDeferredDirector: false);
            PeerRig guest2 = CreatePeerRig("Guest2", attachDeferredDirector: false);
            yield return null;
            host2.SetupUI.CycleGuild(3);
            guest2.SetupUI.CycleGuild(4);

            yield return StartLanMatch(host2, guest2, NextPort());
            host2.Connection.Disconnect("Host quit");
            float dl2 = Time.realtimeSinceStartup + 5f;
            while (guest2.Authority.IsOnlineSessionOpen && Time.realtimeSinceStartup < dl2)
            {
                yield return null;
            }
            Assert.IsFalse(guest2.Authority.IsOnlineSessionOpen);
            Assert.IsNotEmpty(guest2.Authority.LastErrorMessage);
            Assert.IsNull(guest2.Session.MatchAuthority);
            Assert.IsTrue(guest2.PacingToggleButton.interactable);
            host2.Authority.CancelLobby();

            // 3. Sudden Guest Quit -> surviving Host aborts cleanly back to setup
            PeerRig host3 = CreatePeerRig("Host3", attachDeferredDirector: false);
            PeerRig guest3 = CreatePeerRig("Guest3", attachDeferredDirector: false);
            yield return null;
            host3.SetupUI.CycleGuild(3);
            guest3.SetupUI.CycleGuild(4);

            yield return StartLanMatch(host3, guest3, NextPort());
            guest3.Connection.Disconnect("Guest quit");
            float dl3 = Time.realtimeSinceStartup + 5f;
            while (host3.Authority.IsOnlineSessionOpen && Time.realtimeSinceStartup < dl3)
            {
                yield return null;
            }
            Assert.IsFalse(host3.Authority.IsOnlineSessionOpen);
            Assert.IsNotEmpty(host3.Authority.LastErrorMessage);
            Assert.IsNull(host3.Session.MatchAuthority);
            Assert.IsTrue(host3.PacingToggleButton.interactable);
            guest3.Authority.CancelLobby();
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator BuiltBattleScene_NetBootstrap_ShowsMultiplayerEntryOnSetupAndHidesInOfflineMatch()
        {
            const string scenePath = "Assets/_AAOH/Scenes/AAOH_Battle.unity";
            AsyncOperation loadOp = EditorSceneManager.LoadSceneAsyncInPlayMode(
                scenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            _sceneToUnloadName = "AAOH_Battle";
            while (!loadOp.isDone)
            {
                yield return null;
            }

            yield return null;
            yield return null;

            NetMatchAuthority authority = Object.FindAnyObjectByType<NetMatchAuthority>(FindObjectsInactive.Include);
            NetLobbyOverlay overlay = Object.FindAnyObjectByType<NetLobbyOverlay>(FindObjectsInactive.Include);
            PreBattleSetupUI setupUi = Object.FindAnyObjectByType<PreBattleSetupUI>(FindObjectsInactive.Include);
            BattleSessionController session = Object.FindAnyObjectByType<BattleSessionController>(FindObjectsInactive.Include);

            Assert.IsNotNull(authority, "NetBootstrap must auto-install NetMatchAuthority on AAOH_Battle.");
            Assert.IsNotNull(overlay, "NetBootstrap must auto-install NetLobbyOverlay on AAOH_Battle.");
            Assert.IsNotNull(setupUi);
            Assert.IsNotNull(session);

            GameObject entryBtn = GameObject.Find("NetMultiplayerEntryBtn");
            Assert.IsNotNull(entryBtn);
            Assert.IsTrue(entryBtn.activeInHierarchy, "MULTIPLAYER pill must be visible on PreBattleSetupUI.");

            overlay.OpenLobby();
            yield return null;
            GameObject lobbyModal = GameObject.Find("NetLobbyModalBackdrop");
            Assert.IsNotNull(lobbyModal);
            Assert.IsTrue(lobbyModal.activeInHierarchy);

            overlay.CloseLobbyAndCancel();
            yield return null;
            Assert.IsFalse(lobbyModal.activeInHierarchy);

            // Launch offline Play vs AI match -> MULTIPLAYER pill hides and MatchAuthority remains null.
            setupUi.ConfirmAndStartBattle();
            yield return null;
            yield return null;
            Assert.IsNull(session.MatchAuthority);
            Assert.IsFalse(entryBtn.activeSelf);
        }
#endif
    }
}
