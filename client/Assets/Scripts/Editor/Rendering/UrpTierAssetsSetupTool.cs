using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.Editor.Rendering
{
    /// <summary>
    /// 创建六档 URP Asset（Tier0~Tier5），并将 QualitySettings 每档绑定到独立 Pipeline。
    /// </summary>
    public static class UrpTierAssetsSetupTool
    {
        private const string MenuRoot = "游戏框架/渲染";
        private const string SettingsFolder = "Assets/Settings/URP";
        private const string MobileRendererPath = SettingsFolder + "/URP_Renderer_Mobile.asset";
        private const string PcRendererPath = SettingsFolder + "/URP_Renderer_PC.asset";
        private const string SetupDonePath = SettingsFolder + "/urp_tier6.done";

        private static readonly TierSpec[] TierSpecs =
        {
            new TierSpec(0, "VeryLow", "URP_Asset_Tier0_VeryLow", false, 0.60f, 1, 15f, 1, 1024, 2, false),
            new TierSpec(1, "Low", "URP_Asset_Tier1_Low", false, 0.70f, 1, 20f, 1, 1024, 2, false),
            new TierSpec(2, "Medium", "URP_Asset_Tier2_Medium", false, 0.85f, 1, 25f, 1, 1024, 2, false),
            new TierSpec(3, "High", "URP_Asset_Tier3_High", true, 0.90f, 1, 40f, 2, 2048, 4, true),
            new TierSpec(4, "VeryHigh", "URP_Asset_Tier4_VeryHigh", true, 1.00f, 2, 70f, 2, 2048, 4, true),
            new TierSpec(5, "Ultra", "URP_Asset_Tier5_Ultra", true, 1.00f, 2, 120f, 4, 2048, 4, true),
        };

        [MenuItem(MenuRoot + "/创建六档 URP Asset", false, 110)]
        public static void RunMenu()
        {
            if (!IsUrpInstalled())
            {
                EditorUtility.DisplayDialog("URP 未安装", "请先安装 Universal RP 后再执行。", "确定");
                return;
            }

            Run(showSuccessDialog: true);
        }

        [MenuItem(MenuRoot + "/创建六档 URP Asset", true)]
        private static bool RunMenuValidate()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        public static void Run(bool showSuccessDialog)
        {
            EnsureFolder(SettingsFolder);

            UniversalRendererData mobileRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(MobileRendererPath);
            UniversalRendererData pcRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(PcRendererPath);
            if (mobileRenderer == null || pcRenderer == null)
            {
                EditorUtility.DisplayDialog("缺少 Renderer", "请先执行「URP Phase1 初始化」创建 Mobile/PC Renderer。", "确定");
                return;
            }

            UniversalRenderPipelineAsset[] tierAssets = new UniversalRenderPipelineAsset[TierSpecs.Length];
            for (int i = 0; i < TierSpecs.Length; i++)
            {
                tierAssets[i] = CreateOrUpdateTierAsset(TierSpecs[i], mobileRenderer, pcRenderer);
            }

            BindQualitySettings(tierAssets);
            BindGraphicsSettings(tierAssets[TierSpecs.Length - 1]);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), SetupDonePath),
                $"completed_at={DateTime.Now:O}");

            if (showSuccessDialog)
            {
                EditorUtility.DisplayDialog("六档 URP 完成",
                    "已创建 URP_Asset_Tier0~Tier5，并绑定 Quality 六档。\n请在 Play 模式下验证 QualityManager 切档效果。",
                    "确定");
            }
        }

        private static bool IsUrpInstalled()
        {
            return Type.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset, Unity.RenderPipelines.Universal.Runtime") != null;
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
                return;

            if (!AssetDatabase.IsValidFolder("Assets/Settings"))
                AssetDatabase.CreateFolder("Assets", "Settings");

            AssetDatabase.CreateFolder("Assets/Settings", "URP");
        }

        private static UniversalRenderPipelineAsset CreateOrUpdateTierAsset(
            TierSpec spec, UniversalRendererData mobileRenderer, UniversalRendererData pcRenderer)
        {
            string assetPath = $"{SettingsFolder}/{spec.AssetName}.asset";
            UniversalRendererData renderer = spec.UsePcRenderer ? pcRenderer : mobileRenderer;

            UniversalRenderPipelineAsset asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
                asset.name = spec.AssetName;
                AssetDatabase.CreateAsset(asset, assetPath);

                SerializedObject createObject = new SerializedObject(asset);
                SetRendererList(createObject, renderer);
                createObject.ApplyModifiedPropertiesWithoutUndo();
            }

            SerializedObject pipelineObject = new SerializedObject(asset);
            SetRendererList(pipelineObject, renderer);
            SetInt(pipelineObject, "m_MSAA", spec.Msaa);
            SetFloat(pipelineObject, "m_RenderScale", spec.RenderScale);
            SetFloat(pipelineObject, "m_ShadowDistance", spec.ShadowDistance);
            SetInt(pipelineObject, "m_ShadowCascadeCount", spec.ShadowCascadeCount);
            SetInt(pipelineObject, "m_MainLightShadowmapResolution", spec.MainLightShadowResolution);
            SetInt(pipelineObject, "m_AdditionalLightsPerObjectLimit", spec.AdditionalLights);
            SetBool(pipelineObject, "m_SupportsHDR", spec.SupportsHdr);
            SetBool(pipelineObject, "m_MainLightShadowsSupported", true);
            SetBool(pipelineObject, "m_UseSRPBatcher", true);
            pipelineObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void SetRendererList(SerializedObject pipelineObject, UniversalRendererData renderer)
        {
            SerializedProperty rendererList = pipelineObject.FindProperty("m_RendererDataList");
            rendererList.ClearArray();
            rendererList.InsertArrayElementAtIndex(0);
            rendererList.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
            pipelineObject.FindProperty("m_DefaultRendererIndex").intValue = 0;
        }

        private static void BindGraphicsSettings(UniversalRenderPipelineAsset ultraAsset)
        {
            GraphicsSettings.defaultRenderPipeline = ultraAsset;

            UnityEngine.Object graphicsSettings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0];
            SerializedObject graphicsObject = new SerializedObject(graphicsSettings);
            graphicsObject.FindProperty("m_CustomRenderPipeline").objectReferenceValue = ultraAsset;
            graphicsObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BindQualitySettings(UniversalRenderPipelineAsset[] tierAssets)
        {
            UnityEngine.Object qualitySettings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0];
            SerializedObject qualityObject = new SerializedObject(qualitySettings);
            SerializedProperty qualityArray = qualityObject.FindProperty("m_QualitySettings");

            int count = Math.Min(qualityArray.arraySize, tierAssets.Length);
            for (int i = 0; i < count; i++)
            {
                SerializedProperty element = qualityArray.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("customRenderPipeline").objectReferenceValue = tierAssets[i];
            }

            qualityObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetInt(SerializedObject target, string propertyName, int value)
        {
            SerializedProperty property = target.FindProperty(propertyName);
            if (property != null)
                property.intValue = value;
        }

        private static void SetFloat(SerializedObject target, string propertyName, float value)
        {
            SerializedProperty property = target.FindProperty(propertyName);
            if (property != null)
                property.floatValue = value;
        }

        private static void SetBool(SerializedObject target, string propertyName, bool value)
        {
            SerializedProperty property = target.FindProperty(propertyName);
            if (property != null)
                property.boolValue = value;
        }

        private readonly struct TierSpec
        {
            public int Index { get; }
            public string Label { get; }
            public string AssetName { get; }
            public bool UsePcRenderer { get; }
            public float RenderScale { get; }
            public int Msaa { get; }
            public float ShadowDistance { get; }
            public int ShadowCascadeCount { get; }
            public int MainLightShadowResolution { get; }
            public int AdditionalLights { get; }
            public bool SupportsHdr { get; }

            public TierSpec(int index, string label, string assetName, bool usePcRenderer, float renderScale, int msaa,
                float shadowDistance, int shadowCascadeCount, int mainLightShadowResolution, int additionalLights,
                bool supportsHdr)
            {
                Index = index;
                Label = label;
                AssetName = assetName;
                UsePcRenderer = usePcRenderer;
                RenderScale = renderScale;
                Msaa = msaa;
                ShadowDistance = shadowDistance;
                ShadowCascadeCount = shadowCascadeCount;
                MainLightShadowResolution = mainLightShadowResolution;
                AdditionalLights = additionalLights;
                SupportsHdr = supportsHdr;
            }
        }
    }
}
