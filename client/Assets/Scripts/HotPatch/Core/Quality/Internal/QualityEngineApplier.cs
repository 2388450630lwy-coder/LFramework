using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.Core.Internal
{
    internal static class QualityEngineApplier
    {
        public static void Apply(QualityTierProfile profile, bool applyExpensiveChanges)
        {
            int qualityIndex = Mathf.Clamp(profile.UnityQualityIndex, 0, QualitySettings.names.Length - 1);
            QualitySettings.SetQualityLevel(qualityIndex, applyExpensiveChanges);

            QualitySettings.lodBias = profile.LodBias;
            QualitySettings.maximumLODLevel = profile.MaximumLodLevel;
            QualitySettings.globalTextureMipmapLimit = profile.GlobalTextureMipmapLimit;
            QualitySettings.particleRaycastBudget = profile.ParticleRaycastBudget;
            QualitySettings.vSyncCount = profile.VSyncCount;
        }

        public static string GetActiveUrpAssetName()
        {
            RenderPipelineAsset pipeline = QualitySettings.renderPipeline;
            return pipeline != null ? pipeline.name : string.Empty;
        }

        public static float GetActiveRenderScale()
        {
            if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset urpAsset)
                return urpAsset.renderScale;

            return 1f;
        }

        public static float GetActiveShadowDistance()
        {
            if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset urpAsset)
                return urpAsset.shadowDistance;

            return QualitySettings.shadowDistance;
        }

        public static int GetActiveMsaaSampleCount()
        {
            if (QualitySettings.renderPipeline is UniversalRenderPipelineAsset urpAsset)
                return (int)urpAsset.msaaSampleCount;

            return QualitySettings.antiAliasing;
        }
    }
}
