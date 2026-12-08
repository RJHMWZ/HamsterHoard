using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static HamsterHoard.HoardView;

namespace HamsterHoard
{
    internal sealed class HoardPanels
    {
        static readonly Color Ink = Hex(0x283D32), Muted = Hex(0x59695D), Forest = Hex(0x284A3B);
        static readonly Color Paper = Hex(0xFFF8E9), Linen = Hex(0xF4E8D4), Border = Hex(0xDBC8AA);
        static readonly Color Sage = Hex(0xDFEADB), Peach = Hex(0xF9DFC0), Rose = Hex(0xF4D8E4);
        static readonly string[] PerkNames = { "再囤一口", "巨型瓜子", "曲奇碎一地", "超黏果冻", "双层核桃壳",
            "私房零食", "备用步数", "额外弹药", "临时加固" };
        static readonly string[] PerkNotes =
        {
            "每天备战多 1 步", "瓜子伤害 +25%", "曲奇溅射半径 +0.5 格",
            "果冻减速 +15 个百分点", "核桃路障耐久 +50%", $"恢复城堡 {HoardGame.RestoreHealth} 点血量",
            "次日备战多 2 步", "次日瓜子和曲奇伤害 +20%", "次日核桃路障耐久 +50%"
        };
        static readonly Snack[] PerkIcons = { Snack.SwapBox, Snack.Seed, Snack.Cookie, Snack.Jelly, Snack.Walnut,
            Snack.Cookie, Snack.SwapBox, Snack.Seed, Snack.Walnut };

        readonly Font font;
        readonly HoardVisuals art;
        readonly RectTransform overlay, menu, perks;
        readonly Image menuIcon;
        readonly Text menuTitle, menuStatus, restartText;
        readonly Text[] perkTitles = new Text[3], perkNotes = new Text[3];
        readonly Image[] perkIcons = new Image[3];
        readonly Button pauseCatalogue, returnHome;
        internal Button ReturnHomeButton => returnHome;

        internal HoardCatalogue Catalogue { get; }
        internal readonly Button Continue, Restart, OpenCatalogue;
        internal readonly Button[] PerkButtons = new Button[3];
        internal readonly Text DayLabel;
        int displayedDay;
        internal static Sprite PanelShape { get; private set; }

        internal HoardPanels(HoardView view, HoardGame game)
        {
            font = view.Swaps.font;
            art = view.Art;
            if (!PanelShape) PanelShape = MakePanelShape();

            Round(view.Pause.image, Linen);
            OpenCatalogue = Action(view.Hud.transform, "图鉴", new Rect(103, 45, 70, 44), Linen, game.ToggleCodex, 19);
            DayLabel = Label(view.Hud.transform, "", new Rect(90, 94, 420, 40), 24, Ink, TextAnchor.MiddleCenter, true);

            overlay = Place(view.Stage, "Game panels", new Rect(0, 0, Width, Height));
            // The dimmer extends past the safe-area canvas, while the panels stay within it.
            Image shade = Surface(overlay, "Backdrop", new Rect(-Width, -Height, Width * 3, Height * 3),
                new Color(.075f, .13f, .102f, .73f), false);
            shade.raycastTarget = true;

            menu = Panel(overlay, "Pause and results", 466, 428);
            Surface(menu, "Portrait plate", new Rect(182, 24, 102, 92), Peach);
            menuIcon = Art(menu, new Rect(195, 28, 76, 81));
            menuTitle = Label(menu, "", new Rect(28, 125, 410, 57), 38, Ink, TextAnchor.MiddleCenter, true);
            menuStatus = Label(menu, "", new Rect(30, 185, 406, 31), 20, Muted, TextAnchor.MiddleCenter);
            Surface(menu, "Divider", new Rect(34, 231, 398, 2), Border, false);
            Continue = Action(menu, "继续游戏", new Rect(34, 250, 398, 64), Forest, game.TogglePause, 24);
            pauseCatalogue = Action(menu, "道具图鉴", new Rect(34, 332, 193, 58), Sage, game.ToggleCodex);
            Restart = CreateButton(menu, "Restart", new Rect(239, 332, 193, 58), Linen, () => game.Restart(false));
            restartText = Label(Restart.transform, "重新开始", new Rect(0, 0, 193, 58), 21, Ink, TextAnchor.MiddleCenter, true);
            returnHome = Action(menu, "主菜单", new Rect(239, 332, 193, 58), Linen, game.ReturnHome);

            perks = Panel(overlay, "Perk choices", 500, 490);
            RectTransform perkHeader = Surface(perks, "Perk header", new Rect(12, 12, 476, 117), Forest).rectTransform;
            Label(perkHeader, "选择强化", new Rect(26, 17, 390, 48), 35, Paper, bold: true);
            Label(perkHeader, "部分强化仅次日生效", new Rect(27, 67, 360, 29), 19, Sage);
            for (int i = 0; i < PerkButtons.Length; i++)
            {
                int choice = i;
                var row = CreateButton(perks, $"Perk {i + 1}", new Rect(23, 147 + i * 106, 454, 92),
                    i == 0 ? Peach : Sage, () => game.Choose(choice));
                PerkButtons[i] = row;
                Surface(row.transform, "Icon plate", new Rect(12, 13, 66, 66), Paper);
                perkIcons[i] = Art(row.transform, new Rect(20, 20, 50, 52));
                perkTitles[i] = Label(row.transform, "", new Rect(93, 13, 295, 31), 25, Ink, bold: true);
                perkNotes[i] = Label(row.transform, "", new Rect(93, 49, 295, 26), 19, Muted);
                Label(row.transform, "→", new Rect(395, 10, 43, 72), 26, Forest, TextAnchor.MiddleCenter);
            }

            Catalogue = new HoardCatalogue(overlay, view, game);
            overlay.gameObject.SetActive(false);
        }

        internal void Draw(HoardGame state)
        {
            int day = state.WaveIndex + 1;
            if (day != displayedDay)
            {
                displayedDay = day;
                DayLabel.text = FormatDay(day);
            }
            bool showMenu = !state.CodexOpen && (state.Paused || state.Phase == HoardPhase.Lost);
            bool showPerks = !state.CodexOpen && !state.Paused && state.Phase == HoardPhase.Perk;
            overlay.gameObject.SetActive(showMenu || showPerks || state.CodexOpen);
            menu.gameObject.SetActive(showMenu);
            perks.gameObject.SetActive(showPerks);
            if (showMenu)
            {
                menuIcon.sprite = state.Paused ? art.HamsterIdle : art.HamsterWorried;
                menuTitle.text = state.Paused ? "暂停" : "城堡失守";
                menuStatus.text = state.Paused
                    ? $"{DayLabel.text}    ·    城堡 {state.CastleHealth} / {HoardGame.CastleMaxHealth}"
                    : $"守住 {state.WaveIndex} 天    ·    纪录 {state.BestWave} 天";
                Continue.gameObject.SetActive(state.Paused);
                Layout(Restart.GetComponent<RectTransform>(), state.Paused ? new Rect(170, 332, 126, 58) : new Rect(34, 250, 398, 64));
                Layout(restartText.rectTransform, state.Paused ? new Rect(0, 0, 126, 58) : new Rect(0, 0, 398, 64));
                Restart.image.color = state.Paused ? Linen : Forest;
                restartText.color = state.Paused ? Ink : Paper;
                Layout(pauseCatalogue.GetComponent<RectTransform>(), state.Paused ? new Rect(34, 332, 126, 58) : new Rect(34, 332, 193, 58));
                Layout(returnHome.GetComponent<RectTransform>(), state.Paused ? new Rect(306, 332, 126, 58) : new Rect(239, 332, 193, 58));
            }
            if (showPerks)
            {
                for (int i = 0; i < PerkButtons.Length; i++)
                {
                    int p = (int)state.Hand[i];
                    perkTitles[i].text = PerkNames[p];
                    perkNotes[i].text = PerkNotes[p];
                    perkIcons[i].sprite = art.Tile(new Tile(PerkIcons[p]));
                }
            }
            Catalogue.SetOpen(state.CodexOpen);
        }

        internal static string FormatDay(int day)
        {
            const string digits = "零一二三四五六七八九";
            if (day < 10) return $"第{digits[day]}天";
            if (day >= 100) return $"第{day}天";
            int tens = day / 10, ones = day % 10;
            string prefix = tens == 1 ? "" : digits[tens].ToString();
            string suffix = ones == 0 ? "" : digits[ones].ToString();
            return $"第{prefix}十{suffix}天";
        }

        internal Text ChestLabel(Transform parent)
        {
            Transform plate = Surface(parent, "Chest moves", new Rect(-19, 6, 38, 21), Forest).transform;
            return Label(plate, "", new Rect(0, 0, 38, 21), 16, Paper, TextAnchor.MiddleCenter, true);
        }

        static RectTransform Panel(Transform parent, string name, float width, float height)
        {
            RectTransform root = Place(parent, name, new Rect((Width - width) / 2, (Height - height) / 2, width, height));
            Surface(root, "Shadow", new Rect(0, 9, width, height), new Color(.09f, .10f, .07f, .37f));
            Surface(root, "Border", new Rect(0, 0, width, height), Border);
            Surface(root, "Paper", new Rect(2, 2, width - 4, height - 4), Paper);
            return root;
        }

        Button Action(Transform parent, string text, Rect bounds, Color color, UnityAction action, int size = 21)
        {
            Button button = CreateButton(parent, text, bounds, color, action);
            Label(button.transform, text, new Rect(0, 0, bounds.width, bounds.height), size,
                color == Forest ? Paper : Ink, TextAnchor.MiddleCenter, true);
            return button;
        }

        static Button CreateButton(Transform parent, string name, Rect bounds, Color color, UnityAction action)
        {
            Image image = Surface(parent, name, bounds, color);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = button.colors;
            colors.highlightedColor = Hex(0xF6F5EE);
            colors.pressedColor = Hex(0xE8E2D5);
            colors.fadeDuration = .09f;
            button.colors = colors;
            button.onClick.AddListener(action);
            return button;
        }

        Text Label(Transform parent, string value, Rect bounds, int size, Color color,
            TextAnchor alignment = TextAnchor.MiddleLeft, bool bold = false)
        {
            var text = Place(parent, "Label", bounds).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.alignment = alignment;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = color;
            text.text = value;
            text.raycastTarget = false;
            return text;
        }

        static Image Art(Transform parent, Rect bounds)
        {
            var image = Place(parent, "Illustration", bounds).gameObject.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        static Image Surface(Transform parent, string name, Rect bounds, Color color, bool rounded = true)
        {
            var image = Place(parent, name, bounds).gameObject.AddComponent<Image>();
            if (rounded) Round(image, color);
            else image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static void Round(Image image, Color color)
        {
            image.sprite = PanelShape;
            image.type = Image.Type.Sliced;
            image.color = color;
        }

        static RectTransform Place(Transform parent, string name, Rect bounds)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Layout(rect, bounds);
            return rect;
        }

        static void Layout(RectTransform rect, Rect bounds) => PlaceUiRect(rect, bounds);

        static Sprite MakePanelShape()
        {
            const int size = 64, radius = 18;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Panel corners", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(radius - Mathf.Min(x + .5f, size - x - .5f), 0);
                    float dy = Mathf.Max(radius - Mathf.Min(y + .5f, size - y - .5f), 0);
                    byte alpha = (byte)(255 * Mathf.Clamp01(radius + .5f - Mathf.Sqrt(dx * dx + dy * dy)));
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100, 0,
                SpriteMeshType.FullRect, Vector4.one * (radius + 1));
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }
    }
}
