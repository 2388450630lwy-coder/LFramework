using System;
using System.Reflection;
using System.Threading;
using Cysharp.Threading.Tasks;
using Fantasy;
using Fantasy.Helper;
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
        private bool _isFantasyReady;
        private bool _isConnected;

        public bool IsConnected => _isConnected && _session != null;
        public Session Session => _session;

        protected override void OnInit()
        {
            _initializeTask = InitializeFantasyAsync();
        }

        protected override void OnRelease()
        {
            _isConnected = false;
            _session = null;
            _fantasyScene?.Dispose();
            _fantasyScene = null;
            _isFantasyReady = false;
        }

        protected override void OnUpdate()
        {
        }

        public async UniTask<bool> EnsureFantasyReadyAsync(CancellationToken cancellationToken = default)
        {
            await _initializeTask.AttachExternalCancellation(cancellationToken);
            return _isFantasyReady;
        }

        public async UniTask<bool> ConnectGateAsync(CancellationToken cancellationToken = default)
        {
            if (!await EnsureFantasyReadyAsync(cancellationToken))
                return false;

            if (IsConnected)
                return true;

            var connectCompletion = new UniTaskCompletionSource<bool>();
            _session = BeginGateConnect(connectCompletion);
            if (_session == null)
                return false;

            return await connectCompletion.Task.AttachExternalCancellation(cancellationToken);
        }

        public async UniTask<G2C_Login> LoginAsync(string account, string password,
            CancellationToken cancellationToken = default)
        {
            if (!await ConnectGateAsync(cancellationToken))
                throw new InvalidOperationException("Failed to connect to gate.");

            if (_session == null)
                throw new InvalidOperationException("Session is not available.");

            G2C_Login response = await _session.C2G_Login(account, password);
            if (response.ErrorCode != 0)
            {
                GameLogger.LogWarning($"NetWorkManager login failed. Account={account}, ErrorCode={response.ErrorCode}",
                    Game.Logger.Channel.NetWork);
            }
            else
            {
                GameLogger.Log($"NetWorkManager login success. Account={account}", Game.Logger.Channel.NetWork);
            }

            return response;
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
            GameLogger.LogWarning("NetWorkManager disconnected from gate.", Game.Logger.Channel.NetWork);
        }

        private async UniTask InitializeFantasyAsync()
        {
            try
            {
                EnsureHotUpdateAssembliesRegistered();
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

        private static void EnsureHotUpdateAssembliesRegistered()
        {
            const string logicAssemblyName = "Assembly-CSharp";
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (!string.Equals(assembly.GetName().Name, logicAssemblyName, StringComparison.Ordinal))
                    continue;

                assembly.EnsureLoaded();
                GameLogger.Log($"NetWorkManager EnsureLoaded: {assembly.GetName().Name}", Game.Logger.Channel.NetWork);
            }
        }
    }
}
