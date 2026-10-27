using System;
using System.Collections.Generic;
using Game.Core;
using Game.Logger;

namespace Game.Core.Internal
{
    internal sealed class Fsm<TOwner> : IFsm<TOwner>, IFsmInternal where TOwner : class
    {
        private readonly Dictionary<Type, FsmState<TOwner>> _states = new();
        private readonly List<FsmTransition<TOwner>> _transitions = new();
        private readonly FsmDataBag _dataBag = new();

        private FsmState<TOwner> _currentState;
        private bool _isRunning;
        private bool _isPaused;
        private bool _isDestroyed;
        private bool _hasChangedStateThisFrame;
        private float _currentStateTime;

        public string Name { get; }

        public TOwner Owner { get; }

        public Type OwnerType => typeof(TOwner);

        public Type CurrentStateType => _currentState?.GetType();

        public Type CurrentLeafStateType
        {
            get
            {
                FsmState<TOwner> state = _currentState;
                while (state is CompositeFsmState<TOwner> composite)
                {
                    FsmState<TOwner> child = composite.CurrentChild;
                    if (child == null)
                        break;

                    state = child;
                }

                return state?.GetType();
            }
        }

        public bool IsRunning => _isRunning;

        public bool IsPaused => _isPaused;

        public bool IsDestroyed => _isDestroyed;

        public float CurrentStateTime => _currentStateTime;

        public Fsm(string name, TOwner owner, FsmState<TOwner>[] states)
        {
            Name = name;
            Owner = owner;

            for (int i = 0; i < states.Length; i++)
            {
                FsmState<TOwner> state = states[i];
                if (state == null)
                    continue;

                Type stateType = state.GetType();
                if (_states.ContainsKey(stateType))
                {
                    GameLogger.LogError($"Fsm create duplicate state ignored. Name={name}, State={stateType.Name}");
                    continue;
                }

                _states.Add(stateType, state);
            }

            foreach (KeyValuePair<Type, FsmState<TOwner>> pair in _states)
                SafeInvoke(() => pair.Value.Init(this), "OnInit", pair.Key.Name);
        }

        public void Start<TState>() where TState : FsmState<TOwner>
        {
            if (_isDestroyed)
            {
                GameLogger.LogError($"Fsm.Start ignored, fsm destroyed. Name={Name}");
                return;
            }

            if (_isRunning)
            {
                GameLogger.LogError($"Fsm.Start ignored, already running. Name={Name}");
                return;
            }

            if (!TryGetState<TState>(out FsmState<TOwner> state))
            {
                GameLogger.LogError($"Fsm.Start failed, state missing. Name={Name}, State={typeof(TState).Name}");
                return;
            }

            _isRunning = true;
            _currentStateTime = 0f;
            _currentState = state;
            SafeInvoke(() => _currentState.Enter(this), "OnEnter", typeof(TState).Name);
        }

        public void ChangeState<TState>() where TState : FsmState<TOwner>
        {
            ChangeState(typeof(TState));
        }

        public void Pause()
        {
            if (!_isRunning || _isDestroyed)
                return;

            _isPaused = true;
        }

        public void Resume()
        {
            if (!_isRunning || _isDestroyed)
                return;

            _isPaused = false;
        }

        public void SetData(string key, object data)
        {
            if (_isDestroyed)
                return;

            _dataBag.Set(key, data);
        }

        public T GetData<T>(string key)
        {
            if (TryGetData(key, out T data))
                return data;

            return default;
        }

        public bool TryGetData<T>(string key, out T data)
        {
            data = default;

            if (_isDestroyed)
                return false;

            return _dataBag.TryGet(key, out data);
        }

        public bool HasData(string key)
        {
            if (_isDestroyed)
                return false;

            return _dataBag.Has(key);
        }

        public void RemoveData(string key)
        {
            if (_isDestroyed)
                return;

            _dataBag.Remove(key);
        }

        public void AddTransition<TFrom, TTo>(Func<IFsm<TOwner>, bool> condition)
            where TFrom : FsmState<TOwner>
            where TTo : FsmState<TOwner>
        {
            AddTransition(typeof(TFrom), typeof(TTo), condition);
        }

        public void AddTransition(Type fromStateType, Type toStateType, Func<IFsm<TOwner>, bool> condition)
        {
            if (_isDestroyed)
                return;

            if (condition == null)
            {
                GameLogger.LogError($"Fsm.AddTransition failed, condition is null. Name={Name}");
                return;
            }

            if (fromStateType == null || toStateType == null)
            {
                GameLogger.LogError($"Fsm.AddTransition failed, type is null. Name={Name}");
                return;
            }

            if (!_states.ContainsKey(fromStateType) || !_states.ContainsKey(toStateType))
            {
                GameLogger.LogError($"Fsm.AddTransition failed, state missing. Name={Name}, From={fromStateType.Name}, To={toStateType.Name}");
                return;
            }

            _transitions.Add(new FsmTransition<TOwner>(fromStateType, toStateType, condition));
        }

        public bool IsInState<TState>() where TState : FsmState<TOwner>
        {
            if (_currentState == null)
                return false;

            Type targetType = typeof(TState);
            FsmState<TOwner> state = _currentState;
            while (state != null)
            {
                if (state.GetType() == targetType)
                    return true;

                if (state is CompositeFsmState<TOwner> composite)
                    state = composite.CurrentChild;
                else
                    break;
            }

            return false;
        }

        public void GetActiveStatePath(List<Type> path)
        {
            if (path == null)
                return;

            path.Clear();

            if (_currentState == null)
                return;

            path.Add(_currentState.GetType());

            if (_currentState is CompositeFsmState<TOwner> composite)
                composite.CollectActivePath(path);
        }

        public void Update(float elapseSeconds, float realElapseSeconds)
        {
            if (_isDestroyed || !_isRunning || _isPaused || _currentState == null)
                return;

            _hasChangedStateThisFrame = false;
            _currentStateTime += elapseSeconds;

            FsmState<TOwner> state = _currentState;
            SafeInvoke(() => state.Update(this, elapseSeconds, realElapseSeconds), "OnUpdate", state.GetType().Name);

            if (_isDestroyed || !_isRunning || _isPaused || _hasChangedStateThisFrame)
                return;

            TryAutoTransition();
        }

        public void Shutdown()
        {
            if (_isDestroyed)
                return;

            if (_currentState != null)
            {
                FsmState<TOwner> leaving = _currentState;
                SafeInvoke(() => leaving.Leave(this, true), "OnLeave", leaving.GetType().Name);
                _currentState = null;
            }

            foreach (KeyValuePair<Type, FsmState<TOwner>> pair in _states)
                SafeInvoke(() => pair.Value.Destroy(this), "OnDestroy", pair.Key.Name);

            _states.Clear();
            _transitions.Clear();
            _dataBag.Clear();

            _isRunning = false;
            _isPaused = false;
            _isDestroyed = true;
            _currentStateTime = 0f;
        }

        private void ChangeState(Type stateType)
        {
            if (_isDestroyed)
            {
                GameLogger.LogError($"Fsm.ChangeState ignored, fsm destroyed. Name={Name}");
                return;
            }

            if (!_isRunning)
            {
                GameLogger.LogError($"Fsm.ChangeState ignored, not started. Name={Name}, State={stateType.Name}");
                return;
            }

            if (!_states.TryGetValue(stateType, out FsmState<TOwner> nextState))
            {
                GameLogger.LogError($"Fsm.ChangeState failed, state missing. Name={Name}, State={stateType.Name}");
                return;
            }

            if (_currentState != null && ReferenceEquals(_currentState, nextState))
                return;

            FsmState<TOwner> previous = _currentState;
            if (previous != null)
                SafeInvoke(() => previous.Leave(this, false), "OnLeave", previous.GetType().Name);

            _currentState = nextState;
            _currentStateTime = 0f;
            _hasChangedStateThisFrame = true;
            SafeInvoke(() => _currentState.Enter(this), "OnEnter", stateType.Name);
        }

        private void TryAutoTransition()
        {
            if (_currentState == null)
                return;

            Type currentType = _currentState.GetType();

            for (int i = 0; i < _transitions.Count; i++)
            {
                FsmTransition<TOwner> transition = _transitions[i];
                if (transition.FromStateType != currentType)
                    continue;

                bool matched = false;
                try
                {
                    matched = transition.Condition(this);
                }
                catch (Exception error)
                {
                    GameLogger.LogError($"Fsm transition condition error. Name={Name}, From={transition.FromStateType.Name}, To={transition.ToStateType.Name}, Error={error}");
                    continue;
                }

                if (!matched)
                    continue;

                ChangeState(transition.ToStateType);
                return;
            }
        }

        private bool TryGetState<TState>(out FsmState<TOwner> state) where TState : FsmState<TOwner>
        {
            return _states.TryGetValue(typeof(TState), out state);
        }

        private void SafeInvoke(Action action, string lifecycleName, string stateName)
        {
            try
            {
                action?.Invoke();
            }
            catch (Exception error)
            {
                GameLogger.LogError($"Fsm state callback error. Name={Name}, Lifecycle={lifecycleName}, State={stateName}, Error={error}");
            }
        }
    }
}
