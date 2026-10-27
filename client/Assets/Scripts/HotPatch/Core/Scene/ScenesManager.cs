using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core.Internal;
using Game.Logger;
using LogChannel = Game.Logger.Channel;
using UnityEngine.SceneManagement;
using YooAsset;

namespace Game.Core
{
    public sealed class ScenesManager : GameSingleObject<ScenesManager>, ISceneOperationHost
    {
        private readonly SceneEntryRegistry _registry = new();
        private SceneLoadExecutor _executor;
        private bool _isBusy;

        public bool IsBusy
        {
            get { return _isBusy; }
        }

        protected override void OnInit()
        {
            _executor = new SceneLoadExecutor(_registry, this);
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
            _executor?.ReleaseAllSync();
            _executor = null;
            _registry.Clear();
            _isBusy = false;
        }

        public bool IsLoaded(string sceneLocation)
        {
            return _registry.Contains(sceneLocation);
        }

        public bool TryGetRuntimeInfo(string sceneLocation, out SceneRuntimeInfo info)
        {
            info = default;
            if (!_registry.TryGetEntry(sceneLocation, out SceneEntry entry))
                return false;

            Scene unityScene = entry.UnityScene;
            bool isActive = unityScene.IsValid() && SceneManager.GetActiveScene() == unityScene;
            info = new SceneRuntimeInfo(sceneLocation, unityScene, isActive, entry.LoadedAtUnscaledTime);
            return true;
        }

        public UniTask<bool> LoadAdditiveAsync(string sceneLocation, SceneLoadOptions options = null, CancellationToken cancellationToken = default)
        {
            if (_executor == null)
            {
                GameLogger.LogError("ScenesManager.LoadAdditiveAsync failed, manager is not initialized.", LogChannel.Resource);
                return UniTask.FromResult(false);
            }

            return RunExclusiveAsync(() => _executor.LoadAdditiveCoreAsync(sceneLocation, options, cancellationToken));
        }

        public UniTask<bool> UnloadAsync(string sceneLocation, CancellationToken cancellationToken = default)
        {
            if (_executor == null)
            {
                GameLogger.LogError("ScenesManager.UnloadAsync failed, manager is not initialized.", LogChannel.Resource);
                return UniTask.FromResult(false);
            }

            return RunExclusiveAsync(() => _executor.UnloadCoreAsync(sceneLocation, cancellationToken));
        }

        public UniTask<bool> SwitchAdditiveAsync(string fromLocation, string toLocation, SceneLoadOptions options = null, CancellationToken cancellationToken = default)
        {
            if (_executor == null)
            {
                GameLogger.LogError("ScenesManager.SwitchAdditiveAsync failed, manager is not initialized.", LogChannel.Resource);
                return UniTask.FromResult(false);
            }

            return RunExclusiveAsync(async () =>
            {
                if (string.IsNullOrEmpty(toLocation))
                {
                    GameLogger.LogError("ScenesManager.SwitchAdditiveAsync failed, toLocation is null or empty.", LogChannel.Resource);
                    return false;
                }

                if (!string.IsNullOrEmpty(fromLocation) && _registry.Contains(fromLocation))
                {
                    if (!await _executor.UnloadCoreAsync(fromLocation, cancellationToken))
                    {
                        PublishLoadFailed(toLocation, $"Failed to unload scene before switch. From={fromLocation}");
                        return false;
                    }
                }

                return await _executor.LoadAdditiveCoreAsync(toLocation, options, cancellationToken);
            });
        }

        public bool TrySetActiveScene(string sceneLocation)
        {
            if (!_registry.TryGetEntry(sceneLocation, out SceneEntry entry))
            {
                GameLogger.LogWarning($"ScenesManager.TrySetActiveScene failed, scene not loaded. Location={sceneLocation}", LogChannel.Resource);
                return false;
            }

            return SceneLoadExecutor.TryActivateEntry(entry);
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

        void ISceneOperationHost.BroadcastUnloaded(string sceneLocation)
        {
            TryBroadcastEvent(new SceneUnloadedEvent(sceneLocation));
        }

        private async UniTask<bool> RunExclusiveAsync(Func<UniTask<bool>> operation)
        {
            if (_isBusy)
            {
                GameLogger.LogWarning("ScenesManager.RunExclusiveAsync rejected, another scene operation is in progress.", LogChannel.Resource);
                return false;
            }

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

        private static void TryBroadcastEvent<TEvent>(TEvent eventData)
        {
            if (!EventManager.TryGetInstance(out EventManager eventManager))
                return;

            eventManager.BroadcastEvent(eventData);
        }
    }
}
