using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace HamsterHoard
{
    sealed class HoardGiftBoxOpening : Image
    {
        const float ClosedHold = .28f, Duration = 2.15f;
        const int LidStrips = 16;
        HoardGiftBoxBackdrop backdrop;
        Sprite outside;
        float elapsed;
        internal bool Desktop;
        float End => Desktop ? .63f : Duration;

        internal float Progress => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Desktop ? .04f : ClosedHold, End, elapsed));

        readonly struct LidPose
        {
            public readonly float Hinge, Length, Cosine, Perspective, HalfWidth;
            public bool InsideVisible => Cosine <= 0f;

            public LidPose(float hinge, float length, float angle, float perspective, float halfWidth)
            {
                Hinge = hinge;
                Length = length;
                Cosine = Mathf.Cos(angle);
                Perspective = perspective * Mathf.Sin(angle);
                HalfWidth = halfWidth;
            }

            public float ScaleAt(float distance) => 1f / (1f - Perspective * distance);
            public float HeightAt(float distance) => Hinge - Length * distance * Cosine * ScaleAt(distance);
        }

        internal void Begin(HoardGiftBoxBackdrop box, Sprite lid)
        {
            backdrop = box;
            sprite = outside = lid;
            elapsed = 0;
            gameObject.SetActive(true);
            SetVerticesDirty();
        }

        internal void Tick(float delta)
        {
            elapsed += delta;
            if (elapsed >= End)
            {
                gameObject.SetActive(false);
                return;
            }

            sprite = Desktop ? null : Pose(GetPixelAdjustedRect()).InsideVisible ? backdrop.sprite : outside;
            SetVerticesDirty();
        }

        LidPose Pose(Rect area)
        {
            float fold = backdrop.FrontFold(area);
            float hinge = HoardGiftBoxBackdrop.BackHinge(area, fold);
            float length = hinge - fold + area.height * .032f;
            float openAngle = Mathf.Acos(-Mathf.Clamp01((area.yMax - hinge) / length));
            float progress = Progress;
            // Carry the lid past its resting angle before it settles against the backdrop.
            float arc = Mathf.Sin(Mathf.PI * progress);
            float angle = openAngle * (progress + .42f * arc);
            float fit = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.57f, 1f, progress));
            float halfWidth = area.width * Mathf.Lerp(.482f, .5f, fit);
            return new LidPose(hinge, length, angle, .15f * arc, halfWidth);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (Desktop)
            {
                DrawGradient(mesh, GetPixelAdjustedRect(), Vector4.zero,
                    new Color(.19f,.09f,.04f,1 - Progress), new Color(.31f,.13f,.06f,1 - Progress));
                return;
            }
            if (!sprite || !backdrop) return;

            Rect area = GetPixelAdjustedRect();
            if (area.width <= 0 || area.height <= 0) return;

            LidPose lid = Pose(area);
            Vector4 uv = DataUtility.GetOuterUV(sprite);

            // Cover the stationary lid until the moving inner face nearly fills its final position.
            float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.82f, 1f, Progress));
            byte screenAlpha = (byte)Mathf.Lerp(255f, 0f, blend);
            float paperU = Mathf.Lerp(uv.x, uv.z, .28f), paperV = Mathf.Lerp(uv.y, uv.w, .8f);
            var paper = new Vector4(paperU, paperV, paperU, paperV);
            var aboveHinge = Rect.MinMaxRect(area.xMin, lid.Hinge, area.xMax, area.yMax);
            DrawGradient(mesh, aboveHinge, paper, new Color32(56, 33, 46, screenAlpha),
                new Color32(95, 55, 65, screenAlpha));

            float edge = lid.HeightAt(1f);
            if (!lid.InsideVisible)
            {
                float shadowBottom = Mathf.Max(area.yMin, edge - lid.Length * .105f);
                var shadow = Rect.MinMaxRect(area.xMin, shadowBottom, area.xMax, edge);
                DrawGradient(mesh, shadow, paper, new Color32(0, 0, 0, (byte)(87f * lid.Cosine)),
                    new Color32(0, 0, 0, 0));
            }

            byte light = (byte)(255f - 260f * lid.Perspective);
            DrawLid(mesh, area.center.x, lid, uv, new Color32(light, light, light, 255));

            // Keep the cardstock edge visible while the face passes end-on.
            float thickness = area.height * .005f * Mathf.Pow(1f - Mathf.Abs(lid.Cosine), 6f) * (1f - blend);
            float halfWidth = lid.HalfWidth * lid.ScaleAt(1f);
            var rim = new Rect(area.center.x - halfWidth, edge - thickness * .5f, halfWidth * 2f, thickness);
            HoardGiftBoxBackdrop.AddQuad(mesh, rim, paper, new Color32(132, 86, 94, 255));
        }

        static void DrawLid(VertexHelper mesh, float center, LidPose lid, Vector4 uv, Color32 tint)
        {
            // Both faces use the same plane, length and hinge. The lifted edge moves closer to the camera.
            float hingeV = lid.InsideVisible ? Mathf.Lerp(uv.y, uv.w, HoardGiftBoxBackdrop.BackHingeUv) : uv.w;
            float edgeV = lid.InsideVisible ? uv.w : uv.y;
            int first = mesh.currentVertCount;
            for (int i = 0; i <= LidStrips; i++)
            {
                float t = (float)i / LidStrips;
                float half = lid.HalfWidth * lid.ScaleAt(t);
                float y = lid.HeightAt(t), v = Mathf.Lerp(hingeV, edgeV, t);
                Color32 rowTint = lid.InsideVisible ? Color32.Lerp(Color.white, tint, t) : tint;
                mesh.AddVert(new Vector3(center - half, y), rowTint, new Vector2(uv.x, v));
                mesh.AddVert(new Vector3(center + half, y), rowTint, new Vector2(uv.z, v));
            }
            for (int i = 0; i < LidStrips; i++)
            {
                int row = first + i * 2;
                int bottom = lid.InsideVisible ? row : row + 2;
                int top = lid.InsideVisible ? row + 2 : row;
                mesh.AddTriangle(bottom, top, top + 1);
                mesh.AddTriangle(top + 1, bottom + 1, bottom);
            }
        }

        static void DrawGradient(VertexHelper mesh, Rect area, Vector4 uv, Color32 top, Color32 bottom)
        {
            int first = mesh.currentVertCount;
            var origin = new Vector2(uv.x, uv.y);
            mesh.AddVert(new Vector3(area.xMin, area.yMin), bottom, origin);
            mesh.AddVert(new Vector3(area.xMin, area.yMax), top, origin);
            mesh.AddVert(new Vector3(area.xMax, area.yMax), top, origin);
            mesh.AddVert(new Vector3(area.xMax, area.yMin), bottom, origin);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first + 2, first + 3, first);
        }
    }
}
