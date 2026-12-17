using System.Collections.Generic;
using Game.Core.UI.Module;
using Game.Core.UI.Navigation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Core
{
    internal sealed class UIDisplay
    {
        private readonly Color _backMaskColor = new(0.025f, 0.018f, 0.06f, 0.8f);

        private readonly UILayers _layers;
        private readonly List<UIEntry> _orderedEntries = new();
        private readonly HashSet<UIEntry> _visibleOverlays = new();
        private readonly Dictionary<IUIModule, (CanvasGroup Group, bool IsInteractable, bool CanBlockRaycasts)> _blocked = new();
        private Image _backMask;
        private UIEntry _maskOwner;
        public UIEntry BlockingOverlay { get; private set; }

        public UIDisplay(UILayers layers)
        {
            _layers = layers;
        }

        public IEnumerable<IUIModule> EnumerateVisibleModules()
        {
            foreach (var entry in _orderedEntries)
                yield return entry.Module;
        }

        public void Show(UIEntry entry, IUIData data)
        {
            if (_layers.TryGetLayer(entry.Registration.Layer, out RectTransform layer))
                entry.Module.SetParent(layer);

            RestoreInput(entry.Module);
            entry.Module.Show(data);
        }

        public void Suspend(UIEntry entry)
        {
            BlockInput(entry.Module);
            entry.Module.Suspend();
        }

        public void Refresh(IReadOnlyList<UIEntry> pages, IReadOnlyList<UIOverlay> overlays)
        {
            CollectAndOrderVisibleEntries(pages, overlays);
            UpdateInputBlocking();
            UpdateBackMask();
        }

        public void Clear()
        {
            _orderedEntries.Clear();
            _visibleOverlays.Clear();
            _blocked.Clear();
            _maskOwner = null;
            BlockingOverlay = null;
            _backMask = null;
        }

        // 弹窗叠加时只保存首次阻挡前的输入状态。
        public void BlockInput(IUIModule module)
        {
            if (_blocked.ContainsKey(module))
                return;

            var view = module.ViewTransform;
            var group = view.gameObject.GetOrAddComponent<CanvasGroup>();
            _blocked.Add(module, (group, group.interactable, group.blocksRaycasts));
            group.interactable = false;
            group.blocksRaycasts = false;

            var system = EventSystem.current;
            var selected = system?.currentSelectedGameObject;
            if (selected != null && selected.transform.IsChildOf(view))
                system.SetSelectedGameObject(null);
        }

        public void RestoreInput(IUIModule module)
        {
            if (!_blocked.Remove(module, out var saved) || saved.Group == null)
                return;

            saved.Group.interactable = saved.IsInteractable;
            saved.Group.blocksRaycasts = saved.CanBlockRaycasts;
        }

        private void OnMaskClicked()
        {
            if (_backMask.raycastTarget)
                _maskOwner?.Module.Hide();
        }

        private void CollectAndOrderVisibleEntries(IReadOnlyList<UIEntry> pages, IReadOnlyList<UIOverlay> overlays)
        {
            _orderedEntries.Clear();
            _visibleOverlays.Clear();
            foreach (UIEntry entry in pages)
            {
                if (entry.Module.IsShown)
                    AddVisibleEntry(entry);
            }

            foreach (var overlay in overlays)
            {
                if (!overlay.IsVisible || !overlay.Entry.Module.IsShown)
                    continue;

                _visibleOverlays.Add(overlay.Entry);
                AddVisibleEntry(overlay.Entry);
            }

            _orderedEntries.Sort(CompareRenderOrder);
        }

        private void AddVisibleEntry(UIEntry entry)
        {
            entry.Module.ViewTransform.SetAsLastSibling();
            _orderedEntries.Add(entry);
        }

        private static int CompareRenderOrder(UIEntry left, UIEntry right)
        {
            var leftView = left.Module.ViewTransform;
            var rightView = right.Module.ViewTransform;
            if (leftView.parent == rightView.parent)
                return leftView.GetSiblingIndex().CompareTo(rightView.GetSiblingIndex());

            return leftView.parent.GetSiblingIndex().CompareTo(rightView.parent.GetSiblingIndex());
        }

        private void UpdateInputBlocking()
        {
            _maskOwner = null;
            BlockingOverlay = null;
            bool isBlocked = false;
            for (int i = _orderedEntries.Count - 1; i >= 0; i--)
            {
                UIEntry entry = _orderedEntries[i];
                var module = entry.Module;
                if (isBlocked)
                    BlockInput(module);
                else
                    RestoreInput(module);

                bool hasMask = module.HasBackMask;
                if (hasMask)
                    _maskOwner ??= entry;

                if (!hasMask && entry.Registration.Layer != UILayerType.Loading)
                    continue;

                isBlocked = true;
                if (_visibleOverlays.Contains(entry))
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
            _backMask.raycastTarget = !_blocked.ContainsKey(_maskOwner.Module);
            _backMask.gameObject.SetActive(true);
        }

        private void EnsureBackMask()
        {
            if (_backMask != null)
                return;

            var maskObject = new GameObject("BackMask", typeof(RectTransform), typeof(Image), typeof(Button));
            _backMask = maskObject.GetComponent<Image>();
            _backMask.color = _backMaskColor;

            var button = maskObject.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = default;
            button.onClick.AddListener(OnMaskClicked);
        }

        private static void PlaceMaskBehind(RectTransform maskRect, Transform owner)
        {
            maskRect.SetParent(owner.parent, false);
            int ownerIndex = owner.GetSiblingIndex();
            // 遮罩原先在目标前面时，移走后目标索引减一。
            int targetIndex = maskRect.GetSiblingIndex() < ownerIndex ? ownerIndex - 1 : ownerIndex;
            maskRect.SetSiblingIndex(targetIndex);
        }
    }
}
