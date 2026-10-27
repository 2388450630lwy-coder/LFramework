using System;

namespace Game.Core.UI.Events
{
    public interface IModuleEventSource
    {
        bool HasEventListener<TEvent>();

        void RegisterEvent<TEvent>(Action<TEvent> handler);

        void UnregisterEvent<TEvent>(Action<TEvent> handler);

        void UnregisterAllEvents();

        void BroadcastEvent<TEvent>(TEvent eventData);
    }
}
