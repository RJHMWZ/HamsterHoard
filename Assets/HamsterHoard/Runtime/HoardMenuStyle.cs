using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static HamsterHoard.HoardView;
using Object = UnityEngine.Object;

namespace HamsterHoard
{
    internal sealed class HoardMenuButton : Button
    {
        bool held, hovered;
        float pulseUntil;

        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);
            held = eventData.button == PointerEventData.InputButton.Left && IsInteractable();
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            held = false;
        }

        public override void OnPointerEnter(PointerEventData eventData)
        {
            base.OnPointerEnter(eventData);
            hovered = true;
        }

        public override void OnPointerExit(PointerEventData eventData)
        {
            base.OnPointerExit(eventData);
            held = hovered = false;
        }

        internal void Pulse() => pulseUntil = Time.unscaledTime + .12f;

        void Update()
        {
            float scale = !IsInteractable() ? 1 : held || Time.unscaledTime < pulseUntil ? .95f : hovered ? 1.035f : 1;
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * scale,
                1 - Mathf.Exp(-22 * Time.unscaledDeltaTime));
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            held = hovered = false;
            pulseUntil = 0;
            transform.localScale = Vector3.one;
        }
    }

    internal sealed class HoardMenuStyle : IDisposable
    {
        internal static readonly Color Ink = Hex(0x092E49), Dark = Hex(0x104260), Toast = Hex(0x3885A2);
        internal static readonly Color Honey = Hex(0xFFD05A), Paper = Hex(0xF9F6E6), Foam = Hex(0xFFFEF5);
        internal static readonly Color Mint = Hex(0xA2F3E5), Rose = Hex(0xFFB78A), Forest = Hex(0x096986);
        internal static readonly Color Shade = new Color(.01f, .08f, .17f, .38f);
        readonly Font font;
        readonly HoardAudio audio;
        readonly Sprite panelSprite;
        Sprite medallion;

        internal Sprite Medallion => medallion ? medallion : (medallion = MakeMedallion());

        internal HoardMenuStyle(Font font, HoardAudio audio)
        {
            this.font = font;
            this.audio = audio;
            panelSprite = MakePanelSprite();
        }

        internal static RectTransform Rect(Transform parent, string name, Rect bounds)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            PlaceUiRect(rect, bounds);
            return rect;
        }

        internal Image Surface(Transform parent, string name, Rect bounds, Color color)
        {
            var image = Rect(parent, name, bounds).gameObject.AddComponent<Image>();
            image.sprite = panelSprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        internal static Image Art(Transform parent, string name, Rect bounds, Sprite sprite)
        {
            var image = Rect(parent, name, bounds).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        internal Text Text(Transform parent, string value, Rect bounds, int size, Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter, bool bold = false)
        {
            var text = Rect(parent, "Text", bounds).gameObject.AddComponent<Text>();
            text.font = font;
            // The embedded font already has heavy strokes. Synthetic bold closes
            // the counters of Chinese glyphs on small screens.
            text.fontSize = size;
            text.fontStyle = bold && size >= 32 ? FontStyle.Bold : FontStyle.Normal;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = color;
            text.text = value;
            text.raycastTarget = false;
            return text;
        }

        internal HoardMenuButton Button(Transform parent, string name, Rect bounds, Color color, Action click, bool flat = false)
        {
            float w = bounds.width, h = bounds.height;
            var root = Rect(parent, name, bounds);
            if (!flat)
            {
                Surface(root, "Pressed wafer shadow", new Rect(0, 5, w, h), Shade);
                Surface(root, "Cocoa outline", new Rect(0, 0, w, h), Dark);
                Surface(root, "Lower edge", new Rect(2, 2, w - 4, h - 4),
                    color == Honey ? Hex(0xED8B25) : Toast);
            }
            var top = Surface(root, "Icing", new Rect(3, 3, w - 6, h - 9), color);
            top.raycastTarget = true;
            var button = root.gameObject.AddComponent<HoardMenuButton>();
            button.targetGraphic = top;
            button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Hex(0xEDFAFF);
            colors.selectedColor = Hex(0xEDFAFF);
            colors.pressedColor = Hex(0xA8D4E6);
            colors.disabledColor = Hex(0xA2B6BB);
            colors.fadeDuration = .06f;
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                audio.PlayTap();
                button.Pulse();
                click();
            });
            return button;
        }

        internal HoardMenuButton Action(Transform parent, string title, Rect bounds, Color color, Action click)
        {
            var button = Button(parent, title, bounds, color, click);
            Text(button.transform, title, new Rect(0, 0, bounds.width, bounds.height - 3), 23,
                color == Forest ? Foam : Ink, bold: true);
            return button;
        }

        internal CanvasGroup Panel(Transform parent, string name, float width, float height)
        {
            var root = Rect(parent, name, new Rect((Width - width) * .5f, (Height - height) * .5f, width, height));
            void Layer(string label, Vector2 lowerInset, Vector2 upperInset, Color color)
            {
                var layer = Surface(root, label, new Rect(0, 0, width, height), color).rectTransform;
                layer.anchorMin = Vector2.zero;
                layer.anchorMax = Vector2.one;
                layer.offsetMin = lowerInset;
                layer.offsetMax = -upperInset;
            }
            Layer("Ground shadow", new Vector2(-3, -15), new Vector2(-3, 13), Shade);
            Layer("Navy shell", Vector2.zero, Vector2.zero, Ink);
            Layer("Brass rim", new Vector2(3, 5), new Vector2(3, 3), Honey);
            Layer("Paper", new Vector2(7, 10), new Vector2(7, 7), Paper);
            return root.gameObject.AddComponent<CanvasGroup>();
        }

        static Sprite MakePanelSprite()
        {
            const int size = 72, rim = 16;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { name = "Rounded panel", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float a = Mathf.Min(x + .5f, size - x - .5f), b = Mathf.Min(y + .5f, size - y - .5f);
                float corner = rim - Mathf.Sqrt(Mathf.Pow(Mathf.Max(0, rim - a), 2) + Mathf.Pow(Mathf.Max(0, rim - b), 2));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(corner + .5f) * 255));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100, 0,
                SpriteMeshType.FullRect, Vector4.one * rim);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        static Sprite MakeMedallion()
        {
            const int size = 128;
            const float dotStep = Mathf.PI * 2f / 40;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var point = new Vector2(x + .5f - size * .5f, y + .5f - size * .5f);
                float radius = point.magnitude, angle = Mathf.Atan2(point.y, point.x);
                float edge = 59 + 1.5f * Mathf.Cos(16 * angle);
                float dotAngle = Mathf.Round(angle / dotStep) * dotStep;
                var dot = new Vector2(Mathf.Cos(dotAngle), Mathf.Sin(dotAngle)) * 53.5f;
                float stroke = Mathf.Max(Mathf.Clamp01(radius - edge + 2), Mathf.Clamp01(1.5f - (point - dot).magnitude));
                byte ink = (byte)Mathf.RoundToInt(Mathf.Lerp(255, 140, stroke));
                byte opacity = (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(edge - radius + .5f) *
                    Mathf.Lerp(.43f, .9f, Mathf.Max(stroke, Mathf.Clamp01((radius - 47) * .65f))));
                pixels[y * size + x] = new Color32(ink, ink, ink, opacity);
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { name = "Illustration medallion", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        public void Dispose()
        {
            Object.Destroy(panelSprite.texture);
            Object.Destroy(panelSprite);
            if (medallion)
            {
                Object.Destroy(medallion.texture);
                Object.Destroy(medallion);
            }
        }
    }
}
