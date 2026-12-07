using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace HamsterHoard
{
    [Serializable] public sealed class PerkView
    {
        public Button Button;
        public Image Icon;
        public Text Title, Detail;
    }

    public sealed class HoardView : MonoBehaviour
    {
        public const float Width = 600, Height = 1120;
        public const float BattlefieldOffsetY = 56;
        public const float BoardX = 24, BoardY = 303 + BattlefieldOffsetY, BoardWidth = 552;
        const float BoardScale = BoardWidth / 1080;
        public const float BoardHeight = 1045 * BoardScale;
        // Pixel positions inside Board_Green_8x8, measured from the top left.
        static readonly float[] ColumnEdges = { 9, 142, 274, 407, 539.5f, 672, 805, 937, 1071 };
        static readonly float[] RowEdges = { 14, 148, 280, 409, 539, 669, 797, 923, 1036 };
        static readonly float[] ColumnCenters = { 75.5f, 208, 340.5f, 473, 606, 738.5f, 871, 1003.5f };
        static readonly float[] RowCenters = { 80.5f, 214, 344.5f, 473.5f, 604, 733, 860, 978.5f };
        const float SnackSize = 45, DeviceSize = 62, ShotLift = 32;
        const float TerrainHeight = .38f;
        const float SnackPop = .15f, SnackDive = .21f, VaultHeight = 52;
        internal const float EntryHopDuration = .40f;
        static readonly Color Rose = Hex(0xAB4A50);
        static readonly Color EmptyHeartTint = new Color32(138, 172, 192, 105);
        static readonly Color JellyGround = new Color(.94f, .35f, .64f, .25f);
        static readonly Color[] SnackColors = { Color.white, Hex(0xAD7A50), Hex(0xC07746), Hex(0x83DDB4),
            Hex(0xAE7752), Hex(0xE4A44B) };
        static readonly string[] PerkNames = { "再囤一口", "巨型瓜子", "曲奇碎一地", "超黏果冻", "双层核桃壳", "私房零食" };
        static readonly string[] Details = { "每回合移动步数 +1", "瓜子连发器伤害 +25%", "曲奇溅射半径 +0.5 格",
            "果冻地板减速 +15 个百分点", "核桃壳路障最大耐久 +50%", "恢复 4 点城堡血量" };
        static readonly Snack[] PerkIcons = { Snack.SwapBox, Snack.Seed, Snack.Cookie, Snack.Jelly, Snack.Walnut, Snack.Cookie };

        public HoardVisuals Art;
        public RectTransform Safe, Stage, GroundUnits, TallUnits, ShotsRoot, EffectsRoot;
        public HoardCellMarker[] Cells;
        public HoardUnitView[] Pieces, Guests;
        public PerkView[] Cards;
        public Image Hamster, FieldMat;
        public Image[] EntryHoles;
        public Image[] Hearts;
        [FormerlySerializedAs("Jar")] public Image Castle;
        public Image[] Shots, Particles;
        public Text Swaps, TipLabel, ModalTitle, ModalBody;
        public GameObject Home, Hud, Overlay, CardPanel, MenuPanel;
        public RectTransform TipBox;
        public Text TipArrow;
        public Button Enter, Pause, Skip, Continue, Restart, Replay;
        public float Clock { get; private set; }

        readonly List<HoardUnitView> depthOrder = new List<HoardUnitView>();
        readonly List<Effect> effects = new List<Effect>();
        readonly float[] bounce = new float[HoardBoard.Count];
        readonly float[] built = new float[HoardBoard.Count];
        readonly float[] recoil = new float[HoardBoard.Count];
        readonly Vector2[] fireDirection = new Vector2[HoardBoard.Count];
        Vector2Int previousScreen;
        Rect previousSafe;
        HoardGame game;
        Vector2 hamsterRest, castleRest;
        float hugUntil;
        float? stashStartedAt;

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
            castleRest = Castle.rectTransform.anchoredPosition;
            ApplyArt();
            Enter.onClick.AddListener(game.EnterField);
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
            SetSprite(FieldMat, Art.FieldMat);
            SetSprite(Castle, Art.Castle);
            SetSprite(Hamster, Art.Hamster);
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
            Clock = hugUntil = 0;
            stashStartedAt = null;
            Hamster.rectTransform.anchoredPosition = hamsterRest;
            Hamster.rectTransform.localScale = Vector3.one;
            Castle.rectTransform.anchoredPosition = castleRest;
            Castle.color = Color.white;
            SetSprite(Hamster, Art.Hamster);
            effects.Clear();
            Array.Clear(bounce, 0, bounce.Length);
            Array.Clear(built, 0, built.Length);
            Array.Clear(recoil, 0, recoil.Length);
            foreach (Image image in Particles) image.gameObject.SetActive(false);
            ClearBattle();
        }

        public void DrawBoard(HoardBoard board)
        {
            for (int i = 0; i < Pieces.Length; i++)
            {
                Cell cell = Cell.FromIndex(i);
                Tile tile = board[cell];
                HoardUnitView view = Pieces[i];
                bool terrain = IsTerrain(tile);
                bool raised = tile.Level > 0 && !terrain;
                Sprite sprite = PieceSprite(tile);
                RectTransform root = raised ? TallUnits : GroundUnits;
                if (view.transform.parent != root) view.transform.SetParent(root, false);
                float size = PieceSize(tile);
                float heightScale = terrain ? TerrainHeight : 1;
                view.Show(sprite, Foot(cell), size, BodyInset(sprite, raised, size, heightScale), heightScale);
                view.Body.enabled = built[i] <= .22f;
                view.Pose(Vector2.zero, Vector2.one);
                if (tile.Level == 0 && sprite && stashStartedAt.HasValue) PoseStashedSnack(view, StashAge(cell));
            }
            SortUnits();
        }

        public void StashSnacks() => stashStartedAt = Clock;

        public void RevealSnacks(HoardBoard board)
        {
            stashStartedAt = null;
            for (int i = 0; i < Pieces.Length; i++)
            {
                Tile tile = board[Cell.FromIndex(i)];
                if (tile.Kind != Snack.Empty && tile.Level == 0) bounce[i] = .23f;
            }
        }

        float StashAge(Cell cell) =>
            Clock - stashStartedAt.Value - (HoardBoard.Rows - 1 - cell.Row) * .033f - (cell.Col % 4) * .017f;

        static void PoseStashedSnack(HoardUnitView piece, float age)
        {
            piece.Body.enabled = age < SnackPop + SnackDive;
            if (!piece.Body.enabled) return;
            float pop = Mathf.Clamp01(age / SnackPop);
            float dive = Mathf.Clamp01((age - SnackPop) / SnackDive);
            float turn = piece.Foot.anchoredPosition.x < Width * .5f ? -1 : 1;
            float bounce = Mathf.Sin(pop * Mathf.PI * .5f);
            Vector2 scale = new Vector2(1 + .08f * bounce, 1 - .06f * bounce) *
                Mathf.Lerp(1, .05f, Mathf.SmoothStep(0, 1, dive));
            float lift = Mathf.Lerp(12 * bounce, -6, dive * dive);
            float centerOffset = (1 - scale.y) * piece.Body.rectTransform.rect.height * .5f;
            piece.Pose(new Vector2(0, lift + centerOffset), scale, turn * (12 * bounce + 155 * dive));
        }

        public void ShowHighlights(HoardGame state, Cell? source = null, Cell? target = null)
        {
            Cell? selected = source ?? state.Selected;
            Tile item = selected.HasValue ? state.Board[selected.Value] : default;
            DeviceStats stats = item.Level > 0 ? state.Level.Stats(item, state.Perks) : default;
            for (int i = 0; i < Cells.Length; i++)
            {
                Cell cell = Cell.FromIndex(i);
                HoardCellMarker mark = Cells[i];
                bool terrain = IsTerrain(state.Board[cell]);
                mark.Tint.color = terrain ? JellyGround : new Color(1, 1, .85f, (cell.Row + cell.Col) % 2 == 0 ? .075f : .025f);
                mark.Tint.enabled = state.CanInteract || terrain;
                Color outline = Color.clear;
                if (state.CanInteract)
                {
                    // Sample the incoming half of each square to show the horizontal launch row.
                    if (selected.HasValue && HoardBattle.InFireZone(item.Kind, selected.Value, cell.Col,
                        cell.Row + (item.Kind == Snack.Cookie ? Mathf.Min(.25f, stats.AimDepth * .5f) : 0), stats))
                        mark.Tint.color = new Color(.15f, .57f, .46f, .24f);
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
                outline.a *= .34f;
                mark.Outline.color = outline;
            }
        }

        public void DrawHud(HoardGame state)
        {
            bool home = state.Phase == HoardPhase.Home;
            Home.SetActive(home);
            Hud.SetActive(!home);
            for (int i = 0; i < Hearts.Length; i++)
                Hearts[i].color = i < state.CastleHealth ? Color.white : EmptyHeartTint;
            Swaps.text = state.Swaps.ToString();
            for (int lane = 0; lane < EntryHoles.Length; lane++)
                EntryHoles[lane].color = Color.white;
            if (state.Phase == HoardPhase.Prepare)
            {
                foreach (Image hole in EntryHoles) hole.color = new Color(1, 1, 1, .32f);
                foreach (Arrival arrival in state.Wave.Arrivals)
                    EntryHoles[arrival.Lane].color = Color.white;
            }
            Pause.interactable = state.Phase != HoardPhase.Won && state.Phase != HoardPhase.Lost;
            Skip.gameObject.SetActive(state.CanInteract && state.Guide > 0);
            ShowTip(state);
            bool over = state.Phase == HoardPhase.Won || state.Phase == HoardPhase.Lost;
            bool pick = state.Phase == HoardPhase.Perk && !state.Paused;
            Overlay.SetActive(state.Paused || over || pick);
            CardPanel.SetActive(pick);
            MenuPanel.SetActive(!pick);
            Continue.gameObject.SetActive(state.Paused);
            ModalBody.gameObject.SetActive(pick);
            if (state.Paused) ModalTitle.text = "暂停";
            else if (pick)
            {
                ModalTitle.text = "选择强化";
                ModalBody.text = "效果持续到本局结束";
                for (int i = 0; i < Cards.Length; i++)
                {
                    int p = (int)state.Hand[i];
                    SetSprite(Cards[i].Icon, Art.Tile(new Tile(PerkIcons[p])));
                    Cards[i].Title.text = PerkNames[p];
                    Cards[i].Detail.text = Details[p];
                }
            }
            else if (over)
            {
                ModalTitle.text = state.Phase == HoardPhase.Won ? "守住了城堡" : "城堡失守";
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
                    position = new Vector2(164, -(BoardY + BoardHeight + 12));
                    text = "用完步数后，敌人就会入侵";
                }
                else
                {
                    Cell source = state.Guide == 1 ? HoardBoard.GuideSource : HoardBoard.GuideTarget;
                    Vector2 at = Center(source.Col, source.Row);
                    position = new Vector2(at.x + 34, at.y - 25);
                    TipArrow.enabled = true;
                    TipArrow.rectTransform.anchoredPosition = at + new Vector2(0, 36);
                    text = state.Guide == 1 ? "把瓜子向上换，造连发器" : "把连发器挪到右边一格";
                }
            }
            else if (state.CanInteract)
            {
                position = new Vector2(164, -(BoardY + BoardHeight + 12));
                text = "敌人会从亮起的洞口出现";
                Tile item = state.Selected.HasValue ? state.Board[state.Selected.Value] : default;
                if (item.Level > 0)
                {
                    switch (item.Kind)
                    {
                        case Snack.Seed: text = "瓜子向入口直射"; break;
                        case Snack.Cookie: text = "曲奇向左右投掷，落点溅射"; break;
                        case Snack.Jelly: text = "果冻让踩过的敌人减速"; break;
                        case Snack.Walnut: text = "核桃暂时挡住敌人"; break;
                    }
                }
            }
            TipBox.gameObject.SetActive(text != null);
            if (text == null) return;
            TipBox.anchoredPosition = position;
            TipLabel.text = text;
            TipBox.sizeDelta = new Vector2(Mathf.Min(272, TipLabel.preferredWidth + 28), 39);
        }

        public static Rect CellRect(Cell cell) => Rect.MinMaxRect(
            BoardX + ColumnEdges[cell.Col] * BoardScale, BoardY + RowEdges[cell.Row] * BoardScale,
            BoardX + ColumnEdges[cell.Col + 1] * BoardScale, BoardY + RowEdges[cell.Row + 1] * BoardScale);

        public static Cell CellAt(Vector2 point) => new Cell(
            FindCell((-point.y - BoardY) / BoardScale, RowEdges),
            FindCell((point.x - BoardX) / BoardScale, ColumnEdges));

        static int FindCell(float point, float[] edges)
        {
            if (point < edges[0]) return -1;
            for (int i = 1; i < edges.Length; i++)
                if (point < edges[i]) return i - 1;
            return -1;
        }

        public static Vector2 Center(float col, float row) => new Vector2(
            BoardX + InterpolateCenter(col, ColumnCenters) * BoardScale,
            -BoardY - InterpolateCenter(row, RowCenters) * BoardScale);

        static float InterpolateCenter(float index, float[] centers)
        {
            int lower = Mathf.Clamp(Mathf.FloorToInt(index), 0, centers.Length - 2);
            return Mathf.LerpUnclamped(centers[lower], centers[lower + 1], index - lower);
        }

        static Vector2 Foot(Cell cell) => Center(cell.Col, cell.Row) + Vector2.down * 15;

        static bool IsTerrain(Tile tile) => tile.Kind == Snack.Jelly && tile.Level > 0;

        Sprite PieceSprite(Tile tile) => Art.Tile(IsTerrain(tile) ? new Tile(Snack.Jelly) : tile);

        static float PieceSize(Tile tile) => IsTerrain(tile) ? 46 + tile.Level * 7 :
            tile.Level > 0 ? DeviceSize : SnackSize;

        static float BodyInset(Sprite sprite, bool raised, float size, float heightScale) =>
            raised ? 12 : sprite ? size * sprite.rect.height / sprite.rect.width * heightScale * .5f - 15 : 0;

        static Color EnemyTint(Neighbor kind)
        {
            switch (kind)
            {
                case Neighbor.Squirrel: return Hex(0xFFD3A2);
                case Neighbor.Turtle: return Hex(0xB0D5B9);
                case Neighbor.Raccoon: return Hex(0xC5B6DF);
                default: return Color.white;
            }
        }

        public static Vector2 GuestFoot(float lane, float row) => Center(lane, row);

        public void AnimateSwap(Cell a, Cell b, Tile oldA, Tile oldB)
        {
            Pieces[a.Index].gameObject.SetActive(false);
            Pieces[b.Index].gameObject.SetActive(false);
            Slide(oldA, a, b, .16f, 1);
            Slide(oldB, b, a, .16f, 1);
        }

        void Slide(Tile tile, Cell from, Cell to, float time, float endScale)
        {
            Sprite sprite = PieceSprite(tile);
            bool terrain = IsTerrain(tile);
            float size = PieceSize(tile);
            float heightScale = terrain ? TerrainHeight : 1;
            float halfHeight = size * sprite.rect.height / sprite.rect.width * heightScale * .5f;
            Vector2 lift = Vector2.up * (halfHeight - BodyInset(sprite, tile.Level > 0 && !terrain, size, heightScale));
            Animate(sprite, Foot(from) + lift, Foot(to) + lift, size, time, 1, endScale, heightScale: heightScale);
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
                if (match.Ingredient.Kind == Snack.SwapBox)
                {
                    Animate(Art.Tile(match.Ingredient), at, at + Vector2.up * 44, 39, .35f, .67f, .22f, 35, true);
                    continue;
                }
                var piece = Pieces[match.Origin.Index];
                built[match.Origin.Index] = .33f;
                piece.Body.enabled = false;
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
                float entry = Mathf.Clamp01((battle.Time - guest.SpawnedAt) / EntryHopDuration);
                float vault = VaultProgress(guest);
                view.Airborne = vault > 0 && vault < 1;
                int frame = guest.Queued || guest.VaultTime >= 0 || entry < 1
                    ? 0 : Mathf.FloorToInt(battle.Time * (guest.Slow > 0 ? 6 : 10)) + guest.Order;
                float size = guest.Kind == Neighbor.Mouse ? 40 : guest.Kind == Neighbor.Raccoon ? 65 : 50;
                view.Show(Art.Enemy(frame), GuestFoot(guest.Lane, guest.Y), size, 0);
                float emerge = Mathf.SmoothStep(0, 1, entry / .32f);
                float stretch = Mathf.Sin(entry * 2 * Mathf.PI) * .18f;
                float hitSquash = guest.HitPulse > 0 ? Mathf.Sin(guest.HitPulse / .19f * Mathf.PI) * .19f : 0;
                Vector2 shape = new Vector2(Mathf.Lerp(.55f, 1 - stretch, emerge) * (1 + hitSquash),
                    Mathf.Lerp(.12f, 1 + stretch, emerge) * (1 - hitSquash));
                float squash = 0, tilt = 0;
                if (guest.VaultTime >= 0)
                {
                    if (vault <= 0) squash = .28f * Mathf.SmoothStep(0, 1, guest.VaultTime / HoardBattle.VaultCharge);
                    else if (vault < 1)
                    {
                        squash = -.22f * Arc(vault);
                        tilt = 8 * Mathf.Sin(2 * Mathf.PI * vault);
                    }
                    else
                    {
                        float recovery = (guest.VaultTime - HoardBattle.VaultCharge - guest.VaultDuration) / HoardBattle.VaultLanding;
                        squash = .25f * (1 - Mathf.Clamp01(recovery));
                    }
                }
                else if (guest.Biting)
                    squash = .12f * (.5f + .5f * Mathf.Sin(battle.Time * 32));
                shape = Vector2.Scale(shape, new Vector2(1 + squash * .7f, 1 - squash));
                view.Pose(Vector2.up * GuestLift(guest, battle.Time), shape, tilt);
                DrawJumpShadow(view, Arc(vault), size);
                view.Health.enabled = false;
                Color tint = guest.HitPulse > .11f ? Hex(0xFFECCE) :
                    guest.Slow > 0 ? Hex(0x86DBC1) : EnemyTint(guest.Kind);
                tint.a = emerge;
                view.Body.color = tint;
            }
            for (int i = used; i < Guests.Length; i++) HideGuest(Guests[i]);

            int shotIndex = 0;
            foreach (Shot shot in battle.Shots)
            {
                if (shotIndex == Shots.Length) break;
                Image icon = Shots[shotIndex++];
                icon.gameObject.SetActive(true);
                SetSprite(icon, Art.Family(shot.Kind).Snack);
                float progress = shot.Progress;
                Vector2 position = Center(shot.X, shot.Y);
                float height = Mathf.Lerp(ShotLift, shot.Kind == Snack.Cookie ? 5 : 22, progress);
                if (shot.Kind == Snack.Cookie) height += Mathf.Sin(progress * Mathf.PI) * 21;
                icon.rectTransform.anchoredPosition = position + Vector2.up * height;
                float size = shot.Kind == Snack.Cookie ? 33 : 20;
                icon.rectTransform.sizeDelta = Vector2.one * size;
                icon.rectTransform.localEulerAngles = Vector3.forward * (shot.Kind == Snack.Cookie ? battle.Time * 410 : -150);
            }
            for (int i = shotIndex; i < Shots.Length; i++) Shots[i].gameObject.SetActive(false);
            for (int i = 0; i < Pieces.Length; i++)
            {
                Cell cell = Cell.FromIndex(i);
                Tile tile = game.Board[cell];
                Image bar = Pieces[i].Health;
                bar.enabled = tile.Kind == Snack.Walnut && tile.Level > 0 && battle.Durability(cell) < game.Level.Stats(tile, game.Perks).Durability;
                if (bar.enabled)
                {
                    float remaining = Mathf.Clamp01(battle.Durability(cell) / game.Level.Stats(tile, game.Perks).Durability);
                    bar.rectTransform.sizeDelta = new Vector2(34 * remaining, bar.rectTransform.sizeDelta.y);
                }
            }
            SortUnits();
        }

        static float VaultProgress(Guest guest) => guest.VaultTime < 0 ? 0 :
            Mathf.Clamp01((guest.VaultTime - HoardBattle.VaultCharge) / guest.VaultDuration);

        static float Arc(float progress) => 4 * progress * (1 - progress);

        static float GuestLift(Guest guest, float battleTime) =>
            22 * Arc(Mathf.Clamp01((battleTime - guest.SpawnedAt) / EntryHopDuration)) + VaultHeight * Arc(VaultProgress(guest));

        void DrawJumpShadow(HoardUnitView view, float height, float size)
        {
            if (!view.Airborne)
            {
                if (view.JumpShadow) view.JumpShadow.gameObject.SetActive(false);
                return;
            }
            if (!view.JumpShadow)
            {
                var shadow = new GameObject("Jump shadow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                shadow.rectTransform.SetParent(GroundUnits, false);
                shadow.rectTransform.anchorMin = shadow.rectTransform.anchorMax = new Vector2(0, 1);
                shadow.sprite = EntryHoles[0].sprite;
                shadow.raycastTarget = false;
                view.JumpShadow = shadow;
            }
            Image image = view.JumpShadow;
            image.gameObject.SetActive(true);
            image.rectTransform.anchoredPosition = view.Foot.anchoredPosition;
            image.rectTransform.sizeDelta = new Vector2(size * Mathf.Lerp(.55f, .38f, height), 6);
            image.color = new Color(.12f, .17f, .07f, Mathf.Lerp(.34f, .19f, height) * Mathf.Clamp01(height * 6));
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
            int byAir = a.Airborne.CompareTo(b.Airborne);
            if (byAir != 0) return byAir;
            int byY = b.Foot.anchoredPosition.y.CompareTo(a.Foot.anchoredPosition.y);
            return byY != 0 ? byY : a.GetInstanceID().CompareTo(b.GetInstanceID());
        }

        public void ClearBattle()
        {
            foreach (HoardUnitView view in Guests) HideGuest(view);
            foreach (Image image in Shots) image.gameObject.SetActive(false);
            foreach (HoardUnitView piece in Pieces) piece.Health.enabled = false;
        }

        static void HideGuest(HoardUnitView view)
        {
            view.gameObject.SetActive(false);
            if (view.JumpShadow) view.JumpShadow.gameObject.SetActive(false);
        }

        public void Fire(Shot shot)
        {
            recoil[shot.Source.Index] = .15f;
            fireDirection[shot.Source.Index] = shot.Side == 0 ? Vector2.down : Vector2.right * shot.Side;
        }

        public void Impact(Shot shot, Guest guest)
        {
            Vector2 at = guest == null ? Center(shot.X, shot.Y) + Vector2.up * 5 :
                GuestFoot(guest.Lane, guest.Y) + Vector2.up * (22 + GuestLift(guest, game.Battle.Time));
            Scatter(shot.Kind, at);
        }

        public void BreakWall(Cell cell) => Scatter(Snack.Walnut, Foot(cell) + Vector2.up * 22);

        void Scatter(Snack kind, Vector2 at)
        {
            int amount = kind == Snack.Cookie ? 7 : 3;
            Sprite sprite = Art.Family(kind).Snack;
            for (int i = 0; i < amount; i++)
            {
                float angle = i * 2.39996f + Clock * 7;
                Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (16 + i * 4);
                Image image = Animate(sprite, at, at + offset, 10 + i % 3 * 3, .26f + i * .012f, 1, .34f, 160, true);
                if (image) image.color = SnackColors[(int)kind];
            }
        }

        public void CastleHit(Guest guest)
        {
            hugUntil = Clock + .72f;
            Vector2 theftAt = GuestFoot(guest.Lane, HoardBattle.GoalY);
            Animate(Art.Enemy(), theftAt, theftAt + Vector2.up * 25, 40, .24f, .85f, .4f, 0, true);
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
                if (stashStartedAt.HasValue && piece.gameObject.activeSelf && piece.transform.parent == GroundUnits &&
                    game.Board[Cell.FromIndex(i)].Level == 0)
                {
                    Cell cell = Cell.FromIndex(i);
                    float age = StashAge(cell);
                    if (age >= SnackPop && age - delta < SnackPop)
                    {
                        Vector2 at = Center(cell.Col, cell.Row) + Vector2.down * 6;
                        Animate(EntryHoles[cell.Col].sprite, at, at, 28, SnackDive + .06f, 1, .12f, fade: true);
                    }
                    PoseStashedSnack(piece, age);
                    continue;
                }
                if (built[i] > 0)
                {
                    built[i] = Mathf.Max(0, built[i] - delta);
                    if (built[i] > .22f) continue;
                    piece.Body.enabled = true;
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
            float impact = Mathf.Clamp01((hugUntil - Clock - .42f) / .30f);
            float shake = Mathf.Sin(impact * Mathf.PI * 4) * impact;
            Castle.rectTransform.anchoredPosition = castleRest + Vector2.right * (shake * 5);
            Castle.color = Color.Lerp(Color.white, Hex(0xFFC3AA), impact * .7f);
        }

        Image Animate(Sprite sprite, Vector2 from, Vector2 to, float size, float duration,
            float scaleFrom, float scaleTo, float spin = 0, bool fade = false, float heightScale = 1)
        {
            if (!sprite) return null;
            foreach (Image image in Particles)
            {
                if (image.gameObject.activeSelf) continue;
                image.gameObject.SetActive(true);
                SetSprite(image, sprite);
                image.color = Color.white;
                RectTransform rect = image.rectTransform;
                rect.sizeDelta = new Vector2(size, size * sprite.rect.height / sprite.rect.width * heightScale);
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
