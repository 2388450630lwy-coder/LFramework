using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Fantasy.Network;
using Fantasy.Network.Interface;
using Game.Core.Network;
using Game.Logger;
using Channel = Game.Logger.Channel;

namespace Game.Core
{
    public sealed class NetWorkManager : GameSingleObject<NetWorkManager>
    {
        private readonly FantasyNetworkRuntime _runtime = new();
        private NetworkGateSettings _settings = new();
        private UniTaskCompletionSource<bool> _initialization;
        private ConnectionAttempt _connection;
        private Session _session;
        private bool _isFantasyReady;

        public NetworkConnectionState State { get; private set; } = NetworkConnectionState.Uninitialized;
        public bool IsPaused { get; private set; }
        public bool IsConnected => State == NetworkConnectionState.Connected && _session != null && !_session.IsDisposed;
        public Session Session => _session;
        public RpcCaller RpcCaller { get; private set; }

        protected override void OnInit()
        {
            RpcCaller = new RpcCaller(_settings.RpcTimeoutSeconds) { ProtocolLogging = _settings.ProtocolLogging };
            EnsureFantasyReadyAsync().Forget(LogAsyncFailure);
        }

        protected override void OnRelease()
        {
            if (State == NetworkConnectionState.Disposed)
                return;

            EndConnection(NetworkStateChangeReason.Shutdown, true);
            RpcCaller?.Dispose();
            _runtime.Dispose();
            _isFantasyReady = false;
            _initialization?.TrySetCanceled();
        }

        protected override void OnUpdate()
        {
            if (_session != null && _session.IsDisposed)
                EndConnection(NetworkStateChangeReason.ConnectionLost, false);
            RpcCaller?.Update();
        }

        public override void OnApplicationPause(bool isPaused)
        {
            if (State == NetworkConnectionState.Disposed || IsPaused == isPaused)
                return;

            IsPaused = isPaused;
            if (isPaused)
                EndConnection(NetworkStateChangeReason.ApplicationPaused, true);

            EventManager.Instance?.BroadcastEvent(new ApplicationPausedChangedEvent(isPaused));
        }

        public void Configure(NetworkGateSettings settings)
        {
            ThrowIfDisposed();
            if (_connection != null)
                throw new InvalidOperationException("Disconnect before replacing network settings.");
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));

            settings.Validate();
            _settings = settings;
            if (RpcCaller != null)
            {
                RpcCaller.DefaultTimeout = settings.RpcTimeoutSeconds;
                RpcCaller.ProtocolLogging = settings.ProtocolLogging;
            }
        }

        public async UniTask<bool> EnsureFantasyReadyAsync(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            if (_isFantasyReady)
                return true;

            UniTaskCompletionSource<bool> initialization = _initialization;
            if (initialization == null)
            {
                initialization = new UniTaskCompletionSource<bool>();
                _initialization = initialization;
                ChangeState(NetworkConnectionState.Initializing, NetworkStateChangeReason.InitializationStarted);
                InitializeFantasyAsync(initialization).Forget(LogAsyncFailure);
            }

            return await initialization.Task.AttachExternalCancellation(cancellationToken);
        }

        public async UniTask<bool> ConnectGateAsync(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            if (IsPaused)
                return false;
            if (IsConnected)
                return true;

            ConnectionAttempt connection = _connection;
            if (connection == null)
            {
                connection = new ConnectionAttempt();
                _connection = connection;
                ConnectInternalAsync(connection).Forget(LogAsyncFailure);
            }

            return await connection.Completion.Task.AttachExternalCancellation(cancellationToken);
        }

        public void Disconnect()
        {
            if (State != NetworkConnectionState.Disposed)
                EndConnection(NetworkStateChangeReason.ManualDisconnect, true);
        }

        public UniTask<bool> ReconnectGateAsync(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            if (IsPaused)
                return UniTask.FromResult(false);

            Disconnect();
            return ConnectGateAsync(cancellationToken);
        }

        public void Send<TMessage>(TMessage message) where TMessage : IMessage
        {
            ThrowIfDisposed();
            if (message == null)
                throw new ArgumentNullException(nameof(message));
            if (message is IRequest || message is IResponse)
                throw new ArgumentException("Send accepts ordinary messages, not RPC requests or responses.", nameof(message));
            if (!IsConnected)
                throw new InvalidOperationException("Network client is not connected.");

            if (_settings.ProtocolLogging)
                GameLogger.Log($"Network Send. Session={_session.RuntimeId}, OpCode={message.OpCode()}", Channel.NetWork);
            _session.Send(message);
        }

        public NetworkSnapshot GetSnapshot()
        {
            return new NetworkSnapshot(State, IsPaused, _settings.RemoteAddress, IsConnected ? _session.RuntimeId : 0,
                RpcCaller, IsConnected ? _runtime.GetPingMilliseconds(_session) : null);
        }

        private async UniTask InitializeFantasyAsync(UniTaskCompletionSource<bool> completion)
        {
            bool isReady = false;
            try
            {
                isReady = await _runtime.InitializeAsync();
            }
            catch (Exception error)
            {
                GameLogger.LogError($"Network Initialize failed. Error={error}", Channel.NetWork);
            }

            if (State == NetworkConnectionState.Disposed)
                return;

            _isFantasyReady = isReady;
            if (!isReady)
                _initialization = null;
            if (State == NetworkConnectionState.Initializing || !isReady)
                ChangeState(NetworkConnectionState.Disconnected, isReady
                    ? NetworkStateChangeReason.Initialized : NetworkStateChangeReason.InitializationFailed);
            completion.TrySetResult(isReady);
        }

        private async UniTask ConnectInternalAsync(ConnectionAttempt attempt)
        {
            try
            {
                if (!await EnsureFantasyReadyAsync())
                {
                    FinishFailedAttempt(attempt, NetworkStateChangeReason.InitializationFailed);
                    return;
                }
                if (_connection != attempt)
                    return;

                ChangeState(NetworkConnectionState.Connecting, NetworkStateChangeReason.ConnectionStarted);
                if (_connection != attempt)
                    return;

                Session session = _runtime.Connect(_settings, () => OnConnected(attempt),
                    () => FinishFailedAttempt(attempt, NetworkStateChangeReason.ConnectionFailed),
                    () => OnConnectionClosed(attempt));
                if (_connection != attempt)
                {
                    session?.Dispose();
                    return;
                }

                attempt.Session = session;
                if (session == null)
                    FinishFailedAttempt(attempt, NetworkStateChangeReason.ConnectionFailed);
                else if (attempt.HasConnected)
                    OnConnected(attempt);
            }
            catch (OperationCanceledException) when (_connection != attempt)
            {
                // Disconnect/Release 已完成本次等待，不将生命周期取消记成连接失败。
            }
            catch (Exception error)
            {
                GameLogger.LogError($"Network Connect failed. Address={_settings.RemoteAddress}, Error={error}", Channel.NetWork);
                FinishFailedAttempt(attempt, NetworkStateChangeReason.ConnectionFailed);
            }
        }

        private void OnConnected(ConnectionAttempt attempt)
        {
            if (_connection != attempt || attempt.Completion.Task.Status.IsCompleted())
                return;

            attempt.HasConnected = true;
            if (attempt.Session == null)
                return;
            if (attempt.Session.IsDisposed)
            {
                FinishFailedAttempt(attempt, NetworkStateChangeReason.ConnectionFailed);
                return;
            }

            _session = attempt.Session;
            _runtime.StartHeartbeat(_session, _settings);
            ChangeState(NetworkConnectionState.Connected, NetworkStateChangeReason.Connected);
            attempt.Completion.TrySetResult(true);
        }

        private void OnConnectionClosed(ConnectionAttempt attempt)
        {
            if (_connection != attempt)
                return;

            if (State == NetworkConnectionState.Connected)
                EndConnection(NetworkStateChangeReason.ConnectionLost, false);
            else
                FinishFailedAttempt(attempt, NetworkStateChangeReason.ConnectionLost);
        }

        private void FinishFailedAttempt(ConnectionAttempt attempt, NetworkStateChangeReason reason)
        {
            if (_connection != attempt)
                return;

            _connection = null;
            _session = null;
            attempt.Session?.Dispose();
            ChangeState(NetworkConnectionState.Disconnected, reason);
            attempt.Completion.TrySetResult(false);
        }

        private void EndConnection(NetworkStateChangeReason reason, bool cancelAttempt)
        {
            ConnectionAttempt connection = _connection;
            _connection = null;
            Session session = _session ?? connection?.Session;
            _session = null;
            NetworkConnectionState previousState = State;
            State = reason == NetworkStateChangeReason.Shutdown
                ? NetworkConnectionState.Disposed : NetworkConnectionState.Disconnected;
            RpcCaller?.Clear();
            session?.Dispose();
            if (cancelAttempt)
                connection?.Completion.TrySetCanceled();
            else
                connection?.Completion.TrySetResult(false);
            PublishState(previousState, reason);
        }

        private void ChangeState(NetworkConnectionState state, NetworkStateChangeReason reason)
        {
            NetworkConnectionState previousState = State;
            State = state;
            PublishState(previousState, reason);
        }

        private void PublishState(NetworkConnectionState previousState, NetworkStateChangeReason reason)
        {
            if (previousState == State && reason != NetworkStateChangeReason.InitializationFailed)
                return;

            GameLogger.Log($"Network State. {previousState}->{State}, Reason={reason}, Address={_settings.RemoteAddress}", Channel.NetWork);
            EventManager.Instance?.BroadcastEvent(new NetworkStateChangedEvent(previousState, State, reason));
        }

        private void ThrowIfDisposed()
        {
            if (State == NetworkConnectionState.Disposed)
                throw new ObjectDisposedException(nameof(NetWorkManager));
        }

        private static void LogAsyncFailure(Exception error)
        {
            if (error is not OperationCanceledException)
                GameLogger.LogError($"Network asynchronous operation failed. Error={error}", Channel.NetWork);
        }

        private sealed class ConnectionAttempt
        {
            public readonly UniTaskCompletionSource<bool> Completion = new();
            public Session Session;
            public bool HasConnected;
        }
    }
}
