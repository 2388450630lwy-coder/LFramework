using UnityEngine.SceneManagement;
using YooAsset;
using SceneHandle = YooAsset.SceneHandle;

namespace Game.Core.Internal
{
    internal sealed class SceneEntry
    {
        public SceneHandle Handle { get; set; }
        public Scene UnityScene { get; set; }
        public float LoadedAtUnscaledTime { get; set; }
    }
}
