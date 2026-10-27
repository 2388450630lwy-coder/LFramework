using UnityEngine;
using UnityEngine.UI;

namespace Game.GamePlay.UI.Component
{
    /// <summary>
    /// 不渲染任何内容，但可以接收射线检测的 UI 组件。
    /// 用于需要透明点击区域的场景。
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class NoDrawingRaycast : Graphic
    {
        public override void SetMaterialDirty() { }
        public override void SetVerticesDirty() { }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
        }
    }
}
