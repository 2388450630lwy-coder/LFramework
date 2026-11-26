using Game.Logger;

namespace Game.Core
{
    public abstract class GameService<TService> : IManagedObject where TService : GameService<TService>
    {
        public static TService Instance
        {
            get
            {
                if (ControllerManager.Instance == null)
                {
                    GameLogger.LogError($"GameService.Instance failed. ControllerManager is unavailable. Type={typeof(TService).Name}");
                    return null;
                }

                return ControllerManager.Instance.GetService<TService>();
            }
        }

        void IManagedObject.Init()
        {
            OnInit();
        }

        protected virtual void OnInit()
        {
        }

        public virtual void Dispose()
        {
        }
    }
}
