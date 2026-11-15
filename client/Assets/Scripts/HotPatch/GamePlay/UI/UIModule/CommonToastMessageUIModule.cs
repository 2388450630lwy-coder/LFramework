using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.UI.Module;
using TMPro;
using UIComponents.UIAnim;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.GamePlay.UI
{
    public sealed class CommonToastMessageUIModule : BaseUIModule<CommonToastMessageGUI>
    {
        private const int MaxVisibleItems = 3;
        private const float DisplayOffsetY = 600f;
        private const float MoveDistance = 80f;
        private const float EnterDuration = 0.25f;
        private const float ExitDuration = 0.2f;
        private const float ItemSpacing = 30f;
        private const float AdditionalLineDuration = 0.75f;
        private const float MaxAutomaticDuration = 5f;

        private readonly Queue<ToastMessage> _pendingMessages = new();
        private readonly List<ToastItem> _items = new();

        private RectTransform[] _styles;
        private Stack<ToastItem>[] _pools;
        private int _flushTimerId;

        public CommonToastMessageUIModule(string moduleName) : base(moduleName)
        {
        }

        public override void InitData(object data = null)
        {
            base.InitData(data);
            if (data is not ToastMessage message)
                return;

            if (_pendingMessages.Count == MaxVisibleItems)
                _pendingMessages.Dequeue();

            _pendingMessages.Enqueue(message);
        }

        protected override void OnInit()
        {
            _styles = new[]
            {
                rootGUI.RectTransformInfo, rootGUI.RectTransformWarning,
                rootGUI.RectTransformError, rootGUI.RectTransformFatalError,
            };
            _pools = new Stack<ToastItem>[_styles.Length];
            for (int index = 0; index < _styles.Length; index++)
            {
                _styles[index].gameObject.SetActive(false);
                _pools[index] = new Stack<ToastItem>();
            }
        }

        protected override void OnShow()
        {
            ScheduleFlush();
        }

        protected override void OnReShow()
        {
            ScheduleFlush();
            base.OnReShow();
        }

        protected override void OnHide()
        {
            ClearMessages();
        }

        protected override void OnDispose()
        {
            ClearMessages();
            foreach (Stack<ToastItem> pool in _pools)
                pool.Clear();
        }

        private void ScheduleFlush()
        {
            if (_flushTimerId == 0)
                _flushTimerId = TimerManager.Instance.AddFrameDelay(1, FlushMessages, this);
        }

        private void FlushMessages()
        {
            _flushTimerId = 0;
            while (_items.Count + _pendingMessages.Count > MaxVisibleItems)
            {
                ToastItem item = _items[0];
                _items.RemoveAt(0);
                RecycleItem(item);
            }

            while (_pendingMessages.Count > 0)
                ShowMessage(_pendingMessages.Dequeue());

            if (_items.Count == 0)
                Hide();
            else
                RepositionItems();
        }

        private void ShowMessage(ToastMessage message)
        {
            int styleIndex = (int)message.Type;
            ToastItem item = _pools[styleIndex].Count > 0 ? _pools[styleIndex].Pop() : CreateItem(message.Type);
            item.Label.SetText(message.Message);
            item.Root.gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(item.Content);
            item.Label.ForceMeshUpdate();
            item.Height = item.Content.rect.height;
            item.Root.sizeDelta = item.Content.rect.size;
            item.Duration = message.Duration ?? Mathf.Min(ToastHelper.DefaultDuration
                + (item.Label.textInfo.lineCount - 1) * AdditionalLineDuration, MaxAutomaticDuration);
            item.IsNew = true;
            _items.Add(item);
        }

        private ToastItem CreateItem(ToastType type)
        {
            RectTransform template = _styles[(int)type];
            var itemRoot = new GameObject("ToastItem", typeof(RectTransform));
            itemRoot.layer = template.gameObject.layer;
            RectTransform root = (RectTransform)itemRoot.transform;
            root.SetParent(template.parent, false);
            itemRoot.SetActive(false);

            RectTransform content = Object.Instantiate(template, root, false);
            content.anchoredPosition = Vector2.zero;
            content.gameObject.SetActive(true);
            var item = new ToastItem
            {
                Type = type,
                Root = root,
                Content = content,
                Label = content.GetComponentInChildren<TMP_Text>(true),
                Movement = content.GetOrAddComponent<UIAnimatorMovement>(),
                Fade = content.GetOrAddComponent<UIAnimatorAlpha>(),
                CanvasGroup = content.GetOrAddComponent<CanvasGroup>(),
                LayoutMovement = root.GetOrAddComponent<UIAnimatorMovement>(),
            };
            item.CanvasGroup.interactable = false;
            item.CanvasGroup.blocksRaycasts = false;
            item.Movement.UseTimeScale = false;
            item.Fade.UseTimeScale = false;
            item.LayoutMovement.UseTimeScale = false;
            item.LayoutMovement.AnimationLength = EnterDuration;
            item.LayoutMovement.EaseTypes[0] = EaseManager.EaseType.OutCubic;
            item.OnEnterFinished = _ =>
                TimerManager.Instance.AddDelay(item.Duration, item.OnDwellFinished, item, useUnscaledTime: true);
            item.OnDwellFinished = () => PlayExit(item);
            item.OnExitFinished = _ => RemoveItem(item);
            return item;
        }

        private static void PlayEnter(ToastItem item)
        {
            item.Movement.InitialPosition = Vector3.down * MoveDistance;
            item.Movement.TargetPosition = Vector3.zero;
            item.Movement.AnimationLength = EnterDuration;
            item.Movement.EaseTypes[0] = EaseManager.EaseType.OutCubic;
            item.Fade.InitAlpha = 0f;
            item.Fade.TargetAlpha = 1f;
            item.Fade.AnimationLength = EnterDuration;
            item.Fade.EaseTypes[0] = EaseManager.EaseType.OutCubic;
            item.Fade.DisposableOnFinish = item.OnEnterFinished;
            item.Movement.Play();
            item.Fade.Play();
        }

        private void PlayExit(ToastItem item)
        {
            item.Movement.InitialPosition = Vector3.zero;
            item.Movement.TargetPosition = Vector3.up * MoveDistance;
            item.Movement.AnimationLength = ExitDuration;
            item.Movement.EaseTypes[0] = EaseManager.EaseType.InCubic;
            item.Fade.InitAlpha = 1f;
            item.Fade.TargetAlpha = 0f;
            item.Fade.AnimationLength = ExitDuration;
            item.Fade.EaseTypes[0] = EaseManager.EaseType.InCubic;
            item.Fade.DisposableOnFinish = item.OnExitFinished;
            item.Movement.Play();
            item.Fade.Play();
        }

        private void RemoveItem(ToastItem item)
        {
            _items.Remove(item);
            RecycleItem(item);
            ScheduleFlush();
        }

        private void RepositionItems()
        {
            float positionY = DisplayOffsetY;
            for (int index = 0; index < _items.Count; index++)
            {
                ToastItem item = _items[index];
                if (index > 0)
                    positionY -= (_items[index - 1].Height + item.Height) * 0.5f + ItemSpacing;

                Vector3 targetPosition = Vector3.up * positionY;
                if (item.IsNew)
                {
                    item.Root.anchoredPosition = Vector2.up * positionY;
                    item.LayoutMovement.TargetPosition = targetPosition;
                    item.IsNew = false;
                    PlayEnter(item);
                }
                else if (item.LayoutMovement.TargetPosition != targetPosition)
                {
                    item.LayoutMovement.Stop();
                    item.LayoutMovement.InitialPosition = item.Root.localPosition;
                    item.LayoutMovement.TargetPosition = targetPosition;
                    item.LayoutMovement.Play();
                }
            }
        }

        private void ClearMessages()
        {
            TimerManager.Instance?.RemoveByOwner(this);
            _flushTimerId = 0;
            foreach (ToastItem item in _items)
                RecycleItem(item);

            _items.Clear();
            _pendingMessages.Clear();
        }

        private void RecycleItem(ToastItem item)
        {
            TimerManager.Instance?.RemoveByOwner(item);
            item.Movement.DisposableOnFinish = null;
            item.Fade.DisposableOnFinish = null;
            item.Movement.Stop();
            item.Fade.Stop();
            item.LayoutMovement.Stop();
            item.CanvasGroup.alpha = 1f;
            item.Content.anchoredPosition = Vector2.zero;
            item.Root.gameObject.SetActive(false);
            _pools[(int)item.Type].Push(item);
        }

        private sealed class ToastItem
        {
            public ToastType Type;
            public RectTransform Root;
            public RectTransform Content;
            public TMP_Text Label;
            public UIAnimatorMovement Movement;
            public UIAnimatorAlpha Fade;
            public CanvasGroup CanvasGroup;
            public UIAnimatorMovement LayoutMovement;
            public Action<UIAnimator> OnEnterFinished;
            public Action OnDwellFinished;
            public Action<UIAnimator> OnExitFinished;
            public float Height;
            public float Duration;
            public bool IsNew;
        }
    }
}
