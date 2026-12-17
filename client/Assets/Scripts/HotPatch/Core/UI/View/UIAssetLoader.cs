using System;
using Cysharp.Threading.Tasks;
using Game.Logger;
using UnityEngine;
using UnityEngine.U2D;
using Channel = Game.Logger.Channel;
using Object = UnityEngine.Object;

namespace Game.Core
{
    public static class UIAssetLoader
    {
        private const string RootAddress = "UIRoot";

        internal static GameObject InstantiateRoot()
        {
            var root = ResourceManager.Instance?.InstantiateSync(RootAddress);
            if (root == null)
            {
                GameLogger.LogError($"UIAssetLoader.InstantiateRoot failed. Location={RootAddress}", Channel.UI);
                return null;
            }

            root.name = RootAddress;
            Object.DontDestroyOnLoad(root);
            return root;
        }

        public static async UniTask<GameObject> InstantiatePrefabAsync(string location, Transform parent = null)
        {
            if (ResourceManager.Instance == null)
            {
                GameLogger.LogError($"UIAssetLoader.InstantiatePrefabAsync missing ResourceManager. Path={location}", Channel.UI);
                return null;
            }

            try
            {
                return await ResourceManager.Instance.InstantiateAsync(location, parent);
            }
            catch (Exception exception)
            {
                GameLogger.LogError($"UIAssetLoader.InstantiatePrefabAsync failed. Location={location}: {exception}", Channel.UI);
                return null;
            }
        }

        public static void LoadPrefab(string location, Action<GameObject> onComplete)
        {
            LoadPrefabCallbackAsync(location, onComplete).Forget();
        }

        public static void LoadSprite(string location, Action<Sprite, ResHandle> onComplete)
        {
            LoadAssetCallbackAsync(location, nameof(LoadSprite), onComplete).Forget();
        }

        public static void LoadAtlas(string location, Action<SpriteAtlas, ResHandle> onComplete)
        {
            LoadAssetCallbackAsync(location, nameof(LoadAtlas), onComplete).Forget();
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

        private static async UniTask LoadPrefabCallbackAsync(string location, Action<GameObject> onComplete)
        {
            GameObject instance = await InstantiatePrefabAsync(location);
            onComplete?.Invoke(instance);
        }

        private static async UniTask LoadAssetCallbackAsync<TAsset>(string location, string operation,
            Action<TAsset, ResHandle> onComplete) where TAsset : Object
        {
            if (ResourceManager.Instance == null)
            {
                GameLogger.LogError($"UIAssetLoader.{operation} missing ResourceManager. Path={location}", Channel.UI);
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
