using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Fantasy;
using Fantasy.Network;
using Game.Core.Network;
using Game.Logger;

namespace Game.Core
{
    public sealed class NetWorkManager : GameSingleObject<NetWorkManager>
    {
        private Fantasy.Scene _fantasyScene;
        private Session _session;
        private UniTask _initializeTask;
        private UniTask<bool> _connectTask;
        private bool _isFantasyReady;
        private bool _isConnected;
        private bool _isConnecting;

        public bool IsConnected => _isConnected && _session != null;
        public Session Session => _session;
        public RpcCaller RpcCaller { get; private set; }

        protected override void OnInit()
        {
            RpcCaller = new RpcCaller();
            _initializeTask = InitializeFantasyAsync().Preserve();
            ConnectGateAsync().Forget();
        }

        protected override void OnRelease()
        {
            _isConnected = false;
            _session = null;
            RpcCaller.Dispose();
            RpcCaller = null;
            _fantasyScene?.Dispose();
            _fantasyScene = null;
            _isFantasyReady = false;
        }

        protected override void OnUpdate()
        {
            RpcCaller.Update();
        }

        public async UniTask<bool> EnsureFantasyReadyAsync(CancellationToken cancellationToken = default)
        {
            await _initializeTask.AttachExternalCancellation(cancellationToken);
            return _isFantasyReady;
        }

        public async UniTask<bool> ConnectGateAsync(CancellationToken cancellationToken = default)
        {
            if (IsConnected)
                return true;

            if (!_isConnecting)
            {
                _isConnecting = true;
                _connectTask = ConnectGateInternalAsync().Preserve();
            }

            return await _connectTask.AttachExternalCancellation(cancellationToken);
        }

        private async UniTask<bool> ConnectGateInternalAsync()
        {
            try
            {
                if (!await EnsureFantasyReadyAsync())
                    return false;

                var connectCompletion = new UniTaskCompletionSource<bool>();
                _session = BeginGateConnect(connectCompletion);
                if (_session == null)
                    return false;

                return await connectCompletion.Task;
            }
            finally
            {
                _isConnecting = false;
            }
        }

        private Session BeginGateConnect(UniTaskCompletionSource<bool> connectCompletion)
        {
            Session session = _fantasyScene.Connect(
                NetworkGateSettings.DefaultRemoteAddress,
                NetworkProtocolType.TCP,
                () => OnGateConnectSuccess(connectCompletion),
                () => OnGateConnectFailed(connectCompletion),
                OnGateDisconnected,
                isHttps: false,
                connectTimeout: NetworkGateSettings.ConnectTimeoutMs);

            if (session != null)
                return session;

            GameLogger.LogError("NetWorkManager Connect returned null session.", Game.Logger.Channel.NetWork);
            connectCompletion.TrySetResult(false);
            return null;
        }

        private void OnGateConnectSuccess(UniTaskCompletionSource<bool> connectCompletion)
        {
            _isConnected = true;
            GameLogger.Log(
                $"NetWorkManager connected. Address={NetworkGateSettings.DefaultRemoteAddress}",
                Game.Logger.Channel.NetWork);
            connectCompletion.TrySetResult(true);
        }

        private void OnGateConnectFailed(UniTaskCompletionSource<bool> connectCompletion)
        {
            _isConnected = false;
            GameLogger.LogError(
                $"NetWorkManager connect failed. Address={NetworkGateSettings.DefaultRemoteAddress}",
                Game.Logger.Channel.NetWork);
            connectCompletion.TrySetResult(false);
        }

        private void OnGateDisconnected()
        {
            _isConnected = false;
            _session = null;
            RpcCaller?.Clear();
            GameLogger.LogWarning("NetWorkManager disconnected from gate.", Game.Logger.Channel.NetWork);
        }

        private async UniTask InitializeFantasyAsync()
        {
            try
            {
                await Fantasy.Platform.Unity.Entry.Initialize();
                _fantasyScene = await Fantasy.Scene.Create(SceneRuntimeMode.MainThread);
                _isFantasyReady = true;
                GameLogger.Log("NetWorkManager Fantasy runtime initialized.", Game.Logger.Channel.NetWork);
            }
            catch (Exception ex)
            {
                _isFantasyReady = false;
                GameLogger.LogError($"NetWorkManager Fantasy initialize failed. Error={ex}", Game.Logger.Channel.NetWork);
            }
        }
    }
}
