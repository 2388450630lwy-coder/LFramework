using System;
using System.Collections.Generic;
using Game.Logger;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Core.UI.Atlas
{
    public static class SpriteAtlasUtils
    {
        public const string AtlasRootPath = "Atlas/";
        public const string SpriteRootPath = "Texture/";
        private const string AtlasInfoFile = "AtlasInfo";

        private static Dictionary<string, string> _atlasBySpritePath;

        public static void SetSprite(this Image img, string path, Action<bool> onComplete = null)
        {
            if (img == null)
            {
                onComplete?.Invoke(false);
                return;
            }

            if (string.IsNullOrEmpty(path))
            {
                UnLoadSprite(img);
                onComplete?.Invoke(false);
                return;
            }

            if (!TryLoadAtlasInfo())
            {
                onComplete?.Invoke(false);
                return;
            }

            SpriteController controller = img.gameObject.GetOrAddComponent<SpriteController>();
            if (!_atlasBySpritePath.TryGetValue(path, out string atlasName))
            {
                controller.DoLoad(path, onComplete);
                return;
            }

            string spriteName = path.Substring(path.LastIndexOf('/') + 1);
            controller.DoLoad(atlasName, spriteName, onComplete);
        }

        public static void UnLoadSprite(this Image img)
        {
            if (img != null && img.gameObject.TryGetComponent(out SpriteController spriteController))
                spriteController.UnLoad();
        }

        private static bool TryLoadAtlasInfo()
        {
            if (_atlasBySpritePath != null)
                return true;

            GameObject infoInstance = ResourceManager.Instance.InstantiateSync(AtlasInfoFile);
            if (infoInstance == null)
            {
                GameLogger.LogError($"SpriteAtlasUtils.TryLoadAtlasInfo missing {AtlasInfoFile}", Channel.UI);
                return false;
            }

            _atlasBySpritePath = new Dictionary<string, string>();
            SpriteAtlasInfoSaver[] savers = infoInstance.GetComponents<SpriteAtlasInfoSaver>();
            foreach (SpriteAtlasInfoSaver saver in savers)
            {
                if (string.IsNullOrEmpty(saver.Key) || saver.PngNames == null)
                    continue;

                foreach (string pngName in saver.PngNames)
                    _atlasBySpritePath.TryAdd(saver.Key + "/" + pngName, saver.Key);
            }

            ResourceManager.Instance.ReleaseInstance(infoInstance);
            return true;
        }
    }
}
