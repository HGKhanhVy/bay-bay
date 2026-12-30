using UnityEngine;
using UnityEngine.UI;

namespace BayBay
{
    // A clipped, tinted quad. UVs remain in panel space even when an option changes size.
    internal sealed class ArenaPlate : MaskableGraphic
    {
        public float cut;
        public Color bottom=Color.white, top=Color.white;
        public Texture art;
        public Rect uv=new(0,0,1,1);
        public override Texture mainTexture => art ? art : Texture2D.whiteTexture;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r=rectTransform.rect;
            float x=cut/r.width, y=cut/r.height;
            void Point(float a,float b)
            {
                vh.AddVert(new Vector3(r.x+a*r.width,r.y+b*r.height,0),
                    color*Color.Lerp(bottom,top,b), new Vector2(uv.x+a*uv.width,uv.y+b*uv.height));
            }
            Point(0,y);Point(0,1-y);Point(x,1);Point(1-x,1);
            Point(1,1-y);Point(1,y);Point(1-x,0);Point(x,0);
            for (int i=1;i<7;i++) vh.AddTriangle(0,i,i+1);
        }
    }
}
