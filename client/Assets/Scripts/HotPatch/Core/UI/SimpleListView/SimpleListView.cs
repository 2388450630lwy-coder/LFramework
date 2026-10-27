using System;
using System.Collections;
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
        public UnityEvent<int, BaseItemRenderer> OnSelectChanged;

        [HideInInspector]
        public UnityEvent<BaseItemRenderer> OnSelectRendererItemChanged;

        [HideInInspector]
        public UnityEvent OnRefreshListFinished;

        [HideInInspector]
        [FormerlySerializedAs("canScroll")]
        public bool CanScroll;

        private ScrollRect _scrollRect;
        private RectTransform _contentRect;
        private Vector2 _itemSize;
        private bool _isInitialized;
        private List<BaseItemRenderer> _itemRenderers;
        private Type _itemRendererType;
        private IList _dataSource;
        private int _selectIndex = InvalidSelectIndex;
        private BaseItemRenderer _selectItemRenderer;

        public List<BaseItemRenderer> ItemRenderers => _itemRenderers;

        public IList DataSource
        {
            get => _dataSource;
            set
            {
                _dataSource = value;
                Refresh();
            }
        }

        public int SelectIndex
        {
            get => _selectIndex;
            set
            {
                SetSelectIndex(value);
                if (_selectItemRenderer != null)
                    OnSelectChanged?.Invoke(_selectIndex, _selectItemRenderer);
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
            if (_itemRenderers == null)
                return;

            foreach (BaseItemRenderer itemRenderer in _itemRenderers)
                itemRenderer.Hide();
        }

        private void OnDestroy()
        {
            DisposeItemRenderers();
            _itemRenderers = null;
            _dataSource = null;
            OnSelectChanged?.RemoveAllListeners();
            OnSelectRendererItemChanged?.RemoveAllListeners();
            OnRefreshListFinished?.RemoveAllListeners();
        }

        public void SetRenderer<T>() where T : BaseItemRenderer
        {
            _itemRendererType = typeof(T);
            Refresh();
        }

        public void Clear()
        {
            DisposeItemRenderers();
            if (_contentParent != null && _itemPrefab != null)
                _contentParent.DestroyChildrenExcept(_itemPrefab.transform);

            _selectIndex = InvalidSelectIndex;
            _dataSource = null;
        }

        public void Refresh()
        {
            if (!_isInitialized)
                Init();

            if (_itemPrefab == null)
                return;

            if (_dataSource == null)
            {
                Clear();
                return;
            }

            if (_itemRendererType == null)
                SetRenderer<BaseItemRenderer>();

            SyncItemRenderers();
            RenderItems();
            SelectIndexWithoutNotification(_selectIndex);
            OnRefreshListFinished?.Invoke();
        }

        public void SelectIndexWithoutNotification(int index)
        {
            SetSelectIndex(index);
        }

        public void ItemRendererChanged(BaseItemRenderer itemRenderer)
        {
            if (itemRenderer != _selectItemRenderer)
                return;

            OnSelectRendererItemChanged?.Invoke(itemRenderer);
        }

        private void Init()
        {
            if (_isInitialized)
                return;

            _isInitialized = true;
            if (_contentParent == null)
                _contentParent = transform;

            _itemPrefab.SetActive(false);
            _itemRenderers = new List<BaseItemRenderer>();
        }

        private void DisposeItemRenderers()
        {
            if (_itemRenderers == null)
                return;

            foreach (BaseItemRenderer itemRenderer in _itemRenderers)
                itemRenderer.Dispose();

            _itemRenderers.Clear();
        }

        private void RenderItems()
        {
            for (int index = 0; index < _dataSource.Count; index++)
            {
                BaseItemRenderer itemRenderer = _itemRenderers[index];
                itemRenderer?.PreRender(_dataSource[index], index);
            }
        }

        private void SyncItemRenderers()
        {
            if (_dataSource == null || _itemRenderers == null)
                return;

            int dataCount = _dataSource.Count;
            if (dataCount > _itemRenderers.Count)
                CreateItemRenderers(dataCount);
            else if (dataCount < _itemRenderers.Count)
                RemoveExtraItemRenderers(dataCount);

            if (CanScroll)
                RecalculateContentSize(dataCount);
        }

        private void CreateItemRenderers(int dataCount)
        {
            for (int index = _itemRenderers.Count; index < dataCount; index++)
            {
                GameObject item = Instantiate(_itemPrefab, _contentParent);
                item.SetActive(true);
                if (Activator.CreateInstance(_itemRendererType) is not BaseItemRenderer itemRenderer)
                    continue;

                item.name = $"{_itemPrefab.name}_{index + 1}";
                itemRenderer.Init(item.transform, this);
                _itemRenderers.Add(itemRenderer);
            }
        }

        private void RemoveExtraItemRenderers(int dataCount)
        {
            for (int index = _itemRenderers.Count - 1; index >= dataCount; index--)
            {
                _itemRenderers[index].Dispose();
                _itemRenderers.RemoveAt(index);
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
            {
                _contentRect.sizeDelta = new Vector2((_itemSize.x + horizontalLayout.spacing) * dataCount,
                    _contentRect.sizeDelta.y);
            }

            GridLayoutGroup gridLayout = _contentParent.GetComponent<GridLayoutGroup>();
            if (gridLayout != null)
            {
                _contentRect.sizeDelta = new Vector2((_itemSize.x + gridLayout.spacing.x) * dataCount,
                    _contentRect.sizeDelta.y);
            }
        }

        private void ApplyVerticalContentSize(int dataCount)
        {
            VerticalLayoutGroup verticalLayout = _contentParent.GetComponent<VerticalLayoutGroup>();
            if (verticalLayout != null)
            {
                _contentRect.sizeDelta = new Vector2(_contentRect.sizeDelta.x,
                    (_itemSize.y + verticalLayout.spacing) * dataCount);
            }

            GridLayoutGroup gridLayout = _contentParent.GetComponent<GridLayoutGroup>();
            if (gridLayout != null)
            {
                _contentRect.sizeDelta = new Vector2(_contentRect.sizeDelta.x,
                    (_itemSize.y + gridLayout.spacing.y) * dataCount);
            }
        }

        private void SetSelectIndex(int index)
        {
            _selectIndex = index;
            BaseItemRenderer selectedRenderer = ResolveSelectedRenderer();
            ApplySelection(selectedRenderer);
            _selectItemRenderer = selectedRenderer;
        }

        private BaseItemRenderer ResolveSelectedRenderer()
        {
            if (_selectIndex < 0 || _itemRenderers == null || _itemRenderers.Count == 0)
                return null;

            if (_selectIndex >= _itemRenderers.Count)
                return _itemRenderers[_itemRenderers.Count - 1];

            return _itemRenderers[_selectIndex];
        }

        private void ApplySelection(BaseItemRenderer selectedRenderer)
        {
            if (_itemRenderers == null)
                return;

            foreach (BaseItemRenderer itemRenderer in _itemRenderers)
                itemRenderer.SelectChanged(selectedRenderer == itemRenderer);
        }

        public abstract class BaseItemRenderer
        {
            private int _index;
            private SimpleListView _listView;
            private object _data;
            protected Transform _transform;
            protected bool _isSelected;
            public int Index => _index;
            public Transform Transform => _transform;
            public object Data => _data;

            public void Init(Transform itemTransform, SimpleListView listView)
            {
                _transform = itemTransform;
                _listView = listView;
                OnInit();
            }

            public void PreRender(object data, int index)
            {
                _data = data;
                _index = index;
                Reset();
                Render(data, index);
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

            public virtual void Dispose()
            {
                Reset();
                if (_transform != null)
                    UnityEngine.Object.Destroy(_transform.gameObject);

                _transform = null;
                _listView = null;
                _data = null;
            }

            protected abstract void OnInit();
            public abstract void Render(object data, int index);
            protected virtual void OnSelectedChanged(bool isSelected) {}
            public virtual void Hide() {}
            protected virtual void Reset() {}
        }
    }
}
