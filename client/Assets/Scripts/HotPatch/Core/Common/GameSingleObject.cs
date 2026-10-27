using Game.Logger;

namespace Game.Core
{
    public abstract class GameSingleObject<TSelf> : SingleObject<GameContext>
        where TSelf : GameSingleObject<TSelf>
    {
        private static TSelf _instance;

        protected GameCenter Center => Context?.Center;

        public static TSelf Instance
        {
            get
            {
                if (_instance == null)
                    GameLogger.LogError($"{typeof(TSelf).Name}.Instance is null. Access before Init or after Release.");

                return _instance;
            }
        }

        public static bool TryGetInstance(out TSelf instance)
        {
            instance = _instance;
            return instance != null;
        }

        internal void RegisterInstance()
        {
            _instance = (TSelf)this;
        }

        internal override void Release()
        {
            if (ReferenceEquals(_instance, this))
                _instance = null;

            base.Release();
        }
    }
}
