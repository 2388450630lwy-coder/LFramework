namespace Game.Core
{
    public readonly struct RedDotState
    {
        public static readonly RedDotState Empty = new(string.Empty, 0, 0, 0, RedDotType.None);

        public readonly string Path;
        public readonly int SelfCount;
        public readonly int TotalCount;
        public readonly int NumberCount;
        public readonly RedDotType EffectiveType;

        public bool Visible => TotalCount > 0;

        public RedDotState(string path, int selfCount, int totalCount, int numberCount, RedDotType effectiveType)
        {
            Path = path ?? string.Empty;
            SelfCount = selfCount;
            TotalCount = totalCount;
            NumberCount = numberCount;
            EffectiveType = effectiveType;
        }
    }
}
