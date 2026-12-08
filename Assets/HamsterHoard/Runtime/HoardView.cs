using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace HamsterHoard
{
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
        const float SnackPop = .15f, SnackDive = .21f, VaultHeight = 52;
        const float SnackMotion = SnackPop + SnackDive;
        const float SnackRowDelay = .033f, SnackColumnDelay = .017f;
        const int SnackColumnGroups = 4;
        const float SnackRevealDuration = SnackMotion + (HoardBoard.Rows - 1) * SnackRowDelay +
            (SnackColumnGroups - 1) * SnackColumnDelay;
        const float RewardFlightTime = .52f, RewardSpacing = .145f, CountPulseTime = .19f;
        const float SurpriseDuration = .32f, HitWorryDuration = 1.05f;
        const float CheerDuration = .85f, CheerInterval = 2.4f;
        internal const float EntryHopDuration = .40f;
        static readonly Color EmptyHeartTint = new Color32(138, 172, 192, 105);
        static readonly Color[] SnackColors = { Color.white, Hex(0xAD7A50), Hex(0xC07746), Hex(0x83DDB4),
            Hex(0xAE7752), Hex(0xE4A44B) };

        public HoardVisuals Art;
        public RectTransform Safe, Stage, GroundUnits, TallUnits, ShotsRoot, EffectsRoot;
        public HoardCellMarker[] Cells;
        public HoardUnitView[] Pieces, Guests;
        public Image Hamster, FieldMat;
        public Image[] EntryHoles;
        public Image[] Hearts;
        [FormerlySerializedAs("Jar")] public Image Castle;
        public Image[] Shots, Particles;
        public Text Swaps, TipLabel;
        public GameObject Home, Hud, Overlay;
        public RectTransform TipBox;
        public Text TipArrow;
        public Button Enter, Pause, Skip;
        public float Clock { get; private set; }
        internal HoardPanels Panels { get; private set; }

        readonly List<HoardUnitView> depthOrder = new List<HoardUnitView>();
        readonly List<Effect> effects = new List<Effect>();
        readonly List<ChestReward> chestRewards = new List<ChestReward>();
        readonly List<Image> rewardIcons = new List<Image>();
        readonly float[] bounce = new float[HoardBoard.Count];
        readonly float[] built = new float[HoardBoard.Count];
        readonly float[] recoil = new float[HoardBoard.Count];
        readonly Vector2[] fireDirection = new Vector2[HoardBoard.Count];
        readonly float[] slowField = new float[HoardBoard.Count];
        readonly Text[] chestLabels = new Text[HoardBoard.Count];
        Vector2Int previousScreen;
        Rect previousSafe;
        HoardGame game;
        Vector3 swapsRestScale;
        int swapsRestFontSize;
        HoardPhase? lastHamsterPhase;
        float lastBoardActivity, lastCastleHit, lastDefenseCheer;
        float nextRewardLaunch, countPulseAt = -CountPulseTime;
        float? stashStartedAt, revealStartedAt;
        internal bool RevealingSnacks => revealStartedAt.HasValue;
        RectTransform rewardLayer;

        sealed class Effect
        {
            public Image Image;
            public Vector2 From, To;
            public float Start, Duration, ScaleFrom, ScaleTo, Spin;
            public bool Fade, Mirrored;
        }

        sealed class ChestReward
        {
            public Image Icon;
            public Vector2 From;
            public float LaunchAt;
            public int Moves;
        }

        public static Color Hex(int value) => new Color32((byte)(value >> 16), (byte)(value >> 8), (byte)value, 255);

        public void Wire(HoardGame controller)
        {
            game = controller;
            ApplyArt();
            Enter.onClick.AddListener(game.EnterField);
            Pause.onClick.AddListener(game.TogglePause);
            Skip.onClick.AddListener(game.SkipGuide);
            Overlay.SetActive(false);
            SetUpChestRewards();
            Panels = new HoardPanels(this, game);
            FitSafeArea();
        }

        public void ApplyArt()
        {
            SetSprite(FieldMat, Art.FieldMat);
            SetSprite(Castle, Art.Castle);
            SetSprite(Hamster, Art.HamsterIdle);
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
            Clock = lastBoardActivity = 0;
            lastHamsterPhase = null;
            lastCastleHit = lastDefenseCheer = float.NegativeInfinity;
            stashStartedAt = revealStartedAt = null;
            Castle.color = Color.white;
            SetSprite(Hamster, Art.HamsterIdle);
            effects.Clear();
            chestRewards.Clear();
            nextRewardLaunch = 0;
            countPulseAt = -CountPulseTime;
            Swaps.rectTransform.localScale = swapsRestScale;
            foreach (Image icon in rewardIcons) icon.gameObject.SetActive(false);
            Array.Clear(bounce, 0, bounce.Length);
            Array.Clear(built, 0, built.Length);
            Array.Clear(recoil, 0, recoil.Length);
            foreach (Image image in Particles) image.gameObject.SetActive(false);
            ClearBattle();
        }

        public void DrawBoard(HoardBoard board)
        {
            if (game) game.Level.FillSlowField(board, game.Perks, slowField);
            for (int i = 0; i < Pieces.Length; i++)
            {
                Cell cell = Cell.FromIndex(i);
                Tile tile = board[cell];
                HoardUnitView view = Pieces[i];
                bool raised = !tile.Stashes;
                Sprite sprite = Art.Tile(tile);
                RectTransform root = raised ? TallUnits : GroundUnits;
                if (view.transform.parent != root) view.transform.SetParent(root, false);
                float size = raised ? DeviceSize : SnackSize;
                view.Show(sprite, Foot(cell), size, BodyInset(sprite, raised));
                view.Body.enabled = built[i] <= .22f && !(tile.IsSlowDevice && stashStartedAt.HasValue);
                view.SetMirrored(tile.IsCookieLauncher && tile.FacesLeft);
                view.Pose(Vector2.zero, Vector2.one);
                if (tile.Stashes && sprite && (stashStartedAt.HasValue || RevealingSnacks))
                    PoseSnackTransition(view, Clock - SnackTransitionStart(cell));
                DrawChestLabel(i, tile);
                Image tint = Cells[i].Tint;
                tint.enabled = slowField[i] > 0;
                if (tint.enabled)
                {
                    Color color = Hex(0xF35C99);
                    color.a = Mathf.Lerp(.64f, .88f, slowField[i]);
                    tint.color = color;
                }
            }
            SortUnits();
        }

        public void StashSnacks() => stashStartedAt = Clock;

        internal void TurnCookie(Cell cell, bool facesLeft)
        {
            lastBoardActivity = Clock;
            Pieces[cell.Index].SetMirrored(facesLeft);
        }

        void DrawChestLabel(int i, Tile tile)
        {
            bool show = Panels != null && tile.ChestMoves > 0 && !stashStartedAt.HasValue && !RevealingSnacks;
            if (show)
            {
                if (!chestLabels[i]) chestLabels[i] = Panels.ChestLabel(Pieces[i].Foot);
                chestLabels[i].text = $"+{tile.ChestMoves}";
            }
            if (chestLabels[i]) chestLabels[i].transform.parent.gameObject.SetActive(show);
        }

        public void AnimateChestOpen(Cell cell, Tile tile)
        {
            lastBoardActivity = Clock;
            Vector2 at = Center(cell.Col, cell.Row);
            Animate(Art.Tile(tile), at, at + Vector2.up * 13, SnackSize, .25f, 1, .93f, fade: true);

            int count = tile.Level == Tile.MaxLevel ? 7 : 2 * tile.Level;
            int movesPerIcon = tile.ChestMoves / count;
            nextRewardLaunch = Mathf.Max(Clock + .08f, nextRewardLaunch);
            for (int i = 0; i < count; i++)
            {
                chestRewards.Add(new ChestReward
                {
                    From = at + new Vector2((i % 3 - 1) * 7, 8 + i % 2 * 5),
                    LaunchAt = nextRewardLaunch,
                    Moves = movesPerIcon
                });
                nextRewardLaunch += RewardSpacing;
            }
        }

        void SetUpChestRewards()
        {
            rewardLayer = new GameObject("Chest rewards", typeof(RectTransform)).GetComponent<RectTransform>();
            rewardLayer.SetParent(Stage, false);
            rewardLayer.anchorMin = rewardLayer.anchorMax = rewardLayer.pivot = new Vector2(0, 1);
            rewardLayer.anchoredPosition = rewardLayer.sizeDelta = Vector2.zero;

            RectTransform digits = Swaps.rectTransform;
            Vector3 center = digits.TransformPoint(digits.rect.center);
            digits.pivot = Vector2.one * .5f;
            digits.position = center;
            swapsRestScale = digits.localScale;
            swapsRestFontSize = Swaps.fontSize;
        }

        void TickChestRewards()
        {
            while (chestRewards.Count > 0 && Clock >= chestRewards[0].LaunchAt + RewardFlightTime)
            {
                ChestReward reward = chestRewards[0];
                if (reward.Icon) reward.Icon.gameObject.SetActive(false);
                chestRewards.RemoveAt(0);
                countPulseAt = Clock;
                game.ReceiveChestMoves(reward.Moves);
            }

            if (chestRewards.Count > 0)
            {
                Vector2 finish = rewardLayer.InverseTransformPoint(Swaps.rectTransform.position);
                foreach (ChestReward reward in chestRewards)
                {
                    if (Clock < reward.LaunchAt) break;
                    if (!reward.Icon) reward.Icon = TakeRewardIcon();
                    float t = Mathf.Clamp01((Clock - reward.LaunchAt) / RewardFlightTime);
                    float travel = t * t * (2 - t);
                    Vector2 arc = new Vector2(-Mathf.Clamp((reward.From.x + 100) * .13f, 32, 74), 38);
                    RectTransform icon = reward.Icon.rectTransform;
                    icon.anchoredPosition = Vector2.LerpUnclamped(reward.From, finish, travel) + 4 * travel * (1 - travel) * arc;
                    float size = Mathf.Lerp(22 + reward.Moves, 12, travel);
                    icon.sizeDelta = Vector2.one * size;
                    icon.localEulerAngles = Vector3.forward * Mathf.Lerp(-24, 110, travel);
                }
            }

            float settle = 1 - Mathf.Clamp01((Clock - countPulseAt) / CountPulseTime);
            Swaps.rectTransform.localScale = swapsRestScale * (1 + .18f * settle * settle);
        }

        Image TakeRewardIcon()
        {
            foreach (Image icon in rewardIcons)
            {
                if (icon.gameObject.activeSelf) continue;
                icon.gameObject.SetActive(true);
                return icon;
            }
            var image = new GameObject("Reward cookie", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(rewardLayer, false);
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0, 1);
            image.sprite = Art.Cookie.Snack;
            image.preserveAspect = true;
            image.raycastTarget = false;
            var shadow = image.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.22f, .14f, .08f, .30f);
            shadow.effectDistance = new Vector2(0, -2);
            rewardIcons.Add(image);
            return image;
        }

        public void RevealSnacks()
        {
            stashStartedAt = null;
            revealStartedAt = Clock;
            Array.Clear(bounce, 0, bounce.Length);
        }

        float SnackTransitionStart(Cell cell) => (revealStartedAt ?? stashStartedAt.Value) +
            (HoardBoard.Rows - 1 - cell.Row) * SnackRowDelay + (cell.Col % SnackColumnGroups) * SnackColumnDelay;

        void PoseSnackTransition(HoardUnitView piece, float elapsed)
        {
            // Run the same pop and dive poses backwards when the snack returns.
            float age = RevealingSnacks ? SnackMotion - elapsed : elapsed;
            piece.Body.enabled = age < SnackMotion;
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

        public void DrawHud(HoardGame state)
        {
            bool home = state.Phase == HoardPhase.Home;
            Home.SetActive(home);
            Hud.SetActive(!home);
            for (int i = 0; i < Hearts.Length; i++)
                Hearts[i].color = i < state.CastleHealth ? Color.white : EmptyHeartTint;
            DrawMoveCount(state.Swaps);
            for (int lane = 0; lane < EntryHoles.Length; lane++)
                EntryHoles[lane].color = Color.white;
            if (state.Phase == HoardPhase.Prepare || state.Phase == HoardPhase.Resolve)
            {
                foreach (Image hole in EntryHoles) hole.color = new Color(1, 1, 1, .32f);
                foreach (Arrival arrival in state.Wave.Arrivals)
                    EntryHoles[arrival.Lane].color = Color.white;
            }
            Pause.interactable = state.Phase != HoardPhase.Lost;
            Skip.gameObject.SetActive(state.CanInteract && state.Guide > 0);
            ShowTip(state);
            Panels.Draw(state);
            DrawHamsterExpression(state);
        }

        void DrawMoveCount(int moves)
        {
            string count = moves.ToString();
            if (Swaps.text == count) return;
            Swaps.text = count;
            Swaps.fontSize = swapsRestFontSize;
            float width = Swaps.preferredWidth;
            float available = Swaps.rectTransform.rect.width;
            if (available > 0 && width > available)
                Swaps.fontSize = Mathf.Max(1, Mathf.FloorToInt(swapsRestFontSize * available / width));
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
                    text = state.Guide == 1 ? "把瓜子向上拖，造连发器" : "把连发器向右拖一格";
                }
            }
            else if (state.CanInteract)
            {
                position = new Vector2(164, -(BoardY + BoardHeight + 12));
                text = "亮洞会出怪，点曲奇可转向";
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

        static float BodyInset(Sprite sprite, bool raised) =>
            raised ? 12 : sprite ? SnackSize * sprite.rect.height / sprite.rect.width * .5f - 15 : 0;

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
            Sprite sprite = Art.Tile(tile);
            bool raised = !tile.Stashes;
            float size = raised ? DeviceSize : SnackSize;
            float halfHeight = size * sprite.rect.height / sprite.rect.width * .5f;
            Vector2 lift = Vector2.up * (halfHeight - BodyInset(sprite, raised));
            Animate(sprite, Foot(from) + lift, Foot(to) + lift, size, time, 1, endScale,
                mirrored: tile.IsCookieLauncher && tile.FacesLeft);
        }

        public void AnimateMerges(List<Merge> matches, int round)
        {
            foreach (Merge match in matches)
                foreach (Cell cell in match.Cells)
                {
                    Pieces[cell.Index].gameObject.SetActive(false);
                    Slide(game.Board[cell], cell, match.Origin, .23f, .16f);
                }
        }

        public void AnimateProducts(List<Merge> matches, List<Cell> filled)
        {
            foreach (Cell cell in filled) bounce[cell.Index] = .23f;
            if (matches == null) return;
            foreach (Merge match in matches)
            {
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

        internal void CheerForDefense()
        {
            if (Clock - lastDefenseCheer >= CheerInterval) lastDefenseCheer = Clock;
        }

        public void CastleHit(Guest guest)
        {
            lastCastleHit = Clock;
            Vector2 theftAt = GuestFoot(guest.Lane, HoardBattle.GoalY);
            Animate(Art.Enemy(), theftAt, theftAt + Vector2.up * 25, 40, .24f, .85f, .4f, 0, true);
        }

        public void TickEffects(float delta)
        {
            float previousClock = Clock;
            Clock += delta;
            TickChestRewards();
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
                float scale = Mathf.Lerp(fx.ScaleFrom, fx.ScaleTo, ease);
                rect.localScale = EffectScale(scale, fx.Mirrored);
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
                if ((stashStartedAt.HasValue || RevealingSnacks) && piece.gameObject.activeSelf && piece.transform.parent == GroundUnits)
                {
                    Cell cell = Cell.FromIndex(i);
                    float start = SnackTransitionStart(cell);
                    float burrowAt = RevealingSnacks ? start : start + SnackPop;
                    if (previousClock <= burrowAt && Clock > burrowAt)
                    {
                        Vector2 at = Center(cell.Col, cell.Row) + Vector2.down * 6;
                        Animate(EntryHoles[cell.Col].sprite, at, at, 28, SnackDive + .06f, 1, .12f, fade: true);
                    }
                    PoseSnackTransition(piece, Clock - start);
                    continue;
                }
                if (built[i] > 0)
                {
                    built[i] = Mathf.Max(0, built[i] - delta);
                    if (built[i] > .22f || (stashStartedAt.HasValue && game.Board[Cell.FromIndex(i)].IsSlowDevice)) continue;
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
            if (RevealingSnacks && Clock >= revealStartedAt.Value + SnackRevealDuration)
            {
                revealStartedAt = null;
                DrawBoard(game.Board);
            }
            DrawHamsterExpression(game);
            float impact = Mathf.Clamp01(1 - (Clock - lastCastleHit) / .30f);
            Castle.color = Color.Lerp(Color.white, Hex(0xFFC3AA), impact * .7f);
        }

        void DrawHamsterExpression(HoardGame state)
        {
            if (lastHamsterPhase != state.Phase)
            {
                lastHamsterPhase = state.Phase;
                lastBoardActivity = Clock;
            }
            Sprite expression = HamsterExpression(state);
            if (!expression) expression = Art.HamsterIdle;
            if (Hamster.sprite != expression) SetSprite(Hamster, expression);
        }

        Sprite HamsterExpression(HoardGame state)
        {
            float sinceHit = Clock - lastCastleHit;
            if (state.Phase == HoardPhase.Lost) return Art.HamsterWorried;
            if (sinceHit < SurpriseDuration) return Art.HamsterSurprised;
            if (state.Phase == HoardPhase.Results || state.Phase == HoardPhase.Perk) return Art.HamsterBigHappy;
            if (state.Phase == HoardPhase.Battle)
            {
                float nearest = float.PositiveInfinity;
                var guests = state.Battle.Guests;
                for (int i = 0; i < guests.Count; i++)
                {
                    Guest guest = guests[i];
                    if (guest.Alive) nearest = Mathf.Min(nearest, guest.Y);
                }
                if (sinceHit < HitWorryDuration || nearest <= 1.35f) return Art.HamsterWorried;
                if (Clock - lastDefenseCheer < CheerDuration) return Art.HamsterHappy;
                if (nearest <= 3 || state.Battle.Time % 5 < 3.2f) return Art.HamsterStrict;
            }
            if (state.Phase == HoardPhase.Prepare)
            {
                float idleTime = Clock - lastBoardActivity;
                if (idleTime >= 8) return Art.HamsterSleep;
                if (idleTime >= 2 && idleTime < 3.3f) return Art.HamsterCute;
            }
            return Art.HamsterIdle;
        }

        static Vector3 EffectScale(float scale, bool mirrored) => new Vector3(mirrored ? -scale : scale, scale, scale);

        Image Animate(Sprite sprite, Vector2 from, Vector2 to, float size, float duration,
            float scaleFrom, float scaleTo, float spin = 0, bool fade = false, bool mirrored = false)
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
                rect.localScale = EffectScale(scaleFrom, mirrored);
                rect.localEulerAngles = Vector3.zero;
                effects.Add(new Effect { Image = image, From = from, To = to, Start = Clock, Duration = duration,
                    ScaleFrom = scaleFrom, ScaleTo = scaleTo, Spin = spin, Fade = fade, Mirrored = mirrored });
                return image;
            }
            return null;
        }

        static void SetSprite(Image image, Sprite sprite) { image.enabled = sprite; image.sprite = sprite; }
    }
}
