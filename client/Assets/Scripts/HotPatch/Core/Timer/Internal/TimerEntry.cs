using System;

namespace Game.Core.Internal
{
    internal enum TimerMode
    {
        Once,
        Loop,
        EndLoop
    }

    internal sealed class TimerEntry
    {
        public int Id;
        public Action Callback;
        public object Owner;
        public TimerMode Mode;
        public int RemainingLoops;
        public float Interval;
        public float RemainingTime;
        public int RemainingFrames;
        public bool IsFrameBased;
        public bool UseUnscaledTime;
        public bool IsPaused;
        public bool IsRemoved;
    }
}
