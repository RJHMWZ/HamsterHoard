using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace HamsterHoard
{
    public sealed class HoardGiftBoxBackdrop : Image
    {
        // Front lip and rear lid attachment, measured from the bottom of GiftBoxBackdrop.png.
        const float FrontFoldUv = .158f;
        internal const float BackHingeUv = .861f;

        public RectTransform FrontTab;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!sprite) return;

            Rect area = GetPixelAdjustedRect();
            float fold = FrontFold(area);
            Vector4 uv = DataUtility.GetOuterUV(sprite);
            float foldUv = Mathf.Lerp(uv.y, uv.w, FrontFoldUv);
            AddQuad(mesh, Rect.MinMaxRect(area.xMin, area.yMin, area.xMax, fold),
                new Vector4(uv.x, uv.y, uv.z, foldUv), color);
            AddQuad(mesh, Rect.MinMaxRect(area.xMin, fold, area.xMax, area.yMax),
                new Vector4(uv.x, foldUv, uv.z, uv.w), color);
        }

        internal float FrontFold(Rect area)
        {
            if (!FrontTab) return area.yMin + area.height * FrontFoldUv;
            Vector3 tabTop = FrontTab.TransformPoint(Vector3.up * (FrontTab.rect.height * .45f));
            return Mathf.Clamp(rectTransform.InverseTransformPoint(tabTop).y, area.yMin, area.yMax);
        }

        internal static float BackHinge(Rect area, float frontFold) =>
            Mathf.Lerp(frontFold, area.yMax, Mathf.InverseLerp(FrontFoldUv, 1f, BackHingeUv));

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
