using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;

namespace Game.Core.UI.Atlas
{
    public class SpriteAtlasLoader : MonoBehaviour
    {
        private readonly Dictionary<string, ResHandle> _atlasHandles = new();
        private readonly Dictionary<string, Action<SpriteAtlas>> _pendingRequests = new();

        private void Awake()
        {
            SpriteAtlasManager.atlasRequested += OnAtlasRequested;
        }

        private void OnDestroy()
        {
            SpriteAtlasManager.atlasRequested -= OnAtlasRequested;

            foreach (ResHandle handle in _atlasHandles.Values)
                UIAssetLoader.Release(handle);

            _atlasHandles.Clear();
            _pendingRequests.Clear();
        }

        private void OnAtlasRequested(string tag, Action<SpriteAtlas> action)
        {
            if (_atlasHandles.TryGetValue(tag, out ResHandle cached) && cached.IsValid && cached.Asset is SpriteAtlas atlas)
            {
                action?.Invoke(atlas);
                return;
            }

            if (_pendingRequests.TryGetValue(tag, out Action<SpriteAtlas> callbacks))
            {
                _pendingRequests[tag] = callbacks + action;
                return;
            }

            _pendingRequests.Add(tag, action);
            UIAssetLoader.LoadAtlas(tag, (loadedAtlas, handle) => OnAtlasLoaded(tag, loadedAtlas, handle));
        }

        private void OnAtlasLoaded(string tag, SpriteAtlas atlas, ResHandle handle)
        {
            if (!_pendingRequests.Remove(tag, out Action<SpriteAtlas> callbacks))
            {
                UIAssetLoader.Release(handle);
                return;
            }

            if (handle.IsValid)
                _atlasHandles[tag] = handle;

            callbacks?.Invoke(atlas);
        }
    }
}
