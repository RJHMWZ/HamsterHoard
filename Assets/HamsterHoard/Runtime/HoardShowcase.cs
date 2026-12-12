using UnityEngine;
using UnityEngine.UI;

namespace HamsterHoard
{
    // Draw the bakery, character and battlements at separate depths.
    internal sealed class HoardShowcase
    {
        readonly RectTransform stage, castle, character;
        readonly HoardRig rig;
        readonly HoardPennant left, right;
        readonly HoardSunlight light;
        Vector2 pointer;
        float elapsed;

        internal HoardShowcase(RectTransform parent, HoardView view)
        {
            stage = HoardRig.Bone(parent,"Bakery stage");
            // Isolate the changing meshes from the menu's static text and buttons.
            stage.gameObject.AddComponent<Canvas>();
            var shadow = HoardRig.Bone(stage,"Contact shadow",0,-475);
            shadow.sizeDelta = new Vector2(1240,106);
            var shade = shadow.gameObject.AddComponent<Image>();
            shade.sprite = view.JumpShadow;
            shade.color = new Color(.28f,.08f,.01f,.48f);
            shade.raycastTarget = false;
            character = HoardRig.Bone(stage,"Cookie keeper");
            rig = new HoardRig(character,true);
            castle = HoardRig.Bone(stage,"Castle");
            left = HoardPennant.Attach(castle,-473,-49,.88f);
            right = HoardPennant.Attach(castle,473,-49,.88f);
            var stone = HoardRig.Bone(castle,"Waffle keep",0,-267);
            stone.sizeDelta = new Vector2(1160,464);
            var plate = stone.gameObject.AddComponent<RawImage>();
            plate.texture = Resources.Load<Texture2D>("WaffleKeep");
            plate.raycastTarget = false;
            var rays = HoardRig.Bone(castle,"Dust and window light");
            rays.sizeDelta = new Vector2(1460,1100);
            light = rays.gameObject.AddComponent<HoardSunlight>();
            light.raycastTarget = false;
        }

        internal void Layout(bool wide, float width)
        {
            float scale = wide ? Mathf.Min(1,width/1930) : .46f;
            stage.localScale = Vector3.one*scale;
            stage.anchoredPosition = wide ? new Vector2(Mathf.Min(width*.185f,430),-485+scale*485) :
                new Vector2(0,86);
        }

        internal void Tick(float delta, bool interactive)
        {
            elapsed += Mathf.Min(delta,.07f);
            Vector2 target = Vector2.zero;
            if (interactive && Input.mousePresent && Application.isFocused)
            {
                var p = Input.mousePosition;
                target = new Vector2(Mathf.Clamp(2*p.x/Screen.width-1,-1,1),
                    Mathf.Clamp(2*p.y/Screen.height-1,-1,1));
            }
            pointer = Vector2.Lerp(pointer,target,1-Mathf.Exp(-delta*4));
            Render(elapsed,pointer);
        }

        internal void Render(float time, Vector2 gaze)
        {
            float phase = time * Mathf.PI*.5f;
            character.anchoredPosition = new Vector2(gaze.x*10,5*gaze.y);
            castle.anchoredPosition = new Vector2(gaze.x*21,9*gaze.y);
            rig.Pose(time,HamsterMood.Idle,gaze.x*.84f+.16f*Mathf.Sin(phase));
            left.SetWind(4*phase);
            right.SetWind(4*phase-1.7f);
            light.Animate(phase);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class HoardSunlight : MaskableGraphic
    {
        float phase;
        internal void Animate(float angle)
        {
            phase = angle;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            for (int i = 0; i < 38; i++)
            {
                float t = Mathf.Repeat(phase/(2*Mathf.PI)+i*.381966f,1);
                float x = (i%2 == 0 ? -1 : 1)*(292 + 430*Mathf.Repeat(i*.731f,1)) + 34*Mathf.Sin(phase+i);
                float y = Mathf.Lerp(-340,570,t);
                float fade = Mathf.Sin(t*Mathf.PI);
                float size = fade*(3+2*Mathf.Sin(i+phase*3));
                Glow(mesh,x,y,size*4,size*4, new Color(1,.72f,.26f,fade*.4f));
                Glow(mesh,x,y,size,size,new Color(1,1,.8f,fade));
                if (i%3 == 0)
                {
                    Glow(mesh,x,y,2*size,size*.37f,new Color(1,1,.83f,fade));
                    Glow(mesh,x,y,size*.37f,3*size,new Color(1,1,.83f,fade));
                }
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float brightness = .32f+.21f*Mathf.Sin(phase*2+side);
                Glow(mesh,side*474,-224,70,56,new Color(1,.75f,.36f,brightness));
                Glow(mesh,side*183,-361,58,49,new Color(1,.79f,.44f,.63f-brightness));
                float sparkle = Mathf.Pow(Mathf.Max(0,Mathf.Sin(phase*2+side)),8);
                float x = side*473, y = -46;
                Glow(mesh,x,y,33,6,new Color(1,1,.92f,sparkle));
                Glow(mesh,x,y,5,40,new Color(1,1,.92f,sparkle));
            }
        }

        static void Glow(VertexHelper mesh, float x, float y, float width, float height, Color color)
        {
            const int count = 16;
            int first = mesh.currentVertCount;
            mesh.AddVert(new Vector2(x,y),color,Vector2.zero);
            color.a = 0;
            for (int i = 0; i < count; i++)
            {
                float a = i * (2*Mathf.PI/count);
                mesh.AddVert(new Vector2(x+Mathf.Cos(a)*width,y+Mathf.Sin(a)*height),color,Vector2.zero);
                mesh.AddTriangle(first,first+1+(i+1)%count,first+1+i);
            }
        }
    }
}
