using System.Collections.Generic;
using System.Collections.ObjectModel;
using Fantasy;
using Game.Core;

namespace Game.GamePlay.Model
{
    public sealed class ItemModel : GameModel<ItemModel>
    {
        private readonly Dictionary<int, long> _items = new();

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
            _items.Clear();
        }

        public long GetItemCount(int itemId)
        {
            return _items.TryGetValue(itemId, out long count) ? count : 0;
        }

        internal void Apply(IReadOnlyList<PlayerItem> items)
        {
            if (items == null || items.Count == 0)
                return;

            _items.Clear();
            foreach (PlayerItem item in items)
                _items.Add(item.ItemId, item.Count);
            EventManager.Instance.BroadcastEvent(new ItemDataChangedEvent());
        }

        internal void Reset()
        {
            _items.Clear();
            EventManager.Instance?.BroadcastEvent(new ItemDataChangedEvent());
        }
    }
}
