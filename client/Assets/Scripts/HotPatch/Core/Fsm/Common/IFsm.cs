using System;
using System.Collections.Generic;

namespace Game.Core
{
    public interface IFsm<TOwner>
    {
        string Name { get; }

        TOwner Owner { get; }

        Type CurrentStateType { get; }

        Type CurrentLeafStateType { get; }

        bool IsRunning { get; }

        bool IsPaused { get; }

        float CurrentStateTime { get; }

        void Start<TState>() where TState : FsmState<TOwner>;

        void ChangeState<TState>() where TState : FsmState<TOwner>;

        void Pause();

        void Resume();

        void SetData(string key, object data);

        T GetData<T>(string key);

        bool TryGetData<T>(string key, out T data);

        bool HasData(string key);

        void RemoveData(string key);

        void AddTransition<TFrom, TTo>(Func<IFsm<TOwner>, bool> condition)
            where TFrom : FsmState<TOwner>
            where TTo : FsmState<TOwner>;

        void AddTransition(Type fromStateType, Type toStateType, Func<IFsm<TOwner>, bool> condition);

        bool IsInState<TState>() where TState : FsmState<TOwner>;

        void GetActiveStatePath(List<Type> path);
    }
}
