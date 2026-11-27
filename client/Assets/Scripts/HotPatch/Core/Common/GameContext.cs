namespace Game.Core
{
    public class GameContext : SingleContext
    {
        private GameCenter _gameCenter;
        private SingleTool _mgrTool;

        public GameCenter Center => _gameCenter;

        public GameContext(GameCenter gameCenter)
        {
            _gameCenter = gameCenter;
            _mgrTool = new SingleTool((int)GameManagerName.MaxCount);
        }

        public void Init()
        {
            RegisterGameManagers();
            _mgrTool.Init();
        }

        private void RegisterGameManagers()
        {
            // L0 基础设施
            AddGameManager<EventManager>(GameManagerName.EventManager);
            AddGameManager<FsmManager>(GameManagerName.FsmManager);
            AddGameManager<ObjectPoolManager>(GameManagerName.ObjectPoolManager);
            AddGameManager<TimerManager>(GameManagerName.TimerManager);
            AddGameManager<HttpManager>(GameManagerName.HttpManager);
            AddGameManager<DownloadManager>(GameManagerName.DownloadManager);
            AddGameManager<ResourceManager>(GameManagerName.ResourceManager);

            // L1 运行时环境
            AddGameManager<QualityManager>(GameManagerName.QualityManager);
            AddGameManager<InputManager>(GameManagerName.InputManager);
            // AddGameManager<CameraManager>(GameManagerName.CameraManager);
            // AddGameManager<ShaderManager>(GameManagerName.ShaderManager);

            // L2 数据与平台
            AddGameManager<ConfigDataManager>(GameManagerName.ConfigDataManager);
            AddGameManager<LocalizationManager>(GameManagerName.LocalizationManager);
            // AddGameManager<SDKManager>(GameManagerName.SDKManager);

            // L3 表现与交互
            AddGameManager<ScenesManager>(GameManagerName.ScenesManager);
            // AddGameManager<AudioManager>(GameManagerName.AudioManager);
            AddGameManager<UIManager>(GameManagerName.UIManager);
            AddGameManager<NetWorkManager>(GameManagerName.NetWorkManager);

            // L4 业务层
            AddGameManager<ControllerManager>(GameManagerName.ControllerManager);
            AddGameManager<AnnouncementManager>(GameManagerName.AnnouncementManager);
            // AddGameManager<NotificationManager>(GameManagerName.NotificationManager);
        }

        public void Update()
        {
            _mgrTool.Update();
        }

        public void Release()
        {
            _mgrTool.Release();
        }

        public void LateUpdate()
        {
            _mgrTool.LateUpdate();
        }

        public void OnApplicationPause(bool isPaused)
        {
            _mgrTool.OnApplicationPause(isPaused);
        }

        public void OnApplicationFocus(bool focus)
        {
            _mgrTool.OnApplicationFocus(focus);
        }

        public void OnLaunchOver()
        {
            _mgrTool.OnLaunchOver();
        }

        public void AddGameManager<TSingleCase>(GameManagerName gameManagerName)
            where TSingleCase : GameSingleObject<TSingleCase>, new()
        {
            var obj = _mgrTool.AddSingle<TSingleCase>(gameManagerName);
            if (obj == null)
                return;

            obj.Context = this;
            obj.RegisterInstance();
        }
    }
}
