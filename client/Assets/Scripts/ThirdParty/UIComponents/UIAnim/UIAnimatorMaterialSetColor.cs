using UnityEngine;

namespace UIComponents.UIAnim
{
    [AddComponentMenu("UIComponents.UIAnim/UIAnimatorMaterialSetColor")]
    public class UIAnimatorMaterialSetColor : UIAnimatorMaterialBase
    {
        public bool hdr = true;
        public Color InitColor, TargetColor;

        public UIAnimatorMaterialSetColor(): base(4)
        {

        }

        protected override void MaterialInterpolate(params float[] args)
        {
            if (flag != null && flag.instanceMaterial != null)
            {
                Color colorValue = ColorX.Lerp(InitColor, TargetColor, args);
                flag.instanceMaterial.SetColor(PropertyName, colorValue);
            }
        }
    }
}
