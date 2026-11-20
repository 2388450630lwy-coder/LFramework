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
        public bool HasAddButton { get; }

        public ResourceBarEntry(int itemId, bool hasAddButton = false)
        {
            ItemId = itemId;
            HasAddButton = hasAddButton;
        }
    }

    public readonly struct ResourceBarAddClickedEvent
    {
        public string ModuleName { get; }
        public int ItemId { get; }

        public ResourceBarAddClickedEvent(string moduleName, int itemId)
        {
            ModuleName = moduleName;
            ItemId = itemId;
        }
    }

    // A null request on a popup preserves the bar underneath its mask.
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

        public static ResourceBarRequest ShowWallet(Transform anchor = null)
        {
            return new ResourceBarRequest(anchor,
                new ResourceBarEntry(GlobalData.CoinItemId),
                new ResourceBarEntry(GlobalData.DiamondItemId));
        }
    }
}
