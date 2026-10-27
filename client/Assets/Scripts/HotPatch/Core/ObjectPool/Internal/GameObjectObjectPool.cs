using System;
using System.Collections.Generic;
using Game.Logger;
using UnityEngine;

namespace Game.Core.Internal
{
    internal sealed class GameObjectObjectPool : IObjectPoolInternal
    {
        private readonly string _name;
        private readonly ObjectPoolConfig _config;
        private readonly Transform _poolParent;
        private readonly ObjectPoolDebugRecorder _debugRecorder;
        private readonly Stack<GameObject> _unusedObjects = new();
        private readonly HashSet<GameObject> _inUseObjects = new();

        private ResHandle _prefabHandle;
        private GameObject _prefab;
        private int _totalGetCount;
        private int _totalReleaseCount;

        public string Name => _name;

        public Type ObjectType => typeof(GameObject);

        public int Capacity => _config.Capacity;

        public int UnusedCount => _unusedObjects.Count;

        public int InUseCount => _inUseObjects.Count;

        public int TotalGetCount => _totalGetCount;

        public int TotalReleaseCount => _totalReleaseCount;

        public GameObjectObjectPool(string name, ObjectPoolConfig config, ResHandle prefabHandle, GameObject prefab,
            Transform poolParent, ObjectPoolDebugRecorder debugRecorder)
        {
            _name = name;
            _config = config ?? new ObjectPoolConfig();
            _prefabHandle = prefabHandle;
            _prefab = prefab;
            _poolParent = poolParent;
            _debugRecorder = debugRecorder;
        }

        public object GetObject()
        {
            GameObject instance = _unusedObjects.Count > 0 ? _unusedObjects.Pop() : CreateInstance();
            if (instance == null)
                return null;

            _inUseObjects.Add(instance);
            _totalGetCount++;
            instance.SetActive(true);
            InvokeOnGet(instance);
            _debugRecorder?.RecordOperation(_name, "Get");
            return instance;
        }

        public bool TryReleaseObject(object obj)
        {
            if (obj is not GameObject instance)
            {
                GameLogger.LogError($"ObjectPoolManager.ReleaseGameObject failed, object type mismatch. Pool={_name}, Expected=GameObject, Actual={obj?.GetType().Name ?? "null"}");
                return false;
            }

            if (!_inUseObjects.Remove(instance))
            {
                GameLogger.LogError($"ObjectPoolManager.ReleaseGameObject failed, object is not in use. Pool={_name}");
                return false;
            }

            InvokeOnRelease(instance);
            _totalReleaseCount++;
            _debugRecorder?.RecordOperation(_name, "Release");

            if (_unusedObjects.Count >= _config.Capacity)
            {
                GameLogger.LogWarning($"ObjectPoolManager.ReleaseGameObject rejected, pool capacity exceeded. Pool={_name}, Capacity={_config.Capacity}");
                DestroyInstance(instance);
                return true;
            }

            ReturnToPool(instance);
            return true;
        }

        public void Destroy()
        {
            while (_unusedObjects.Count > 0)
                DestroyInstance(_unusedObjects.Pop());

            foreach (GameObject inUseObject in _inUseObjects)
            {
                GameLogger.LogWarning($"ObjectPoolManager.DestroyPool found in-use GameObject. Pool={_name}");
                DestroyInstance(inUseObject);
            }

            _inUseObjects.Clear();
            ReleasePrefabHandle();
        }

        private GameObject CreateInstance()
        {
            if (_prefab == null)
            {
                GameLogger.LogError($"ObjectPoolManager.GetGameObject failed, prefab is null. Pool={_name}");
                return null;
            }

            return UnityEngine.Object.Instantiate(_prefab, _poolParent);
        }

        private void ReturnToPool(GameObject instance)
        {
            instance.SetActive(false);
            instance.transform.SetParent(_poolParent, false);
            _unusedObjects.Push(instance);
        }

        private static void DestroyInstance(GameObject instance)
        {
            if (instance == null)
                return;

            UnityEngine.Object.Destroy(instance);
        }

        private void ReleasePrefabHandle()
        {
            if (_prefabHandle == null || !_prefabHandle.IsValid)
            {
                _prefabHandle = null;
                _prefab = null;
                return;
            }

            if (ResourceManager.TryGetInstance(out ResourceManager resourceManager))
                resourceManager.Release(_prefabHandle);

            _prefabHandle = null;
            _prefab = null;
        }

        private static void InvokeOnGet(GameObject instance)
        {
            IPoolable[] poolables = instance.GetComponentsInChildren<IPoolable>(true);
            for (int i = 0; i < poolables.Length; i++)
                poolables[i].OnGet();
        }

        private static void InvokeOnRelease(GameObject instance)
        {
            IPoolable[] poolables = instance.GetComponentsInChildren<IPoolable>(true);
            for (int i = 0; i < poolables.Length; i++)
                poolables[i].OnRelease();
        }
    }
}
