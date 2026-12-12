using UnityEngine;
using UnityEngine.UI;

namespace HamsterHoard
{
    // Five linked joints along the upper seam. Each vertical strip of cloth
    // is skinned to its two neighbours, with the knot pinned to the chest.
    internal sealed class HoardCape : RawImage
    {
        const int Bones = 5, Segments = 24;
        readonly RectTransform[] joints = new RectTransform[Bones];
        readonly Matrix4x4[] skin = new Matrix4x4[Bones];
        float stride;

        internal void Bind()
        {
            var bounds = rectTransform.rect;
            stride = bounds.width / (Bones - 1);
            for (int i = 0; i < Bones; i++)
            {
                var parent = i == 0 ? rectTransform : joints[i-1];
                joints[i] = HoardRig.Bone(parent, "Cape " + i, i == 0 ? bounds.xMax : -stride, i == 0 ? bounds.yMax - 53 : 0);
            }
        }

        internal void Animate(float phase, float tilt)
        {
            Matrix4x4 world = Matrix4x4.identity;
            for (int i = 0; i < Bones; i++)
            {
                var joint = joints[i];
                float angle = (i == 0 ? 3.5f + tilt : 0) + 4.2f * Mathf.Sin(phase - i * 1.3f);
                joint.localRotation = Quaternion.AngleAxis(angle, Vector3.forward);
                world *= Matrix4x4.TRS(joint.localPosition,joint.localRotation,Vector3.one);
                Vector3 rest = joints[0].localPosition + Vector3.left * (i * stride);
                skin[i] = world * Matrix4x4.Translate(-rest);
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            for (int i = 0; i <= Segments; i++)
            {
                for (int row = 0; row < 2; row++)
                {
                    // Exclude the chest at the top left without clipping the pointed hem.
                    float t = i / (float)Segments * (row == 1 ? 568f/596 : 602f/596);
                    float bone = Mathf.Min(1,t)*(Bones-1);
                    int a = Mathf.Min((int)bone,Bones-2);
                    var p = new Vector3(r.xMax-r.width*t, r.yMin+row*r.height,0);
                    var q = Vector3.Lerp(skin[a].MultiplyPoint3x4(p), skin[a+1].MultiplyPoint3x4(p), bone-a);
                    vh.AddVert(q,color,new Vector2(uvRect.xMax-uvRect.width*t, uvRect.yMin+uvRect.height*row));
                }
                if (i == 0) continue;
                int j = 2*i;
                vh.AddTriangle(j,j+1,j-2);
                vh.AddTriangle(j-2,j+1,j-1);
            }
        }
    }
}
