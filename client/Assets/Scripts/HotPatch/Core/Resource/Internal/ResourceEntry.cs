using UnityEngine;
using YooAsset;

namespace Game.Core.Internal
{
    internal sealed class ResourceEntry
    {
        public string PackageName { get; }
        public string Location { get; }
        public AssetHandle AssetHandle { get; }
        public int RefCount { get; set; }

        private bool _isReleased;

        public ResourceEntry(string packageName, string location, AssetHandle assetHandle)
        {
            PackageName = packageName;
            Location = location;
            AssetHandle = assetHandle;
            RefCount = 1;
        }

        public bool IsAlive => !_isReleased && AssetHandle != null && AssetHandle.Status == EOperationStatus.Succeed;

        public Object Asset => _isReleased ? null : AssetHandle?.AssetObject;

        public void ReleaseAsset()
        {
            if (_isReleased)
                return;

            _isReleased = true;
            AssetHandle?.Release();
        }
    }
}
