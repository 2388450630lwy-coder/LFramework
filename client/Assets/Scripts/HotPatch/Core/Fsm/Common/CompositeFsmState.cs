using System;
using System.Collections.Generic;
using Game.Core.Internal;
using Game.Logger;

namespace Game.Core
{
    public abstract class CompositeFsmState<TOwner> : FsmState<TOwner> where TOwner : class
    {
        public const int MaxCompositeDepth = 8;

        private readonly Dictionary<Type, FsmState<TOwner>> _childStates = new();
        private readonly List<FsmTransition<TOwner>> _childTransitions = new();

        private Type _defaultChildType;
        private bool _hasConfiguredChildren;
        private bool _hasInitialized;
        private IFsm<TOwner> _fsm;
        private FsmState<TOwner> _currentChild;
        private bool _hasChangedChildThisFrame;
        private float _currentChildStateTime;

        public Type CurrentChildStateType => _currentChild?.GetType();

        public float CurrentChildStateTime => _currentChildStateTime;

        internal FsmState<TOwner> CurrentChild => _currentChild;

        protected CompositeFsmState()
        {
        }

        protected CompositeFsmState(FsmState<TOwner> defaultChild, params FsmState<TOwner>[] otherChildren)
        {
            ConfigureChildrenInternal(defaultChild, otherChildren);
        }

        public bool ConfigureChildren(FsmState<TOwner> defaultChild, IReadOnlyList<FsmState<TOwner>> children)
        {
            if (_hasInitialized)
            {
                GameLogger.LogError( $"CompositeFsmState.ConfigureChildren ignored after Init. State={GetType().Name}");
                return false;
            }

            if (_hasConfiguredChildren)
            {
                GameLogger.LogError( $"CompositeFsmState.ConfigureChildren already configured. State={GetType().Name}");
                return false;
            }

            if (defaultChild == null)
            {
                GameLogger.LogError($"CompositeFsmState.ConfigureChildren defaultChild is null. State={GetType().Name}");
                return false;
            }

            _childStates.Clear();
            _defaultChildType = null;

            if (children != null)
            {
                for (int i = 0; i < children.Count; i++)
                    RegisterChild(children[i]);
            }

            if (!_childStates.ContainsKey(defaultChild.GetType()))
                RegisterChild(defaultChild);

            _defaultChildType = defaultChild.GetType();
            _hasConfiguredChildren = true;
            return true;
        }

        protected void ChangeChildState<TChild>() where TChild : FsmState<TOwner>
        {
            ChangeChildState(typeof(TChild));
        }

        protected void AddChildTransition<TFrom, TTo>(Func<IFsm<TOwner>, bool> condition)
            where TFrom : FsmState<TOwner>
            where TTo : FsmState<TOwner>
        {
            AddChildTransition(typeof(TFrom), typeof(TTo), condition);
        }

        public void AddChildTransition(Type fromStateType, Type toStateType, Func<IFsm<TOwner>, bool> condition)
        {
            if (condition == null)
            {
                GameLogger.LogError($"CompositeFsmState.AddChildTransition failed, condition is null. State={GetType().Name}");
                return;
            }

            if (fromStateType == null || toStateType == null)
            {
                GameLogger.LogError($"CompositeFsmState.AddChildTransition failed, type is null. State={GetType().Name}");
                return;
            }

            if (!_childStates.ContainsKey(fromStateType) || !_childStates.ContainsKey(toStateType))
            {
                GameLogger.LogError($"CompositeFsmState.AddChildTransition failed, child missing. State={GetType().Name}, From={fromStateType.Name}, To={toStateType.Name}");
                return;
            }

            _childTransitions.Add(new FsmTransition<TOwner>(fromStateType, toStateType, condition));
        }

        internal bool TryGetChild(Type childType, out FsmState<TOwner> child)
        {
            return _childStates.TryGetValue(childType, out child);
        }

        internal void CollectActivePath(List<Type> path)
        {
            if (_currentChild == null)
                return;

            path.Add(_currentChild.GetType());

            if (_currentChild is CompositeFsmState<TOwner> nested)
                nested.CollectActivePath(path);
        }

        protected sealed override void OnInit(IFsm<TOwner> fsm)
        {
            _fsm = fsm;
            _hasInitialized = true;

            int depth = CalculateDepth(this, 1);
            if (depth > MaxCompositeDepth)
            {
                GameLogger.LogError($"CompositeFsmState depth overflow. State={GetType().Name}, Depth={depth}, Max={MaxCompositeDepth}");
            }

            foreach (KeyValuePair<Type, FsmState<TOwner>> pair in _childStates)
                SafeInvoke(() => pair.Value.Init(fsm), "OnInit", pair.Key.Name);

            OnCompositeInit(fsm);
        }

        protected sealed override void OnEnter(IFsm<TOwner> fsm)
        {
            _fsm = fsm;
            _hasChangedChildThisFrame = false;
            _currentChildStateTime = 0f;

            OnCompositeEnter(fsm);

            if (_currentChild == null)
                EnterDefaultChild();
        }

        protected sealed override void OnUpdate(IFsm<TOwner> fsm, float elapseSeconds, float realElapseSeconds)
        {
            _hasChangedChildThisFrame = false;

            OnCompositeUpdate(fsm, elapseSeconds, realElapseSeconds);

            if (_currentChild == null || _hasChangedChildThisFrame)
                return;

            _currentChildStateTime += elapseSeconds;
            FsmState<TOwner> child = _currentChild;
            SafeInvoke(() => child.Update(fsm, elapseSeconds, realElapseSeconds), "OnUpdate", child.GetType().Name);

            if (_hasChangedChildThisFrame)
                return;

            TryAutoChildTransition();
        }

        protected sealed override void OnLeave(IFsm<TOwner> fsm, bool isShutdown)
        {
            LeaveCurrentChild(isShutdown);
            OnCompositeLeave(fsm, isShutdown);
            _currentChildStateTime = 0f;
        }

        protected sealed override void OnDestroy(IFsm<TOwner> fsm)
        {
            OnCompositeDestroy(fsm);

            foreach (KeyValuePair<Type, FsmState<TOwner>> pair in _childStates)
                SafeInvoke(() => pair.Value.Destroy(fsm), "OnDestroy", pair.Key.Name);

            _childStates.Clear();
            _childTransitions.Clear();
            _currentChild = null;
            _fsm = null;
        }

        protected virtual void OnCompositeInit(IFsm<TOwner> fsm)
        {
        }

        protected virtual void OnCompositeEnter(IFsm<TOwner> fsm)
        {
        }

        protected virtual void OnCompositeUpdate(IFsm<TOwner> fsm, float elapseSeconds, float realElapseSeconds)
        {
        }

        protected virtual void OnCompositeLeave(IFsm<TOwner> fsm, bool isShutdown)
        {
        }

        protected virtual void OnCompositeDestroy(IFsm<TOwner> fsm)
        {
        }

        private void ConfigureChildrenInternal(FsmState<TOwner> defaultChild, FsmState<TOwner>[] otherChildren)
        {
            if (defaultChild == null)
            {
                GameLogger.LogError($"{GetType().Name} create failed, defaultChild is null.");
                return;
            }

            RegisterChild(defaultChild);
            _defaultChildType = defaultChild.GetType();
            _hasConfiguredChildren = true;

            if (otherChildren == null)
                return;

            for (int i = 0; i < otherChildren.Length; i++)
                RegisterChild(otherChildren[i]);
        }

        private void RegisterChild(FsmState<TOwner> child)
        {
            if (child == null)
                return;

            Type childType = child.GetType();
            if (_childStates.ContainsKey(childType))
            {
                GameLogger.LogError($"CompositeFsmState duplicate child ignored. State={GetType().Name}, Child={childType.Name}");
                return;
            }

            _childStates.Add(childType, child);
        }

        private void EnterDefaultChild()
        {
            if (_defaultChildType == null)
                return;

            ChangeChildState(_defaultChildType);
        }

        private void ChangeChildState(Type childType)
        {
            if (_fsm == null)
            {
                GameLogger.LogError($"CompositeFsmState.ChangeChildState ignored, fsm is null. State={GetType().Name}, Child={childType.Name}");
                return;
            }

            if (!_childStates.TryGetValue(childType, out FsmState<TOwner> nextChild))
            {
                GameLogger.LogError($"CompositeFsmState.ChangeChildState failed, child missing. State={GetType().Name}, Child={childType.Name}");
                return;
            }

            if (_currentChild != null && ReferenceEquals(_currentChild, nextChild))
                return;

            LeaveCurrentChild(false);

            _currentChild = nextChild;
            _currentChildStateTime = 0f;
            _hasChangedChildThisFrame = true;
            SafeInvoke(() => _currentChild.Enter(_fsm), "OnEnter", childType.Name);
        }

        private void LeaveCurrentChild(bool isShutdown)
        {
            if (_currentChild == null)
                return;

            FsmState<TOwner> leaving = _currentChild;
            _currentChild = null;
            SafeInvoke(() => leaving.Leave(_fsm, isShutdown), "OnLeave", leaving.GetType().Name);
        }

        private void TryAutoChildTransition()
        {
            if (_currentChild == null || _fsm == null)
                return;

            Type currentType = _currentChild.GetType();

            for (int i = 0; i < _childTransitions.Count; i++)
            {
                FsmTransition<TOwner> transition = _childTransitions[i];
                if (transition.FromStateType != currentType)
                    continue;

                bool matched = false;
                try
                {
                    matched = transition.Condition(_fsm);
                }
                catch (Exception error)
                {
                    GameLogger.LogError( $"CompositeFsmState child transition error. State={GetType().Name}, " +
                        $"From={transition.FromStateType.Name}, To={transition.ToStateType.Name}, Error={error}");
                    continue;
                }

                if (!matched)
                    continue;

                ChangeChildState(transition.ToStateType);
                return;
            }
        }

        private static int CalculateDepth(FsmState<TOwner> state, int currentDepth)
        {
            if (state is not CompositeFsmState<TOwner> composite)
                return currentDepth;

            int maxDepth = currentDepth;
            foreach (KeyValuePair<Type, FsmState<TOwner>> pair in composite._childStates)
            {
                int childDepth = CalculateDepth(pair.Value, currentDepth + 1);
                if (childDepth > maxDepth)
                    maxDepth = childDepth;
            }

            return maxDepth;
        }

        private void SafeInvoke(Action action, string lifecycleName, string stateName)
        {
            try
            {
                action?.Invoke();
            }
            catch (Exception error)
            {
                GameLogger.LogError($"CompositeFsmState callback error. Composite={GetType().Name}, Lifecycle={lifecycleName}, State={stateName}, Error={error}");
            }
        }
    }
}
