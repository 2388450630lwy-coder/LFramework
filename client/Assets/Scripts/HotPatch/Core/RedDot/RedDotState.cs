namespace Game.Core
{
    public readonly struct RedDotState
    {
        public static readonly RedDotState Empty = new(0L, 0, 0, 0, RedDotType.None);

        public readonly long PathHash;
        public readonly int SelfCount;
        public readonly int TotalCount;
        public readonly int NumberCount;
        public readonly RedDotType EffectiveType;

        public bool Visible => TotalCount > 0;

        public RedDotState(long pathHash, int selfCount, int totalCount, int numberCount, RedDotType effectiveType)
        {
            PathHash = pathHash;
            SelfCount = selfCount;
            TotalCount = totalCount;
            NumberCount = numberCount;
            EffectiveType = effectiveType;
        }
    }
}
