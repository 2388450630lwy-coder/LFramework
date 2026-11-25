using System;
using System.Collections.Generic;
using Game.Core.UI.Internal;
using UnityEngine;
using UnityEngine.U2D;

namespace Game.Core.UI.Atlas
{
    public class SpriteAtlasLoader : MonoBehaviour
    {
        private readonly Dictionary<string, ResHandle> _atlasHandles = new();
        private readonly Dictionary<string, List<Action<SpriteAtlas>>> _pendingRequests = new();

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

            if (_pendingRequests.TryGetValue(tag, out List<Action<SpriteAtlas>> callbacks))
            {
                callbacks.Add(action);
                return;
            }

            _pendingRequests.Add(tag, new List<Action<SpriteAtlas>> { action });
            UIAssetLoader.LoadAtlas(tag, (loadedAtlas, handle) => OnAtlasLoaded(tag, loadedAtlas, handle));
        }

        private void OnAtlasLoaded(string tag, SpriteAtlas atlas, ResHandle handle)
        {
            if (!_pendingRequests.Remove(tag, out List<Action<SpriteAtlas>> callbacks))
            {
                UIAssetLoader.Release(handle);
                return;
            }

            if (handle.IsValid)
                _atlasHandles[tag] = handle;

            foreach (Action<SpriteAtlas> callback in callbacks)
                callback?.Invoke(atlas);
        }
    }
}
