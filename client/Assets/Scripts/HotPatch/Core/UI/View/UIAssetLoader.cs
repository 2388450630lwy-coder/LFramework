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
            var root = ResourceManager.Instance.InstantiateSync(RootAddress);
            if (root == null)
            {
                GameLogger.LogError($"UIAssetLoader.InstantiateRoot failed. Location={RootAddress}", Channel.UI);
                return null;
            }

            root.name = RootAddress;
            Object.DontDestroyOnLoad(root);
            return root;
        }

        public static UniTask<GameObject> InstantiatePrefabAsync(string location, Transform parent = null)
        {
            return ResourceManager.Instance.InstantiateAsync(location, parent);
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
