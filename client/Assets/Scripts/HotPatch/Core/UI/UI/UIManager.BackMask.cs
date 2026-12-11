using System;
using System.Collections.Generic;
using Game.Core.UI.Navigation;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Core
{
    public sealed partial class UIManager
    {
        private static readonly Color BackMaskColor = new(0.025f, 0.018f, 0.06f, 0.8f);
        private readonly List<VisibleEntry> _orderedEntries = new();
        private Image _backMask;
        private Action _onBackMaskClick;
        private UINavigationEntry BlockingFree { get; set; }

        private void RefreshBackMask()
        {
            CollectAndOrderVisibleEntries();
            UpdateBackMask();
        }

        private void ReleaseBackMask()
        {
            _orderedEntries.Clear();
            BlockingFree = null;
            _onBackMaskClick = null;
            _backMask = null;
        }

        private void CollectAndOrderVisibleEntries()
        {
            _orderedEntries.Clear();
            AppendVisibleEntries(_navigationEntries, isFree: false);
            AppendVisibleEntries(EnumerateVisibleFree(), isFree: true);
            _orderedEntries.Sort((left, right) => CompareRenderOrder(left.Entry, right.Entry));
        }

        private void AppendVisibleEntries(IEnumerable<UINavigationEntry> entries, bool isFree)
        {
            foreach (UINavigationEntry entry in entries)
            {
                if (!entry.Module.IsShown)
                    continue;

                entry.Module.ViewTransform.SetAsLastSibling();
                _orderedEntries.Add(new VisibleEntry(entry, isFree));
            }
        }

        private void UpdateBackMask()
        {
            UINavigationEntry maskOwner = null;
            BlockingFree = null;
            for (int i = _orderedEntries.Count - 1; i >= 0; i--)
            {
                VisibleEntry item = _orderedEntries[i];
                if (!item.Entry.Module.HasBackMask)
                    continue;

                maskOwner ??= item.Entry;
                if (BlockingFree == null && item.IsFree)
                    BlockingFree = item.Entry;
            }

            if (maskOwner == null)
            {
                if (_backMask != null)
                    _backMask.gameObject.SetActive(false);

                _onBackMaskClick = null;
                return;
            }

            EnsureBackMask();
            var owner = maskOwner.Module.ViewTransform;
            var maskRect = _backMask.rectTransform;
            PlaceMaskBehind(maskRect, owner);
            maskRect.StretchFullScreen();

            _backMask.gameObject.layer = owner.gameObject.layer;
            _backMask.color = BackMaskColor;
            _onBackMaskClick = maskOwner.Module.BackMaskClick;
            _backMask.gameObject.SetActive(true);
        }

        private void EnsureBackMask()
        {
            if (_backMask != null)
                return;

            var maskObject = new GameObject("BackMask", typeof(RectTransform), typeof(Image), typeof(Button));
            _backMask = maskObject.GetComponent<Image>();

            var button = maskObject.GetComponent<Button>();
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
            var leftView = left.Module.ViewTransform;
            var rightView = right.Module.ViewTransform;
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

        private readonly struct VisibleEntry
        {
            public UINavigationEntry Entry { get; }
            public bool IsFree { get; }

            public VisibleEntry(UINavigationEntry entry, bool isFree)
            {
                Entry = entry;
                IsFree = isFree;
            }
        }
    }
}
