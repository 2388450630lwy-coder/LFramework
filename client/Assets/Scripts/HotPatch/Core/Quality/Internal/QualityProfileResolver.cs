using cfg;

namespace Game.Core.Internal
{
    internal static class QualityProfileResolver
    {
        public static QualityTierProfile Resolve(QualityTier tier)
        {
            if (ConfigDataManager.Instance != null
                && ConfigDataManager.Instance.IsLoaded && ConfigDataManager.Instance.TbQualityTier != null)
            {
                foreach (QualityTierConfig config in ConfigDataManager.Instance.TbQualityTier.DataList)
                {
                    if (config.Tier == (int)tier)
                        return ToProfile(tier, config);
                }
            }

            return GetDefaultProfile(tier);
        }

        private static QualityTierProfile ToProfile(QualityTier tier, QualityTierConfig config)
        {
            return new QualityTierProfile
            {
                Tier = tier,
                DisplayName = config.Name,
                UnityQualityIndex = config.UnityQualityIndex,
                TargetFrameRate = config.TargetFps,
                RenderScale = config.RenderScale,
                ShadowDistance = config.ShadowDistance,
                MsaaSampleCount = config.Msaa,
                LodBias = config.LodBias,
                MaximumLodLevel = config.MaximumLodLevel,
                GlobalTextureMipmapLimit = config.GlobalTextureMipmapLimit,
                ParticleRaycastBudget = config.ParticleRaycastBudget,
                VSyncCount = config.VSyncCount,
            };
        }

        private static QualityTierProfile GetDefaultProfile(QualityTier tier)
        {
            switch (tier)
            {
                case QualityTier.VeryLow:
                    return Create(tier, "Very Low", 30, 0.60f, 15f, 1, 0.3f, 0, 1, 4, 0);
                case QualityTier.Low:
                    return Create(tier, "Low", 30, 0.70f, 20f, 1, 0.4f, 0, 0, 16, 0);
                case QualityTier.Medium:
                    return Create(tier, "Medium", 45, 0.85f, 25f, 1, 0.7f, 0, 0, 64, 1);
                case QualityTier.High:
                    return Create(tier, "High", 60, 0.90f, 40f, 1, 1.0f, 0, 0, 256, 1);
                case QualityTier.VeryHigh:
                    return Create(tier, "Very High", 60, 1.00f, 70f, 2, 1.5f, 0, 0, 1024, 1);
                case QualityTier.Ultra:
                    return Create(tier, "Ultra", 60, 1.00f, 120f, 2, 2.0f, 0, 0, 4096, 1);
                default:
                    return GetDefaultProfile(QualityTier.Medium);
            }
        }

        private static QualityTierProfile Create(QualityTier tier, string displayName, int targetFps, float renderScale,
            float shadowDistance, int msaa, float lodBias, int maxLodLevel, int mipmapLimit, int particleBudget, int vSync)
        {
            return new QualityTierProfile
            {
                Tier = tier,
                DisplayName = displayName,
                UnityQualityIndex = (int)tier,
                TargetFrameRate = targetFps,
                RenderScale = renderScale,
                ShadowDistance = shadowDistance,
                MsaaSampleCount = msaa,
                LodBias = lodBias,
                MaximumLodLevel = maxLodLevel,
                GlobalTextureMipmapLimit = mipmapLimit,
                ParticleRaycastBudget = particleBudget,
                VSyncCount = vSync,
            };
        }
    }
}
