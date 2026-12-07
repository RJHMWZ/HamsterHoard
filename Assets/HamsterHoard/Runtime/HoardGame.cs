using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HamsterHoard
{
    public enum HoardPhase { Prepare, Resolve, Battle, Results, Perk, Won, Lost, Home }

    public sealed class HoardGame : MonoBehaviour
    {
        const string GuideKey = "HamsterHoard.Guide";
        public HoardLevel Level;
        public HoardView View;
        public HoardPointer Pointer;
        public HoardBoard Board { get; private set; }
        public PerkSet Perks { get; private set; }
        public HoardBattle Battle { get; private set; }
        public HoardPhase Phase { get; private set; }
        public bool Paused { get; private set; }
        public int WaveIndex { get; private set; }
        public int Stock { get; private set; }
        public int Swaps { get; private set; }
        public int Guide { get; private set; }
        public Cell? Selected { get; private set; }
        public Perk[] Hand { get; private set; }
        public bool CanInteract => Phase == HoardPhase.Prepare && !Paused && Swaps > 0;
        public Wave Wave => Level.Waves[WaveIndex];
        System.Random cardRandom;
        int rewardUsed;

        IEnumerator sequence;

        void Start()
        {
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.Portrait;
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
            if (Paused || Board == null) return;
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
            if (!focused && Pointer)
            {
                Pointer.ResetGesture();
                ShowDrag(null, null);
            }
        }

        public void Restart(bool guide)
        {
            sequence = null;
            Battle = null;
            Hand = null;
            Paused = false;

            WaveIndex = 0;
            rewardUsed = 0;
            Swaps = Level.BaseSwaps;
            Stock = Level.JarCapacity;
            Perks = new PerkSet();
            Board = Level.OpeningBoard(guide ? HoardLevel.DefaultSeed : Level.Seed);
            cardRandom = new System.Random(Level.Seed ^ 0x6A4C19F1);
            Guide = guide ? 1 : 0;
            Phase = HoardPhase.Prepare;
            ClearInteraction();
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

        public void Tap(Cell cell)
        {
            if (!CanInteract || !cell.Valid) return;
            if (Selected.HasValue && Selected.Value.Equals(cell)) Selected = null;
            else if (Selected.HasValue && Selected.Value.NextTo(cell)) { Swap(Selected.Value, cell); return; }
            else Selected = cell;
            Refresh();
        }

        public void ShowDrag(Cell? source, Cell? target)
        {
            if (CanInteract) View.ShowHighlights(this, source, target);
        }

        public void Swap(Cell source, Cell target)
        {
            if (!CanInteract || !Board.CanSwap(source, target)) return;
            if (Guide == 1 && !(source.Equals(HoardBoard.GuideSource) && target.Equals(HoardBoard.GuideTarget)) ||
                Guide == 2 && !(source.Equals(HoardBoard.GuideTarget) && target.Equals(HoardBoard.GuideMove)))
            {
                Selected = null;
                Refresh();
                return;
            }
            Tile oldSource = Board[source], oldTarget = Board[target];
            Board.TrySwap(source, target);
            Swaps--;
            Phase = HoardPhase.Resolve;
            ClearInteraction();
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
            Refresh();
            if (Swaps == 0) BeginBattle();
        }

        IEnumerator Settle(Cell? target, Cell? source, bool guideOpening)
        {
            int round = 0;
            while (true)
            {
                List<Merge> matches = Board.FindMatches(round == 0 ? target : null, round == 0 ? source : null);
                if (matches.Count == 0) yield break;
                round++;
                View.AnimateMerges(matches, round);
                float until = View.Clock + .22f;
                while (View.Clock < until) yield return null;

                int stars = Board.Commit(matches);
                int earned = Mathf.Min(2 - rewardUsed, stars);
                rewardUsed += earned;
                Swaps += earned;
                List<Cell> filled = Board.Refill(round >= 8 || guideOpening);
                View.DrawBoard(Board);
                View.AnimateProducts(matches, filled);
                Refresh(false);
                until = View.Clock + .35f;
                while (View.Clock < until) yield return null;
            }
        }

        void ClearInteraction()
        {
            Selected = null;
            Pointer.ResetGesture();
        }

        public void BeginBattle()
        {
            if (Paused || Phase != HoardPhase.Prepare || Guide == 1 || Guide == 2) return;
            if (Guide == 3) { Guide = 0; StoreGuide(); }
            Phase = HoardPhase.Battle;
            ClearInteraction();
            Swaps = 0;
            Battle = new HoardBattle(Board, Level, Perks, Wave);
            Battle.Fired = View.Fire;
            Battle.Impact = View.Impact;
            Battle.WallBroken = cell => { View.Impact(Snack.Walnut, cell.Col, cell.Row); View.DrawBoard(Board); };
            Battle.Interrupted = () => Phase == HoardPhase.Lost;
            Battle.Stolen = (guest, count) =>
            {
                Stock = Mathf.Max(0, Stock - count);
                View.Theft(guest);
                if (Stock == 0) Phase = HoardPhase.Lost;
                Refresh();
            };
            Refresh();
        }

        void WaveFinished()
        {
            Battle = null;
            View.ClearBattle();
            if (WaveIndex + 1 == Level.Waves.Length)
            {
                Phase = HoardPhase.Won;
                Refresh();
                return;
            }
            Phase = HoardPhase.Results;
            sequence = FinishWave();
            Refresh();
        }

        IEnumerator FinishWave()
        {
            float until = View.Clock + .65f;
            while (View.Clock < until) yield return null;
            if (WaveIndex == 1 || WaveIndex == 4)
            {
                Hand = Perks.Deal(cardRandom, Stock == Level.JarCapacity);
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
            if (Paused || Phase != HoardPhase.Perk || Hand == null || index < 0 || index >= Hand.Length) return;
            Perk perk = Hand[index];
            Hand = null;
            if (Perks.Add(perk) && perk == Perk.Restore) Stock = Mathf.Min(Level.JarCapacity, Stock + 4);
            Phase = HoardPhase.Results;
            sequence = NextWave();
            Refresh();
        }

        IEnumerator NextWave()
        {
            WaveIndex++;
            rewardUsed = 0;
            Swaps = Level.BaseSwaps + (Perks.Has(Perk.MoreSwaps) ? 1 : 0);
            Phase = HoardPhase.Resolve;
            List<Cell> filled = Board.Refill(false);
            Refresh();
            View.AnimateProducts(null, filled);
            if (filled.Count > 0)
            {
                float until = View.Clock + .2f;
                while (View.Clock < until) yield return null;
                IEnumerator settle = Settle(null, null, false);
                while (settle.MoveNext()) yield return null;
            }
            Phase = HoardPhase.Prepare;
            Refresh();
        }

        public void TogglePause()
        {
            if (Board == null || Phase == HoardPhase.Home) return;
            Paused = !Paused;
            Pointer.ResetGesture();
            Refresh(Phase != HoardPhase.Resolve);
        }

        void Refresh(bool board = true)
        {
            if (board) View.DrawBoard(Board);
            View.DrawHud(this);
            View.ShowHighlights(this);
        }
    }
}
