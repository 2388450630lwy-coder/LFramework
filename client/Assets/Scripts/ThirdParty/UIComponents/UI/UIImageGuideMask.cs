using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;

namespace UIComponents
{
    [AddComponentMenu("UIComponents/UIImageGuideMask", 10)]
    public class UIImageGuideMask : UIImage
    {
        public bool IsDebugShow = false;

        // 是否开启Mask过滤Raycast
        public bool IsOpenRaycastMask = false;
        // RaycastMaskLD和CenterOfCircle等填局部坐标
        // 圆形Mask过滤Raycast
        public List<Vector2> CenterOfCircles = new List<Vector2>();
        public List<float> Radius = new List<float>();

        // 矩形Mask过滤Raycast; 左下角点和右上角点
        public List<Vector2> RectangleLDs = new List<Vector2>();
        public List<Vector2> RectangleRUs = new List<Vector2>();


        // 是否开启脚本层Raycast过滤
        public bool IsOpenRaycastLuaMask = false;
        public delegate bool IsRaycastValid(Vector2 localPoint);
        // 在lua层动态绑定委托方法,实现一些定制的需求
        public IsRaycastValid IsRaycastValidFunc;

        /// <summary>
        /// Calculate if the ray location for this image is a valid hit location. Takes into account a Alpha test threshold.
        /// </summary>
        /// <param name="screenPoint">The screen point to check against</param>
        /// <param name="eventCamera">The camera in which to use to calculate the coordinating position</param>
        /// <returns>If the location is a valid hit or not.</returns>
        /// <remarks> Also see See:ICanvasRaycastFilter.</remarks>
        public override bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            // base.IsRaycastLocationValid支持纹理的alpha测试,alphaHitTestMinimumThreshold默认是0
            // 只有点击的像素的alpha值大于alphaHitTestMinimumThreshold才视为射线有效
            bool result = base.IsRaycastLocationValid(screenPoint, eventCamera);
            if (result == false)
                return result;
            // 计算是否需要丢弃某些区域
            if (!IsOpenRaycastMask)
                return result;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out local))
                // 不在Image区域内，直接返回；理论上不会走到这里
                return result;
            Rect rect = GetPixelAdjustedRect();
            for (int i = 0; i < RectangleLDs.Count; ++i)
            {
                if (local.x >= RectangleLDs[i].x && local.x <= RectangleRUs[i].x &&
                   local.y >= RectangleLDs[i].y && local.y <= RectangleRUs[i].y)
                    return false;
            }
            for (int i = 0; i < CenterOfCircles.Count; ++i)
            {
                if (Vector2.Distance(local, CenterOfCircles[i]) <= Radius[i])
                    return false;
            }
            //if(IsOpenRaycastCircleMask)
            //{
            //    if (!IsOpenRaycastRectMask)
            //    {
            //        rect = GetPixelAdjustedRect();
            //        local.x += rectTransform.pivot.x * rect.width;
            //        local.y += rectTransform.pivot.y * rect.height;
            //    }
            //    if (Vector2.Distance(local, CenterOfCircle) <= Radius)
            //        return false;
            //}
            if (IsRaycastValidFunc != null && (IsRaycastValidFunc(local) == false))
            {
                return false;
            }
            return result;
        }

        public void AddRectangleMask(Vector2 rectMaskLD, Vector2 rectMaskRU)
        {
            if (rectMaskLD != null && rectMaskRU != null)
            {
                //Debug.Log("!!!!!AddRectangleMask " + rectMaskLD + rectMaskRU);
                RectangleLDs.Add(rectMaskLD);
                RectangleRUs.Add(rectMaskRU);
            }
        }

        public void AddCircleMask(Vector2 center, float radius)
        {
            if (center != null)
            {
                //Debug.Log("!!!!!AddCircleMask " + center + radius);
                CenterOfCircles.Add(center);
                Radius.Add(radius);
            }
        }

        public void ClearAllMask()
        {
            RectangleLDs = new List<Vector2>();
            RectangleRUs = new List<Vector2>();
            CenterOfCircles = new List<Vector2>();
            Radius = new List<float>();
        }

        public void ShowDebug()
        {
            //GameObject button = new GameObject("Button", typeof(Button), typeof(RectTransform), typeof(Image));
            //button.transform.SetParent(RectTransform.transform);
            GameObject image = new GameObject("Image", typeof(Image), typeof(RectTransform));
            image.transform.SetParent(RectTransform.transform);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            base.OnPopulateMesh(vh);

            if (!IsDebugShow)
                return;
            vh.Clear();
            int vertCount = 0;
            for (int i = 0; i < RectangleLDs.Count; ++i)
            {
                float x1 = RectangleLDs[i].x;
                float x2 = RectangleRUs[i].x;
                float y1 = RectangleLDs[i].y;
                float y2 = RectangleRUs[i].y;

                vh.AddVert(new Vector3(x1, y1), Color.red, Vector2.zero);
                vh.AddVert(new Vector3(x1, y2), Color.red, Vector2.zero);
                vh.AddVert(new Vector3(x2, y2), Color.red, Vector2.zero);
                vh.AddVert(new Vector3(x2, y1), Color.red, Vector2.zero);
                vh.AddTriangle(vertCount, vertCount + 1, vertCount + 2);
                vh.AddTriangle(vertCount, vertCount + 3, vertCount + 2);
                vertCount += 4;
            }

            // 割圆法绘制圆
            for (int i = 0; i < CenterOfCircles.Count; ++i)
            {
                //创建圆心顶点，并给出Position，color，uv0坐标
                UIVertex centerVertex = new UIVertex()
                {
                    position = new Vector3(CenterOfCircles[i].x, CenterOfCircles[i].y),
                    color = Color.red,
                    uv0 = Vector2.zero
                };
                vh.AddVert(centerVertex);

                // 将圆绘制成的3角块数
                int segementCount = 24;
                //渲染圆所需要的顶点数
                int circleVertexCount = segementCount + 2;
                float curRadian = 0;   //记作当前弧度，并添加其余圆弧上的顶点
                                       //求每一块段区域所占圆的弧度(radian)
                float radian = 2 * Mathf.PI / segementCount;
                for (int j = 0; j < circleVertexCount - 1; ++j)
                {
                    float x = Mathf.Cos(curRadian) * Radius[i];
                    float y = Mathf.Sin(curRadian) * Radius[i];
                    UIVertex vertex = new UIVertex();
                    vertex.position = new Vector3(centerVertex.position.x + x, centerVertex.position.y + y);
                    vertex.color = Color.red;
                    vertex.uv0 = Vector2.zero;
                    vh.AddVert(vertex);
                    curRadian += radian;
                }

                for (int k = 1; k < circleVertexCount - 1; ++k)
                {
                    vh.AddTriangle(vertCount + k, vertCount, vertCount + k + 1);
                }
                vertCount += circleVertexCount;
            }

        }
    }
}



