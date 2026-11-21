using System;
using Game.Core.UI.Internal;
using Game.Logger;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Core.UI.Atlas
{
    public class SpriteController : MonoBehaviour
    {
        private Image _image;
        private UIAssetHandle _handle;
        private string _atlasName;
        private string _spriteName;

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
            _atlasName = null;
            _spriteName = texturePath;
            string location = SpriteAtlasUtils.SpriteRootPath + texturePath;
            UIAssetLoader.LoadSprite(location, (sprite, handle) =>
            {
                if (!IsCurrentLoad(null, texturePath, handle, onComplete))
                    return;

                Apply(sprite, handle, onComplete);
            });
        }

        public void DoLoad(string atlasName, string spriteName, Action<bool> onComplete)
        {
            _atlasName = atlasName;
            _spriteName = spriteName;
            UIAssetLoader.LoadAtlas(atlasName, (atlas, handle) =>
            {
                if (!IsCurrentLoad(atlasName, spriteName, handle, onComplete))
                    return;

                if (atlas == null || handle == null)
                {
                    onComplete?.Invoke(false);
                    return;
                }

                Sprite sprite = atlas.GetSprite(spriteName);
                if (sprite == null)
                {
                    GameLogger.LogError($"Sprite missing in atlas. Atlas={atlasName}, Sprite={spriteName}", Channel.UI);
                    UIAssetLoader.Release(handle);
                    onComplete?.Invoke(false);
                    return;
                }

                Apply(sprite, handle, onComplete);
            });
        }

        public void UnLoad()
        {
            _atlasName = null;
            _spriteName = null;
            if (_handle != null)
            {
                UIAssetLoader.Release(_handle);
                _handle = null;
            }

            if (_image != null)
                _image.sprite = null;
        }

        private bool IsCurrentLoad(string atlasName, string spriteName, UIAssetHandle handle, Action<bool> onComplete)
        {
            if (atlasName == _atlasName && spriteName == _spriteName && this != null)
                return true;

            UIAssetLoader.Release(handle);
            onComplete?.Invoke(false);
            return false;
        }

        private void Apply(Sprite sprite, UIAssetHandle handle, Action<bool> onComplete)
        {
            if (sprite == null || handle == null)
            {
                onComplete?.Invoke(false);
                return;
            }

            if (_handle != null)
                UIAssetLoader.Release(_handle);

            _handle = handle;
            if (_image != null)
                _image.sprite = sprite;
            onComplete?.Invoke(true);
        }
    }
}
