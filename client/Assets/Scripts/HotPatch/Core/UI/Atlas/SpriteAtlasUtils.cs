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

        private static Dictionary<string, string> _atlasDic;
        private static bool _isAtlasInfoLoaded;

        public static void EnsureAtlasInfoLoaded()
        {
            if (_isAtlasInfoLoaded)
                return;

            _isAtlasInfoLoaded = true;
            _atlasDic = new Dictionary<string, string>();

            if (ResourceManager.Instance == null)
            {
                GameLogger.LogError("SpriteAtlasUtils.EnsureAtlasInfoLoaded failed, ResourceManager unavailable.", Channel.UI);
                return;
            }

            GameObject infoObj = ResourceManager.Instance.InstantiateSync(AtlasInfoFile);
            if (infoObj == null)
            {
                GameLogger.LogError($"Atlas info prefab missing. Path={AtlasInfoFile}", Channel.UI);
                return;
            }

            SpriteAtlasInfoSaver[] savers = infoObj.GetComponents<SpriteAtlasInfoSaver>();
            foreach (SpriteAtlasInfoSaver saver in savers)
            {
                if (string.IsNullOrEmpty(saver.key) || saver.pngNames == null)
                    continue;

                foreach (string pngName in saver.pngNames)
                    _atlasDic.TryAdd(saver.key + "/" + pngName, saver.key);
            }

            ResourceManager.Instance.ReleaseInstance(infoObj);
        }

        public static void SetSprite(this Image img, string path, Action<bool> onComplete = null)
        {
            EnsureAtlasInfoLoaded();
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

            SpriteController controller = img.gameObject.GetOrAddComponent<SpriteController>();
            if (_atlasDic != null && _atlasDic.TryGetValue(path, out string atlasName))
            {
                int slashIndex = path.LastIndexOf('/');
                string spriteName = slashIndex < 0 ? path : path.Substring(slashIndex + 1);
                controller.DoLoad(atlasName, spriteName, onComplete);
            }
            else
            {
                controller.DoLoad(path, onComplete);
            }
        }

        public static void UnLoadSprite(this Image img)
        {
            if (img != null && img.gameObject.TryGetComponent(out SpriteController spriteController))
                spriteController.UnLoad();
        }
    }
}
