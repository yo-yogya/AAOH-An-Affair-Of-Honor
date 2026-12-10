using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AAOH.Core;
using AAOH.Data;
using AAOH.UI;
using UnityEngine;

namespace AAOH.Net
{
    /// <summary>
    /// Host-referee Turn-Based authority implementing IMatchAuthority for AAOH Plan v2.
    /// Coordinates HELLO/START/CAST_REQ/CMD/READY/REMATCH/ABORT over NetConnection,
    /// gates inputs cleanly against Beat-3 presentation callbacks, and compares per-turn
    /// FNV-1a NetChecksum values without modifying Core or Data.
    /// </summary>
    public sealed class NetMatchAuthority : MonoBehaviour, IMatchAuthority
    {
        private const float ReadyTimeoutSeconds = 45f;

        private readonly Queue<CmdMessage> _incomingCmdQueue = new Queue<CmdMessage>(16);
        private readonly Dictionary<int, uint> _hostChecksums = new Dictionary<int, uint>(64);
        private readonly Dictionary<int, uint> _guestReadyChecksums = new Dictionary<int, uint>(64);
        private readonly HashSet<int> _readyTurnsSeen = new HashSet<int>();

        private BattleSessionController _session;
        private PreBattleSetupUI _setupUI;
        private BattleHUDController _hud;
        private NetConnection _connection;
        private NetLobbyOverlay _overlay;

        private MatchSetup _localSetupPick;
        private CountingRandom _rng;
        private int _nextMatchId = 1;
        private int _matchId;
        private bool _isHost;
        private bool _prevHostFirst;
        private GuildSO _hostGuild;
        private CombatPathSO _hostPath;
        private GuildSO _guestGuild;
        private CombatPathSO _guestPath;
        private TerrainSO _activeTerrain;

        private bool _inLobbyOrConnecting;
        private bool _inMatchOnline;
        private bool _isLeavingOrAborting;
        private bool _localCastPending;
        private int _lastAppliedTurn = -1;
        private int _openedTurnNumber = -1;
        private int _sentReadyTurn = -1;
        private float _readyWaitElapsed;
        private float _hostTurnElapsed;
        private bool _sentFinalReady;
        private bool _computedFinalHostChecksum;
        private uint _finalHostChecksum;
        private uint? _finalGuestChecksum;
        private CastReqMessage? _heldGuestCastReq;

        private bool _localRematchRequested;
        private bool _remoteRematchRequested;

        public bool IsOnlineActive => _inMatchOnline;
        public bool IsOnlineSessionOpen => _inLobbyOrConnecting || _inMatchOnline;
        public int CurrentMatchId => _matchId;
        public int CurrentRngDraws => _rng != null ? _rng.Draws : 0;
        public bool LocalRematchRequested => _localRematchRequested;
        public bool RemoteRematchRequested => _remoteRematchRequested;
        public bool IsOnlineOperationInFlight { get; private set; }
        public GuildType? SyncedOpponentGuild { get; private set; }
        public string CurrentJoinCode => _connection != null ? _connection.CurrentJoinCode : string.Empty;
        public string LastErrorMessage { get; private set; } = string.Empty;

        public event Action<string> OnErrorOrAbortNotice;
        public event Action OnRematchWaitingChanged;
        public event Action<bool> OnOnlineBusyChanged;

        public void Initialize(
            BattleSessionController session,
            PreBattleSetupUI setupUI,
            BattleHUDController hud,
            NetConnection connection,
            NetLobbyOverlay overlay)
        {
            UnbindConnection();

            _session = session;
            _setupUI = setupUI;
            _hud = hud;
            _connection = connection;
            _overlay = overlay;

            BindConnection();
        }

        private void OnDestroy()
        {
            UnbindConnection();
        }

        private void OnApplicationPause(bool paused)
        {
            if (Application.isMobilePlatform && paused)
            {
                SimulateMobileBackgroundDisconnect();
            }
        }

        /// <summary>
        /// Section 7: Android backgrounding counts as a disconnect.
        /// </summary>
        public void SimulateMobileBackgroundDisconnect()
        {
            if (!_inMatchOnline && !_inLobbyOrConnecting)
            {
                return;
            }

            AbortAndCleanupSession("Disconnected (app backgrounded).", sendAbortToPeer: true, showNotice: true);
        }

        public async Task<bool> HostOnlineAsync()
        {
            if (_setupUI == null || _connection == null || IsOnlineOperationInFlight) return false;
            MatchSetup pick = _setupUI.BuildMatchSetup();
            if (pick == null)
            {
                NotifyError("Cannot start host: setup configuration missing.");
                return false;
            }

            ResetAllState();
            _localSetupPick = pick;
            _isHost = true;
            _hostGuild = pick.PlayerGuild;
            _hostPath = pick.PlayerPath;
            _activeTerrain = pick.Terrain;
            _inLobbyOrConnecting = true;
            LastErrorMessage = string.Empty;
            SetOnlineBusy(true);

            try
            {
                bool ok = await _connection.HostOnlineAsync();
                if (this == null) return false;

                if (!ok && _inLobbyOrConnecting && !_inMatchOnline)
                {
                    _inLobbyOrConnecting = false;
                    string err = !string.IsNullOrWhiteSpace(_connection.StatusText) &&
                                 !string.Equals(_connection.StatusText, "Cancelled", StringComparison.OrdinalIgnoreCase)
                        ? _connection.StatusText
                        : string.Empty;
                    if (!string.IsNullOrEmpty(err))
                    {
                        NotifyError(err);
                    }
                }
                return ok;
            }
            finally
            {
                SetOnlineBusy(false);
            }
        }

        public async Task<bool> JoinOnlineAsync(string joinCode)
        {
            if (_setupUI == null || _connection == null || IsOnlineOperationInFlight) return false;

            string normalized = UnityOnlineSessionService.NormalizeJoinCode(joinCode);
            if (string.IsNullOrEmpty(normalized))
            {
                NotifyError("Please enter a valid session join code.");
                return false;
            }

            MatchSetup pick = _setupUI.BuildMatchSetup();
            if (pick == null)
            {
                NotifyError("Cannot join host: setup configuration missing.");
                return false;
            }

            ResetAllState();
            _localSetupPick = pick;
            _isHost = false;
            _guestGuild = pick.PlayerGuild;
            _guestPath = pick.PlayerPath;
            _inLobbyOrConnecting = true;
            LastErrorMessage = string.Empty;
            SetOnlineBusy(true);

            try
            {
                bool ok = await _connection.JoinOnlineAsync(normalized);
                if (this == null) return false;

                if (!ok && _inLobbyOrConnecting && !_inMatchOnline)
                {
                    _inLobbyOrConnecting = false;
                    string err = !string.IsNullOrWhiteSpace(_connection.StatusText) &&
                                 !string.Equals(_connection.StatusText, "Cancelled", StringComparison.OrdinalIgnoreCase)
                        ? _connection.StatusText
                        : string.Empty;
                    if (!string.IsNullOrEmpty(err))
                    {
                        NotifyError(err);
                    }
                }
                return ok;
            }
            finally
            {
                SetOnlineBusy(false);
            }
        }

        public void StartHostOnline() => _ = HostOnlineAsync();
        public void StartJoinOnline(string joinCode) => _ = JoinOnlineAsync(joinCode);

        private void SetOnlineBusy(bool busy)
        {
            if (IsOnlineOperationInFlight == busy) return;
            IsOnlineOperationInFlight = busy;
            OnOnlineBusyChanged?.Invoke(busy);
        }

        public bool HostLan(ushort port = NetConnection.DefaultLanPort)
        {
            if (_setupUI == null || _connection == null) return false;
            MatchSetup pick = _setupUI.BuildMatchSetup();
            if (pick == null)
            {
                NotifyError("Cannot start host: setup configuration missing.");
                return false;
            }

            ResetAllState();
            _localSetupPick = pick;
            _isHost = true;
            _hostGuild = pick.PlayerGuild;
            _hostPath = pick.PlayerPath;
            _activeTerrain = pick.Terrain;
            _inLobbyOrConnecting = true;

            if (!_connection.HostLan(port))
            {
                _inLobbyOrConnecting = false;
                return false;
            }
            return true;
        }

        public bool JoinLan(string ipAddress, ushort port = NetConnection.DefaultLanPort)
        {
            if (_setupUI == null || _connection == null) return false;
            MatchSetup pick = _setupUI.BuildMatchSetup();
            if (pick == null)
            {
                NotifyError("Cannot join host: setup configuration missing.");
                return false;
            }

            ResetAllState();
            _localSetupPick = pick;
            _isHost = false;
            _guestGuild = pick.PlayerGuild;
            _guestPath = pick.PlayerPath;
            _inLobbyOrConnecting = true;

            if (!_connection.JoinLan(ipAddress, port))
            {
                _inLobbyOrConnecting = false;
                return false;
            }
            return true;
        }

        public void CancelLobby()
        {
            if (_inMatchOnline)
            {
                LeaveMatch();
                return;
            }

            ResetAllState();
            _connection?.Disconnect("Cancelled");
        }

        public bool IsGateOpen()
        {
            CombatManager cm = _session != null ? _session.CombatManager : null;
            return _inMatchOnline &&
                   cm != null &&
                   cm.IsMatchActive &&
                   !_session.IsHitFxPlaying &&
                   !_session.IsTurnSequencePlaying &&
                   _lastAppliedTurn != cm.State.TurnNumber;
        }

        // ------------------------------------------------------------------
        // IMatchAuthority Implementation
        // ------------------------------------------------------------------

        public bool SubmitLocalCast(SpellSO spell)
        {
            CombatManager cm = _session != null ? _session.CombatManager : null;
            if (!_inMatchOnline || spell == null || cm == null || !IsGateOpen() || _localCastPending)
            {
                return false;
            }

            if (cm.State.ActiveCombatantId != CombatantId.Player)
            {
                return false;
            }

            if (!cm.State.Player.CanCastSpell(spell, CombatPacingMode.TurnBased, out _))
            {
                return false;
            }

            _localCastPending = true;
            int turnBefore = cm.State.TurnNumber;

            if (_isHost)
            {
                var cmd = new CmdMessage
                {
                    MatchId = _matchId,
                    Turn = turnBefore,
                    ByHost = true,
                    Kind = NetCmdKind.Cast,
                    SpellId = NetMsgNames.ToFixed(spell.SpellId)
                };
                _connection.SendCmd(in cmd);
                _lastAppliedTurn = turnBefore;
                bool ok = _session.ApplyOrderedCast(CombatantId.Player, spell);
                _localCastPending = false;
                if (!ok)
                {
                    AbortAndCleanupSession("Desync applying local host cast.", sendAbortToPeer: true, showNotice: true);
                    return false;
                }
                return true;
            }

            var req = new CastReqMessage
            {
                MatchId = _matchId,
                Turn = turnBefore,
                SpellId = NetMsgNames.ToFixed(spell.SpellId)
            };
            _connection.SendCastReq(in req);
            return true;
        }

        public void RequestRematch()
        {
            if (!_inMatchOnline) return;
            if (_session != null && _session.CombatManager != null && _session.CombatManager.IsMatchActive) return;

            _localRematchRequested = true;
            _connection?.SendRematch(new RematchMessage { MatchId = _matchId });

            if (_isHost && _remoteRematchRequested)
            {
                StartRematchAsHost();
                return;
            }

            _overlay?.ShowRematchWaiting(true);
            OnRematchWaitingChanged?.Invoke();
        }

        public void LeaveMatch()
        {
            if (_isLeavingOrAborting) return;
            AbortAndCleanupSession("Opponent left the match.", sendAbortToPeer: true, showNotice: false);
        }

        // ------------------------------------------------------------------
        // Per-Frame Turn Gate & Clocks (Time.unscaledDeltaTime)
        // ------------------------------------------------------------------

        private void Update()
        {
            if (!_inMatchOnline || _session == null)
            {
                return;
            }

            CombatManager cm = _session.CombatManager;
            if (cm == null || cm.State == null)
            {
                return;
            }

            if (!cm.IsMatchActive)
            {
                TickPostMatchSettlement(cm);
                return;
            }

            if (!IsGateOpen())
            {
                return;
            }

            int turn = cm.State.TurnNumber;
            if (_openedTurnNumber != turn)
            {
                _openedTurnNumber = turn;
                _readyWaitElapsed = 0f;
                _hostTurnElapsed = 0f;
                _localCastPending = false;

                if (_isHost)
                {
                    uint hostSum = NetChecksum.Compute(cm.State, amHost: true, _rng != null ? _rng.Draws : 0);
                    _hostChecksums[turn] = hostSum;
                    if (!TryVerifyTurnChecksum(turn))
                    {
                        return;
                    }
                }
                else if (_sentReadyTurn != turn)
                {
                    _sentReadyTurn = turn;
                    uint guestSum = NetChecksum.Compute(cm.State, amHost: false, _rng != null ? _rng.Draws : 0);
                    _connection?.SendReady(new ReadyMessage
                    {
                        MatchId = _matchId,
                        Turn = turn,
                        Checksum = guestSum,
                        IsFinal = false
                    });
                }
            }

            // Drain incoming / held commands for the newly opened turn first.
            if (_isHost)
            {
                if (_heldGuestCastReq.HasValue)
                {
                    CastReqMessage req = _heldGuestCastReq.Value;
                    if (req.MatchId != _matchId || req.Turn < turn)
                    {
                        _heldGuestCastReq = null;
                    }
                    else if (req.Turn == turn)
                    {
                        _heldGuestCastReq = null;
                        TryExecuteGuestCastOnHost(cm, req);
                        if (!IsGateOpen()) return;
                    }
                }
            }
            else
            {
                DrainGuestCmdQueue(cm);
                if (!IsGateOpen()) return;
            }

            // Drive turn clock & HUD countdown cleanly while turn gate stays open.
            float udt = Time.unscaledDeltaTime;
            if (udt <= 0f) return;

            if (_isHost)
            {
                if (!_readyTurnsSeen.Contains(turn) && _readyWaitElapsed < ReadyTimeoutSeconds)
                {
                    _readyWaitElapsed += udt;
                    return;
                }

                _hostTurnElapsed += udt;
                float rem = cm.State.RemainingTurnSeconds;
                if (rem > 0.1f)
                {
                    cm.Tick(Mathf.Min(udt, rem - 0.1f));
                }

                float limit = cm.State.Config != null ? cm.State.Config.TurnDurationSeconds + 1f : 21f;
                if (_hostTurnElapsed >= limit)
                {
                    IssueHostTimeout(cm);
                }
            }
            else
            {
                float rem = cm.State.RemainingTurnSeconds;
                if (rem > 0.1f)
                {
                    cm.Tick(Mathf.Min(udt, rem - 0.1f));
                }
            }
        }

        private void TickPostMatchSettlement(CombatManager cm)
        {
            if (_session.IsHitFxPlaying || _session.IsTurnSequencePlaying)
            {
                return;
            }

            if (_isHost)
            {
                if (!_computedFinalHostChecksum)
                {
                    _computedFinalHostChecksum = true;
                    _finalHostChecksum = NetChecksum.Compute(cm.State, amHost: true, _rng != null ? _rng.Draws : 0);
                    if (_finalGuestChecksum.HasValue && _finalHostChecksum != _finalGuestChecksum.Value)
                    {
                        AbortMatchOutOfSync(cm.State.TurnNumber, _finalHostChecksum, _finalGuestChecksum.Value);
                        return;
                    }
                }

                if (_localRematchRequested && _remoteRematchRequested)
                {
                    StartRematchAsHost();
                }
            }
            else if (!_sentFinalReady)
            {
                _sentFinalReady = true;
                uint finalSum = NetChecksum.Compute(cm.State, amHost: false, _rng != null ? _rng.Draws : 0);
                _connection?.SendReady(new ReadyMessage
                {
                    MatchId = _matchId,
                    Turn = cm.State.TurnNumber,
                    Checksum = finalSum,
                    IsFinal = true
                });
            }
        }

        private void IssueHostTimeout(CombatManager cm)
        {
            int turnBefore = cm.State.TurnNumber;
            bool byHost = cm.State.ActiveCombatantId == CombatantId.Player;

            var cmd = new CmdMessage
            {
                MatchId = _matchId,
                Turn = turnBefore,
                ByHost = byHost,
                Kind = NetCmdKind.Timeout,
                SpellId = default
            };
            _connection?.SendCmd(in cmd);

            _lastAppliedTurn = turnBefore;
            _localCastPending = false;
            cm.Tick(cm.State.RemainingTurnSeconds + 1f);
        }

        private void TryExecuteGuestCastOnHost(CombatManager cm, CastReqMessage req)
        {
            if (cm.State.ActiveCombatantId != CombatantId.Opponent)
            {
                return;
            }

            SpellSO spell = ResolveCombatantSpell(cm.State.Opponent, req.SpellId.ToString());
            if (spell == null || !cm.State.Opponent.CanCastSpell(spell, CombatPacingMode.TurnBased, out _))
            {
                return;
            }

            int turnBefore = cm.State.TurnNumber;
            var cmd = new CmdMessage
            {
                MatchId = _matchId,
                Turn = turnBefore,
                ByHost = false,
                Kind = NetCmdKind.Cast,
                SpellId = NetMsgNames.ToFixed(spell.SpellId)
            };
            _connection?.SendCmd(in cmd);

            _lastAppliedTurn = turnBefore;
            if (!_session.ApplyOrderedCast(CombatantId.Opponent, spell))
            {
                AbortAndCleanupSession("Desync applying guest cast on host.", sendAbortToPeer: true, showNotice: true);
            }
        }

        private void DrainGuestCmdQueue(CombatManager cm)
        {
            while (IsGateOpen() && _incomingCmdQueue.Count > 0)
            {
                CmdMessage cmd = _incomingCmdQueue.Peek();
                int currentTurn = cm.State.TurnNumber;

                if (cmd.MatchId != _matchId || cmd.Turn < currentTurn)
                {
                    _incomingCmdQueue.Dequeue();
                    continue;
                }

                if (cmd.Turn > currentTurn)
                {
                    break;
                }

                _incomingCmdQueue.Dequeue();
                _lastAppliedTurn = currentTurn;
                _localCastPending = false;

                CombatantId actor = cmd.ByHost ? CombatantId.Opponent : CombatantId.Player;
                if (cmd.Kind == NetCmdKind.Timeout)
                {
                    cm.Tick(cm.State.RemainingTurnSeconds + 1f);
                }
                else
                {
                    CombatantState actorState = cm.State.GetCombatant(actor);
                    SpellSO spell = ResolveCombatantSpell(actorState, cmd.SpellId.ToString());
                    if (spell == null || !_session.ApplyOrderedCast(actor, spell))
                    {
                        AbortAndCleanupSession($"Desync applying ordered cast '{cmd.SpellId}' on guest.", sendAbortToPeer: true, showNotice: true);
                        return;
                    }
                }

                break;
            }
        }

        // ------------------------------------------------------------------
        // Inbound Network Handlers
        // ------------------------------------------------------------------

        private void HandlePeerConnected()
        {
            if (!_inLobbyOrConnecting || _isHost) return;

            var hello = new HelloMessage
            {
                ProtocolVersion = NetMsgNames.ProtocolVersion,
                AppVersion = NetMsgNames.ToFixed(Application.version),
                GuildId = NetMsgNames.ToFixed(_guestGuild != null ? _guestGuild.GuildId : string.Empty),
                GuildType = _guestGuild != null ? _guestGuild.GuildType : default,
                HasGuild = _guestGuild != null,
                PathType = _guestPath != null ? _guestPath.PathType : CombatPathType.Balanced
            };
            _connection?.SendHello(in hello);
        }

        private void HandlePeerDisconnected(string reason)
        {
            if (_isLeavingOrAborting) return;
            if (!_inMatchOnline && !_inLobbyOrConnecting) return;

            AbortAndCleanupSession(
                string.IsNullOrEmpty(reason) ? "Connection lost." : reason,
                sendAbortToPeer: false,
                showNotice: true);
        }

        private void HandleHello(ulong _, HelloMessage msg)
        {
            if (!_isHost || !_inLobbyOrConnecting) return;

            if (msg.ProtocolVersion != NetMsgNames.ProtocolVersion ||
                !string.Equals(msg.AppVersion.ToString(), Application.version, StringComparison.Ordinal))
            {
                AbortAndCleanupSession(
                    $"Version mismatch (host v{Application.version}, guest v{msg.AppVersion}).",
                    sendAbortToPeer: true,
                    showNotice: true);
                return;
            }

            GuildSO gGuild = ResolveGuild(_setupUI != null ? _setupUI.Guilds : null, msg.GuildId.ToString(), msg.GuildType, msg.HasGuild);
            CombatPathSO gPath = _setupUI != null ? _setupUI.GetPath(msg.PathType) : null;
            if (gGuild == null || gPath == null || _hostGuild == null || _hostPath == null)
            {
                ApplySyncedOpponentGuild(msg.HasGuild ? (GuildType?)msg.GuildType : null);
                AbortAndCleanupSession("Invalid guest guild or path selection.", sendAbortToPeer: true, showNotice: true);
                return;
            }

            _guestGuild = gGuild;
            _guestPath = gPath;
            ApplySyncedOpponentGuild(gGuild.GuildType);

            int seed = GenerateSeed();
            bool hostFirst = (seed & 1) == 0;
            LaunchMatchAsHost(seed, hostFirst);
        }

        private void LaunchMatchAsHost(int seed, bool hostFirst)
        {
            _prevHostFirst = hostFirst;
            var start = new StartMessage
            {
                MatchId = ++_nextMatchId,
                Seed = seed,
                TerrainId = NetMsgNames.ToFixed(_activeTerrain != null ? _activeTerrain.TerrainId : string.Empty),
                HostGuildId = NetMsgNames.ToFixed(_hostGuild.GuildId),
                HostGuildType = _hostGuild.GuildType,
                HostPathType = _hostPath.PathType,
                GuestGuildId = NetMsgNames.ToFixed(_guestGuild.GuildId),
                GuestGuildType = _guestGuild.GuildType,
                GuestPathType = _guestPath.PathType,
                HostFirst = hostFirst
            };

            _connection?.SendStart(in start);
            BeginOnlineMatch(in start);
        }

        private void StartRematchAsHost()
        {
            if (!_isHost || _hostGuild == null || _guestGuild == null) return;
            LaunchMatchAsHost(GenerateSeed(), !_prevHostFirst);
        }

        private void HandleStart(StartMessage msg)
        {
            if (_isHost || (!_inLobbyOrConnecting && !_inMatchOnline)) return;
            BeginOnlineMatch(in msg);
        }

        private void BeginOnlineMatch(in StartMessage msg)
        {
            if (_setupUI == null || _session == null) return;

            MatchSetup basePick = _localSetupPick ?? _setupUI.BuildMatchSetup();
            if (basePick == null)
            {
                AbortAndCleanupSession("Missing CombatConfig or SpellDatabase.", sendAbortToPeer: true, showNotice: true);
                return;
            }

            GuildSO hostG = ResolveGuild(_setupUI.Guilds, msg.HostGuildId.ToString(), msg.HostGuildType, allowTypeFallback: true);
            CombatPathSO hostP = _setupUI.GetPath(msg.HostPathType);
            GuildSO guestG = ResolveGuild(_setupUI.Guilds, msg.GuestGuildId.ToString(), msg.GuestGuildType, allowTypeFallback: true);
            CombatPathSO guestP = _setupUI.GetPath(msg.GuestPathType);
            TerrainSO terrain = ResolveTerrain(_setupUI.Terrains, msg.TerrainId.ToString());

            if (hostG == null || hostP == null || guestG == null || guestP == null)
            {
                AbortAndCleanupSession("Failed resolving match Guild/Path IDs.", sendAbortToPeer: true, showNotice: true);
                return;
            }

            _matchId = msg.MatchId;
            _hostGuild = hostG;
            _hostPath = hostP;
            _guestGuild = guestG;
            _guestPath = guestP;
            _activeTerrain = terrain;

            GuildSO myGuild = _isHost ? hostG : guestG;
            CombatPathSO myPath = _isHost ? hostP : guestP;
            GuildSO theirGuild = _isHost ? guestG : hostG;
            CombatPathSO theirPath = _isHost ? guestP : hostP;
            bool iGoFirst = _isHost ? msg.HostFirst : !msg.HostFirst;

            ApplySyncedOpponentGuild(theirGuild.GuildType);

            _rng = new CountingRandom(msg.Seed);
            var setup = new MatchSetup(
                basePick.CombatConfig,
                terrain,
                basePick.SpellDatabase,
                myGuild,
                myPath,
                theirGuild,
                theirPath,
                startingCombatant: iGoFirst ? CombatantId.Player : CombatantId.Opponent,
                customRandom: _rng,
                pacingMode: CombatPacingMode.TurnBased);

            _incomingCmdQueue.Clear();
            _hostChecksums.Clear();
            _guestReadyChecksums.Clear();
            _readyTurnsSeen.Clear();
            _heldGuestCastReq = null;
            _localCastPending = false;
            _lastAppliedTurn = -1;
            _openedTurnNumber = -1;
            _sentReadyTurn = -1;
            _readyWaitElapsed = 0f;
            _hostTurnElapsed = 0f;
            _sentFinalReady = false;
            _computedFinalHostChecksum = false;
            _finalHostChecksum = 0;
            _finalGuestChecksum = null;
            _localRematchRequested = false;
            _remoteRematchRequested = false;
            _inLobbyOrConnecting = false;
            _inMatchOnline = true;
            LastErrorMessage = string.Empty;

            _overlay?.HideAllForBattleStart();
            _session.MatchAuthority = this;
            if (_hud != null)
            {
                _hud.PacingToggleLocked = true;
            }
            _session.StartMatchFromSetup(setup);
        }

        private void HandleCastReq(ulong _, CastReqMessage req)
        {
            if (!_isHost || !_inMatchOnline || req.MatchId != _matchId) return;

            CombatManager cm = _session != null ? _session.CombatManager : null;
            if (cm == null || !cm.IsMatchActive || req.Turn < cm.State.TurnNumber || req.Turn == _lastAppliedTurn)
            {
                return;
            }

            if (IsGateOpen() && req.Turn == cm.State.TurnNumber)
            {
                TryExecuteGuestCastOnHost(cm, req);
            }
            else if (!_heldGuestCastReq.HasValue && req.Turn >= cm.State.TurnNumber)
            {
                _heldGuestCastReq = req;
            }
        }

        private void HandleCmd(CmdMessage cmd)
        {
            if (_isHost || !_inMatchOnline || cmd.MatchId != _matchId) return;
            _incomingCmdQueue.Enqueue(cmd);
        }

        private void HandleReady(ulong _, ReadyMessage msg)
        {
            if (!_isHost || !_inMatchOnline || msg.MatchId != _matchId) return;

            if (msg.IsFinal)
            {
                _finalGuestChecksum = msg.Checksum;
                if (_computedFinalHostChecksum && _finalHostChecksum != msg.Checksum)
                {
                    AbortMatchOutOfSync(msg.Turn, _finalHostChecksum, msg.Checksum);
                }
                return;
            }

            _readyTurnsSeen.Add(msg.Turn);
            _guestReadyChecksums[msg.Turn] = msg.Checksum;
            TryVerifyTurnChecksum(msg.Turn);
        }

        private bool TryVerifyTurnChecksum(int turn)
        {
            if (!_hostChecksums.TryGetValue(turn, out uint hostSum) ||
                !_guestReadyChecksums.TryGetValue(turn, out uint guestSum))
            {
                return true;
            }

            if (hostSum != guestSum)
            {
                AbortMatchOutOfSync(turn, hostSum, guestSum);
                return false;
            }

            return true;
        }

        private void HandleRematch(ulong _, RematchMessage msg)
        {
            if (!_inMatchOnline || msg.MatchId != _matchId) return;
            if (_session != null && _session.CombatManager != null && _session.CombatManager.IsMatchActive) return;

            _remoteRematchRequested = true;
            if (_isHost && _localRematchRequested)
            {
                StartRematchAsHost();
                return;
            }

            OnRematchWaitingChanged?.Invoke();
        }

        private void HandleAbort(ulong _, AbortMessage msg)
        {
            if (_isLeavingOrAborting || (!_inMatchOnline && !_inLobbyOrConnecting)) return;
            string reason = msg.Reason.ToString();
            AbortAndCleanupSession(
                string.IsNullOrWhiteSpace(reason) ? "Match aborted by opponent." : reason,
                sendAbortToPeer: false,
                showNotice: true);
        }

        // ------------------------------------------------------------------
        // Cleanup, Out-of-Sync & Helper Methods
        // ------------------------------------------------------------------

        private void AbortMatchOutOfSync(int turn, uint hostSum, uint guestSum)
        {
            Debug.LogError($"[AAOH Net] Checksum mismatch at turn {turn}: Host=0x{hostSum:X8}, Guest=0x{guestSum:X8}");
            AbortAndCleanupSession("Match out of sync", sendAbortToPeer: true, showNotice: true);
        }

        private void AbortAndCleanupSession(string reason, bool sendAbortToPeer, bool showNotice)
        {
            if (_isLeavingOrAborting) return;
            _isLeavingOrAborting = true;

            try
            {
                bool sentAbort = sendAbortToPeer && _connection != null && _connection.IsPeerConnected;
                if (sentAbort)
                {
                    _connection.SendAbort(new AbortMessage { Reason = NetMsgNames.ToFixed(reason) });
                }

                var bridge = UnityEngine.Object.FindAnyObjectByType<AAOHBattleHudFantasyBridge>(FindObjectsInactive.Include);
                bridge?.SetBattleSettingsOpen(false);

                _overlay?.HideAllForCleanup();
                string disconnectStatus = showNotice ? reason : "Disconnected";
                if (_connection != null)
                {
                    if (sentAbort)
                    {
                        _connection.DisconnectAfterFlush(disconnectStatus);
                    }
                    else
                    {
                        _connection.Disconnect(disconnectStatus);
                    }
                }

                ResetAllState();

                if (_session != null)
                {
                    _session.EndOnlineMatch();
                }
                if (_hud != null)
                {
                    _hud.PacingToggleLocked = false;
                }

                if (showNotice && !string.IsNullOrWhiteSpace(reason))
                {
                    NotifyError(reason);
                }
            }
            finally
            {
                _isLeavingOrAborting = false;
            }
        }

        private void NotifyError(string reason)
        {
            LastErrorMessage = reason ?? string.Empty;
            _overlay?.ShowNotice(LastErrorMessage);
            OnErrorOrAbortNotice?.Invoke(LastErrorMessage);
        }

        private void ResetAllState()
        {
            _inLobbyOrConnecting = false;
            _inMatchOnline = false;
            _localCastPending = false;
            _lastAppliedTurn = -1;
            _openedTurnNumber = -1;
            _sentReadyTurn = -1;
            _readyWaitElapsed = 0f;
            _hostTurnElapsed = 0f;
            _sentFinalReady = false;
            _computedFinalHostChecksum = false;
            _finalHostChecksum = 0;
            _finalGuestChecksum = null;
            _heldGuestCastReq = null;
            _localRematchRequested = false;
            _remoteRematchRequested = false;
            SyncedOpponentGuild = null;
            GuildColorThemes.ClearCurrentOpponentGuild();
            _incomingCmdQueue.Clear();
            _hostChecksums.Clear();
            _guestReadyChecksums.Clear();
            _readyTurnsSeen.Clear();
        }

        private void BindConnection()
        {
            if (_connection == null) return;
            _connection.OnPeerConnected += HandlePeerConnected;
            _connection.OnPeerDisconnected += HandlePeerDisconnected;
            _connection.OnHello += HandleHello;
            _connection.OnStart += HandleStart;
            _connection.OnCastReq += HandleCastReq;
            _connection.OnCmd += HandleCmd;
            _connection.OnReady += HandleReady;
            _connection.OnRematch += HandleRematch;
            _connection.OnAbort += HandleAbort;
        }

        private void UnbindConnection()
        {
            if (_connection == null) return;
            _connection.OnPeerConnected -= HandlePeerConnected;
            _connection.OnPeerDisconnected -= HandlePeerDisconnected;
            _connection.OnHello -= HandleHello;
            _connection.OnStart -= HandleStart;
            _connection.OnCastReq -= HandleCastReq;
            _connection.OnCmd -= HandleCmd;
            _connection.OnReady -= HandleReady;
            _connection.OnRematch -= HandleRematch;
            _connection.OnAbort -= HandleAbort;
        }

        private static SpellSO ResolveCombatantSpell(CombatantState combatant, string spellId)
        {
            if (combatant == null || string.IsNullOrWhiteSpace(spellId)) return null;
            string target = spellId.Trim();

            IReadOnlyList<SpellSO> loadout = combatant.Loadout;
            if (loadout != null)
            {
                for (int i = 0; i < loadout.Count; i++)
                {
                    SpellSO candidate = loadout[i];
                    if (candidate != null && string.Equals(candidate.SpellId, target, StringComparison.OrdinalIgnoreCase))
                    {
                        return candidate;
                    }
                }
            }

            if (combatant.FallbackSpell != null &&
                string.Equals(combatant.FallbackSpell.SpellId, target, StringComparison.OrdinalIgnoreCase))
            {
                return combatant.FallbackSpell;
            }

            return null;
        }

        private void ApplySyncedOpponentGuild(GuildType? opponentGuild)
        {
            SyncedOpponentGuild = opponentGuild;
            GuildColorThemes.SetCurrentOpponentGuild(opponentGuild);
        }

        private static GuildSO ResolveGuild(
            IReadOnlyList<GuildSO> guilds,
            string guildId,
            GuildType guildType = default,
            bool allowTypeFallback = false)
        {
            if (guilds == null) return null;

            if (!string.IsNullOrWhiteSpace(guildId))
            {
                string target = guildId.Trim();
                for (int i = 0; i < guilds.Count; i++)
                {
                    GuildSO g = guilds[i];
                    if (g != null && string.Equals(g.GuildId, target, StringComparison.OrdinalIgnoreCase))
                    {
                        return g;
                    }
                }
            }

            if (allowTypeFallback)
            {
                for (int i = 0; i < guilds.Count; i++)
                {
                    GuildSO g = guilds[i];
                    if (g != null && g.GuildType == guildType)
                    {
                        return g;
                    }
                }
            }

            return null;
        }

        private static TerrainSO ResolveTerrain(IReadOnlyList<TerrainSO> terrains, string terrainId)
        {
            if (terrains == null || string.IsNullOrWhiteSpace(terrainId)) return null;
            string target = terrainId.Trim();
            for (int i = 0; i < terrains.Count; i++)
            {
                TerrainSO t = terrains[i];
                if (t != null && string.Equals(t.TerrainId, target, StringComparison.OrdinalIgnoreCase))
                {
                    return t;
                }
            }
            return null;
        }

        private static int GenerateSeed()
        {
            int seed = Guid.NewGuid().GetHashCode() & 0x7FFFFFFF;
            return seed == 0 ? 424242 : seed;
        }
    }
}
