using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Core.Internal;
using Game.Logger;
using UnityEngine;

namespace Game.Core
{
    public sealed class ResourceManager : GameSingleObject<ResourceManager>
    {
        public const string DefaultPackageName = "Res";

        private ResourceRegistry _registry;
        private ResourceInstanceTracker _instanceTracker;

        protected override void OnInit()
        {
            _registry = new ResourceRegistry();
            _instanceTracker = new ResourceInstanceTracker();

            var accessor = new ResourcePackageAccessor();
            if (!accessor.TryGetPackage(DefaultPackageName, out _))
                GameLogger.LogWarning($"ResourceManager initialized but default package not found. Package={DefaultPackageName}");
        }

        protected override void OnUpdate()
        {
        }

        protected override void OnRelease()
        {
            _instanceTracker?.DestroyAllInstances();
            _registry?.ReleaseAll();

            _instanceTracker = null;
            _registry = null;
        }

        public ResHandle LoadAssetSync<T>(string location, string packageName = DefaultPackageName) where T : UnityEngine.Object
        {
            if (_registry == null)
            {
                GameLogger.LogError("ResourceManager.LoadAssetSync failed, manager is not initialized.");
                return ResHandle.Invalid;
            }

            return _registry.TryAcquireSync<T>(location, packageName);
        }

        public UniTask<ResHandle> LoadAssetAsync<T>(string location, string packageName = DefaultPackageName,
            CancellationToken cancellationToken = default) where T : UnityEngine.Object
        {
            if (_registry == null)
            {
                GameLogger.LogError("ResourceManager.LoadAssetAsync failed, manager is not initialized.");
                return UniTask.FromResult(ResHandle.Invalid);
            }

            return _registry.TryAcquireAsync<T>(location, packageName, cancellationToken);
        }

        public GameObject InstantiateSync(string location, Transform parent = null, string packageName = DefaultPackageName)
        {
            ResHandle handle = LoadAssetSync<GameObject>(location, packageName);
            return InstantiateFromHandle(handle, parent);
        }

        public async UniTask<GameObject> InstantiateAsync(string location, Transform parent = null,
            string packageName = DefaultPackageName, CancellationToken cancellationToken = default)
        {
            ResHandle handle = await LoadAssetAsync<GameObject>(location, packageName, cancellationToken);
            return InstantiateFromHandle(handle, parent);
        }

        public void Release(ResHandle handle)
        {
            if (_registry == null)
            {
                GameLogger.LogError("ResourceManager.Release failed, manager is not initialized.");
                return;
            }

            _registry.TryRelease(handle);
        }

        public void ReleaseInstance(GameObject instance)
        {
            if (instance == null)
            {
                GameLogger.LogWarning("ResourceManager.ReleaseInstance ignored, instance is null.");
                return;
            }

            ResHandle handle = _instanceTracker?.Untrack(instance) ?? ResHandle.Invalid;
            UnityEngine.Object.Destroy(instance);
            if (handle.IsValid)
                Release(handle);
        }

        public async UniTask PreloadAsync(IReadOnlyList<string> locations, string packageName = DefaultPackageName,
            CancellationToken cancellationToken = default)
        {
            if (locations == null || locations.Count == 0)
                return;

            if (_registry == null)
            {
                GameLogger.LogError("ResourceManager.PreloadAsync failed, manager is not initialized.");
                return;
            }

            for (int i = 0; i < locations.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await LoadAssetAsync<UnityEngine.Object>(locations[i], packageName, cancellationToken);
            }
        }

        public bool IsLoaded(string location, string packageName = DefaultPackageName)
        {
            return _registry != null && _registry.IsLoaded(packageName, location);
        }

        public int GetRefCount(string location, string packageName = DefaultPackageName)
        {
            if (_registry == null || !_registry.TryGetRefCount(packageName, location, out int refCount))
                return 0;

            return refCount;
        }

        public IReadOnlyList<ResourceStats> GetLoadedSnapshot()
        {
            if (_registry == null)
                return Array.Empty<ResourceStats>();

            return _registry.BuildSnapshot(_instanceTracker);
        }

        private GameObject InstantiateFromHandle(ResHandle handle, Transform parent)
        {
            if (!handle.IsValid || handle.Asset is not GameObject prefab)
            {
                GameLogger.LogError($"ResourceManager.Instantiate failed, asset is not a valid GameObject. Location={handle.Location}");
                if (handle.IsValid)
                    Release(handle);

                return null;
            }

            GameObject instance = UnityEngine.Object.Instantiate(prefab, parent);
            _instanceTracker.Track(instance, handle);
            return instance;
        }
    }
}
