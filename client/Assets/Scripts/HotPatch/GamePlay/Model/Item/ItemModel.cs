using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using cfg;
using Fantasy;
using Game.Core;
using UnityEngine;

namespace Game.GamePlay.Model
{
    public sealed class ItemModel : GameModel<ItemModel>
    {
        private readonly Dictionary<int, long> _items = new();
        private readonly Dictionary<int, long> _appearanceExpirations = new();
        private double _serverTimeOffset;

        public IReadOnlyDictionary<int, long> Items { get; }

        public ItemModel()
        {
            Items = new ReadOnlyDictionary<int, long>(_items);
        }

        protected override void OnInit()
        {
            Reset();
        }

        public override void Dispose()
        {
            ClearData();
        }

        public long GetItemCount(int itemId)
        {
            return _items.TryGetValue(itemId, out long count) ? count : 0;
        }

        public bool HasAppearance(ItemType itemType, int appearanceId)
        {
            double nowUtc = _serverTimeOffset + Time.realtimeSinceStartupAsDouble;
            foreach (Item definition in ConfigDataManager.Instance.TbItem.DataList)
            {
                if (definition.ItemType == itemType && definition.RelationId == appearanceId
                    && _appearanceExpirations.TryGetValue(definition.Id, out long expiresAtUtc)
                    && (expiresAtUtc == 0 || expiresAtUtc > nowUtc))
                    return true;
            }

            return false;
        }

        internal void Apply(IReadOnlyList<PlayerItem> items, long serverTimeUtc)
        {
            ClearData();
            _serverTimeOffset = serverTimeUtc - Time.realtimeSinceStartupAsDouble;
            foreach (PlayerItem item in items ?? Array.Empty<PlayerItem>())
            {
                _items.Add(item.ItemId, item.Count);
                Item definition = ConfigDataManager.Instance.TbItem.GetOrDefault(item.ItemId);
                if (definition?.ItemType is ItemType.Avatar or ItemType.AvatarFrame
                    && item.Count > 0 && !item.IsAppearanceUnlockPending)
                    _appearanceExpirations.Add(item.ItemId, item.ExpiresAtUtc);
            }
            EventManager.Instance.BroadcastEvent(new ItemDataChangedEvent());
        }

        internal void Reset()
        {
            ClearData();
            EventManager.Instance?.BroadcastEvent(new ItemDataChangedEvent());
        }

        private void ClearData()
        {
            _items.Clear();
            _appearanceExpirations.Clear();
            _serverTimeOffset = 0;
        }
    }
}
