using UnityEngine;

namespace UIComponents.UIAnim
{
    [AddComponentMenu("UIComponents.UIAnim/UIAnimatorMaterialSetFloat")]
    public class UIAnimatorMaterialSetFloat : UIAnimatorMaterialBase
    {
        public float InitValue;
        public float TargetValue;

        protected UIAnimatorMaterialSetFloat() : base(1)
        {

        }

        protected override void MaterialInterpolate(params float[] args)
        {
            if (flag != null && flag.instanceMaterial != null)
            {
                float arg = args[0];
                float value = InitValue + (TargetValue - InitValue) * arg;
                flag.instanceMaterial.SetFloat(PropertyName, value);
            }
        }
    }
}