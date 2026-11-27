using System;
using System.Collections.Generic;
using Game.Core.Internal;
using Game.Logger;
using UnityEngine;

namespace Game.Core
{
    public sealed class TimerManager : GameSingleObject<TimerManager>
    {
        private TimerScheduler _scheduler;

        public int ActiveTimerCount => _scheduler?.ActiveCount ?? 0;

        public IReadOnlyList<TimerInfo> GetTimerSnapshot()
        {
            if (_scheduler == null)
                return Array.Empty<TimerInfo>();

            return _scheduler.CreateSnapshot();
        }

        protected override void OnInit()
        {
            _scheduler = new TimerScheduler();
        }

        protected override void OnUpdate()
        {
            _scheduler?.Update(Time.deltaTime, Time.unscaledDeltaTime);
        }

        protected override void OnLateUpdate()
        {
            _scheduler?.FlushEndOfFrame();
        }

        protected override void OnRelease()
        {
            _scheduler?.Clear();
            _scheduler = null;
        }

        public int AddDelay(float delaySeconds, Action callback, bool useUnscaledTime = false)
        {
            return AddDelay(delaySeconds, callback, null, useUnscaledTime);
        }

        public int AddDelay(float delaySeconds, Action callback, object owner, bool useUnscaledTime = false)
        {
            if (_scheduler == null)
            {
                GameLogger.LogError("TimerManager.AddDelay failed, manager is not initialized.");
                return 0;
            }

            return _scheduler.AddDelay(delaySeconds, callback, owner, useUnscaledTime);
        }

        public int AddLoop(float intervalSeconds, Action callback, int repeatCount = -1, bool useUnscaledTime = false)
        {
            return AddLoop(intervalSeconds, callback, repeatCount, null, useUnscaledTime);
        }

        public int AddLoop(float intervalSeconds, Action callback, int repeatCount, object owner, bool useUnscaledTime = false)
        {
            if (_scheduler == null)
            {
                GameLogger.LogError("TimerManager.AddLoop failed, manager is not initialized.");
                return 0;
            }

            return _scheduler.AddLoop(intervalSeconds, callback, repeatCount, owner, useUnscaledTime);
        }

        public int AddFrameDelay(int frameCount, Action callback)
        {
            return AddFrameDelay(frameCount, callback, null);
        }

        public int AddFrameDelay(int frameCount, Action callback, object owner)
        {
            if (_scheduler == null)
            {
                GameLogger.LogError("TimerManager.AddFrameDelay failed, manager is not initialized.");
                return 0;
            }

            return _scheduler.AddFrameDelay(frameCount, callback, owner);
        }

        public int AddEndOfFrame(Action callback, int repeatCount = -1)
        {
            return AddEndOfFrame(callback, repeatCount, null);
        }

        public int AddEndOfFrame(Action callback, int repeatCount, object owner)
        {
            if (_scheduler == null)
            {
                GameLogger.LogError("TimerManager.AddEndOfFrame failed, manager is not initialized.");
                return 0;
            }

            return _scheduler.AddEndOfFrame(callback, repeatCount, owner);
        }

        public bool Remove(int timerId)
        {
            if (_scheduler == null)
                return false;

            return _scheduler.Remove(timerId);
        }

        public int RemoveByOwner(object owner)
        {
            if (_scheduler == null || owner == null)
                return 0;

            return _scheduler.RemoveByOwner(owner);
        }

        public bool Pause(int timerId)
        {
            if (_scheduler == null)
                return false;

            return _scheduler.Pause(timerId);
        }

        public bool Resume(int timerId)
        {
            if (_scheduler == null)
                return false;

            return _scheduler.Resume(timerId);
        }

        public void RemoveAll()
        {
            _scheduler?.Clear();
        }
    }
}
