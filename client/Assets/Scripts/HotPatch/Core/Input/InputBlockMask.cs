using System;

namespace Game.Core
{
    [Flags]
    public enum InputBlockMask
    {
        None = 0,
        Gameplay = 1 << 0,
        UI = 1 << 1,
        All = Gameplay | UI,
    }
}
