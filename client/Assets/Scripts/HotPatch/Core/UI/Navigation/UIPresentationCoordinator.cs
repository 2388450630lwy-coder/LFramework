using System;
using System.Collections.Generic;
using Game.Core.UI.Module;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Core.UI.Navigation
{
    internal sealed class UIPresentationCoordinator
    {
        private static readonly Color BackMaskColor = new(0.025f, 0.018f, 0.06f, 0.85f);

        private readonly List<VisibleEntry> _orderedEntries = new();
        private Image _backMask;
        private Action _onBackMaskClick;

        public UINavigationEntry BlockingOverlay { get; private set; }

        public void Refresh(List<UINavigationEntry> navigationEntries, IEnumerable<UINavigationEntry> visibleOverlays)
        {
            CollectAndOrderVisibleEntries(navigationEntries, visibleOverlays);
            UINavigationEntry topModal = UpdateInputAndFocus();
            UpdateBackMask(topModal?.Module);
        }

        public void Release()
        {
            _orderedEntries.Clear();
            BlockingOverlay = null;
            _onBackMaskClick = null;
            _backMask = null;
        }

        private void CollectAndOrderVisibleEntries(List<UINavigationEntry> navigationEntries,
            IEnumerable<UINavigationEntry> visibleOverlays)
        {
            _orderedEntries.Clear();
            AppendVisibleEntries(navigationEntries, isOverlay: false);
            AppendVisibleEntries(visibleOverlays, isOverlay: true);
            _orderedEntries.Sort((left, right) => CompareRenderOrder(left.Entry, right.Entry));
        }

        private void AppendVisibleEntries(IEnumerable<UINavigationEntry> entries, bool isOverlay)
        {
            foreach (UINavigationEntry entry in entries)
            {
                if (!entry.Module.IsShown)
                    continue;

                entry.Module.ViewTransform.SetAsLastSibling();
                _orderedEntries.Add(new VisibleEntry(entry, isOverlay));
            }
        }

        private UINavigationEntry UpdateInputAndFocus()
        {
            UINavigationEntry topModal = null;
            BlockingOverlay = null;

            EventSystem eventSystem = EventSystem.current;
            Transform currentSelection = eventSystem != null ? eventSystem.currentSelectedGameObject?.transform : null;
            if (currentSelection != null && !currentSelection.gameObject.activeInHierarchy)
            {
                eventSystem.SetSelectedGameObject(null);
                currentSelection = null;
            }

            for (int i = _orderedEntries.Count - 1; i >= 0; i--)
            {
                VisibleEntry item = _orderedEntries[i];
                bool isInputEnabled = topModal == null && item.Entry.Route.AcceptsInput;
                item.Entry.Module.SetInputEnabled(isInputEnabled);

                if (!isInputEnabled && currentSelection != null
                    && currentSelection.IsChildOf(item.Entry.Module.ViewTransform))
                {
                    eventSystem.SetSelectedGameObject(null);
                    currentSelection = null;
                }

                if (item.Entry.Route.CoverMode == UICoverMode.None)
                    continue;

                topModal ??= item.Entry;
                if (BlockingOverlay == null && item.IsOverlay)
                    BlockingOverlay = item.Entry;
            }

            return topModal;
        }

        private void UpdateBackMask(IUIModule modalModule)
        {
            if (modalModule == null)
            {
                if (_backMask != null)
                    _backMask.gameObject.SetActive(false);

                _onBackMaskClick = null;
                return;
            }

            EnsureBackMask();
            Transform owner = modalModule.ViewTransform;
            RectTransform maskRect = _backMask.rectTransform;
            PlaceMaskBehind(maskRect, owner);
            StretchFullScreen(maskRect);

            _backMask.gameObject.layer = owner.gameObject.layer;
            _backMask.color = modalModule.HasBackMask ? BackMaskColor : Color.clear;
            _onBackMaskClick = modalModule.BackMaskClick;
            _backMask.gameObject.SetActive(true);
        }

        private void EnsureBackMask()
        {
            if (_backMask != null)
                return;

            var maskObject = new GameObject("BackMask", typeof(RectTransform), typeof(Image), typeof(Button));
            _backMask = maskObject.GetComponent<Image>();

            Button button = maskObject.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = default;
            button.onClick.AddListener(OnBackMaskClicked);
        }

        private void OnBackMaskClicked()
        {
            _onBackMaskClick?.Invoke();
        }

        private static int CompareRenderOrder(UINavigationEntry left, UINavigationEntry right)
        {
            Transform leftView = left.Module.ViewTransform;
            Transform rightView = right.Module.ViewTransform;
            if (leftView.parent == rightView.parent)
                return leftView.GetSiblingIndex().CompareTo(rightView.GetSiblingIndex());

            return leftView.parent.GetSiblingIndex().CompareTo(rightView.parent.GetSiblingIndex());
        }

        private static void PlaceMaskBehind(RectTransform maskRect, Transform owner)
        {
            maskRect.SetParent(owner.parent, false);
            int ownerIndex = owner.GetSiblingIndex();
            // 遮罩已在目标前面时，移出自身会让目标索引左移 1 位。
            int targetIndex = maskRect.GetSiblingIndex() < ownerIndex ? ownerIndex - 1 : ownerIndex;
            maskRect.SetSiblingIndex(targetIndex);
        }

        private static void StretchFullScreen(RectTransform rectTransform)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }

        private readonly struct VisibleEntry
        {
            public UINavigationEntry Entry { get; }
            public bool IsOverlay { get; }

            public VisibleEntry(UINavigationEntry entry, bool isOverlay)
            {
                Entry = entry;
                IsOverlay = isOverlay;
            }
        }
    }
}
