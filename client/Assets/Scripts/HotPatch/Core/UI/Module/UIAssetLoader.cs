using System;
using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Logger;
using UnityEngine;
using UnityEngine.U2D;

namespace Game.Core.UI.Internal
{
    public sealed class UIAssetHandle
    {
        public ResHandle ResHandle { get; internal set; }

        public UnityEngine.Object Asset => ResHandle.IsValid ? ResHandle.Asset : null;

        public bool IsValid => ResHandle.IsValid;
    }

    public static class UIAssetLoader
    {
        public static void LoadPrefab(string location, Action<GameObject> onComplete)
        {
            LoadPrefabAsync(location, onComplete).Forget();
        }

        public static async UniTaskVoid LoadPrefabAsync(string location, Action<GameObject> onComplete)
        {
            if (ResourceManager.TryGetInstance(out ResourceManager resourceManager) == false)
            {
                GameLogger.LogError($"UIAssetLoader.LoadPrefab failed, ResourceManager unavailable. Location={location}", Game.Logger.Channel.UI);
                onComplete?.Invoke(null);
                return;
            }

            GameObject instance = await resourceManager.InstantiateAsync(location);
            onComplete?.Invoke(instance);
        }

        public static void LoadSprite(string location, Action<Sprite, UIAssetHandle> onComplete)
        {
            LoadSpriteAsync(location, onComplete).Forget();
        }

        public static async UniTaskVoid LoadSpriteAsync(string location, Action<Sprite, UIAssetHandle> onComplete)
        {
            if (ResourceManager.TryGetInstance(out ResourceManager resourceManager) == false)
            {
                GameLogger.LogError($"UIAssetLoader.LoadSprite failed, ResourceManager unavailable. Location={location}", Game.Logger.Channel.UI);
                onComplete?.Invoke(null, null);
                return;
            }

            ResHandle handle = await resourceManager.LoadAssetAsync<Sprite>(location);
            if (!handle.IsValid || handle.Asset is not Sprite sprite)
            {
                GameLogger.LogError($"UIAssetLoader.LoadSprite failed. Location={location}", Game.Logger.Channel.UI);
                onComplete?.Invoke(null, null);
                return;
            }

            onComplete?.Invoke(sprite, new UIAssetHandle { ResHandle = handle });
        }

        public static void LoadAtlas(string location, Action<SpriteAtlas, UIAssetHandle> onComplete)
        {
            LoadAtlasAsync(location, onComplete).Forget();
        }

        public static async UniTaskVoid LoadAtlasAsync(string location, Action<SpriteAtlas, UIAssetHandle> onComplete)
        {
            if (ResourceManager.TryGetInstance(out ResourceManager resourceManager) == false)
            {
                GameLogger.LogError($"UIAssetLoader.LoadAtlas failed, ResourceManager unavailable. Location={location}", Game.Logger.Channel.UI);
                onComplete?.Invoke(null, null);
                return;
            }

            ResHandle handle = await resourceManager.LoadAssetAsync<SpriteAtlas>(location);
            if (!handle.IsValid || handle.Asset is not SpriteAtlas atlas)
            {
                GameLogger.LogError($"UIAssetLoader.LoadAtlas failed. Location={location}", Game.Logger.Channel.UI);
                onComplete?.Invoke(null, null);
                return;
            }

            onComplete?.Invoke(atlas, new UIAssetHandle { ResHandle = handle });
        }

        public static void Release(UIAssetHandle handle)
        {
            if (handle == null || !handle.IsValid)
                return;

            if (ResourceManager.TryGetInstance(out ResourceManager resourceManager))
                resourceManager.Release(handle.ResHandle);
        }

        public static void ReleaseInstance(GameObject instance)
        {
            if (instance == null)
                return;

            if (ResourceManager.TryGetInstance(out ResourceManager resourceManager))
                resourceManager.ReleaseInstance(instance);
            else
                UnityEngine.Object.Destroy(instance);
        }
    }
}
