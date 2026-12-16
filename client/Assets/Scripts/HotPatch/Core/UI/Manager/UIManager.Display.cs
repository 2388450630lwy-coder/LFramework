using System.Collections.Generic;
using Game.Core.UI.Navigation;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Core
{
    public sealed partial class UIManager
    {
        private static readonly Color BackMaskColor = new(0.025f, 0.018f, 0.06f, 0.8f);
        private readonly List<UINavigationEntry> _orderedEntries = new();
        private Image _backMask;
        private UINavigationEntry _maskOwner;
        private UINavigationEntry BlockingOverlay { get; set; }

        // 栈内页面和 Free 浮层按实际显示顺序共同决定谁能接收输入、遮罩放在哪一层。
        private void RefreshDisplayState()
        {
            CollectAndOrderVisibleEntries();
            UpdateInputBlocking();
            UpdateBackMask();
        }

        private void ReleaseDisplayState()
        {
            _orderedEntries.Clear();
            _maskOwner = null;
            BlockingOverlay = null;
            _backMask = null;
        }

        private void CollectAndOrderVisibleEntries()
        {
            _orderedEntries.Clear();
            foreach (UINavigationEntry entry in _navigationEntries)
            {
                if (entry.Module.IsShown)
                    AddVisibleEntry(entry);
            }

            foreach (FreeEntry overlay in _freeEntries)
            {
                if (overlay.IsVisible && overlay.Module.IsShown)
                    AddVisibleEntry(overlay);
            }

            _orderedEntries.Sort(CompareRenderOrder);
        }

        private void AddVisibleEntry(UINavigationEntry entry)
        {
            entry.Module.ViewTransform.SetAsLastSibling();
            _orderedEntries.Add(entry);
        }

        private void UpdateInputBlocking()
        {
            _maskOwner = null;
            BlockingOverlay = null;
            bool isBlocked = false;
            for (int i = _orderedEntries.Count - 1; i >= 0; i--)
            {
                UINavigationEntry entry = _orderedEntries[i];
                var module = entry.Module;
                module.SetInputBlocked(isBlocked);
                if (module.HasBackMask)
                    _maskOwner ??= entry;

                if (!module.BlocksInputBelow)
                    continue;

                isBlocked = true;
                if (entry is FreeEntry)
                    BlockingOverlay ??= entry;
            }
        }

        private void UpdateBackMask()
        {
            if (_maskOwner == null)
            {
                if (_backMask != null)
                    _backMask.gameObject.SetActive(false);

                return;
            }

            EnsureBackMask();
            var owner = _maskOwner.Module.ViewTransform;
            var maskRect = _backMask.rectTransform;
            PlaceMaskBehind(maskRect, owner);
            maskRect.StretchFullScreen();

            _backMask.gameObject.layer = owner.gameObject.layer;
            _backMask.raycastTarget = !_maskOwner.Module.IsInputBlocked && _maskOwner.Module.BlocksInputBelow;
            _backMask.gameObject.SetActive(true);
        }

        private void EnsureBackMask()
        {
            if (_backMask != null)
                return;

            var maskObject = new GameObject("BackMask", typeof(RectTransform), typeof(Image), typeof(Button));
            _backMask = maskObject.GetComponent<Image>();
            _backMask.color = BackMaskColor;

            var button = maskObject.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = default;
            button.onClick.AddListener(OnBackMaskClicked);
        }

        private void OnBackMaskClicked()
        {
            _maskOwner?.Module.BackMaskClick?.Invoke();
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
    }
}
