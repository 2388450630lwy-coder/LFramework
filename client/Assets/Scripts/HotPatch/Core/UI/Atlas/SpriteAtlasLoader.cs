using System;
using System.Collections.Generic;
using Game.Core.UI.Internal;
using UnityEngine;
using UnityEngine.U2D;

namespace Game.Core.UI.Atlas
{
    public class SpriteAtlasLoader : MonoBehaviour
    {
        private readonly Dictionary<string, UIAssetHandle> _atlasHandles = new();

        private void Awake()
        {
            SpriteAtlasManager.atlasRequested += OnAtlasRequested;
        }

        private void OnDestroy()
        {
            SpriteAtlasManager.atlasRequested -= OnAtlasRequested;

            foreach (UIAssetHandle handle in _atlasHandles.Values)
                UIAssetLoader.Release(handle);
            _atlasHandles.Clear();
        }

        private void OnAtlasRequested(string tag, Action<SpriteAtlas> action)
        {
            if (_atlasHandles.TryGetValue(tag, out UIAssetHandle cached) && cached.IsValid && cached.Asset is SpriteAtlas atlas)
            {
                action?.Invoke(atlas);
                return;
            }

            UIAssetLoader.LoadAtlas(tag, (loadedAtlas, handle) =>
            {
                if (loadedAtlas == null || handle == null)
                {
                    action?.Invoke(null);
                    return;
                }

                _atlasHandles[tag] = handle;
                action?.Invoke(loadedAtlas);
            });
        }
    }
}