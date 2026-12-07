using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HamsterHoard
{
    public sealed class HoardCapturePilot : MonoBehaviour
    {
        public const string Work = "Temp/HoardPlaytest";
        const string Guide = "HamsterHoard.Guide";
        int originalGuide;
        bool prefsCaptured;
        HoardGame game;
        HoardLevel originalLevel, testLevel;

        IEnumerator Start()
        {
            string mode = File.ReadAllText(Work + ".mode").Trim();
            originalGuide = PlayerPrefs.GetInt(Guide, -1);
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

        IEnumerator Run(string mode)
        {
            int height = mode == "narrow" ? 2362 : 1920;
            Require(Screen.width == 1080 && Screen.height == height, "Game View preset");
            Require(game.Phase == HoardPhase.Home && game.View.Home.activeSelf, "Normal scene entrance");
            game.View.Enter.onClick.Invoke();
            Require(game.Phase == HoardPhase.Prepare && !game.View.Home.activeSelf, "Title leaves the field");
            Require(game.Board[new Cell(2, 3)].Kind == Snack.Cookie && game.Board[new Cell(2, 3)].Level == 1 &&
                    game.Board[new Cell(5, 4)].Kind == Snack.Walnut && game.Board[new Cell(5, 4)].Level == 2 &&
                    game.Board.FindMatches().Count == 0, "Opening preview has real devices and no accidental matches");
            Require(game.View.Cells.Length == 64 && game.View.Lanes.Length == 8 &&
                    game.View.FieldMat.sprite.name == "Board_Green_8x8" && game.View.Castle.sprite.name == "Base_SnackCastle",
                "Saved board and castle art");
            Require(game.View.Art.MouseRunUp.Length == 4 && game.View.Art.Chests.Length == 4, "Atlas bindings");
            Require(game.Wave.Arrivals.Length == 1 && game.Wave.Arrivals[0].Lane == 3 &&
                    game.Wave.Arrivals[0].Count == 3, "Normal first wave is loaded from PantryRaid");
            foreach (Snack kind in new[] { Snack.Seed, Snack.Cookie, Snack.Jelly, Snack.Walnut })
                for (int level = 1; level <= 3; level++)
                    Require(game.View.Art.Tile(new Tile(kind, level)).name.Contains($"_Lv{level:00}_"), "Device family level mapping");

            foreach (var corner in new[] { new Cell(0, 0), new Cell(0, 7), new Cell(7, 0), new Cell(7, 7) })
            {
                Restart();
                Tap(corner);
                Require(game.Selected.HasValue && game.Selected.Value.Equals(corner), $"Select corner {corner.Row},{corner.Col}");
                var across = new Cell(corner.Row, corner.Col == 0 ? 1 : 6);
                var adjacent = game.Board.CanSwap(corner, across) ? across : new Cell(corner.Row == 0 ? 1 : 6, corner.Col);
                Tile before = game.Board[adjacent];
                Drag(corner, adjacent);
                Require(game.Phase == HoardPhase.Resolve && game.Board[corner].Equals(before), $"Swap corner {corner.Row},{corner.Col}");
            }
            Restart();
            game.View.Pause.onClick.Invoke();
            game.View.Replay.onClick.Invoke();
            Require(game.Guide == 1 && game.View.TipBox.gameObject.activeSelf, "Contextual tutorial");
            int moves = game.Swaps;
            Require(game.View.Swaps.text == moves.ToString() && game.View.CastleHealth.fillAmount == 1, "HUD shows moves and full health");
            Drag(HoardBoard.GuideSource, HoardBoard.GuideTarget);
            float limit = Time.realtimeSinceStartup + 4;
            while (game.Guide == 1 && Time.realtimeSinceStartup < limit) yield return null;
            Require(game.Guide == 2 && game.Swaps == moves - 1 && game.Board[HoardBoard.GuideTarget].Equals(new Tile(Snack.Seed, 1)),
                "Screen-coordinate drag merged into a working seed device");
            Require(game.View.Swaps.text == game.Swaps.ToString(), "Move counter updates after swapping");
            Require(game.View.Pieces[HoardBoard.GuideTarget.Index].Body.sprite.name == "Tower_Seed_Lv01_Slingshot",
                "Merged device displays the level-one sprite");
            Drag(HoardBoard.GuideTarget, HoardBoard.GuideMove);
            limit = Time.realtimeSinceStartup + 4;
            while (game.Guide == 2 && Time.realtimeSinceStartup < limit) yield return null;
            Require(game.Guide == 3 && game.Swaps == moves - 2 && game.Board[HoardBoard.GuideMove].Level == 1,
                "Device moved by one cell and retained its level");
            yield return new WaitForEndOfFrame();
            Capture(mode == "wide" ? "Docs/Playtest/preparation-1080x1920.png" : Work + ".narrow.png");

            game.View.StartBattle.onClick.Invoke();
            Require(game.Phase == HoardPhase.Battle && !game.View.Cells[0].Tint.enabled && !game.View.StartBattle.gameObject.activeSelf,
                "Battle hides planning hints and action button");
            bool firstFired = false;
            var firstBattle = game.Battle;
            firstBattle.Fired += (_, __) => firstFired = true;
            limit = Time.realtimeSinceStartup + 20;
            while (game.WaveIndex == 0 && Time.realtimeSinceStartup < limit) yield return null;
            Require(firstFired && game.WaveIndex == 1 && game.Phase == HoardPhase.Prepare, "Real fire and advance into wave two");
            if (mode == "narrow") yield break;

            game.View.StartBattle.onClick.Invoke();
            bool pictured = false;
            var secondBattle = game.Battle;
            limit = Time.realtimeSinceStartup + 24;
            while (game.Phase == HoardPhase.Battle && Time.realtimeSinceStartup < limit)
            {
                if (!pictured && secondBattle.Time >= 2.55f && secondBattle.Guests.Count >= 2)
                {
                    yield return new WaitForEndOfFrame();
                    Capture("Docs/Playtest/battle-1080x1920.png");
                    pictured = true;
                }
                yield return null;
            }
            Require(pictured, "Actual battle screenshot shows two living enemies");
            limit = Time.realtimeSinceStartup + 4;
            while (game.Phase != HoardPhase.Perk && Time.realtimeSinceStartup < limit) yield return null;
            Require(game.Hand != null && game.Hand.Length == 3, "Wave two enters three-choice overlay");
            game.View.Cards[0].Button.onClick.Invoke();
            limit = Time.realtimeSinceStartup + 4;
            while (game.WaveIndex < 2 && Time.realtimeSinceStartup < limit) yield return null;
            Require(game.WaveIndex == 2 && game.Phase == HoardPhase.Prepare, "Perk selection advances next wave");

            originalLevel = game.Level;
            testLevel = Instantiate(originalLevel);
            testLevel.Waves = (Wave[])originalLevel.Waves.Clone();
            testLevel.Waves[0] = new Wave("Edge lanes",
                new Arrival(.12f, 0, Neighbor.Mouse, 1, 0),
                new Arrival(.12f, 3, Neighbor.Mouse, 1, 0),
                new Arrival(.12f, 7, Neighbor.Mouse, 2, .8f));
            game.Level = testLevel;
            Restart();
            var wall = new Cell(7, 7);
            game.Board[wall] = new Tile(Snack.Walnut, 1);
            game.View.DrawBoard(game.Board);
            for (int lane = 0; lane < 8; lane++)
            {
                var arrow = game.View.Lanes[lane].Arrow;
                Require(arrow.enabled == (lane == 0 || lane == 3 || lane == 7), "Only configured lanes show arrows");
                Require(arrow.rectTransform.anchoredPosition == HoardView.GuestFoot(lane, HoardBattle.StartY),
                    "Preview shares spawn coordinates");
            }
            game.View.StartBattle.onClick.Invoke();
            var edgeBattle = game.Battle;
            var seen = new Dictionary<int, (int Lane, float Y)>();
            var edgeLeaks = new HashSet<int>();
            int wallBreaks = 0;
            bool held = false, followed = false, continued = false, exactLeaks = true, castleReacted = false;
            edgeBattle.WallBroken += cell => { if (cell.Equals(wall)) wallBreaks++; };
            edgeBattle.Stolen += (guest, count) =>
            {
                exactLeaks &= edgeLeaks.Add(guest.Order) && guest.Y <= HoardBattle.GoalY &&
                    game.Stock == game.Level.JarCapacity - edgeLeaks.Count && count == 1 &&
                    Mathf.Abs(game.View.CastleHealth.fillAmount - (float)game.Stock / game.Level.JarCapacity) < .001f;
            };
            limit = Time.realtimeSinceStartup + 75;
            while (game.Phase == HoardPhase.Battle && edgeBattle.Time < 24 && Time.realtimeSinceStartup < limit)
            {
                castleReacted |= edgeLeaks.Count > 0 && game.View.Castle.color != Color.white;
                foreach (Guest guest in edgeBattle.Guests)
                {
                    if (seen.TryGetValue(guest.Order, out var last))
                        Require(guest.Lane == last.Lane && guest.Y <= last.Y, "Enemy moves up and holds its spawn lane");
                    else
                        Require(Mathf.Abs(guest.Y - HoardBattle.StartY) < .07f, "Spawn at the lower forecast");
                    seen[guest.Order] = (guest.Lane, guest.Y);
                    if (guest.Lane != 7) continue;
                    held |= guest.Queued && Mathf.Abs(guest.Y - (wall.Row + .49f)) < .001f;
                    followed |= guest.Queued && Mathf.Abs(guest.Y - (wall.Row + 1.02f)) < .001f;
                    continued |= wallBreaks == 1 && guest.Y < wall.Row;
                }
                yield return null;
            }
            Require(seen.Count == 4 && edgeBattle.Complete && held && followed && continued && wallBreaks == 1,
                $"Edge wave at {edgeBattle.Time:0.00}s, spawns {seen.Count}, blocks {held}, queues {followed}, resumes {continued}, breaks {wallBreaks}");
            Require(exactLeaks && edgeLeaks.Count == 3 && castleReacted,
                "Both outside lanes reach the top and trigger castle feedback and one inventory deduction per enemy");
            RestoreLevel();
            Restart();
            Require(game.WaveIndex == 0 && game.Stock == game.Level.JarCapacity && game.Battle == null &&
                    game.View.Pieces[new Cell(2, 3).Index].Body.sprite.name == "Tower_Cookie_Lv01_SpoonLauncher",
                "Menu restart restores the initial wave, stock and official sprites");
        }

        void Restart()
        {
            game.View.Pause.onClick.Invoke();
            game.View.Restart.onClick.Invoke();
        }

        void Tap(Cell at) => Gesture(at, at, -1);
        void Drag(Cell from, Cell to) => Gesture(from, to, 1);

        void Gesture(Cell from, Cell to, int pointer)
        {
            var data = new PointerEventData(EventSystem.current) { pointerId = pointer, button = PointerEventData.InputButton.Left };
            data.position = ScreenPoint(from);
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            Require(hits.Count > 0 && hits[0].gameObject == game.Pointer.gameObject, "Input raycast on correct visual cell");
            ExecuteEvents.Execute(game.Pointer.gameObject, data, ExecuteEvents.pointerDownHandler);
            data.position = ScreenPoint(to);
            ExecuteEvents.Execute(game.Pointer.gameObject, data, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(game.Pointer.gameObject, data, ExecuteEvents.pointerUpHandler);
        }

        Vector2 ScreenPoint(Cell cell)
        {
            var stage = game.View.Stage;
            Vector2 center = HoardView.Center(cell.Col, cell.Row);
            Vector3 p = stage.TransformPoint(center + new Vector2(stage.rect.xMin, stage.rect.yMax));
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
            PlayerPrefs.Save();
        }
    }
}
