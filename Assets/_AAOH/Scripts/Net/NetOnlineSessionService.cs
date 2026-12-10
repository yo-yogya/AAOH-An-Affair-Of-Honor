using System;
using System.Threading;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace AAOH.Net
{
    public interface IOnlineSessionHandle
    {
        string Code { get; }
        bool IsHost { get; }
        event Action<string> SessionEndedExternally;
        Task LeaveOrDeleteAsync();
    }

    public interface IOnlineSessionService
    {
        Task<IOnlineSessionHandle> CreateRelaySessionAsync(NetConnection connection, CancellationToken cancellationToken);
        Task<IOnlineSessionHandle> JoinRelaySessionAsync(NetConnection connection, string joinCode, CancellationToken cancellationToken);
    }

    /// <summary>
    /// Unity Gaming Services implementation using Core + Anonymous Auth + Multiplayer Sessions (.WithRelayNetwork()).
    /// </summary>
    public sealed class UnityOnlineSessionService : IOnlineSessionService
    {
        private sealed class NetRelayNetworkHandler : INetworkHandler
        {
            private readonly NetConnection _connection;
            private readonly int _generation;

            public NetRelayNetworkHandler(NetConnection connection, int generation)
            {
                _connection = connection;
                _generation = generation;
            }

            public async Task StartAsync(NetworkConfiguration configuration)
            {
                await StartAsync(configuration, CancellationToken.None);
            }

            public async Task StartAsync(NetworkConfiguration configuration, CancellationToken cancellationToken)
            {
                if (_connection == null || _connection.ConnectionGeneration != _generation)
                {
                    throw new OperationCanceledException(cancellationToken);
                }

                if (configuration.Type != NetworkType.Relay)
                {
                    throw new SessionException(
                        $"Expected Relay network configuration, got {configuration.Type}.",
                        SessionError.InvalidNetworkConfig,
                        null);
                }

                bool isHost = configuration.Role != NetworkRole.Client;
                if (!_connection.BeginRelayEndpoint(_generation, isHost, configuration.RelayServerData))
                {
                    throw new SessionException(
                        "Failed starting Netcode NetworkManager with Relay configuration.",
                        SessionError.NetworkManagerStartFailed,
                        null);
                }

                using var linked = CancellationTokenSource.CreateLinkedTokenSource(
                    cancellationToken, Application.exitCancellationToken);

                while (!isHost &&
                       _connection != null &&
                       _connection.ConnectionGeneration == _generation &&
                       _connection.IsListening &&
                       !_connection.IsConnectedClient)
                {
                    linked.Token.ThrowIfCancellationRequested();
                    await Task.Yield();
                }

                if (!isHost &&
                    (_connection == null ||
                     _connection.ConnectionGeneration != _generation ||
                     !_connection.IsListening ||
                     !_connection.IsConnectedClient))
                {
                    throw new SessionException(
                        "Failed to connect to Relay host.",
                        SessionError.NetworkManagerStartFailed,
                        null);
                }
            }

            public Task StopAsync()
            {
                if (_connection != null && _connection.ConnectionGeneration == _generation)
                {
                    _connection.HandleExternalSessionStop(_generation, "Online session disconnected.");
                }
                return Task.CompletedTask;
            }
        }

        private sealed class UnityOnlineSessionHandle : IOnlineSessionHandle
        {
            private readonly ISession _session;
            private readonly IHostSession _hostSession;
            private readonly bool _isHost;
            private bool _closingLocally;
            private bool _disposed;

            public string Code => _session != null ? NormalizeJoinCode(_session.Code) : string.Empty;
            public bool IsHost => _isHost;

            public event Action<string> SessionEndedExternally;

            public UnityOnlineSessionHandle(ISession session, bool isHost)
            {
                _session = session;
                _isHost = isHost;
                _hostSession = isHost ? (session as IHostSession ?? session?.AsHost()) : null;

                if (_session != null)
                {
                    _session.Deleted += HandleDeleted;
                    _session.RemovedFromSession += HandleRemoved;
                }
            }

            public async Task LeaveOrDeleteAsync()
            {
                if (_disposed) return;
                _disposed = true;
                _closingLocally = true;

                if (_session != null)
                {
                    _session.Deleted -= HandleDeleted;
                    _session.RemovedFromSession -= HandleRemoved;

                    try
                    {
                        if (_isHost && _hostSession != null)
                        {
                            await _hostSession.DeleteAsync();
                        }
                        else
                        {
                            await _session.LeaveAsync();
                        }
                    }
                    catch
                    {
                        // Session may already be expired/deleted on backend; safe during teardown.
                    }
                }
            }

            private void HandleDeleted()
            {
                if (_closingLocally || _disposed) return;
                SessionEndedExternally?.Invoke("Online session closed.");
            }

            private void HandleRemoved()
            {
                if (_closingLocally || _disposed) return;
                SessionEndedExternally?.Invoke("Removed from online session.");
            }
        }

        public async Task<IOnlineSessionHandle> CreateRelaySessionAsync(
            NetConnection connection,
            CancellationToken cancellationToken)
        {
            if (connection == null) throw new ArgumentNullException(nameof(connection));

            await EnsureServicesAndAuthAsync(cancellationToken);

            var handler = new NetRelayNetworkHandler(connection, connection.ConnectionGeneration);
            var options = new SessionOptions
            {
                MaxPlayers = 2,
                IsPrivate = true
            }
            .WithRelayNetwork()
            .WithNetworkHandler(handler);

            IHostSession session = await MultiplayerService.Instance.CreateSessionAsync(options, cancellationToken);
            return new UnityOnlineSessionHandle(session, isHost: true);
        }

        public async Task<IOnlineSessionHandle> JoinRelaySessionAsync(
            NetConnection connection,
            string joinCode,
            CancellationToken cancellationToken)
        {
            if (connection == null) throw new ArgumentNullException(nameof(connection));

            string normalized = NormalizeJoinCode(joinCode);
            if (string.IsNullOrEmpty(normalized))
            {
                throw new SessionException("Please enter a valid session join code.", SessionError.InvalidSessionIdentifier, null);
            }

            await EnsureServicesAndAuthAsync(cancellationToken);

            var handler = new NetRelayNetworkHandler(connection, connection.ConnectionGeneration);
            var options = new JoinSessionOptions()
                .WithNetworkHandler(handler);

            ISession session = await MultiplayerService.Instance.JoinSessionByCodeAsync(normalized, options, cancellationToken);
            return new UnityOnlineSessionHandle(session, isHost: false);
        }

        public static string NormalizeJoinCode(string rawCode)
        {
            return string.IsNullOrWhiteSpace(rawCode) ? string.Empty : ToUpperInvariantFixedLength(rawCode.Trim());
        }

        public static bool AreJoinCodesEqual(string a, string b)
        {
            string normA = NormalizeJoinCode(a);
            string normB = NormalizeJoinCode(b);
            return !string.IsNullOrEmpty(normA) && string.Equals(normA, normB, StringComparison.OrdinalIgnoreCase);
        }

        internal static string ToUpperInvariantFixedLength(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            char[] chars = null;
            for (int i = 0; i < value.Length; i++)
            {
                char ch = value[i];
                char upper = char.ToUpperInvariant(ch);
                if (upper != ch && chars == null)
                {
                    chars = value.ToCharArray();
                }

                if (chars != null)
                {
                    chars[i] = upper;
                }
            }

            return chars != null ? new string(chars) : value;
        }

        public static string FormatErrorMessage(Exception ex)
        {
            if (ex == null) return "Online connection failed.";

            Exception root = ex is AggregateException agg && agg.InnerException != null ? agg.InnerException : ex;

            if (root is SessionException se)
            {
                switch (se.Error)
                {
                    case SessionError.SessionNotFound:
                    case SessionError.InvalidSessionIdentifier:
                        return "Session join code not found or expired.";
                    case SessionError.SessionDeleted:
                        return "Online session was closed.";
                    case SessionError.RateLimitExceeded:
                        return "Too many requests. Wait a moment and retry.";
                    case SessionError.QoSMeasurementFailed:
                        return "Relay region quality check failed. Check network connection.";
                    case SessionError.NotAuthorized:
                        return "Not authorized for Unity Multiplayer Services.";
                }
                return string.IsNullOrWhiteSpace(se.Message) ? $"Session error ({se.Error})." : se.Message;
            }

            if (root is ServicesInitializationException)
            {
                if (string.IsNullOrWhiteSpace(Application.cloudProjectId))
                {
                    return "Online requires linking Unity Cloud project & enabling Relay/Multiplayer Services.";
                }
                return $"Cloud services initialization failed: {root.Message}";
            }

            if (root is AuthenticationException)
            {
                return $"Cloud sign-in failed: {root.Message}";
            }

            if (root is RequestFailedException rfe)
            {
                return $"Unity Cloud request failed ({rfe.ErrorCode}): {rfe.Message}";
            }

            return string.IsNullOrWhiteSpace(root.Message) ? "Online connection failed." : root.Message;
        }

        private static async Task EnsureServicesAndAuthAsync(CancellationToken cancellationToken)
        {
            if (Application.internetReachability == NetworkReachability.NotReachable)
            {
                throw new ServicesInitializationException("No internet connection detected.");
            }

            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                await UnityServices.InitializeAsync();
            }
            else
            {
                while (UnityServices.State == ServicesInitializationState.Initializing)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await Task.Yield();
                }
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }

            cancellationToken.ThrowIfCancellationRequested();
        }
    }
}
