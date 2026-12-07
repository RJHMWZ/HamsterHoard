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
            if (scene.isDirty || EditorApplication.isPlaying)
                throw new InvalidOperationException("Save the scene and exit Play Mode before baking.");
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);

            var game = Object.FindObjectOfType<HoardGame>();
            var view = game.View;
            BindArt(view.Art);
            view.FieldMat.name = "Green 8 by 8 board";
            Place(view.FieldMat.rectTransform, new Rect(HoardView.BoardX, HoardView.BoardY, HoardView.BoardWidth, HoardView.BoardHeight));
            ResizeGrid(game);
            ResizeForecast(view);
            SetupGoal(view);
            SetupHud(view, game.Level);
            view.ApplyArt();
            view.DrawBoard(game.Level.OpeningBoard(game.Level.Seed));
            view.DrawForecast(game.Level.Waves[0], false);
            EditorUtility.SetDirty(view.Art);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + ScenePath);
            AssetDatabase.SaveAssets();
        }

        static void BindArt(HoardVisuals art)
        {
            string path = Root + "Art/All.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.maxTextureSize < 4096)
            {
                importer.maxTextureSize = 4096;
                importer.SaveAndReimport();
            }

            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(sprite => sprite.name);
            Sprite Get(string name, Sprite fallback = null) =>
                sprites.TryGetValue(name, out Sprite sprite) ? sprite : fallback;

            art.FieldMat = Get("Board_Green_8x8", art.FieldMat);
            art.Castle = Get("Base_SnackCastle", art.Castle);
            art.Hamster = Get("Hero_Hamster_Idle", art.Hamster);
            art.HamsterHug = Get("Hero_Hamster_Worried", art.HamsterHug);
            art.Flag = Get("Flag_Red");
            if (!art.Flag) art.Flag = ImportFlagPlaceholder();
            art.Mouse = Get("Enemy_Mouse_Run_Up_00", art.Mouse);
            art.MouseRunUp = Enumerable.Range(0, 4).Select(i => Get($"Enemy_Mouse_Run_Up_{i:00}")).Where(sprite => sprite).ToArray();
            art.Chests = Levels(sprites, "Chest", 4, art.Chests);
            art.Seed.Snack = Get("Snack_SunflowerSeed", art.Seed.Snack);
            art.Cookie.Snack = Get("Snack_Cookie", art.Cookie.Snack);
            art.Jelly.Snack = Get("Snack_Jelly", art.Jelly.Snack);
            art.Walnut.Snack = Get("Snack_Walnut", art.Walnut.Snack);
            art.Star.Snack = Get("Snack_StarCandy", art.Star.Snack);
            art.Seed.Devices = Levels(sprites, "Tower_Seed", 3, art.Seed.Devices);
            art.Cookie.Devices = Levels(sprites, "Tower_Cookie", 3, art.Cookie.Devices);
            art.Jelly.Devices = Levels(sprites, "Tower_Jelly", 3, art.Jelly.Devices);
            art.Walnut.Devices = Levels(sprites, "Barrier_Walnut", 3, art.Walnut.Devices);
        }

        static Sprite[] Levels(Dictionary<string, Sprite> sprites, string family, int count, Sprite[] previous)
        {
            var levels = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                string prefix = $"{family}_Lv{i + 1:00}_";
                levels[i] = sprites.Values.FirstOrDefault(sprite => sprite.name.StartsWith(prefix, StringComparison.Ordinal));
                if (!levels[i] && previous != null && i < previous.Length) levels[i] = previous[i];
            }
            return levels;
        }

        static Sprite ImportFlagPlaceholder()
        {
            string path = Root + "Art/Placeholders/RedFlag.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void ResizeGrid(HoardGame game)
        {
            var view = game.View;
            Transform markerRoot = view.Cells[0].transform.parent;
            var markers = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/HoardBoardCell.prefab");
            var units = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/HoardUnit.prefab");
            int oldCellCount = view.Cells.Length;
            Array.Resize(ref view.Cells, HoardBoard.Count);
            Array.Resize(ref view.Pieces, HoardBoard.Count);
            for (int i = 0; i < HoardBoard.Count; i++)
            {
                Cell cell = Cell.FromIndex(i);
                Rect bounds = HoardView.CellRect(cell);
                var mark = i < oldCellCount ? view.Cells[i] :
                    ((GameObject)PrefabUtility.InstantiatePrefab(markers, markerRoot)).GetComponent<HoardCellMarker>();
                mark.name = $"R{cell.Row + 1} C{cell.Col + 1}";
                Place((RectTransform)mark.transform, bounds);
                view.Cells[i] = mark;

                var piece = i < oldCellCount ? view.Pieces[i] :
                    ((GameObject)PrefabUtility.InstantiatePrefab(units, view.GroundUnits)).GetComponent<HoardUnitView>();
                piece.name = $"Snack or device · {cell.Row + 1}.{cell.Col + 1}";
                view.Pieces[i] = piece;
            }

            Rect first = HoardView.CellRect(new Cell(0, 0));
            Rect last = HoardView.CellRect(new Cell(HoardBoard.Rows - 1, HoardBoard.Cols - 1));
            Place((RectTransform)game.Pointer.transform, Rect.MinMaxRect(first.xMin, first.yMin, last.xMax, last.yMax));
        }

        static void ResizeForecast(HoardView view)
        {
            Transform root = view.Lanes[0].Arrow.transform.parent;
            foreach (Transform child in root.Cast<Transform>().ToArray())
                if (child.name == "Entry label" || child.name.StartsWith("Guest count", StringComparison.Ordinal))
                    Object.DestroyImmediate(child.gameObject);

            int oldLanes = view.Lanes.Length;
            Array.Resize(ref view.Lanes, HoardBoard.Cols);
            for (int lane = 0; lane < view.Lanes.Length; lane++)
            {
                if (lane >= oldLanes)
                {
                    LaneView source = view.Lanes[0];
                    var extra = new LaneView { Icons = new Image[4] };
                    extra.Trace = Object.Instantiate(source.Trace, root);
                    extra.Arrow = Object.Instantiate(source.Arrow, root);
                    for (int slot = 0; slot < 4; slot++)
                        extra.Icons[slot] = Object.Instantiate(source.Icons[slot], root);
                    view.Lanes[lane] = extra;
                }
                LaneView marker = view.Lanes[lane];
                Vector2 entry = HoardView.GuestFoot(lane, HoardBattle.StartY);
                float top = -HoardView.GuestFoot(lane, HoardBattle.GoalY).y;
                marker.Trace.name = $"Approach lane {lane + 1}";
                Place(marker.Trace.rectTransform, new Rect(entry.x - 27, top, 54, -entry.y - top));
                marker.Trace.rectTransform.localEulerAngles = Vector3.zero;
                marker.Trace.rectTransform.localScale = new Vector3(1, -1, 1);
                marker.Trace.rectTransform.anchoredPosition = new Vector2(entry.x - 27, entry.y);
                marker.Arrow.name = $"Active entrance {lane + 1}";
                marker.Arrow.rectTransform.pivot = Vector2.one * .5f;
                marker.Arrow.rectTransform.anchoredPosition = entry;
                marker.Arrow.rectTransform.sizeDelta = new Vector2(35, 35);
                marker.Arrow.rectTransform.localEulerAngles = Vector3.forward * 180;
                for (int slot = 0; slot < 4; slot++)
                    marker.Icons[slot].name = $"Preview {lane + 1}.{slot}";
            }
        }

        static void SetupGoal(HoardView view)
        {
            Transform root = view.Castle.transform.parent;
            root.name = "Snack castle and defenders";
            foreach (string oldName in new[] { "Protected object tag", "Line pointing to jar" })
            {
                Transform child = root.Find(oldName);
                if (child) Object.DestroyImmediate(child.gameObject);
            }
            if (!view.Flag)
            {
                var flag = new GameObject("Red flag", typeof(RectTransform), typeof(Image));
                flag.transform.SetParent(root, false);
                view.Flag = flag.GetComponent<Image>();
                view.Flag.raycastTarget = false;
                view.Flag.preserveAspect = true;
            }

            RectTransform flagRect = view.Flag.rectTransform;
            flagRect.anchorMin = flagRect.anchorMax = new Vector2(0, 1);
            flagRect.pivot = new Vector2(.2f, 0);
            Place(flagRect, new Rect(407, 198, 48, 79));
            flagRect.SetAsFirstSibling();
            view.Castle.name = "Protected snack castle";
            Place(view.Castle.rectTransform, new Rect(HoardView.BoardX, 157, HoardView.BoardWidth, 154));
            view.Hamster.transform.SetAsLastSibling();
            Place(view.Hamster.rectTransform, new Rect(250, 107, 100, 101));
            view.Home.transform.Find("Title little hamster").GetComponent<Image>().sprite = view.Art.Hamster;

            var oldDamageNumber = view.Stage.Find("Stock lost at castle");
            if (oldDamageNumber) Object.DestroyImmediate(oldDamageNumber.gameObject);
        }

        static void SetupHud(HoardView view, HoardLevel level)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(Root + "Art/HudIcons.png")
                .OfType<Sprite>().ToDictionary(sprite => sprite.name);
            Sprite capsule = sprites["Capsule"];
            Transform hud = view.Hud.transform;
            Color cream = HoardView.Hex(0xFFF6DF);
            Color ink = HoardView.Hex(0x3D6050);
            Color rose = HoardView.Hex(0xBC4C49);

            Image moves = HudImage(hud, "Moves badge", capsule, ink, new Rect(153, 43, 86, 42), true);
            HudImage(moves.transform, "Swap icon", sprites["Swap"], cream, new Rect(12, 8, 26, 26));
            view.Swaps.transform.SetParent(moves.transform, false);
            Place(view.Swaps.rectTransform, new Rect(39, 0, 36, 42));
            view.Swaps.fontSize = 28;
            view.Swaps.fontStyle = FontStyle.Bold;
            view.Swaps.color = cream;
            view.Swaps.text = level.BaseSwaps.ToString();

            Image health = HudImage(hud, "Castle health badge", capsule, cream, new Rect(251, 43, 196, 42), true);
            HudImage(health.transform, "Heart", sprites["Heart"], rose, new Rect(12, 10, 22, 22));
            Image track = HudImage(health.transform, "Health track", capsule, HoardView.Hex(0xDBC8AF),
                new Rect(44, 14, 138, 14), true);
            if (!track.TryGetComponent<Mask>(out _)) track.gameObject.AddComponent<Mask>();
            var fill = view.CastleHealth;
            fill.name = "Castle health";
            fill.transform.SetParent(track.transform, false);
            Place(fill.rectTransform, new Rect(0, 0, 138, 14));
            fill.sprite = sprites["Solid"];
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 1;
            fill.color = rose;

            foreach (string name in new[] { "Wave plaque", "Wave", "Stock plaque", "Stock label", "Stock", "Swap plaque", "Swap label" })
            {
                Transform child = hud.Find(name);
                if (child) Object.DestroyImmediate(child.gameObject);
            }

            StyleAction(view.Pause, capsule, cream, new Rect(61, 1030, 44, 44), "", ink, 18);
            HudImage(view.Pause.transform, "Pause icon", sprites["Pause"], ink, new Rect(13, 13, 18, 18));
            StyleAction(view.StartBattle, capsule, ink, new Rect(212, 1028, 176, 48), "开始防守", cream, 22);
            StyleAction(view.Skip, capsule, cream, new Rect(461, 1030, 85, 44), "跳过", ink, 16);

            view.PanelImages = view.PanelImages.Where(image => image && image != view.Pause.targetGraphic &&
                image != view.StartBattle.targetGraphic && image != view.Skip.targetGraphic).ToArray();
        }

        static Image HudImage(Transform parent, string name, Sprite sprite, Color color, Rect bounds, bool sliced = false)
        {
            Transform existing = parent.Find(name);
            var image = existing ? existing.GetComponent<Image>() :
                new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            RectTransform rect = image.rectTransform;
            if (!existing) rect.SetParent(parent, false);
            rect.pivot = rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            Place(rect, bounds);
            image.sprite = sprite;
            image.color = color;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = 1.65f;
            image.raycastTarget = false;
            return image;
        }

        static void StyleAction(Button button, Sprite sprite, Color background, Rect bounds, string caption, Color ink, int size)
        {
            var image = (Image)button.targetGraphic;
            image.sprite = sprite;
            image.color = background;
            image.pixelsPerUnitMultiplier = 1.65f;
            Place(image.rectTransform, bounds);
            var label = button.GetComponentInChildren<Text>();
            label.text = caption;
            label.fontSize = size;
            label.color = ink;
            Place(label.rectTransform, new Rect(Vector2.zero, bounds.size));
        }

        static void Place(RectTransform transform, Rect bounds)
        {
            transform.anchoredPosition = new Vector2(bounds.x, -bounds.y);
            transform.sizeDelta = bounds.size;
        }
    }
}
