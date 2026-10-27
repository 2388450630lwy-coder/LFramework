using System;

namespace Game.Core
{
    public interface IObjectPool
    {
        string Name { get; }

        Type ObjectType { get; }

        int Capacity { get; }

        int UnusedCount { get; }

        int InUseCount { get; }

        int TotalGetCount { get; }

        int TotalReleaseCount { get; }
    }
}
