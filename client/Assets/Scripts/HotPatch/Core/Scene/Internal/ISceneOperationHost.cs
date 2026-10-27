using Game.Core;

namespace Game.Core.Internal
{
    internal interface ISceneOperationHost
    {
        void BroadcastLoadStart(string sceneLocation, SceneLoadMode mode);
        void BroadcastProgress(SceneLoadProgress progress);
        void BroadcastLoadSucceed(SceneRuntimeInfo runtimeInfo);
        void BroadcastLoadFailed(string sceneLocation, string errorMessage);
        void BroadcastUnloaded(string sceneLocation);
    }
}
