using System;
using System.Collections.Generic;
using Game.Logger;

namespace Game.Core.Internal
{
    internal sealed class ControllerRegistry : IDisposable
    {
        private readonly Dictionary<GameCtrlName, GameController> _initialized = new();
        private readonly HashSet<GameCtrlName> _names = new();
        private readonly HashSet<Type> _types = new();
        private readonly List<GameController> _owned = new();
        private readonly List<GameController> _active = new();
        private readonly List<GameController> _updateSnapshot = new();
        private bool _isTransitioning;
        private bool _isUpdating;
        private bool _isDisposed;

        public bool Register<T>(GameCtrlName name) where T : GameController, new()
        {
            if (_isDisposed || _isTransitioning || _isUpdating
                || name <= GameCtrlName.None || name >= GameCtrlName.MaxCount
                || _names.Contains(name) || _types.Contains(typeof(T)))
            {
                GameLogger.LogError($"Controller registration failed. Name={name}, Type={typeof(T).Name}, "
                    + $"Disposed={_isDisposed}, Transitioning={_isTransitioning}, Updating={_isUpdating}");
                return false;
            }

            _isTransitioning = true;
            try
            {
                T controller = new T();
                _owned.Add(controller);
                _names.Add(name);
                _types.Add(typeof(T));
                controller.Init();

                _initialized.Add(name, controller);
                return true;
            }
            finally
            {
                _isTransitioning = false;
            }
        }

        public T Get<T>() where T : GameController
        {
            foreach (GameController controller in _initialized.Values)
            {
                if (controller.GetType() == typeof(T))
                    return (T)controller;
            }

            return null;
        }

        public bool TryGet<T>(GameCtrlName name, out T controller) where T : GameController
        {
            controller = null;
            if (!_initialized.TryGetValue(name, out GameController instance))
                return false;

            controller = instance as T;
            return controller != null;
        }

        public bool TryEnter<T>(GameCtrlName name, out T controller) where T : GameController
        {
            if (!TryGet(name, out controller) || _isTransitioning)
                return false;

            _isTransitioning = true;
            try
            {
                if (!controller.TryActivate())
                    return false;

                _active.Add(controller);
                return true;
            }
            catch (Exception error)
            {
                GameLogger.LogError($"Controller enter failed. Name={name}, Error={error}");
                return false;
            }
            finally
            {
                _isTransitioning = false;
            }
        }

        public bool Exit(GameCtrlName name)
        {
            if (_isTransitioning || !_initialized.TryGetValue(name, out GameController controller) || !controller.IsActive)
                return false;

            _isTransitioning = true;
            try
            {
                ExitCore(controller);
                return true;
            }
            finally
            {
                _isTransitioning = false;
            }
        }

        public void ExitAll()
        {
            if (_isTransitioning)
                return;

            _isTransitioning = true;
            try
            {
                while (_active.Count > 0)
                    ExitCore(_active[_active.Count - 1]);
            }
            finally
            {
                _isTransitioning = false;
            }
        }

        public void Update(float deltaTime)
        {
            if (_isDisposed || _isTransitioning || _isUpdating)
                return;

            _isUpdating = true;
            _updateSnapshot.AddRange(_active);
            try
            {
                foreach (GameController controller in _updateSnapshot)
                {
                    if (_isDisposed || !controller.IsActive || controller is not IUpdatableGameController updatable)
                        continue;

                    try
                    {
                        updatable.Update(deltaTime);
                    }
                    catch (Exception error)
                    {
                        GameLogger.LogError($"Controller update failed. Type={controller.GetType().Name}, Error={error}");
                    }
                }
            }
            finally
            {
                _updateSnapshot.Clear();
                _isUpdating = false;
            }
        }

        public void Dispose()
        {
            if (_isDisposed)
                return;
            if (_isTransitioning)
            {
                GameLogger.LogError("ControllerRegistry.Dispose failed during a lifecycle callback.");
                return;
            }

            ExitAll();
            _isDisposed = true;
            _initialized.Clear();
            for (int i = _owned.Count - 1; i >= 0; i--)
            {
                try
                {
                    _owned[i].Dispose();
                }
                catch (Exception error)
                {
                    GameLogger.LogError($"Controller dispose failed. Type={_owned[i].GetType().Name}, Error={error}");
                }
            }

            _owned.Clear();
            _names.Clear();
            _types.Clear();
        }

        private void ExitCore(GameController controller)
        {
            _active.Remove(controller);
            try
            {
                controller.Deactivate();
            }
            catch (Exception error)
            {
                GameLogger.LogError($"Controller exit failed. Type={controller.GetType().Name}, Error={error}");
            }
        }
    }
}
