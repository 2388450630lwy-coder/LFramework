using System;
using System.Collections.Generic;
using Game.Logger;

namespace Game.Core.Internal
{
    internal sealed class ClassObjectPool<T> : IObjectPoolInternal where T : class
    {
        private readonly string _name;
        private readonly ObjectPoolConfig _config;
        private readonly Func<T> _createFunc;
        private readonly Action<T> _resetAction;
        private readonly Action<T> _destroyAction;
        private readonly ObjectPoolDebugRecorder _debugRecorder;
        private readonly Stack<T> _unusedObjects = new();
        private readonly HashSet<T> _inUseObjects = new();

        private int _totalGetCount;
        private int _totalReleaseCount;

        public string Name => _name;

        public Type ObjectType => typeof(T);

        public int Capacity => _config.Capacity;

        public int UnusedCount => _unusedObjects.Count;

        public int InUseCount => _inUseObjects.Count;

        public int TotalGetCount => _totalGetCount;

        public int TotalReleaseCount => _totalReleaseCount;

        public ClassObjectPool(string name, ObjectPoolConfig config, Func<T> createFunc, Action<T> resetAction,
            Action<T> destroyAction, ObjectPoolDebugRecorder debugRecorder)
        {
            _name = name;
            _config = config ?? new ObjectPoolConfig();
            _createFunc = createFunc;
            _resetAction = resetAction;
            _destroyAction = destroyAction;
            _debugRecorder = debugRecorder;
        }

        public object GetObject()
        {
            T obj = _unusedObjects.Count > 0 ? _unusedObjects.Pop() : CreateObject();
            if (obj == null)
                return null;

            _inUseObjects.Add(obj);
            _totalGetCount++;

            InvokeOnGet(obj);
            _debugRecorder?.RecordOperation(_name, "Get");
            return obj;
        }

        public bool TryReleaseObject(object obj)
        {
            if (obj is not T typedObj)
            {
                GameLogger.LogError($"ObjectPoolManager.Release failed, object type mismatch. Pool={_name}, Expected={typeof(T).Name}, Actual={obj?.GetType().Name ?? "null"}");
                return false;
            }

            if (!_inUseObjects.Remove(typedObj))
            {
                GameLogger.LogError($"ObjectPoolManager.Release failed, object is not in use. Pool={_name}, Type={typeof(T).Name}");
                return false;
            }

            InvokeOnRelease(typedObj);
            _resetAction?.Invoke(typedObj);
            _totalReleaseCount++;
            _debugRecorder?.RecordOperation(_name, "Release");

            if (_unusedObjects.Count >= _config.Capacity)
            {
                GameLogger.LogWarning($"ObjectPoolManager.Release rejected, pool capacity exceeded. Pool={_name}, Capacity={_config.Capacity}");
                DestroyObject(typedObj);
                return true;
            }

            _unusedObjects.Push(typedObj);
            return true;
        }

        public void Destroy()
        {
            while (_unusedObjects.Count > 0)
                DestroyObject(_unusedObjects.Pop());

            foreach (T inUseObject in _inUseObjects)
            {
                GameLogger.LogWarning($"ObjectPoolManager.DestroyPool found in-use object. Pool={_name}, Type={typeof(T).Name}");
                DestroyObject(inUseObject);
            }

            _inUseObjects.Clear();
        }

        private T CreateObject()
        {
            if (_createFunc == null)
            {
                GameLogger.LogError($"ObjectPoolManager.Get failed, createFunc is null. Pool={_name}, Type={typeof(T).Name}");
                return null;
            }

            try
            {
                return _createFunc();
            }
            catch (Exception error)
            {
                GameLogger.LogError($"ObjectPoolManager.Get createFunc error. Pool={_name}, Type={typeof(T).Name}, Error={error}");
                return null;
            }
        }

        private void DestroyObject(T obj)
        {
            if (obj == null)
                return;

            try
            {
                _destroyAction?.Invoke(obj);
            }
            catch (Exception error)
            {
                GameLogger.LogError($"ObjectPoolManager destroyAction error. Pool={_name}, Type={typeof(T).Name}, Error={error}");
            }
        }

        private static void InvokeOnGet(T obj)
        {
            if (obj is IPoolable poolable)
                poolable.OnGet();
        }

        private static void InvokeOnRelease(T obj)
        {
            if (obj is IPoolable poolable)
                poolable.OnRelease();
        }
    }
}
