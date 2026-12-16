using System;
using Game.Core;
using Game.Logger;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Core.UI.Atlas
{
    public class SpriteController : MonoBehaviour
    {
        private Image _image;
        private ResHandle _handle;
        private int _loadVersion;

        private void Awake()
        {
            _image = GetComponent<Image>();
        }

        private void OnDestroy()
        {
            UnLoad();
        }

        public void DoLoad(string texturePath, Action<bool> onComplete)
        {
            int version = ++_loadVersion;
            string location = SpriteAtlasUtils.SpriteRootPath + texturePath;
            UIAssetLoader.LoadSprite(location, (sprite, handle) =>
            {
                if (IsCurrentLoad(version, handle, onComplete))
                    Apply(sprite, handle, onComplete);
            });
        }

        public void DoLoad(string atlasName, string spriteName, Action<bool> onComplete)
        {
            int version = ++_loadVersion;
            UIAssetLoader.LoadAtlas(atlasName, (atlas, handle) =>
            {
                if (!IsCurrentLoad(version, handle, onComplete))
                    return;

                Sprite sprite = atlas != null ? atlas.GetSprite(spriteName) : null;
                if (atlas != null && sprite == null)
                    GameLogger.LogError($"Sprite missing in atlas. Atlas={atlasName}, Sprite={spriteName}", Channel.UI);

                Apply(sprite, handle, onComplete);
            });
        }

        public void UnLoad()
        {
            _loadVersion++;
            UIAssetLoader.Release(_handle);
            _handle = ResHandle.Invalid;

            if (_image != null)
                _image.sprite = null;
        }

        private bool IsCurrentLoad(int version, ResHandle handle, Action<bool> onComplete)
        {
            if (this != null && version == _loadVersion && handle.IsValid)
                return true;

            UIAssetLoader.Release(handle);
            onComplete?.Invoke(false);
            return false;
        }

        private void Apply(Sprite sprite, ResHandle handle, Action<bool> onComplete)
        {
            if (sprite == null)
            {
                UIAssetLoader.Release(handle);
                onComplete?.Invoke(false);
                return;
            }

            UIAssetLoader.Release(_handle);
            _handle = handle;
            if (_image != null)
                _image.sprite = sprite;
            onComplete?.Invoke(true);
        }
    }
}
