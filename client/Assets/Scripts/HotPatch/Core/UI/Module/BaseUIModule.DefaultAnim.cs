using Game.Core;
using Game.Core.UI.View;
using UIComponents.UIAnim;
using UnityEngine;

namespace Game.Core.UI.Module
{
    public abstract partial class BaseUIModule<T> where T : BaseGUI, new()
    {
        private const float DefaultEnterDuration = 0.25f;
        private const float DefaultExitDuration = 0.18f;
        private const float DefaultStartScale = 0.86f;

        private UIAnimatorAlpha _defaultAlpha;
        private UIAnimatorScale _defaultScale;
        private float _defaultRestAlpha;
        private Vector3 _defaultRestScale;

        protected virtual bool UseDefaultAnim => true;

        private bool HasDefaultAnim => _defaultAlpha != null;
        private bool IsPlayingDefaultExit => HasDefaultAnim && _defaultAlpha.DisposableOnFinish == OnDefaultExitFinished;

        private void PrepareDefaultAnim(Transform root)
        {
            Transform main = rootGUI.Main;
            if (!UseDefaultAnim || main == null)
                return;

            _defaultRestAlpha = root.GetOrAddComponent<CanvasGroup>().alpha;
            _defaultRestScale = main.localScale;
            _defaultScale = main.GetOrAddComponent<UIAnimatorScale>();
            _defaultAlpha = root.GetOrAddComponent<UIAnimatorAlpha>();
            UITransitionCurves.ApplyVector(_defaultScale);
            UITransitionCurves.ApplyAlpha(_defaultAlpha);
        }

        private void PlayDefaultAnim(bool isEnter, bool isResuming = false)
        {
            float duration = isEnter ? DefaultEnterDuration : DefaultExitDuration;
            bool shouldUseCurrentPose = !isEnter || isResuming;
            float fromAlpha = shouldUseCurrentPose ? _defaultAlpha.GetComponent<CanvasGroup>().alpha : 0f;
            Vector3 collapsedScale = _defaultRestScale * DefaultStartScale;
            Vector3 fromScale = shouldUseCurrentPose
                ? _defaultScale.transform.localScale
                : collapsedScale;

            // Play 会完成仍在播放的旧动画，因此要先取消旧的退出回调。
            StopDefaultAnim();
            _defaultScale.InitialScale = fromScale;
            _defaultScale.TargetScale = isEnter ? _defaultRestScale : collapsedScale;
            _defaultScale.AnimationLength = duration;
            _defaultScale.DisposableOnFinish = null;
            _defaultScale.Play();

            _defaultAlpha.InitAlpha = fromAlpha;
            _defaultAlpha.TargetAlpha = isEnter ? _defaultRestAlpha : 0f;
            _defaultAlpha.AnimationLength = duration;
            _defaultAlpha.DisposableOnFinish = isEnter ? null : OnDefaultExitFinished;
            _defaultAlpha.Play();
        }

        private void OnDefaultExitFinished(UIAnimator _)
        {
            OnExitAnimFinished();
        }

        private void StopDefaultAnim()
        {
            if (!HasDefaultAnim)
                return;

            _defaultAlpha.DisposableOnFinish = null;
            _defaultAlpha.Stop();
            _defaultScale.Stop();
        }

        private void ResetDefaultPose()
        {
            if (!HasDefaultAnim)
                return;

            _defaultScale.transform.localScale = _defaultRestScale;
            _defaultAlpha.GetComponent<CanvasGroup>().alpha = _defaultRestAlpha;
        }
    }
}
