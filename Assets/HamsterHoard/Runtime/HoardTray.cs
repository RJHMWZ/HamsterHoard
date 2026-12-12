using UnityEngine;
using UnityEngine.UI;
using static HamsterHoard.HoardView;

namespace HamsterHoard
{
    // Static enamel tiles and moving hatches use separate meshes. Walking guests
    // only invalidate the small mesh at their entrance, never the 64 squares.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class HoardTray : MaskableGraphic
    {
        bool hatch, lit;
        float opening;
        internal bool Lit => lit;
        internal bool IsOpen => opening > .01f;

        internal static HoardTray Attach(Image mount, bool hatch)
        {
            mount.enabled = false;
            var rect = HoardRig.Bone(mount.rectTransform,hatch ? "Oak hatch" : "Enamel tiles");
            rect.sizeDelta = mount.rectTransform.rect.size;
            var graphic = rect.gameObject.AddComponent<HoardTray>();
            graphic.raycastTarget = false;
            graphic.hatch = hatch;
            return graphic;
        }

        internal void SetHatch(bool active, float progress)
        {
            if (lit == active && opening == progress) return;
            lit = active;
            opening = progress;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (hatch)
            {
                Door(mesh);
                return;
            }
            Fill(mesh,0,0,BoardWidth,BoardHeight,5,0x235044,0x2D5949);
            for (int row = 0; row < HoardBoard.Rows; row++)
            for (int col = 0; col < HoardBoard.Cols; col++)
            {
                Rect r = CellRect(new Cell(row,col));
                float x = r.center.x - BoardWidth/2, y = BoardHeight/2 - r.center.y;
                bool even = (col + row) % 2 == 0;
                Fill(mesh,x,y,r.width-2,r.height-2,8,0x477962,0x74A48B);
                Fill(mesh,x,y+1.4f,r.width-2,r.height-5,8,0x8AB39A,0xDAECD2);
                Fill(mesh,x,y+1,r.width-5,r.height-8,7,even ? 0x8CC4AB : 0x83B79F,
                    even ? 0xB8DEC5 : 0xA7D4B8);
            }
        }

        void Door(VertexHelper mesh)
        {
            // A brass rim, a dark recess, and a little paw engraved in the sliding leaf.
            Fill(mesh,0,-2,61,36,16,0x214539,0x173930);
            Fill(mesh,0,0,58,34,15,lit ? 0xB46823 : 0x654421,lit ? 0xFFDF72 : 0xB68347);
            Fill(mesh,0,0,53,29,12,0x542916,0x291717);
            float h = 24*(1-opening);
            if (h < .8f) return;
            float y = -12+h*.5f;
            Fill(mesh,0,y,48,h,10,lit ? 0xB85420 : 0x794023,lit ? 0xF8AD46 : 0xAE7142);
            if (h < 14) return;
            int ink = lit ? 0xFFECA9 : 0x613819;
            Fill(mesh,0,y-3,11,7,3.5f,ink,ink);
            for (int i = -1; i <= 1; i++)
                Fill(mesh,i*5,y+5-2*i*i,3.6f,4.5f,1.8f,ink,ink);
        }

        static void Fill(VertexHelper mesh, float x, float y, float w, float h, float radius, int low, int high)
        {
            const int steps = 4;
            const int count = 4*(steps+1);
            int first = mesh.currentVertCount;
            Color bottom = Hex(low), top = Hex(high);
            radius = Mathf.Min(radius,Mathf.Min(w,h)*.5f);
            mesh.AddVert(new Vector2(x,y),Color.Lerp(bottom,top,.5f),Vector2.zero);
            for (int i = 0; i < count; i++)
            {
                int corner = i/(steps+1);
                float angle = (corner + i%(steps+1)/(float)steps) * Mathf.PI*.5f;
                float px = (corner == 0 || corner == 3 ? 1 : -1)*(w*.5f-radius) + radius*Mathf.Cos(angle);
                float py = (corner < 2 ? 1 : -1)*(h*.5f-radius) + radius*Mathf.Sin(angle);
                mesh.AddVert(new Vector2(x+px,y+py),Color.Lerp(bottom,top,py/h+.5f),Vector2.zero);
                mesh.AddTriangle(first,first+1+(i+1)%count,first+1+i);
            }
        }
    }
}
