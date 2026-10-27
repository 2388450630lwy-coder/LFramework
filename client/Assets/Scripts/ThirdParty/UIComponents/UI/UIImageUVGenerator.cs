using UnityEngine;
using UnityEngine.UI;

namespace UIComponents
{
    [ExecuteInEditMode]
    [RequireComponent(typeof(Image))]
    public class UIImageUVGenerator : BaseMeshEffect
    {
        RectTransform _rectTrans;
        readonly Vector2 _center = new Vector2(0.5f, 0.5f);

        readonly int propUVRange = Shader.PropertyToID("_ImageUVRange");

        Image _image;
        public Image img
        {
            get
            {
                if (_image == null)
                {
                    _image = GetComponent<Image>();
                }
                return _image;
            }
        }

        public bool _RemapTexAtlasUV;

        protected override void Start()
        {
            _rectTrans = GetComponent<RectTransform>();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            UIVertex vert = new UIVertex();
            var imageSize = new Vector2(_rectTrans.rect.width, _rectTrans.rect.height);
            var pivot = (_rectTrans.pivot - _center) * 2f;

            Vector4 uvRange = new Vector4(1, 0, 1, 0);

            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref vert, i);
                var localPos = vert.position;
                Vector2 oriUv = new Vector2(vert.position.x * 2 / imageSize.x, vert.position.y * 2 / imageSize.y);
                oriUv += pivot;
                oriUv = oriUv * 0.5f + new Vector2(0.5f, 0.5f);
                vert.uv1 = new Vector2(Mathf.Clamp01(oriUv.x), Mathf.Clamp01(oriUv.y));
                vh.SetUIVertex(vert, i);

                if (!_RemapTexAtlasUV)
                    continue;

                if (i != 0)
                {
                    uvRange.x = Mathf.Min(uvRange.x, vert.uv0.x);
                    uvRange.y = Mathf.Max(uvRange.y, vert.uv0.x);
                    uvRange.z = Mathf.Min(uvRange.z, vert.uv0.y);
                    uvRange.w = Mathf.Max(uvRange.w, vert.uv0.y);
                }
                else
                {
                    uvRange.x = vert.uv0.x;
                    uvRange.y = vert.uv0.x;
                    uvRange.z = vert.uv0.y;
                    uvRange.w = vert.uv0.y;
                }

            }

            if (_RemapTexAtlasUV)
                img.materialForRendering.SetVector(propUVRange, uvRange);

        }
    }
}