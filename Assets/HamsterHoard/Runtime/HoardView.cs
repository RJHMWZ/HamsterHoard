using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HamsterHoard
{
    [Serializable] public sealed class LaneView
    {
        public Image Arrow, Trace;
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
        public const float BoardX = 60, BoardY = 225;
        static readonly Vector2 JarFront = new Vector2(300, -922);
        static readonly Color Ink = Hex(0x284D40), Orange = Hex(0xB86C36), Rose = Hex(0xAB4A50);
        static readonly Color[] SnackColors = { Color.white, Hex(0xAD7A50), Hex(0xC07746), Hex(0x83DDB4),
            Hex(0xAE7752), Hex(0xE4A44B) };
        static readonly string[] Snacks = { "", "瓜子", "曲奇", "果冻", "核桃", "星星糖" };
        static readonly string[] Devices = { "", "瓜子连发器", "曲奇投手", "果冻喷头", "核桃壳路障" };
        static readonly string[] PerkNames = { "再囤一口", "巨型瓜子", "曲奇碎一地", "超黏果冻", "双层核桃壳", "私房零食" };
        static readonly string[] Details = { "每波基础交换次数 +1", "瓜子连发器伤害 +25%", "曲奇溅射半径 +0.5 格",
            "减速持续时间 +50%", "核桃壳路障最大耐久 +50%", "立即回复 4 点库存" };
        static readonly Snack[] PerkIcons = { Snack.Star, Snack.Seed, Snack.Cookie, Snack.Jelly, Snack.Walnut, Snack.Cookie };

        public HoardVisuals Art;
        public RectTransform Safe, Stage, GroundUnits, TallUnits, ShotsRoot, EffectsRoot;
        public HoardCellMarker[] Cells;
        public HoardUnitView[] Pieces, Guests;
        public LaneView[] Lanes;
        public PerkView[] Cards;
        public Image JarFill, Hamster, Jar, Backdrop, FieldMat;
        public Image[] Shots, Particles, PanelImages;
        public Text WaveLabel, Stock, Swaps, TipLabel, Pop, ModalTitle, ModalBody;
        public GameObject Home, Hud, Overlay, CardPanel, MenuPanel;
        public RectTransform TipBox;
        public Image TipArrow;
        public Button Enter, StartBattle, Pause, Skip, Continue, Restart, Replay;
        public float Clock { get; private set; }

        readonly List<HoardUnitView> depthOrder = new List<HoardUnitView>();
        readonly List<Effect> effects = new List<Effect>();
        readonly float[] bounce = new float[HoardBoard.Count];
        readonly float[] built = new float[HoardBoard.Count];
        readonly float[] recoil = new float[HoardBoard.Count];
        readonly Vector2[] fireDirection = new Vector2[HoardBoard.Count];
        readonly int[,] forecast = new int[HoardBoard.Cols, 4];
        readonly int[] summons = new int[HoardBoard.Cols];
        Vector2Int previousScreen;
        Rect previousSafe;
        HoardGame game;
        Vector2 hamsterRest, jarRest;
        float hugUntil, popUntil;
        Wave shownWave;
        bool forecastBattle;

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
            jarRest = Jar.rectTransform.anchoredPosition;
            ApplyArt();
            Enter.onClick.AddListener(game.EnterField);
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

        public void ApplyArt()
        {
            SetSprite(Backdrop, Art.Backdrop);
            if (Backdrop.TryGetComponent(out AspectRatioFitter fitter) && Art.Backdrop)
                fitter.aspectRatio = Art.Backdrop.rect.width / Art.Backdrop.rect.height;
            SetSprite(FieldMat, Art.FieldMat);
            SetSprite(Jar, Art.Jar);
            SetSprite(JarFill, Art.JarFill);
            SetSprite(Hamster, Art.Hamster);
            foreach (Image panel in PanelImages) panel.sprite = Art.Panel;
            foreach (HoardCellMarker cell in Cells) cell.Outline.sprite = Art.Outline;
            foreach (HoardUnitView piece in Pieces) SetSprite(piece.Shadow, Art.ContactShadow);
            foreach (HoardUnitView guest in Guests)
            {
                SetSprite(guest.Shadow, Art.ContactShadow);
                guest.SlowRing.sprite = Art.JellyRing;
            }
            foreach (LaneView lane in Lanes)
            {
                lane.Arrow.sprite = Art.EntryArrow;
                lane.Trace.sprite = Art.LaneTrace;
            }
            TipArrow.sprite = Art.EntryArrow;
        }

        void LateUpdate() => FitSafeArea();

        void FitSafeArea()
        {
            Rect safe = Screen.safeArea;
            var size = new Vector2Int(Screen.width, Screen.height);
            if (size.x <= 0 || size.y <= 0 || safe.width <= 0 || safe.height <= 0) return;
            if (size == previousScreen && safe == previousSafe) return;
            previousScreen = size;
            previousSafe = safe;
            Safe.anchorMin = new Vector2(safe.xMin / size.x, safe.yMin / size.y);
            Safe.anchorMax = new Vector2(safe.xMax / size.x, safe.yMax / size.y);
            Safe.offsetMin = Safe.offsetMax = Vector2.zero;
            float scale = Mathf.Min(size.x / Width, size.y / Height);
            Stage.localScale = Vector3.one * (Mathf.Min(safe.width / Width, safe.height / Height) / scale);
        }

        public void ResetView()
        {
            Clock = hugUntil = popUntil = 0;
            Hamster.rectTransform.anchoredPosition = hamsterRest;
            Hamster.rectTransform.localScale = Vector3.one;
            Jar.rectTransform.anchoredPosition = jarRest;
            SetSprite(Hamster, Art.Hamster);
            effects.Clear();
            Array.Clear(bounce, 0, bounce.Length);
            Array.Clear(built, 0, built.Length);
            Array.Clear(recoil, 0, recoil.Length);
            foreach (Image image in Particles) image.gameObject.SetActive(false);
            Pop.gameObject.SetActive(false);
            ClearBattle();
        }

        public void DrawBoard(HoardBoard board)
        {
            for (int i = 0; i < Pieces.Length; i++)
            {
                Cell cell = Cell.FromIndex(i);
                Tile tile = board[cell];
                HoardUnitView view = Pieces[i];
                bool raised = tile.Level > 0;
                RectTransform root = raised ? TallUnits : GroundUnits;
                if (view.transform.parent != root) view.transform.SetParent(root, false);
                view.Show(Art.Tile(tile), Foot(cell), raised ? 87 : 63, raised ? 16 : 12, raised);
                view.Body.enabled = built[i] <= .22f;
                view.Pose(Vector2.zero, Vector2.one);
                view.SlowRing.enabled = false;
            }
            SortUnits();
        }

        public void ShowHighlights(HoardGame state, Cell? source = null, Cell? target = null)
        {
            Cell? selected = source ?? state.Selected;
            Tile item = selected.HasValue ? state.Board[selected.Value] : default;
            float range = item.Level > 0 ? state.Level.Stats(item, state.Perks).Range : 0;
            for (int i = 0; i < Cells.Length; i++)
            {
                Cell cell = Cell.FromIndex(i);
                HoardCellMarker mark = Cells[i];
                mark.Tint.color = new Color(1, 1, .85f, (cell.Row + cell.Col) % 2 == 0 ? .075f : .025f);
                mark.Tint.enabled = state.CanInteract;
                Color outline = Color.clear;
                if (state.CanInteract)
                {
                    if (selected.HasValue && range > 0 && Mathf.Abs(cell.Row - selected.Value.Row) <= range)
                    {
                        int lanes = Mathf.Abs(cell.Col - selected.Value.Col);
                        if (lanes == 0 || lanes == 1 && item.Kind == Snack.Seed && item.Level == 3)
                            mark.Tint.color = new Color(.15f, .57f, .46f, lanes == 0 ? .22f : .13f);
                    }
                    if (state.Guide == 1 || state.Guide == 2)
                    {
                        Cell start = state.Guide == 1 ? HoardBoard.GuideSource : HoardBoard.GuideTarget;
                        Cell end = state.Guide == 1 ? HoardBoard.GuideTarget : HoardBoard.GuideMove;
                        if (start.Equals(cell)) outline = Hex(0xC68235);
                        if (end.Equals(cell)) outline = Hex(0x417A65);
                    }
                    if (selected.HasValue && selected.Value.Equals(cell)) outline = Hex(0xCE7F35);
                    if (target.HasValue && source.HasValue && target.Value.Equals(cell) && !source.Value.Equals(cell))
                        outline = state.Board.CanSwap(source.Value, cell) ? Hex(0x39735E) : Rose;
                }
                mark.Outline.enabled = outline.a > 0;
                mark.Outline.color = outline;
            }
        }

        public void DrawHud(HoardGame state)
        {
            bool home = state.Phase == HoardPhase.Home;
            bool battle = state.Phase == HoardPhase.Battle;
            Home.SetActive(home);
            Hud.SetActive(!home);
            WaveLabel.text = $"第 {state.WaveIndex + 1} / {state.Level.Waves.Length} 波";
            Stock.text = $"{state.Stock} / {state.Level.JarCapacity}";
            Stock.color = state.Stock <= 4 ? Rose : Ink;
            JarFill.fillAmount = (float)state.Stock / state.Level.JarCapacity;
            Swaps.text = state.Swaps.ToString();
            Pause.interactable = state.Phase != HoardPhase.Won && state.Phase != HoardPhase.Lost;
            Skip.gameObject.SetActive(state.CanInteract && state.Guide > 0);
            StartBattle.gameObject.SetActive(state.Phase == HoardPhase.Prepare || state.Phase == HoardPhase.Resolve);
            StartBattle.interactable = state.CanInteract && state.Guide != 1 && state.Guide != 2;
            ShowTip(state);
            Forecast(state.Wave, battle || state.Phase == HoardPhase.Results);
            bool over = state.Phase == HoardPhase.Won || state.Phase == HoardPhase.Lost;
            bool pick = state.Phase == HoardPhase.Perk && !state.Paused;
            Overlay.SetActive(state.Paused || over || pick);
            CardPanel.SetActive(pick);
            MenuPanel.SetActive(!pick);
            Continue.gameObject.SetActive(state.Paused);
            if (state.Paused) { ModalTitle.text = "歇一会儿"; ModalBody.text = "继续布阵，或从第一波重来。"; }
            else if (pick)
            {
                ModalTitle.text = "仓鼠的新点子";
                ModalBody.text = "选一项强化，效果持续到本局结束。";
                for (int i = 0; i < Cards.Length; i++)
                {
                    int p = (int)state.Hand[i];
                    SetSprite(Cards[i].Icon, Art.Family(PerkIcons[p]).Snack);
                    Cards[i].Title.text = PerkNames[p];
                    Cards[i].Detail.text = Details[p];
                }
            }
            else if (over)
            {
                ModalTitle.text = state.Phase == HoardPhase.Won ? "囤货大成功！" : "零食被搬空了";
                ModalBody.text = state.Phase == HoardPhase.Won
                    ? $"守住了全部 {state.Level.Waves.Length} 波，还剩 {state.Stock} 点零食。"
                    : $"第 {state.WaveIndex + 1} 波失守。最高守住 {state.Record} 波。";
            }
        }

        void ShowTip(HoardGame state)
        {
            string text = null;
            Vector2 position = new Vector2(64, -988);
            TipArrow.enabled = false;
            if (state.CanInteract && state.Guide > 0)
            {
                if (state.Guide == 3)
                {
                    position = new Vector2(158, -996);
                    text = "看入口预告，再开始防守";
                }
                else
                {
                    Cell source = state.Guide == 1 ? HoardBoard.GuideSource : HoardBoard.GuideTarget;
                    Vector2 at = Center(source.Col, source.Row);
                    position = new Vector2(at.x + 34, at.y - 25);
                    TipArrow.enabled = true;
                    TipArrow.rectTransform.anchoredPosition = at + new Vector2(0, 42);
                    text = state.Guide == 1 ? "把瓜子向上换，造连发器" : "把连发器挪到右边一格";
                }
            }
            else if (state.CanInteract && state.Selected.HasValue)
            {
                Tile item = state.Board[state.Selected.Value];
                if (item.Level == 0) text = item.Kind == Snack.Star ? "星星糖 · 三连加 1 步" : Snacks[(int)item.Kind] + " · 三连合成";
                else
                {
                    DeviceStats stats = state.Level.Stats(item, state.Perks);
                    text = $"{Devices[(int)item.Kind]} {item.Level} 级";
                    if (item.Kind == Snack.Walnut) text += $" · 耐久 {stats.Durability:0.#}";
                    else if (item.Kind == Snack.Cookie) text += $" · 溅射 {stats.Splash:0.#} 格";
                    else if (item.Kind == Snack.Jelly) text += $" · 减速 {stats.Slow:P0}";
                    else text += $" · 射程 {stats.Range:0.#} 格";
                }
            }
            else if (state.Notice != null && (state.Phase == HoardPhase.Prepare || state.Phase == HoardPhase.Resolve))
                text = state.Notice;
            TipBox.gameObject.SetActive(text != null);
            if (text == null) return;
            TipBox.anchoredPosition = position;
            TipLabel.text = text;
            TipBox.sizeDelta = new Vector2(Mathf.Min(272, TipLabel.preferredWidth + 28), 39);
        }

        void Forecast(Wave wave, bool battle)
        {
            if (shownWave == wave && forecastBattle == battle) return;
            shownWave = wave;
            forecastBattle = battle;
            Array.Clear(forecast, 0, forecast.Length);
            Array.Clear(summons, 0, summons.Length);
            foreach (Arrival arrival in wave.Arrivals)
            {
                forecast[arrival.Lane, (int)arrival.Kind] += arrival.Count;
                if (arrival.Kind != Neighbor.Raccoon) continue;
                if (arrival.Lane > 0) summons[arrival.Lane - 1] += arrival.Count;
                if (arrival.Lane + 1 < Lanes.Length) summons[arrival.Lane + 1] += arrival.Count;
            }
            for (int lane = 0; lane < Lanes.Length; lane++)
            {
                var view = Lanes[lane];
                int shown = 0;
                float x = BoardX + Pitch * lane;
                for (int kind = 0; kind < 4; kind++)
                {
                    int count = forecast[lane, kind];
                    int backup = kind == 0 ? summons[lane] : 0;
                    if (count == 0 && backup == 0) continue;
                    Image icon = view.Icons[shown];
                    Text number = view.Counts[shown];
                    float y = 151 + shown % 2 * 20;
                    float dx = shown / 2 * 39;
                    SetSprite(icon, Art.Enemy((Neighbor)kind));
                    Place(icon.rectTransform, x + 10 + dx, y - 4, 26, 28);
                    Place(number.rectTransform, x + 33 + dx, y, 25, 20);
                    number.text = backup > 0 ? (count > 0 ? $"{count}+{backup}" : $"+{backup}") : $"×{count}";
                    number.color = backup > 0 ? Orange : Ink;
                    icon.gameObject.SetActive(!battle);
                    number.gameObject.SetActive(!battle);
                    shown++;
                }
                for (int i = shown; i < 4; i++)
                {
                    view.Icons[i].gameObject.SetActive(false);
                    view.Counts[i].gameObject.SetActive(false);
                }
                view.Arrow.enabled = view.Arrow.sprite && shown > 0;
                Color pathColor = summons[lane] > 0 ? Hex(0xE49A6F) : Color.white;
                pathColor.a = battle ? .46f : 1;
                view.Trace.color = pathColor;
                view.Trace.enabled = view.Trace.sprite && shown > 0;
                view.Arrow.color = new Color(1, 1, 1, battle ? .42f : 1);
            }
        }

        static void Place(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
        }

        static Vector2 Center(float col, float row) =>
            new Vector2(BoardX + Pitch * (col + .5f), -BoardY - Pitch * (row + .5f));

        static Vector2 Foot(Cell cell) => Center(cell.Col, cell.Row) + Vector2.down * 12;

        static Vector2 GuestFoot(float lane, float row)
        {
            Vector2 point = Center(lane, row) + Vector2.down * 12;
            if (row <= 6.35f) return point;
            Vector2 edge = Center(lane, 6.35f) + Vector2.down * 12;
            float approach = Mathf.InverseLerp(6.35f, HoardBattle.GoalY, row);
            return Vector2.Lerp(edge, JarFront, approach);
        }

        public void AnimateSwap(Cell a, Cell b, Tile oldA, Tile oldB)
        {
            Pieces[a.Index].gameObject.SetActive(false);
            Pieces[b.Index].gameObject.SetActive(false);
            Slide(oldA, a, b, .16f, 1);
            Slide(oldB, b, a, .16f, 1);
        }

        void Slide(Tile tile, Cell from, Cell to, float time, float endScale)
        {
            Vector2 lift = Vector2.up * (tile.Level > 0 ? 30 : 17);
            Animate(Art.Tile(tile), Foot(from) + lift, Foot(to) + lift, tile.Level > 0 ? 87 : 63, time, 1, endScale);
        }

        public void AnimateMerges(List<Merge> matches, int round)
        {
            foreach (Merge match in matches)
                foreach (Cell cell in match.Cells)
                {
                    Pieces[cell.Index].gameObject.SetActive(false);
                    Slide(match.Ingredient, cell, match.Origin, .23f, .16f);
                }
        }

        public void AnimateProducts(List<Merge> matches, List<Cell> filled)
        {
            foreach (Cell cell in filled) bounce[cell.Index] = .23f;
            if (matches == null) return;
            foreach (Merge match in matches)
            {
                Vector2 at = Foot(match.Origin);
                if (match.Ingredient.Kind == Snack.Star)
                {
                    Animate(Art.Spark, at, at + Vector2.up * 44, 39, .35f, .67f, .22f, 35, true);
                    continue;
                }
                var piece = Pieces[match.Origin.Index];
                built[match.Origin.Index] = .33f;
                piece.Body.enabled = false;
                piece.Shadow.enabled = false;
                if (Art.BuildFoot) Animate(Art.BuildFoot, at + Vector2.up * 20, at + Vector2.up * 13, 88, .24f, .77f, 1);
            }
        }

        public void DrawBattle(HoardBattle battle)
        {
            int used = 0;
            foreach (Guest guest in battle.Guests)
            {
                if (!guest.Alive) continue;
                if (used == Guests.Length) break;
                HoardUnitView view = Guests[used++];
                float phase = battle.Time * (guest.Slow > 0 ? 11 : 16) + guest.Order * 2.7f;
                float step = guest.Queued ? 0 : (1 + Mathf.Sin(phase)) * 2.7f;
                float size = guest.Kind == Neighbor.Raccoon ? 92 : guest.Kind == Neighbor.Turtle ? 73 : 66;
                view.Show(Art.Enemy(guest.Kind), GuestFoot(guest.Lane, guest.Y), size, size * .14f, true);
                float squash = guest.HitPulse > 0 ? Mathf.Sin(guest.HitPulse / .19f * Mathf.PI) * .19f : 0;
                view.Pose(new Vector2(Mathf.Sin(phase * .5f) * 2, step), new Vector2(1 + squash, 1 - squash),
                    guest.Queued ? 0 : Mathf.Sin(phase * .5f) * 5);
                view.Health.enabled = guest.Health < guest.MaxHealth || guest.Kind == Neighbor.Raccoon;
                view.Health.color = guest.Slow > 0 ? Hex(0x57A88A) : Hex(0xC16453);
                view.Health.fillAmount = Mathf.Clamp01(guest.Health / guest.MaxHealth);
                view.SlowRing.enabled = guest.Slow > 0 && view.SlowRing.sprite;
                view.Body.color = guest.HitPulse > .11f ? Hex(0xFFECCE) : Color.white;
            }
            for (int i = used; i < Guests.Length; i++) Guests[i].gameObject.SetActive(false);

            int shotIndex = 0;
            foreach (Shot shot in battle.Shots)
            {
                if (shotIndex == Shots.Length) break;
                Image icon = Shots[shotIndex++];
                icon.gameObject.SetActive(true);
                SetSprite(icon, Art.Family(shot.Kind).Projectile);
                float progress = Mathf.Clamp01(shot.Traveled / Mathf.Max(.05f, shot.LaunchDistance));
                Vector2 origin = Foot(shot.Source);
                Vector2 position = GuestFoot(shot.X, shot.Y);
                float height = shot.Kind == Snack.Cookie ? Mathf.Lerp(44, 14, progress) + Mathf.Sin(progress * Mathf.PI) * 23
                    : Mathf.Lerp(43, 15, progress);
                icon.rectTransform.anchoredPosition = position + Vector2.up * height;
                float size = shot.Kind == Snack.Cookie ? 33 : shot.Kind == Snack.Jelly ? 24 : 20;
                icon.rectTransform.sizeDelta = Vector2.one * size;
                Vector2 direction = position - origin;
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                icon.rectTransform.localEulerAngles = Vector3.forward * (shot.Kind == Snack.Cookie ? battle.Time * 410 : angle - 60);
            }
            for (int i = shotIndex; i < Shots.Length; i++) Shots[i].gameObject.SetActive(false);
            for (int i = 0; i < Pieces.Length; i++)
            {
                Cell cell = Cell.FromIndex(i);
                Tile tile = game.Board[cell];
                Image bar = Pieces[i].Health;
                bar.enabled = tile.Kind == Snack.Walnut && tile.Level > 0 && battle.Durability(cell) < game.Level.Stats(tile, game.Perks).Durability;
                if (bar.enabled) bar.fillAmount = Mathf.Clamp01(battle.Durability(cell) / game.Level.Stats(tile, game.Perks).Durability);
            }
            SortUnits();
        }

        void SortUnits()
        {
            depthOrder.Clear();
            foreach (HoardUnitView piece in Pieces)
                if (piece.gameObject.activeSelf && piece.transform.parent == TallUnits) depthOrder.Add(piece);
            foreach (HoardUnitView enemy in Guests)
                if (enemy.gameObject.activeSelf) depthOrder.Add(enemy);
            depthOrder.Sort(CompareDepth);
            for (int i = 0; i < depthOrder.Count; i++)
                if (depthOrder[i].transform.GetSiblingIndex() != i) depthOrder[i].transform.SetSiblingIndex(i);
        }

        static int CompareDepth(HoardUnitView a, HoardUnitView b)
        {
            int byY = b.Foot.anchoredPosition.y.CompareTo(a.Foot.anchoredPosition.y);
            return byY != 0 ? byY : a.GetInstanceID().CompareTo(b.GetInstanceID());
        }

        public void ClearBattle()
        {
            foreach (HoardUnitView view in Guests) view.gameObject.SetActive(false);
            foreach (Image image in Shots) image.gameObject.SetActive(false);
            foreach (HoardUnitView piece in Pieces) piece.Health.enabled = false;
        }

        public void Fire(Cell cell, Guest target)
        {
            Vector2 origin = Foot(cell);
            Vector2 direction = (GuestFoot(target.Lane, target.Y) - origin).normalized;
            if (direction == Vector2.zero) direction = Vector2.up;
            recoil[cell.Index] = .15f;
            fireDirection[cell.Index] = direction;
            Vector2 muzzle = origin + Vector2.up * 46 + direction * 13;
            Snack kind = game.Board[cell].Kind;
            Sprite flash = kind == Snack.Jelly && Art.JellyRing ? Art.JellyRing : Art.Muzzle;
            var image = Animate(flash, muzzle, muzzle + direction * 14, kind == Snack.Cookie ? 36 : 29, .155f, 1, .45f, 32, true);
            if (image && kind == Snack.Jelly) image.color = Hex(0xB3F1CD);
        }

        public void Impact(Snack kind, float x, float y)
        {
            Vector2 at = GuestFoot(x, y) + Vector2.up * 22;
            if (kind == Snack.Jelly && Art.JellyRing)
            {
                Animate(Art.JellyRing, at - Vector2.up * 15, at - Vector2.up * 15, 50, .34f, .48f, 1.2f, 0, true);
                return;
            }
            int amount = kind == Snack.Cookie ? 7 : 3;
            Sprite sprite = Art.Family(kind).Impact ? Art.Family(kind).Impact : Art.Spark;
            for (int i = 0; i < amount; i++)
            {
                float angle = i * 2.39996f + Clock * 7;
                Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (16 + i * 4);
                Image image = Animate(sprite, at, at + offset, 10 + i % 3 * 3, .26f + i * .012f, 1, .34f, 160, true);
                if (image) image.color = SnackColors[(int)kind];
            }
        }

        public void Theft(Guest guest, int amount)
        {
            hugUntil = Clock + .72f;
            popUntil = Clock + .95f;
            Pop.text = $"−{amount}";
            Pop.gameObject.SetActive(true);
            Vector2 center = JarFront + Vector2.up * 25;
            Animate(Art.Enemy(guest.Kind), center, center + new Vector2(-46, -12), 61, .24f, 1, .63f, -18, true);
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
                RectTransform rect = fx.Image.rectTransform;
                rect.anchoredPosition = Vector2.LerpUnclamped(fx.From, fx.To, ease);
                rect.localScale = Vector3.one * Mathf.Lerp(fx.ScaleFrom, fx.ScaleTo, ease);
                rect.localEulerAngles = Vector3.forward * (t * fx.Spin);
                if (fx.Fade)
                {
                    Color color = fx.Image.color;
                    color.a = 1 - t;
                    fx.Image.color = color;
                }
            }
            for (int i = 0; i < Pieces.Length; i++)
            {
                HoardUnitView piece = Pieces[i];
                if (built[i] > 0)
                {
                    built[i] = Mathf.Max(0, built[i] - delta);
                    if (built[i] > .22f) continue;
                    piece.Body.enabled = piece.Shadow.enabled = true;
                    float t = 1 - built[i] / .22f;
                    float scale = Mathf.Lerp(.69f, 1, t) + Mathf.Sin(t * Mathf.PI) * .2f;
                    piece.Pose(Vector2.up * Mathf.Sin(t * Mathf.PI) * 8, Vector2.one * scale);
                }
                else if (recoil[i] > 0)
                {
                    recoil[i] = Mathf.Max(0, recoil[i] - delta);
                    float force = recoil[i] / .15f;
                    piece.Pose(-fireDirection[i] * force * 7, Vector2.one, -fireDirection[i].x * force * 8);
                }
                else if (bounce[i] > 0)
                {
                    bounce[i] = Mathf.Max(0, bounce[i] - delta);
                    float lift = Mathf.Sin(bounce[i] / .23f * Mathf.PI) * 7;
                    piece.Pose(Vector2.up * lift, Vector2.one);
                }
            }
            bool hugging = Clock < hugUntil;
            float hugProgress = Mathf.Clamp01((hugUntil - Clock) * 8);
            Hamster.rectTransform.anchoredPosition = hamsterRest + new Vector2(-24 * hugProgress, 2 * hugProgress);
            SetSprite(Hamster, hugging && Art.HamsterHug ? Art.HamsterHug : Art.Hamster);
            Hamster.rectTransform.localScale = new Vector3(1, hugging ? .93f + .065f * Mathf.Sin(Clock * 19) : 1);
            Jar.rectTransform.anchoredPosition = jarRest;
            Pop.gameObject.SetActive(Clock < popUntil);
            if (Pop.gameObject.activeSelf)
                Pop.rectTransform.anchoredPosition = new Vector2(JarFront.x - 38, -828 + (1 - (popUntil - Clock) / .95f) * 31);
        }

        Image Animate(Sprite sprite, Vector2 from, Vector2 to, float size, float duration,
            float scaleFrom, float scaleTo, float spin = 0, bool fade = false)
        {
            if (!sprite) return null;
            foreach (Image image in Particles)
            {
                if (image.gameObject.activeSelf) continue;
                image.gameObject.SetActive(true);
                SetSprite(image, sprite);
                image.color = Color.white;
                RectTransform rect = image.rectTransform;
                rect.sizeDelta = new Vector2(size, size * sprite.rect.height / sprite.rect.width);
                rect.anchoredPosition = from;
                rect.localScale = Vector3.one * scaleFrom;
                rect.localEulerAngles = Vector3.zero;
                effects.Add(new Effect { Image = image, From = from, To = to, Start = Clock, Duration = duration,
                    ScaleFrom = scaleFrom, ScaleTo = scaleTo, Spin = spin, Fade = fade });
                return image;
            }
            return null;
        }

        static void SetSprite(Image image, Sprite sprite) { image.enabled = sprite; image.sprite = sprite; }
    }
}
