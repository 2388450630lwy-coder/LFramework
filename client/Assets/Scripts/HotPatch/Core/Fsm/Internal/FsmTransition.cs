using System;
using Game.Core;

namespace Game.Core.Internal
{
    internal sealed class FsmTransition<TOwner>
    {
        public Type FromStateType { get; }

        public Type ToStateType { get; }

        public Func<IFsm<TOwner>, bool> Condition { get; }

        public FsmTransition(Type fromStateType, Type toStateType, Func<IFsm<TOwner>, bool> condition)
        {
            FromStateType = fromStateType;
            ToStateType = toStateType;
            Condition = condition;
        }
    }
}
