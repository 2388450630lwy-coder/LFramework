using System;
using System.Collections.Generic;
using Game.Logger;

namespace Game.Core
{
    public class WorkQueue
    {
        private Queue<WorkTask> _taskQueue = new Queue<WorkTask>();
        private WorkTask _currentTask;
        private Action _loadOver;
        private Action<float, string> _progressChange;
        private bool _isWorking;
        private int _totalCount;
        private int _completedCount;

        public void AddTask(Action<Action> task, string name)
        {
            if (!CanAddTask())
                return;

            WorkTask work = new WorkTask();
            work.Init(task, name, 0);
            _taskQueue.Enqueue(work);
        }

        public void AddTask(Action task, string name)
        {
            if (!CanAddTask())
                return;

            WorkTask work = new WorkTask();
            work.Init(task, name, 0);
            _taskQueue.Enqueue(work);
        }

        public void Update()
        {
            if (!_isWorking)
                return;

            if (_currentTask == null)
            {
                if (_taskQueue.Count == 0)
                {
                    _isWorking = false;
                    _loadOver?.Invoke();
                    return;
                }

                _currentTask = _taskQueue.Dequeue();
            }

            try
            {
                _currentTask.DoWork();
            }
            catch (Exception e)
            {
                GameLogger.LogError($"WorkTask [{_currentTask.Name}] Error: {e}");
                // 任务异常时跳过，避免队列卡死
                _completedCount++;
                ReportProgress(_currentTask.Name);
                _currentTask = null;
                return;
            }

            if (!_currentTask.IsDone)
                return;

            _completedCount++;
            ReportProgress(_currentTask.Name);
            _currentTask = null;
        }

        public void StartLoad(Action loadOver, Action<float, string> progressChange)
        {
            _isWorking = true;
            _loadOver = loadOver;
            _progressChange = progressChange;
            _totalCount = _taskQueue.Count;
            _completedCount = 0;
            _currentTask = null;
        }

        private bool CanAddTask()
        {
            if (_isWorking)
            {
                GameLogger.LogError("Cannot AddTask after StartLoad.");
                return false;
            }

            return true;
        }

        private void ReportProgress(string name)
        {
            float progress = _totalCount > 0 ? (float)_completedCount / _totalCount : 1f;
            _progressChange?.Invoke(progress, name);
        }

        public void Release()
        {
            _taskQueue.Clear();
            _currentTask = null;
            _loadOver = null;
            _progressChange = null;
            _isWorking = false;
            _totalCount = 0;
            _completedCount = 0;
        }
    }
}
