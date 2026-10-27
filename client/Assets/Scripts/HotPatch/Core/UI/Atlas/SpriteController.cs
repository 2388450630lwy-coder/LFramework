using System;
using System.Collections.Generic;
using Game.Logger;
using Game.Core.UI.Internal;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;

namespace Game.Core.UI.Atlas
{
    public class SpriteController : MonoBehaviour
    {
        private readonly Dictionary<string, UIAssetHandle> _handles = new();

        private Image _image;

        private void Awake()
        {
            _image = GetComponent<Image>();
        }

        public void DoLoad(string texturePath, Action<bool> callBack)
        {
            string location = SpriteAtlasUtils.SpriteRootPath + texturePath;
            UIAssetLoader.LoadSprite(location, (sprite, handle) =>
            {
                if (sprite == null || handle == null)
                {
                    callBack?.Invoke(false);
                    return;
                }

                TrackHandle(texturePath, handle);
                if (_image != null)
                    _image.sprite = sprite;
                callBack?.Invoke(true);
            });
        }

        public void DoLoad(string atlasName, string spriteName, Action<bool> callBack)
        {
            string location = SpriteAtlasUtils.AtlasRootPath + atlasName;
            UIAssetLoader.LoadAtlas(location, (atlas, handle) =>
            {
                if (atlas == null || handle == null)
                {
                    callBack?.Invoke(false);
                    return;
                }

                Sprite sprite = atlas.GetSprite(spriteName);
                if (sprite == null)
                {
                    GameLogger.LogError($"Sprite missing in atlas. Atlas={atlasName}, Sprite={spriteName}", Channel.UI);
                    UIAssetLoader.Release(handle);
                    callBack?.Invoke(false);
                    return;
                }

                TrackHandle(atlasName + "/" + spriteName, handle);
                if (_image != null)
                    _image.sprite = sprite;
                callBack?.Invoke(true);
            });
        }

        public void UnLoad(string key = null)
        {
            if (!string.IsNullOrEmpty(key) && _handles.TryGetValue(key, out UIAssetHandle handle))
            {
                UIAssetLoader.Release(handle);
                _handles.Remove(key);
                return;
            }

            foreach (UIAssetHandle item in _handles.Values)
                UIAssetLoader.Release(item);
            _handles.Clear();
            if (_image != null)
                _image.sprite = null;
        }

        private void OnDestroy()
        {
            UnLoad();
        }

        private void TrackHandle(string key, UIAssetHandle handle)
        {
            if (_handles.TryGetValue(key, out UIAssetHandle old))
                UIAssetLoader.Release(old);
            _handles[key] = handle;
        }
    }
}
