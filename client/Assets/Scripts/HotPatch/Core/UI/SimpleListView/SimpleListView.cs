using System;
using System.Collections.Generic;
using Game.Logger;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Game.Core.UI.SimpleListView
{
    public class SimpleListView : MonoBehaviour
    {
        private const int InvalidSelectIndex = -1;

        [SerializeField]
        [FormerlySerializedAs("contentParent")]
        private Transform _contentParent;

        [SerializeField]
        [FormerlySerializedAs("itemPrefab")]
        private GameObject _itemPrefab;

        [HideInInspector]
        public UnityEvent<int> OnSelectChanged;

        [HideInInspector]
        public UnityEvent<int> OnSelectRendererItemChanged;

        [HideInInspector]
        public UnityEvent OnRefreshListFinished;

        [HideInInspector]
        [FormerlySerializedAs("canScroll")]
        public bool CanScroll;

        private ScrollRect _scrollRect;
        private RectTransform _contentRect;
        private Vector2 _itemSize;
        private bool _isInitialized;
        private List<IItemRenderer> _rendererList;
        private Action _renderTypedItems;
        private int _selectIndex = InvalidSelectIndex;

        public void SetDataSource<TRenderer, T>(IReadOnlyList<T> data) where TRenderer : ItemRenderer<T>, new()
        {
            if (data == null)
            {
                _renderTypedItems = null;
                Refresh();
                return;
            }

            _renderTypedItems = () => RenderItems<TRenderer, T>(data);
            Refresh();
        }

        public int ItemCount => _rendererList == null ? 0 : _rendererList.Count;

        public ItemRenderer<T> GetItemRenderer<T>(int index)
        {
            return (ItemRenderer<T>)_rendererList[index];
        }

        public int SelectIndex
        {
            get => _selectIndex;
            set
            {
                IItemRenderer selected = SetSelectIndex(value);
                if (selected != null)
                    OnSelectChanged?.Invoke(selected.Index);
            }
        }

        private void Awake()
        {
            if (_itemPrefab == null)
            {
                GameLogger.LogError("SimpleListView.Awake failed, itemPrefab is null.", Channel.UI);
                return;
            }

            Init();
        }

        private void OnDisable()
        {
            if (_rendererList == null)
                return;

            foreach (IItemRenderer renderer in _rendererList)
                renderer.Hide();
        }

        private void OnDestroy()
        {
            DisposeItemRenderers();
            _rendererList = null;
            _renderTypedItems = null;
            OnSelectChanged?.RemoveAllListeners();
            OnSelectRendererItemChanged?.RemoveAllListeners();
            OnRefreshListFinished?.RemoveAllListeners();
        }

        public void Clear()
        {
            DisposeItemRenderers();
            if (_contentParent != null && _itemPrefab != null)
                _contentParent.DestroyChildrenExcept(_itemPrefab.transform);

            _selectIndex = InvalidSelectIndex;
            _renderTypedItems = null;
        }

        public void Refresh()
        {
            if (!_isInitialized)
                Init();

            if (_itemPrefab == null)
                return;

            if (_renderTypedItems == null)
            {
                Clear();
                return;
            }

            _renderTypedItems();
            SelectIndexWithoutNotification(_selectIndex);
            OnRefreshListFinished?.Invoke();
        }

        public void SelectIndexWithoutNotification(int index)
        {
            SetSelectIndex(index);
        }

        public void ItemRendererChanged<T>(ItemRenderer<T> itemRenderer)
        {
            if (!ReferenceEquals(itemRenderer, ResolveSelected()))
                return;

            OnSelectRendererItemChanged?.Invoke(itemRenderer.Index);
        }

        private void Init()
        {
            if (_isInitialized)
                return;

            _isInitialized = true;
            if (_contentParent == null)
                _contentParent = transform;

            _itemPrefab.SetActive(false);
        }

        private void DisposeItemRenderers()
        {
            if (_rendererList == null)
                return;

            foreach (IItemRenderer renderer in _rendererList)
                renderer.Dispose();

            _rendererList.Clear();
        }

        private void RenderItems<TRenderer, T>(IReadOnlyList<T> data) where TRenderer : ItemRenderer<T>, new()
        {
            int dataCount = data.Count;
            SyncRenderers<TRenderer, T>(dataCount);

            for (int index = 0; index < dataCount; index++)
                ((ItemRenderer<T>)_rendererList[index]).RenderItem(data[index], index);
        }

        private void SyncRenderers<TRenderer, T>(int dataCount) where TRenderer : ItemRenderer<T>, new()
        {
            _rendererList ??= new();
            if (_rendererList.Count > 0 && _rendererList[0].GetType() != typeof(TRenderer))
                DisposeItemRenderers();

            if (dataCount > _rendererList.Count)
                CreateRenderers<TRenderer, T>(dataCount);
            else if (dataCount < _rendererList.Count)
                RemoveRenderers(dataCount);

            if (CanScroll)
                RecalculateContentSize(dataCount);
        }

        private void CreateRenderers<TRenderer, T>(int dataCount) where TRenderer : ItemRenderer<T>, new()
        {
            for (int index = _rendererList.Count; index < dataCount; index++)
            {
                GameObject item = Instantiate(_itemPrefab, _contentParent);
                item.SetActive(true);
                ItemRenderer<T> itemRenderer = new TRenderer();
                item.name = $"{_itemPrefab.name}_{index + 1}";
                itemRenderer.Init(item.transform, this);
                _rendererList.Add(itemRenderer);
            }
        }

        private void RemoveRenderers(int dataCount)
        {
            for (int index = _rendererList.Count - 1; index >= dataCount; index--)
            {
                _rendererList[index].Dispose();
                _rendererList.RemoveAt(index);
            }
        }

        private void RecalculateContentSize(int dataCount)
        {
            CacheScrollMetrics();
            if (_scrollRect.horizontal)
                ApplyHorizontalContentSize(dataCount);
            else if (_scrollRect.vertical)
                ApplyVerticalContentSize(dataCount);
        }

        private void CacheScrollMetrics()
        {
            if (_scrollRect != null)
                return;

            _scrollRect = GetComponent<ScrollRect>();
            _contentRect = _contentParent.GetComponent<RectTransform>();
            RectTransform itemRect = _itemPrefab.GetComponent<RectTransform>();
            _itemSize = new Vector2(itemRect.rect.width, itemRect.rect.height);
        }

        private void ApplyHorizontalContentSize(int dataCount)
        {
            HorizontalLayoutGroup horizontalLayout = _contentParent.GetComponent<HorizontalLayoutGroup>();
            if (horizontalLayout != null)
                _contentRect.sizeDelta = new((_itemSize.x + horizontalLayout.spacing) * dataCount, _contentRect.sizeDelta.y);

            GridLayoutGroup gridLayout = _contentParent.GetComponent<GridLayoutGroup>();
            if (gridLayout != null)
                _contentRect.sizeDelta = new((_itemSize.x + gridLayout.spacing.x) * dataCount, _contentRect.sizeDelta.y);
        }

        private void ApplyVerticalContentSize(int dataCount)
        {
            VerticalLayoutGroup verticalLayout = _contentParent.GetComponent<VerticalLayoutGroup>();
            if (verticalLayout != null)
                _contentRect.sizeDelta = new(_contentRect.sizeDelta.x, (_itemSize.y + verticalLayout.spacing) * dataCount);

            GridLayoutGroup gridLayout = _contentParent.GetComponent<GridLayoutGroup>();
            if (gridLayout != null)
                _contentRect.sizeDelta = new(_contentRect.sizeDelta.x, (_itemSize.y + gridLayout.spacing.y) * dataCount);
        }

        private IItemRenderer SetSelectIndex(int index)
        {
            int itemCount = ItemCount;
            _selectIndex = index < 0 || itemCount == 0 ? InvalidSelectIndex : Math.Min(index, itemCount - 1);
            IItemRenderer selected = ResolveSelected();
            if (_rendererList == null)
                return null;

            foreach (IItemRenderer renderer in _rendererList)
                renderer.SelectChanged(renderer == selected);

            return selected;
        }

        private IItemRenderer ResolveSelected()
        {
            if (_selectIndex < 0 || _selectIndex >= ItemCount)
                return null;

            return _rendererList[_selectIndex];
        }

        private interface IItemRenderer
        {
            int Index { get; }
            void Hide();
            void Dispose();
            void SelectChanged(bool isSelected);
        }

        public abstract class ItemRenderer<T> : IItemRenderer
        {
            private int _index;
            private SimpleListView _listView;
            private T _itemData;

            protected Transform _transform;
            protected bool _isSelected;

            public int Index => _index;
            public T ItemData => _itemData;
            public Transform Transform => _transform;

            public void Init(Transform itemTransform, SimpleListView listView)
            {
                _transform = itemTransform;
                _listView = listView;
                OnInit();
            }

            internal void RenderItem(T data, int index)
            {
                _itemData = data;
                _index = index;
                OnRelease();
                OnRender(data, index);
            }

            public void Render(T data, int index)
            {
                OnRender(data, index);
            }

            public void DoSelect(bool shouldIgnoreSelected = false)
            {
                if (_isSelected && !shouldIgnoreSelected)
                    return;

                _listView.SelectIndex = Index;
            }

            public void SelectChanged(bool isSelected)
            {
                _isSelected = isSelected;
                OnSelectedChanged(_isSelected);
            }

            public void Hide()
            {
                OnHide();
            }

            public void Dispose()
            {
                OnDispose();
                OnRelease();
                if (_transform != null)
                    Destroy(_transform.gameObject);

                _transform = null;
                _listView = null;
            }

            protected abstract void OnInit();
            protected abstract void OnRender(T data, int index);
            protected virtual void OnSelectedChanged(bool isSelected) {}
            protected virtual void OnHide() {}
            protected virtual void OnRelease() {}
            protected virtual void OnDispose() {}
        }
    }
}
