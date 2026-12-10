using System;
using Game.Core.UI.View;
using UIComponents.UIAnim;
using UnityEngine;

namespace Game.Core.UI.Module
{
    public abstract partial class BaseUIModule<T> where T : BaseGUI, new()
    {
        private UIAnimationCommonTrigger[] _animationTriggers = Array.Empty<UIAnimationCommonTrigger>();
        private int _pendingExitAnimCount;

        public bool IsPlayingExitAnim => _pendingExitAnimCount > 0;

        private void CacheAnimationTriggers(Transform root)
        {
            Transform main = _rootGUI.Main;
            // 子控件会自行播放 OnEnable 动画，面板动效只由根节点或 Main 上的触发器接管。
            _animationTriggers = Array.FindAll(root.GetComponentsInChildren<UIAnimationCommonTrigger>(true),
                trigger => trigger.transform == root || trigger.transform == main);
        }

        private bool TryPlayExitAnim()
        {
            foreach (UIAnimationCommonTrigger animTrigger in _animationTriggers)
            {
                if (!animTrigger.HasDisableAnim())
                    continue;

                _pendingExitAnimCount++;
                animTrigger.PlayDisableAnims(OnExitAnimFinished);
            }

            return IsPlayingExitAnim;
        }

        private void OnExitAnimFinished()
        {
            if (!IsPlayingExitAnim)
                return;

            _pendingExitAnimCount--;
            if (!IsPlayingExitAnim)
                DeactivateView();
        }

        private void StopExitAnim()
        {
            _pendingExitAnimCount = 0;
            foreach (UIAnimationCommonTrigger animTrigger in _animationTriggers)
            {
                if (animTrigger.HasDisableAnim())
                    animTrigger.FinishAll(CommonTriggerType.OnDisable);
            }
        }

        private void PlayEnterAnim()
        {
            foreach (UIAnimationCommonTrigger animTrigger in _animationTriggers)
            {
                if (animTrigger.HasEnableAnim())
                    animTrigger.PlayEnableAnims();
            }
        }

        private void ClearExitAnimTracking()
        {
            _pendingExitAnimCount = 0;
        }

        private void ResetAnimState()
        {
            _animationTriggers = Array.Empty<UIAnimationCommonTrigger>();
            _pendingExitAnimCount = 0;
        }
    }
}
