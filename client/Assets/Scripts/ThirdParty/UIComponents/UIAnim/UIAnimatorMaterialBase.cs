using UnityEngine;
using UnityEngine.UI;

namespace UIComponents.UIAnim
{
    public abstract class UIAnimatorMaterialBase : UIAnimator
    {
        public string PropertyName = string.Empty;

        // 记录选中的材质属性展示名，实际设置仍用 PropertyName
        public string PropertyDisplayName = string.Empty;
        public UIAnimatorMaterialFlag flag;

        private bool bInstanced = false;
        private Material instanceMat;

        public UIAnimatorMaterialBase(int curve) : base(curve)
        {

        }

        public override void ResetToInitialState()
        {
            if (!Application.isPlaying)
                return;

            if (!bInstanced && !string.IsNullOrEmpty(PropertyName))
            {
                // Instance the material for animation
                Graphic graphic = Target.GetComponent<Graphic>();
                if (flag == null && graphic != null && graphic.material != null)
                {
                    flag = Target.GetAndAddComponent<UIAnimatorMaterialFlag>();
                    EntityId gameObjectId = flag.gameObject.GetEntityId();
                    if (flag.instanceMaterial != null && flag.instanceId != gameObjectId)
                    {
                        flag.instanceMaterial = null;
                        flag.instanceId = default;
                    }

                    if (flag.instanceMaterial == null)
                    {
                        flag.instanceMaterial = instanceMat = Material.Instantiate<Material>(graphic.material);
                        flag.instanceId = gameObjectId;
                        flag.origionMaterial = graphic.material;
                        flag.graphic = graphic;
                        graphic.material = flag.instanceMaterial;
                    }
                }
                bInstanced = true;
            }

            base.ResetToInitialState();
        }

        private void OnDestroy()
        {
            if (instanceMat != null)
            {
                Object.DestroyImmediate(instanceMat);
                instanceMat = null;
            }
        }

        protected override void Interpolate(params float[] args)
        {
            MaterialInterpolate(args);
        }

        protected abstract void MaterialInterpolate(params float[] args);
    }
}