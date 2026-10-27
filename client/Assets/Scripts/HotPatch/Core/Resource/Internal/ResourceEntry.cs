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

        public ResourceEntry(string packageName, string location, AssetHandle assetHandle)
        {
            PackageName = packageName;
            Location = location;
            AssetHandle = assetHandle;
            RefCount = 1;
        }

        public bool IsAlive => AssetHandle != null && AssetHandle.Status == EOperationStatus.Succeed;

        public Object Asset => AssetHandle?.AssetObject;
    }
}
