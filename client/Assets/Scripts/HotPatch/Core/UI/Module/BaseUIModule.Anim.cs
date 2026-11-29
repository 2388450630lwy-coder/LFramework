using Game.Core.UI.View;
using UIComponents.UIAnim;
using UnityEngine;

namespace Game.Core.UI.Module
{
    public abstract partial class BaseUIModule<T> where T : BaseGUI, new()
    {
        private UIAnimationCommonTrigger[] _animationTriggers;
        private int _exitAnimCount;
        private bool _isPlayingExitAnim;

        private void CacheAnimationTriggers(Transform root)
        {
            _animationTriggers = root != null ? root.GetComponentsInChildren<UIAnimationCommonTrigger>() : null;
        }

        private bool TryPlayExitAnim()
        {
            _isPlayingExitAnim = false;
            _exitAnimCount = 0;
            if (_animationTriggers == null)
                return false;

            foreach (UIAnimationCommonTrigger animTrigger in _animationTriggers)
            {
                if (!animTrigger.HasDisableAnim())
                    continue;

                _isPlayingExitAnim = true;
                _exitAnimCount++;
                animTrigger.PlayDisableAnims(OnExitAnimFinished);
            }

            return _isPlayingExitAnim;
        }

        private void OnExitAnimFinished()
        {
            _exitAnimCount--;
            if (_exitAnimCount <= 0)
                DeactivateView();
        }

        private void StopExitAnim()
        {
            if (!_isPlayingExitAnim || _animationTriggers == null)
                return;

            foreach (UIAnimationCommonTrigger animTrigger in _animationTriggers)
            {
                if (animTrigger.HasDisableAnim())
                    animTrigger.FinishAll(CommonTriggerType.OnDisable);
            }

            _exitAnimCount = 0;
            _isPlayingExitAnim = false;
        }

        private void PlayEnterAnim()
        {
            if (_animationTriggers == null)
                return;

            foreach (UIAnimationCommonTrigger animTrigger in _animationTriggers)
            {
                if (animTrigger.HasEnableAnim())
                    animTrigger.PlayEnableAnims();
            }
        }

        private void ResetAnimState()
        {
            _animationTriggers = null;
            _exitAnimCount = 0;
            _isPlayingExitAnim = false;
        }
    }
}
