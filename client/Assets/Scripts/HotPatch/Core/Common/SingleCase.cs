using System;
using Game.Logger;

namespace Game.Core
{
    public abstract class SingleCase
    {
        private bool _isValid;
        protected abstract void OnInit();
        protected abstract void OnRelease();
        protected abstract void OnUpdate();

        protected virtual void OnLateUpdate() { }
        public virtual void OnApplicationPause(bool isPaused) { }
        public virtual void OnApplicationFocus(bool focus) { }
        public virtual void OnLaunchOver() { }

        public void Init()
        {
            _isValid = true;
            try
            {
                OnInit();
            }
            catch (Exception e)
            {
                _isValid = false;
                GameLogger.LogError("SingleCase Init Error" + e);
            }
        }

        internal virtual void Release()
        {
            if (!_isValid)
                return;
                
            _isValid = false;
            try
            {
                OnRelease();
            }
            catch (Exception e)
            {
                GameLogger.LogError("SingleCase Release Error" + e);
            }
        }

        public void Update()
        {
            if (!_isValid)
                return;
                
            try
            {
                OnUpdate();
            }
            catch (Exception e)
            {
                GameLogger.LogError("SingleCase Update Error" + e);
            }
        }

        public void LateUpdate()
        {
            if (!_isValid)
                return;

            try
            {
                OnLateUpdate();
            }
            catch (Exception e)
            {
                GameLogger.LogError("SingleCase LateUpdate Error" + e);
            }
        }

    }
}
