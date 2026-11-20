using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.GamePlay.UI
{
    public interface IResourceBarOwner
    {
        ResourceBarRequest ResourceBar { get; }
    }

    public readonly struct ResourceBarEntry
    {
        public int ItemId { get; }

        public ResourceBarEntry(int itemId)
        {
            ItemId = itemId;
        }
    }

    public sealed class ResourceBarRequest
    {
        public static ResourceBarRequest Hidden { get; } = new ResourceBarRequest(null);

        public Transform Root { get; }
        public Transform Anchor { get; }
        public IReadOnlyList<ResourceBarEntry> Entries { get; }

        public ResourceBarRequest(Transform moduleRoot, params ResourceBarEntry[] entries)
            : this(moduleRoot, null, entries)
        {
        }

        public ResourceBarRequest(Transform moduleRoot, Transform anchor, params ResourceBarEntry[] entries)
        {
            Root = moduleRoot;
            Anchor = anchor;
            Entries = entries;
        }

        public static ResourceBarRequest ShowWallet(Transform moduleRoot)
        {
            return new ResourceBarRequest(moduleRoot,
                new ResourceBarEntry(GlobalData.CoinItemId),
                new ResourceBarEntry(GlobalData.DiamondItemId));
        }
    }
}
