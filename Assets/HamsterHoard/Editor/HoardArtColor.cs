using UnityEditor;
using UnityEngine;

namespace HamsterHoard
{
    sealed class HoardArtColor : AssetPostprocessor
    {
        const string ArtPath = "Assets/HamsterHoard/Art/";

        public override uint GetVersion() => 2;

        void OnPostprocessTexture(Texture2D texture)
        {
            if (assetPath == ArtPath + "GiftBoxLid.png")
            {
                // The painted panel is opaque, while the generated border has antialiased alpha.
                Color32[] lid = texture.GetPixels32();
                for (int i = 0; i < lid.Length; i++)
                    lid[i].a = (byte)Mathf.Min(255, (lid[i].a * 255 + 126) / 252);
                texture.SetPixels32(lid);
                return;
            }

            (float saturation, float contrast, float shadowHue, float highlightHue) grade = assetPath switch
            {
                ArtPath + "BoardMat.png" => (.66f, 2.50f, -.042f, .009f),
                ArtPath + "BakeryGround.png" => (.38f, .80f, -.015f, .008f),
                ArtPath + "SeedDevices.png" => (.72f, 1.50f, -.006f, 0f),
                ArtPath + "CookieDevices.png" => (.64f, 1.65f, -.009f, .010f),
                ArtPath + "JellyDevices.png" => (.68f, 1.40f, 0f, 0f),
                ArtPath + "WalnutBarriers.png" => (.68f, 1.55f, -.011f, .007f),
                ArtPath + "RewardChests.png" => (.60f, 1.60f, -.010f, .004f),
                ArtPath + "EnemyMouse.png" => (.53f, 1.20f, 0f, 0f),
                ArtPath + "HamsterExpressions.png" => (.40f, 1.10f, -.006f, 0f),
                ArtPath + "HeartIcon.png" or ArtPath + "MoveBadge.png" or ArtPath + "MouseBurrow.png"
                    => (.37f, 1.15f, 0f, 0f),
                _ => default
            };
            if (grade.contrast == 0f) return;

            // Work on sRGB color before compression, preserving the source alpha and sprite slices.
            Color32[] pixels = texture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 source = pixels[i];
                Color.RGBToHSV(source, out float hue, out float saturation, out float value);
                float light = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.55f, 1f, value));
                hue = Mathf.Repeat(hue + Mathf.Lerp(grade.shadowHue, grade.highlightHue, light), 1f);
                saturation += grade.saturation * saturation * (1f - saturation);
                value += grade.contrast * (value - .72f) * value * (1f - value);
                Color32 adjusted = Color.HSVToRGB(hue, saturation, value);
                adjusted.a = source.a;
                pixels[i] = adjusted;
            }

            texture.SetPixels32(pixels);
        }
    }
}
