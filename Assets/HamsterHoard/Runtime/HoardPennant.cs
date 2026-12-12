using UnityEngine;
using UnityEngine.UI;
using static HamsterHoard.HoardView;

namespace HamsterHoard
{
    // A strip mesh lets the wave travel from a stationary pole to the free end.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class HoardPennant : MaskableGraphic
    {
        float wave;
        internal static HoardPennant Attach(RectTransform parent, float x, float y, float size)
        {
            var rect = HoardRig.Bone(parent,"Silk pennant",x,y);
            rect.sizeDelta = new Vector2(154,144);
            rect.localScale = Vector3.one * size;
            var flag = rect.gameObject.AddComponent<HoardPennant>();
            flag.raycastTarget = false;
            return flag;
        }

        internal void SetWind(float phase)
        {
            wave = phase;
            SetVerticesDirty();
        }

        static void Pair(VertexHelper mesh, float x, float y, float height, Color tint)
        {
            mesh.AddVert(new Vector2(x,y),tint,Vector2.zero);
            mesh.AddVert(new Vector2(x,y+height),tint,Vector2.zero);
        }

        static void Join(VertexHelper mesh)
        {
            int n = mesh.currentVertCount-4;
            mesh.AddTriangle(n,n+1,n+2);
            mesh.AddTriangle(n+2,n+1,n+3);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Color outline = Hex(0x663117), silk = Hex(0x197669), gold = Hex(0xFFC74C);
            Pair(mesh,-6,0,134,outline);
            Pair(mesh,6,0,134,outline);
            Join(mesh);
            Pair(mesh,-3,0,131,gold);
            Pair(mesh,2,0,131,Hex(0xE79220));
            Join(mesh);
            const int strips = 28;
            for (int layer = 0; layer < 3; layer++)
            for (int i = 0; i <= strips; i++)
            {
                float t = (float)i/strips;
                float fold = Mathf.Sin(6*t-wave);
                float sway = (9*fold + 6*Mathf.Sin(.5f*wave-4*t))*t;
                float shade = .5f+.5f*Mathf.Cos(t*6-wave);
                float x = 4 + t*(117+6*Mathf.Sin(wave)-3*layer);
                float height = 65-26*t;
                if (layer == 0) Pair(mesh,x,119+sway-height,height,outline);
                if (layer == 1) Pair(mesh,x,122+sway-height,height-6,Color.Lerp(silk,Hex(0x5DC3A3),shade));
                if (layer == 2) Pair(mesh,x,128+sway-height,4,gold);
                if (i>0) Join(mesh);
            }
        }
    }
}
