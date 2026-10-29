using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Game.Editor.Rendering
{
    /// <summary>
    /// Built-in → URP Phase 1：创建 Mobile/PC Renderer、Skybox 与场景相机。
    /// 六档 Pipeline Asset 由 UrpTierAssetsSetupTool 单独创建并绑定 QualitySettings。
    /// </summary>
    public static class UrpPhase1SetupTool
    {
        private const string MenuRoot = "游戏框架/渲染";
        private const string SettingsFolder = "Assets/Settings/URP";
        private const string MobileRendererPath = SettingsFolder + "/URP_Renderer_Mobile.asset";
        private const string PcRendererPath = SettingsFolder + "/URP_Renderer_PC.asset";
        private const string SkyboxMaterialPath = SettingsFolder + "/Skybox_Procedural.mat";
        private const string SetupDonePath = SettingsFolder + "/urp_phase1.done";

        private static readonly string[] ScenePaths =
        {
            "Assets/GameRes/Art/Scenes/Launcher.unity",
            "Assets/GameRes/Art/Scenes/GameApp.unity",
        };

        [InitializeOnLoadMethod]
        private static void TryAutoSetupOnLoad()
        {
            EditorApplication.delayCall += () =>
            {
                if (!IsUrpInstalled() || IsPhase1Done())
                    return;

                if (EditorUtility.DisplayDialog("URP Phase 1",
                        "检测到项目尚未完成 URP 初始化。是否现在执行 Phase 1（创建 Renderer 并修复场景）？",
                        "执行", "稍后"))
                {
                    RunPhase1(showSuccessDialog: true);
                }
            };
        }

        [MenuItem(MenuRoot + "/URP Phase1 初始化", false, 100)]
        public static void RunPhase1Menu()
        {
            if (!IsUrpInstalled())
            {
                EditorUtility.DisplayDialog("URP 未安装",
                    "请先在 Package Manager 中安装 Universal RP（manifest 已添加 com.unity.render-pipelines.universal），等待编译完成后重试。",
                    "确定");
                return;
            }

            RunPhase1(showSuccessDialog: true);
        }

        [MenuItem(MenuRoot + "/URP Phase1 初始化", true)]
        private static bool RunPhase1MenuValidate()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        private static void RunPhase1(bool showSuccessDialog)
        {
            EnsureFolder(SettingsFolder);

            LoadOrCreateRenderer(MobileRendererPath, "URP_Renderer_Mobile");
            LoadOrCreateRenderer(PcRendererPath, "URP_Renderer_PC");

            Material skyboxMaterial = CreateOrLoadSkyboxMaterial();
            UpgradeProjectMaterials();
            FixScenes(skyboxMaterial);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            File.WriteAllText(Path.Combine(Directory.GetCurrentDirectory(), SetupDonePath),
                $"completed_at={System.DateTime.Now:O}");

            if (showSuccessDialog)
            {
                EditorUtility.DisplayDialog("URP Phase 1 完成",
                    "已完成：\n" +
                    "• URP_Renderer_Mobile / URP_Renderer_PC\n" +
                    "• Skybox 材质与场景修复\n" +
                    "• 材质 Upgrade\n\n" +
                    "请继续执行「创建六档 URP Asset」绑定 Quality，并重打 YooAsset Res 包。",
                    "确定");
            }
        }

        private static bool IsUrpInstalled()
        {
            return typeof(UniversalRenderPipelineAsset) != null;
        }

        private static bool IsPhase1Done()
        {
            return File.Exists(Path.Combine(Directory.GetCurrentDirectory(), SetupDonePath))
                && AssetDatabase.LoadAssetAtPath<UniversalRendererData>(MobileRendererPath) != null
                && AssetDatabase.LoadAssetAtPath<UniversalRendererData>(PcRendererPath) != null;
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
                return;

            const string parent = "Assets/Settings";
            if (!AssetDatabase.IsValidFolder(parent))
                AssetDatabase.CreateFolder("Assets", "Settings");

            AssetDatabase.CreateFolder(parent, "URP");
        }

        private static UniversalRendererData LoadOrCreateRenderer(string rendererPath, string rendererName)
        {
            UniversalRendererData existing = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (existing != null)
                return existing;

            UniversalRendererData rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            rendererData.name = rendererName;
            AssetDatabase.CreateAsset(rendererData, rendererPath);
            return rendererData;
        }

        private static Material CreateOrLoadSkyboxMaterial()
        {
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(SkyboxMaterialPath);
            if (existing != null)
                return existing;

            Shader skyboxShader = Shader.Find("Skybox/Procedural");
            if (skyboxShader == null)
            {
                Debug.LogWarning("UrpPhase1SetupTool: Skybox/Procedural shader not found, skip skybox material creation.");
                return null;
            }

            Material material = new Material(skyboxShader) { name = "Skybox_Procedural" };
            AssetDatabase.CreateAsset(material, SkyboxMaterialPath);
            return material;
        }

        private static void UpgradeProjectMaterials()
        {
            const string upgradeMenu =
                "Edit/Render Pipeline/Universal Render Pipeline/Upgrade Project Materials to URP Materials";
            if (!EditorApplication.ExecuteMenuItem(upgradeMenu))
                Debug.LogWarning("UrpPhase1SetupTool: Material upgrade menu not available yet, skip.");
        }

        private static void FixScenes(Material skyboxMaterial)
        {
            SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();

            try
            {
                for (int i = 0; i < ScenePaths.Length; i++)
                {
                    Scene scene = EditorSceneManager.OpenScene(ScenePaths[i], OpenSceneMode.Single);
                    if (!scene.IsValid())
                        continue;

                    if (skyboxMaterial != null)
                        RenderSettings.skybox = skyboxMaterial;

                    EnsureCameraUrpData();
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            finally
            {
                if (previousSetup != null && previousSetup.Length > 0)
                    EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
            }
        }

        private static void EnsureCameraUrpData()
        {
            Camera[] cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include);
            for (int i = 0; i < cameras.Length; i++)
            {
                Camera camera = cameras[i];
                if (camera.GetComponent<UniversalAdditionalCameraData>() != null)
                    continue;

                camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            }
        }
    }
}
