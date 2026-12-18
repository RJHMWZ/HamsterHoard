using UnityEngine;
using UnityEngine.UI;

namespace HamsterHoard
{
    public sealed class HoardGiftBoxTray : Image
    {
        int incoming;

        internal void ShowLanes(int mask)
        {
            if (incoming == mask) return;
            incoming = mask;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!sprite) return;

            Rect area = GetPixelAdjustedRect();
            Vector4 uv = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
            float scaleX = area.width / HoardView.BoardWidth;
            float scaleY = area.height / HoardView.BoardHeight;
            Rect first = HoardView.CellRect(new Cell(0, 0));
            Rect last = HoardView.CellRect(Cell.FromIndex(HoardBoard.Count - 1));
            var insert = Rect.MinMaxRect(area.xMin + first.xMin * scaleX, area.yMax - last.yMax * scaleY,
                area.xMin + last.xMax * scaleX, area.yMax - first.yMin * scaleY);
            float u = (uv.x + uv.z) * .5f, v = (uv.y + uv.w) * .5f;
            HoardGiftBoxBackdrop.AddQuad(mesh, insert, new Vector4(u, v, u, v), new Color32(67, 116, 144, 255));

            for (int i = 0; i < HoardBoard.Count; i++)
            {
                // Use the same bounds as the pointer and terrain markers.
                Rect cell = HoardView.CellRect(Cell.FromIndex(i));
                var bounds = new Rect(area.xMin + cell.xMin * scaleX, area.yMax - cell.yMax * scaleY,
                    cell.width * scaleX, cell.height * scaleY);
                bool even = (i / HoardBoard.Cols + i % HoardBoard.Cols) % 2 == 0;
                var paint = even ? color : color * new Color(.80f, .90f, .94f);
                if (incoming != 0)
                {
                    bool threatened = (incoming & (1 << (i % HoardBoard.Cols))) != 0;
                    paint = threatened ? new Color(1f, 1f, .94f, .90f) : new Color(.63f, .78f, .87f, .59f);
                }
                HoardGiftBoxBackdrop.AddQuad(mesh, bounds, uv, paint);
            }
        }
    }
}
