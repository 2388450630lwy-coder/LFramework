using System;

namespace Game.Core
{
    public class WorkTask
    {
        private Action<Action> _work;
        private Action _syncWork;
        private bool _isDone;
        private bool _workStarted;
        private uint _waitFrame;

        public string Name { get; private set; }
        public bool IsDone => _isDone;

        public void Init(Action<Action> work, string name, uint waitFrame)
        {
            _work = work;
            _syncWork = null;
            Name = name;
            _isDone = false;
            _workStarted = false;
            _waitFrame = waitFrame;
        }

        public void Init(Action work, string name, uint waitFrame)
        {
            _work = null;
            _syncWork = work;
            Name = name;
            _isDone = false;
            _workStarted = false;
            _waitFrame = waitFrame;
        }

        public void DoWork()
        {
            if (_isDone)
            {
                return;
            }

            if (_waitFrame > 0)
            {
                _waitFrame--;
                return;
            }

            if (_work != null)
            {
                if (!_workStarted)
                {
                    _workStarted = true;
                    _work(FinishWork);
                }
                return;
            }

            if (_syncWork != null)
            {
                _syncWork();
            }

            FinishWork();
        }

        private void FinishWork()
        {
            _isDone = true;
            _work = null;
            _syncWork = null;
        }
    }
}
