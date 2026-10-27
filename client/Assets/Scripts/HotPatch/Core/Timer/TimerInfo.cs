namespace Game.Core
{
    public sealed class TimerInfo
    {
        public int Id;
        public string ModeName;
        public string CallbackName;
        public string OwnerName;
        public float RemainingTime;
        public int RemainingFrames;
        public bool IsFrameBased;
        public bool UseUnscaledTime;
        public bool IsPaused;
        public int RemainingLoops;
        public float Interval;
    }
}
