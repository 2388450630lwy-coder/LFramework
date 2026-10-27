using UnityEngine;

namespace UIComponents.UIAnim
{
    [AddComponentMenu("UIComponents.UIAnim/UIAnimatorMovement")]
    public class UIAnimatorMovement : UIAnimator
    {
        public UIAnimatorMovement() : base(3)
        {

        }

        public Vector3 InitialPosition, TargetPosition;
        public bool UseWorldSpacePosition = false;
        public bool IncludeZ = false;

        protected override void Interpolate(params float[] args)
        {
            Vector3 pos = Vector3X.LerpUnclamped(InitialPosition, TargetPosition, args);

            if (UseWorldSpacePosition)
                Target.transform.SetPosition(pos, IncludeZ);
            else
                Target.transform.SetLocalPosition(pos, IncludeZ);
        }
    }
}
