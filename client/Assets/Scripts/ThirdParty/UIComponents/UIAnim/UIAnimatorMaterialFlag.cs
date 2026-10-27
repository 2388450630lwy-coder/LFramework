using UnityEngine;
using UnityEngine.UI;

namespace UIComponents.UIAnim
{
    /// <summary>
    /// UI 材质动画统一标记脚本。
    /// 多个 UIAnimatorMaterial 脚本若各自实例化材质，需统一标记；否则同播会异常。
    /// </summary>
    public class UIAnimatorMaterialFlag : MonoBehaviour
    {
        [Sirenix.OdinInspector.ReadOnly]
        public Graphic graphic;
        [Sirenix.OdinInspector.ReadOnly]
        public Material origionMaterial = null;
        [Sirenix.OdinInspector.ReadOnly]
        public Material instanceMaterial = null;
        public int instanceID = -1;

        /// <summary>
        /// 静态替换：共享的材质
        /// </summary>
        /// <param name="instanceMaterial"></param>
        public void SetInstanceMaterial(Material instanceMaterial)
        {
            this.instanceMaterial = instanceMaterial;
            graphic.material = instanceMaterial;
        }

        private void OnDestroy()
        {
            if (origionMaterial != null)
            {
                //Object.DestroyImmediate(instanceMaterial);
                graphic = null;
                origionMaterial = null;
                instanceMaterial = null;
            }
        }
    }
}