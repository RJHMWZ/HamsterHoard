using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;

#if UNITY_EDITOR
namespace HamsterHoard
{
    public sealed class HoardCapturePilot : MonoBehaviour
    {
        public const string Work = "Temp/HoardPlaytest";
        const string Guide = "HamsterHoard.Guide";
        int originalGuide, originalBestWave;
        readonly int[] originalUnlocks = new int[(int)Snack.SwapBox];
        bool prefsCaptured;
        HoardGame game;
        HoardLevel originalLevel, testLevel;

        IEnumerator Start()
        {
            string mode = File.ReadAllText(Work + ".mode").Trim();
            originalGuide = PlayerPrefs.GetInt(Guide, -1);
            originalBestWave = PlayerPrefs.GetInt(HoardGame.BestWaveKey, -1);
            for (int i = 0; i < originalUnlocks.Length; i++)
                originalUnlocks[i] = PlayerPrefs.GetInt(HoardGame.CodexKey + (Snack)(i + 1), -1);
            prefsCaptured = true;
            game = FindObjectOfType<HoardGame>();
            yield return null;
            yield return null;
            IEnumerator steps = Run(mode);
            string result = "OK";
            while (true)
            {
                object current;
                try
                {
                    if (!steps.MoveNext()) break;
                    current = steps.Current;
                }
                catch (Exception error)
                {
                    result = error.ToString();
                    break;
                }
                yield return current;
            }
            RestoreLevel();
            RestorePreferences();
            File.WriteAllText(Work + "." + mode + ".result", result + "\n" + Screen.width + "x" + Screen.height);
        }

        public static Vector2Int Resolution(string mode)
        {
            if (mode == "film" || mode == "film-field") return new Vector2Int(960,540);
            if (mode == "classic") return new Vector2Int(1280,960);
            if (mode == "deck") return new Vector2Int(1280,800);
            if (mode == "ultra") return new Vector2Int(2560,1080);
            if (mode.StartsWith("desktop-", StringComparison.Ordinal)) return new Vector2Int(1920, 1080);
            return new Vector2Int(1080, mode == "narrow" || mode == "endless" ||
                mode.EndsWith("-narrow", StringComparison.Ordinal) ? 2362 : 1920);
        }

        IEnumerator Run(string mode)
        {
            Require(new Vector2Int(Screen.width, Screen.height) == Resolution(mode), "Game View preset");
            bool desktop = mode.StartsWith("desktop-", StringComparison.Ordinal);
            if (desktop) mode = mode.Substring(8);
            Require(game.Phase == HoardPhase.Home && game.View.Home.activeSelf, "Normal scene entrance");
            Require(!game.View.MainMenu.StartButton.IsInteractable(), "The home menu is locked during the startup opening");
            var startup = WaitForTransition();
            while (startup.MoveNext()) yield return startup.Current;
            Require(game.View.MainMenu.StartButton.IsInteractable(), "The startup opening enables the home menu");
            if (mode == "film")
            {
                yield return new WaitForSecondsRealtime(.25f);
                for (int i = 0; i < 96; i++)
                {
                    game.View.MainMenu.PreviewTime = i/24f;
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    Capture($"Temp/HoardFilm/{i:000}.png");
                }
                game.View.MainMenu.PreviewTime = null;
                yield break;
            }
            if (mode == "look" || mode == "look-narrow" || mode == "classic" || mode == "deck" || mode == "ultra")
            {
                string path = "Temp/" + Screen.width + "x" + Screen.height;
                var menu = game.View.MainMenu;
                foreach (float t in new[] { .5f, 1.9f, 2.65f })
                {
                    menu.PreviewTime = t;
                    yield return new WaitForSecondsRealtime(.18f);
                    yield return new WaitForEndOfFrame();
                    Capture(path + "-hero" + Mathf.RoundToInt(t*100) + ".png");
                }
                menu.PreviewTime = null;
                game.EnterField();
                var curtain = WaitForTransition();
                while (curtain.MoveNext()) yield return curtain.Current;
                game.Restart(true);
                yield return new WaitForEndOfFrame();
                Capture(path + "-field.png");
                Drag(HoardBoard.GuideSource,HoardBoard.GuideTarget);
                while (game.Phase == HoardPhase.Resolve) yield return null;
                Require(game.Guide == 2, "First gesture reaches the board");
                Drag(HoardBoard.GuideTarget,HoardBoard.GuideMove);
                while (game.Phase == HoardPhase.Resolve) yield return null;
                Require(game.Guide == 3, "Second gesture reaches the board");
                game.SkipGuide();
                yield return new WaitForEndOfFrame();
                Capture(path + "-prepare.png");
                var spend = SpendMoves();
                while (spend.MoveNext()) yield return spend.Current;
                while (game.Phase == HoardPhase.Battle && game.Battle.Time < 2.7f) yield return null;
                yield return new WaitForEndOfFrame();
                Capture(path + "-defend.png");
                yield break;
            }
            if (mode == "menu" || mode == "menu-narrow")
            {
                using var flow = RequireMainMenu(mode == "menu-narrow");
                while (flow.MoveNext()) yield return flow.Current;
                yield break;
            }
            if (mode == "codex" || mode == "codex-narrow")
            {
                var flow = RequireCatalogue(mode == "codex-narrow");
                while (flow.MoveNext()) yield return flow.Current;
                yield break;
            }
            if (mode == "perks" || mode == "perks-narrow")
            {
                using var cards = RequirePerkCards(mode == "perks-narrow");
                while (cards.MoveNext()) yield return cards.Current;
                yield break;
            }
            game.EnterField();
            var opening = WaitForTransition();
            while (opening.MoveNext()) yield return opening.Current;
            Require(game.Phase == HoardPhase.Prepare && !game.View.Home.activeSelf, "Title leaves the field");
            Require(game.View.Panels.DayLabel.text == "第一天", "The first day has no subtitle");
            RequireCenteredLayout();
            if (mode == "guests" || mode == "film-field")
            {
                originalLevel = game.Level;
                testLevel = Instantiate(originalLevel);
                testLevel.Waves = new[] { new Wave(
                    new Arrival(.1f, 0, Neighbor.Mouse, 1, 0),
                    new Arrival(.1f, 2, Neighbor.Squirrel, 1, 0),
                    new Arrival(.1f, 4, Neighbor.Turtle, 1, 0),
                    new Arrival(.1f, 6, Neighbor.Raccoon, 1, 0)) };
                game.Level = testLevel;
                game.Restart(false);
                if (mode == "film-field")
                {
                    var cadence = Time.captureDeltaTime;
                    try
                    {
                        Time.captureFramerate = 24;
                        var play = SpendMoves();
                        bool recordingMoves = true;
                        for (int frame = 0; frame < 192; frame++)
                        {
                            if (recordingMoves && frame >= 12) recordingMoves = play.MoveNext();
                            yield return new WaitForEndOfFrame();
                            Capture($"Temp/HoardFieldFilm/{frame:000}.png");
                            yield return null;
                        }
                        Require(game.Battle != null && game.Battle.Time > 1,"Captured a live wave");
                        File.WriteAllText("Temp/HoardFieldFilm/time.txt",game.View.Clock.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    }
                    finally { Time.captureDeltaTime = cadence; }
                    yield break;
                }
                IEnumerator spend = SpendMoves();
                while (spend.MoveNext()) yield return spend.Current;
                var speed = game.View.Hud.transform.Find("Field notes/加速").GetComponent<UnityEngine.UI.Button>();
                yield return new WaitForEndOfFrame();
                Click(speed);
                Require(game.FastBattle, "Speed button enters double speed");
                float deadline = Time.realtimeSinceStartup + 5;
                var hatch = game.View.EntryTabs[0].GetComponentInChildren<HoardTray>();
                bool opened = false;
                while (game.Battle.Time < 1.65f && Time.realtimeSinceStartup < deadline)
                {
                    opened |= hatch.IsOpen && hatch.Lit;
                    yield return null;
                }
                Require(opened && !hatch.IsOpen && !hatch.Lit,"Hatch opens for the guest and closes after entry");
                var frames = new HashSet<Sprite>();
                for (int i = 0; i < 4; i++) frames.Add(game.View.Guests[i].Body.sprite);
                Require(game.Battle.Guests.Count == 4 && frames.Count == 4, "All four neighbors have distinct artwork");
                yield return new WaitForEndOfFrame();
                Capture(Work + ".guests.png");
                yield return null;
                Click(game.View.Pause);
                float time = game.Battle.Time;
                yield return new WaitForSecondsRealtime(.15f);
                Click(game.View.Panels.Restart);
                yield return new WaitForSecondsRealtime(.15f);
                Click(game.View.Panels.CancelRestart);
                yield return new WaitForSecondsRealtime(.15f);
                Require(game.Paused && time == game.Battle.Time, "Canceling restart preserves the paused battle");
                Click(game.View.Panels.Continue);
                yield return null;
                Click(speed);
                Require(!game.FastBattle, "Speed button restores normal speed");
                yield break;
            }
            if (mode == "merge")
            {
                IEnumerator merges = RequireMergeFeedback();
                while (merges.MoveNext()) yield return merges.Current;
                yield break;
            }
            if (mode == "endless")
            {
                IEnumerator endless = RequireEndlessTransition();
                while (endless.MoveNext()) yield return endless.Current;
                IEnumerator faces = RequireHamsterExpressions();
                while (faces.MoveNext()) yield return faces.Current;
                yield break;
            }
            var launcher = new Cell(2, 4);
            Require(game.Board[launcher].Kind == Snack.Cookie && game.Board[launcher].Level == 1 &&
                    game.Board[new Cell(5, 4)].Kind == Snack.Walnut && game.Board[new Cell(5, 4)].Level == 2 &&
                    game.Board.FindMatches().Count == 0, "Opening preview has real devices and no accidental matches");
            RequireCookieTurn(launcher);
            RequireCookieSplash(false);
            RequireCookieSplash(true);
            Require(game.View.Cells.Length == 64 && !game.View.FieldMat.enabled &&
                    game.View.FieldMat.GetComponentInChildren<HoardTray>() && game.View.Castle.sprite.name == "Base_SnackCastle",
                "The enamel tray and castle render above the table");
            Require(game.View.EntryTabs.Length == HoardBoard.Cols && !game.View.Stage.Find("Foreground entry dust") &&
                    !game.View.Stage.Find("Enemy entries and active paths") && !game.View.Hud.transform.Find("Start defense"),
                "Eight hatches mark the entry lanes");
            for (int lane = 0; lane < game.View.EntryTabs.Length; lane++)
            {
                var tab = game.View.EntryTabs[lane];
                var rect = tab.rectTransform;
                Vector2 center = game.View.BoardRoot.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
                var hatch = tab.GetComponentInChildren<HoardTray>();
                Require(!tab.enabled && hatch && !hatch.IsOpen && !hatch.raycastTarget &&
                        tab.transform.parent.GetSiblingIndex() < game.View.TallUnits.GetSiblingIndex() &&
                        (center - HoardView.GuestFoot(lane, HoardBattle.StartY)).sqrMagnitude < .001f,
                    "Hatch is below the sprites and centered on its lane's spawn point");
                float gap = -HoardView.BoardHeight * .5f - center.y - rect.rect.height * .5f;
                Require(gap >= 80,
                    "The entry row has breathing room below the board");
            }
            Require(game.View.Art.MouseRunUp.Length == 4 && game.View.Art.Chests.Length == 4, "Separated sprite bindings");
            RequireProjectSprites();
            Require(game.Wave.Arrivals.Length == 1 && game.Wave.Arrivals[0].Lane == 3 &&
                    game.Wave.Arrivals[0].Count == 3, "Normal first wave is loaded from PantryRaid");
            foreach (Snack kind in new[] { Snack.Seed, Snack.Cookie, Snack.Jelly, Snack.Walnut })
                for (int level = 1; level <= 3; level++)
                    Require(game.View.Art.Tile(new Tile(kind, level)).name.Contains($"_Lv{level:00}_"), "Device family level mapping");

            foreach (var corner in new[] { new Cell(0, 0), new Cell(0, 7), new Cell(7, 0), new Cell(7, 7) })
            {
                Restart();
                var across = new Cell(corner.Row, corner.Col == 0 ? 1 : 6);
                var adjacent = game.Board.CanSwap(corner, across) ? across : new Cell(corner.Row == 0 ? 1 : 6, corner.Col);
                Tile original = game.Board[corner];
                Tile before = game.Board[adjacent];
                int swaps = game.Swaps;
                Tap(corner);
                Tap(adjacent);
                Require(game.Phase == HoardPhase.Prepare && game.Swaps == swaps &&
                    game.Board[corner].Equals(original) && game.Board[adjacent].Equals(before), "Adjacent taps leave the board alone");
                RequirePlainBoard();
                Drag(corner, adjacent);
                Require(game.Phase == HoardPhase.Resolve && game.Board[corner].Equals(before), $"Swap corner {corner.Row},{corner.Col}");
                RequirePlainBoard();
            }
            Restart();
            game.Restart(true);
            if (desktop)
            {
                yield return new WaitForEndOfFrame();
                Capture(Work + ".guide.png");
            }
            Require(game.Guide == 1 && game.View.TipBox.gameObject.activeSelf, "Contextual tutorial");
            Require(((RectTransform)game.View.Skip.transform).anchoredPosition.y > 0,
                "The tutorial skip action stays above the board");
            int moves = game.Swaps;
            Require(game.View.Swaps.text == moves.ToString() && HeartsMatchHealth(), "HUD shows moves and five full hearts");
            Drag(HoardBoard.GuideSource, HoardBoard.GuideTarget);
            float limit = Time.realtimeSinceStartup + 4;
            while (game.Guide == 1 && Time.realtimeSinceStartup < limit)
            {
                RequirePlainBoard();
                yield return null;
            }
            Require(game.Guide == 2 && game.Swaps == moves - 1 && game.Board[HoardBoard.GuideTarget].Equals(new Tile(Snack.Seed, 1)),
                "Screen-coordinate drag merged into a working seed device");
            Require(game.View.Swaps.text == game.Swaps.ToString(), "Move counter updates after swapping");
            Require(game.View.Pieces[HoardBoard.GuideTarget.Index].Body.sprite.name == "Tower_Seed_Lv01_Slingshot",
                "Merged device displays the level-one sprite");
            RequirePlainBoard();
            Drag(HoardBoard.GuideTarget, HoardBoard.GuideMove);
            limit = Time.realtimeSinceStartup + 4;
            while (game.Guide == 2 && Time.realtimeSinceStartup < limit) yield return null;
            Require(game.Guide == 3 && game.Swaps == moves - 2 && game.Board[HoardBoard.GuideMove].Level == 1,
                "Device moved by one cell and retained its level");
            Require(!game.View.TipBox.gameObject.activeSelf && !game.View.TipArrow.enabled,
                "The last tutorial step has no bottom hint");
            yield return new WaitForEndOfFrame();
            Capture(desktop ? Work + ".prepare.png" : mode == "wide" ? "Docs/Playtest/preparation-1080x1920.png" : Work + ".narrow.png");

            IEnumerator planning = SpendMoves();
            while (planning.MoveNext()) yield return planning.Current;
            Require(game.Guide == 0 && game.View.Swaps.text == "0",
                "Battle starts after the last swap and closes the tutorial");
            RequireCookieTurn(launcher);
            RequirePlainBoard();
            bool firstFired = false;
            var firstBattle = game.Battle;
            firstBattle.Fired += _ => firstFired = true;
            limit = Time.realtimeSinceStartup + 20;
            while ((game.WaveIndex == 0 || game.Phase == HoardPhase.Resolve) && Time.realtimeSinceStartup < limit)
                yield return null;
            Require(firstFired && game.WaveIndex == 1 && game.Phase == HoardPhase.Prepare &&
                game.View.Panels.DayLabel.text == "第二天", "Real fire and advance into the second day");
            Require(!game.View.TipBox.gameObject.activeSelf, "Normal preparation has no bottom hint");
            if (mode == "narrow") yield break;

            planning = SpendMoves();
            while (planning.MoveNext()) yield return planning.Current;
            bool pictured = false;
            var secondBattle = game.Battle;
            limit = Time.realtimeSinceStartup + 24;
            while (game.Phase == HoardPhase.Battle && Time.realtimeSinceStartup < limit)
            {
                if (!pictured && secondBattle.Time >= 2.5f && secondBattle.Guests.Count >= 2 && MidHop(secondBattle))
                {
                    RequireProjectSprites();
                    yield return new WaitForEndOfFrame();
                    Capture(desktop ? Work + ".battle.png" : "Docs/Playtest/battle-1080x1920.png");
                    pictured = true;
                }
                yield return null;
            }
            Require(pictured, "Actual battle screenshot shows two living enemies");
            limit = Time.realtimeSinceStartup + 4;
            while (game.Phase != HoardPhase.Perk && Time.realtimeSinceStartup < limit) yield return null;
            Require(game.Hand != null && game.Hand.Length == 3, "Wave two enters three-choice overlay");
            game.View.Panels.PerkButtons[0].onClick.Invoke();
            limit = Time.realtimeSinceStartup + 4;
            while ((game.WaveIndex < 2 || game.Phase == HoardPhase.Resolve) && Time.realtimeSinceStartup < limit)
                yield return null;
            Require(game.WaveIndex == 2 && game.Phase == HoardPhase.Prepare, "Perk selection advances next wave");

            originalLevel = game.Level;
            testLevel = Instantiate(originalLevel);
            testLevel.Waves = (Wave[])originalLevel.Waves.Clone();
            testLevel.Waves[0] = new Wave(
                new Arrival(.12f, 0, Neighbor.Mouse, 1, 0),
                new Arrival(.12f, 3, Neighbor.Mouse, 1, 0),
                new Arrival(.12f, 7, Neighbor.Mouse, 2, .8f));
            game.Level = testLevel;
            Restart();
            var wall = new Cell(7, 7);
            game.Board[wall] = new Tile(Snack.Walnut, 1);
            game.Board[new Cell(2, 3)] = new Tile(Snack.Seed, 3);
            game.View.DrawBoard(game.Board);
            planning = SpendMoves();
            while (planning.MoveNext()) yield return planning.Current;
            var edgeBattle = game.Battle;
            var seen = new Dictionary<int, (int Lane, float Y)>();
            var edgeLeaks = new HashSet<int>();
            int wallBreaks = 0;
            bool held = false, followed = false, continued = false, exactLeaks = true, castleReacted = false;
            bool hopped = false, landingSquash = false;
            edgeBattle.WallBroken += cell => { if (cell.Equals(wall)) wallBreaks++; };
            edgeBattle.ReachedCastle += guest =>
            {
                exactLeaks &= edgeLeaks.Add(guest.Order) && guest.Y <= HoardBattle.GoalY &&
                    game.CastleHealth == HoardGame.CastleMaxHealth - edgeLeaks.Count && HeartsMatchHealth();
            };
            limit = Time.realtimeSinceStartup + 75;
            while (game.Phase == HoardPhase.Battle && edgeBattle.Time < 24 && Time.realtimeSinceStartup < limit)
            {
                castleReacted |= edgeLeaks.Count > 0 && game.View.Castle.color != Color.white;
                for (int i = 0; i < edgeBattle.Guests.Count; i++)
                {
                    Guest guest = edgeBattle.Guests[i];
                    var unit = game.View.Guests[i];
                    if (seen.TryGetValue(guest.Order, out var last))
                        Require(guest.Lane == last.Lane && guest.Y <= last.Y, "Enemy moves up and holds its spawn lane");
                    else
                        Require(Mathf.Abs(guest.Y - HoardBattle.StartY) < .07f && unit.Body.color.a == 0,
                            "Spawn starts inside the burrow");
                    float age = edgeBattle.Time - guest.SpawnedAt;
                    float lift = unit.Body.rectTransform.anchoredPosition.y - unit.Rest.y;
                    hopped |= age < HoardView.EntryHopDuration && lift > 14 && unit.Body.rectTransform.localScale.y > 1.04f;
                    landingSquash |= age > HoardView.EntryHopDuration * .55f && age < HoardView.EntryHopDuration &&
                        unit.Body.rectTransform.localScale.y < .97f;
                    seen[guest.Order] = (guest.Lane, guest.Y);
                    if (guest.Lane != 7) continue;
                    held |= guest.Queued && Mathf.Abs(guest.Y - (wall.Row + .49f)) < .001f;
                    followed |= guest.Queued && Mathf.Abs(guest.Y - (wall.Row + 1.02f)) < .001f;
                    continued |= wallBreaks == 1 && guest.Y < wall.Row;
                }
                yield return null;
            }
            Require(seen.Count == 4 && edgeBattle.Complete && held && followed && continued && hopped && landingSquash && wallBreaks == 1,
                $"Edge wave at {edgeBattle.Time:0.00}s, spawns {seen.Count}, blocks {held}, queues {followed}, resumes {continued}, breaks {wallBreaks}");
            Require(exactLeaks && edgeLeaks.Count == 3 && castleReacted,
                "Both outside lanes reach the top and trigger castle feedback and one inventory deduction per enemy");

            testLevel.Waves[0] = new Wave(
                new Arrival(0, 0, Neighbor.Raccoon, 1, 0),
                new Arrival(0, 7, Neighbor.Mouse, 4, 0));
            Restart();
            planning = SpendMoves();
            while (planning.MoveNext()) yield return planning.Current;
            HoardBattle lastBattle = game.Battle;
            lastBattle.Tick(.01f);
            Guest lastGuest = lastBattle.Guests[lastBattle.Guests.Count - 1];
            foreach (Guest guest in lastBattle.Guests)
            {
                if (guest != lastGuest) guest.Y = HoardBattle.GoalY + .01f;
                guest.Called = true;
            }
            int hits = 0;
            lastBattle.ReachedCastle += _ =>
            {
                hits++;
                Require(game.CastleHealth == 5 - hits && HeartsMatchHealth(),
                    "Every enemy dims one heart and all five remain visible");
            };
            lastBattle.Tick(.05f);
            Require(hits == 4 && game.Phase == HoardPhase.Battle, "The castle stays in battle at one heart");
            yield return new WaitForEndOfFrame();
            Capture(Work + ".one-heart.png");
            lastGuest.Y = HoardBattle.GoalY + .01f;
            lastBattle.Tick(.05f);
            Require(hits == 5 && game.Phase == HoardPhase.Lost, "Five hits cause defeat");
            yield return new WaitForEndOfFrame();
            Capture(Work + ".lost.png");
            RestoreLevel();
            Restart();
            Require(game.WaveIndex == 0 && game.CastleHealth == 5 && HeartsMatchHealth() && game.Battle == null &&
                    game.View.Pieces[new Cell(2, 4).Index].Body.sprite.name == "Tower_Cookie_Lv01_SpoonLauncher",
                "Menu restart restores the initial wave, stock and official sprites");
        }

        void RequireCenteredLayout()
        {
            Vector2 center = Vector2.one * .5f;
            foreach (var rect in game.View.BoardRoot.GetComponentsInChildren<RectTransform>(true))
                Require(rect.anchorMin != rect.anchorMax || rect.anchorMin == center,
                    $"Fixed layout uses the center anchor: {rect.name}");
            HoardView view = game.View;
            Require(view.FieldMat.transform.parent == view.BoardRoot && view.Cells[0].transform.IsChildOf(view.BoardRoot) &&
                view.Pieces[0].transform.IsChildOf(view.BoardRoot) && game.Pointer.transform.parent == view.BoardRoot &&
                view.EntryTabs[0].transform.IsChildOf(view.BoardRoot) && view.Castle.transform.IsChildOf(view.BoardRoot) &&
                view.EffectsRoot.parent == view.BoardRoot && view.Hud.transform.parent == view.Stage,
                "Board art, gameplay, and input share a movable parent outside the HUD");
            for (int i = 0; i < HoardBoard.Count; i++)
            {
                Cell cell = Cell.FromIndex(i);
                Require(HoardView.CellAt(HoardView.Center(cell.Col, cell.Row)).Equals(cell),
                    "Centered board coordinates round-trip for every cell");
            }
        }

        IEnumerator<object> RequirePerkCards(bool narrow)
        {
            string prefix = "HamsterHoard.Playtest.Cards." + Guid.NewGuid().ToString("N") + ".";
            var originalSaves = game.Saves;
            bool originalBackground = Application.runInBackground;
            Application.runInBackground = true;
            game.Saves = new HoardSaveStore(prefix);
            try
            {
                Require(game.StartSlot(0), "Create a temporary save for the three-choice overlay");
                game.ReturnHome();
                var save = game.Saves.Read(0);
                Require(save != null, "The temporary save is readable");
                save.Phase = HoardPhase.Perk;
                save.WaveIndex = 1;
                save.Swaps = 0;
                save.Guide = 0;
                save.Hand = new[] { Perk.JellySlow, Perk.ReserveSwaps, Perk.WalnutHealth };
                game.Saves.Write(0, save);
                Require(game.ResumeSlot(0), "Resume a pending three-choice hand through the normal game flow");
                var opening = WaitForTransition();
                while (opening.MoveNext()) yield return opening.Current;

                var cards = game.View.Panels.PerkButtons;
                Require(cards.Length == 3 && !cards[0].IsInteractable(), "The hand cannot be clicked while it is being dealt");
                yield return new WaitForSecondsRealtime(.18f);
                Require(CardMotion(cards[0]).alpha > CardMotion(cards[1]).alpha &&
                    CardMotion(cards[1]).alpha > CardMotion(cards[2]).alpha, "Cards enter from left to right");
                yield return new WaitForSecondsRealtime(.43f);
                yield return new WaitForEndOfFrame();
                float lastX = float.NegativeInfinity;
                float cardY = cards[0].transform.position.y;
                for (int i = 0; i < cards.Length; i++)
                {
                    var card = cards[i];
                    Require(card.IsInteractable() && card.transform.position.x > lastX &&
                        Mathf.Approximately(card.transform.position.y, cardY), "The three dealt cards align on a single row");
                    lastX = card.transform.position.x;
                    var labels = card.GetComponentsInChildren<UnityEngine.UI.Text>();
                    Require(labels.Length == 4 && Array.TrueForAll(labels, label => label.cachedTextGenerator.characterCountVisible > 0 &&
                        label.preferredWidth <= label.rectTransform.rect.width), "Every line fits inside the card");
                }
                RequireProjectSprites();
                Capture(narrow ? "Temp/HoardPerkCards-narrow.png" : "Temp/HoardPerkCards.png");
                Click(cards[1]);
                game.Choose(0);
                game.TogglePause();
                Require(game.Hand == null && game.Perks.WaveBonus == Perk.ReserveSwaps && !game.Perks.Has(Perk.JellySlow) &&
                    !game.Paused && game.Phase == HoardPhase.Results && cards[1].gameObject.activeInHierarchy &&
                    Array.TrueForAll(cards, card => !card.IsInteractable()), "The selected card is committed once and locks the deck");
                float sampleAt = game.View.Clock + .36f;
                while (game.View.Clock < sampleAt) yield return null;
                yield return new WaitForEndOfFrame();
                Material surface = cards[1].targetGraphic.material;
                Require(surface.shader.name == "HamsterHoard/UI/Card Dissolve" &&
                    surface.GetFloat("_Cut") > 0 && surface.GetFloat("_Cut") < 1 && CardMotion(cards[0]).alpha == 0,
                    "The selected artwork and type dissolve after the other cards leave");
                if (!narrow) Capture("Temp/HoardPerkCards-dissolve.png");
                float wait = Time.realtimeSinceStartup + 5;
                while (game.Phase != HoardPhase.Prepare && Time.realtimeSinceStartup < wait) yield return null;
                Require(game.Phase == HoardPhase.Prepare && game.WaveIndex == 2 && game.Swaps == game.Level.BaseSwaps + 2 &&
                    !cards[1].gameObject.activeInHierarchy, "The chosen reinforcement takes effect after the card dissolves");
            }
            finally
            {
                if (game.Phase != HoardPhase.Home) game.ReturnHome();
                game.Saves = originalSaves;
                PlayerPrefs.DeleteKey(prefix + "0");
                PlayerPrefs.Save();
                Application.runInBackground = originalBackground;
            }
        }

        static CanvasGroup CardMotion(UnityEngine.UI.Button card) => card.transform.parent.GetComponent<CanvasGroup>();

        IEnumerator RequireEndlessTransition()
        {
            originalLevel = game.Level;
            int openingWaves = originalLevel.Waves.Length;
            var lanes = new HashSet<int>();
            var patterns = new HashSet<string>();
            for (int i = openingWaves; i < openingWaves + 60; i++)
            {
                Wave wave = originalLevel.WaveAt(i);
                Wave repeated = originalLevel.WaveAt(i);
                if (i < openingWaves + 6) patterns.Add(string.Join(",", Array.ConvertAll(wave.Arrivals, arrival => arrival.Kind)));
                int guests = 0;
                for (int group = 0; group < wave.Arrivals.Length; group++)
                {
                    Arrival arrival = wave.Arrivals[group];
                    Require(arrival.Lane >= 0 && arrival.Lane < HoardBoard.Cols && arrival.Count > 0 &&
                        arrival.Equals(repeated.Arrivals[group]), "Endless groups are valid and deterministic");
                    lanes.Add(arrival.Lane);
                    guests += arrival.Count * (arrival.Kind == Neighbor.Raccoon ? 3 : 1);
                }
                Require(guests > 0 && guests <= game.View.Guests.Length, "Endless enemies fit the scene's guest pool");
            }
            Require(patterns.Count >= 6 && lanes.Count == HoardBoard.Cols, "Endless waves vary patterns and attack every lane");

            testLevel = Instantiate(originalLevel);
            testLevel.Waves = new Wave[openingWaves];
            for (int i = 0; i < openingWaves; i++) testLevel.Waves[i] = new Wave();
            testLevel.BaseSwaps = 1;
            game.Level = testLevel;
            PlayerPrefs.SetInt(HoardGame.BestWaveKey, 0);
            game.Restart(false);
            for (int i = 0; i < (int)Perk.Restore; i++) game.Perks.Add((Perk)i);
            for (int cleared = 1; cleared <= openingWaves; cleared++)
            {
                IEnumerator planning = SpendMoves();
                while (planning.MoveNext()) yield return planning.Current;
                if (cleared == 1)
                {
                    IEnumerator reveal = RequireSnackReveal();
                    while (reveal.MoveNext()) yield return reveal.Current;
                }
                float limit = Time.realtimeSinceStartup + 5;
                while (game.Phase != HoardPhase.Perk && game.Phase != HoardPhase.Prepare && Time.realtimeSinceStartup < limit)
                    yield return null;
                Require(game.BestWave == cleared && game.Perks.WaveBonus == null, "Clearing a wave records progress and expires its bonus");
                if (cleared % 3 == 2)
                {
                    Require(game.Hand != null && game.Hand.Length == 3, "A full hand is available after collecting every permanent upgrade");
                    Perk bonus = cleared == openingWaves ? Perk.ReserveSwaps : Perk.LoadedShots;
                    int choice = Array.IndexOf(game.Hand, bonus);
                    Require(choice >= 0, "Temporary upgrades remain available");
                    game.View.Panels.PerkButtons[choice].onClick.Invoke();
                    limit = Time.realtimeSinceStartup + 5;
                    bool revealed = false;
                    while (game.Phase != HoardPhase.Prepare && Time.realtimeSinceStartup < limit)
                    {
                        revealed |= game.View.RevealingSnacks;
                        yield return null;
                    }
                    Require(revealed, "The board animates its return after a perk is selected");
                }
                Require(game.Phase == HoardPhase.Prepare && game.WaveIndex == cleared, "The next defense begins after every clear");
            }
            Require(PlayerPrefs.GetInt(HoardGame.BestWaveKey) == openingWaves && game.Swaps == testLevel.BaseSwaps + 3 &&
                game.Wave.Arrivals.Length > 0 && game.View.Panels.DayLabel.text == "第九天",
                "Continue into generated wave with saved record and selected bonus");
            foreach (var arrival in game.Wave.Arrivals)
                Require(game.View.EntryTabs[arrival.Lane].GetComponentInChildren<HoardTray>().Lit,
                    "Generated attack lanes are previewed");

            IEnumerator spend = SpendMoves();
            while (spend.MoveNext()) yield return spend.Current;
            HoardBattle generated = game.Battle;
            for (int i = 0; i < HoardGame.CastleMaxHealth; i++) generated.ReachedCastle(new Guest());
            Require(game.Phase == HoardPhase.Lost && game.BestWave == openingWaves && game.View.Panels.Restart.gameObject.activeInHierarchy,
                "Defeat records completed days and offers a restart");
            game.Restart(false);
            Require(game.WaveIndex == 0 && game.BestWave == openingWaves && game.View.Panels.DayLabel.text == "第一天",
                "Restart returns to the first day and retains the record");
        }

        IEnumerator RequireMergeFeedback()
        {
            game.View.BoardRoot.anchoredPosition += new Vector2(21, -45);
            var firstCell = new Cell(0, 0);
            RectTransform board = game.View.BoardRoot;
            var marker = (RectTransform)game.View.Cells[firstCell.Index].transform;
            Vector2 markerCenter = board.InverseTransformPoint(marker.TransformPoint(marker.rect.center));
            Require(HoardView.CellAt(markerCenter).Equals(firstCell), "The moved cell marker still maps to its own row and column");
            var audio = game.View.GetComponent<AudioSource>();
            Require(audio && FindObjectOfType<AudioListener>(), "The game scene has a merge audio source and listener");
            for (int count = 3; count <= 5; count++)
            {
                game.Restart(false);
                for (int i = 0; i < HoardBoard.Count; i++)
                {
                    Cell cell = Cell.FromIndex(i);
                    game.Board[cell] = new Tile((Snack)(1 + (cell.Row + 2 * cell.Col) % 3));
                }

                var source = new Cell(4, 2);
                var origin = new Cell(3, 2);
                game.Board[source] = new Tile(Snack.Walnut);
                for (int col = 1; col <= count; col++)
                    if (col != origin.Col) game.Board[new Cell(origin.Row, col)] = new Tile(Snack.Walnut);
                game.View.DrawBoard(game.Board);
                if (count == 3)
                {
                    var jelly = game.View.Pieces[new Cell(0, 1).Index].Body.rectTransform;
                    var walnut = game.View.Pieces[source.Index].Body.rectTransform;
                    Vector2 walnutRest = walnut.anchoredPosition;
                    game.View.TickEffects(.27f);
                    Require(!Mathf.Approximately(jelly.localScale.x, jelly.localScale.y) &&
                        walnut.localScale == Vector3.one && walnut.anchoredPosition.x != walnutRest.x,
                        "Raw jelly squashes while a walnut rolls in place");
                }

                int before = game.Swaps;
                Drag(source, origin);
                float limit = game.View.Clock + 2;
                while (game.Board[origin].Level == 0 && game.View.Clock < limit) yield return null;
                int bonus = count - 3;
                Require(game.Board[origin].Equals(new Tile(Snack.Walnut, 1)) && game.Swaps == before - 1 + bonus,
                    $"A real {count}-item match crafts one device and grants {bonus} bonus moves");
                var label = game.View.EffectsRoot.GetComponentInChildren<UnityEngine.UI.Text>();
                int rings = Array.FindAll(game.View.Particles, image => image.gameObject.activeSelf && image.sprite == game.View.MergeRing).Length;
                Require(label && label.text == (bonus == 0 ? "3合" : $"{count}合 +{bonus}步") && rings == bonus,
                    $"A {count}-item match displays its own text and ring count");
                Require(audio.clip && audio.clip.name == $"Merge{count}" && audio.isPlaying,
                    $"A {count}-item match plays its own sound");
            }
        }

        IEnumerator RequireHamsterExpressions()
        {
            testLevel.Waves[0] = new Wave(new Arrival(0, 1, Neighbor.Mouse, 1, 0), new Arrival(0, 3, Neighbor.Mouse, 1, 0));
            game.Restart(false);
            game.Board[new Cell(6, 1)] = new Tile(Snack.Seed, 3);
            game.View.DrawBoard(game.Board);

            var hero = game.View.Hamster;
            var castle = game.View.Castle;
            Vector2 heroPosition = hero.rectTransform.anchoredPosition, castlePosition = castle.rectTransform.anchoredPosition;
            Vector3 heroScale = hero.rectTransform.localScale;
            Quaternion heroRotation = hero.rectTransform.localRotation;
            var rig = game.View.Defender;
            var initialNeck = rig.Neck.localRotation;
            void Face(string name)
            {
                Require(!hero.enabled && rig.Mood.ToString() == name && rig.Neck.gameObject.activeInHierarchy &&
                    hero.rectTransform.anchoredPosition == heroPosition &&
                    hero.rectTransform.localScale == heroScale && hero.rectTransform.localRotation == heroRotation &&
                    castle.rectTransform.anchoredPosition == castlePosition, $"Stable skeletal mount and reaction: {name}");
            }

            Face("Idle");
            game.View.TickEffects(2.1f);
            Face("Cute");
            Require(Quaternion.Angle(initialNeck,rig.Neck.localRotation) > .5f, "The neck moves independently of the mount");
            game.View.TickEffects(6f);
            Face("Sleep");
            Tap(new Cell(2, 4));
            game.View.TickEffects(0);
            Face("Idle");

            IEnumerator planning = SpendMoves();
            while (planning.MoveNext()) yield return planning.Current;
            Face("Strict");
            HoardBattle battle = game.Battle;
            battle.Tick(.01f);
            Guest target = battle.Guests[0], intruder = battle.Guests[1];
            target.Y = 1.1f;
            game.View.TickEffects(0);
            Face("Worried");
            target.Y = 6.45f;
            target.Health = 1;
            battle.Tick(.05f);
            game.View.TickEffects(0);
            Require(!target.Alive, "A real shot triggers the celebration");
            Face("Happy");
            var enemyView = game.View.Guests[0];
            Require(enemyView.transform.parent.GetSiblingIndex() > castle.transform.parent.GetSiblingIndex(),
                "Approaching enemies draw in front of the castle facade");
            intruder.SpawnedAt = battle.Time - HoardView.EntryHopDuration;
            intruder.Y = HoardBattle.GoalY + .01f;
            game.View.DrawBattle(battle);
            Require(enemyView.Body.color.a == 1 && enemyView.Body.isActiveAndEnabled,
                "An enemy is fully visible until it reaches the castle");
            battle.Tick(.05f);
            game.View.DrawBattle(battle);
            Require(!enemyView.gameObject.activeSelf && !Array.Exists(game.View.Particles, image =>
                image.gameObject.activeSelf && Array.IndexOf(game.View.Art.MouseRunUp, image.sprite) >= 0),
                "Reaching the castle removes the enemy without redrawing it over the facade");
            Face("Surprised");
            game.View.TickEffects(.1f);
            Require(castle.color != Color.white, "The castle flashes on damage while staying in place");
            game.View.TickEffects(.25f);
            Face("Worried");
            float limit = game.View.Clock + 3;
            while (game.Phase == HoardPhase.Battle && game.View.Clock < limit) yield return null;
            Require(game.Phase == HoardPhase.Results, "The day clears after the remaining enemies are gone");
            Face("BigHappy");
        }

        IEnumerator RequireSnackReveal()
        {
            var refill = new Cell(7, 0);
            var chest = new Cell(0, 7);
            game.Board[refill] = default;
            game.Board[chest] = new Tile(Snack.SwapBox, 1);
            game.View.DrawBoard(game.Board);

            float limit = game.View.Clock + 4;
            while (!game.View.RevealingSnacks && game.View.Clock < limit) yield return null;
            HoardUnitView early = game.View.Pieces[refill.Index], late = game.View.Pieces[chest.Index];
            Require(game.View.RevealingSnacks && !early.Body.enabled && !late.Body.enabled &&
                game.Board[refill].Kind != Snack.Empty, "Refilled snacks and stored rewards start hidden");

            bool sawEmergence = false, sawStagger = false;
            while (game.View.RevealingSnacks && game.View.Clock < limit)
            {
                Require(game.Phase == HoardPhase.Resolve && !game.CanUseBoard, "The board waits for the reveal before accepting moves");
                sawEmergence |= early.Body.enabled && early.Body.rectTransform.localScale.y < .9f;
                sawStagger |= early.Body.enabled && !late.Body.enabled;
                yield return null;
            }
            Require(!game.View.RevealingSnacks && sawEmergence && sawStagger && late.Body.enabled &&
                late.Body.rectTransform.localScale == Vector3.one &&
                (late.Body.rectTransform.anchoredPosition - late.Rest).sqrMagnitude <= 9,
                $"Snacks return to idle. Revealing: {game.View.RevealingSnacks}, emergence: {sawEmergence}, stagger: {sawStagger}, " +
                $"chest visible: {late.Body.enabled}, scale: {late.Body.rectTransform.localScale}, " +
                $"chest offset: {late.Body.rectTransform.anchoredPosition - late.Rest}");
        }

        void RequireCookieTurn(Cell launcher)
        {
            var art = game.View.Pieces[launcher.Index].Body.rectTransform;
            int swaps = game.Swaps;
            Require(game.Board[launcher].CookieSide == 1 && art.localScale.x > 0,
                "The original cookie launcher art attacks to the right");
            Tap(launcher);
            Require(game.Board[launcher].CookieSide == -1 && art.localScale.x < 0 && game.Swaps == swaps,
                "Tapping mirrors the cookie launcher, aims left, and preserves moves");
            Tap(launcher);
            Require(game.Board[launcher].CookieSide == 1 && art.localScale.x > 0, "A second tap restores right aim");
        }

        void RequireCookieSplash(bool facesLeft)
        {
            var source = new Cell(2, 3);
            var board = new HoardBoard(1);
            board[source] = new Tile(Snack.Cookie, 3, facesLeft);
            int side = facesLeft ? -1 : 1;
            var perks = new PerkSet();
            perks.Add(Perk.CookieRadius);
            var battle = new HoardBattle(board, game.Level, perks, new Wave(
                new Arrival(0, source.Col - side, Neighbor.Mouse, 1, 0),
                new Arrival(0, source.Col + side, Neighbor.Mouse, 1, 0),
                new Arrival(0, source.Col, Neighbor.Mouse, 1, 0),
                new Arrival(0, source.Col + side * 2, Neighbor.Mouse, 1, 0)));
            battle.Tick(0);
            Guest opposite = battle.Guests[0], target = battle.Guests[1], center = battle.Guests[2], nearby = battle.Guests[3];
            opposite.Y = source.Row + .22f;
            target.Y = center.Y = nearby.Y = source.Row + .25f;
            float health = opposite.Health;
            battle.Tick(.01f);
            Require(battle.Shots.Count == 1 && battle.Shots[0].Side == side,
                "The launcher skips a closer enemy on the opposite side");
            board[source] = new Tile(Snack.Cookie, 3, !facesLeft);
            battle.Tick(.1f);
            Require(target.Health < health && nearby.Health < health && opposite.Health == health && center.Health == health,
                "An in-flight shot splashes only its original attack side after the launcher turns");
        }

        bool HeartsMatchHealth()
        {
            var hearts = game.View.Hearts;
            if (hearts.Length != HoardGame.CastleMaxHealth) return false;
            for (int i = 0; i < hearts.Length; i++)
            {
                var heart = hearts[i];
                if (!heart.isActiveAndEnabled || heart.color.a <= 0 || (heart.color == Color.white) != (i < game.CastleHealth))
                    return false;
            }
            return true;
        }

        static bool MidHop(HoardBattle battle)
        {
            foreach (Guest guest in battle.Guests)
            {
                float age = battle.Time - guest.SpawnedAt;
                if (age > HoardView.EntryHopDuration * .35f && age < HoardView.EntryHopDuration * .65f) return true;
            }
            return false;
        }

        IEnumerator RequireCatalogue(bool narrow)
        {
            var catalogue = game.View.Panels.Catalogue;
            var homeButton = game.View.MainMenu.CodexButton;
            Click(homeButton);
            Require(game.CodexOpen && game.Phase == HoardPhase.Home, "Home opens the catalogue");
            yield return new WaitForSecondsRealtime(.2f);
            Click(catalogue.Tab(0));
            yield return new WaitForSecondsRealtime(.2f);
            var book = catalogue.Close.transform.parent;
            VerifyCatalogueText(book, "瓜子连发器", "间隔", "等级 3");
            Require(!catalogue.Previous.interactable && catalogue.Next.interactable, "Catalogue arrows stop at the first entry");
            Click(catalogue.Next);
            Require(IsBookmarked(catalogue.Tab(1)), "Next arrow selects the next device");
            SwipeCatalogue(catalogue.Tab(1), -78, 0);
            Require(IsBookmarked(catalogue.Tab(2)), "Dragging left switches to the next device");
            SwipeCatalogue(catalogue.Tab(2), 78, 0);
            Require(IsBookmarked(catalogue.Tab(1)), "Dragging right switches to the previous device");
            SwipeCatalogue(catalogue.Tab(1), 10, 63);
            Require(IsBookmarked(catalogue.Tab(1)), "A vertical gesture keeps the selected device");
            Click(catalogue.Previous);
            Require(IsBookmarked(catalogue.Tab(0)), "Previous arrow returns to the first device");
            RequireOverflowCatalogue(catalogue.Tab(0));
            RequireProjectSprites();
            yield return new WaitForEndOfFrame();
            Capture(narrow ? "Temp/HoardCodex-narrow.png" : "Temp/HoardCodex-seed.png");
            for (int i = 1; i < 4; i++)
            {
                Click(catalogue.Tab(i));
                Require(IsBookmarked(catalogue.Tab(i)), "The selected item is visibly bookmarked");
            }
            Click(catalogue.Tab(1));
            yield return new WaitForSecondsRealtime(.2f);
            VerifyCatalogueText(book, "曲奇投掷器", "横向射程", "溅射");
            yield return new WaitForEndOfFrame();
            if (!narrow) Capture("Temp/HoardCodex-cookie.png");
            Click(catalogue.Tab(4));
            Require(catalogue.Previous.interactable && !catalogue.Next.interactable, "Catalogue arrows stop at the last entry");
            yield return new WaitForSecondsRealtime(.2f);
            VerifyCatalogueText(book, "步数宝箱", "三合一", "典藏箱");
            yield return new WaitForEndOfFrame();
            if (!narrow) Capture("Temp/HoardCodex-chest.png");
            Click(catalogue.Close);
            Require(!game.CodexOpen && game.Phase == HoardPhase.Home, "Closing the catalogue returns home");
            game.EnterField();
            var opening = WaitForTransition();
            while (opening.MoveNext()) yield return opening.Current;
            yield return new WaitForEndOfFrame();
            Capture("Temp/HoardCodex-field-entry.png");
            Click(game.View.Panels.OpenCatalogue);
            yield return new WaitForSecondsRealtime(.2f);
            Require(game.CodexOpen && !game.CanInteract, "Catalogue pauses board input");
            Click(catalogue.Close);
            Require(!game.CodexOpen && game.CanInteract, "Closing the catalogue restores board input");
        }

        static bool IsBookmarked(UnityEngine.UI.Button tab) =>
            tab.transform.Find("Index ink").GetComponent<UnityEngine.UI.Image>().enabled;

        static void SwipeCatalogue(UnityEngine.UI.Button tab, float x, float y)
        {
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)tab.transform;
            var start = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            var finish = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center + new Vector2(x, y)));
            var data = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left, pointerId = -1, pressPosition = start, position = start
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            Require(hits.Count > 0, "The index receives pointer events");
            var target = ExecuteEvents.GetEventHandler<IDragHandler>(hits[0].gameObject);
            Require(target && target.GetComponent<HoardCatalogueIndex>(), "Dragging on a tab is routed to the index");
            data.position = finish;
            ExecuteEvents.Execute(target, data, ExecuteEvents.beginDragHandler);
            ExecuteEvents.Execute(target, data, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(target, data, ExecuteEvents.endDragHandler);
        }

        static void RequireOverflowCatalogue(UnityEngine.UI.Button firstTab)
        {
            var strip = (RectTransform)firstTab.transform.parent;
            var index = strip.parent.GetComponent<HoardCatalogueIndex>();
            float width = strip.rect.width;
            float spacing = ((RectTransform)strip.GetChild(1)).anchoredPosition.x -
                ((RectTransform)strip.GetChild(0)).anchoredPosition.x;
            try
            {
                strip.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width + 3 * spacing);
                index.Reveal(7, immediately: true);
                Require(Mathf.Approximately(-strip.anchoredPosition.x, strip.rect.width - ((RectTransform)strip.parent).rect.width),
                    "The index scrolls additional entries into view and stops at the content edge");
            }
            finally
            {
                strip.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
                index.Reveal(0, immediately: true);
            }
        }

        static void VerifyCatalogueText(Transform book, params string[] expected)
        {
            var labels = book.GetComponentsInChildren<UnityEngine.UI.Text>();
            foreach (string value in expected)
                Require(Array.Exists(labels, label => label.enabled && label.text == value &&
                    label.cachedTextGenerator.characterCountVisible > 0), "Catalogue renders " + value);
        }

        IEnumerator<object> RequireMainMenu(bool narrow)
        {
            const string preview = "Temp/HoardMenu-";
            string prefix = "HamsterHoard.Playtest." + Guid.NewGuid().ToString("N") + ".";
            var originalSaves = game.Saves;
            game.Saves = new HoardSaveStore(prefix);
            var menu = game.View.MainMenu;
            var audio = game.View.Audio;
            float music = audio.MusicVolume, effects = audio.EffectsVolume;
            try
            {
                yield return new WaitForSecondsRealtime(.17f);
                yield return new WaitForEndOfFrame();
                Capture(preview + (narrow ? "main-narrow.png" : "main.png"));
                RequireProjectSprites();
                Click(menu.ContinueButton);
                Require(!menu.SlotButton(0).interactable && !menu.SlotButton(2).interactable, "Continue has an empty state");
                var emptyAction = menu.SlotButton(0).transform.parent.Find("开始游戏").GetComponent<UnityEngine.UI.Button>();
                yield return new WaitForSecondsRealtime(.23f);
                Click(emptyAction);
                Require(menu.SlotButton(0).interactable && menu.SlotButton(2).interactable, "The empty state opens the new-game picker");
                Click(menu.SlotButton(0));
                Require(game.Phase == HoardPhase.Prepare && game.Saves.Read(0)?.WaveIndex == 0 && !game.Saves.Exists(1),
                    "New game starts in the chosen slot only");
                var opening = WaitForTransition();
                while (opening.MoveNext()) yield return opening.Current;
                game.SkipGuide();
                yield return null;
                Canvas.ForceUpdateCanvases();
                var launcher = new Cell(2, 4);
                Tap(launcher);
                Require(game.Board[launcher].FacesLeft, "Cookie launcher turns through the board input");
                IEnumerator moves = SpendMoves();
                while (moves.MoveNext()) yield return moves.Current;
                float limit = Time.realtimeSinceStartup + 4;
                while (game.Battle.Guests.Count == 0 && Time.realtimeSinceStartup < limit) yield return null;
                Require(game.Battle.Guests.Count > 0, "Battle has a live mouse to save");
                Click(game.View.Pause);
                yield return null;
                Click(game.View.Panels.ReturnHomeButton);
                var saved = game.Saves.Read(0);
                Require(game.Phase == HoardPhase.Home && saved?.Battle?.Guests.Length > 0 && saved.PlaySeconds > 0,
                    "Returning to the menu saves the active battle and time played");
                yield return null;
                Click(menu.StartButton);
                Require(!menu.SlotButton(0).interactable && menu.SlotButton(2).interactable,
                    "New game protects occupied slots");
                menu.Hide();
                Click(menu.ContinueButton);
                Require(menu.SlotButton(0).interactable && !menu.SlotButton(1).interactable, "Continue lists the saved game");
                yield return new WaitForSecondsRealtime(.23f);
                yield return new WaitForEndOfFrame();
                var slotLabels = menu.SlotButton(0).GetComponentsInChildren<UnityEngine.UI.Text>();
                Require(Array.Exists(slotLabels, label => label.text == "第一天" && label.cachedTextGenerator.characterCountVisible > 0),
                    "The current day renders in the save list");
                if (!narrow) Capture(preview + "slots.png");
                Click(menu.SlotButton(0));
                Require(game.Phase == HoardPhase.Battle && game.Battle.Time == saved.Battle.Time &&
                        game.Board[launcher].FacesLeft && game.Battle.Guests.Count == saved.Battle.Guests.Length &&
                        game.Battle.Guests[0].Y == saved.Battle.Guests[0].Y && game.CastleHealth == saved.CastleHealth,
                    "Continue restores the active battle, enemies, wall health, and launcher direction");
                var resumeOpening = WaitForTransition();
                while (resumeOpening.MoveNext()) yield return resumeOpening.Current;
                Require(game.Battle.Time == saved.Battle.Time, "Battle time stays frozen until the saved game opens");
                game.ReturnHome();
                yield return null;
                Click(menu.SettingsButton);
                yield return new WaitForSecondsRealtime(.23f);
                Slide(menu.MusicSlider, .28f);
                Slide(menu.EffectsSlider, .42f);
                Require(Mathf.Abs(audio.MusicVolume - .28f) < .001f && Mathf.Abs(audio.EffectsVolume - .42f) < .001f &&
                    PlayerPrefs.GetFloat("HamsterHoard.MusicVolume") == audio.MusicVolume &&
                    PlayerPrefs.GetFloat("HamsterHoard.EffectsVolume") == audio.EffectsVolume, "Volume controls apply and persist separately");
                Canvas.ForceUpdateCanvases();
                Require(Mathf.Abs(menu.MusicSlider.fillRect.rect.width - 416 * .28f) < 1, "Slider fill follows the selected volume");
                yield return new WaitForSecondsRealtime(.23f);
                yield return new WaitForEndOfFrame();
                if (!narrow) Capture(preview + "settings.png");
                menu.Back();
                yield return new WaitForSecondsRealtime(.16f);
                Click(menu.ExitButton);
                yield return new WaitForSecondsRealtime(.23f);
                yield return new WaitForEndOfFrame();
                if (!narrow) Capture(preview + "exit.png");
                Click(menu.CancelExit);
                yield return new WaitForSecondsRealtime(.16f);
                Require(game.Phase == HoardPhase.Home && menu.StartButton.IsInteractable(), "Cancel exit returns control to the home screen");
                if (narrow)
                {
                    Click(menu.ExitButton);
                    yield return new WaitForSecondsRealtime(.23f);
                    Click(menu.ConfirmExit);
                }
            }
            finally
            {
                if (game.Phase != HoardPhase.Home) game.ReturnHome();
                game.Saves = originalSaves;
                for (int i = 0; i < HoardSaveStore.Slots; i++) PlayerPrefs.DeleteKey(prefix + i);
                audio.SetMusic(music);
                audio.SetEffects(effects);
                PlayerPrefs.Save();
            }
        }

        IEnumerator WaitForTransition()
        {
            bool home = game.Phase == HoardPhase.Home;
            Require(game.View.Transitioning && !game.CanInteract && !game.View.Hud.activeSelf,
                "The fade covers the scene and blocks gameplay during opening");
            float deadline = Time.realtimeSinceStartup + 6f;
            while (game.View.Transitioning && Time.realtimeSinceStartup < deadline) yield return null;
            Require(!game.View.Transitioning && game.View.Hud.activeSelf == !home && game.View.Home.activeSelf == home,
                "Opening reveals the correct destination");
        }

        static void Slide(UnityEngine.UI.Slider slider, float value)
        {
            slider.SetValueWithoutNotify(0);
            var travel = (RectTransform)slider.handleRect.parent;
            var point = new Vector2(Mathf.Lerp(travel.rect.xMin, travel.rect.xMax, value), travel.rect.center.y);
            var data = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left,
                pressPosition = RectTransformUtility.WorldToScreenPoint(null, travel.TransformPoint(point))
            };
            data.position = data.pressPosition;
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            Require(hits.Count > 0 && ExecuteEvents.GetEventHandler<IPointerDownHandler>(hits[0].gameObject) == slider.gameObject,
                "Slider is reachable by pointer: " + slider.name);
            ExecuteEvents.Execute(slider.gameObject, data, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(slider.gameObject, data, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(slider.gameObject, data, ExecuteEvents.pointerUpHandler);
        }

        static void Click(UnityEngine.UI.Button button)
        {
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)button.transform;
            var data = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left,
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center))
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            Require(hits.Count > 0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject,
                "Button is reachable by pointer: " + button.name + " (top hit: " +
                (hits.Count == 0 ? "none" : hits[0].gameObject.name) + ")");
            ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerClickHandler);
        }

        IEnumerator SpendMoves()
        {
            while (game.CanInteract)
            {
                var (from, to) = FindQuietSwap();
                int remaining = game.Swaps;
                Drag(from, to);
                Require(game.Phase == HoardPhase.Resolve && game.Swaps == remaining - 1 && !game.CanInteract,
                    "Spending a move locks the board until the swap settles");
                float limit = Time.realtimeSinceStartup + 5;
                while (game.Phase == HoardPhase.Resolve && Time.realtimeSinceStartup < limit) yield return null;
                Require(game.Phase == (remaining == 1 ? HoardPhase.Battle : HoardPhase.Prepare),
                    "The final move settles before battle starts automatically");
            }
        }

        (Cell, Cell) FindQuietSwap()
        {
            for (int i = 0; i < HoardBoard.Count; i++)
            {
                Cell source = Cell.FromIndex(i);
                foreach (Cell target in new[] { new Cell(source.Row, source.Col + 1), new Cell(source.Row + 1, source.Col) })
                {
                    if (!target.Valid || game.Board[source].Level > 0 || game.Board[target].Level > 0 ||
                        !game.Board.TrySwap(source, target)) continue;
                    bool quiet = game.Board.FindMatches().Count == 0;
                    game.Board.TrySwap(target, source);
                    if (quiet) return (source, target);
                }
            }
            throw new InvalidOperationException("No quiet swap found in the playtest board");
        }

        void RequireProjectSprites()
        {
            var textures = new HashSet<string> { "GiftBoxTrayCell", "SnackCastle", "HamsterExpressions", "EnemyMouse",
                "SeedDevices", "CookieDevices", "JellyDevices", "WalnutBarriers", "RewardChests", "HeartIcon", "MoveBadge", "GiftBoxTabs",
                "GiftBoxBackdrop", "Wafer stamp", "Illustration medallion", "PantryGuests" };
            Require(game.View.FieldMat.sprite.texture.name == "GiftBoxTrayCell" && game.View.Castle.sprite.texture.name == "SnackCastle" &&
                game.View.Art.MouseRunUp[0].texture.name == "EnemyMouse", "Board, castle, and enemy artwork use the separated textures");
            foreach (var image in game.View.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                Require(!image.sprite || image.sprite == HoardPanels.PanelShape || image.sprite == game.View.MergeRing ||
                    image.sprite == game.View.JumpShadow ||
                    textures.Contains(image.sprite.texture.name),
                    "Unexpected sprite in " + image.name);
        }

        void Restart()
        {
            game.View.Pause.onClick.Invoke();
            game.View.Panels.Restart.onClick.Invoke();
            if (game.Paused)
            {
                Require(game.View.Panels.ConfirmRestart.gameObject.activeInHierarchy, "Restart protects the current run");
                game.View.Panels.ConfirmRestart.onClick.Invoke();
            }
        }

        void Tap(Cell at) => Gesture(at, at, -1);
        void Drag(Cell from, Cell to) => Gesture(from, to, 1);

        void RequirePlainBoard()
        {
            foreach (HoardCellMarker cell in game.View.Cells)
                Require(!cell.Tint.enabled && !cell.Outline.enabled, "Board cells keep their original colors");
        }

        void Gesture(Cell from, Cell to, int pointer)
        {
            var data = new PointerEventData(EventSystem.current) { pointerId = pointer, button = PointerEventData.InputButton.Left };
            data.position = ScreenPoint(from);
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            Require(hits.Count > 0 && hits[0].gameObject == game.Pointer.gameObject,
                "Input raycast on correct visual cell (top hit: " + (hits.Count == 0 ? "none" : hits[0].gameObject.name) + ")");
            ExecuteEvents.Execute(game.Pointer.gameObject, data, ExecuteEvents.pointerDownHandler);
            data.position = ScreenPoint(to);
            ExecuteEvents.Execute(game.Pointer.gameObject, data, ExecuteEvents.pointerUpHandler);
        }

        Vector2 ScreenPoint(Cell cell)
        {
            var board = game.View.BoardRoot;
            Vector2 center = HoardView.Center(cell.Col, cell.Row);
            Vector3 p = board.TransformPoint(center);
            return RectTransformUtility.WorldToScreenPoint(null, p);
        }

        static void Capture(string path)
        {
            var screenshot = ScreenCapture.CaptureScreenshotAsTexture();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, screenshot.EncodeToPNG());
            Destroy(screenshot);
        }

        static void Require(bool okay, string description)
        {
            if (!okay) throw new InvalidOperationException(description);
        }

        void OnDestroy()
        {
            RestoreLevel();
            RestorePreferences();
        }

        void RestoreLevel()
        {
            if (!testLevel) return;
            if (game) game.Level = originalLevel;
            Destroy(testLevel);
            testLevel = null;
        }

        void RestorePreferences()
        {
            if (!prefsCaptured) return;
            prefsCaptured = false;
            if (originalGuide >= 0) PlayerPrefs.SetInt(Guide, originalGuide); else PlayerPrefs.DeleteKey(Guide);
            if (originalBestWave >= 0) PlayerPrefs.SetInt(HoardGame.BestWaveKey, originalBestWave);
            else PlayerPrefs.DeleteKey(HoardGame.BestWaveKey);
            for (int i = 0; i < originalUnlocks.Length; i++)
            {
                string key = HoardGame.CodexKey + (Snack)(i + 1);
                if (originalUnlocks[i] >= 0) PlayerPrefs.SetInt(key, originalUnlocks[i]); else PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.Save();
        }
    }
}
#endif
