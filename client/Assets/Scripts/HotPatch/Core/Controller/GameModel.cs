using Game.Logger;

namespace Game.Core
{
    public abstract class GameModel<TModel> : IGameModel where TModel : GameModel<TModel>
    {
        public static TModel Instance
        {
            get
            {
                if (ControllerManager.Instance == null)
                {
                    GameLogger.LogError($"GameModel.Instance failed. ControllerManager is unavailable. Type={typeof(TModel).Name}");
                    return null;
                }

                return ControllerManager.Instance.GetModel<TModel>();
            }
        }

        void IGameModel.Init()
        {
            OnInit();
        }

        protected abstract void OnInit();

        public abstract void Dispose();
    }
}
