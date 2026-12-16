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
            _animationTriggers = Array.FindAll(root.GetComponentsInChildren<UIAnimationCommonTrigger>(true),
                trigger => trigger.transform == root || trigger.transform == _rootGUI.Main);
        }

        private void PlayExitAnim()
        {
            foreach (var animTrigger in _animationTriggers)
            {
                if (!animTrigger.HasDisableAnim())
                    continue;

                _pendingExitAnimCount++;
                animTrigger.PlayDisableAnims(OnExitAnimFinished);
            }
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
            foreach (var animTrigger in _animationTriggers)
            {
                if (animTrigger.HasDisableAnim())
                    animTrigger.FinishAll(CommonTriggerType.OnDisable);
            }
        }

        private void PlayEnterAnim()
        {
            foreach (var animTrigger in _animationTriggers)
            {
                if (animTrigger.HasEnableAnim())
                    animTrigger.PlayEnableAnims();
            }
        }

        private void ResetAnimState()
        {
            _animationTriggers = Array.Empty<UIAnimationCommonTrigger>();
            _pendingExitAnimCount = 0;
        }
    }
}
