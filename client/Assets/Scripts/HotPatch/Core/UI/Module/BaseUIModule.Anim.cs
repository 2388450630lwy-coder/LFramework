using System;
using Game.Core.UI.View;
using UIComponents.UIAnim;
using UnityEngine;

namespace Game.Core.UI.Module
{
    public abstract partial class BaseUIModule<T> where T : BaseGUI, new()
    {
        private UIAnimationCommonTrigger[] _animationTriggers = Array.Empty<UIAnimationCommonTrigger>();
        private int _exitAnimCount;
        private CanvasGroup _disabledInteractionGroup;

        private bool IsPlayingExitAnim => _exitAnimCount > 0;
        private bool HasCustomEnterAnim => Array.Exists(_animationTriggers, trigger => trigger.HasEnableAnim());

        private void CacheAnimationTriggers(Transform root)
        {
            Transform main = rootGUI.Main;
            // 子控件会自行播放 OnEnable 动画，面板动效只由根节点或 Main 上的触发器接管。
            _animationTriggers = Array.FindAll(root.GetComponentsInChildren<UIAnimationCommonTrigger>(),
                trigger => trigger.transform == root || trigger.transform == main);
            if (!HasCustomEnterAnim || !Array.Exists(_animationTriggers, trigger => trigger.HasDisableAnim()))
                PrepareDefaultAnim(root);
        }

        private bool TryPlayExitAnim()
        {
            foreach (UIAnimationCommonTrigger animTrigger in _animationTriggers)
            {
                if (!animTrigger.HasDisableAnim())
                    continue;

                _exitAnimCount++;
                animTrigger.PlayDisableAnims(OnExitAnimFinished);
            }

            if (IsPlayingExitAnim || !HasDefaultAnim)
                return IsPlayingExitAnim;

            _exitAnimCount = 1;
            PlayDefaultAnim(isEnter: false);
            return true;
        }

        private void OnExitAnimFinished()
        {
            if (!IsPlayingExitAnim)
                return;

            _exitAnimCount--;
            if (!IsPlayingExitAnim)
                DeactivateView();
        }

        private void StopExitAnim()
        {
            _exitAnimCount = 0;
            StopDefaultAnim();
            RestoreExitInteraction();
            foreach (UIAnimationCommonTrigger animTrigger in _animationTriggers)
            {
                if (animTrigger.HasDisableAnim())
                    animTrigger.FinishAll(CommonTriggerType.OnDisable);
            }
        }

        private void DisableExitInteraction()
        {
            CanvasGroup canvasGroup = rootGUI.Transform.GetOrAddComponent<CanvasGroup>();
            if (!canvasGroup.interactable)
                return;

            _disabledInteractionGroup = canvasGroup;
            canvasGroup.interactable = false;
        }

        private void RestoreExitInteraction()
        {
            if (_disabledInteractionGroup == null)
                return;

            _disabledInteractionGroup.interactable = true;
            _disabledInteractionGroup = null;
        }

        private void PlayEnterAnim(bool isResuming)
        {
            bool hasPlayedCustomAnim = false;
            foreach (UIAnimationCommonTrigger animTrigger in _animationTriggers)
            {
                if (!animTrigger.HasEnableAnim())
                    continue;

                animTrigger.PlayEnableAnims();
                hasPlayedCustomAnim = true;
            }

            if (!hasPlayedCustomAnim && HasDefaultAnim)
                PlayDefaultAnim(isEnter: true, isResuming: isResuming);
        }

        private void ResetAnimState()
        {
            RestoreExitInteraction();
            StopDefaultAnim();
            ResetDefaultPose();
            _defaultAlpha = null;
            _defaultScale = null;
            _animationTriggers = Array.Empty<UIAnimationCommonTrigger>();
            _exitAnimCount = 0;
        }
    }
}
