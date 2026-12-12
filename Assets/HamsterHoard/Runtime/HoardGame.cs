using System;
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
        const double AutosaveInterval = 6;
        public HoardLevel Level;
        public HoardView View;
        public HoardPointer Pointer;
        public HoardBoard Board { get; private set; }
        public PerkSet Perks { get; private set; }
        public HoardBattle Battle { get; private set; }
        public HoardPhase Phase { get; private set; }
        public bool FastBattle { get; private set; }
        internal void ToggleSpeed()
        {
            if (Phase != HoardPhase.Battle || !BoardControlsAvailable) return;
            FastBattle = !FastBattle;
            Refresh(false);
        }

        public bool Paused { get; private set; }
        public bool CodexOpen { get; private set; }
        public int WaveIndex { get; private set; }
        public int BestWave { get; private set; }
        public int CastleHealth { get; private set; }
        public int Swaps { get; private set; }
        public int Guide { get; private set; }
        public Perk[] Hand { get; private set; }
        bool CanEnterField => Phase == HoardPhase.Home && !View.OpeningGiftBox;
        bool BoardControlsAvailable => !Paused && !CodexOpen && !View.OpeningGiftBox;
        internal bool CanUseBoard => Phase == HoardPhase.Prepare && BoardControlsAvailable;
        internal bool CanTapBoard => (Phase == HoardPhase.Prepare || Phase == HoardPhase.Battle) && BoardControlsAvailable;
        public bool CanInteract => CanUseBoard && Swaps > 0;
        public Wave Wave { get; private set; }
        System.Random cardRandom;
        int cardDraws, activeSlot = -1;
        double playSeconds, nextAutosave;
        internal HoardSaveStore Saves { get; set; } = new HoardSaveStore();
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
            View.PlayGiftBoxOpening();
            Refresh();
        }

        public void EnterField()
        {
            if (!CanEnterField) return;
            View.PlayGiftBoxOpening();
            Phase = HoardPhase.Prepare;
            Refresh();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F11)) HoardMainMenu.ToggleDisplay();
            float elapsed = Time.unscaledDeltaTime;
            float delta = Mathf.Min(elapsed, .065f);
            if (View.OpeningGiftBox)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
                    View.FinishGiftBoxOpening();
                else View.TickGiftBoxOpening(delta);
                if (!View.OpeningGiftBox) Refresh(false);
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (Phase == HoardPhase.Home && !CodexOpen) View.MainMenu.Back();
                else TogglePause();
            }
            else if (Input.GetKeyDown(KeyCode.F)) ToggleSpeed();
            if (Phase != HoardPhase.Home && Phase != HoardPhase.Lost && !Paused && !CodexOpen)
                playSeconds += elapsed;
            bool accelerate = FastBattle && Phase == HoardPhase.Battle;
            Advance(delta);
            // Keep collision and movement steps at their normal size.
            if (accelerate && Phase == HoardPhase.Battle) Advance(delta);
            if (activeSlot >= 0 && playSeconds >= nextAutosave && !Paused && !CodexOpen) SaveRun();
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
            if (focused || Board == null) return;
            if (Pointer) Pointer.ResetGesture();
            SaveRun();
            PlayerPrefs.Save();
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused || Board == null) return;
            SaveRun();
            PlayerPrefs.Save();
        }

        void OnApplicationQuit()
        {
            SaveRun();
            PlayerPrefs.Save();
        }

        internal bool StartSlot(int slot)
        {
            if (!CanEnterField || !HoardSaveStore.ValidSlot(slot) || Saves.Exists(slot)) return false;
            activeSlot = slot;
            FastBattle = false;
            View.PlayGiftBoxOpening();
            Restart(PlayerPrefs.GetInt(GuideKey) == 0);
            return true;
        }

        internal bool ResumeSlot(int slot)
        {
            if (!CanEnterField) return false;
            HoardRunSave save = Saves.Read(slot);
            if (save == null) return false;

            activeSlot = slot;
            sequence = null;
            Battle = null;
            Paused = CodexOpen = false;
            pendingChestMoves = 0;
            WaveIndex = save.WaveIndex;
            Wave = Level.WaveAt(WaveIndex);
            BestWave = PlayerPrefs.GetInt(BestWaveKey);
            CastleHealth = save.CastleHealth;
            Swaps = save.Swaps;
            Guide = save.Guide;
            Hand = save.Phase == HoardPhase.Perk ? save.Hand : null;
            playSeconds = save.PlaySeconds;
            Perks = new PerkSet();
            foreach (Perk perk in save.Permanent) Perks.Add(perk);
            Perks.WaveBonus = save.WaveBonus >= 0 ? (Perk?)save.WaveBonus : null;
            Board = HoardBoard.Restore(save.Seed, save.BoardDraws, save.Tiles);
            ResetCardRandom(save.CardDraws);
            RecordDevices();
            Phase = save.Phase;
            Pointer.ResetGesture();
            View.ResetView();
            if (Phase == HoardPhase.Battle)
            {
                CreateBattle();
                Battle.Restore(save.Battle);
                View.HideStoredSnacks();
            }
            else if (Phase == HoardPhase.Perk || Phase == HoardPhase.Lost) View.HideStoredSnacks();
            View.PlayGiftBoxOpening();
            Refresh();
            if (Battle != null) View.DrawBattle(Battle);
            SaveRun();
            return true;
        }

        internal void ReturnHome()
        {
            if (Phase == HoardPhase.Home) return;
            View.FinishGiftBoxOpening();
            // Complete the current transition before saving. No battle time advances while returning home.
            while (sequence != null && (Phase == HoardPhase.Resolve || Phase == HoardPhase.Results))
            {
                View.TickEffects(.1f);
                if (!sequence.MoveNext()) sequence = null;
            }
            SaveRun();
            activeSlot = -1;
            FastBattle = false;
            Paused = CodexOpen = false;
            Battle = null;
            Hand = null;
            sequence = null;
            Phase = HoardPhase.Home;
            Pointer.ResetGesture();
            View.ResetView();
            Refresh();
        }

        void ResetCardRandom(int draws)
        {
            cardRandom = new System.Random(Level.Seed ^ 0x6A4C19F1);
            // Each card drawn consumes one sample of the seeded generator.
            for (int i = 0; i < draws; i++) cardRandom.Next();
            cardDraws = draws;
        }

        void SaveRun()
        {
            if (activeSlot < 0 || Board == null) return;
            if (Phase != HoardPhase.Prepare && Phase != HoardPhase.Battle && Phase != HoardPhase.Perk && Phase != HoardPhase.Lost)
                return;
            var perks = new List<Perk>();
            for (int i = 0; i < (int)Perk.Restore; i++)
                if (Perks.Has((Perk)i)) perks.Add((Perk)i);
            Saves.Write(activeSlot, new HoardRunSave
            {
                Version = HoardRunSave.CurrentVersion, Phase = Phase, WaveIndex = WaveIndex,
                CastleHealth = CastleHealth, Swaps = Swaps + pendingChestMoves, Guide = Guide,
                Seed = Board.Seed, BoardDraws = Board.Draws, Tiles = Board.Capture(), CardDraws = cardDraws,
                Permanent = perks.ToArray(), WaveBonus = (int?)Perks.WaveBonus ?? -1, Hand = Hand,
                Battle = Phase == HoardPhase.Battle ? Battle.Capture() : null,
                PlaySeconds = playSeconds, LastPlayedUtc = DateTime.UtcNow.Ticks
            });
            nextAutosave = playSeconds + AutosaveInterval;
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
            playSeconds = 0;
            Perks = new PerkSet();
            Board = Level.OpeningBoard(guide ? HoardLevel.DefaultSeed : Level.Seed);
            RecordDevices();
            ResetCardRandom(0);
            Guide = guide ? 1 : 0;
            Phase = HoardPhase.Prepare;
            Pointer.ResetGesture();
            View.ResetView();
            Refresh();
            SaveRun();
        }

        public void SkipGuide()
        {
            if (Guide == 0 || !CanInteract) return;
            Guide = 0;
            StoreGuide();
            Refresh();
            SaveRun();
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
                Refresh(false);
                SaveRun();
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
            SaveRun();
        }

        internal void ReceiveChestMoves(int moves)
        {
            pendingChestMoves -= moves;
            Swaps += moves;
            Refresh(false);
        }

        internal bool AllowsSwap(Cell source, Cell target) => CanInteract && Board.CanSwap(source, target) &&
            (Guide != 1 || source.Equals(HoardBoard.GuideSource) && target.Equals(HoardBoard.GuideTarget)) &&
            (Guide != 2 || source.Equals(HoardBoard.GuideTarget) && target.Equals(HoardBoard.GuideMove));

        public void Swap(Cell source, Cell target)
        {
            if (!AllowsSwap(source, target)) return;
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
            else
            {
                Refresh();
                SaveRun();
            }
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
            CreateBattle();
            View.StashSnacks();
            Refresh();
            SaveRun();
        }

        void CreateBattle()
        {
            Battle = new HoardBattle(Board, Level, Perks, Wave);
            Battle.EnemyDefeated = View.CheerForDefense;
            Battle.Fired = View.Fire;
            Battle.Impact = View.Impact;
            Battle.WallBroken = cell => { View.BreakWall(cell); View.DrawBoard(Board); };
            Battle.Interrupted = () => Phase == HoardPhase.Lost;
            Battle.ReachedCastle = _ =>
            {
                CastleHealth--;
                View.CastleHit();
                if (CastleHealth == 0) Phase = HoardPhase.Lost;
                Refresh();
                if (Phase == HoardPhase.Lost) SaveRun();
            };
        }

        void WaveFinished()
        {
            View.Audio.Victory();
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
            float until = View.Clock + .85f;
            while (View.Clock < until) yield return null;
            int cleared = WaveIndex + 1;
            if (cleared % 3 == 2)
            {
                Hand = Perks.Deal(cardRandom, CastleHealth == CastleMaxHealth, includeWaveBonuses: cleared >= 8);
                cardDraws += Hand.Length;
                Phase = HoardPhase.Perk;
                Refresh();
                SaveRun();
            }
            else
            {
                IEnumerator next = NextWave();
                while (next.MoveNext()) yield return null;
            }
        }

        public void Choose(int index)
        {
            if (!BoardControlsAvailable || Phase != HoardPhase.Perk || Hand == null || index < 0 || index >= Hand.Length) return;
            float until = View.Panels.PlayPerkChoice(index, View.Clock);
            Perk perk = Hand[index];
            Hand = null;
            if (perk == Perk.Restore) CastleHealth = Mathf.Min(CastleMaxHealth, CastleHealth + RestoreHealth);
            else if (perk >= Perk.ReserveSwaps) Perks.WaveBonus = perk;
            else Perks.Add(perk);
            Phase = HoardPhase.Results;
            sequence = FinishPerkChoice(until);
            Refresh();
        }

        IEnumerator FinishPerkChoice(float until)
        {
            while (View.Clock < until) yield return null;
            IEnumerator next = NextWave();
            while (next.MoveNext()) yield return null;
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
            SaveRun();
        }

        public void TogglePause()
        {
            if (View.OpeningGiftBox) return;
            if (CodexOpen) { ToggleCodex(); return; }
            if (Board == null || Phase == HoardPhase.Home || Phase == HoardPhase.Lost || View.Panels.PerkChoicePlaying) return;
            Paused = !Paused;
            Pointer.ResetGesture();
            Refresh(false);
            if (Paused) SaveRun();
        }

        public void ToggleCodex()
        {
            if (Board == null || View.OpeningGiftBox || View.Panels.PerkChoicePlaying) return;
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
