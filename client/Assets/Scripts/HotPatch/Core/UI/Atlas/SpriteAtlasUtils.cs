using System;
using System.Collections.Generic;
using Game.Core;
using Game.Logger;
using Game.Core.UI.Internal;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;

namespace Game.Core.UI.Atlas
{
    public static class SpriteAtlasUtils
    {
        public static string AtlasRootPath = "Atlas/";

        public static string SpriteRootPath = "Texture/";

        private const string AtlasInfoFile = "AtlasInfo";

        private static Dictionary<string, string> _atlasDic;

        private static bool _atlasInfoLoaded;

        public static void EnsureAtlasInfoLoaded()
        {
            if (_atlasInfoLoaded)
                return;

            _atlasInfoLoaded = true;
            _atlasDic = new Dictionary<string, string>();
            string path = (AtlasRootPath + AtlasInfoFile).ToLower();
            UIAssetLoader.LoadPrefab(path, infoObj =>
            {
                if (infoObj == null)
                {
                    GameLogger.LogError($"Atlas info prefab missing. Path={path}", Channel.UI);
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

                UIAssetLoader.ReleaseInstance(infoObj);
            });
        }

        public static void SetSprite(this Image img, string path, Action<bool> callBack = null)
        {
            EnsureAtlasInfoLoaded();
            if (img == null)
            {
                callBack?.Invoke(false);
                return;
            }

            if (string.IsNullOrEmpty(path))
            {
                UnLoadSprite(img);
                callBack?.Invoke(false);
                return;
            }

            if (_atlasDic != null && _atlasDic.TryGetValue(path, out string atlasName))
            {
                string spriteName = path.Split('/')[^1];
                SpriteController controller = img.gameObject.GetOrAddComponent<SpriteController>();
                controller.DoLoad(atlasName, spriteName, callBack);
            }
            else
            {
                SpriteController controller = img.gameObject.GetOrAddComponent<SpriteController>();
                controller.DoLoad(path, callBack);
            }
        }

        public static void UnLoadSprite(this Image img)
        {
            if (img != null && img.gameObject.TryGetComponent(out SpriteController spriteController))
                spriteController.UnLoad();
        }
    }
}
