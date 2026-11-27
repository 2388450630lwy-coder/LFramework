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

        private readonly Dictionary<string, SceneHandle> _additiveScenes = new();
        private readonly ISceneOperationHost _host;
        private readonly string _packageName = ResourceManager.DefaultPackageName;

        public SceneLoadExecutor(ISceneOperationHost host)
        {
            _host = host;
        }

        public async UniTask<bool> LoadAsync(string sceneLocation, SceneLoadMode mode, SceneLoadOptions options,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(sceneLocation))
            {
                GameLogger.LogError("SceneLoadExecutor.LoadAsync failed, sceneLocation is null or empty.", LogChannel.Resource);
                return false;
            }

            ResourcePackage package = YooAssets.GetPackage(_packageName);
            if (package == null)
            {
                _host.BroadcastLoadFailed(sceneLocation, $"Resource package not found. Package={_packageName}");
                return false;
            }

            bool isAdditive = mode == SceneLoadMode.Additive;
            string assetPath = package.GetAssetInfo(sceneLocation).AssetPath;
            if (isAdditive && SceneManager.GetSceneByPath(assetPath).isLoaded)
            {
                _host.BroadcastLoadFailed(sceneLocation, "Scene is already loaded.");
                return false;
            }

            options ??= new SceneLoadOptions();
            _host.BroadcastLoadStart(sceneLocation, mode);

            float preloadWeight = GetEffectivePreloadWeight(options);
            float sceneWeight = GetEffectiveSceneWeight(options, preloadWeight);

            if (!await RunPreloadAsync(sceneLocation, options, preloadWeight, cancellationToken))
                return false;

            cancellationToken.ThrowIfCancellationRequested();
            LoadSceneMode unityMode = isAdditive ? LoadSceneMode.Additive : LoadSceneMode.Single;
            SceneHandle handle = package.LoadSceneAsync(sceneLocation, unityMode);
            while (!handle.IsDone)
            {
                float progress = preloadWeight + sceneWeight * handle.Progress;
                ReportSceneProgress(sceneLocation, Mathf.Clamp01(progress));
                await UniTask.Yield();
            }

            if (handle.Status != EOperationStatus.Succeed)
            {
                _host.BroadcastLoadFailed(sceneLocation, handle.LastError);
                handle.Release();
                return false;
            }

            if (isAdditive)
            {
                _additiveScenes[sceneLocation] = handle;
                if (options.ActivateOnLoad)
                    handle.ActivateScene();
            }
            else
            {
                _additiveScenes.Clear();
            }

            // Unity 卸载场景时，YooAsset 会释放对应的加载句柄。
            ReportSceneProgress(sceneLocation, CompletedLoadProgress);
            Scene scene = handle.SceneObject;
            _host.BroadcastLoadSucceed(new SceneRuntimeInfo(sceneLocation, scene, scene == SceneManager.GetActiveScene(),
                Time.unscaledTime));
            return true;
        }

        public async UniTask<bool> UnloadAsync(string sceneLocation)
        {
            if (string.IsNullOrEmpty(sceneLocation) || !_additiveScenes.TryGetValue(sceneLocation, out SceneHandle handle))
                return false;

            if (!handle.IsValid || !handle.SceneObject.isLoaded)
            {
                _additiveScenes.Remove(sceneLocation);
                return false;
            }

            UnloadSceneOperation operation = handle.UnloadAsync();
            await operation.ToUniTask();
            if (operation.Status != EOperationStatus.Succeed)
            {
                GameLogger.LogError($"SceneLoadExecutor.UnloadAsync failed. Location={sceneLocation}, Error={operation.Error}",
                    LogChannel.Resource);
                return false;
            }

            _additiveScenes.Remove(sceneLocation);
            return true;
        }

        private async UniTask<bool> RunPreloadAsync(string sceneLocation, SceneLoadOptions options, float preloadWeight, CancellationToken cancellationToken)
        {
            IReadOnlyList<string> locations = options.PreloadLocations;
            if (locations == null || locations.Count == 0)
                return true;

            if (ResourceManager.Instance == null)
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
                await ResourceManager.Instance.PreloadAsync(locations, ResourceManager.DefaultPackageName, cancellationToken);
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

        private void ReportPreloadProgress(string sceneLocation, float normalizedProgress)
        {
            _host.BroadcastProgress(new SceneLoadProgress(normalizedProgress, SceneLoadPhase.Preload, sceneLocation));
        }

        private void ReportSceneProgress(string sceneLocation, float normalizedProgress)
        {
            _host.BroadcastProgress(new SceneLoadProgress(normalizedProgress, SceneLoadPhase.Scene, sceneLocation));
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
