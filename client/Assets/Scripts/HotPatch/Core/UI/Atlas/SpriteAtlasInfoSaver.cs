using UnityEngine;
using UnityEngine.Serialization;

namespace Game.Core.UI.Atlas
{
    public class SpriteAtlasInfoSaver : MonoBehaviour
    {
        [FormerlySerializedAs("key")]
        public string Key;

        [FormerlySerializedAs("pngNames")]
        public string[] PngNames;

        [HideInInspector]
        [FormerlySerializedAs("md5")]
        public string Md5;

        [HideInInspector]
        [FormerlySerializedAs("hasCheckModify")]
        public bool HasCheckedForChanges;
    }
}
