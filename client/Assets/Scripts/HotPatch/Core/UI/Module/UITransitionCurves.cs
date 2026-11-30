using UIComponents.UIAnim;
using UnityEngine;

namespace Game.Core.UI.Module
{
    internal static class UITransitionCurves
    {
        private static readonly UIAnimator.CurveWrapper[] AlphaCurves = CreateCurves(1);
        private static readonly UIAnimator.CurveWrapper[] VectorCurves = CreateCurves(3);

        internal static void ApplyAlpha(UIAnimatorAlpha animator)
        {
            animator.InterpolateMode = UIAnimator.EInterpolateMode.Curve;
            animator.SetCurves(AlphaCurves);
        }

        internal static void ApplyVector(UIAnimator animator)
        {
            animator.InterpolateMode = UIAnimator.EInterpolateMode.Curve;
            animator.SetCurves(VectorCurves);
        }

        private static UIAnimator.CurveWrapper[] CreateCurves(int count)
        {
            var curves = new UIAnimator.CurveWrapper[count];
            for (int index = 0; index < count; index++)
            {
                curves[index] = new UIAnimator.CurveWrapper
                {
                    Curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f),
                };
            }

            return curves;
        }
    }
}
