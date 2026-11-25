using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Logger;
using UnityEngine;
using YooAsset;

namespace Game.Core.Internal
{
    internal sealed class ResourceRegistry
    {
        private readonly Dictionary<string, ResourceEntry> _entries = new();
        private readonly ResourcePackageAccessor _packageAccessor = new();
        private bool _isReleased;

        public int EntryCount => _entries.Count;

        public ResHandle TryAcquireSync<T>(string location, string packageName) where T : Object
        {
            if (string.IsNullOrEmpty(location))
            {
                GameLogger.LogError("ResourceRegistry.TryAcquireSync failed, location is null or empty.");
                return ResHandle.Invalid;
            }

            string key = BuildKey(packageName, location);
            if (_entries.TryGetValue(key, out ResourceEntry existing))
            {
                existing.RefCount++;
                return new ResHandle(existing);
            }

            if (!_packageAccessor.TryGetPackage(packageName, out ResourcePackage package))
                return ResHandle.Invalid;

            AssetHandle handle = package.LoadAssetSync<T>(location);
            if (handle == null || handle.Status != EOperationStatus.Succeed)
            {
                GameLogger.LogError($"ResourceRegistry.TryAcquireSync failed. Package={packageName}, Location={location}, Error={handle?.LastError}");
                handle?.Release();
                return ResHandle.Invalid;
            }

            var entry = new ResourceEntry(packageName, location, handle);
            _entries.Add(key, entry);
            return new ResHandle(entry);
        }

        public async UniTask<ResHandle> TryAcquireAsync<T>(string location, string packageName,
            CancellationToken cancellationToken) where T : Object
        {
            if (string.IsNullOrEmpty(location))
            {
                GameLogger.LogError("ResourceRegistry.TryAcquireAsync failed, location is null or empty.");
                return ResHandle.Invalid;
            }

            string key = BuildKey(packageName, location);
            if (_entries.TryGetValue(key, out ResourceEntry existing))
            {
                existing.RefCount++;
                return new ResHandle(existing);
            }

            if (!_packageAccessor.TryGetPackage(packageName, out ResourcePackage package))
                return ResHandle.Invalid;

            AssetHandle handle = package.LoadAssetAsync<T>(location);
            await handle.ToUniTask(cancellationToken: cancellationToken);

            if (_isReleased)
            {
                handle.Release();
                return ResHandle.Invalid;
            }

            if (handle.Status != EOperationStatus.Succeed)
            {
                GameLogger.LogError($"ResourceRegistry.TryAcquireAsync failed. Package={packageName}, Location={location}, Error={handle.LastError}");
                handle.Release();
                return ResHandle.Invalid;
            }

            // 等待期间其他请求可能已经完成注册。
            if (_entries.TryGetValue(key, out existing))
            {
                existing.RefCount++;
                handle.Release();
                return new ResHandle(existing);
            }

            var entry = new ResourceEntry(packageName, location, handle);
            _entries.Add(key, entry);
            return new ResHandle(entry);
        }

        public bool TryRelease(ResHandle handle)
        {
            if (!handle.IsValid)
            {
                GameLogger.LogWarning("ResourceRegistry.TryRelease ignored, handle is invalid.");
                return false;
            }

            ResourceEntry entry = handle.Entry;
            string key = BuildKey(entry.PackageName, entry.Location);

            if (!_entries.TryGetValue(key, out ResourceEntry registered) || !ReferenceEquals(registered, entry))
            {
                GameLogger.LogWarning($"ResourceRegistry.TryRelease ignored, entry not found. Location={entry.Location}");
                return false;
            }

            registered.RefCount--;
            if (registered.RefCount > 0)
                return true;

            registered.ReleaseAsset();
            _entries.Remove(key);
            return true;
        }

        public bool TryGetRefCount(string packageName, string location, out int refCount)
        {
            refCount = 0;
            if (!_entries.TryGetValue(BuildKey(packageName, location), out ResourceEntry entry))
                return false;

            refCount = entry.RefCount;
            return true;
        }

        public bool IsLoaded(string packageName, string location)
        {
            return _entries.ContainsKey(BuildKey(packageName, location));
        }

        public void ReleaseAll()
        {
            _isReleased = true;
            foreach (ResourceEntry entry in _entries.Values)
                entry.ReleaseAsset();

            _entries.Clear();
        }

        public List<ResourceStats> BuildSnapshot(ResourceInstanceTracker instanceTracker)
        {
            var result = new List<ResourceStats>(_entries.Count);
            foreach (ResourceEntry entry in _entries.Values)
            {
                result.Add(new ResourceStats
                {
                    PackageName = entry.PackageName,
                    Location = entry.Location,
                    RefCount = entry.RefCount,
                    AssetTypeName = entry.Asset != null ? entry.Asset.GetType().Name : "null",
                    InstanceCount = instanceTracker != null
                        ? instanceTracker.GetInstanceCount(entry.PackageName, entry.Location)
                        : 0
                });
            }

            return result;
        }

        private static string BuildKey(string packageName, string location)
        {
            return $"{packageName}|{location}";
        }
    }
}
