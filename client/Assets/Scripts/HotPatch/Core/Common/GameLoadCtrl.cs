using System;
using Game.Core.UI.Module;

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
            UIManager.Instance.Open(UIModuleName.LOADING_MODULE);
            _workQueue = new WorkQueue();
            _buildLoadTasks?.Invoke(_workQueue);
            _workQueue.StartLoad(OnLoadComplete, OnProgressChange);
        }

        private void OnLoadComplete()
        {
            _gameContext.OnLaunchOver();
            EventManager.Instance.RegisterEvent<UIModuleShownEvent>(this, OnLoginShown);
            UIManager.Instance.Open(UIModuleName.LOGIN_MODULE);
        }

        private void OnLoginShown(UIModuleShownEvent evt)
        {
            if (evt.ModuleKey != UIModuleName.LOGIN_MODULE)
                return;

            EventManager.Instance.UnregisterEvent(this);
            AnnouncementManager.Instance.TryOpenLaunchAnnouncementAboveIfReady();
            CloseLoading();
        }

        private void OnProgressChange(float progressValue, string name)
        {
            ShowLoadingProgress(progressValue, name);
            _onProgressChange?.Invoke(progressValue, name);
        }

        private static void ShowLoadingProgress(float progress, string name)
        {
            if (!UIManager.TryGetInstance(out UIManager uiManager) || !uiManager.IsReady)
                return;

            if (EventManager.TryGetInstance(out EventManager eventManager))
                eventManager.BroadcastEvent(new GameLoadProgressEvent(progress, name));
        }

        private static void CloseLoading()
        {
            if (!UIManager.TryGetInstance(out UIManager uiManager) || !uiManager.IsReady)
                return;

            if (uiManager.IsShowing(UIModuleName.LOADING_MODULE))
                uiManager.Close(UIModuleName.LOADING_MODULE);
        }

        public void Release()
        {
            if (EventManager.TryGetInstance(out EventManager eventManager))
                eventManager.UnregisterEvent(this);

            _workQueue?.Release();
            _workQueue = null;
        }
    }
}
