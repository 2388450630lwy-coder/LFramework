namespace Game.Core
{
    /// <summary>场景框架事件，经 <see cref="EventManager"/> 收发。</summary>
    public readonly struct SceneLoadStartEvent
    {
        public string SceneLocation { get; }
        public SceneLoadMode Mode { get; }

        public SceneLoadStartEvent(string sceneLocation, SceneLoadMode mode)
        {
            SceneLocation = sceneLocation;
            Mode = mode;
        }
    }

    public readonly struct SceneLoadProgressEvent
    {
        public SceneLoadProgress Progress { get; }

        public SceneLoadProgressEvent(SceneLoadProgress progress)
        {
            Progress = progress;
        }
    }

    public readonly struct SceneLoadSucceedEvent
    {
        public SceneRuntimeInfo RuntimeInfo { get; }

        public SceneLoadSucceedEvent(SceneRuntimeInfo runtimeInfo)
        {
            RuntimeInfo = runtimeInfo;
        }
    }

    public readonly struct SceneLoadFailedEvent
    {
        public string SceneLocation { get; }
        public string ErrorMessage { get; }

        public SceneLoadFailedEvent(string sceneLocation, string errorMessage)
        {
            SceneLocation = sceneLocation;
            ErrorMessage = errorMessage;
        }
    }

    public readonly struct SceneUnloadedEvent
    {
        public string SceneLocation { get; }

        public SceneUnloadedEvent(string sceneLocation)
        {
            SceneLocation = sceneLocation;
        }
    }
}
