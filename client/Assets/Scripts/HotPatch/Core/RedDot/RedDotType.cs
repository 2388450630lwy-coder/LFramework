namespace Game.Core
{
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

        public static readonly RedDotType[] AnnouncementPriorityOrder =
        {
            RedDotType.Normal,
            RedDotType.IsNew,
            RedDotType.Number,
            RedDotType.CanUpdate,
            RedDotType.Tips,
        };

        public static RedDotType[] GetPriorityOrder(long pathHash)
        {
            return pathHash switch
            {
                RedDotPaths.Root_Announcement => AnnouncementPriorityOrder,
                _ => PriorityOrder,
            };
        }
    }
}
