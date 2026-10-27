using System;

namespace Game.Core.Internal
{
    internal sealed class EventListenerEntry
    {
        public Delegate Handler;
        public object Owner;
        public int Priority;
        public bool IsOnce;
    }
}
