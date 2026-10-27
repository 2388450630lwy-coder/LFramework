using UnityEngine;

namespace Game.Core.UI.Atlas
{
    public class SpriteAtlasInfoSaver : MonoBehaviour
    {
        public string key;

        public string[] pngNames;

        [HideInInspector]
        public string md5;

        [HideInInspector]
        public bool hasCheckModify;
    }
}
