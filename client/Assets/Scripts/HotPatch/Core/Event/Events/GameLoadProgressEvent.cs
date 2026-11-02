namespace Game.Core
{
    public readonly struct GameLoadProgressEvent
    {
        public float NormalizedProgress { get; }
        public string TaskName { get; }

        public GameLoadProgressEvent(float normalizedProgress, string taskName)
        {
            NormalizedProgress = normalizedProgress;
            TaskName = taskName;
        }
    }
}
