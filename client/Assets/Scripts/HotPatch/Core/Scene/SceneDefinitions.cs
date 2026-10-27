using System.Collections.Generic;
using UnityEngine.SceneManagement;

namespace Game.Core
{
    public enum SceneLoadMode
    {
        Additive = 0,
    }

    public enum SceneLoadPhase
    {
        Preload = 0,
        Scene = 1,
    }

    public sealed class SceneLoadOptions
    {
        public const float DefaultPreloadWeight = 0.3f;
        public const float DefaultSceneWeight = 0.7f;

        public bool ActivateOnLoad { get; set; } = true;
        public bool SuspendLoad { get; set; }
        public IReadOnlyList<string> PreloadLocations { get; set; }
        public float PreloadWeight { get; set; } = DefaultPreloadWeight;
        public float SceneWeight { get; set; } = DefaultSceneWeight;
    }

    public readonly struct SceneLoadProgress
    {
        public float NormalizedProgress { get; }
        public SceneLoadPhase Phase { get; }
        public string SceneLocation { get; }

        public SceneLoadProgress(float normalizedProgress, SceneLoadPhase phase, string sceneLocation)
        {
            NormalizedProgress = normalizedProgress;
            Phase = phase;
            SceneLocation = sceneLocation;
        }
    }

    public readonly struct SceneRuntimeInfo
    {
        public string SceneLocation { get; }
        public Scene UnityScene { get; }
        public bool IsActive { get; }
        public float LoadedAtUnscaledTime { get; }

        public SceneRuntimeInfo(string sceneLocation, Scene unityScene, bool isActive, float loadedAtUnscaledTime)
        {
            SceneLocation = sceneLocation;
            UnityScene = unityScene;
            IsActive = isActive;
            LoadedAtUnscaledTime = loadedAtUnscaledTime;
        }
    }

    public static class SceneLocations
    {
        /// <summary>Patch 首进场景（默认与 Patch GameSceneName 一致）。业务勿 Unload。</summary>
        public const string GameApp = "GameApp";
    }
}
