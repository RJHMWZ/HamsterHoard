using UnityEngine;
using UnityEngine.UI;
using static HamsterHoard.HoardMenuStyle;
using static HamsterHoard.HoardView;

namespace HamsterHoard
{
    internal sealed class HoardPerkCards
    {
        const float CardWidth = 166, CardHeight = 288;
        const float DealDuration = .29f, DealSpacing = .125f;
        const float ChoiceLift = .13f, DissolveDuration = .47f;
        static readonly int Cut = Shader.PropertyToID("_Cut"), Ember = Shader.PropertyToID("_Ember");
        readonly struct Face
        {
            internal readonly string Name, Value, Effect;

            internal Face(string name, string value, string effect)
            { Name = name; Value = value; Effect = effect; }
        }

        // Faces and HoardVisuals.Perks both use the serialized Perk order.
        static readonly Face[] Faces =
        {
            new Face("顺风起航", "+1 步", "每天备战"),
            new Face("星火齐射", "+25%", "海星伤害"),
            new Face("螺旋爆破", "+0.5 格", "红螺溅射半径"),
            new Face("寒潮来袭", "+15", "减速百分点"),
            new Face("尖刺护甲", "+50%", "河豚盾墙耐久"),
            new Face("抢修灯塔", $"+{HoardGame.RestoreHealth}", "灯塔耐久"),
            new Face("备用步数", "+2 步", "备战步数"),
            new Face("额外弹药", "+20%", "海星及红螺伤害"),
            new Face("临时加固", "+50%", "河豚盾墙耐久")
        };

        sealed class Card
        {
            internal CanvasGroup Motion;
            internal Image Accent, Illustration;
            internal Text Timing, Title, Value, Effect;
            internal Vector2 Position;
        }

        readonly RectTransform tray;
        readonly HoardVisuals art;
        readonly Card[] cards = new Card[3];
        readonly Image[] crumbs = new Image[10];
        HoardCardDissolve[] dissolvedLayers;
        Material dissolveMaterial;
        Perk[] hand;
        float dealTime, choiceBegan;
        int choice = -1;

        internal Button[] Buttons { get; } = new Button[3];
        internal bool PlayingChoice => choice >= 0;

        internal HoardPerkCards(Transform parent, HoardView view, HoardGame game)
        {
            var style = view.MenuStyle;
            art = view.Art;
            tray = Rect(parent, "Perk cards", new Rect(24, (Height - 398) * .5f, 552, 398));
            style.Surface(tray, "Title border", new Rect(125, 4, 302, 77), Ink);
            style.Surface(tray, "Title brass rim", new Rect(128, 7, 296, 71), Honey);
            style.Surface(tray, "Title plate", new Rect(132, 11, 288, 63), Forest);
            style.Surface(tray, "Port stud", new Rect(146, 38, 9, 9), Honey);
            style.Surface(tray, "Starboard stud", new Rect(397, 38, 9, 9), Honey);
            style.Text(tray, "选择一项补给", new Rect(143, 11, 266, 62), 33, Foam, bold: true);

            for (int i = 0; i < cards.Length; i++)
            {
                int choice = i;
                var slot = Rect(tray, "Card position " + (i + 1), new Rect(11 + 182 * i, 107, CardWidth, CardHeight));
                var motion = slot.gameObject.AddComponent<CanvasGroup>();
                var button = style.Button(slot, "Perk " + (i + 1), new Rect(0, 0, CardWidth, CardHeight), Paper,
                    () => game.Choose(choice));
                var face = button.transform;
                Buttons[i] = button;
                var accent = style.Surface(face, "Timing ribbon", new Rect(35, 18, 96, 32), Mint);
                var timing = style.Text(accent.transform, "", new Rect(0, 0, 96, 32), 18, Ink, bold: true);
                Art(face, "Porthole", new Rect(23, 50, 120, 120), style.Medallion);
                var illustration = Art(face, "Perk illustration", new Rect(41, 67, 84, 84), null);
                var title = style.Text(face, "", new Rect(9, 161, 148, 43), 23, Ink, bold: true);
                style.Surface(face, "Printed rule", new Rect(24, 205, 118, 2), Hex(0xDFC090));
                var value = style.Text(face, "", new Rect(8, 209, 150, 40), 29, Forest, bold: true);
                var effect = style.Text(face, "", new Rect(8, 251, 150, 28), 17, Ink);
                cards[i] = new Card
                {
                    Motion = motion, Accent = accent, Illustration = illustration,
                    Timing = timing, Title = title, Value = value, Effect = effect, Position = slot.anchoredPosition
                };
            }
            for (int i = 0; i < crumbs.Length; i++)
            {
                crumbs[i] = style.Surface(tray, "Toasted crumb", new Rect(0, 0, 6 + i % 4, 6 + i % 4), Honey);
                crumbs[i].gameObject.SetActive(false);
            }
            tray.gameObject.SetActive(false);
        }

        internal void LayoutDesktop(bool wide) => tray.localScale = Vector3.one * (wide ? 1.24f : 1);

        internal void Draw(Perk[] visibleHand)
        {
            if (visibleHand == hand) return;
            ClearChoice();
            hand = visibleHand;
            tray.gameObject.SetActive(hand != null);
            if (hand == null) return;
            dealTime = 0;
            for (int i = 0; i < cards.Length; i++)
            {
                Perk perk = hand[i];
                Face face = Faces[(int)perk];
                Card card = cards[i];
                card.Illustration.sprite = art.Perks[(int)perk];
                (card.Timing.text, card.Accent.color) = perk switch
                {
                    Perk.Restore => ("立即生效", Rose),
                    _ when perk >= Perk.ReserveSwaps => ("仅次日", Honey),
                    _ => ("本局持续", Mint)
                };
                card.Title.text = face.Name;
                card.Value.text = face.Value;
                card.Effect.text = face.Effect;
            }
            Deal(0);
        }

        internal void Tick(float delta, float clock)
        {
            if (PlayingChoice) AnimateChoice(clock - choiceBegan);
            else if (hand != null) Deal(delta);
        }

        void Deal(float delta)
        {
            float total = DealDuration + DealSpacing * (cards.Length - 1);
            if (dealTime >= total) return;
            dealTime += delta;
            for (int i = 0; i < cards.Length; i++)
            {
                Card card = cards[i];
                float t = Mathf.Clamp01((dealTime - i * DealSpacing) / DealDuration);
                float remaining = (1 - t) * (1 - t) * (1 - t);
                card.Motion.alpha = 1 - (1 - t) * (1 - t);
                card.Motion.blocksRaycasts = card.Motion.interactable = dealTime >= total;
                Pose(card, new Vector2((1 - i) * 45, 59) * remaining,
                    1 - .18f * remaining, (1 - i) * 14 * remaining);
            }
        }

        internal float PlayChoice(int index, float clock)
        {
            choice = index;
            choiceBegan = clock;
            foreach (var card in cards) card.Motion.blocksRaycasts = card.Motion.interactable = false;

            if (!dissolveMaterial)
            {
                Shader shader = Resources.Load<Shader>("HoardCardDissolve");
                if (shader && shader.isSupported)
                {
                    dissolveMaterial = new Material(shader) { hideFlags = HideFlags.DontSave };
                    var canvas = tray.GetComponentInParent<Canvas>();
                    canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
                }
            }
            if (dissolveMaterial)
            {
                dissolveMaterial.SetFloat(Cut, 0);
                dissolveMaterial.SetColor(Ember, Color.Lerp(Honey, cards[index].Accent.color, .4f));
                var root = (RectTransform)Buttons[index].transform;
                var layers = root.GetComponentsInChildren<Graphic>(true);
                dissolvedLayers = new HoardCardDissolve[layers.Length];
                for (int i = 0; i < layers.Length; i++)
                {
                    if (!layers[i].TryGetComponent(out HoardCardDissolve layer))
                        layer = layers[i].gameObject.AddComponent<HoardCardDissolve>();
                    layer.Show(root, dissolveMaterial);
                    dissolvedLayers[i] = layer;
                }
            }
            AnimateChoice(0);
            return clock + ChoiceLift + DissolveDuration;
        }

        void AnimateChoice(float elapsed)
        {
            float lift = Mathf.Clamp01(elapsed / ChoiceLift);
            float leave = Mathf.Clamp01(elapsed / .25f);
            float crumble = Mathf.Clamp01((elapsed - ChoiceLift) / DissolveDuration);
            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i];
                if (i == choice)
                {
                    card.Motion.alpha = dissolveMaterial ? 1 : 1 - crumble;
                    Pose(card, new Vector2((1 - i) * 33, 16) * lift + Vector2.up * (8 * crumble),
                        1 + .07f * lift - .03f * crumble, 0);
                }
                else
                {
                    float side = Mathf.Sign(i - choice);
                    card.Motion.alpha = 1 - leave;
                    Pose(card, new Vector2(side * 19, -20) * leave, 1 - .07f * leave, -side * 7 * leave);
                }
            }
            if (dissolveMaterial) dissolveMaterial.SetFloat(Cut, crumble);
            DrawCrumbs(crumble);
        }

        void DrawCrumbs(float crumble)
        {
            var selected = cards[choice];
            var origin = ((RectTransform)selected.Motion.transform).anchoredPosition;
            for (int i = 0; i < crumbs.Length; i++)
            {
                var crumb = crumbs[i];
                float start = .08f + i * .048f;
                float t = (crumble - start) / .36f;
                bool flying = t > 0 && t < 1;
                if (crumb.gameObject.activeSelf != flying) crumb.gameObject.SetActive(flying);
                if (!flying) continue;
                float side = i % 2 == 0 ? -1 : 1;
                float x = ((i * 53 % 109) - 54) + side * (13 + i % 4 * 8) * t;
                float y = -119 + start * 230 + (29 + i % 3 * 17) * t;
                var rect = crumb.rectTransform;
                rect.anchoredPosition = origin + new Vector2(x, y);
                rect.localEulerAngles = new Vector3(0, 0, i * 19 + side * t * 100);
                rect.localScale = Vector3.one * (1 - .49f * t);
                var color = Color.Lerp(Toast, Honey, (i % 4) / 3f);
                color.a = 1 - t;
                crumb.color = color;
            }
        }

        static void Pose(Card card, Vector2 offset, float scale, float rotation)
        {
            var rect = (RectTransform)card.Motion.transform;
            rect.anchoredPosition = card.Position + offset;
            rect.localScale = Vector3.one * scale;
            rect.localEulerAngles = new Vector3(0, 0, rotation);
        }

        void ClearChoice()
        {
            choice = -1;
            if (dissolvedLayers != null)
                foreach (var layer in dissolvedLayers) layer.Clear();
            dissolvedLayers = null;
            foreach (var crumb in crumbs) crumb.gameObject.SetActive(false);
        }

        internal void Dispose()
        {
            if (dissolveMaterial) Object.Destroy(dissolveMaterial);
        }
    }
}
