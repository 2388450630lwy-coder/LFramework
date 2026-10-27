namespace Game.Core
{
    public readonly struct RedDotState
    {
        public static readonly RedDotState Empty = new(0L, 0, 0, 0);

        public readonly long PathHash;
        public readonly int SelfCount;
        public readonly int TotalCount;
        public readonly RedDotType EffectiveType;

        public bool Visible => TotalCount > 0;

        public RedDotState(long pathHash, int selfCount, int totalCount, RedDotType effectiveType)
        {
            PathHash      = pathHash;
            SelfCount     = selfCount;
            TotalCount    = totalCount;
            EffectiveType = effectiveType;
        }
    }
}
