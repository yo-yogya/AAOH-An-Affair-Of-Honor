using System;
using System.Threading;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using UnityEngine;

namespace AAOH.Net
{
    /// <summary>
    /// Creates and manages a code-only NGO NetworkManager + UnityTransport instance
    /// with EnableSceneManagement = false, ConnectionApproval enabled (max 1 guest),
    /// and CustomMessagingManager reliable sequenced named messages.
    /// </summary>
    public sealed class NetConnection : MonoBehaviour
    {
        public const ushort DefaultLanPort = 7777;

        private GameObject _netManagerGo;
        private NetworkManager _nm;
        private UnityTransport _utp;
        private bool _hasRemotePeer;
        private ulong _remoteClientId;
        private bool _handlersRegistered;
        private bool _shuttingDown;
        private bool _flushPending;
        private float _flushDelayRemaining;
        private string _flushStatus;

        private IOnlineSessionService _onlineService;
        private IOnlineSessionHandle _onlineHandle;
        private CancellationTokenSource _onlineCts;
        private int _connectionGeneration;

        public bool IsHost => _nm != null && _nm.IsHost;
        public bool IsGuest => _nm != null && _nm.IsClient && !_nm.IsHost;
        public bool IsListening => _nm != null && _nm.IsListening;
        public bool IsConnectedClient => _nm != null && _nm.IsConnectedClient;
        public bool IsPeerConnected => !_flushPending && IsListening && _hasRemotePeer;
        public bool IsOnlineTransport { get; private set; }
        public bool IsOnlineConnecting { get; private set; }
        public int ConnectionGeneration => _connectionGeneration;
        public string CurrentJoinCode { get; private set; } = string.Empty;
        public ulong RemoteClientId => _remoteClientId;
        public string StatusText { get; private set; } = "Offline";

        public event Action<string> OnStatusChanged;
        public event Action<string> OnJoinCodeChanged;
        public event Action OnPeerConnected;
        public event Action<string> OnPeerDisconnected;

        public event Action<ulong, HelloMessage> OnHello;
        public event Action<StartMessage> OnStart;
        public event Action<ulong, CastReqMessage> OnCastReq;
        public event Action<CmdMessage> OnCmd;
        public event Action<ulong, ReadyMessage> OnReady;
        public event Action<ulong, RematchMessage> OnRematch;
        public event Action<ulong, AbortMessage> OnAbort;

        private void Update()
        {
            if (!_flushPending)
            {
                return;
            }

            _flushDelayRemaining -= Time.unscaledDeltaTime;
            if (_flushDelayRemaining <= 0f)
            {
                Disconnect(_flushStatus ?? "Disconnected");
            }
        }

        private void OnDestroy()
        {
            Disconnect();
        }

        public void SetOnlineSessionService(IOnlineSessionService service)
        {
            _onlineService = service;
        }

        private IOnlineSessionService ResolveOnlineService()
        {
            return _onlineService ?? (_onlineService = new UnityOnlineSessionService());
        }

        public async Task<bool> HostOnlineAsync()
        {
            Disconnect("Starting online session...");
            int gen = _connectionGeneration;
            var cts = new CancellationTokenSource();
            _onlineCts = cts;
            IsOnlineTransport = true;
            IsOnlineConnecting = true;
            SetJoinCode(string.Empty);
            SetStatus("Signing in & creating Relay session...");

            try
            {
                IOnlineSessionHandle handle = await ResolveOnlineService().CreateRelaySessionAsync(this, cts.Token);
                if (this == null || cts.IsCancellationRequested || _onlineCts != cts || _connectionGeneration != gen)
                {
                    if (handle != null) await handle.LeaveOrDeleteAsync();
                    return false;
                }

                AttachOnlineHandle(handle, gen);
                IsOnlineConnecting = false;
                string code = handle != null ? (handle.Code ?? string.Empty) : string.Empty;
                SetJoinCode(code);
                SetStatus(string.IsNullOrEmpty(code)
                    ? "Hosting online Relay session. Waiting for opponent..."
                    : $"Session Code: {code} • Waiting for opponent...");
                return true;
            }
            catch (OperationCanceledException)
            {
                if (this != null && _onlineCts == cts && _connectionGeneration == gen)
                {
                    Disconnect("Cancelled");
                }
                return false;
            }
            catch (Exception ex)
            {
                string err = UnityOnlineSessionService.FormatErrorMessage(ex);
                if (this != null && _connectionGeneration == gen)
                {
                    Disconnect(err);
                }
                return false;
            }
        }

        public async Task<bool> JoinOnlineAsync(string joinCode)
        {
            string normalized = UnityOnlineSessionService.NormalizeJoinCode(joinCode);
            if (string.IsNullOrEmpty(normalized))
            {
                SetStatus("Enter a valid session join code.");
                return false;
            }

            Disconnect($"Joining online session {normalized}...");
            int gen = _connectionGeneration;
            var cts = new CancellationTokenSource();
            _onlineCts = cts;
            IsOnlineTransport = true;
            IsOnlineConnecting = true;
            SetJoinCode(normalized);
            SetStatus($"Signing in & joining {normalized}...");

            try
            {
                IOnlineSessionHandle handle = await ResolveOnlineService().JoinRelaySessionAsync(this, normalized, cts.Token);
                if (this == null || cts.IsCancellationRequested || _onlineCts != cts || _connectionGeneration != gen)
                {
                    if (handle != null) await handle.LeaveOrDeleteAsync();
                    return false;
                }

                AttachOnlineHandle(handle, gen);
                IsOnlineConnecting = false;
                SetStatus($"Connected to Relay session {normalized}.");
                return true;
            }
            catch (OperationCanceledException)
            {
                if (this != null && _onlineCts == cts && _connectionGeneration == gen)
                {
                    Disconnect("Cancelled");
                }
                return false;
            }
            catch (Exception ex)
            {
                string err = UnityOnlineSessionService.FormatErrorMessage(ex);
                if (this != null && _connectionGeneration == gen)
                {
                    Disconnect(err);
                }
                return false;
            }
        }

        public bool BeginRelayEndpoint(int generation, bool isHost, RelayServerData relayServerData)
        {
            if (_connectionGeneration != generation || (_onlineCts != null && _onlineCts.IsCancellationRequested))
            {
                return false;
            }

            ShutdownNetworkManagerOnly();
            EnsureNetworkManager(isHost ? "AAOH_OnlineHost" : "AAOH_OnlineGuest");

            if (!Application.isMobilePlatform)
            {
                Application.runInBackground = true;
            }

            _utp.SetRelayServerData(relayServerData);
            BindLifecycleCallbacks();

            bool started = isHost ? _nm.StartHost() : _nm.StartClient();
            if (!started)
            {
                ShutdownNetworkManagerOnly();
                return false;
            }

            RegisterNamedHandlers();
            return true;
        }

        public void HandleExternalSessionStop(int generation, string reason)
        {
            if (_connectionGeneration != generation || _shuttingDown || _flushPending)
            {
                return;
            }

            bool hadSessionOrConnecting = _hasRemotePeer || IsOnlineConnecting || _onlineHandle != null;
            Disconnect(string.IsNullOrWhiteSpace(reason) ? "Online session ended." : reason);
            if (hadSessionOrConnecting)
            {
                OnPeerDisconnected?.Invoke(StatusText);
            }
        }

        public bool HostLan(ushort port = DefaultLanPort)
        {
            Disconnect();
            EnsureNetworkManager("AAOH_NetHost");

            if (!Application.isMobilePlatform)
            {
                Application.runInBackground = true;
            }

            _utp.SetConnectionData("127.0.0.1", port, "0.0.0.0");
            BindLifecycleCallbacks();
            SetStatus($"Starting LAN host on port {port}...");

            if (!_nm.StartHost())
            {
                SetStatus($"Failed to start LAN host on port {port}.");
                Disconnect();
                return false;
            }

            RegisterNamedHandlers();
            SetStatus($"Hosting LAN on port {port}. Waiting for guest...");
            return true;
        }

        public bool JoinLan(string ipAddress, ushort port = DefaultLanPort)
        {
            Disconnect();
            string ip = string.IsNullOrWhiteSpace(ipAddress) ? "127.0.0.1" : ipAddress.Trim();
            EnsureNetworkManager("AAOH_NetGuest");

            if (!Application.isMobilePlatform)
            {
                Application.runInBackground = true;
            }

            _utp.SetConnectionData(ip, port);
            BindLifecycleCallbacks();
            SetStatus($"Connecting to {ip}:{port}...");

            if (!_nm.StartClient())
            {
                SetStatus($"Failed starting client for {ip}:{port}.");
                Disconnect();
                return false;
            }

            RegisterNamedHandlers();
            return true;
        }

        public void DisconnectAfterFlush(string status = "Disconnected", float delaySeconds = 0.08f)
        {
            if (_nm == null || !_nm.IsListening)
            {
                Disconnect(status);
                return;
            }

            _flushPending = true;
            _flushDelayRemaining = Mathf.Max(0.02f, delaySeconds);
            _flushStatus = status;
            SetStatus(status);
        }

        public void Disconnect(string status = "Disconnected")
        {
            _connectionGeneration++;
            _flushPending = false;
            _flushDelayRemaining = 0f;
            _flushStatus = null;
            IsOnlineConnecting = false;

            if (_onlineCts != null)
            {
                CancellationTokenSource cts = _onlineCts;
                _onlineCts = null;
                try { cts.Cancel(); } catch { }
                cts.Dispose();
            }

            IOnlineSessionHandle handleToRelease = _onlineHandle;
            _onlineHandle = null;

            ShutdownNetworkManagerOnly();

            if (handleToRelease != null)
            {
                _ = handleToRelease.LeaveOrDeleteAsync();
            }

            IsOnlineTransport = false;
            SetJoinCode(string.Empty);
            SetStatus(status);
        }

        private void ShutdownNetworkManagerOnly()
        {
            _shuttingDown = true;
            _hasRemotePeer = false;
            _remoteClientId = 0;

            if (_nm != null)
            {
                UnregisterNamedHandlers();
                UnbindLifecycleCallbacks();
                if (_nm.IsListening)
                {
                    _nm.Shutdown();
                }
            }

            if (_netManagerGo != null)
            {
                Destroy(_netManagerGo);
                _netManagerGo = null;
            }

            _nm = null;
            _utp = null;
            _handlersRegistered = false;
            _shuttingDown = false;
        }

        private void AttachOnlineHandle(IOnlineSessionHandle handle, int generation)
        {
            _onlineHandle = handle;
            if (_onlineHandle != null)
            {
                _onlineHandle.SessionEndedExternally += reason => HandleExternalSessionStop(generation, reason);
            }
        }

        private void SetJoinCode(string code)
        {
            string normalized = UnityOnlineSessionService.NormalizeJoinCode(code);
            if (CurrentJoinCode == normalized) return;
            CurrentJoinCode = normalized;
            OnJoinCodeChanged?.Invoke(CurrentJoinCode);
        }

        // ------------------------------------------------------------------
        // Named Message Senders (ReliableSequenced)
        // ------------------------------------------------------------------

        public void SendHello(in HelloMessage msg) => SendToHost(NetMsgNames.Hello, in msg);
        public void SendCastReq(in CastReqMessage msg) => SendToHost(NetMsgNames.CastReq, in msg);
        public void SendReady(in ReadyMessage msg) => SendToHost(NetMsgNames.Ready, in msg);
        public void SendStart(in StartMessage msg) => SendToGuest(NetMsgNames.Start, in msg);
        public void SendCmd(in CmdMessage msg) => SendToGuest(NetMsgNames.Cmd, in msg);

        public void SendRematch(in RematchMessage msg)
        {
            if (IsHost) SendToGuest(NetMsgNames.Rematch, in msg);
            else if (IsGuest) SendToHost(NetMsgNames.Rematch, in msg);
        }

        public void SendAbort(in AbortMessage msg)
        {
            if (IsHost) SendToGuest(NetMsgNames.Abort, in msg);
            else if (IsGuest) SendToHost(NetMsgNames.Abort, in msg);
        }

        private void SendToHost<T>(string name, in T msg) where T : unmanaged, INetworkSerializable
        {
            if (_nm == null || !IsGuest || !_hasRemotePeer || _nm.CustomMessagingManager == null)
            {
                return;
            }
            NetMessageSerializer.Send(_nm.CustomMessagingManager, name, NetworkManager.ServerClientId, in msg);
        }

        private void SendToGuest<T>(string name, in T msg) where T : unmanaged, INetworkSerializable
        {
            if (_nm == null || !IsHost || !_hasRemotePeer || _nm.CustomMessagingManager == null)
            {
                return;
            }
            NetMessageSerializer.Send(_nm.CustomMessagingManager, name, _remoteClientId, in msg);
        }

        // ------------------------------------------------------------------
        // Internal NGO Initialization & Handlers
        // ------------------------------------------------------------------

        private void EnsureNetworkManager(string objectName)
        {
            _netManagerGo = new GameObject(objectName);
            _netManagerGo.SetActive(false);

            _nm = _netManagerGo.AddComponent<NetworkManager>();
            _utp = _netManagerGo.AddComponent<UnityTransport>();

            _nm.RunInBackground = false;
            _nm.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = _utp,
                EnableSceneManagement = false,
                ConnectionApproval = true,
                ForceSamePrefabs = false
            };

            _netManagerGo.SetActive(true);
            _nm.ConnectionApprovalCallback = HandleConnectionApproval;
        }

        private void HandleConnectionApproval(
            NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            if (request.ClientNetworkId == NetworkManager.ServerClientId)
            {
                response.Approved = true;
                response.CreatePlayerObject = false;
                return;
            }

            if (_hasRemotePeer && request.ClientNetworkId != _remoteClientId)
            {
                response.Approved = false;
                response.Reason = "Match is already full (1v1 max).";
                return;
            }

            response.Approved = true;
            response.CreatePlayerObject = false;
        }

        private void BindLifecycleCallbacks()
        {
            if (_nm == null) return;
            _nm.OnClientConnectedCallback += HandleClientConnected;
            _nm.OnClientDisconnectCallback += HandleClientDisconnected;
            _nm.OnServerStopped += HandleServerStopped;
            _nm.OnClientStopped += HandleClientStopped;
        }

        private void UnbindLifecycleCallbacks()
        {
            if (_nm == null) return;
            _nm.OnClientConnectedCallback -= HandleClientConnected;
            _nm.OnClientDisconnectCallback -= HandleClientDisconnected;
            _nm.OnServerStopped -= HandleServerStopped;
            _nm.OnClientStopped -= HandleClientStopped;
        }

        private void RegisterNamedHandlers()
        {
            if (_handlersRegistered || _nm == null || _nm.CustomMessagingManager == null) return;
            CustomMessagingManager cmm = _nm.CustomMessagingManager;

            cmm.RegisterNamedMessageHandler(NetMsgNames.Hello, HandleHelloMsg);
            cmm.RegisterNamedMessageHandler(NetMsgNames.Start, HandleStartMsg);
            cmm.RegisterNamedMessageHandler(NetMsgNames.CastReq, HandleCastReqMsg);
            cmm.RegisterNamedMessageHandler(NetMsgNames.Cmd, HandleCmdMsg);
            cmm.RegisterNamedMessageHandler(NetMsgNames.Ready, HandleReadyMsg);
            cmm.RegisterNamedMessageHandler(NetMsgNames.Rematch, HandleRematchMsg);
            cmm.RegisterNamedMessageHandler(NetMsgNames.Abort, HandleAbortMsg);
            _handlersRegistered = true;
        }

        private void UnregisterNamedHandlers()
        {
            if (!_handlersRegistered || _nm == null || _nm.CustomMessagingManager == null) return;
            CustomMessagingManager cmm = _nm.CustomMessagingManager;

            cmm.UnregisterNamedMessageHandler(NetMsgNames.Hello);
            cmm.UnregisterNamedMessageHandler(NetMsgNames.Start);
            cmm.UnregisterNamedMessageHandler(NetMsgNames.CastReq);
            cmm.UnregisterNamedMessageHandler(NetMsgNames.Cmd);
            cmm.UnregisterNamedMessageHandler(NetMsgNames.Ready);
            cmm.UnregisterNamedMessageHandler(NetMsgNames.Rematch);
            cmm.UnregisterNamedMessageHandler(NetMsgNames.Abort);
            _handlersRegistered = false;
        }

        private void HandleClientConnected(ulong clientId)
        {
            if (_nm == null) return;

            if (IsHost)
            {
                if (clientId == NetworkManager.ServerClientId) return;
                if (_hasRemotePeer && _remoteClientId != clientId)
                {
                    _nm.DisconnectClient(clientId, "Match is full (1v1 max).");
                    return;
                }

                _remoteClientId = clientId;
                _hasRemotePeer = true;
                SetStatus("Guest connected. Waiting for loadout handshake...");
                OnPeerConnected?.Invoke();
                return;
            }

            if (clientId == _nm.LocalClientId)
            {
                _remoteClientId = NetworkManager.ServerClientId;
                _hasRemotePeer = true;
                SetStatus("Connected to host.");
                OnPeerConnected?.Invoke();
            }
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            if (_shuttingDown || _flushPending || _nm == null) return;

            if (IsHost)
            {
                if (_hasRemotePeer && clientId == _remoteClientId)
                {
                    _hasRemotePeer = false;
                    _remoteClientId = 0;
                    SetStatus("Opponent disconnected.");
                    OnPeerDisconnected?.Invoke("Opponent disconnected.");
                }
                return;
            }

            if (clientId == _nm.LocalClientId || clientId == NetworkManager.ServerClientId)
            {
                string rawReason = _nm.DisconnectReason;
                string reason = !string.IsNullOrEmpty(rawReason) && !rawReason.StartsWith("[", StringComparison.Ordinal)
                    ? rawReason
                    : "Host disconnected.";
                _hasRemotePeer = false;
                _remoteClientId = 0;
                SetStatus(reason);
                OnPeerDisconnected?.Invoke(reason);
            }
        }

        private void HandleServerStopped(bool _)
        {
            if (_shuttingDown || _flushPending) return;
            bool hadPeer = _hasRemotePeer;
            _hasRemotePeer = false;
            _remoteClientId = 0;
            SetStatus("Host stopped.");
            if (hadPeer) OnPeerDisconnected?.Invoke("Host stopped.");
        }

        private void HandleClientStopped(bool _)
        {
            if (IsHost || _shuttingDown || _flushPending) return;
            bool hadPeer = _hasRemotePeer;
            _hasRemotePeer = false;
            _remoteClientId = 0;
            if (hadPeer)
            {
                SetStatus("Disconnected from host.");
                OnPeerDisconnected?.Invoke("Disconnected from host.");
            }
        }

        private void HandleHelloMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (_flushPending || !IsHost || !_hasRemotePeer || senderClientId != _remoteClientId) return;
            if (NetMessageSerializer.TryRead(reader, out HelloMessage msg))
            {
                OnHello?.Invoke(senderClientId, msg);
            }
        }

        private void HandleStartMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (_flushPending || IsHost || senderClientId != NetworkManager.ServerClientId) return;
            if (NetMessageSerializer.TryRead(reader, out StartMessage msg))
            {
                OnStart?.Invoke(msg);
            }
        }

        private void HandleCastReqMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (_flushPending || !IsHost || !_hasRemotePeer || senderClientId != _remoteClientId) return;
            if (NetMessageSerializer.TryRead(reader, out CastReqMessage msg))
            {
                OnCastReq?.Invoke(senderClientId, msg);
            }
        }

        private void HandleCmdMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (_flushPending || IsHost || senderClientId != NetworkManager.ServerClientId) return;
            if (NetMessageSerializer.TryRead(reader, out CmdMessage msg))
            {
                OnCmd?.Invoke(msg);
            }
        }

        private void HandleReadyMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (_flushPending || !IsHost || !_hasRemotePeer || senderClientId != _remoteClientId) return;
            if (NetMessageSerializer.TryRead(reader, out ReadyMessage msg))
            {
                OnReady?.Invoke(senderClientId, msg);
            }
        }

        private void HandleRematchMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (_flushPending) return;
            if (NetMessageSerializer.TryRead(reader, out RematchMessage msg))
            {
                OnRematch?.Invoke(senderClientId, msg);
            }
        }

        private void HandleAbortMsg(ulong senderClientId, FastBufferReader reader)
        {
            if (_flushPending) return;
            if (NetMessageSerializer.TryRead(reader, out AbortMessage msg))
            {
                OnAbort?.Invoke(senderClientId, msg);
            }
        }

        private void SetStatus(string text)
        {
            StatusText = text ?? string.Empty;
            OnStatusChanged?.Invoke(StatusText);
        }
    }
}
