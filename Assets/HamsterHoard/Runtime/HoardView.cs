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
        public const float BoardWidth = 552;
        const float BoardScale = BoardWidth / 1080;
        public const float BoardHeight = 1045 * BoardScale;
        // Pixel positions inside the board artwork, measured from the top left.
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
        public static readonly Vector2 EntryTabSize = new Vector2(64, 31);
        static readonly Color EmptyHeartTint = new Color32(138, 172, 192, 105);
        static readonly Color InactiveTabTint = new Color32(180, 163, 174, 255);
        static readonly Color[] SnackColors = { Color.white, Hex(0xAD7A50), Hex(0xC07746), Hex(0x83DDB4),
            Hex(0xAE7752), Hex(0xE4A44B) };

        public HoardVisuals Art;
        public RectTransform Safe, Stage, BoardRoot, GroundUnits, TallUnits, ShotsRoot, EffectsRoot;
        public HoardCellMarker[] Cells;
        public HoardUnitView[] Pieces, Guests;
        public Image Hamster, FieldMat;
        public HoardGiftBoxBackdrop Backdrop;
        [FormerlySerializedAs("EntryHoles")] public Image[] EntryTabs;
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
        internal HoardMainMenu MainMenu { get; private set; }
        internal HoardMenuStyle MenuStyle { get; private set; }
        internal HoardAudio Audio { get; private set; }

        readonly List<HoardUnitView> depthOrder = new List<HoardUnitView>();
        readonly List<Effect> effects = new List<Effect>();
        readonly List<ChestReward> chestRewards = new List<ChestReward>();
        readonly List<Image> rewardIcons = new List<Image>();
        readonly List<Text> mergeLabels = new List<Text>();
        readonly float[] bounce = new float[HoardBoard.Count];
        readonly float[] built = new float[HoardBoard.Count];
        readonly int[] buildBonus = new int[HoardBoard.Count];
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
        CanvasGroup homePresentation;
        HoardGiftBoxOpening giftBoxOpening;
        HoardTable table;
        internal bool OpeningGiftBox => giftBoxOpening && giftBoxOpening.gameObject.activeSelf;
        internal Sprite MergeRing { get; private set; }
        internal Sprite JumpShadow { get; private set; }

        sealed class Effect
        {
            public Graphic Graphic;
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

        // Layout bounds are measured from the parent's top left, while the RectTransform uses the parent's center.
        public static void PlaceUiRect(RectTransform rect, Rect bounds)
        {
            var parent = (RectTransform)rect.parent;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.sizeDelta = bounds.size;
            rect.anchoredPosition = new Vector2(bounds.center.x - parent.rect.width * .5f,
                parent.rect.height * .5f - bounds.center.y);
        }

        public void Wire(HoardGame controller)
        {
            game = controller;
            if (!Home.TryGetComponent(out homePresentation)) homePresentation = Home.AddComponent<CanvasGroup>();
            ApplyArt();
            Pause.onClick.AddListener(game.TogglePause);
            Skip.onClick.AddListener(game.SkipGuide);
            Overlay.SetActive(false);
            SetUpChestRewards();
            Audio = new HoardAudio(gameObject, Art);
            MenuStyle = new HoardMenuStyle(Swaps.font, Audio);
            MergeRing = MakeRadialSprite(ring: true);
            JumpShadow = MakeRadialSprite(ring: false);
            MainMenu = new HoardMainMenu(this, game);
            Panels = new HoardPanels(this, game);
            table = new HoardTable(this, game);
            Audio.StartMusic();
            FitSafeArea();
        }

        public void ApplyArt()
        {
            SetSprite(FieldMat, Art.FieldMat);
            SetSprite(Castle, Art.Castle);
            SetSprite(Hamster, Art.HamsterIdle);
        }

        internal void PlayGiftBoxOpening()
        {
            if (OpeningGiftBox || !Art.GiftBoxLid) return;
            if (!giftBoxOpening)
            {
                var cover = new GameObject("Gift box opening", typeof(RectTransform), typeof(HoardGiftBoxOpening));
                cover.SetActive(false);
                giftBoxOpening = cover.GetComponent<HoardGiftBoxOpening>();
                RectTransform rect = giftBoxOpening.rectTransform, background = Backdrop.rectTransform;
                rect.SetParent(background.parent, false);
                rect.anchorMin = background.anchorMin;
                rect.anchorMax = background.anchorMax;
                rect.pivot = background.pivot;
                rect.offsetMin = background.offsetMin;
                rect.offsetMax = background.offsetMax;
            }
            giftBoxOpening.Desktop = table.Desktop;
            giftBoxOpening.Begin(Backdrop, Art.GiftBoxLid);
        }

        internal void TickGiftBoxOpening(float delta)
        {
            giftBoxOpening.Tick(delta);
            if (Home.activeSelf) homePresentation.alpha = giftBoxOpening.Progress;
        }

        internal void FinishGiftBoxOpening()
        {
            if (OpeningGiftBox) giftBoxOpening.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            FitSafeArea();
            MainMenu?.Tick(Time.unscaledDeltaTime);
            Panels?.Tick(Time.unscaledDeltaTime, Clock);
            table?.Tick();
        }

        void OnDestroy()
        {
            Panels?.Dispose();
            table?.Dispose();
            Audio?.Dispose();
            MenuStyle?.Dispose();
            DestroyGeneratedSprite(MergeRing);
            DestroyGeneratedSprite(JumpShadow);
        }

        static void DestroyGeneratedSprite(Sprite sprite)
        {
            if (!sprite) return;
            Destroy(sprite.texture);
            Destroy(sprite);
        }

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
            Backdrop.SetVerticesDirty();
            table?.Layout(safe.width / safe.height);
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
            foreach (Text label in mergeLabels) label.gameObject.SetActive(false);
            Audio?.StopEffects();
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
        internal void HideStoredSnacks() => stashStartedAt = Clock - SnackRevealDuration;

        internal void TurnCookie(Cell cell, bool facesLeft)
        {
            lastBoardActivity = Clock;
            Pieces[cell.Index].SetMirrored(facesLeft);
            bounce[cell.Index] = .23f;
            Audio.Snap();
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
            Audio.Reward();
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
            rewardLayer.anchorMin = rewardLayer.anchorMax = rewardLayer.pivot = Vector2.one * .5f;
            rewardLayer.anchoredPosition = rewardLayer.sizeDelta = Vector2.zero;

            RectTransform digits = Swaps.rectTransform;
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
                    Vector2 from = rewardLayer.InverseTransformPoint(BoardRoot.TransformPoint(reward.From));
                    Vector2 arc = new Vector2(-Mathf.Clamp((from.x + 100) * .13f, 32, 74), 38);
                    RectTransform icon = reward.Icon.rectTransform;
                    icon.anchoredPosition = Vector2.LerpUnclamped(from, finish, travel) + 4 * travel * (1 - travel) * arc;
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
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = Vector2.one * .5f;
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
            float turn = piece.Foot.anchoredPosition.x < 0 ? -1 : 1;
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
            bool opening = OpeningGiftBox;
            if (Home.activeSelf != home)
            {
                Home.SetActive(home);
                if (!home) MainMenu.Hide();
            }
            homePresentation.alpha = home && opening ? giftBoxOpening.Progress : 1f;
            homePresentation.interactable = homePresentation.blocksRaycasts = !opening;
            Hud.SetActive(!home && !opening);
            BoardRoot.gameObject.SetActive(!home);
            for (int i = 0; i < Hearts.Length; i++)
                Hearts[i].color = i < state.CastleHealth ? Color.white : EmptyHeartTint;
            DrawMoveCount(state.Swaps);
            int arrivalLanes = 0;
            foreach (Arrival arrival in state.Wave.Arrivals)
                arrivalLanes |= 1 << arrival.Lane;
            for (int lane = 0; lane < EntryTabs.Length; lane++)
            {
                Image tab = EntryTabs[lane];
                if (state.Phase != HoardPhase.Battle) SetSprite(tab, Art.EntryTabClosed);
                tab.color = (arrivalLanes & (1 << lane)) != 0 ? Color.white : InactiveTabTint;
            }
            Pause.interactable = state.Phase != HoardPhase.Lost;
            Skip.gameObject.SetActive(state.CanInteract && state.Guide > 0);
            ShowTip(state);
            if (!opening) Panels.Draw(state);
            table.Draw();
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
            bool visible = state.CanInteract && (state.Guide == 1 || state.Guide == 2);
            TipArrow.enabled = false;
            TipBox.gameObject.SetActive(visible);
            if (!visible) return;

            bool firstStep = state.Guide == 1;
            Cell source = firstStep ? HoardBoard.GuideSource : HoardBoard.GuideTarget;
            Vector2 at = Center(source.Col, source.Row);
            TipLabel.text = firstStep ? "把瓜子向上拖，造连发器" : "把连发器向右拖一格";
            TipBox.sizeDelta = new Vector2(Mathf.Min(272, TipLabel.preferredWidth + 28), 39);
            TipBox.anchoredPosition = at + new Vector2(34 + TipBox.sizeDelta.x * .5f, -25 - TipBox.sizeDelta.y * .5f);
        }

        public static Rect CellRect(Cell cell) => Rect.MinMaxRect(
            ColumnEdges[cell.Col] * BoardScale, RowEdges[cell.Row] * BoardScale,
            ColumnEdges[cell.Col + 1] * BoardScale, RowEdges[cell.Row + 1] * BoardScale);

        public static Cell CellAt(Vector2 point) => new Cell(
            FindCell((BoardHeight * .5f - point.y) / BoardScale, RowEdges),
            FindCell((point.x + BoardWidth * .5f) / BoardScale, ColumnEdges));

        static int FindCell(float point, float[] edges)
        {
            if (point < edges[0]) return -1;
            for (int i = 1; i < edges.Length; i++)
                if (point < edges[i]) return i - 1;
            return -1;
        }

        public static Vector2 Center(float col, float row) => new Vector2(
            InterpolateCenter(col, ColumnCenters) * BoardScale - BoardWidth * .5f,
            BoardHeight * .5f - InterpolateCenter(row, RowCenters) * BoardScale);

        static float InterpolateCenter(float index, float[] centers)
        {
            int lower = Mathf.Clamp(Mathf.FloorToInt(index), 0, centers.Length - 2);
            return Mathf.LerpUnclamped(centers[lower], centers[lower + 1], index - lower);
        }

        static Vector2 Foot(Cell cell) => Center(cell.Col, cell.Row) + Vector2.down * 15;

        static float BodyInset(Sprite sprite, bool raised) =>
            raised ? 12 : sprite ? SnackSize * sprite.rect.height / sprite.rect.width * .5f - 15 : 0;

        public static Vector2 GuestFoot(float lane, float row) => Center(lane, row);

        public void AnimateSwap(Cell a, Cell b, Tile oldA, Tile oldB)
        {
            Audio.Slide();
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

        public void AnimateMerges(List<Merge> matches)
        {
            foreach (Merge match in matches)
                foreach (Cell cell in match.Cells)
                {
                    Pieces[cell.Index].gameObject.SetActive(false);
                    Slide(game.Board[cell], cell, match.Origin, .23f, .16f);
                }
        }

        public void AnimateProducts(List<Merge> matches, List<Cell> filled, int round = 1)
        {
            foreach (Cell cell in filled) bounce[cell.Index] = .23f;
            if (matches == null || matches.Count == 0) return;
            int strongest = 0;
            foreach (Merge match in matches)
            {
                int index = match.Origin.Index, bonus = match.BonusMoves;
                strongest = Mathf.Max(strongest, bonus);
                built[index] = .24f;
                buildBonus[index] = bonus;
                Pieces[index].Body.enabled = false;
                AnimateMergeFeedback(match);
            }
            if (strongest > 0) countPulseAt = Clock;
            if (Art.MergeSounds != null && strongest < Art.MergeSounds.Length && Art.MergeSounds[strongest])
            {
                Audio.PlayMerge(Art.MergeSounds[strongest], 1 + .035f * Mathf.Min(round - 1, 5));
            }
        }

        void AnimateMergeFeedback(Merge match)
        {
            int bonus = match.BonusMoves;
            Vector2 at = Center(match.Origin.Col, match.Origin.Row);
            Color tint = bonus == 0 ? Hex(0xFFF4C6) : Hex(0xFFD368);
            if (bonus > 0)
            {
                var ring = Animate(MergeRing, at, at, bonus == 1 ? 74 : 104, .36f, .28f, 1, fade: true);
                if (ring) ring.color = tint;
            }
            if (bonus == 2)
            {
                var ring = Animate(MergeRing, at, at, 78, .48f, .14f, 1, fade: true);
                if (ring) ring.color = Hex(0xFFF4C6);
            }

            Sprite crumbs = Art.Tile(new Tile(match.Ingredient.Kind));
            int count = 4 + bonus * 3;
            for (int i = 0; i < count; i++)
            {
                float angle = (i + .35f) * 2 * Mathf.PI / count;
                float radius = 19 + bonus * 12 + i % 2 * 6;
                Vector2 end = at + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                var crumb = Animate(crumbs, at, end, 9 + bonus * 2, .29f + bonus * .05f, 1, .25f, 100, true);
                if (crumb) crumb.color = tint;
            }

            Text label = TakeMergeLabel();
            label.text = bonus == 0 ? "3合" : $"{match.Cells.Count}合 +{bonus}步";
            label.fontSize = 19 + bonus * 2;
            label.color = tint;
            Vector2 start = at + Vector2.up * 26;
            StartEffect(label, start, start + Vector2.up * (15 + bonus * 6), .46f + bonus * .07f, .88f, 1, 0, true, false);
        }

        Text TakeMergeLabel()
        {
            foreach (Text label in mergeLabels)
                if (!label.gameObject.activeSelf) return label;
            var text = new GameObject("Merge feedback", typeof(RectTransform), typeof(Text), typeof(Outline)).GetComponent<Text>();
            text.rectTransform.SetParent(EffectsRoot, false);
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = Vector2.one * .5f;
            text.rectTransform.sizeDelta = new Vector2(150, 33);
            text.font = Swaps.font;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            var outline = text.GetComponent<Outline>();
            outline.effectColor = Hex(0x654019);
            outline.effectDistance = new Vector2(1.4f, -1.4f);
            mergeLabels.Add(text);
            return text;
        }

        static Sprite MakeRadialSprite(bool ring)
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float distance = new Vector2(x + .5f - size / 2, y + .5f - size / 2).magnitude;
                    float opacity = ring ? (3.5f - Mathf.Abs(distance - 27f)) / 2f : 1 - distance / 30f;
                    byte alpha = (byte)(255 * Mathf.Clamp01(opacity));
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f);
        }

        public void DrawBattle(HoardBattle battle)
        {
            int used = 0;
            int openTabs = 0;
            foreach (Guest guest in battle.Guests)
            {
                float entry = Mathf.Clamp01((battle.Time - guest.SpawnedAt) / EntryHopDuration);
                if (entry < 1) openTabs |= 1 << guest.Lane;
                if (!guest.Alive || used == Guests.Length) continue;
                HoardUnitView view = Guests[used++];
                float vault = VaultProgress(guest);
                view.Airborne = vault > 0 && vault < 1;
                int frame = guest.Queued || guest.VaultTime >= 0 || entry < 1
                    ? 0 : Mathf.FloorToInt(battle.Time * (guest.Slow > 0 ? 6 : 10)) + guest.Order;
                float size = guest.Kind == Neighbor.Mouse ? 40 : guest.Kind == Neighbor.Raccoon ? 65 : 50;
                view.Show(table.Enemy(guest.Kind,frame), GuestFoot(guest.Lane, guest.Y), size, 0);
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
                float hp = battle.HealthFraction(guest);
                view.Health.enabled = hp < .999f && emerge > .9f;
                if (view.Health.enabled)
                {
                    view.Health.rectTransform.sizeDelta = new Vector2(Mathf.Max(2,34 * hp),5);
                    view.Health.rectTransform.anchoredPosition += Vector2.up * GuestLift(guest,battle.Time);
                    view.Health.color = hp < .35f ? Hex(0xB72C3F) : Hex(0x246542);
                }
                Color tint = guest.HitPulse > .11f ? Hex(0xFFECCE) :
                    guest.Slow > 0 ? Hex(0x86DBC1) : Color.white;
                tint.a = emerge;
                view.Body.color = tint;
            }
            for (int lane = 0; lane < EntryTabs.Length; lane++)
                SetSprite(EntryTabs[lane], (openTabs & (1 << lane)) != 0 ? Art.EntryTabOpen : Art.EntryTabClosed);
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
                shadow.rectTransform.anchorMin = shadow.rectTransform.anchorMax = Vector2.one * .5f;
                shadow.sprite = JumpShadow;
                shadow.raycastTarget = false;
                view.JumpShadow = shadow;
            }
            Image image = view.JumpShadow;
            image.gameObject.SetActive(true);
            image.rectTransform.anchoredPosition = view.Foot.anchoredPosition;
            image.rectTransform.sizeDelta = new Vector2(size * Mathf.Lerp(.55f, .38f, height), 6);
            image.color = new Color(.22f, .12f, .07f, Mathf.Lerp(.34f, .19f, height) * Mathf.Clamp01(height * 6));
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
            Audio.Hit();
            var flash = Animate(MergeRing, at, at, shot.Kind == Snack.Cookie ? 82 : 45, .19f, .32f, 1, fade:true);
            if (flash) flash.color = Hex(0xFFF4BD);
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

        public void CastleHit()
        {
            lastCastleHit = Clock;
            Audio.Damage(game.CastleHealth == 0);
            Text damage = TakeMergeLabel();
            damage.text = "-1";
            damage.color = Hex(0xFFBCAB);
            damage.fontSize = 28;
            var at = new Vector2(0,305);
            StartEffect(damage, at, at + Vector2.up * 48, .62f, 1.2f, .88f, 0, true, false);
            Audio.Pulse();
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
                    fx.Graphic.gameObject.SetActive(false);
                    effects.RemoveAt(i);
                    continue;
                }
                float ease = 1 - (1 - t) * (1 - t);
                RectTransform rect = fx.Graphic.rectTransform;
                rect.anchoredPosition = Vector2.LerpUnclamped(fx.From, fx.To, ease);
                float scale = Mathf.Lerp(fx.ScaleFrom, fx.ScaleTo, ease);
                rect.localScale = EffectScale(scale, fx.Mirrored);
                rect.localEulerAngles = Vector3.forward * (t * fx.Spin);
                if (fx.Fade)
                {
                    Color color = fx.Graphic.color;
                    color.a = 1 - t;
                    fx.Graphic.color = color;
                }
            }
            bool animateIdle = game.Phase == HoardPhase.Prepare || game.Phase == HoardPhase.Resolve;
            for (int i = 0; i < Pieces.Length; i++)
            {
                HoardUnitView piece = Pieces[i];
                if ((stashStartedAt.HasValue || RevealingSnacks) && piece.gameObject.activeSelf && piece.transform.parent == GroundUnits)
                {
                    Cell cell = Cell.FromIndex(i);
                    float start = SnackTransitionStart(cell);
                    float ringAt = RevealingSnacks ? start : start + SnackPop;
                    if (previousClock <= ringAt && Clock > ringAt)
                    {
                        Vector2 at = Center(cell.Col, cell.Row) + Vector2.down * 6;
                        Image ring = Animate(MergeRing, at, at, 28, SnackDive + .06f, 1, .12f, fade: true);
                        if (ring) ring.color = Hex(0x1A7259);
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
                    float spring = Mathf.Sin(t * Mathf.PI);
                    int bonus = buildBonus[i];
                    float scale = Mathf.Lerp(.69f, 1, t) + spring * (.2f + bonus * .11f);
                    piece.Pose(Vector2.up * spring * (8 + 4 * bonus), Vector2.one * scale);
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
                else if (animateIdle && piece.gameObject.activeSelf && piece.Body.enabled && piece.transform.parent == GroundUnits)
                {
                    PoseIdleSnack(piece, game.Board[Cell.FromIndex(i)].Kind, i);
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

        void PoseIdleSnack(HoardUnitView piece, Snack kind, int index)
        {
            float time = Clock + index * .618f;
            switch (kind)
            {
                case Snack.Seed:
                    piece.Pose(Vector2.up * Mathf.Sin(time * 2.4f), Vector2.one, 3.2f * Mathf.Sin(time * 2.4f));
                    break;
                case Snack.Cookie:
                    float bob = Mathf.Sin(time * 1.8f);
                    piece.Pose(Vector2.up * (bob + 1) * 1.3f, Vector2.one, 1.5f * bob);
                    break;
                case Snack.Jelly:
                    float wobble = .047f * Mathf.Sin(time * 3.3f);
                    piece.Pose(Vector2.zero, new Vector2(1 + wobble, 1 - wobble));
                    break;
                case Snack.Walnut:
                    float roll = Mathf.Sin(time * 1.9f);
                    piece.Pose(Vector2.right * (1.7f * roll), Vector2.one, -3.6f * roll);
                    break;
                case Snack.SwapBox:
                    float shake = (time % 4.5f) / .45f;
                    float knock = shake < 1 ? Mathf.Sin(shake * 4 * Mathf.PI) * (1 - shake) : 0;
                    piece.Pose(Vector2.up * Mathf.Abs(knock) * 2.5f, Vector2.one, 4 * knock);
                    break;
            }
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
                SetSprite(image, sprite);
                image.color = Color.white;
                image.rectTransform.sizeDelta = new Vector2(size, size * sprite.rect.height / sprite.rect.width);
                StartEffect(image, from, to, duration, scaleFrom, scaleTo, spin, fade, mirrored);
                return image;
            }
            return null;
        }

        void StartEffect(Graphic graphic, Vector2 from, Vector2 to, float duration,
            float scaleFrom, float scaleTo, float spin, bool fade, bool mirrored)
        {
            RectTransform rect = graphic.rectTransform;
            rect.anchoredPosition = from;
            rect.localScale = EffectScale(scaleFrom, mirrored);
            rect.localEulerAngles = Vector3.zero;
            graphic.gameObject.SetActive(true);
            effects.Add(new Effect { Graphic = graphic, From = from, To = to, Start = Clock, Duration = duration,
                ScaleFrom = scaleFrom, ScaleTo = scaleTo, Spin = spin, Fade = fade, Mirrored = mirrored });
        }

        static void SetSprite(Image image, Sprite sprite) { image.enabled = sprite; image.sprite = sprite; }
    }
}
