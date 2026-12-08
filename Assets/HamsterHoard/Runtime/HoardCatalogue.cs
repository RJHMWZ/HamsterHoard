using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static HamsterHoard.HoardMenuStyle;
using static HamsterHoard.HoardView;

namespace HamsterHoard
{
    internal sealed class HoardCatalogue
    {
        const float BookWidth = 544, BookHeight = 650, TabWidth = 74, TabSpacing = 82, TabHeight = 99;
        static readonly Color Cocoa = Hex(0x59341E), BurntSugar = Hex(0x854927), Crust = Hex(0xC78848);
        static readonly Color Sheet = Hex(0xFFF2D4), Gilding = Hex(0xEACB94), Rule = Hex(0xD9AF77);
        static readonly Color Faded = Hex(0x755C45);
        static readonly Color Uncollected = new Color(.70f, .64f, .54f, .61f);
        static readonly Color[] Washes = { Hex(0xCEDBB0), Hex(0xF4CD92), Hex(0xF6C8CC), Hex(0xE7C6A3), Hex(0xF0CF8F) };
        static readonly string[] Tabs = { "瓜子", "曲奇", "果冻", "核桃", "宝箱" };
        static readonly string[] Names = { "瓜子连发器", "曲奇投掷器", "果冻减速区", "核桃路障", "步数宝箱" };
        static readonly string[] Notes =
        {
            "向同列入口发射瓜子，命中最先碰到的敌人。",
            "轻点切换左右，只攻击朝向一侧的敌人。",
            "敌人踩进粉色格会减速，重叠时取最强效果。",
            "挡住一路，敌人啃碎路障后才能通过。",
            "同级宝箱三合一；奖励箱可点开领取步数。"
        };
        static readonly string[] ChestTiers = { "普通箱", "奖励箱", "高级箱", "典藏箱" };
        static readonly string[][] Headings =
        {
            new[] { "伤害", "射程", "间隔" },
            new[] { "伤害", "横向射程", "溅射", "间隔" },
            new[] { "减速", "半径" },
            new[] { "耐久" },
            new[] { "用途" }
        };

        readonly HoardGame game;
        readonly HoardVisuals art;
        readonly HoardMenuStyle style;
        readonly RectTransform book, strip;
        readonly HoardCatalogueIndex index;
        readonly CanvasGroup bookInk, illustration;
        readonly Image featured, medallion;
        readonly Sprite medallionSprite;
        readonly Text name, note, tierHeading;
        readonly Text[] headings = new Text[4];
        readonly Entry[] entries = new Entry[Tabs.Length];
        readonly Tier[] tiers = new Tier[Tile.MaxLevel + 1];
        int selection = -1;
        float opening = 1, illustrationTime = 1;

        sealed class Entry
        {
            public Button Button;
            public Image Icon, Bookmark;
            public Text Name;
        }

        sealed class Tier
        {
            public RectTransform Row;
            public Image Icon;
            public Text Name, Locked;
            public readonly Text[] Values = new Text[4];
        }

        internal Button Close { get; }
        internal Button Previous { get; }
        internal Button Next { get; }
        internal Button Tab(int i) => entries[i].Button;

        internal HoardCatalogue(Transform parent, HoardView view, HoardGame game)
        {
            this.game = game;
            art = view.Art;
            style = view.MenuStyle;
            book = Rect(parent, "Snack guide book", new Rect((Width - BookWidth) * .5f, (Height - BookHeight) * .5f,
                BookWidth, BookHeight));
            bookInk = book.gameObject.AddComponent<CanvasGroup>();
            DrawBinding();

            style.Text(book, "道具图鉴", new Rect(51, 27, 250, 61), 38, Cocoa, TextAnchor.MiddleLeft, true);
            Close = style.Button(book, "关闭图鉴", new Rect(470, 33, 46, 46), Honey, game.ToggleCodex);
            style.Text(Close.transform, "×", new Rect(0, 0, 46, 42), 30, Cocoa, bold: true);

            style.Surface(book, "Index crease", new Rect(48, 200, 463, 2), Rule);
            var viewport = Rect(book, "Index viewport", new Rect(77, 105, 408, TabHeight));
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            float stripWidth = TabSpacing * (entries.Length - 1) + TabWidth;
            strip = Rect(viewport, "Index strip", new Rect(0, 0, stripWidth, TabHeight));
            strip.anchorMin = strip.anchorMax = strip.pivot = new Vector2(0, .5f);
            index = viewport.gameObject.AddComponent<HoardCatalogueIndex>();
            index.Configure(strip, TabSpacing, TabWidth, Step);
            Previous = BuildArrow(-1, 38, "上一个道具");
            Next = BuildArrow(1, 486, "下一个道具");
            for (int i = 0; i < entries.Length; i++) BuildEntry(i);

            var artBox = Rect(book, "Illustrated specimen", new Rect(53, 228, 171, 171));
            illustration = artBox.gameObject.AddComponent<CanvasGroup>();
            medallionSprite = PrintMedallion();
            medallion = Art(artBox, "Printed medallion", new Rect(0, 0, 171, 171), medallionSprite);
            featured = Art(artBox, "Featured device", new Rect(23, 23, 125, 125), null);
            name = style.Text(book, "", new Rect(245, 240, 258, 58), 33, Cocoa, TextAnchor.MiddleLeft, true);
            note = style.Text(book, "", new Rect(246, 306, 251, 67), 22, Faded, TextAnchor.UpperLeft);
            note.horizontalOverflow = HorizontalWrapMode.Wrap;
            note.lineSpacing = 1.1f;

            style.Surface(book, "Table top rule", new Rect(48, 420, 463, 2), Rule);
            style.Surface(book, "Header baseline", new Rect(48, 461, 463, 1.5f), Rule);
            tierHeading = style.Text(book, "等级", new Rect(51, 425, 115, 34), 20, Faded, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < headings.Length; i++)
                headings[i] = style.Text(book, "", new Rect(0, 425, 80, 34), 19, Faded, bold: true);
            for (int i = 0; i < tiers.Length; i++) BuildTier(i);
            book.gameObject.SetActive(false);
        }

        void DrawBinding()
        {
            style.Surface(book, "Book shadow", new Rect(0, 15, 544, 645), new Color(.12f, .06f, .035f, .4f));
            style.Surface(book, "Cocoa cover", new Rect(0, 0, 544, 650), Cocoa);
            style.Surface(book, "Caramel cover", new Rect(4, 4, 536, 642), BurntSugar);
            style.Surface(book, "Page edges", new Rect(26, 10, 508, 629), Crust);
            style.Surface(book, "Second sheet", new Rect(27, 10, 504, 625), Gilding);
            style.Surface(book, "Recipe paper", new Rect(29, 10, 501, 620), Sheet);
            style.Surface(book, "Paper near binding", new Rect(30, 18, 8, 601), Hex(0xE6C28E));
            for (int y = 62; y < 622; y += 121)
            {
                style.Surface(book, "Binding hole", new Rect(25, y - 3, 16, 18), Cocoa);
                style.Surface(book, "Copper loop", new Rect(9, y, 29, 11), Crust);
                style.Surface(book, "Copper highlight", new Rect(10, y + 1, 24, 3), Gilding);
            }
        }

        void BuildEntry(int index)
        {
            var button = style.Button(strip, Tabs[index], new Rect(index * TabSpacing, 0, TabWidth, TabHeight), Washes[index],
                () => Select(index), flat: true);
            var icon = Art(button.transform, "Indexed device", new Rect(9, 7, 56, 56), null);
            var label = style.Text(button.transform, Tabs[index], new Rect(0, 62, TabWidth, 26), 21, Faded, bold: true);
            var mark = style.Surface(button.transform, "Index ink", new Rect(7, 92, TabWidth - 14, 5), Forest);
            entries[index] = new Entry { Button = button, Icon = icon, Name = label, Bookmark = mark };
        }

        Button BuildArrow(int direction, float x, string label)
        {
            var button = style.Button(book, label, new Rect(x, 116, 37, 66), Gilding, () => Step(direction), flat: true);
            var chevron = Rect(button.transform, "Ink chevron", new Rect(7, 19, 23, 24));
            chevron.localEulerAngles = new Vector3(0, 0, direction < 0 ? 180 : 0);
            var upper = style.Surface(chevron, "Upper stroke", new Rect(5, 6, 14, 5), Cocoa);
            var lower = style.Surface(chevron, "Lower stroke", new Rect(5, 13, 14, 5), Cocoa);
            upper.rectTransform.localEulerAngles = new Vector3(0, 0, -45);
            lower.rectTransform.localEulerAngles = new Vector3(0, 0, 45);
            return button;
        }

        void BuildTier(int index)
        {
            var row = Rect(book, "Recipe tier " + (index + 1), new Rect(48, 468, 463, 38));
            style.Surface(row, "Pencil rule", new Rect(0, 37, 463, 1), Gilding);
            var tier = new Tier
            {
                Row = row,
                Icon = Art(row, "Tier device", new Rect(2, 3, 32, 32), null),
                Name = style.Text(row, "", new Rect(42, 0, 106, 38), 19, Cocoa, TextAnchor.MiddleLeft, true),
                Locked = style.Text(row, "未解锁", new Rect(151, 0, 312, 38), 19, Faded)
            };
            for (int i = 0; i < tier.Values.Length; i++)
                tier.Values[i] = style.Text(row, "", new Rect(0, 0, 75, 38), 20, Cocoa);
            tiers[index] = tier;
        }

        internal void SetOpen(bool open)
        {
            if (open == book.gameObject.activeSelf) return;
            book.gameObject.SetActive(open);
            if (!open) return;
            if (selection < 0)
            {
                selection = 0;
                for (int i = 0; i < entries.Length; i++)
                {
                    if (game.UnlockedLevel((Snack)(i + 1)) == 0) continue;
                    selection = i;
                    break;
                }
            }
            opening = 0;
            bookInk.alpha = .2f;
            book.localScale = Vector3.one * .97f;
            index.Reveal(selection, immediately: true);
            DrawPage();
        }

        void Step(int count) => Select(Mathf.Clamp(selection + count, 0, entries.Length - 1));

        void Select(int index)
        {
            if (selection == index) return;
            selection = index;
            illustrationTime = 0;
            this.index.Reveal(index);
            DrawPage();
        }

        void DrawPage()
        {
            Previous.interactable = selection > 0;
            Next.interactable = selection + 1 < entries.Length;
            for (int i = 0; i < entries.Length; i++)
            {
                var kind = (Snack)(i + 1);
                int level = game.UnlockedLevel(kind);
                bool selected = i == selection;
                var entry = entries[i];
                entry.Button.targetGraphic.color = selected ? Washes[i] : Sheet;
                entry.Icon.sprite = art.Tile(new Tile(kind, level));
                entry.Icon.color = level > 0 || kind == Snack.SwapBox ? Color.white : Uncollected;
                entry.Name.color = selected ? Cocoa : Faded;
                entry.Bookmark.enabled = selected;
            }

            var selectedKind = (Snack)(selection + 1);
            int highest = game.UnlockedLevel(selectedKind);
            bool chest = selectedKind == Snack.SwapBox;
            featured.sprite = art.Tile(new Tile(selectedKind, highest));
            featured.color = highest > 0 || chest ? Color.white : Uncollected;
            medallion.color = Washes[selection];
            name.text = Names[selection];
            note.text = highest > 0 || chest ? Notes[selection] : "合成后收录。";
            tierHeading.text = chest ? "宝箱" : "等级";

            string[] labels = Headings[selection];
            float columnWidth = 315f / labels.Length;
            for (int i = 0; i < headings.Length; i++)
            {
                headings[i].enabled = i < labels.Length;
                if (i >= labels.Length) continue;
                headings[i].text = labels[i];
                PlaceUiRect(headings[i].rectTransform, new Rect(196 + i * columnWidth, 425, columnWidth, 34));
            }

            for (int i = 0; i < tiers.Length; i++)
            {
                var tier = tiers[i];
                bool show = chest || i < Tile.MaxLevel;
                tier.Row.gameObject.SetActive(show);
                if (!show) continue;
                PlaceUiRect(tier.Row, new Rect(48, 466 + i * (chest ? 38 : 47), 463, 38));
                int level = chest ? i : i + 1;
                bool found = level <= highest;
                var tile = new Tile(selectedKind, found ? level : 0);
                tier.Name.text = chest ? ChestTiers[level] : $"等级 {level}";
                tier.Icon.sprite = art.Tile(tile);
                tier.Icon.color = found ? Color.white : Uncollected;
                tier.Locked.enabled = !found;
                string[] values = found ? ReadValues(tile) : null;
                for (int column = 0; column < tier.Values.Length; column++)
                {
                    var label = tier.Values[column];
                    label.enabled = found && column < values.Length;
                    if (!label.enabled) continue;
                    label.text = values[column];
                    PlaceUiRect(label.rectTransform, new Rect(148 + column * columnWidth, 0, columnWidth, 38));
                }
            }
        }

        string[] ReadValues(Tile tile)
        {
            if (tile.Kind == Snack.SwapBox)
                return new[] { tile.ChestMoves > 0 ? $"+{tile.ChestMoves} 步" : "三合一" };
            DeviceStats stats = game.Level.BaseStats(tile);
            return tile.Kind switch
            {
                Snack.Seed => new[] { $"{stats.Damage:g}", $"{stats.Range:g} 格", $"{stats.Interval:g} 秒" },
                Snack.Cookie => new[] { $"{stats.Damage:g}", $"{stats.Range:g} 格", $"{stats.Splash:g} 格", $"{stats.Interval:g} 秒" },
                Snack.Jelly => new[] { $"{stats.Slow * 100:0}%", $"{stats.AreaRadius:g} 格" },
                _ => new[] { $"{stats.Durability:g}" }
            };
        }

        internal void Tick(float delta)
        {
            if (!book.gameObject.activeInHierarchy) return;
            index.Tick(delta);
            if (opening < 1)
            {
                opening = Mathf.MoveTowards(opening, 1, delta * 7);
                float ease = 1 - (1 - opening) * (1 - opening);
                bookInk.alpha = Mathf.Lerp(.2f, 1, ease);
                book.localScale = Vector3.one * Mathf.Lerp(.97f, 1, ease);
            }
            if (illustrationTime < 1)
            {
                illustrationTime = Mathf.MoveTowards(illustrationTime, 1, delta * 7);
                illustration.alpha = Mathf.Lerp(.75f, 1, illustrationTime);
                featured.rectTransform.localScale = Vector3.one * Mathf.Lerp(.94f, 1, illustrationTime);
            }
        }

        // Baked outline and dotted ink on the illustration plate.
        static Sprite PrintMedallion()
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
            { name = "Catalogue print", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f);
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        internal void Dispose()
        {
            Object.Destroy(medallionSprite.texture);
            Object.Destroy(medallionSprite);
        }
    }

    internal sealed class HoardCatalogueIndex : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        const float SwipeThreshold = 29;
        RectTransform viewport, strip;
        System.Action<int> step;
        float spacing, tabWidth, target, pressOffset;
        int? pointer;

        float MaxOffset => Mathf.Max(0, strip.rect.width - viewport.rect.width);
        float Offset
        {
            get => -strip.anchoredPosition.x;
            set => strip.anchoredPosition = new Vector2(-value, 0);
        }

        internal void Configure(RectTransform content, float spacing, float tabWidth, System.Action<int> step)
        {
            viewport = (RectTransform)transform;
            strip = content;
            this.spacing = spacing;
            this.tabWidth = tabWidth;
            this.step = step;
        }

        internal void Reveal(int selection, bool immediately = false)
        {
            target = Mathf.Clamp(selection * spacing + (tabWidth - viewport.rect.width) * .5f, 0, MaxOffset);
            if (immediately)
            {
                pointer = null;
                Offset = target;
            }
        }

        internal void Tick(float delta)
        {
            if (pointer.HasValue || Offset == target) return;
            float next = Mathf.Lerp(Offset, target, 1 - Mathf.Exp(-22 * delta));
            Offset = Mathf.Abs(next - target) < .2f ? target : next;
        }

        public void OnBeginDrag(PointerEventData data)
        {
            if (pointer.HasValue || data.button != PointerEventData.InputButton.Left) return;
            Vector2 distance = Travel(data);
            if (Mathf.Abs(distance.x) <= Mathf.Abs(distance.y)) return;
            pointer = data.pointerId;
            pressOffset = Offset;
            OnDrag(data);
        }

        public void OnDrag(PointerEventData data)
        {
            if (pointer != data.pointerId) return;
            float position = pressOffset - Travel(data).x;
            float bounded = Mathf.Clamp(position, 0, MaxOffset);
            Offset = bounded + Mathf.Clamp((position - bounded) * .12f, -12, 12);
        }

        public void OnEndDrag(PointerEventData data)
        {
            if (pointer != data.pointerId) return;
            pointer = null;
            float distance = -Travel(data).x;
            if (Mathf.Abs(distance) < SwipeThreshold) return;
            int count = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(distance) / spacing));
            step(distance < 0 ? -count : count);
        }

        Vector2 Travel(PointerEventData data)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, data.pressPosition, data.pressEventCamera, out var start);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, data.position, data.pressEventCamera, out var end);
            return end - start;
        }
    }
}
