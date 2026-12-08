using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HamsterHoard
{
    public enum HoardPhase { Prepare, Resolve, Battle, Results, Perk, Lost, Home }

    public sealed class HoardGame : MonoBehaviour
    {
        public const int CastleMaxHealth = 5;
        internal const int RestoreHealth = 2;
        const string GuideKey = "HamsterHoard.Guide";
        internal const string CodexKey = "HamsterHoard.Codex.";
        internal const string BestWaveKey = "HamsterHoard.BestWave";
        public HoardLevel Level;
        public HoardView View;
        public HoardPointer Pointer;
        public HoardBoard Board { get; private set; }
        public PerkSet Perks { get; private set; }
        public HoardBattle Battle { get; private set; }
        public HoardPhase Phase { get; private set; }
        public bool Paused { get; private set; }
        public bool CodexOpen { get; private set; }
        public int WaveIndex { get; private set; }
        public int BestWave { get; private set; }
        public int CastleHealth { get; private set; }
        public int Swaps { get; private set; }
        public int Guide { get; private set; }
        public Perk[] Hand { get; private set; }
        internal bool CanUseBoard => Phase == HoardPhase.Prepare && !Paused && !CodexOpen;
        internal bool CanTapBoard => CanUseBoard || (Phase == HoardPhase.Battle && !Paused && !CodexOpen);
        public bool CanInteract => CanUseBoard && Swaps > 0;
        public Wave Wave { get; private set; }
        System.Random cardRandom;
        int pendingChestMoves;
        readonly int[] unlockedLevels = new int[(int)Snack.SwapBox];

        IEnumerator sequence;

        void Start()
        {
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.Portrait;
            for (int i = 0; i < unlockedLevels.Length; i++)
            {
                Snack kind = (Snack)(i + 1);
                unlockedLevels[i] = Mathf.Clamp(PlayerPrefs.GetInt(CodexKey + kind), 0, Tile.MaxLevel);
            }
            View.Wire(this);
            Restart(PlayerPrefs.GetInt(GuideKey) == 0);
            Phase = HoardPhase.Home;
            Refresh();
        }

        public void EnterField()
        {
            if (Phase != HoardPhase.Home) return;
            Phase = HoardPhase.Prepare;
            Refresh();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) TogglePause();
            Advance(Mathf.Min(Time.unscaledDeltaTime, .065f));
        }

        void Advance(float delta)
        {
            if (Paused || CodexOpen || Board == null) return;
            if (Phase == HoardPhase.Battle)
            {
                Battle.Tick(delta);
                View.DrawBattle(Battle);
                if (Phase == HoardPhase.Battle && Battle.Complete) WaveFinished();
            }
            View.TickEffects(delta);
            if (sequence != null && !sequence.MoveNext()) sequence = null;
        }

        void OnDisable()
        {
            if (Pointer) Pointer.ResetGesture();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && Pointer) Pointer.ResetGesture();
        }

        public void Restart(bool guide)
        {
            sequence = null;
            Battle = null;
            Hand = null;
            Paused = false;
            CodexOpen = false;

            WaveIndex = 0;
            Wave = Level.WaveAt(WaveIndex);
            BestWave = PlayerPrefs.GetInt(BestWaveKey);
            pendingChestMoves = 0;
            Swaps = Level.BaseSwaps;
            CastleHealth = CastleMaxHealth;
            Perks = new PerkSet();
            Board = Level.OpeningBoard(guide ? HoardLevel.DefaultSeed : Level.Seed);
            RecordDevices();
            cardRandom = new System.Random(Level.Seed ^ 0x6A4C19F1);
            Guide = guide ? 1 : 0;
            Phase = HoardPhase.Prepare;
            Pointer.ResetGesture();
            View.ResetView();
            Refresh();
        }

        public void SkipGuide()
        {
            if (Guide == 0 || !CanInteract) return;
            Guide = 0;
            StoreGuide();
            Refresh();
        }

        void StoreGuide()
        {
            PlayerPrefs.SetInt(GuideKey, 1);
            PlayerPrefs.Save();
        }

        internal int UnlockedLevel(Snack kind) => unlockedLevels[(int)kind - 1];

        void RecordDevices()
        {
            bool changed = false;
            for (int i = 0; i < HoardBoard.Count; i++)
            {
                Tile tile = Board[Cell.FromIndex(i)];
                if (tile.Level == 0 || tile.Kind < Snack.Seed || tile.Kind > Snack.SwapBox ||
                    tile.Level <= UnlockedLevel(tile.Kind)) continue;
                unlockedLevels[(int)tile.Kind - 1] = tile.Level;
                PlayerPrefs.SetInt(CodexKey + tile.Kind, tile.Level);
                changed = true;
            }
            if (changed) PlayerPrefs.Save();
        }

        internal void TapCell(Cell cell)
        {
            if (!CanTapBoard || !cell.Valid) return;
            Tile tile = Board[cell];
            if (tile.IsCookieLauncher)
            {
                bool facesLeft = !tile.FacesLeft;
                Board[cell] = new Tile(tile.Kind, tile.Level, facesLeft);
                View.TurnCookie(cell, facesLeft);
            }
            else OpenChest(cell);
        }

        internal void OpenChest(Cell cell)
        {
            if (!CanUseBoard || !cell.Valid) return;
            Tile tile = Board[cell];
            int moves = tile.ChestMoves;
            if (moves == 0) return;
            Board[cell] = default;
            List<Cell> filled = Board.Refill(true);
            pendingChestMoves += moves;
            View.AnimateChestOpen(cell, tile);
            Refresh();
            View.AnimateProducts(null, filled);
        }

        internal void ReceiveChestMoves(int moves)
        {
            pendingChestMoves -= moves;
            Swaps += moves;
            Refresh(false);
        }

        public void Swap(Cell source, Cell target)
        {
            if (!CanInteract || !Board.CanSwap(source, target)) return;
            if (Guide == 1 && !(source.Equals(HoardBoard.GuideSource) && target.Equals(HoardBoard.GuideTarget)) ||
                Guide == 2 && !(source.Equals(HoardBoard.GuideTarget) && target.Equals(HoardBoard.GuideMove))) return;
            Tile oldSource = Board[source], oldTarget = Board[target];
            Board.TrySwap(source, target);
            Swaps--;
            Phase = HoardPhase.Resolve;
            Pointer.ResetGesture();
            Refresh(false);
            sequence = ResolveSwap(source, target, oldSource, oldTarget);
            sequence.MoveNext();
        }

        IEnumerator ResolveSwap(Cell source, Cell target, Tile oldSource, Tile oldTarget)
        {
            View.AnimateSwap(source, target, oldSource, oldTarget);
            float until = View.Clock + .16f;
            while (View.Clock < until) yield return null;
            View.DrawBoard(Board);
            IEnumerator settle = Settle(target, source, Guide == 1);
            while (settle.MoveNext()) yield return null;
            if (Guide == 1 || Guide == 2) Guide++;
            Phase = HoardPhase.Prepare;
            if (Swaps == 0 && pendingChestMoves == 0) BeginBattle();
            else Refresh();
        }

        IEnumerator Settle(Cell? target, Cell? source, bool guideOpening)
        {
            int round = 0;
            while (true)
            {
                List<Merge> matches = Board.FindMatches(round == 0 ? target : null, round == 0 ? source : null);
                if (matches.Count == 0) yield break;
                round++;
                View.AnimateMerges(matches);
                float until = View.Clock + .22f;
                while (View.Clock < until) yield return null;

                Board.Commit(matches);
                foreach (Merge match in matches) Swaps += match.BonusMoves;
                RecordDevices();
                List<Cell> filled = Board.Refill(round >= 8 || guideOpening);
                View.DrawBoard(Board);
                View.AnimateProducts(matches, filled, round);
                Refresh(false);
                until = View.Clock + .35f;
                while (View.Clock < until) yield return null;
            }
        }

        void BeginBattle()
        {
            if (Guide > 0) { Guide = 0; StoreGuide(); }
            Phase = HoardPhase.Battle;
            Pointer.ResetGesture();
            Battle = new HoardBattle(Board, Level, Perks, Wave);
            Battle.EnemyDefeated = View.CheerForDefense;
            Battle.Fired = View.Fire;
            Battle.Impact = View.Impact;
            Battle.WallBroken = cell => { View.BreakWall(cell); View.DrawBoard(Board); };
            Battle.Interrupted = () => Phase == HoardPhase.Lost;
            Battle.ReachedCastle = guest =>
            {
                CastleHealth--;
                View.CastleHit(guest);
                if (CastleHealth == 0) Phase = HoardPhase.Lost;
                Refresh();
            };
            View.StashSnacks();
            Refresh();
        }

        void WaveFinished()
        {
            Pointer.ResetGesture();
            Battle = null;
            View.ClearBattle();
            Perks.WaveBonus = null;
            int cleared = WaveIndex + 1;
            if (cleared > BestWave)
            {
                BestWave = cleared;
                PlayerPrefs.SetInt(BestWaveKey, BestWave);
                PlayerPrefs.Save();
            }
            Phase = HoardPhase.Results;
            sequence = FinishWave();
            Refresh();
        }

        IEnumerator FinishWave()
        {
            float until = View.Clock + .65f;
            while (View.Clock < until) yield return null;
            int cleared = WaveIndex + 1;
            if (cleared % 3 == 2)
            {
                Hand = Perks.Deal(cardRandom, CastleHealth == CastleMaxHealth, includeWaveBonuses: cleared >= 8);
                Phase = HoardPhase.Perk;
                Refresh();
            }
            else
            {
                IEnumerator next = NextWave();
                while (next.MoveNext()) yield return null;
            }
        }

        public void Choose(int index)
        {
            if (Paused || CodexOpen || Phase != HoardPhase.Perk || Hand == null || index < 0 || index >= Hand.Length) return;
            Perk perk = Hand[index];
            Hand = null;
            if (perk == Perk.Restore) CastleHealth = Mathf.Min(CastleMaxHealth, CastleHealth + RestoreHealth);
            else if (perk >= Perk.ReserveSwaps) Perks.WaveBonus = perk;
            else Perks.Add(perk);
            Phase = HoardPhase.Results;
            sequence = NextWave();
            Refresh();
        }

        IEnumerator NextWave()
        {
            WaveIndex++;
            Wave = Level.WaveAt(WaveIndex);
            Swaps = Level.BaseSwaps + (Perks.Has(Perk.MoreSwaps) ? 1 : 0);
            if (Perks.WaveBonus == Perk.ReserveSwaps) Swaps += 2;
            Phase = HoardPhase.Resolve;
            List<Cell> filled = Board.Refill(false);
            View.RevealSnacks();
            Refresh();
            while (View.RevealingSnacks) yield return null;
            if (filled.Count > 0)
            {
                IEnumerator settle = Settle(null, null, false);
                while (settle.MoveNext()) yield return null;
            }
            Phase = HoardPhase.Prepare;
            Refresh();
        }

        public void TogglePause()
        {
            if (CodexOpen) { ToggleCodex(); return; }
            if (Board == null || Phase == HoardPhase.Home || Phase == HoardPhase.Lost) return;
            Paused = !Paused;
            Pointer.ResetGesture();
            Refresh(false);
        }

        public void ToggleCodex()
        {
            if (Board == null) return;
            CodexOpen = !CodexOpen;
            Pointer.ResetGesture();
            Refresh(false);
        }

        void Refresh(bool board = true)
        {
            if (board) View.DrawBoard(Board);
            View.DrawHud(this);
        }
    }
}
