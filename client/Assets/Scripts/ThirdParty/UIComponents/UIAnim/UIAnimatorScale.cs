using UnityEngine;

namespace UIComponents.UIAnim
{
    [AddComponentMenu("UIComponents.UIAnim/UIAnimatorScale")]
    public class UIAnimatorScale : UIAnimator
    {
        public UIAnimatorScale() : base(3)
        {

        }

        public Vector3 InitialScale = Vector3.one;
        public Vector3 TargetScale = Vector3.one;

        protected override void Interpolate(params float[] args)
        {
            Vector3 s = Vector3X.LerpUnclamped(InitialScale, TargetScale, args);
            Target.transform.localScale = s;
        }
    }
}