using System;
using System.Collections.Generic;
using Game.Core.Internal;
using Game.Logger;
using UnityEngine;

namespace Game.Core
{
    public sealed class ObjectPoolManager : GameSingleObject<ObjectPoolManager>
    {
        private const string PoolRootName = "[ObjectPoolRoot]";

        private ObjectPoolRegistry _registry;
        private ObjectPoolDebugRecorder _debugRecorder;
        private Transform _poolRoot;

        public int PoolCount => _registry?.PoolCount ?? 0;

        protected override void OnInit()
        {
            _debugRecorder = new ObjectPoolDebugRecorder();
            _registry = new ObjectPoolRegistry();
            _poolRoot = CreatePoolRoot();
        }

        protected override void OnUpdate()
        {
        }

        protected override void OnRelease()
        {
            _registry?.DestroyAllPools();
            _debugRecorder?.Clear();

            if (_poolRoot != null)
            {
                UnityEngine.Object.Destroy(_poolRoot.gameObject);
                _poolRoot = null;
            }

            _registry = null;
            _debugRecorder = null;
        }

        public bool CreateClassPool<T>(string name, ObjectPoolConfig config, Func<T> createFunc,
            Action<T> resetAction = null, Action<T> destroyAction = null) where T : class
        {
            if (_registry == null)
            {
                GameLogger.LogError("ObjectPoolManager.CreateClassPool failed, manager is not initialized.");
                return false;
            }

            return _registry.TryCreateClassPool(name, config, createFunc, resetAction, destroyAction, _debugRecorder, out _);
        }

        public T Get<T>(string name) where T : class
        {
            if (!TryGetClassPool<T>(name, out ClassObjectPool<T> pool))
                return null;

            return pool.GetObject() as T;
        }

        public void Release<T>(string name, T obj) where T : class
        {
            if (obj == null)
            {
                GameLogger.LogWarning($"ObjectPoolManager.Release ignored, object is null. Pool={name}");
                return;
            }

            if (!TryGetClassPool<T>(name, out ClassObjectPool<T> pool))
                return;

            pool.TryReleaseObject(obj);
        }

        public void Release(string name, object obj)
        {
            if (obj == null)
            {
                GameLogger.LogWarning($"ObjectPoolManager.Release ignored, object is null. Pool={name}");
                return;
            }

            if (_registry == null || !_registry.TryGetPool(name, out IObjectPoolInternal pool))
            {
                GameLogger.LogError($"ObjectPoolManager.Release failed, pool not found. Pool={name}");
                return;
            }

            pool.TryReleaseObject(obj);
        }

        public GameObject GetGameObject(string name, string location = null,
            string packageName = ResourceManager.DefaultPackageName)
        {
            if (_registry == null)
            {
                GameLogger.LogError("ObjectPoolManager.GetGameObject failed, manager is not initialized.");
                return null;
            }

            if (!_registry.TryGetOrCreateGameObjectPool(name, location, packageName, _poolRoot, _debugRecorder,
                    out GameObjectObjectPool pool))
                return null;

            return pool.GetObject() as GameObject;
        }

        public void ReleaseGameObject(string name, GameObject instance)
        {
            if (instance == null)
            {
                GameLogger.LogWarning($"ObjectPoolManager.ReleaseGameObject ignored, instance is null. Pool={name}");
                return;
            }

            if (_registry == null || !_registry.TryGetGameObjectPool(name, out GameObjectObjectPool pool))
                return;

            pool.TryReleaseObject(instance);
        }

        public bool HasPool(string name)
        {
            return _registry != null && _registry.HasPool(name);
        }

        public bool DestroyPool(string name)
        {
            if (_registry == null)
                return false;

            return _registry.DestroyPool(name);
        }

        public void DestroyAllPools()
        {
            _registry?.DestroyAllPools();
        }

        public IReadOnlyList<ObjectPoolStats> GetPoolSnapshot()
        {
            if (_registry == null)
                return Array.Empty<ObjectPoolStats>();

            return _registry.CreateStatsSnapshot();
        }

        public IReadOnlyList<ObjectPoolOperationRecord> GetOperationHistory()
        {
            if (_debugRecorder == null)
                return Array.Empty<ObjectPoolOperationRecord>();

            return _debugRecorder.OperationHistory;
        }

        private bool TryGetClassPool<T>(string name, out ClassObjectPool<T> pool) where T : class
        {
            pool = null;

            if (_registry == null)
            {
                GameLogger.LogError("ObjectPoolManager is not initialized.");
                return false;
            }

            if (!_registry.TryGetPool(name, out pool))
            {
                GameLogger.LogError($"ObjectPoolManager.Get failed, pool not found. Pool={name}, Type={typeof(T).Name}");
                return false;
            }

            return true;
        }

        private static Transform CreatePoolRoot()
        {
            var poolRootObject = new GameObject(PoolRootName);
            UnityEngine.Object.DontDestroyOnLoad(poolRootObject);
            return poolRootObject.transform;
        }
    }
}
