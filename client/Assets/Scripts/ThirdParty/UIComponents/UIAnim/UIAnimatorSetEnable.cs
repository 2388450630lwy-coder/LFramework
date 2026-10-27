using UnityEngine;

namespace UIComponents.UIAnim
{
    [AddComponentMenu("UIComponents.UIAnim/UIAnimatorSetEnable")]
    public class UIAnimatorSetEnable : UIAnimator
    {
        public UIAnimatorSetEnable() : base(1)
        {

        }

        public float initEnable, targetEnable;

        protected override void Interpolate(params float[] args)
        {
            if (Target != null)
            {
                try
                {
                    float val = Mathf.Lerp(initEnable, targetEnable, args[0]);
                    bool bEnable = val >= 0.99f;
                    Target.SetActive(bEnable);
                }
                catch (System.Exception e)
                {
                    State = EState.STOP;
                    Debug.LogError("UIAnimatorSetEnable error:" + e.ToString());
                }
            }
        }
    }
}