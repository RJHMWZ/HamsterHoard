using UnityEngine;
using UnityEngine.UI;

namespace HamsterHoard
{
    // The ear and cape tuck into transparent corners of two neighbouring parts.
    // Cut the corners in UV space to keep the original silhouette at every scale.
    internal sealed class HoardCutout : RawImage
    {
        internal bool TrimTop;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            void Point(float u, float v)
            {
                mesh.AddVert(new Vector2(r.xMin + u*r.width,r.yMin + v*r.height), color,
                    new Vector2(uvRect.xMin + u*uvRect.width,uvRect.yMin + v*uvRect.height));
            }
            Point(0,0);
            Point(0,1);
            Point(TrimTop ? 563f/687 : 1,1);
            Point(1,TrimTop ? 252f/501 : 181f/609);
            Point(TrimTop ? 1 : 594f/649,0);
            mesh.AddTriangle(0,1,2);
            mesh.AddTriangle(0,2,3);
            mesh.AddTriangle(0,3,4);
        }
    }
}
