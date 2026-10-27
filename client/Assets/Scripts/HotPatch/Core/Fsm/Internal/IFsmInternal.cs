using System;
using System.Collections.Generic;

namespace Game.Core.Internal
{
    internal interface IFsmInternal
    {
        string Name { get; }

        Type OwnerType { get; }

        bool IsRunning { get; }

        bool IsPaused { get; }

        bool IsDestroyed { get; }

        Type CurrentStateType { get; }

        Type CurrentLeafStateType { get; }

        void GetActiveStatePath(List<Type> path);

        void Update(float elapseSeconds, float realElapseSeconds);

        void Shutdown();
    }
}
