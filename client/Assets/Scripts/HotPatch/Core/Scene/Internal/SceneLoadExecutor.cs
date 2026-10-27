using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Logger;
using LogChannel = Game.Logger.Channel;
using UnityEngine;
using UnityEngine.SceneManagement;
using YooAsset;
using SceneHandle = YooAsset.SceneHandle;

namespace Game.Core.Internal
{
    internal sealed class SceneLoadExecutor
    {
        private const float CompletedLoadProgress = 1f;

        private readonly SceneEntryRegistry _registry;
        private readonly ISceneOperationHost _host;
        private readonly string _packageName = ResourceManager.DefaultPackageName;

        public SceneLoadExecutor(SceneEntryRegistry registry, ISceneOperationHost host)
        {
            _registry = registry;
            _host = host;
        }

        public async UniTask<bool> LoadAdditiveCoreAsync(string sceneLocation, SceneLoadOptions options, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(sceneLocation))
            {
                GameLogger.LogError("SceneLoadExecutor.LoadAdditiveCoreAsync failed, sceneLocation is null or empty.", LogChannel.Resource);
                return false;
            }

            if (_registry.Contains(sceneLocation))
            {
                GameLogger.LogWarning($"SceneLoadExecutor.LoadAdditiveCoreAsync rejected, scene already loaded. Location={sceneLocation}", LogChannel.Resource);
                return false;
            }

            options ??= new SceneLoadOptions();
            _host.BroadcastLoadStart(sceneLocation, SceneLoadMode.Additive);

            float preloadWeight = GetEffectivePreloadWeight(options);
            float sceneWeight = GetEffectiveSceneWeight(options, preloadWeight);

            if (!await RunPreloadAsync(sceneLocation, options, preloadWeight, cancellationToken))
                return false;

            if (!await TryLoadAndRegisterSceneAsync(sceneLocation, options, preloadWeight, sceneWeight, cancellationToken))
                return false;

            return true;
        }

        public async UniTask<bool> UnloadCoreAsync(string sceneLocation, CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(sceneLocation))
            {
                GameLogger.LogError("SceneLoadExecutor.UnloadCoreAsync failed, sceneLocation is null or empty.", LogChannel.Resource);
                return false;
            }

            if (!_registry.TryGetEntry(sceneLocation, out SceneEntry entry))
            {
                GameLogger.LogWarning($"SceneLoadExecutor.UnloadCoreAsync ignored, scene not loaded. Location={sceneLocation}", LogChannel.Resource);
                return false;
            }

            if (!await UnloadEntryAsync(sceneLocation, entry, cancellationToken))
                return false;

            _host.BroadcastUnloaded(sceneLocation);
            return true;
        }

        public void ReleaseAllSync()
        {
            List<string> locations = _registry.GetLocationSnapshot();
            for (int i = 0; i < locations.Count; i++)
            {
                if (!_registry.TryGetEntry(locations[i], out SceneEntry entry))
                    continue;

                UnloadEntrySync(locations[i], entry);
            }

            _registry.Clear();
        }

        public static bool TryActivateEntry(SceneEntry entry)
        {
            SceneHandle handle = entry.Handle;
            if (handle != null && handle.IsValid && handle.ActivateScene())
                return true;

            Scene unityScene = entry.UnityScene;
            if (!unityScene.IsValid())
                return false;

            SceneManager.SetActiveScene(unityScene);
            return true;
        }

        private async UniTask<bool> TryLoadAndRegisterSceneAsync(
            string sceneLocation, SceneLoadOptions options, float preloadWeight, float sceneWeight, CancellationToken cancellationToken)
        {
            ResourcePackage package = YooAssets.GetPackage(_packageName);
            if (package == null)
            {
                _host.BroadcastLoadFailed(sceneLocation, $"Resource package not found. Package={_packageName}");
                return false;
            }

            SceneHandle handle = package.LoadSceneAsync(sceneLocation, LoadSceneMode.Additive, LocalPhysicsMode.None, suspendLoad: options.SuspendLoad);
            if (options.SuspendLoad && !handle.UnSuspend())
            {
                handle.Release();
                _host.BroadcastLoadFailed(sceneLocation, $"Failed to activate suspended scene load. Location={sceneLocation}");
                return false;
            }

            if (!await WaitForSceneHandleAsync(handle, sceneLocation, preloadWeight, sceneWeight, cancellationToken))
            {
                handle.Release();
                _host.BroadcastLoadFailed(sceneLocation, handle.LastError ?? "Scene load failed.");
                return false;
            }

            var entry = new SceneEntry
            {
                Handle = handle,
                UnityScene = handle.SceneObject,
                LoadedAtUnscaledTime = Time.unscaledTime,
            };

            if (!_registry.TryAdd(sceneLocation, entry))
            {
                handle.Release();
                _host.BroadcastLoadFailed(sceneLocation, "Scene registry rejected duplicate entry.");
                return false;
            }

            if (options.ActivateOnLoad)
                TryActivateEntry(entry);

            _host.BroadcastLoadSucceed(BuildRuntimeInfo(sceneLocation, entry));
            return true;
        }

        private async UniTask<bool> RunPreloadAsync(string sceneLocation, SceneLoadOptions options, float preloadWeight, CancellationToken cancellationToken)
        {
            IReadOnlyList<string> locations = options.PreloadLocations;
            if (locations == null || locations.Count == 0)
                return true;

            if (!ResourceManager.TryGetInstance(out ResourceManager resourceManager))
            {
                _host.BroadcastLoadFailed(sceneLocation, "ResourceManager is not available for scene preload.");
                return false;
            }

            for (int i = 0; i < locations.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (string.IsNullOrEmpty(locations[i]))
                    continue;

                float step = (i + 1) / (float)locations.Count;
                ReportPreloadProgress(sceneLocation, preloadWeight * step);
            }

            try
            {
                await resourceManager.PreloadAsync(locations, ResourceManager.DefaultPackageName, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _host.BroadcastLoadFailed(sceneLocation, $"Scene preload failed: {ex.Message}");
                return false;
            }

            ReportPreloadProgress(sceneLocation, preloadWeight);
            return true;
        }

        private async UniTask<bool> WaitForSceneHandleAsync(SceneHandle handle, string sceneLocation, 
            float preloadBase, float sceneWeight, CancellationToken cancellationToken)
        {
            while (!handle.IsDone)
            {
                cancellationToken.ThrowIfCancellationRequested();
                float normalized = preloadBase + sceneWeight * handle.Progress;
                ReportSceneProgress(sceneLocation, Mathf.Clamp01(normalized));
                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            await handle.ToUniTask(cancellationToken: cancellationToken);
            if (handle.Status != EOperationStatus.Succeed)
                return false;

            ReportSceneProgress(sceneLocation, CompletedLoadProgress);
            return true;
        }

        private async UniTask<bool> UnloadEntryAsync(string sceneLocation, SceneEntry entry, CancellationToken cancellationToken)
        {
            SceneHandle handle = entry.Handle;
            if (handle != null && handle.IsValid)
            {
                UnloadSceneOperation unloadOperation = handle.UnloadAsync();
                await unloadOperation.ToUniTask(cancellationToken: cancellationToken);
                if (unloadOperation.Status != EOperationStatus.Succeed)
                {
                    GameLogger.LogError($"SceneLoadExecutor.UnloadEntryAsync failed. Location={sceneLocation}, Error={unloadOperation.Error}", LogChannel.Resource);
                    return false;
                }
            }

            _registry.TryRemove(sceneLocation, out _);
            return true;
        }

        private void UnloadEntrySync(string sceneLocation, SceneEntry entry)
        {
            SceneHandle handle = entry.Handle;
            if (handle != null && handle.IsValid)
            {
                UnloadSceneOperation unloadOperation = handle.UnloadAsync();
                unloadOperation.WaitForAsyncComplete();
            }

            _registry.TryRemove(sceneLocation, out _);
        }

        private void ReportPreloadProgress(string sceneLocation, float normalizedProgress)
        {
            _host.BroadcastProgress(new SceneLoadProgress(normalizedProgress, SceneLoadPhase.Preload, sceneLocation));
        }

        private void ReportSceneProgress(string sceneLocation, float normalizedProgress)
        {
            _host.BroadcastProgress(new SceneLoadProgress(normalizedProgress, SceneLoadPhase.Scene, sceneLocation));
        }

        private static SceneRuntimeInfo BuildRuntimeInfo(string sceneLocation, SceneEntry entry)
        {
            Scene unityScene = entry.UnityScene;
            bool isActive = unityScene.IsValid() && SceneManager.GetActiveScene() == unityScene;
            return new SceneRuntimeInfo(sceneLocation, unityScene, isActive, entry.LoadedAtUnscaledTime);
        }

        private static float GetEffectivePreloadWeight(SceneLoadOptions options)
        {
            IReadOnlyList<string> locations = options.PreloadLocations;
            if (locations == null || locations.Count == 0)
                return 0f;

            return Mathf.Clamp01(options.PreloadWeight);
        }

        private static float GetEffectiveSceneWeight(SceneLoadOptions options, float preloadWeight)
        {
            if (preloadWeight <= 0f)
                return CompletedLoadProgress;

            float sceneWeight = options.SceneWeight;
            return Mathf.Clamp01(sceneWeight <= 0f ? CompletedLoadProgress - preloadWeight : sceneWeight);
        }
    }
}
