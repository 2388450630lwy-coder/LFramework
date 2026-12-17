using System;
using UIComponents.UIAnim;
using UnityEngine;

namespace Game.Core.UI.Module
{
    internal sealed class UIAnimation
    {
        private readonly Action _onExitFinished;
        private UIAnimationCommonTrigger[] _animationTriggers = Array.Empty<UIAnimationCommonTrigger>();
        private int _pendingExitAnimCount;

        public bool IsPlayingExit => _pendingExitAnimCount > 0;

        public UIAnimation(Action onExitFinished)
        {
            _onExitFinished = onExitFinished;
        }

        public void Bind(Transform root, Transform main)
        {
            _animationTriggers = Array.FindAll(root.GetComponentsInChildren<UIAnimationCommonTrigger>(true),
                trigger => trigger.transform == root || trigger.transform == main);
        }

        public void PlayExit()
        {
            foreach (var animTrigger in _animationTriggers)
            {
                if (!animTrigger.HasDisableAnim())
                    continue;

                _pendingExitAnimCount++;
                animTrigger.PlayDisableAnims(OnExitAnimFinished);
            }
        }

        public void StopExit()
        {
            _pendingExitAnimCount = 0;
            foreach (var animTrigger in _animationTriggers)
            {
                if (animTrigger.HasDisableAnim())
                    animTrigger.FinishAll(CommonTriggerType.OnDisable);
            }
        }

        public void PlayEnter()
        {
            foreach (var animTrigger in _animationTriggers)
            {
                if (animTrigger.HasEnableAnim())
                    animTrigger.PlayEnableAnims();
            }
        }

        public void Clear()
        {
            _animationTriggers = Array.Empty<UIAnimationCommonTrigger>();
            _pendingExitAnimCount = 0;
        }

        private void OnExitAnimFinished()
        {
            if (!IsPlayingExit)
                return;

            _pendingExitAnimCount--;
            if (!IsPlayingExit)
                _onExitFinished();
        }
    }
}
