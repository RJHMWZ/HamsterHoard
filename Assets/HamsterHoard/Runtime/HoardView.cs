using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HamsterHoard
{
    [Serializable] public sealed class BoardTileView
    {
        public Image Icon, Outline, Health, Well;
    }

    [Serializable] public sealed class LaneView
    {
        public Image Plate;
        public Text Number;
        public Image[] Icons;
        public Text[] Counts;
    }

    [Serializable] public sealed class PerkView
    {
        public Button Button;
        public Image Icon;
        public Text Title, Detail;
    }

    public sealed class HoardView : MonoBehaviour
    {
        public const float Width = 600, Height = 1120, Pitch = 80;
        public const float BoardX = 60, BoardY = 253;
        static readonly Color Plum = Hex(0x4B3238), Soft = Hex(0xF3DEC1), Orange = Hex(0xF1A052);
        static readonly Color Mint = Hex(0xCDE8C8), Green = Hex(0x376958), Rose = Hex(0xB95057);
        static readonly Color[] SnackColors = { Color.white, Hex(0x5DB799), Hex(0xE98E52), Hex(0xE97CA9),
            Hex(0xBC865B), Hex(0xE4A44B) };
        static readonly string[] Names = { "", "瓜子", "曲奇", "果冻", "核桃", "星星糖" };
        static readonly string[] Devices = { "", "瓜子连发器", "曲奇投手", "果冻喷头", "核桃壳路障" };
        static readonly string[] PerkNames = { "再囤一口", "巨型瓜子", "曲奇碎一地", "超黏果冻", "双层核桃壳", "私房零食" };
        static readonly string[] Details = { "每波基础交换次数 +1", "瓜子连发器伤害 +25%", "曲奇溅射半径 +0.5 格",
            "减速持续时间 +50%", "核桃壳路障最大耐久 +50%", "立即回复 4 点库存，上限 12" };
        static readonly Snack[] PerkIcons = { Snack.Star, Snack.Seed, Snack.Cookie, Snack.Jelly, Snack.Walnut, Snack.Cookie };

        public HoardVisuals Art;
        public RectTransform Safe, Stage, EffectsRoot, BattleRoot;
        public BoardTileView[] Tiles;
        public LaneView[] Lanes;
        public PerkView[] Cards;
        public Image JarFill, Hamster, Jar, Backdrop, Cabinet;
        public Image[] Panels;
        public Text WaveLabel, WaveName, Stock, Swaps, Status, Hint, Footer, StartLabel, Pop, ForecastLabel, ForecastHint;
        public Text ModalTitle, ModalBody;
        public GameObject Overlay, CardPanel, MenuPanel;
        public Button StartBattle, Pause, Skip, Continue, Restart, Replay;
        public Image[] GuestIcons, GuestHealth, GuestShadows, Shots, Particles;
        public float Clock { get; private set; }
        Rect previousSafe;
        Vector2Int previousScreen;
        HoardGame game;
        float hugUntil, popUntil;
        Vector2 hamsterRest;
        float hugProgress;
        readonly List<Effect> effects = new List<Effect>();
        readonly List<Guest> depthOrder = new List<Guest>();
        readonly float[] bounce = new float[HoardBoard.Count];

        sealed class Effect
        {
            public Image Image;
            public Vector2 From, To;
            public float Start, Duration, ScaleFrom, ScaleTo, Spin;
            public bool Fade;
        }

        public static Color Hex(int value) => new Color32((byte)(value >> 16), (byte)(value >> 8), (byte)value, 255);

        public void Wire(HoardGame controller)
        {
            game = controller;
            hamsterRest = Hamster.rectTransform.anchoredPosition;
            SetSprite(Backdrop, Art.Backdrop);
            if (Backdrop.TryGetComponent(out AspectRatioFitter backdropFit) && Art.Backdrop)
                backdropFit.aspectRatio = Art.Backdrop.rect.width / Art.Backdrop.rect.height;
            if (Cabinet) SetSprite(Cabinet, Art.Cabinet);
            SetSprite(Jar, Art.Jar);
            SetSprite(JarFill, Art.JarFill);
            foreach (Image image in Panels) image.sprite = Art.Panel;
            foreach (BoardTileView tile in Tiles)
            {
                tile.Outline.sprite = Art.Outline;
                if (tile.Well && Art.RecessedWell) tile.Well.sprite = Art.RecessedWell;
            }
            foreach (LaneView lane in Lanes)
                if (Art.LaneGate) lane.Plate.sprite = Art.LaneGate;
            foreach (Image shadow in GuestShadows) SetSprite(shadow, Art.ContactShadow);
            StartBattle.onClick.AddListener(game.BeginBattle);
            Pause.onClick.AddListener(game.TogglePause);
            Continue.onClick.AddListener(game.TogglePause);
            Skip.onClick.AddListener(game.SkipGuide);
            Restart.onClick.AddListener(() => game.Restart(false));
            Replay.onClick.AddListener(() => game.Restart(true));
            for (int i = 0; i < Cards.Length; i++)
            {
                int index = i;
                Cards[i].Button.onClick.AddListener(() => game.Choose(index));
            }
            FitSafeArea();
        }

        void LateUpdate() => FitSafeArea();

        void FitSafeArea()
        {
            Rect safe = Screen.safeArea;
            var size = new Vector2Int(Screen.width, Screen.height);
            if (size.x == 0 || size.y == 0 || safe.width <= 0 || safe.height <= 0) return;
            if (size == previousScreen && safe == previousSafe) return;
            previousScreen = size;
            previousSafe = safe;
            Safe.anchorMin = new Vector2(safe.xMin / size.x, safe.yMin / size.y);
            Safe.anchorMax = new Vector2(safe.xMax / size.x, safe.yMax / size.y);
            Safe.offsetMin = Safe.offsetMax = Vector2.zero;

            // The root CanvasScaler already fits the whole screen, including in Edit Mode.
            float screenScale = Mathf.Min(size.x / Width, size.y / Height);
            float safeScale = Mathf.Min(safe.width / Width, safe.height / Height);
            Stage.localScale = Vector3.one * (safeScale / screenScale);
        }

        public void ResetView()
        {
            Clock = hugUntil = popUntil = hugProgress = 0;
            Hamster.rectTransform.anchoredPosition = hamsterRest;
            effects.Clear();
            Array.Clear(bounce, 0, bounce.Length);
            foreach (Image image in Particles) image.gameObject.SetActive(false);
            SetSprite(Hamster, Art.Hamster);
            Hamster.rectTransform.localScale = Vector3.one;
            Pop.gameObject.SetActive(false);
            ClearBattle();
        }

        public void DrawBoard(HoardBoard board)
        {
            for (int i = 0; i < Tiles.Length; i++)
            {
                Tile tile = board[Cell.FromIndex(i)];
                SetSprite(Tiles[i].Icon, Art.Tile(tile));
                Tiles[i].Icon.color = Color.white;
                Tiles[i].Icon.rectTransform.localScale = Vector3.one;
            }
        }

        public void ShowHighlights(HoardGame state, Cell? source = null, Cell? target = null)
        {
            Cell? inspection = state.CanInteract && !source.HasValue ? state.Selected : null;
            Tile selectedTile = inspection.HasValue ? state.Board[inspection.Value] : default;
            float range = selectedTile.Level > 0 ? state.Level.Stats(selectedTile, state.Perks).Range : 0;
            for (int i = 0; i < Tiles.Length; i++)
            {
                Cell cell = Cell.FromIndex(i);
                Image outline = Tiles[i].Outline;
                Color color = Color.clear;
                if (state.CanInteract)
                {
                    if (range > 0 && Mathf.Abs(cell.Row - inspection.Value.Row) <= range)
                    {
                        int laneDistance = Mathf.Abs(cell.Col - inspection.Value.Col);
                        Color coverage = Green;
                        coverage.a = laneDistance == 0 ? .45f : .26f;
                        if (laneDistance == 0 || laneDistance == 1 && selectedTile.Kind == Snack.Seed && selectedTile.Level == 3)
                            color = coverage;
                    }
                    if (state.Selected.HasValue && state.Selected.Value.Equals(cell)) color = Hex(0xEA8A38);
                    if (source.HasValue && source.Value.Equals(cell)) color = Hex(0xEA8A38);
                    if (target.HasValue && target.Value.Equals(cell) && (!source.HasValue || !source.Value.Equals(cell)))
                        color = state.Board.CanSwap(source.Value, cell) ? Green : Rose;
                    if (color.a == 0 && (state.Guide == 1 || state.Guide == 2))
                    {
                        Cell a = state.Guide == 1 ? HoardBoard.GuideSource : HoardBoard.GuideTarget;
                        Cell b = state.Guide == 1 ? HoardBoard.GuideTarget : HoardBoard.GuideMove;
                        if (a.Equals(cell)) color = Hex(0xEA8A38);
                        if (b.Equals(cell)) color = Hex(0x67A48D);
                    }
                }
                outline.enabled = color.a > 0;
                outline.color = color;
            }
        }

        public void DrawHud(HoardGame state)
        {
            WaveLabel.text = $"第 {state.WaveIndex + 1} / {state.Level.Waves.Length} 波";
            WaveName.text = state.Wave.Name;
            Stock.text = $"{state.Stock} / {state.Level.JarCapacity}";
            Stock.color = state.Stock <= 4 ? Rose : Plum;
            JarFill.fillAmount = (float)state.Stock / state.Level.JarCapacity;
            Swaps.text = state.Phase == HoardPhase.Battle ? "防守中" : $"{state.Swaps} 步";
            Pause.interactable = state.Phase != HoardPhase.Won && state.Phase != HoardPhase.Lost;
            Skip.gameObject.SetActive(state.Guide > 0 && state.CanInteract);
            StartBattle.interactable = state.CanInteract && state.Guide != 1 && state.Guide != 2;
            StartLabel.text = state.Phase == HoardPhase.Battle ? "守住罐子！" : "开饭！";
            Hint.text = HintFor(state);
            Footer.text = $"最高守住 {state.Record} 波";
            Status.text = StatusFor(state);
            StartLabel.color = StartBattle.interactable ? Plum : Hex(0x805641);
            ForecastLabel.text = state.Phase == HoardPhase.Battle ? "本波来客" : "来客预告";
            Forecast(state.Wave);
            bool over = state.Phase == HoardPhase.Won || state.Phase == HoardPhase.Lost;
            bool pick = state.Phase == HoardPhase.Perk && !state.Paused;
            Overlay.SetActive(state.Paused || over || pick);
            CardPanel.SetActive(pick);
            MenuPanel.SetActive(!pick);
            Continue.gameObject.SetActive(state.Paused);
            if (state.Paused) { ModalTitle.text = "歇一会儿"; ModalBody.text = "零食罐和货架都在等你。"; }
            else if (pick)
            {
                ModalTitle.text = "仓鼠的新点子";
                ModalBody.text = "选一项强化，效果持续到本局结束。";
                for (int i = 0; i < Cards.Length; i++)
                {
                    Perk perk = state.Hand[i];
                    int p = (int)perk;
                    SetSprite(Cards[i].Icon, Art.Family(PerkIcons[p]).Snack);
                    Cards[i].Title.text = PerkNames[p];
                    Cards[i].Detail.text = perk == Perk.Restore
                        ? $"立即回复 4 点库存，上限 {state.Level.JarCapacity}" : Details[p];
                }
            }
            else if (over)
            {
                ModalTitle.text = state.Phase == HoardPhase.Won ? "囤货大成功！" : "零食被搬空了";
                ModalBody.text = state.Phase == HoardPhase.Won
                    ? $"守住了全部 {state.Level.Waves.Length} 波，还剩 {state.Stock} 点零食。"
                    : $"第 {state.WaveIndex + 1} 波失守。下次试试把装置分到不同通道。";
            }
        }

        string StatusFor(HoardGame state)
        {
            if (state.Selected.HasValue && state.CanInteract)
            {
                Tile tile = state.Board[state.Selected.Value];
                if (tile.Level == 0) return tile.Kind == Snack.Star ? "星星糖 · 三连加 1 步，每波最多加 2 步"
                    : $"{Names[(int)tile.Kind]} · 三连制作{Devices[(int)tile.Kind]}";
                DeviceStats s = state.Level.Stats(tile, state.Perks);
                string title = $"{Devices[(int)tile.Kind]} {tile.Level} 级";
                switch (tile.Kind)
                {
                    case Snack.Walnut: return $"{title} · 耐久 {s.Durability:0.#}";
                    case Snack.Cookie: return $"{title} · 伤害 {s.Damage:0.#} · 溅射 {s.Splash:0.#} 格 · 射程 {s.Range:0.#} 格";
                    case Snack.Jelly: return $"{title} · 减速 {s.Slow:P0} / {s.Duration:0.#} 秒 · 射程 {s.Range:0.#} 格";
                    default: return $"{title} · 伤害 {s.Damage:0.#} · 射程 {s.Range:0.#} 格";
                }
            }
            if (!string.IsNullOrEmpty(state.Notice)) return state.Notice;
            if (state.Phase == HoardPhase.Battle) return "装置自动攻击，守好大零食罐";
            if (state.CanInteract) return "点按或拖动相邻格，三连可造装置";
            return "整理零食架中…";
        }

        static string HintFor(HoardGame state)
        {
            switch (state.Guide)
            {
                case 1: return "① 把橙框瓜子换到绿框，凑成三连";
                case 2: return "② 把连发器向右挪到第 4 条通道";
                case 3: return "③ 看第 4 条通道的预告，点击「开饭！」";
            }
            if (state.Phase == HoardPhase.Battle) return "防守中 · 可暂停观察";
            if (state.CanInteract)
            {
                var names = new List<string>();
                for (int i = 0; i < PerkNames.Length; i++)
                    if (state.Perks.Has((Perk)i)) names.Add(PerkNames[i]);
                return names.Count > 0 ? "已选 · " + string.Join(" / ", names) : "通道编号从左至右，敌人从上方进入";
            }
            return "";
        }

        readonly int[,] forecast = new int[HoardBoard.Cols, 4];
        readonly int[] summons = new int[HoardBoard.Cols];
        Wave shownWave;

        void Forecast(Wave wave)
        {
            if (shownWave == wave) return;
            shownWave = wave;
            Array.Clear(forecast, 0, forecast.Length);
            Array.Clear(summons, 0, summons.Length);
            foreach (Arrival arrival in wave.Arrivals)
            {
                forecast[arrival.Lane, (int)arrival.Kind] += arrival.Count;
                if (arrival.Kind != Neighbor.Raccoon) continue;
                if (arrival.Lane > 0) summons[arrival.Lane - 1] += arrival.Count;
                if (arrival.Lane + 1 < Lanes.Length) summons[arrival.Lane + 1] += arrival.Count;
            }
            ForecastHint.text = Array.Exists(summons, count => count > 0) ? "↓  橙色通道可能有援兵" : "↓  从这里进场";
            for (int lane = 0; lane < Lanes.Length; lane++)
            {
                LaneView view = Lanes[lane];
                int slot = 0;
                bool boss = forecast[lane, (int)Neighbor.Raccoon] > 0;
                bool warned = summons[lane] > 0;
                view.Plate.color = boss ? Hex(0xD99AA5) : warned ? Hex(0xF3B777) : Soft;
                for (int n = 0; n < 4; n++)
                {
                    int count = forecast[lane, n];
                    bool backup = n == 0 && warned;
                    if (count == 0 && !backup) continue;
                    SetSprite(view.Icons[slot], Art.Enemy((Neighbor)n));
                    view.Icons[slot].gameObject.SetActive(true);
                    view.Counts[slot].text = backup ? (count > 0 ? $"{count}+{summons[lane]}" : $"+{summons[lane]}")
                        : n == 3 && count == 1 ? "王" : $"×{count}";
                    slot++;
                }
                if (slot > 0 && !boss && !warned) view.Plate.color = Mint;
                view.Number.color = slot == 0 ? Hex(0x866757) : Plum;
                for (int i = 0; i < slot; i++)
                {
                    float x = BoardX + lane * Pitch;
                    Image icon = view.Icons[i];
                    Text count = view.Counts[i];
                    if (slot == 1)
                    {
                        Place(icon.rectTransform, x + 23, 208, 27, 30);
                        Place(count.rectTransform, x + 49, 210, 26, 26);
                        count.fontSize = 15;
                    }
                    else
                    {
                        float y = 206 + i % 2 * 19;
                        bool compact = slot > 2;
                        float left = x + (compact ? 18 + i / 2 * 29 : 23);
                        float size = compact ? 14 : 19;
                        Place(icon.rectTransform, left, y, size, 19);
                        Place(count.rectTransform, left + size, y, compact ? 17 : 24, 19);
                        count.fontSize = compact ? 10 : 12;
                    }
                }
                for (; slot < 4; slot++)
                {
                    view.Icons[slot].gameObject.SetActive(false);
                    view.Counts[slot].text = "";
                }
            }
        }

        static void Place(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
        }

        static Vector2 Position(float col, float row) =>
            new Vector2(BoardX + Pitch * (col + .5f), -BoardY - Pitch * (row + .5f));
        static Vector2 Position(Cell cell) => Position(cell.Col, cell.Row);

        public void AnimateSwap(Cell a, Cell b, Tile oldA, Tile oldB)
        {
            Tiles[a.Index].Icon.enabled = Tiles[b.Index].Icon.enabled = false;
            Animate(Art.Tile(oldA), Position(a), Position(b), 64, .16f, 1, 1);
            Animate(Art.Tile(oldB), Position(b), Position(a), 64, .16f, 1, 1);
        }

        public void AnimateMerges(List<Merge> matches, int round)
        {
            foreach (Merge match in matches)
            {
                foreach (Cell cell in match.Cells)
                {
                    Tiles[cell.Index].Icon.enabled = false;
                    Animate(Art.Tile(match.Ingredient), Position(cell), Position(match.Origin), 64, .22f, 1, .26f, 24);
                }
                Burst(match.Ingredient.Kind, Position(match.Origin), round > 1 ? 8 : 4);
            }
        }

        public void AnimateProducts(List<Merge> matches, List<Cell> filled)
        {
            foreach (Cell cell in filled) bounce[cell.Index] = .19f;
            if (matches == null) return;
            foreach (Merge match in matches)
            {
                bounce[match.Origin.Index] = .36f;
                if (match.Ingredient.Kind != Snack.Star) continue;
                Animate(Art.Spark, Position(match.Origin), Position(match.Origin) + new Vector2(0, 42), 44, .34f, .8f, .2f, 40, true);
            }
        }

        public void DrawBattle(HoardBattle battle)
        {
            depthOrder.Clear();
            foreach (Guest guest in battle.Guests)
                if (guest.Alive) depthOrder.Add(guest);
            depthOrder.Sort(CompareDepth);
            int index = 0;
            foreach (Guest guest in depthOrder)
            {
                if (index == GuestIcons.Length) break;
                Image icon = GuestIcons[index], health = GuestHealth[index];
                icon.gameObject.SetActive(true);
                SetSprite(icon, Art.Enemy(guest.Kind));
                health.gameObject.SetActive(true);
                health.fillAmount = Mathf.Clamp01(guest.Health / guest.MaxHealth);
                health.color = guest.Slow > 0 ? Hex(0xDC70AE) : Hex(0x6DB491);
                Vector2 position = Position(guest.Lane, guest.Y);
                float step = (1 + Mathf.Sin(battle.Time * 13 + guest.Order)) * 2.6f;
                icon.rectTransform.anchoredPosition = position + Vector2.up * (6 + step);
                float size = guest.Kind == Neighbor.Raccoon ? 102 : guest.Kind == Neighbor.Turtle ? 77 : 68;
                size *= Mathf.Lerp(.93f, 1.06f, guest.Y / HoardBoard.Rows);
                icon.rectTransform.sizeDelta = Vector2.one * size;
                float squash = guest.HitPulse > 0 ? Mathf.Sin(guest.HitPulse / .19f * Mathf.PI) * .26f : 0;
                icon.rectTransform.localScale = new Vector3(1 + squash, 1 - squash, 1);
                health.rectTransform.anchoredPosition = position + new Vector2(0, size * .52f);
                if (index < GuestShadows.Length)
                {
                    Image shadow = GuestShadows[index];
                    shadow.gameObject.SetActive(true);
                    shadow.rectTransform.anchoredPosition = position + Vector2.down * 2;
                    shadow.rectTransform.sizeDelta = Vector2.one * (size * 1.1f - step);
                    shadow.color = new Color(1, 1, 1, .9f - step * .035f);
                }
                index++;
            }
            for (; index < GuestIcons.Length; index++)
            {
                if (!GuestIcons[index].gameObject.activeSelf) break;
                GuestIcons[index].gameObject.SetActive(false);
                GuestHealth[index].gameObject.SetActive(false);
                if (index < GuestShadows.Length) GuestShadows[index].gameObject.SetActive(false);
            }

            index = 0;
            foreach (Shot shot in battle.Shots)
            {
                if (index == Shots.Length) break;
                Image icon = Shots[index++];
                icon.gameObject.SetActive(true);
                SetSprite(icon, Art.Family(shot.Kind).Projectile);
                float progress = Mathf.Clamp01(shot.Traveled / Mathf.Max(.05f, shot.LaunchDistance));
                float arc = shot.Kind == Snack.Cookie ? Mathf.Sin(progress * Mathf.PI) * 20 : 0;
                icon.rectTransform.anchoredPosition = Position(shot.X, shot.Y) + Vector2.up * arc;
                float size = shot.Kind == Snack.Cookie ? 32 : shot.Kind == Snack.Jelly ? 28 : 22;
                icon.rectTransform.sizeDelta = Vector2.one * size;
                icon.rectTransform.localEulerAngles = Vector3.forward * (shot.Kind == Snack.Cookie ? battle.Time * 410 : 0);
            }
            for (; index < Shots.Length; index++)
            {
                if (!Shots[index].gameObject.activeSelf) break;
                Shots[index].gameObject.SetActive(false);
            }
            for (int i = 0; i < Tiles.Length; i++)
            {
                Cell cell = Cell.FromIndex(i);
                Tile tile = game.Board[cell];
                Image bar = Tiles[i].Health;
                bar.enabled = tile.Kind == Snack.Walnut && tile.Level > 0;
                if (bar.enabled) bar.fillAmount = Mathf.Clamp01(battle.Durability(cell) / game.Level.Stats(tile, game.Perks).Durability);
            }
        }

        public void ClearBattle()
        {
            foreach (Image image in GuestIcons) image.gameObject.SetActive(false);
            foreach (Image image in GuestHealth) image.gameObject.SetActive(false);
            foreach (Image image in GuestShadows) image.gameObject.SetActive(false);
            foreach (Image image in Shots) image.gameObject.SetActive(false);
            foreach (BoardTileView tile in Tiles) tile.Health.enabled = false;
        }

        static int CompareDepth(Guest a, Guest b)
        {
            int byRow = a.Y.CompareTo(b.Y);
            return byRow == 0 ? a.Order.CompareTo(b.Order) : byRow;
        }

        public void Fire(Cell cell) => bounce[cell.Index] = .13f;
        public void Impact(Snack kind, float x, float y) => Burst(kind, Position(x, y), kind == Snack.Cookie ? 7 : 3);

        void Burst(Snack kind, Vector2 position, int amount)
        {
            Sprite sprite = Art.Family(kind).Impact;
            for (int i = 0; i < amount; i++)
            {
                float angle = (i * 2.39996f + Clock * 7);
                Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (17 + i * 3);
                Image image = Animate(sprite ? sprite : Art.Spark, position, position + offset, 12 + i % 3 * 3,
                    .27f + i * .012f, 1, .3f, 150, true);
                if (image) image.color = SnackColors[(int)kind];
            }
        }

        public void Theft(int amount)
        {
            hugUntil = Clock + .7f;
            popUntil = Clock + .95f;
            Pop.text = $"−{amount}";
            Pop.gameObject.SetActive(true);
        }

        public void TickEffects(float delta)
        {
            Clock += delta;
            for (int i = effects.Count - 1; i >= 0; i--)
            {
                Effect fx = effects[i];
                float t = Mathf.Clamp01((Clock - fx.Start) / fx.Duration);
                if (t >= 1)
                {
                    fx.Image.gameObject.SetActive(false);
                    effects.RemoveAt(i);
                    continue;
                }
                float ease = 1 - (1 - t) * (1 - t);
                RectTransform rt = fx.Image.rectTransform;
                rt.anchoredPosition = Vector2.LerpUnclamped(fx.From, fx.To, ease);
                rt.localScale = Vector3.one * Mathf.Lerp(fx.ScaleFrom, fx.ScaleTo, ease);
                rt.localEulerAngles = Vector3.forward * (t * fx.Spin);
                if (fx.Fade)
                {
                    Color color = fx.Image.color;
                    color.a = 1 - t;
                    fx.Image.color = color;
                }
            }
            for (int i = 0; i < Tiles.Length; i++)
            {
                if (bounce[i] <= 0) continue;
                bounce[i] = Mathf.Max(0, bounce[i] - delta);
                float factor = 1 + Mathf.Sin(bounce[i] * 14) * .18f;
                Tiles[i].Icon.rectTransform.localScale = Vector3.one * factor;
            }
            bool hugging = Clock < hugUntil;
            hugProgress = Mathf.MoveTowards(hugProgress, hugging ? 1 : 0, delta * 10);
            Hamster.rectTransform.anchoredPosition = hamsterRest + new Vector2(26 * hugProgress, 6 * hugProgress);
            SetSprite(Hamster, hugging && Art.HamsterHug ? Art.HamsterHug : Art.Hamster);
            Hamster.rectTransform.localScale = hugging ? new Vector3(1.05f, .9f + .1f * Mathf.Sin(Clock * 20), 1)
                : new Vector3(1, 1 + Mathf.Sin(Clock * 2.9f) * .022f, 1);
            Pop.gameObject.SetActive(Clock < popUntil);
            if (Pop.gameObject.activeSelf)
                Pop.rectTransform.anchoredPosition = new Vector2(477, -864 + (1 - (popUntil - Clock) / .95f) * 30);
        }

        Image Animate(Sprite sprite, Vector2 from, Vector2 to, float size, float duration,
            float scaleFrom, float scaleTo, float spin = 0, bool fade = false)
        {
            foreach (Image image in Particles)
            {
                if (image.gameObject.activeSelf) continue;
                image.gameObject.SetActive(true);
                SetSprite(image, sprite);
                image.color = Color.white;
                RectTransform rt = image.rectTransform;
                rt.sizeDelta = Vector2.one * size;
                rt.anchoredPosition = from;
                rt.localScale = Vector3.one * scaleFrom;
                rt.localEulerAngles = Vector3.zero;
                effects.Add(new Effect { Image = image, From = from, To = to, Start = Clock, Duration = duration,
                    ScaleFrom = scaleFrom, ScaleTo = scaleTo, Spin = spin, Fade = fade });
                return image;
            }
            return null;
        }

        static void SetSprite(Image image, Sprite sprite) { image.enabled = sprite; image.sprite = sprite; }
    }
}
