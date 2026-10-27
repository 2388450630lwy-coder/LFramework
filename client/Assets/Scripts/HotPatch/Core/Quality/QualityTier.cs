namespace Game.Core
{
    /// <summary>
    /// 逻辑画质档位，与 Unity QualitySettings index 及 URP_Asset_Tier* 一一对应。
    /// </summary>
    public enum QualityTier
    {
        VeryLow = 0,
        Low = 1,
        Medium = 2,
        High = 3,
        VeryHigh = 4,
        Ultra = 5,
    }

    /// <summary>
    /// 档位参数（配表 / fallback → 引擎应用）。
    /// </summary>
    public sealed class QualityTierProfile
    {
        public QualityTier Tier;
        public string DisplayName;
        public int UnityQualityIndex;
        public int TargetFrameRate;
        public float RenderScale;
        public float ShadowDistance;
        public int MsaaSampleCount;
        public float LodBias;
        public int MaximumLodLevel;
        public int GlobalTextureMipmapLimit;
        public int ParticleRaycastBudget;
        public int VSyncCount;
    }

    /// <summary>
    /// 运行时画质快照（调试 / UI）。
    /// </summary>
    public sealed class QualityTierInfo
    {
        public QualityTier Tier;
        public string TierName;
        public bool IsAutoQuality;
        public int TargetFrameRate;
        public float RenderScale;
        public float ShadowDistance;
        public int MsaaSampleCount;
        public float LodBias;
        public string ActiveUrpAssetName;
        public int MatchedGpuProfileId;
        public string GpuDeviceName;
    }
}
