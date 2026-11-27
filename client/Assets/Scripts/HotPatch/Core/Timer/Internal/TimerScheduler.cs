using System;
using System.Collections.Generic;
using Game.Logger;

namespace Game.Core.Internal
{
    internal sealed class TimerScheduler
    {
        private readonly List<TimerEntry> _entries = new();
        private int _nextTimerId = 1;

        public int ActiveCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _entries.Count; i++)
                {
                    if (!_entries[i].IsRemoved)
                        count++;
                }

                return count;
            }
        }

        public int AddDelay(float delaySeconds, Action callback, object owner, bool useUnscaledTime)
        {
            if (callback == null || delaySeconds < 0f)
                return 0;

            var entry = new TimerEntry
            {
                Id = _nextTimerId++,
                Callback = callback,
                Owner = owner,
                Mode = TimerMode.Once,
                RemainingTime = delaySeconds,
                UseUnscaledTime = useUnscaledTime
            };

            _entries.Add(entry);
            return entry.Id;
        }

        public int AddLoop(float intervalSeconds, Action callback, int repeatCount, object owner, bool useUnscaledTime)
        {
            if (callback == null || intervalSeconds <= 0f)
                return 0;

            if (repeatCount == 0)
                return 0;

            var entry = new TimerEntry
            {
                Id = _nextTimerId++,
                Callback = callback,
                Owner = owner,
                Mode = TimerMode.Loop,
                RemainingLoops = repeatCount,
                Interval = intervalSeconds,
                RemainingTime = intervalSeconds,
                UseUnscaledTime = useUnscaledTime
            };

            _entries.Add(entry);
            return entry.Id;
        }

        public int AddFrameDelay(int frameCount, Action callback, object owner)
        {
            if (callback == null || frameCount <= 0)
                return 0;

            var entry = new TimerEntry
            {
                Id = _nextTimerId++,
                Callback = callback,
                Owner = owner,
                Mode = TimerMode.Once,
                IsFrameBased = true,
                RemainingFrames = frameCount
            };

            _entries.Add(entry);
            return entry.Id;
        }

        public int AddEndOfFrame(Action callback, int repeatCount, object owner)
        {
            if (callback == null || repeatCount == 0)
                return 0;

            var entry = new TimerEntry
            {
                Id = _nextTimerId++,
                Callback = callback,
                Owner = owner,
                Mode = TimerMode.EndLoop,
                RemainingLoops = repeatCount
            };

            _entries.Add(entry);
            return entry.Id;
        }

        public bool Remove(int timerId)
        {
            if (timerId <= 0)
                return false;

            for (int i = 0; i < _entries.Count; i++)
            {
                TimerEntry entry = _entries[i];
                if (entry.Id != timerId || entry.IsRemoved)
                    continue;

                entry.IsRemoved = true;
                return true;
            }

            return false;
        }

        public int RemoveByOwner(object owner)
        {
            if (owner == null)
                return 0;

            int removedCount = 0;
            for (int i = 0; i < _entries.Count; i++)
            {
                TimerEntry entry = _entries[i];
                if (entry.IsRemoved || !ReferenceEquals(entry.Owner, owner))
                    continue;

                entry.IsRemoved = true;
                removedCount++;
            }

            return removedCount;
        }

        public bool Pause(int timerId)
        {
            TimerEntry entry = FindEntry(timerId);
            if (entry == null)
                return false;

            entry.IsPaused = true;
            return true;
        }

        public bool Resume(int timerId)
        {
            TimerEntry entry = FindEntry(timerId);
            if (entry == null)
                return false;

            entry.IsPaused = false;
            return true;
        }

        public void Update(float deltaTime, float unscaledDeltaTime)
        {
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                TimerEntry entry = _entries[i];
                if (entry.IsRemoved)
                {
                    _entries.RemoveAt(i);
                    continue;
                }

                if (entry.IsPaused || entry.Mode == TimerMode.EndLoop)
                    continue;

                if (!TickEntry(entry, deltaTime, unscaledDeltaTime))
                    continue;

                InvokeCallback(entry);
                HandleAfterInvoke(entry);
            }
        }

        public void FlushEndOfFrame()
        {
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                TimerEntry entry = _entries[i];
                if (entry.Mode != TimerMode.EndLoop)
                    continue;

                if (entry.IsRemoved)
                {
                    _entries.RemoveAt(i);
                    continue;
                }

                if (entry.IsPaused)
                    continue;

                InvokeCallback(entry);
                // 回调可能清空定时器并重新注册，旧索引此时已失效。
                if (i >= _entries.Count || !ReferenceEquals(_entries[i], entry))
                    return;

                HandleAfterInvoke(entry);
            }
        }

        public void Clear()
        {
            _entries.Clear();
            _nextTimerId = 1;
        }

        public List<TimerInfo> CreateSnapshot()
        {
            var snapshot = new List<TimerInfo>();
            for (int i = 0; i < _entries.Count; i++)
            {
                TimerEntry entry = _entries[i];
                if (entry.IsRemoved)
                    continue;

                snapshot.Add(new TimerInfo
                {
                    Id = entry.Id,
                    ModeName = GetModeName(entry),
                    CallbackName = entry.Callback?.Method?.Name ?? "-",
                    OwnerName = entry.Owner?.GetType()?.Name ?? "-",
                    RemainingTime = entry.RemainingTime,
                    RemainingFrames = entry.RemainingFrames,
                    IsFrameBased = entry.IsFrameBased,
                    UseUnscaledTime = entry.UseUnscaledTime,
                    IsPaused = entry.IsPaused,
                    RemainingLoops = entry.RemainingLoops,
                    Interval = entry.Interval
                });
            }

            return snapshot;
        }

        private static string GetModeName(TimerEntry entry)
        {
            if (entry.Mode == TimerMode.EndLoop)
                return "EndLoop";

            if (entry.IsFrameBased)
                return "FrameDelay";

            return entry.Mode == TimerMode.Loop ? "Loop" : "Delay";
        }

        private static bool TickEntry(TimerEntry entry, float deltaTime, float unscaledDeltaTime)
        {
            if (entry.IsFrameBased)
            {
                entry.RemainingFrames--;
                return entry.RemainingFrames <= 0;
            }

            float delta = entry.UseUnscaledTime ? unscaledDeltaTime : deltaTime;
            entry.RemainingTime -= delta;
            return entry.RemainingTime <= 0f;
        }

        private static void InvokeCallback(TimerEntry entry)
        {
            try
            {
                entry.Callback?.Invoke();
            }
            catch (Exception error)
            {
                GameLogger.LogError($"TimerScheduler callback error. TimerId={entry.Id}, Error={error}");
            }
        }

        private static void HandleAfterInvoke(TimerEntry entry)
        {
            if (entry.Mode == TimerMode.Once)
            {
                entry.IsRemoved = true;
                return;
            }

            if (entry.RemainingLoops > 0)
            {
                entry.RemainingLoops--;
                if (entry.RemainingLoops == 0)
                {
                    entry.IsRemoved = true;
                    return;
                }
            }

            entry.RemainingTime = entry.Interval;
        }

        private TimerEntry FindEntry(int timerId)
        {
            if (timerId <= 0)
                return null;

            for (int i = 0; i < _entries.Count; i++)
            {
                TimerEntry entry = _entries[i];
                if (!entry.IsRemoved && entry.Id == timerId)
                    return entry;
            }

            return null;
        }
    }
}
