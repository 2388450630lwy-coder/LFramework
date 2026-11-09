using System;
using System.Collections.Generic;
using Game.Logger;

namespace Game.Core.Internal
{
    internal sealed class ManagedObjectRegistry : IDisposable
    {
        private readonly HashSet<Type> _ownedTypes = new();
        private readonly Dictionary<Type, object> _initializedObjects = new();
        private readonly List<IDisposable> _disposalOrder = new();
        private bool _isDisposed;

        public void Register<T>(Action<T> initialize) where T : class, IDisposable, new()
        {
            if (_isDisposed || _ownedTypes.Contains(typeof(T)))
            {
                GameLogger.LogError($"ManagedObjectRegistry.Register failed. Type={typeof(T).Name}, Disposed={_isDisposed}, "
                    + $"AlreadyRegistered={_ownedTypes.Contains(typeof(T))}");
                return;
            }

            T instance = new T();
            _ownedTypes.Add(typeof(T));
            _disposalOrder.Add(instance);
            initialize(instance);
            _initializedObjects.Add(typeof(T), instance);
        }

        public T Get<T>() where T : class
        {
            if (!_initializedObjects.TryGetValue(typeof(T), out object instance))
            {
                GameLogger.LogError($"ManagedObjectRegistry.Get failed. Type={typeof(T).Name}, Disposed={_isDisposed}");
                return null;
            }

            return (T)instance;
        }

        public void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;
            _initializedObjects.Clear();
            for (int i = _disposalOrder.Count - 1; i >= 0; i--)
            {
                IDisposable instance = _disposalOrder[i];
                try
                {
                    instance.Dispose();
                }
                catch (Exception error)
                {
                    GameLogger.LogError($"ManagedObjectRegistry.Dispose failed. Type={instance.GetType().Name}, Error={error}");
                }
            }

            _disposalOrder.Clear();
            _ownedTypes.Clear();
        }
    }
}
