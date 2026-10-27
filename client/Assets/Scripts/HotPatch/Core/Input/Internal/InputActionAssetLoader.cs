using Game.Logger;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Core.Internal
{
    internal static class InputActionAssetLoader
    {
        private const string PackageLocation = "GameInputActions";

        public static InputActionAsset Load()
        {
            if (ResourceManager.TryGetInstance(out ResourceManager resourceManager))
            {
                ResHandle handle = resourceManager.LoadAssetSync<InputActionAsset>(PackageLocation);
                if (handle.IsValid && handle.Asset is InputActionAsset assetFromPackage)
                    return Object.Instantiate(assetFromPackage);
            }

            GameLogger.LogError(
                $"InputActionAssetLoader.Load failed, asset not found in YooAsset Res package. Location={PackageLocation}");
            return null;
        }
    }
}
