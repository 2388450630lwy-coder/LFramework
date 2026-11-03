using Game.Logger;

namespace Game.Core
{
    public abstract class GameSingleObject<TSelf> : SingleObject<GameContext>
        where TSelf : GameSingleObject<TSelf>
    {
        private static TSelf _instance;

        protected GameCenter Center => Context?.Center;

        public static TSelf Instance => _instance;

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
