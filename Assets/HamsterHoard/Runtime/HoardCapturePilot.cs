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
        const string Guide = "HamsterHoard.Guide", Record = "HamsterHoard.Record";
        int originalGuide, originalRecord;
        bool prefsCaptured;
        HoardGame game;

        IEnumerator Start()
        {
            string mode = File.ReadAllText(Work + ".mode").Trim();
            originalGuide = PlayerPrefs.GetInt(Guide, -1);
            originalRecord = PlayerPrefs.GetInt(Record, -1);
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
            game.View.Pause.onClick.Invoke();
            game.View.Replay.onClick.Invoke();
            Require(game.Guide == 1 && game.View.TipBox.gameObject.activeSelf, "Contextual tutorial");
            int moves = game.Swaps;
            Drag(HoardBoard.GuideSource, HoardBoard.GuideTarget);
            float limit = Time.realtimeSinceStartup + 4;
            while (game.Guide == 1 && Time.realtimeSinceStartup < limit) yield return null;
            Require(game.Guide == 2 && game.Swaps == moves - 1 && game.Board[HoardBoard.GuideTarget].Equals(new Tile(Snack.Seed, 1)),
                "Screen-coordinate drag merged into a working seed device");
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

            stockAtStart = game.Stock;
            game.View.StartBattle.onClick.Invoke();
            bool pictured = false, leaked = false;
            var secondBattle = game.Battle;
            secondBattle.Stolen += (guest, count) =>
            {
                leaked = true;
                Require(guest.Y >= HoardBattle.GoalY, "Leak crossed the goal");
                Require(game.Stock == stockAtStart - count || game.Stock < stockAtStart, "Inventory reduced after leak");
                Require(Mathf.Abs(game.View.JarFill.fillAmount - (float)game.Stock / game.Level.JarCapacity) < .001f,
                    "Jar image tracks inventory");
            };
            limit = Time.realtimeSinceStartup + 24;
            while (game.Phase == HoardPhase.Battle && Time.realtimeSinceStartup < limit)
            {
                if (!pictured && secondBattle.Time >= 2.55f && secondBattle.Guests.Count >= 2 && secondBattle.Shots.Count > 0)
                {
                    yield return new WaitForEndOfFrame();
                    Capture("Docs/Playtest/battle-1080x1920.png");
                    pictured = true;
                }
                yield return null;
            }
            Require(pictured, "Actual battle screenshot showed two living enemies and a projectile");
            Require(leaked && game.Stock < stockAtStart, "An uncovered lane reached and stole from the jar");
            limit = Time.realtimeSinceStartup + 4;
            while (game.Phase != HoardPhase.Perk && Time.realtimeSinceStartup < limit) yield return null;
            Require(game.Hand != null && game.Hand.Length == 3, "Wave two enters three-choice overlay");
            game.View.Cards[0].Button.onClick.Invoke();
            limit = Time.realtimeSinceStartup + 4;
            while (game.WaveIndex < 2 && Time.realtimeSinceStartup < limit) yield return null;
            Require(game.WaveIndex == 2 && game.Phase == HoardPhase.Prepare, "Perk selection advances next wave");
        }

        int stockAtStart;

        void Drag(Cell from, Cell to)
        {
            var surface = (RectTransform)game.Pointer.transform;
            var data = new PointerEventData(EventSystem.current) { pointerId = 1, button = PointerEventData.InputButton.Left };
            data.position = ScreenPoint(surface, from);
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            Require(hits.Count > 0 && hits[0].gameObject == game.Pointer.gameObject, "Input raycast on correct visual cell");
            ExecuteEvents.Execute(game.Pointer.gameObject, data, ExecuteEvents.pointerDownHandler);
            data.position = ScreenPoint(surface, to);
            ExecuteEvents.Execute(game.Pointer.gameObject, data, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(game.Pointer.gameObject, data, ExecuteEvents.pointerUpHandler);
        }

        static Vector2 ScreenPoint(RectTransform surface, Cell cell)
        {
            Vector3 p = surface.TransformPoint(new Vector3(80 * (cell.Col + .5f), -80 * (cell.Row + .5f)));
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

        void OnDestroy() => RestorePreferences();

        void RestorePreferences()
        {
            if (!prefsCaptured) return;
            prefsCaptured = false;
            if (originalGuide >= 0) PlayerPrefs.SetInt(Guide, originalGuide); else PlayerPrefs.DeleteKey(Guide);
            if (originalRecord >= 0) PlayerPrefs.SetInt(Record, originalRecord); else PlayerPrefs.DeleteKey(Record);
            PlayerPrefs.Save();
        }
    }
}
