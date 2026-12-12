using UnityEngine;
using UnityEngine.UI;

namespace HamsterHoard
{
    internal enum HamsterMood { Idle, Cute, Sleep, Strict, Worried, Surprised, Happy, BigHappy }

    // A cutout rig in 1254px atlas coordinates. The head pivots at the neck,
    // ears at the skull, paws at the shoulders. Both scenes use this skeleton.
    internal sealed class HoardRig
    {
        readonly Texture2D atlas;
        readonly RectTransform spine, neck, leftEar, rightEar, leftArm, rightArm, cookie;
        readonly HoardFace face;
        readonly HoardCape cape;
        readonly bool menu;
        float joy, fear, alert, shock, sleepy, lastTime, gaze, celebration;
        internal HamsterMood Mood { get; private set; }
        internal RectTransform Neck => neck;

        internal static RectTransform Bone(RectTransform parent, string name, float x = 0, float y = 0)
        {
            var bone = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            bone.SetParent(parent,false);
            bone.anchorMin = bone.anchorMax = bone.pivot = Vector2.one*.5f;
            bone.sizeDelta = Vector2.zero;
            bone.anchoredPosition = new Vector2(x,y);
            return bone;
        }

        RectTransform Part(RectTransform parent, string name, Rect region, float x, float y, float width)
        {
            var rect = Bone(parent,name,x,y);
            rect.sizeDelta = new Vector2(width,width*region.height/region.width);
            RawImage art;
            if (name == "Cape") art = rect.gameObject.AddComponent<HoardCape>();
            else if (name == "Chest" || name == "Head")
            {
                var shape = rect.gameObject.AddComponent<HoardCutout>();
                shape.TrimTop = name == "Head";
                art = shape;
            }
            else art = rect.gameObject.AddComponent<RawImage>();
            art.texture = atlas;
            art.uvRect = new Rect(region.x/1254,1-region.yMax/1254,region.width/1254,region.height/1254);
            art.raycastTarget = false;
            return rect;
        }

        internal HoardRig(RectTransform mount, bool menu)
        {
            this.menu = menu;
            atlas = Resources.Load<Texture2D>("HeroRig");
            var root = Bone(mount,"Hamster skeleton");
            if (!menu)
            {
                root.localScale = Vector3.one*.137f;
                root.anchoredPosition = Vector2.down*13;
            }
            spine = Bone(root,"Spine");
            cape = Part(spine,"Cape",new Rect(650,894,596,338),-349,72,528).GetComponent<HoardCape>();
            cape.Bind();
            Part(spine,"Chest",new Rect(16,612,649,609),0,-5,479);
            neck = Bone(spine,"Neck",0,190);
            leftEar = Bone(neck,"Ear L",-178,338);
            rightEar = Bone(neck,"Ear R",178,338);
            Part(leftEar,"Pinna L",new Rect(675,28,248,240),-44,60,211);
            Part(rightEar,"Pinna R",new Rect(972,28,251,240),44,60,211);
            Part(neck,"Head",new Rect(13,52,687,501),0,232,687);
            var features = Bone(neck,"Expression",0,232);
            features.sizeDelta = new Vector2(750,500);
            face = features.gameObject.AddComponent<HoardFace>();
            face.raycastTarget = false;
            cookie = Part(spine,"Cookie",new Rect(797,253,292,296),0,118,259);
            leftArm = Bone(spine,"Shoulder L",-201,86);
            rightArm = Bone(spine,"Shoulder R",201,86);
            Part(leftArm,"Paw L",new Rect(752,559,332,169),49,0,166);
            Part(rightArm,"Paw R",new Rect(752,730,332,161),49,0,166);
            rightArm.localScale = new Vector3(-1,1,1);
            Pose(0,HamsterMood.Idle,0);
        }

        static float Pulse(float t, float center, float halfWidth)
        {
            float v = Mathf.Clamp01(1-Mathf.Abs(t-center)/halfWidth);
            return v*v*(3-2*v);
        }

        static void Rotate(RectTransform joint, float angle) =>
            joint.localRotation = Quaternion.AngleAxis(angle,Vector3.forward);

        internal void Pose(float time, HamsterMood mood, float look)
        {
            Mood = mood;
            float dt = time-lastTime;
            lastTime = time;
            float blend = dt < 0 || time == 0 ? 1 : 1-Mathf.Exp(-dt*14);
            if (!menu)
            {
                gaze = Mathf.Lerp(gaze,look,blend);
                look = gaze;
            }
            float cycle = Mathf.Repeat(time,4);
            float phase = cycle * (Mathf.PI*.5f);
            float inhale = Mathf.Sin(phase*2);
            float twitch = Pulse(cycle,.68f,.19f)-.6f*Pulse(cycle,.93f,.15f);
            float blink = Mathf.Max(Pulse(cycle,1.42f,.095f),Pulse(cycle,3.8f,.082f));
            bool happy = mood == HamsterMood.Happy || mood == HamsterMood.BigHappy;
            celebration = Mathf.Lerp(celebration,mood == HamsterMood.BigHappy ? 1 : 0,blend);
            joy = menu ? Mathf.Clamp01(Pulse(cycle,.54f,1.14f)+Pulse(cycle,4.54f,1.14f)+
                Pulse(cycle,2.69f,.62f)) : Mathf.Lerp(joy,happy ? 1 : mood == HamsterMood.Cute ? .65f : 0,blend);
            fear = Mathf.Lerp(fear,mood == HamsterMood.Worried ? 1 : 0,blend);
            alert = Mathf.Lerp(alert,mood == HamsterMood.Strict ? 1 : 0,blend);
            shock = Mathf.Lerp(shock,mood == HamsterMood.Surprised ? 1 : 0,blend);
            sleepy = Mathf.Lerp(sleepy,mood == HamsterMood.Sleep ? 1 : 0,blend);
            float bite = menu ? Pulse(cycle,2.66f,.66f) : 0;
            float chew = bite * (.62f+.38f*Mathf.Cos((cycle-2.66f)*24));
            float cheer = menu ? 0 : (.54f*joy + .7f*celebration) * Mathf.Abs(Mathf.Sin(phase*4));
            float tremble = (fear*.8f + shock)*Mathf.Sin(time*31);
            spine.anchoredPosition = new Vector2(10*Mathf.Sin(phase)+tremble*8,
                -245+10*inhale+46*cheer+36*shock-23*sleepy);
            Rotate(spine,1.9f*Mathf.Sin(phase)+tremble*1.4f);
            neck.anchoredPosition = new Vector2(look*13,190+6*inhale-16*chew-28*sleepy+12*shock);
            Rotate(neck,4*Mathf.Sin(phase+.8f)-look*4+9*sleepy-6*alert+3*cheer);
            Rotate(leftEar,3*inhale+14*twitch+15*fear-13*shock-10*cheer);
            Rotate(rightEar,-3*inhale-11*Pulse(cycle,1.04f,.23f)-16*fear+13*shock+10*cheer);
            face.rectTransform.anchoredPosition = new Vector2(look*22,232-13*bite+5*inhale);
            float eyes = (1-blink)*(1-sleepy)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,.68f,joy)));
            face.Pose(eyes,joy,fear,alert,shock,look,chew);
            float lift = bite*89 + joy*8 + shock*15 + cheer*20;
            cookie.anchoredPosition = new Vector2(11*Mathf.Sin(phase*2),112+lift+inhale*5);
            Rotate(cookie,6*Mathf.Sin(phase*2-.55f)+bite*11);
            // The paws follow opposite points on the rim, including when the
            // biscuit comes up to the muzzle. The shoulders remain attached.
            Grip(leftArm,1);
            Grip(rightArm,-1);
            cape.Animate(phase*3,2.5f*inhale+7*cheer);
        }

        void Grip(RectTransform shoulder, int direction)
        {
            Vector2 edge = cookie.anchoredPosition + (Vector2)(cookie.localRotation * new Vector3(-104*direction,0));
            Vector2 delta = edge-shoulder.anchoredPosition;
            float stretch = Mathf.Clamp(delta.magnitude/114,.84f,1.22f);
            shoulder.localScale = new Vector3(direction*stretch,1,1);
            Rotate(shoulder,direction*Mathf.Atan2(delta.y,delta.x*direction)*Mathf.Rad2Deg);
        }
    }
}
