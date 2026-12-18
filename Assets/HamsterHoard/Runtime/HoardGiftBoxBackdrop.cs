using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace HamsterHoard
{
    public sealed class HoardGiftBoxBackdrop : Image
    {
        // Keep the horizon behind the harbor even on tall phones.
        public RectTransform FrontTab;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!sprite) return;
            Rect area = GetPixelAdjustedRect();
            Vector4 uv = DataUtility.GetOuterUV(sprite);
            float horizon = area.yMax - area.height * .23f;
            if (FrontTab)
            {
                float dock = rectTransform.InverseTransformPoint(FrontTab.position).y;
                horizon = Mathf.Clamp(dock, area.yMin, area.yMax);
            }
            float seam = Mathf.Lerp(uv.y, uv.w, .77f);
            AddQuad(mesh, Rect.MinMaxRect(area.xMin, area.yMin, area.xMax, horizon),
                new Vector4(uv.x, uv.y, uv.z, seam), color);
            AddQuad(mesh, Rect.MinMaxRect(area.xMin, horizon, area.xMax, area.yMax),
                new Vector4(uv.x, seam, uv.z, uv.w), color);
        }

        internal static void AddQuad(VertexHelper mesh, Rect area, Vector4 uv, Color32 tint)
        {
            int index = mesh.currentVertCount;
            mesh.AddVert(new Vector3(area.xMin, area.yMin), tint, new Vector2(uv.x, uv.y));
            mesh.AddVert(new Vector3(area.xMin, area.yMax), tint, new Vector2(uv.x, uv.w));
            mesh.AddVert(new Vector3(area.xMax, area.yMax), tint, new Vector2(uv.z, uv.w));
            mesh.AddVert(new Vector3(area.xMax, area.yMin), tint, new Vector2(uv.z, uv.y));
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index + 2, index + 3, index);
        }
    }
}
