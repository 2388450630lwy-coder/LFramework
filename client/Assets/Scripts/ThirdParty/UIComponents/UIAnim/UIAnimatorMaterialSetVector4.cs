using UnityEngine;

namespace UIComponents.UIAnim
{
    [AddComponentMenu("UIComponents.UIAnim/UIAnimatorMaterialSetVector4")]
    public class UIAnimatorMaterialSetVector4 : UIAnimatorMaterialBase
    {
        public Vector4 InitValue, TargetValue;

        public UIAnimatorMaterialSetVector4() : base(4)
        {

        }

        protected override void MaterialInterpolate(params float[] args)
        {
            if (flag != null && flag.instanceMaterial != null)
            {
                Vector4 value = Vector4X.Lerp(InitValue, TargetValue, args);
                flag.instanceMaterial.SetVector(PropertyName, value);
            }
        }
    }
}
