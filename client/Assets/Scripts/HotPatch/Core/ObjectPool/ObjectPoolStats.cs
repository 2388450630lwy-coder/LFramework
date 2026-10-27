namespace Game.Core
{
    public sealed class ObjectPoolStats
    {
        public string Name;
        public string ObjectTypeName;
        public int Capacity;
        public int UnusedCount;
        public int InUseCount;
        public int TotalGetCount;
        public int TotalReleaseCount;
    }

    public sealed class ObjectPoolOperationRecord
    {
        public string PoolName;
        public string Operation;
        public float Time;
    }
}
