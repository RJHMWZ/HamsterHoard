using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace HamsterHoard
{
    public sealed class HoardGiftBoxTray : Image
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!sprite) return;

            Rect area = GetPixelAdjustedRect();
            Vector4 uv = DataUtility.GetOuterUV(sprite);
            float scaleX = area.width / HoardView.BoardWidth;
            float scaleY = area.height / HoardView.BoardHeight;
            Rect first = HoardView.CellRect(new Cell(0, 0));
            Rect last = HoardView.CellRect(Cell.FromIndex(HoardBoard.Count - 1));
            var insert = Rect.MinMaxRect(area.xMin + first.xMin * scaleX, area.yMax - last.yMax * scaleY,
                area.xMin + last.xMax * scaleX, area.yMax - first.yMin * scaleY);
            // The paper liner shows through the rounded corners where four cells meet.
            float u = (uv.x + uv.z) * .5f, v = (uv.y + uv.w) * .5f;
            HoardGiftBoxBackdrop.AddQuad(mesh, insert, new Vector4(u, v, u, v), new Color32(83, 135, 110, 255));

            for (int i = 0; i < HoardBoard.Count; i++)
            {
                // Use the same bounds as the pointer and terrain markers.
                Rect cell = HoardView.CellRect(Cell.FromIndex(i));
                var bounds = new Rect(area.xMin + cell.xMin * scaleX, area.yMax - cell.yMax * scaleY,
                    cell.width * scaleX, cell.height * scaleY);
                HoardGiftBoxBackdrop.AddQuad(mesh, bounds, uv, color);
            }
        }
    }
}
