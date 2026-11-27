using System;

namespace Game.Core
{
    public class GameCenter
    {
        private GameLoadCtrl _gameLoadCtrl;
        private GameContext _gameContext;

        public GameContext Context => _gameContext;

        public GameCenter(Action<float, string> onLoadProgressChange = null, Action<WorkQueue> buildLoadTasks = null)
        {
            _gameContext = new GameContext(this);
            _gameContext.Init();
            
            _gameLoadCtrl = new GameLoadCtrl(_gameContext, onLoadProgressChange, buildLoadTasks ?? BuildLoadTasks);
            _gameLoadCtrl.StartGame();
        }

        public void Update()
        {
            _gameContext?.Update();
            _gameLoadCtrl?.Update();
        }

        public void LateUpdate()
        {
            _gameContext?.LateUpdate();
        }

        public void Release()
        {
            _gameLoadCtrl?.Release();
            _gameLoadCtrl = null;
            
            _gameContext?.Release();
            _gameContext = null;
        }

        public void OnApplicationPause(bool isPaused)
        {
            _gameContext?.OnApplicationPause(isPaused);
        }

        public void OnApplicationFocus(bool focus)
        {
            _gameContext?.OnApplicationFocus(focus);
        }

        private void BuildLoadTasks(WorkQueue queue)
        {
            queue.AddTask(UIManager.Instance.Load, "LoadUi");
            queue.AddTask(ConfigDataManager.Instance.Load, "LoadConfig");
            queue.AddTask(QualityManager.Instance.Load, "LoadQuality");
            queue.AddTask(LocalizationManager.Instance.Load, "LoadLocalization");
            queue.AddTask(AnnouncementManager.Instance.Load, "LoadAnnouncement");
            queue.AddTask(InputManager.Instance.Load, "LoadInput");
        }
    }
}
