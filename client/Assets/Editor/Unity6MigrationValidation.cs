using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class Unity6MigrationValidation
{
    public static void BuildSmokePlayer()
    {
        ScriptingImplementation previousBackend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone);
        bool wasHybridClrEnabled = HybridCLR.Editor.SettingsUtil.Enable;
        try
        {
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            HybridCLR.Editor.SettingsUtil.Enable = false;
            var scenePaths = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                    scenePaths.Add(scene.path);
            }
            string outputPath = Path.GetFullPath(Path.Combine(Application.dataPath,
                "../../MigrationBuilds/WindowsMono/Client.exe"));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenePaths.ToArray(),
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Smoke build failed: {report.summary.result}");
        }
        finally
        {
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, previousBackend);
            HybridCLR.Editor.SettingsUtil.Enable = wasHybridClrEnabled;
            AssetDatabase.SaveAssets();
        }
    }

    public static void Validate()
    {
        var failures = new List<string>();
        int sceneCount = 0;
        foreach (EditorBuildSettingsScene sceneSettings in EditorBuildSettings.scenes)
        {
            if (!sceneSettings.enabled)
                continue;

            var scene = EditorSceneManager.OpenScene(sceneSettings.path, OpenSceneMode.Single);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    int missingCount = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject);
                    if (missingCount > 0)
                        failures.Add($"Missing scripts: {scene.path}: {child.name}: {missingCount}");
                }
            }
            sceneCount++;
        }

        int shaderCount = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Shader", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            if (shader != null && ShaderUtil.ShaderHasError(shader))
                failures.Add($"Shader import error: {path}");
            shaderCount++;
        }

        AssetDatabase.SaveAssets();
        Unity.CodeEditor.CodeEditor.CurrentEditor.SyncAll();
        string reportDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "../../MigrationReports"));
        Directory.CreateDirectory(reportDirectory);
        string summary = $"Unity: {Application.unityVersion}\nScenes: {sceneCount}\nShaders: {shaderCount}\n"
            + $"Failures: {failures.Count}\n" + string.Join("\n", failures);
        File.WriteAllText(Path.Combine(reportDirectory, "scene-validation.txt"), summary);
        Debug.Log(summary);
        if (failures.Count > 0)
            throw new InvalidOperationException("Unity 6 migration validation failed. See MigrationReports.");
    }
}
