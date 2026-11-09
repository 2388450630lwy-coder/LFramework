using System;
using Game.Logger;

namespace Game.Core
{
    public abstract class GameController : IDisposable
    {
        private bool _hasInitStarted;
        private bool _isDisposed;

        public bool IsInitialized { get; private set; }
        public bool IsActive { get; private set; }

        internal void Init()
        {
            _hasInitStarted = true;
            OnInit();
            IsInitialized = true;
        }

        internal bool TryActivate()
        {
            if (!IsInitialized || IsActive || _isDisposed)
                return false;

            try
            {
                OnEnter();
                IsActive = true;
                return true;
            }
            catch (Exception error)
            {
                GameLogger.LogError($"Controller enter failed. Type={GetType().Name}, Error={error}");
                try
                {
                    OnExit();
                }
                catch (Exception rollbackError)
                {
                    GameLogger.LogError($"Controller enter rollback failed. Type={GetType().Name}, Error={rollbackError}");
                }

                return false;
            }
        }

        internal void Deactivate()
        {
            if (!IsActive)
                return;

            IsActive = false;
            OnExit();
        }

        public void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;
            try
            {
                try
                {
                    Deactivate();
                }
                finally
                {
                    if (_hasInitStarted)
                        OnDispose();
                }
            }
            finally
            {
                EventManager.Instance?.UnregisterEvent(this);
                IsInitialized = false;
            }
        }

        protected void RegisterLifetimeEvent<TEvent>(Action<TEvent> handler)
        {
            EventManager.Instance.RegisterEvent(this, handler);
        }

        protected virtual void OnInit() { }
        protected virtual void OnEnter() { }
        protected virtual void OnExit() { }
        protected virtual void OnDispose() { }
    }

    public abstract class GameController<TController> : GameController where TController : GameController<TController>
    {
        public static TController Instance => ControllerManager.Instance?.GetCtrl<TController>();
    }
}
