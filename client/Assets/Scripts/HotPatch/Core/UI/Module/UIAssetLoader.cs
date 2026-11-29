using System;
using Cysharp.Threading.Tasks;
using Game.Logger;
using UnityEngine;
using UnityEngine.U2D;
using Channel = Game.Logger.Channel;
using Object = UnityEngine.Object;

namespace Game.Core.UI.Internal
{
    public static class UIAssetLoader
    {
        public static void LoadPrefab(string location, Action<GameObject> onComplete)
        {
            LoadPrefabAsync(location, onComplete).Forget();
        }

        public static async UniTaskVoid LoadPrefabAsync(string location, Action<GameObject> onComplete)
        {
            if (ResourceManager.Instance == null)
            {
                GameLogger.LogError($"UIAssetLoader.LoadPrefab failed, ResourceManager unavailable. Location={location}", Channel.UI);
                onComplete?.Invoke(null);
                return;
            }

            GameObject instance = null;
            try
            {
                instance = await ResourceManager.Instance.InstantiateAsync(location);
            }
            catch (Exception exception)
            {
                GameLogger.LogError($"UIAssetLoader.LoadPrefab failed. Location={location}, Error={exception}", Channel.UI);
            }

            onComplete?.Invoke(instance);
        }

        public static void LoadSprite(string location, Action<Sprite, ResHandle> onComplete)
        {
            LoadSpriteAsync(location, onComplete).Forget();
        }

        public static UniTaskVoid LoadSpriteAsync(string location, Action<Sprite, ResHandle> onComplete)
        {
            return LoadAssetAsync(location, nameof(LoadSprite), onComplete);
        }

        public static void LoadAtlas(string location, Action<SpriteAtlas, ResHandle> onComplete)
        {
            LoadAtlasAsync(location, onComplete).Forget();
        }

        public static UniTaskVoid LoadAtlasAsync(string location, Action<SpriteAtlas, ResHandle> onComplete)
        {
            return LoadAssetAsync(location, nameof(LoadAtlas), onComplete);
        }

        public static void Release(ResHandle handle)
        {
            if (!handle.IsValid)
                return;

            ResourceManager.Instance?.Release(handle);
        }

        public static void ReleaseInstance(GameObject instance)
        {
            if (instance == null)
                return;

            if (ResourceManager.Instance != null)
                ResourceManager.Instance.ReleaseInstance(instance);
            else
                Object.Destroy(instance);
        }

        private static async UniTaskVoid LoadAssetAsync<TAsset>(string location, string operation,
            Action<TAsset, ResHandle> onComplete) where TAsset : Object
        {
            if (ResourceManager.Instance == null)
            {
                GameLogger.LogError($"UIAssetLoader.{operation} failed, ResourceManager unavailable. Location={location}", Channel.UI);
                onComplete?.Invoke(null, ResHandle.Invalid);
                return;
            }

            ResHandle handle = await ResourceManager.Instance.LoadAssetAsync<TAsset>(location);
            if (!handle.IsValid || handle.Asset is not TAsset asset)
            {
                GameLogger.LogError($"UIAssetLoader.{operation} failed. Location={location}", Channel.UI);
                Release(handle);
                onComplete?.Invoke(null, ResHandle.Invalid);
                return;
            }

            onComplete?.Invoke(asset, handle);
        }
    }
}
