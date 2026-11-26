using System;

namespace Game.Core
{
    [Flags]
    public enum RedDotType
    {
        None = 0,
        Normal = 1 << 0,
        Tips = 1 << 1,
        CanUpdate = 1 << 2,
        IsNew = 1 << 3,
        Number = 1 << 4,
    }

    public static class RedDotTypeHelper
    {
        public const int TypeBitCount = 5;

        public static readonly RedDotType[] PriorityOrder =
        {
            RedDotType.IsNew,
            RedDotType.CanUpdate,
            RedDotType.Tips,
            RedDotType.Number,
            RedDotType.Normal,
        };
    }
}
