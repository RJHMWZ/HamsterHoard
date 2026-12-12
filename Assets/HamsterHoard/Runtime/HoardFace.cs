using UnityEngine;
using UnityEngine.UI;
using static HamsterHoard.HoardView;

namespace HamsterHoard
{
    // Expression controls live in the head's local coordinate system. Curves keep
    // the lid, mouth and whisker outlines smooth as they change shape.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class HoardFace : MaskableGraphic
    {
        static readonly Color Ink = Hex(0x421909);
        static readonly Color Blush = new Color(1, .29f, .21f, .24f);
        float open, smile, worry, focus, surprise, gaze, chew;

        internal void Pose(float eyelids, float joy, float fear, float alert, float shock, float look, float bite)
        {
            open = eyelids;
            smile = joy;
            worry = fear;
            focus = alert;
            surprise = shock;
            gaze = look;
            chew = bite;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 133 * side;
                float y = 6 + 13 * surprise;
                Oval(mesh, 194 * side, -75, 42, 20, Blush);
                for (int i = -1; i <= 1; i++)
                    Arc(mesh, new Vector2(193 * side + 16 * i, -68), new Vector2(188 * side + 16 * i, -75),
                        new Vector2(182 * side + 16 * i, -82), 4, new Color(1,.31f,.18f,.55f));

                float lid = (1 - open) * (smile * 54 - 23);
                if (open > .02f)
                {
                    float rx = 33 + 7 * surprise;
                    float ry = (47 + 12 * surprise) * open;
                    float eyeX = x + gaze * 10;
                    Oval(mesh, eyeX, y, rx, ry, Ink);
                    Oval(mesh, eyeX, y - ry * .64f, rx * .56f, ry * .24f, Hex(0x945227));
                    Oval(mesh, eyeX - 10, y + 17 * open, 11, 12 * open, Color.white);
                    Oval(mesh, eyeX + 12, y - 6 * open, 5, 5 * open, Color.white);
                }
                if (open < .92f)
                {
                    float w = 56 - 23 * open;
                    Arc(mesh, new Vector2(x-w,y-7), new Vector2(x,y-7 + 2*lid),
                        new Vector2(x+w,y-7), 10*(1-open)+2, Ink);
                }
                float brow = worry - focus;
                if (Mathf.Abs(brow) > .01f)
                {
                    Arc(mesh, new Vector2(x - side * 58, y + 65 + 22 * brow), new Vector2(x,y+75),
                        new Vector2(x + side * 43, y + 68 - 20 * brow), 9 * Mathf.Abs(brow), Ink);
                }
                for (int i = 0; i < 2; i++)
                {
                    float start = -45 - i * 23;
                    Arc(mesh, new Vector2(229 * side,start), new Vector2(281 * side,start + 23 - i * 9),
                        new Vector2(360 * side,start + 23 - i * 23 + chew*8), 3.8f, Ink);
                }
            }

            float jaw = smile * (1 - .89f * chew);
            float mouth = Mathf.Clamp01(jaw + .55f * worry + surprise);
            if (mouth > .05f)
            {
                float rx = Mathf.Lerp(54,32,Mathf.Max(surprise,worry));
                float ry = 51 * mouth;
                float cy = -69 - ry * .81f;
                Oval(mesh,0,cy,rx,ry+4,Ink);
                Oval(mesh,0,cy,rx-5,ry,Hex(0x872C21));
                Oval(mesh,0,cy-ry*.50f,(rx-6)*.74f,ry*.47f,Hex(0xFF8674));
                if (jaw > .4f) Oval(mesh,0,cy+ry*.72f,13,ry*.22f,Hex(0xFFF3DA));
            }
            for (int side = -1; side <= 1; side += 2)
                Arc(mesh, new Vector2(0,-55), new Vector2(28*side,-87),
                    new Vector2(65*side,-54 - worry*21), 4.8f, Ink);
            Arc(mesh, new Vector2(0,-29), new Vector2(0,-45), new Vector2(0,-57), 3.7f, Ink);
            Oval(mesh,0,-29,24,14,Ink);
            Oval(mesh,0,-27,21,11,Hex(0xF16D55));
            Oval(mesh,-6,-23,7,3,Hex(0xFFE8D7));
        }

        static void Oval(VertexHelper mesh, float x, float y, float rx, float ry, Color color)
        {
            const int count = 32;
            int first = mesh.currentVertCount;
            mesh.AddVert(new Vector2(x,y),color,Vector2.zero);
            for (int i = 0; i < count; i++)
            {
                float a = (Mathf.PI * 2 / count) * i;
                mesh.AddVert(new Vector2(x + Mathf.Cos(a)*rx,y + Mathf.Sin(a)*ry),color,Vector2.zero);
                mesh.AddTriangle(first,first + 1 + (i+1)%count, first + 1+i);
            }
        }

        static void Arc(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, float radius, Color color)
        {
            const int steps = 20;
            int first = mesh.currentVertCount;
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i/steps;
                Vector2 u = Vector2.Lerp(a,b,t), v = Vector2.Lerp(b,c,t);
                Vector2 center = Vector2.Lerp(u,v,t);
                Vector2 n = Vector2.Perpendicular(v-u).normalized * (radius * Mathf.Sqrt(.04f + 4*t*(1-t)));
                mesh.AddVert(center-n,color,Vector2.zero);
                mesh.AddVert(center+n,color,Vector2.zero);
                if (i == 0) continue;
                int j = first + i*2;
                mesh.AddTriangle(j-2,j-1,j);
                mesh.AddTriangle(j,j-1,j+1);
            }
        }
    }
}
