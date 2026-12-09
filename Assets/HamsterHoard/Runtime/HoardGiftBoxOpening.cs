using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace HamsterHoard
{
    sealed class HoardGiftBoxOpening : Image
    {
        const float ClosedHold = .28f, Duration = 2.15f;
        HoardGiftBoxBackdrop backdrop;
        float elapsed;

        internal float Progress => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ClosedHold, Duration, elapsed));

        internal void Begin(HoardGiftBoxBackdrop box, Sprite lid)
        {
            backdrop = box;
            sprite = lid;
            elapsed = 0;
            gameObject.SetActive(true);
            SetVerticesDirty();
        }

        internal void Tick(float delta)
        {
            elapsed += delta;
            if (elapsed >= Duration)
            {
                gameObject.SetActive(false);
                return;
            }

            // At vertical the decorated side faces away, exposing the inside artwork.
            if (Progress >= .5f && sprite != backdrop.sprite) sprite = backdrop.sprite;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!sprite || !backdrop) return;

            Rect area = GetPixelAdjustedRect();
            float frontFold = backdrop.FrontFold(area);
            float hinge = HoardGiftBoxBackdrop.BackHinge(area, frontFold);
            float opening = Progress;
            float turn = opening * Mathf.PI;
            float projection = -Mathf.Cos(turn);
            float taper = area.width * .075f * Mathf.Sin(turn);
            float inset = area.width * .018f;
            float outerDepth = hinge - frontFold + area.height * .032f;
            float innerDepth = area.yMax - hinge;
            Vector4 uv = DataUtility.GetOuterUV(sprite);
            float u = (uv.x + uv.z) * .5f, v = (uv.y + uv.w) * .5f;
            var solid = new Vector4(u, v, u, v);

            float farSide = Mathf.InverseLerp(.5f, 1f, opening);
            // Cover the stationary lid until the moving inner face nearly fills its final position.
            float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.65f, 1f, farSide));
            byte screenAlpha = (byte)Mathf.Lerp(255f, 0f, blend);
            float paperU = Mathf.Lerp(uv.x, uv.z, .28f), paperV = Mathf.Lerp(uv.y, uv.w, .8f);
            var paper = new Vector4(paperU, paperV, paperU, paperV);
            var aboveLid = Rect.MinMaxRect(area.xMin, hinge, area.xMax, area.yMax);
            DrawPanel(mesh, aboveLid, 0, 0, paper, new Color32(56, 33, 46, screenAlpha),
                new Color32(95, 55, 65, screenAlpha));

            byte light = (byte)Mathf.Lerp(255f, 202f, Mathf.Sin(turn));
            var lidColor = new Color32(light, light, light, 255);
            if (opening < .5f)
            {
                float edge = hinge + outerDepth * projection;
                float shadowBottom = Mathf.Max(area.yMin, edge - outerDepth * .105f);
                var shadow = Rect.MinMaxRect(area.xMin + inset, shadowBottom, area.xMax - inset, edge);
                DrawPanel(mesh, shadow, 0, 0, solid, new Color32(0, 0, 0, (byte)(87f * (1f - opening * 2f))),
                    new Color32(0, 0, 0, 0));

                var lid = Rect.MinMaxRect(area.xMin + inset, edge, area.xMax - inset, hinge);
                DrawPanel(mesh, lid, taper, 0, uv, lidColor, lidColor);
            }
            else
            {
                // The free edge crosses the hinge and swings away from the tray.
                float edge = hinge + innerDepth * Mathf.Max(0f, projection);
                float side = inset * (1f - farSide);
                var lid = Rect.MinMaxRect(area.xMin + side, hinge, area.xMax - side, edge);
                var innerUv = new Vector4(uv.x, Mathf.Lerp(uv.y, uv.w, HoardGiftBoxBackdrop.BackHingeUv), uv.z, uv.w);
                DrawPanel(mesh, lid, 0, taper, innerUv, lidColor, lidColor);
            }
        }

        // The back edge stays on the hinge while the front edge foreshortens.
        static void DrawPanel(VertexHelper mesh, Rect area, float bottomInset, float topInset,
            Vector4 uv, Color32 top, Color32 bottomColor)
        {
            // Small strips keep the ribbon straight as the panel tapers.
            int strips = bottomInset == topInset ? 1 : 12;
            int first = mesh.currentVertCount;
            for (int i = 0; i <= strips; i++)
            {
                float t = (float)i / strips;
                float inset = Mathf.Lerp(bottomInset, topInset, t);
                float y = Mathf.Lerp(area.yMin, area.yMax, t), v = Mathf.Lerp(uv.y, uv.w, t);
                Color32 tint = Color32.Lerp(bottomColor, top, t);
                mesh.AddVert(new Vector3(area.xMin + inset, y), tint, new Vector2(uv.x, v));
                mesh.AddVert(new Vector3(area.xMax - inset, y), tint, new Vector2(uv.z, v));
            }
            for (int i = 0; i < strips; i++)
            {
                int bottom = first + i * 2;
                mesh.AddTriangle(bottom, bottom + 2, bottom + 3);
                mesh.AddTriangle(bottom + 3, bottom + 1, bottom);
            }
        }
    }
}
