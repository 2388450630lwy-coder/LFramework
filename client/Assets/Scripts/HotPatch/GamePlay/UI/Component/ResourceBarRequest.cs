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

        public Transform Anchor { get; }
        public IReadOnlyList<ResourceBarEntry> Entries { get; }

        public ResourceBarRequest(Transform anchor, params ResourceBarEntry[] entries)
        {
            Anchor = anchor;
            Entries = entries;
        }

        public static ResourceBarRequest ShowWallet(Transform anchor, params ResourceBarEntry[] entries)
        {
            if (entries == null || entries.Length == 0)
            {
                entries = new[]
                {
                    new ResourceBarEntry(GlobalData.CoinItemId),
                    new ResourceBarEntry(GlobalData.DiamondItemId),
                };
            }

            return new ResourceBarRequest(anchor, entries);
        }
    }
}
