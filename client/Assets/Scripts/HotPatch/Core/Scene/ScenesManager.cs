using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core.Internal;
using Game.Logger;
using LogChannel = Game.Logger.Channel;
using YooAsset;

namespace Game.Core
{
    public sealed class ScenesManager : GameSingleObject<ScenesManager>, ISceneOperationHost
    {
        private SceneLoadExecutor _executor;
        private bool _isBusy;

        public bool IsBusy
        {
            get { return _isBusy; }
        }

        protected override void OnInit()
        {
            _executor = new SceneLoadExecutor(this);
            if (YooAssets.GetPackage(ResourceManager.DefaultPackageName) != null)
                return;

            GameLogger.LogWarning($"ScenesManager.OnInit default package not found. Package={ResourceManager.DefaultPackageName}", 
                LogChannel.Resource);
        }

        protected override void OnUpdate()
        {
        }

        protected override void OnRelease()
        {
            _executor = null;
            _isBusy = false;
        }

        public UniTask<bool> LoadSingleAsync(string sceneLocation, SceneLoadOptions options = null,
            CancellationToken cancellationToken = default)
        {
            return RunExclusiveAsync(() => _executor.LoadAsync(sceneLocation, SceneLoadMode.Single, options, cancellationToken));
        }

        public UniTask<bool> LoadAdditiveAsync(string sceneLocation, SceneLoadOptions options = null,
            CancellationToken cancellationToken = default)
        {
            return RunExclusiveAsync(() => _executor.LoadAsync(sceneLocation, SceneLoadMode.Additive, options,
                cancellationToken));
        }

        public UniTask<bool> UnloadAsync(string sceneLocation)
        {
            return RunExclusiveAsync(() => _executor.UnloadAsync(sceneLocation));
        }

        void ISceneOperationHost.BroadcastLoadStart(string sceneLocation, SceneLoadMode mode)
        {
            TryBroadcastEvent(new SceneLoadStartEvent(sceneLocation, mode));
        }

        void ISceneOperationHost.BroadcastProgress(SceneLoadProgress progress)
        {
            TryBroadcastEvent(new SceneLoadProgressEvent(progress));
        }

        void ISceneOperationHost.BroadcastLoadSucceed(SceneRuntimeInfo runtimeInfo)
        {
            TryBroadcastEvent(new SceneLoadSucceedEvent(runtimeInfo));
        }

        void ISceneOperationHost.BroadcastLoadFailed(string sceneLocation, string errorMessage)
        {
            PublishLoadFailed(sceneLocation, errorMessage);
        }

        private async UniTask<bool> RunExclusiveAsync(Func<UniTask<bool>> operation)
        {
            if (_executor == null || _isBusy)
                return false;

            _isBusy = true;
            try
            {
                return await operation();
            }
            finally
            {
                _isBusy = false;
            }
        }

        private void PublishLoadFailed(string sceneLocation, string errorMessage)
        {
            GameLogger.LogError($"ScenesManager scene load failed. Location={sceneLocation}, Error={errorMessage}", LogChannel.Resource);
            TryBroadcastEvent(new SceneLoadFailedEvent(sceneLocation, errorMessage));
        }

        private void TryBroadcastEvent<TEvent>(TEvent eventData)
        {
            if (Instance == this)
                EventManager.Instance?.BroadcastEvent(eventData);
        }
    }
}
