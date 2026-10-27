using Game.Core;
using UnityEngine;

namespace Debugger
{
    public class QualityInformationWindow : DebuggerWindowBase
    {
        private static readonly int[] TargetFpsOptions = { 30, 45, 60, 90, 120 };

        private bool _applyExpensiveChanges = true;

        protected override void OnDrawScrollableWindow()
        {
            if (!QualityManager.TryGetInstance(out QualityManager qualityManager))
            {
                DrawFallbackQualitySettings();
                return;
            }

            DrawQualityManagerPanel(qualityManager);
            DrawEngineQualitySummary();
        }

        private void DrawQualityManagerPanel(QualityManager qualityManager)
        {
            QualityTierInfo info = qualityManager.GetCurrentTierInfo();
            QualityTier recommendedTier = qualityManager.DetectRecommendedTier();

            GUILayout.Label("<b>QualityManager</b>");
            GUILayout.BeginVertical("box");
            {
                DrawItem("Current Tier", $"{info.TierName} ({(int)info.Tier})");
                DrawItem("Auto Quality", info.IsAutoQuality ? "On" : "Off");
                DrawItem("Config Ready", qualityManager.IsConfigReady ? "Yes" : "No");
                DrawItem("Recommended Tier", qualityManager.GetTierDisplayName(recommendedTier));
                DrawItem("Target FPS", info.TargetFrameRate.ToString());
                DrawItem("GPU Device", info.GpuDeviceName);
                DrawItem("Matched GPU Profile", info.MatchedGpuProfileId >= 0 ? info.MatchedGpuProfileId.ToString() : "None");
                DrawItem("Active URP Asset", info.ActiveUrpAssetName);
                DrawItem("Render Scale", info.RenderScale.ToString("F2"));
                DrawItem("Shadow Distance", info.ShadowDistance.ToString("F1"));
                DrawItem("MSAA", info.MsaaSampleCount.ToString());
                DrawItem("LOD Bias", info.LodBias.ToString("F2"));
            }
            GUILayout.EndVertical();

            GUILayout.Label("<b>Controls</b>");
            GUILayout.BeginVertical("box");
            {
                bool isAutoQuality = GUILayout.Toggle(info.IsAutoQuality, "Auto Quality");
                if (isAutoQuality != info.IsAutoQuality)
                    qualityManager.SetAutoQuality(isAutoQuality, _applyExpensiveChanges);

                _applyExpensiveChanges = GUILayout.Toggle(_applyExpensiveChanges, "Apply expensive changes on quality level change.");

                if (GUILayout.Button("Apply Recommended Tier"))
                    qualityManager.ApplyAutoQuality(_applyExpensiveChanges);

                DrawTierSelectionGrid(qualityManager, info.Tier, _applyExpensiveChanges);
                DrawTargetFpsButtons(qualityManager, info.TargetFrameRate);
            }
            GUILayout.EndVertical();
        }

        private static void DrawTierSelectionGrid(QualityManager qualityManager, QualityTier currentTier, bool applyExpensiveChanges)
        {
            if (QualitySettings.names == null || QualitySettings.names.Length == 0)
                return;

            GUILayout.Label("Manual Tier");
            int currentIndex = Mathf.Clamp((int)currentTier, 0, QualitySettings.names.Length - 1);
            int newIndex = GUILayout.SelectionGrid(currentIndex, QualitySettings.names, 3, "toggle");
            if (newIndex == currentIndex)
                return;

            qualityManager.SetQuality((QualityTier)newIndex, applyExpensiveChanges);
        }

        private static void DrawTargetFpsButtons(QualityManager qualityManager, int currentTargetFps)
        {
            GUILayout.Label("Target FPS");
            GUILayout.BeginHorizontal();
            for (int i = 0; i < TargetFpsOptions.Length; i++)
            {
                int fps = TargetFpsOptions[i];
                bool isSelected = currentTargetFps == fps;
                if (GUILayout.Toggle(isSelected, fps.ToString(), "Button") && !isSelected)
                    qualityManager.SetTargetFrameRate(fps);
            }
            GUILayout.EndHorizontal();
        }

        private static void DrawEngineQualitySummary()
        {
            if (QualitySettings.names == null || QualitySettings.names.Length == 0)
                return;

            int qualityIndex = QualitySettings.GetQualityLevel();
            GUILayout.Label("<b>Engine QualitySettings</b>");
            GUILayout.BeginVertical("box");
            {
                DrawItem("Unity Quality Index", qualityIndex.ToString());
                DrawItem("Unity Quality Name", QualitySettings.names[qualityIndex]);
                DrawItem("Active Color Space", QualitySettings.activeColorSpace.ToString());
                DrawItem("Master Texture Limit", QualitySettings.globalTextureMipmapLimit.ToString());
                DrawItem("Anti Aliasing (QS)", QualitySettings.antiAliasing.ToString());
                DrawItem("Shadow Distance (QS)", QualitySettings.shadowDistance.ToString());
                DrawItem("LOD Bias (QS)", QualitySettings.lodBias.ToString());
                DrawItem("VSync Count", QualitySettings.vSyncCount.ToString());
            }
            GUILayout.EndVertical();
        }

        private static void DrawFallbackQualitySettings()
        {
            GUILayout.Label("<b>Quality</b>");
            GUILayout.BeginVertical("box");
            DrawItem("Status", "QualityManager is not initialized.");
            GUILayout.EndVertical();

            DrawEngineQualitySummary();
        }
    }
}
