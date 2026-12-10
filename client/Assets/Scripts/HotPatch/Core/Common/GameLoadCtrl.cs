using System;
using Game.Core.UI.Module;
using Game.GamePlay.Model;

namespace Game.Core
{
    public class GameLoadCtrl
    {
        private GameContext _gameContext;
        private WorkQueue _workQueue;
        private Action<float, string> _onProgressChange;
        private Action<WorkQueue> _buildLoadTasks;

        public GameLoadCtrl(GameContext gameContext, Action<float, string> onProgressChange = null,
            Action<WorkQueue> buildLoadTasks = null)
        {
            _gameContext = gameContext;
            _onProgressChange = onProgressChange;
            _buildLoadTasks = buildLoadTasks;
        }

        public void Update()
        {
            _workQueue?.Update();
        }

        public void AddLoadTask(Action task, string name)
        {
            _workQueue?.AddTask(task, name);
        }

        public void AddLoadTask(Action<Action> task, string name)
        {
            _workQueue?.AddTask(task, name);
        }

        public void StartGame()
        {
            UIManager.Instance.Navigate(UIModuleName.LOADING_MODULE);
            _workQueue = new WorkQueue();
            _buildLoadTasks?.Invoke(_workQueue);
            _workQueue.StartLoad(OnLoadComplete, OnProgressChange);
        }

        private void OnLoadComplete()
        {
            _gameContext.OnLaunchOver();
            EventManager.Instance.RegisterEvent<LoginStateChangedEvent>(this, OnLoginStateChanged);
            EventManager.Instance.RegisterEvent<UIModuleShownEvent>(this, OnLoginShown);
            UIManager.Instance.Navigate(UIModuleName.LOGIN_MODULE);
        }

        private void OnLoginShown(UIModuleShownEvent evt)
        {
            if (evt.RouteId != UIModuleName.LOGIN_MODULE)
                return;

            EventManager.Instance.UnregisterEvent<UIModuleShownEvent>(OnLoginShown);
            AnnouncementManager.Instance.TryOpenLaunchAnnouncementAboveIfReady();
            CloseLoading();
        }

        private void OnLoginStateChanged(LoginStateChangedEvent change)
        {
            if (change.State == LoginState.Reconnecting)
                UIManager.Instance.Navigate(UIModuleName.RECONNECT_MODULE);
            else
                UIManager.Instance.CloseOverlay(UIModuleName.RECONNECT_MODULE);

            if (change.State == LoginState.SessionExpired)
                ToastHelper.WarningKey("ui.network.session_expired", duration: 5f);
        }

        private void OnProgressChange(float progressValue, string name)
        {
            ShowLoadingProgress(progressValue, name);
            _onProgressChange?.Invoke(progressValue, name);
        }

        private static void ShowLoadingProgress(float progress, string name)
        {
            if (UIManager.Instance == null || !UIManager.Instance.IsReady)
                return;

            EventManager.Instance?.BroadcastEvent(new GameLoadProgressEvent(progress, name));
        }

        private static void CloseLoading()
        {
            UIManager.Instance?.CloseOverlay(UIModuleName.LOADING_MODULE);
        }

        public void Release()
        {
            EventManager.Instance?.UnregisterEvent(this);

            _workQueue?.Release();
            _workQueue = null;
        }
    }
}
