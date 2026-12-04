using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HamsterHoard
{
    public static class HoardBattlefieldBake
    {
        const string Root = "Assets/HamsterHoard/";
        const string ScenePath = Root + "Scenes/HamsterHoard.unity";
        const string Trigger = "Temp/HoardBattlefieldBake.request";
        static readonly Color Dark = C(0x284D40), Cream = C(0xFFF5D9), Warm = C(0xF5B569), Sage = C(0xD7E7C7);
        static Font font;
        static HoardVisuals art;
        static readonly List<Image> panels = new List<Image>();

        [InitializeOnLoadMethod]
        static void Watch() => EditorApplication.update += OnUpdate;

        static void OnUpdate()
        {
            if (!File.Exists(Trigger) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Trigger);
            try { Bake(); File.WriteAllText("Temp/HoardBattlefieldBake.result", "OK"); }
            catch (Exception error) { File.WriteAllText("Temp/HoardBattlefieldBake.result", error.ToString()); Debug.LogException(error); }
        }

        [MenuItem("Tools/Hamster Hoard/Save battle mat scene")]
        public static void Bake()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (scene.isDirty) throw new InvalidOperationException("Save the open Unity scene before baking.");
                scene = EditorSceneManager.OpenScene(ScenePath);
            }
            if (scene.isDirty || EditorApplication.isPlaying) throw new InvalidOperationException("Save the scene and exit Play Mode before baking.");

            LoadSprites();
            var game = Object.FindObjectOfType<HoardGame>();
            var view = game.View;
            art = view.Art;
            UpdateArt();
            font = AssetDatabase.LoadAssetAtPath<Font>(Root + "Art/Font/HoardUI.ttf");
            panels.Clear();
            Directory.CreateDirectory(Root + "Prefabs");
            AssetDatabase.Refresh();
            var markerPrefab = MakeMarkerPrefab();
            var piecePrefab = MakeUnitPrefab();

            RectTransform canvas = (RectTransform)view.transform;
            if (view.Stage) Object.DestroyImmediate(view.Stage.gameObject);
            if (view.Safe) Object.DestroyImmediate(view.Safe.gameObject);
            if (view.Backdrop) Object.DestroyImmediate(view.Backdrop.gameObject);
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (!scaler) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referenceResolution = new Vector2(HoardView.Width, HoardView.Height);

            view.Backdrop = Picture(canvas, "Quiet wooden desktop", art.Backdrop, 0, 0, 600, 1120);
            var ratio = view.Backdrop.gameObject.AddComponent<AspectRatioFitter>();
            ratio.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            ratio.aspectRatio = art.Backdrop.rect.width / art.Backdrop.rect.height;
            view.Safe = Rect(canvas, "Screen safe area", 0, 0, 600, 1120);
            Stretch(view.Safe);
            view.Stage = Rect(view.Safe, "Portrait battlefield", 0, 0, 600, 1120);
            view.Stage.anchorMin = view.Stage.anchorMax = view.Stage.pivot = Vector2.one * .5f;
            view.Stage.anchoredPosition = Vector2.zero;
            var stage = view.Stage;

            view.FieldMat = Picture(stage, "Single stitched field mat", art.FieldMat, 0, 0, 600, 1120);
            Forecast(stage, view, game.Level.Waves[0]);
            var cells = Rect(stage, "Planning hints", 0, 0, 600, 1120);
            view.GroundUnits = Rect(stage, "Snacks resting on the mat", 0, 0, 600, 1120);
            view.TallUnits = Rect(stage, "Raised devices and running guests · foot depth", 0, 0, 600, 1120);
            var boardInput = Picture(stage, "Board pointer surface", null, HoardView.BoardX, HoardView.BoardY, 480, 560);
            boardInput.color = Color.clear;
            boardInput.raycastTarget = true;
            game.Pointer = boardInput.gameObject.AddComponent<HoardPointer>();
            game.Pointer.Game = game;
            Board(view, cells, markerPrefab, piecePrefab);
            SetupGoal(stage, view);
            Effects(stage, view);
            Hud(stage, view, game.Level);
            Menus(stage, view);
            view.PanelImages = panels.ToArray();
            view.ApplyArt();
            view.DrawBoard(game.Level.OpeningBoard(game.Level.Seed));
            EditorUtility.SetDirty(art);
            EditorUtility.SetDirty(view);
            EditorUtility.SetDirty(game.Level);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + ScenePath);
            AssetDatabase.SaveAssets();
        }

        static void LoadSprites()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "Art/SoftMettle" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Bilinear;
                importer.alphaIsTransparency = !path.EndsWith("QuietDesk.png");
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
        }

        static void UpdateArt()
        {
            art.Backdrop = Sprite("QuietDesk");
            art.FieldMat = Sprite("StitchedField");
            art.LaneTrace = Sprite("LaneTrace");
            art.EntryArrow = Sprite("EntryArrow");
            art.BuildFoot = Sprite("BuildFoot");
            art.Muzzle = Sprite("Muzzle");
            art.JellyRing = Sprite("JellyRing");
            art.Mouse = Sprite("Mouse");
            art.Squirrel = Sprite("Squirrel");
            art.Turtle = Sprite("Turtle");
            art.Raccoon = Sprite("Raccoon");
            art.Seed.Devices = Devices("Seed");
            art.Cookie.Devices = Devices("Cookie");
            art.Jelly.Devices = Devices("Jelly");
            art.Walnut.Devices = Devices("Walnut");
            var game = Object.FindObjectOfType<HoardGame>();
            game.Level.OpeningDevices = new[]
            {
                new OpeningDevice { Row = 2, Column = 3, Kind = Snack.Cookie, Level = 1 },
                new OpeningDevice { Row = 5, Column = 4, Kind = Snack.Walnut, Level = 2 }
            };
        }

        static Sprite Sprite(string name)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Art/SoftMettle/" + name + ".png");
            if (!sprite) throw new InvalidOperationException("Missing Sprite: " + name);
            return sprite;
        }

        static Sprite[] Devices(string name) => Enumerable.Range(1, 3).Select(i => Sprite(name + "Device" + i)).ToArray();

        static GameObject MakeMarkerPrefab()
        {
            var mark = Rect(null, "Hoard board cell", 0, 0, 80, 80).gameObject.AddComponent<HoardCellMarker>();
            mark.Tint = Picture(mark.transform, "Planning tint", null, 1, 1, 78, 78);
            mark.Tint.color = new Color(1, 1, .9f, .045f);
            mark.Outline = Picture(mark.transform, "Only shown while aiming or guiding", art.Outline, 3, 3, 74, 74);
            mark.Outline.type = Image.Type.Sliced;
            mark.Outline.pixelsPerUnitMultiplier = 1.65f;
            mark.Outline.enabled = false;
            var prefab = PrefabUtility.SaveAsPrefabAsset(mark.gameObject, Root + "Prefabs/HoardBoardCell.prefab");
            Object.DestroyImmediate(mark.gameObject);
            return prefab;
        }

        static GameObject MakeUnitPrefab()
        {
            var view = Rect(null, "Hoard unit · foot pivot", 0, 0, 0, 0).gameObject.AddComponent<HoardUnitView>();
            var host = view.Foot;
            host.pivot = new Vector2(.5f, 0);
            view.Shadow = Picture(host, "Contact shadow", art.ContactShadow, 0, 0, 74, 45);
            view.Shadow.rectTransform.pivot = new Vector2(.5f, .19f);
            view.Shadow.rectTransform.anchoredPosition = new Vector2(0, 0);
            view.SlowRing = Picture(host, "Jelly around feet", art.JellyRing, 0, 0, 50, 39);
            view.SlowRing.rectTransform.pivot = Vector2.one * .5f;
            view.SlowRing.enabled = false;
            view.Body = Picture(host, "Body", null, 0, 10, 65, 65);
            view.Body.rectTransform.pivot = new Vector2(.5f, 0);
            view.Health = Picture(host, "Damage indicator", art.Panel, -17, -70, 34, 5);
            view.Health.type = Image.Type.Filled;
            view.Health.fillMethod = Image.FillMethod.Horizontal;
            view.Health.fillOrigin = 0;
            view.Health.enabled = false;
            var prefab = PrefabUtility.SaveAsPrefabAsset(view.gameObject, Root + "Prefabs/HoardUnit.prefab");
            Object.DestroyImmediate(view.gameObject);
            return prefab;
        }

        static void Board(HoardView view, RectTransform root, GameObject marker, GameObject unit)
        {
            view.Cells = new HoardCellMarker[HoardBoard.Count];
            view.Pieces = new HoardUnitView[HoardBoard.Count];
            view.Guests = new HoardUnitView[32];
            for (int i = 0; i < HoardBoard.Count; i++)
            {
                Cell cell = Cell.FromIndex(i);
                var mark = (GameObject)PrefabUtility.InstantiatePrefab(marker, root);
                mark.name = $"R{cell.Row + 1} C{cell.Col + 1}";
                Place((RectTransform)mark.transform, HoardView.BoardX + cell.Col * 80, HoardView.BoardY + cell.Row * 80, 80, 80);
                view.Cells[i] = mark.GetComponent<HoardCellMarker>();
                var piece = (GameObject)PrefabUtility.InstantiatePrefab(unit, view.GroundUnits);
                piece.name = $"Snack or device · {cell.Row + 1}.{cell.Col + 1}";
                view.Pieces[i] = piece.GetComponent<HoardUnitView>();
            }
            for (int i = 0; i < view.Guests.Length; i++)
            {
                var guest = (GameObject)PrefabUtility.InstantiatePrefab(unit, view.TallUnits);
                guest.name = "Guest " + (i + 1);
                view.Guests[i] = guest.GetComponent<HoardUnitView>();
                guest.SetActive(false);
            }
        }

        static void Forecast(RectTransform stage, HoardView view, Wave opening)
        {
            var root = Rect(stage, "Enemy entries and active paths", 0, 0, 600, 1120);
            Label(root, "Entry label", "来客入口", 50, 151, 81, 28, 17, Dark, TextAnchor.MiddleLeft);
            view.Lanes = new LaneView[HoardBoard.Cols];
            for (int i = 0; i < view.Lanes.Length; i++)
            {
                int lane = i;
                float x = HoardView.BoardX + lane * HoardView.Pitch;
                var marker = new LaneView { Icons = new Image[4], Counts = new Text[4] };
                view.Lanes[lane] = marker;
                marker.Trace = Picture(root, $"Approach lane {lane + 1}", art.LaneTrace, x + 4, 180, 72, 634);
                marker.Arrow = Picture(root, $"Active entrance {lane + 1}", art.EntryArrow, x + 23, 183, 34, 36);
                for (int slot = 0; slot < 4; slot++)
                {
                    marker.Icons[slot] = Picture(root, $"Preview {lane + 1}.{slot}", art.Mouse, x + 10, 147, 26, 28);
                    marker.Icons[slot].preserveAspect = true;
                    marker.Counts[slot] = Label(root, "Guest count", "", x + 33, 151, 25, 20, 15, Dark);
                    marker.Icons[slot].gameObject.SetActive(false);
                    marker.Counts[slot].gameObject.SetActive(false);
                }
                int count = opening.Arrivals.Where(a => a.Lane == lane).Sum(a => a.Count);
                marker.Trace.enabled = marker.Arrow.enabled = count > 0;
                if (count > 0)
                {
                    marker.Icons[0].gameObject.SetActive(true);
                    marker.Counts[0].gameObject.SetActive(true);
                    marker.Counts[0].text = $"×{count}";
                }
            }
        }

        static void SetupGoal(RectTransform stage, HoardView view)
        {
            var root = Rect(stage, "Pantry goal on the mat", 0, 0, 600, 1120);
            Label(root, "Protected object tag", "零食罐", 82, 882, 127, 32, 23, Dark, TextAnchor.MiddleRight);
            Picture(root, "Line pointing to jar", null, 214, 897, 21, 2).color = C(0x688F78);
            view.Hamster = Picture(root, "Hamster defender", art.Hamster, 365, 825, 147, 130);
            view.Hamster.preserveAspect = true;
            view.Jar = Picture(root, "Protected jar", art.Jar, 239, 809, 122, 145);
            view.Jar.preserveAspect = true;
            view.JarFill = Picture(root, "Jar fill", art.JarFill, 264, 849, 73, 73);
            view.JarFill.type = Image.Type.Filled;
            view.JarFill.fillMethod = Image.FillMethod.Vertical;
            view.JarFill.fillOrigin = 0;
        }

        static void Effects(RectTransform stage, HoardView view)
        {
            view.ShotsRoot = Rect(stage, "Projectiles", 0, 0, 600, 1120);
            view.EffectsRoot = Rect(stage, "Transient build, shot and impact cues", 0, 0, 600, 1120);
            view.Shots = Enumerable.Range(0, 80).Select(i => Pool(view.ShotsRoot, "Projectile " + (i + 1), art.Seed.Projectile)).ToArray();
            view.Particles = Enumerable.Range(0, 80).Select(i => Pool(view.EffectsRoot, "Effect " + (i + 1), art.Spark)).ToArray();
            view.Pop = Label(stage, "Stock lost at jar", "−1", 261, 831, 75, 46, 36, C(0xAB4A50));
            view.Pop.gameObject.SetActive(false);
        }

        static Image Pool(Transform root, string name, Sprite sprite)
        {
            var pic = Picture(root, name, sprite, 0, 0, 36, 36);
            pic.rectTransform.pivot = Vector2.one * .5f;
            pic.preserveAspect = true;
            pic.gameObject.SetActive(false);
            return pic;
        }

        static void Hud(RectTransform stage, HoardView view, HoardLevel level)
        {
            var hud = Rect(stage, "Compact field HUD", 0, 0, 600, 1120);
            view.Hud = hud.gameObject;
            Panel(hud, "Wave plaque", 38, 31, 177, 70, C(0x39755E));
            view.WaveLabel = Label(hud, "Wave", $"第 1 / {level.Waves.Length} 波", 47, 35, 159, 61, 27, Cream);
            Panel(hud, "Stock plaque", 225, 31, 140, 70, Cream);
            Label(hud, "Stock label", "库存", 238, 38, 115, 19, 16, Dark);
            view.Stock = Label(hud, "Stock", $"{level.JarCapacity} / {level.JarCapacity}", 236, 58, 119, 36, 25, Dark);
            Panel(hud, "Swap plaque", 375, 31, 115, 70, Sage);
            Label(hud, "Swap label", "剩余交换", 381, 38, 104, 19, 16, Dark);
            view.Swaps = Label(hud, "Swaps left", level.BaseSwaps.ToString(), 381, 58, 104, 35, 28, Dark);
            view.Pause = Button(hud, "Pause", "暂停", 502, 31, 60, 70, Cream, Dark, 17);

            view.StartBattle = Button(hud, "Start defense", "开始防守", 168, 1017, 264, 66, Warm, Dark, 27);
            view.Skip = Button(hud, "Skip tutorial", "跳过", 461, 1030, 85, 42, Cream, Dark, 16);
            view.Skip.gameObject.SetActive(false);
            var tip = Rect(hud, "Contextual tip", 0, 0, 600, 1120);
            var box = Panel(tip, "Tip bubble", 0, 0, 265, 39, C(0xFFF8DF));
            box.pixelsPerUnitMultiplier = 2.2f;
            view.TipBox = box.rectTransform;
            view.TipLabel = Label(box.transform, "Tip text", "", 0, 0, 258, 39, 17, Dark);
            Stretch(view.TipLabel.rectTransform);
            view.TipArrow = Picture(tip, "Guide to source cell", art.EntryArrow, 0, 0, 32, 32);
            view.TipArrow.rectTransform.pivot = Vector2.one * .5f;
            view.TipArrow.enabled = false;
            view.TipBox.gameObject.SetActive(false);
        }

        static void Menus(RectTransform stage, HoardView view)
        {
            var home = Rect(stage, "Title screen", 0, 0, 600, 1120);
            view.Home = home.gameObject;
            Scrim(home, "Title screen backdrop", new Color32(63, 89, 64, 155));
            Panel(home, "Title book shadow", 48, 305, 504, 493, C(0x85664A));
            Panel(home, "Title book", 48, 295, 504, 493, Cream);
            Picture(home, "Title little hamster", art.Hamster, 200, 323, 200, 173).preserveAspect = true;
            Label(home, "English game title", "HAMSTER HOARD!", 74, 502, 452, 30, 22, C(0x52836B));
            Label(home, "Game title", "仓鼠仓鼠，别囤了！", 70, 539, 460, 68, 39, Dark);
            view.Enter = Button(home, "Enter battlefield", "进入战场", 133, 657, 334, 70, Warm, Dark, 29);
            home.gameObject.SetActive(false);
            var overlay = Rect(stage, "Pause, perks and results", 0, 0, 600, 1120);
            view.Overlay = overlay.gameObject;
            Scrim(overlay, "Modal backdrop", new Color32(41, 62, 43, 163));
            Panel(overlay, "Modal shadow", 52, 315, 496, 455, C(0x85664A));
            Panel(overlay, "Modal surface", 52, 304, 496, 455, Cream);
            Picture(overlay, "Modal star", art.Star.Snack, 270, 322, 60, 60).preserveAspect = true;
            view.ModalTitle = Label(overlay, "Modal title", "", 73, 389, 454, 52, 36, Dark);
            view.ModalBody = Label(overlay, "Modal description", "", 76, 447, 448, 57, 20, Dark);
            var cards = Rect(overlay, "Perk choices", 77, 505, 446, 232);
            view.CardPanel = cards.gameObject;
            view.Cards = new PerkView[3];
            for (int i = 0; i < 3; i++)
            {
                int y = i * 76;
                var card = new PerkView();
                card.Button = Button(cards, $"Perk {i + 1}", "", 0, y, 446, 68, Sage, Dark, 20);
                card.Icon = Picture(cards, "Perk tile", art.Star.Snack, 10, y + 7, 54, 54);
                card.Title = Label(cards, "Perk title", "", 79, y + 5, 348, 32, 24, Dark, TextAnchor.MiddleLeft);
                card.Detail = Label(cards, "Perk effect", "", 79, y + 35, 348, 27, 17, Dark, TextAnchor.MiddleLeft);
                view.Cards[i] = card;
            }
            var menu = Rect(overlay, "Pause or finish actions", 94, 513, 412, 212);
            view.MenuPanel = menu.gameObject;
            view.Continue = Button(menu, "Resume", "继续", 0, 0, 412, 59, Warm, Dark, 24);
            view.Restart = Button(menu, "Restart", "重新开始", 0, 71, 412, 59, Sage, Dark, 24);
            view.Replay = Button(menu, "Replay tutorial", "重看引导", 0, 141, 412, 59, Sage, Dark, 22);
            overlay.gameObject.SetActive(false);
        }

        static void Scrim(RectTransform group, string name, Color color)
        {
            var image = Picture(group, name, null, -4000, -4000, 8600, 9120);
            image.color = color;
            image.raycastTarget = true;
        }

        static Color C(int hex) => HoardView.Hex(hex);
        static void Place(RectTransform t, float x, float y, float w, float h)
        {
            t.anchoredPosition = new Vector2(x, -y);
            t.sizeDelta = new Vector2(w, h);
        }
        static void Stretch(RectTransform t)
        {
            t.anchorMin = Vector2.zero;
            t.anchorMax = Vector2.one;
            t.offsetMin = t.offsetMax = Vector2.zero;
        }
        static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            if (parent) rt.SetParent(parent, false);
            rt.pivot = rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            Place(rt, x, y, w, h);
            return rt;
        }
        static Image Picture(Transform parent, string name, Sprite sprite, float x, float y, float w, float h)
        {
            var image = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }
        static Image Panel(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var image = Picture(parent, name, art.Panel, x, y, w, h);
            image.type = Image.Type.Sliced;
            image.color = color;
            panels.Add(image);
            return image;
        }
        static Text Label(Transform parent, string name, string text, float x, float y, float w, float h,
            int size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var label = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.text = text;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            return label;
        }
        static Button Button(Transform parent, string name, string text, float x, float y, float w, float h,
            Color color, Color ink, int size)
        {
            var plate = Panel(parent, name, x, y, w, h, color);
            plate.raycastTarget = true;
            var button = plate.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            var colors = button.colors;
            colors.disabledColor = new Color(1, 1, 1, .61f);
            colors.pressedColor = C(0xE6CDB0);
            colors.fadeDuration = 0;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            Label(plate.transform, "Label", text, 0, 0, w, h, size, ink);
            return button;
        }
    }
}
