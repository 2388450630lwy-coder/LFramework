using System;
using Game.Core.UI.Internal;
using UnityEngine;
using UnityEngine.U2D;

namespace Game.Core.UI.Atlas
{
    public class SpriteAtlasLoader : MonoBehaviour
    {
        private void Awake()
        {
            SpriteAtlasManager.atlasRequested += OnAtlasRequested;
        }

        private void OnDestroy()
        {
            SpriteAtlasManager.atlasRequested -= OnAtlasRequested;
        }

        private void OnAtlasRequested(string tag, Action<SpriteAtlas> action)
        {
            string fullPath = SpriteAtlasUtils.AtlasRootPath + tag;
            UIAssetLoader.LoadAtlas(fullPath, (atlas, handle) => action?.Invoke(atlas));
        }
    }
}
