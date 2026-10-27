using System;
using System.Collections.Generic;
using Game.Logger;
using UnityEngine;

namespace Game.Core.Internal
{
    internal sealed class ObjectPoolRegistry
    {
        private readonly Dictionary<string, IObjectPoolInternal> _pools = new();

        public int PoolCount => _pools.Count;

        public bool HasPool(string name)
        {
            return !string.IsNullOrEmpty(name) && _pools.ContainsKey(name);
        }

        public bool TryCreateClassPool<T>(string name, ObjectPoolConfig config, Func<T> createFunc,
            Action<T> resetAction, Action<T> destroyAction, ObjectPoolDebugRecorder debugRecorder,
            out IObjectPoolInternal pool) where T : class
        {
            pool = null;

            if (!TryValidatePoolName(name))
                return false;

            if (_pools.ContainsKey(name))
            {
                GameLogger.LogError($"ObjectPoolManager.CreateClassPool failed, duplicate pool name. Pool={name}");
                return false;
            }

            if (createFunc == null)
            {
                GameLogger.LogError($"ObjectPoolManager.CreateClassPool failed, createFunc is null. Pool={name}, Type={typeof(T).Name}");
                return false;
            }

            if (config != null && config.Capacity <= 0)
            {
                GameLogger.LogError($"ObjectPoolManager.CreateClassPool failed, capacity must be greater than zero. Pool={name}, Capacity={config.Capacity}");
                return false;
            }

            pool = new ClassObjectPool<T>(name, config, createFunc, resetAction, destroyAction, debugRecorder);
            _pools.Add(name, pool);
            return true;
        }

        public bool TryGetPool(string name, out IObjectPoolInternal pool)
        {
            pool = null;
            if (string.IsNullOrEmpty(name))
                return false;

            return _pools.TryGetValue(name, out pool);
        }

        public bool TryGetPool<T>(string name, out ClassObjectPool<T> pool) where T : class
        {
            pool = null;
            if (!TryGetPool(name, out IObjectPoolInternal internalPool))
                return false;

            if (internalPool is not ClassObjectPool<T> typedPool)
            {
                GameLogger.LogError($"ObjectPoolManager pool type mismatch. Pool={name}, Expected={typeof(T).Name}, Actual={internalPool.ObjectType.Name}");
                return false;
            }

            pool = typedPool;
            return true;
        }

        public bool TryGetOrCreateGameObjectPool(string name, string location, string packageName, Transform poolRoot,
            ObjectPoolDebugRecorder debugRecorder, out GameObjectObjectPool pool)
        {
            pool = null;

            if (!TryValidatePoolName(name))
                return false;

            if (_pools.TryGetValue(name, out IObjectPoolInternal existingPool))
            {
                if (existingPool is GameObjectObjectPool gameObjectPool)
                {
                    pool = gameObjectPool;
                    return true;
                }

                GameLogger.LogError($"ObjectPoolManager.GetGameObject failed, pool name already used by another pool type. Pool={name}, Actual={existingPool.ObjectType.Name}");
                return false;
            }

            if (string.IsNullOrEmpty(location))
            {
                GameLogger.LogError($"ObjectPoolManager.GetGameObject failed, location is required when creating pool. Pool={name}");
                return false;
            }

            if (!ResourceManager.TryGetInstance(out ResourceManager resourceManager))
            {
                GameLogger.LogError("ObjectPoolManager.GetGameObject failed, ResourceManager is not initialized.");
                return false;
            }

            ResHandle prefabHandle = resourceManager.LoadAssetSync<GameObject>(location, packageName);
            if (!prefabHandle.IsValid || prefabHandle.Asset is not GameObject prefab)
            {
                GameLogger.LogError($"ObjectPoolManager.GetGameObject failed, prefab load failed. Pool={name}, Location={location}, Package={packageName}");
                if (prefabHandle.IsValid)
                    resourceManager.Release(prefabHandle);

                return false;
            }

            Transform poolParent = CreatePoolParent(name, poolRoot);
            pool = new GameObjectObjectPool(name, new ObjectPoolConfig(), prefabHandle, prefab, poolParent, debugRecorder);
            _pools.Add(name, pool);
            return true;
        }

        public bool TryGetGameObjectPool(string name, out GameObjectObjectPool pool)
        {
            pool = null;
            if (!TryGetPool(name, out IObjectPoolInternal internalPool))
                return false;

            if (internalPool is not GameObjectObjectPool gameObjectPool)
            {
                GameLogger.LogError($"ObjectPoolManager pool type mismatch. Pool={name}, Expected=GameObject, Actual={internalPool.ObjectType.Name}");
                return false;
            }

            pool = gameObjectPool;
            return true;
        }

        public bool DestroyPool(string name)
        {
            if (!TryGetPool(name, out IObjectPoolInternal pool))
            {
                GameLogger.LogWarning($"ObjectPoolManager.DestroyPool failed, pool not found. Pool={name}");
                return false;
            }

            pool.Destroy();
            _pools.Remove(name);
            return true;
        }

        public void DestroyAllPools()
        {
            foreach (KeyValuePair<string, IObjectPoolInternal> pair in _pools)
                pair.Value.Destroy();

            _pools.Clear();
        }

        public List<ObjectPoolStats> CreateStatsSnapshot()
        {
            var snapshot = new List<ObjectPoolStats>(_pools.Count);

            foreach (KeyValuePair<string, IObjectPoolInternal> pair in _pools)
            {
                IObjectPoolInternal pool = pair.Value;
                snapshot.Add(new ObjectPoolStats
                {
                    Name = pool.Name,
                    ObjectTypeName = pool.ObjectType.Name,
                    Capacity = pool.Capacity,
                    UnusedCount = pool.UnusedCount,
                    InUseCount = pool.InUseCount,
                    TotalGetCount = pool.TotalGetCount,
                    TotalReleaseCount = pool.TotalReleaseCount,
                });
            }

            return snapshot;
        }

        private static bool TryValidatePoolName(string name)
        {
            if (!string.IsNullOrEmpty(name))
                return true;

            GameLogger.LogError("ObjectPoolManager pool name is null or empty.");
            return false;
        }

        private static Transform CreatePoolParent(string name, Transform poolRoot)
        {
            var poolParentObject = new GameObject(name);
            Transform poolParent = poolParentObject.transform;
            poolParent.SetParent(poolRoot, false);
            return poolParent;
        }
    }
}
