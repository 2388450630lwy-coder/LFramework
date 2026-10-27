using System;
using UnityEngine;
using UnityEngine.UI;

namespace UIComponents
{
    /// <summary>
    /// 无 qt AssetManager 时的占位实现；运行时图集请由上层（Game.Core.UI.Atlas）接管或后续接入 ResourceManager。
    /// </summary>
    public static class UIImageAtlasShim
    {
        public static void SetSprite(Image image, string path, Action<bool> callBack = null)
        {
            if (image == null || string.IsNullOrEmpty(path))
            {
                callBack?.Invoke(false);
                return;
            }

            callBack?.Invoke(false);
        }
    }

    public static class StackSpriteController
    {
        public static void LoadStackSprite(RectTransform target, string path)
        {
        }
    }

    public static class UIImageExtensions
    {
        public static void SetSprite(this Image image, string path, Action<bool> callBack = null)
        {
            UIImageAtlasShim.SetSprite(image, path, callBack);
        }
    }
}
