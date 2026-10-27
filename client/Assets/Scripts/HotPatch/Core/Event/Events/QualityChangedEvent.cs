namespace Game.Core
{
    public readonly struct QualityChangedEvent
    {
        public QualityTier PreviousTier { get; }
        public QualityTier CurrentTier { get; }
        public int TargetFrameRate { get; }
        public float RenderScale { get; }
        public float ShadowDistance { get; }
        public bool IsAutoQuality { get; }

        public QualityChangedEvent(QualityTier previousTier, QualityTier currentTier, int targetFrameRate,
            float renderScale, float shadowDistance, bool isAutoQuality)
        {
            PreviousTier = previousTier;
            CurrentTier = currentTier;
            TargetFrameRate = targetFrameRate;
            RenderScale = renderScale;
            ShadowDistance = shadowDistance;
            IsAutoQuality = isAutoQuality;
        }
    }
}
