using UnityEngine;

namespace UIComponents.UIAnim
{
    public class UIAnimatorRotation : UIAnimator
    {
        public UIAnimatorRotation() : base(3)
        {

        }

        public Vector3 InitialRotation_Angle, TargetRotation_Angle;

        protected override void Interpolate(params float[] args)
        {
            Vector3 r = Vector3X.LerpUnclamped(InitialRotation_Angle, TargetRotation_Angle, args);
            Target.transform.localEulerAngles = r;
        }
    }
}