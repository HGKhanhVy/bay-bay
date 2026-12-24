using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BayBay
{
    /// Kéo xiên hình UI và phủ màu chuyển trái sang phải.
    public class Slant : BaseMeshEffect
    {
        public float skew = .35f;
        public Color left = Color.white, right = Color.white;
        static readonly List<UIVertex> buf = new();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            var r = graphic.rectTransform.rect; buf.Clear(); UIVertex v = default;
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                Color c = v.color; c *= Color.Lerp(left, right, Mathf.InverseLerp(r.xMin, r.xMax, v.position.x));
                v.color = c; v.position.x += (v.position.y - r.center.y) * skew;
                vh.SetUIVertex(v, i);
            }
        }
    }
}
