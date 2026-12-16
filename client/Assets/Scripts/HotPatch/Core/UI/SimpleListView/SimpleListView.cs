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
        private const int NoSelection = -1;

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
        private bool _isInitialized;
        private readonly List<IItemRenderer> _renderers = new();
        private Action _renderDataSource;
        private int _selectedIndex = NoSelection;

        public int ItemCount => _renderers.Count;

        public int SelectIndex
        {
            get => _selectedIndex;
            set
            {
                IItemRenderer selected = ApplySelection(value);
                if (selected != null)
                    OnSelectChanged?.Invoke(selected.Index);
            }
        }

        private void Awake()
        {
            TryInitialize();
        }

        private void OnEnable()
        {
            // 隐藏期间绑定的数据要等子节点激活后才能参与布局。
            if (CanScroll && ItemCount > 0)
                RecalculateContentSize();
        }

        private void OnDisable()
        {
            foreach (IItemRenderer renderer in _renderers)
                renderer.Hide();
        }

        private void OnDestroy()
        {
            DisposeItemRenderers();
            _renderDataSource = null;
            OnSelectChanged?.RemoveAllListeners();
            OnSelectRendererItemChanged?.RemoveAllListeners();
            OnRefreshListFinished?.RemoveAllListeners();
        }

        public void SetDataSource<TRenderer, T>(IReadOnlyList<T> data) where TRenderer : ItemRenderer<T>, new()
        {
            _renderDataSource = data == null ? null : () => RenderItems<TRenderer, T>(data);
            Refresh();
        }

        public ItemRenderer<T> GetItemRenderer<T>(int index)
        {
            return (ItemRenderer<T>)_renderers[index];
        }

        public void Refresh()
        {
            if (!TryInitialize())
                return;

            if (_renderDataSource == null)
            {
                Clear();
                return;
            }

            _renderDataSource();
            // 刷新会重建或复用列表项，恢复选中样式时不触发用户选择事件。
            SelectIndexWithoutNotification(_selectedIndex);
            OnRefreshListFinished?.Invoke();
        }

        public void Clear()
        {
            DisposeItemRenderers();
            if (_contentParent != null && _itemPrefab != null)
                _contentParent.DestroyChildrenExcept(_itemPrefab.transform);

            _selectedIndex = NoSelection;
            _renderDataSource = null;
            if (CanScroll && _contentParent != null)
                RecalculateContentSize();
        }

        public void SelectIndexWithoutNotification(int index)
        {
            ApplySelection(index);
        }

        public void ItemRendererChanged<T>(ItemRenderer<T> itemRenderer)
        {
            if (!ReferenceEquals(itemRenderer, GetSelectedRenderer()))
                return;

            OnSelectRendererItemChanged?.Invoke(itemRenderer.Index);
        }

        private bool TryInitialize()
        {
            if (_itemPrefab == null)
            {
                GameLogger.LogError("SimpleListView.TryInitialize failed, itemPrefab is null.", Channel.UI);
                return false;
            }

            if (_isInitialized)
                return true;

            _isInitialized = true;
            if (_contentParent == null)
                _contentParent = transform;

            _itemPrefab.SetActive(false);
            return true;
        }

        private void RenderItems<TRenderer, T>(IReadOnlyList<T> data) where TRenderer : ItemRenderer<T>, new()
        {
            if (ItemCount > 0 && _renderers[0].GetType() != typeof(TRenderer))
                DisposeItemRenderers();

            int count = data.Count;
            if (count > ItemCount)
                AddMissingRenderers<TRenderer, T>(count);
            else if (count < ItemCount)
                RemoveExtraRenderers(count);

            for (int index = 0; index < count; index++)
                GetItemRenderer<T>(index).RenderItem(data[index], index);

            if (CanScroll && (isActiveAndEnabled || count == 0))
                RecalculateContentSize();
        }

        private void AddMissingRenderers<TRenderer, T>(int dataCount) where TRenderer : ItemRenderer<T>, new()
        {
            for (int index = _renderers.Count; index < dataCount; index++)
            {
                GameObject item = Instantiate(_itemPrefab, _contentParent);
                item.SetActive(true);
                var renderer = new TRenderer();
                item.name = $"{_itemPrefab.name}_{index + 1}";
                renderer.Init(item.transform, this);
                _renderers.Add(renderer);
            }
        }

        private void RemoveExtraRenderers(int dataCount)
        {
            for (int index = _renderers.Count - 1; index >= dataCount; index--)
            {
                _renderers[index].Dispose();
                _renderers.RemoveAt(index);
            }
        }

        private void DisposeItemRenderers()
        {
            foreach (IItemRenderer renderer in _renderers)
                renderer.Dispose();

            _renderers.Clear();
        }

        private IItemRenderer ApplySelection(int index)
        {
            // 列表变短时选中最后一项，显式取消选择时保持未选中。
            if (index < 0 || ItemCount == 0)
                _selectedIndex = NoSelection;
            else
                _selectedIndex = Math.Min(index, ItemCount - 1);

            IItemRenderer selected = GetSelectedRenderer();

            foreach (IItemRenderer renderer in _renderers)
                renderer.SelectChanged(renderer == selected);

            return selected;
        }

        private IItemRenderer GetSelectedRenderer()
        {
            if (_selectedIndex < 0 || _selectedIndex >= ItemCount)
                return null;

            return _renderers[_selectedIndex];
        }

        private void RecalculateContentSize()
        {
            if (_scrollRect == null)
            {
                _scrollRect = GetComponent<ScrollRect>();
                _contentRect = _contentParent.GetComponent<RectTransform>();
            }

            if (!_scrollRect.horizontal && !_scrollRect.vertical)
                return;

            if (!_contentRect.TryGetComponent(out LayoutGroup layout))
                return;

            var axis = _scrollRect.horizontal ? RectTransform.Axis.Horizontal : RectTransform.Axis.Vertical;
            // 空网格的首选高度可能为负间距，清空时直接重置滚动范围。
            if (ItemCount == 0)
            {
                _contentRect.SetSizeWithCurrentAnchors(axis, 0f);
                return;
            }

            // 由布局组件计算行列、间距和内边距。纵向计算也依赖横向阶段收集的子项。
            layout.CalculateLayoutInputHorizontal();
            if (axis == RectTransform.Axis.Vertical)
                layout.CalculateLayoutInputVertical();

            float size = _scrollRect.horizontal ? layout.preferredWidth : layout.preferredHeight;
            _contentRect.SetSizeWithCurrentAnchors(axis, size);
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
            private SimpleListView _listView;

            protected Transform _transform;
            protected bool _isSelected;

            public int Index { get; private set; } = NoSelection;
            public T ItemData { get; private set; }
            public Transform Transform => _transform;

            public void Init(Transform itemTransform, SimpleListView listView)
            {
                _transform = itemTransform;
                _listView = listView;
                OnInit();
            }

            internal void RenderItem(T data, int index)
            {
                if (Index >= 0)
                    OnRelease();

                ItemData = data;
                Index = index;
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
                {
                    // Destroy 延迟到帧末，先让移除的行退出本次布局。
                    _transform.gameObject.SetActive(false);
                    Destroy(_transform.gameObject);
                }

                _transform = null;
                _listView = null;
            }

            protected abstract void OnInit();
            protected abstract void OnRender(T data, int index);
            protected virtual void OnSelectedChanged(bool isSelected) { }
            protected virtual void OnHide() { }
            // 每次重新绑定数据前和最终销毁时都会调用，用于解除上一次渲染的绑定。
            protected virtual void OnRelease() { }
            protected virtual void OnDispose() { }
        }
    }
}
