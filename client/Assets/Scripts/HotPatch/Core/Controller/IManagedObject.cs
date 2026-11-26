using System;

namespace Game.Core
{
    public interface IManagedObject : IDisposable
    {
        void Init();
    }
}
