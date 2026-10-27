using Game.Core.UI.Events;

namespace Game.Core.UI.Module
{
    public interface IModule : IModuleEventSource
    {
        void DoLoad();

        void Init();

        void Start();

        void Stop();

        void Dispose();
    }
}
