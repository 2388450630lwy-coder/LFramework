using System;
using Cysharp.Threading.Tasks;
using Fantasy;
using Fantasy.Network;

namespace Game.Core.Network
{
    internal sealed class FantasyNetworkRuntime : IDisposable
    {
        private static UniTask _entryInitialization;
        private static bool _hasEntryInitialization;
        private Scene _scene;
        private bool _isDisposed;

        public async UniTask<bool> InitializeAsync()
        {
            if (!_hasEntryInitialization)
            {
                _hasEntryInitialization = true;
                _entryInitialization = InitializeEntryAsync().Preserve();
            }

            await _entryInitialization;
            if (_isDisposed)
                return false;

            Scene scene = await Scene.Create(SceneRuntimeMode.MainThread);
            if (_isDisposed)
            {
                scene.Dispose();
                return false;
            }

            _scene = scene;
            return true;
        }

        public Session Connect(NetworkGateSettings settings, Action onSuccess, Action onFailure, Action onClosed)
        {
            // 此开关只控制项目元信息日志，不开启 Fantasy 完整 JSON 日志。
            return _scene.Connect(settings.RemoteAddress, NetworkProtocolType.TCP, onSuccess, onFailure, onClosed,
                isHttps: false, connectTimeout: settings.ConnectionTimeoutMs, enableReceiveMessageJsonLog: false);
        }

        public void StartHeartbeat(Session session, NetworkGateSettings settings)
        {
            if (session.GetComponent<SessionHeartbeatComponent>() != null)
                return;

            session.AddComponent<SessionHeartbeatComponent>().Start(settings.HeartbeatIntervalMs,
                settings.HeartbeatTimeoutMs, settings.HeartbeatCheckIntervalMs);
        }

        public int? GetPingMilliseconds(Session session)
        {
            return session.GetComponent<SessionHeartbeatComponent>()?.PingMilliseconds;
        }

        public void Dispose()
        {
            _isDisposed = true;
            _scene?.Dispose();
            _scene = null;
        }

        private static async UniTask InitializeEntryAsync()
        {
            try
            {
                await Fantasy.Platform.Unity.Entry.Initialize();
            }
            catch
            {
                _hasEntryInitialization = false;
                throw;
            }
        }
    }
}
