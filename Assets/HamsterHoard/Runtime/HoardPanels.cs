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
        static readonly Color[] FamilyColors = { Sage, Peach, Rose, Linen, Peach };
        static readonly string[] DeviceNames = { "瓜子连发器", "曲奇投掷器", "果冻减速区", "核桃路障", "步数宝箱" };
        static readonly string[] DeviceNotes =
        {
            "沿同一列向入口发射瓜子，命中路径上的第一个敌人。",
            "轻点切换左右朝向，只攻击朝向一侧的敌人。",
            "敌人踩进粉色格会减速，重叠时取最强效果。",
            "暂时堵住一路，敌人啃碎路障后才能通过。",
            "同级箱子三合一，最高级只能点开领取。"
        };
        static readonly string[] ChestTiers = { "普通箱", "奖励箱", "高级箱", "典藏箱" };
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
        readonly HoardGame game;
        readonly RectTransform overlay, menu, perks, catalogue;
        readonly Image menuIcon;
        readonly Text menuTitle, menuStatus, restartText, collectionCount, detailTitle, detailNote;
        readonly Image detailSurface;
        readonly RectTransform[] tierRows = new RectTransform[Tile.MaxLevel + 1];
        readonly Text[] tierValues = new Text[Tile.MaxLevel + 1], tierNames = new Text[Tile.MaxLevel + 1];
        readonly Image[] tierIcons = new Image[Tile.MaxLevel + 1];
        readonly Image[] collectionIcons = new Image[DeviceNames.Length], collectionSurfaces = new Image[DeviceNames.Length];
        readonly Text[] collectionStates = new Text[DeviceNames.Length], perkTitles = new Text[3], perkNotes = new Text[3];
        readonly Image[] perkIcons = new Image[3];
        readonly Button pauseCatalogue;
        int selectedDevice = -1;

        internal readonly Button Continue, Restart, OpenCatalogue, CloseCatalogue;
        internal readonly Button[] PerkButtons = new Button[3];
        internal readonly Text DayLabel;
        int displayedDay;
        internal static Sprite PanelShape { get; private set; }

        internal HoardPanels(HoardView view, HoardGame game)
        {
            this.game = game;
            font = view.Swaps.font;
            art = view.Art;
            if (!PanelShape) PanelShape = MakePanelShape();

            Round(view.Pause.image, Linen);
            Round(view.Home.transform.Find("Title book").GetComponent<Image>(), Paper);
            Round(view.Home.transform.Find("Title book shadow").GetComponent<Image>(), new Color(.19f, .24f, .17f, .30f));
            Round(view.Enter.image, Forest);
            Text enterLabel = view.Enter.GetComponentInChildren<Text>(true);
            enterLabel.color = Paper;
            enterLabel.text = "开始无尽守城";
            Action(view.Home.transform, "道具图鉴", new Rect(133, 735, 334, 42), Sage, game.ToggleCodex, 19);
            OpenCatalogue = Action(view.Hud.transform, "图鉴", new Rect(103, 45, 70, 44), Linen, game.ToggleCodex, 19);
            DayLabel = Label(view.Hud.transform, "", new Rect(90, 107, 420, 40), 24, Ink, TextAnchor.MiddleCenter, true);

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

            catalogue = Panel(overlay, "Device catalogue", 514, 791);
            RectTransform header = Surface(catalogue, "Catalogue header", new Rect(12, 12, 490, 111), Forest).rectTransform;
            Label(header, "道具图鉴", new Rect(25, 13, 336, 50), 35, Paper, bold: true);
            collectionCount = Label(header, "", new Rect(26, 65, 330, 29), 19, Sage);
            CloseCatalogue = Action(header, "关闭", new Rect(381, 33, 83, 45), Sage, game.ToggleCodex, 19);
            for (int i = 0; i < DeviceNames.Length; i++)
            {
                int entry = i;
                bool chest = i == (int)Snack.SwapBox - 1;
                var tab = CreateButton(catalogue, DeviceNames[i], new Rect(22 + 241 * (i % 2), 142 + 91 * (i / 2), chest ? 470 : 229, 81),
                    FamilyColors[i], () => { selectedDevice = entry; DrawCatalogue(); });
                collectionSurfaces[i] = tab.image;
                collectionIcons[i] = Art(tab.transform, new Rect(14, 13, 55, 55));
                Label(tab.transform, DeviceNames[i], new Rect(80, 14, 142, 26), 21, Ink, bold: true);
                collectionStates[i] = Label(tab.transform, "", new Rect(80, 44, 137, 23), 17, Muted);
            }
            detailSurface = Surface(catalogue, "Device details", new Rect(22, 425, 470, 342), Linen);
            Transform detail = detailSurface.transform;
            detailTitle = Label(detail, "", new Rect(19, 17, 430, 37), 27, Ink, bold: true);
            detailNote = Label(detail, "", new Rect(20, 60, 430, 54), 20, Muted, TextAnchor.UpperLeft);
            for (int i = 0; i < tierRows.Length; i++)
            {
                RectTransform row = Surface(detail, $"Device tier {i + 1}", new Rect(12, 112 + i * 55, 446, 49), Paper).rectTransform;
                tierRows[i] = row;
                tierIcons[i] = Art(row, new Rect(11, 5, 39, 39));
                tierNames[i] = Label(row, "", new Rect(64, 0, 76, 49), 19, Ink, bold: true);
                tierValues[i] = Label(row, "", new Rect(145, 0, 287, 49), 18, Muted);
            }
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
            catalogue.gameObject.SetActive(state.CodexOpen);
            if (showMenu)
            {
                menuIcon.sprite = state.Paused ? art.HamsterIdle : art.HamsterWorried;
                menuTitle.text = state.Paused ? "暂停" : "城堡失守";
                menuStatus.text = state.Paused
                    ? $"{DayLabel.text}    ·    城堡 {state.CastleHealth} / {HoardGame.CastleMaxHealth}"
                    : $"守住 {state.WaveIndex} 天    ·    纪录 {state.BestWave} 天";
                Continue.gameObject.SetActive(state.Paused);
                Layout(Restart.GetComponent<RectTransform>(), state.Paused ? new Rect(239, 332, 193, 58) : new Rect(34, 250, 398, 64));
                Layout(restartText.rectTransform, state.Paused ? new Rect(0, 0, 193, 58) : new Rect(0, 0, 398, 64));
                Restart.image.color = state.Paused ? Linen : Forest;
                restartText.color = state.Paused ? Ink : Paper;
                Layout(pauseCatalogue.GetComponent<RectTransform>(), state.Paused ? new Rect(34, 332, 193, 58) : new Rect(136, 332, 194, 58));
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
            if (state.CodexOpen) DrawCatalogue();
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

        void DrawCatalogue()
        {
            int unlocked = 0;
            for (int i = 0; i < DeviceNames.Length; i++)
            {
                Snack kind = (Snack)(i + 1);
                int tier = game.UnlockedLevel(kind);
                if (tier > 0)
                {
                    unlocked++;
                    if (selectedDevice < 0) selectedDevice = i;
                }
                collectionIcons[i].sprite = art.Tile(new Tile(kind, tier));
                collectionIcons[i].color = tier > 0 ? Color.white : new Color(.70f, .72f, .68f, .68f);
                collectionStates[i].text = kind == Snack.SwapBox ? ChestTiers[tier] : tier > 0 ? $"已解锁至等级 {tier}" : "未解锁";
            }
            if (selectedDevice < 0) selectedDevice = 0;
            for (int i = 0; i < collectionSurfaces.Length; i++)
                collectionSurfaces[i].color = i == selectedDevice ? FamilyColors[i] : Linen;

            collectionCount.text = $"已解锁 {unlocked} / {DeviceNames.Length} 种";
            Snack selected = (Snack)(selectedDevice + 1);
            int highest = game.UnlockedLevel(selected);
            detailSurface.color = FamilyColors[selectedDevice];
            detailTitle.text = DeviceNames[selectedDevice];
            bool chest = selected == Snack.SwapBox;
            detailNote.text = highest > 0 || chest ? DeviceNotes[selectedDevice] : "合成这个道具后解锁效果说明。";
            for (int i = 0; i < tierRows.Length; i++)
            {
                bool show = chest || i < Tile.MaxLevel;
                tierRows[i].gameObject.SetActive(show);
                if (!show) continue;
                Layout(tierRows[i], new Rect(12, chest ? 112 + i * 55 : 121 + i * 69, 446, 49));
                int tier = chest ? i : i + 1;
                bool discovered = tier <= highest;
                var tile = new Tile(selected, discovered ? tier : 0);
                tierNames[i].text = chest ? ChestTiers[tier] : $"等级 {tier}";
                tierIcons[i].sprite = art.Tile(tile);
                tierIcons[i].color = discovered ? Color.white : new Color(.65f, .66f, .63f, .50f);
                tierValues[i].text = !discovered ? "未解锁" : chest ? DescribeChest(tile) : Describe(selected, game.Level.BaseStats(tile));
            }
        }

        static string DescribeChest(Tile tile) => tile.ChestMoves > 0 ? $"点开领取 +{tile.ChestMoves} 步" : "三个普通箱合成一个奖励箱";

        internal Text ChestLabel(Transform parent)
        {
            Transform plate = Surface(parent, "Chest moves", new Rect(-19, 6, 38, 21), Forest).transform;
            return Label(plate, "", new Rect(0, 0, 38, 21), 16, Paper, TextAnchor.MiddleCenter, true);
        }

        static string Describe(Snack kind, DeviceStats stats)
        {
            switch (kind)
            {
                case Snack.Seed: return $"伤害 {stats.Damage:g}    射程 {stats.Range:g} 格\n间隔 {stats.Interval:g} 秒";
                case Snack.Cookie: return $"伤害 {stats.Damage:g}    横向射程 {stats.Range:g} 格\n溅射 {stats.Splash:g} 格    间隔 {stats.Interval:g} 秒";
                case Snack.Jelly: return $"减速 {stats.Slow * 100:0}%    半径 {stats.AreaRadius:g} 格";
                default: return $"耐久 {stats.Durability:g}";
            }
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

        static void Layout(RectTransform rect, Rect bounds)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(bounds.x, -bounds.y);
            rect.sizeDelta = bounds.size;
        }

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
