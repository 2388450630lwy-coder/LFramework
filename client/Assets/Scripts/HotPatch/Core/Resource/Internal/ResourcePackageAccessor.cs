using Game.Logger;
using YooAsset;

namespace Game.Core.Internal
{
    internal sealed class ResourcePackageAccessor
    {
        public bool TryGetPackage(string packageName, out ResourcePackage package)
        {
            package = null;

            if (string.IsNullOrEmpty(packageName))
            {
                GameLogger.LogError("ResourcePackageAccessor.TryGetPackage failed, packageName is null or empty.");
                return false;
            }

            package = YooAssets.GetPackage(packageName);
            if (package == null)
            {
                GameLogger.LogError($"ResourcePackageAccessor.TryGetPackage failed, package not found. Package={packageName}");
                return false;
            }

            return true;
        }
    }
}
