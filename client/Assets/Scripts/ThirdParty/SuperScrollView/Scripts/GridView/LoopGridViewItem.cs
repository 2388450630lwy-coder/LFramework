using UnityEngine;

namespace SuperScrollView
{
    public class LoopGridViewItem : MonoBehaviour
    {
        private int _itemIndex = -1;
        private int _row = -1;
        private int _column = -1;
        private int _itemId = -1;
        private LoopGridView _parentGridView;
        private bool _isInitHandlerCalled;
        private string _itemPrefabName;
        private RectTransform _cachedRectTransform;
        private int _itemCreatedCheckFrameCount;
        private object _userObjectData;
        private int _userIntData1;
        private int _userIntData2;
        private string _userStringData1;
        private string _userStringData2;
        private LoopGridViewItem _prevItem;
        private LoopGridViewItem _nextItem;
        private LoopListViewItem2.BaseItem _item;

        public LoopListViewItem2.BaseItem Item => _item;

        public object UserObjectData
        {
            get => _userObjectData;
            set => _userObjectData = value;
        }

        public int UserIntData1
        {
            get => _userIntData1;
            set => _userIntData1 = value;
        }

        public int UserIntData2
        {
            get => _userIntData2;
            set => _userIntData2 = value;
        }

        public string UserStringData1
        {
            get => _userStringData1;
            set => _userStringData1 = value;
        }

        public string UserStringData2
        {
            get => _userStringData2;
            set => _userStringData2 = value;
        }

        public int ItemCreatedCheckFrameCount
        {
            get => _itemCreatedCheckFrameCount;
            set => _itemCreatedCheckFrameCount = value;
        }

        public RectTransform CachedRectTransform
        {
            get
            {
                if (_cachedRectTransform == null)
                    _cachedRectTransform = gameObject.GetComponent<RectTransform>();

                return _cachedRectTransform;
            }
        }

        public string ItemPrefabName
        {
            get => _itemPrefabName;
            set => _itemPrefabName = value;
        }

        public int Row
        {
            get => _row;
            set => _row = value;
        }

        public int Column
        {
            get => _column;
            set => _column = value;
        }

        public int ItemIndex
        {
            get => _itemIndex;
            set => _itemIndex = value;
        }

        public int ItemId
        {
            get => _itemId;
            set => _itemId = value;
        }

        public bool IsInitHandlerCalled
        {
            get => _isInitHandlerCalled;
            set => _isInitHandlerCalled = value;
        }

        public LoopGridView ParentGridView
        {
            get => _parentGridView;
            set => _parentGridView = value;
        }

        public LoopGridViewItem PrevItem
        {
            get => _prevItem;
            set => _prevItem = value;
        }

        public LoopGridViewItem NextItem
        {
            get => _nextItem;
            set => _nextItem = value;
        }

        private void OnDestroy()
        {
            DisposeItem();
        }

        internal T GetOrCreateItem<T>() where T : LoopListViewItem2.BaseItem, new()
        {
            return LoopListViewItem2.BaseItem.GetOrCreateBinding<T>(ref _item, CachedRectTransform);
        }

        internal void ReleaseItem()
        {
            _item?.Release();
        }

        internal void DisposeItem()
        {
            LoopListViewItem2.BaseItem.DisposeBinding(ref _item);
        }
    }
}
