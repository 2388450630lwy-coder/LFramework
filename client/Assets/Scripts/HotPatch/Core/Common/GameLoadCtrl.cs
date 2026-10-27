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
            _workQueue = new WorkQueue();
            _buildLoadTasks?.Invoke(_workQueue);
            _workQueue.StartLoad(OnLoadComplete, OnProgressChange);
        }

        private void OnLoadComplete()
        {
            _gameContext.OnLaunchOver();
            UIManager.Instance.Open(UIModuleName.LOGIN_MODULE);
            AnnouncementManager.Instance.TryOpenLaunchAnnouncementAboveIfReady();
        }

        private void OnProgressChange(float progressValue, string name)
        {
            _onProgressChange?.Invoke(progressValue, name);
        }

        public void Release()
        {
            _workQueue?.Release();
            _workQueue = null;
        }
    }
}
