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
        const string ArtPath = Root + "Art/";
        static readonly string[] SpriteFiles = { "Port/Lagoon", "Port/Wake", "Port/Surge", "Port/Captain",
            "Port/Tide", "Port/Beacon", "HeartIcon" };

        [MenuItem("Tools/Hamster Hoard/Save battle mat scene")]
        public static void Bake()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Save the open scene and exit Play Mode before baking.");
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);

            CleanPrefab("HoardUnit", "Contact shadow", "Jelly around feet");
            CleanPrefab("HoardBoardCell");

            var game = Object.FindObjectOfType<HoardGame>();
            var view = game.View;
            var sprites = SpriteFiles.SelectMany(name => AssetDatabase.LoadAllAssetsAtPath(ArtPath + name + ".png"))
                .OfType<Sprite>().ToDictionary(sprite => sprite.name);
            BindArt(view.Art, sprites);

            ClearLegacyImages(scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Image>(true)));
            LayoutBattlefield(game);
            RefreshInterface(view, sprites);
            view.ApplyArt();
            view.DrawBoard(game.Level.OpeningBoard(game.Level.Seed));
            foreach (var piece in view.Pieces)
            {
                RecordOverride(piece.Foot);
                RecordOverride(piece.Body);
                RecordOverride(piece.Body.rectTransform);
                RecordOverride(piece.gameObject);
            }

            EditorUtility.SetDirty(view.Art);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + ScenePath);
            AssetDatabase.SaveAssets();
        }

        static void BindArt(HoardVisuals art, Dictionary<string, Sprite> sprites)
        {
            void Family(SnackArt family, string name)
            {
                family.Snack = sprites[name + "0"];
                family.Devices = Enumerable.Range(1, 3).Select(i => sprites[name + i]).ToArray();
            }

            art.FieldMat = sprites["Lagoon"];
            art.EntryTabClosed = sprites["Wake"];
            art.EntryTabOpen = sprites["Surge"];
            art.KeyArt = sprites["Beacon"];
            art.Castle = sprites["Port"];
            art.HamsterIdle = sprites["Captain_Idle"];
            art.HamsterWorried = sprites["Captain_Worried"];
            art.HamsterCute = sprites["Captain_Cute"];
            art.HamsterSleep = sprites["Captain_Sleep"];
            art.HamsterStrict = sprites["Captain_Strict"];
            art.HamsterSurprised = sprites["Captain_Surprised"];
            art.HamsterHappy = sprites["Captain_Happy"];
            art.HamsterBigHappy = sprites["Captain_BigHappy"];
            art.Invaders = new[] { sprites["Ink"], sprites["Squid"], sprites["ReefTurtle"], sprites["Crab"] };
            art.Chests = Enumerable.Range(0, 4).Select(i => sprites["Chest" + i]).ToArray();
            Family(art.Seed, "Star");
            Family(art.Cookie, "Conch");
            Family(art.Jelly, "Ice");
            Family(art.Walnut, "Puffer");
        }

        static void CleanPrefab(string filename, params string[] decorationNames)
        {
            string path = Root + "Prefabs/" + filename + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool changed = ClearLegacyImages(root.GetComponentsInChildren<Image>(true));
                foreach (string name in decorationNames)
                {
                    Transform child = root.transform.Find(name);
                    if (!child) continue;
                    Object.DestroyImmediate(child.gameObject);
                    changed = true;
                }
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static bool ClearLegacyImages(IEnumerable<Image> images)
        {
            bool changed = false;
            foreach (var image in images)
            {
                if (!image.sprite) continue;
                string path = AssetDatabase.GetAssetPath(image.sprite);
                if (path.StartsWith(ArtPath, StringComparison.Ordinal)) continue;
                image.sprite = null;
                image.type = Image.Type.Simple;
                RecordOverride(image);
                changed = true;
            }
            return changed;
        }

        static void LayoutBattlefield(HoardGame game)
        {
            var view = game.View;
            Place(view.FieldMat.rectTransform, new Rect(0, 0, HoardView.BoardWidth, HoardView.BoardHeight));
            for (int i = 0; i < view.Cells.Length; i++)
            {
                var marker = (RectTransform)view.Cells[i].transform;
                Place(marker, HoardView.CellRect(Cell.FromIndex(i)));
                RecordOverride(marker);
            }
            Rect first = HoardView.CellRect(Cell.FromIndex(0));
            Rect last = HoardView.CellRect(Cell.FromIndex(HoardBoard.Count - 1));
            Place((RectTransform)game.Pointer.transform, Rect.MinMaxRect(first.xMin, first.yMin, last.xMax, last.yMax));
        }

        static void RefreshInterface(HoardView view, Dictionary<string, Sprite> sprites)
        {
            Transform canvas = view.transform;
            Transform background = canvas.Find("Gift box background");
            if (background)
            {
                if (background.TryGetComponent<AspectRatioFitter>(out var fitter)) Object.DestroyImmediate(fitter);
                var rect = (RectTransform)background;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                view.Backdrop = background.GetComponent<HoardGiftBoxBackdrop>();
                view.Backdrop.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + "Port/HighSea.png");
                view.Backdrop.color = Color.white;
            }
            Remove(view.Castle.transform.parent, "Red flag");

            Font font = view.Swaps.font;
            Transform hud = view.Hud.transform;
            Color ink = HoardView.Hex(0x3D6050);
            SetGlyph(view.Pause.transform.Find("Pause icon"), font, "\u2161", 19, ink);
            Place((RectTransform)view.Pause.transform, new Rect(48, 45, 44, 44));
            Place((RectTransform)view.Skip.transform, new Rect(461, 104, 85, 44));
            Remove(hud, "Start defense");

            Remove(hud, "Castle health badge");
            RectTransform hearts = FindOrCreateRect(hud, "Castle hearts", new Rect(227, 54.5f, 145, 25));
            view.Hearts = new Image[HoardGame.CastleMaxHealth];
            for (int i = 0; i < view.Hearts.Length; i++)
            {
                var rect = FindOrCreateRect(hearts, $"Heart {i + 1}", new Rect(i * 30, 0, 25, 25));
                if (!rect.TryGetComponent<Image>(out var heart)) heart = rect.gameObject.AddComponent<Image>();
                heart.sprite = sprites["BloodIcon"];
                heart.preserveAspect = true;
                heart.raycastTarget = false;
                heart.enabled = true;
                heart.color = Color.white;
                view.Hearts[i] = heart;
            }

            RectTransform moves = FindOrCreateRect(hud, "Moves badge", new Rect(446, 20, 106, 73));
            Remove(moves, "Swap icon");
            var badge = moves.GetComponent<Image>();
            badge.sprite = sprites["Lagoon"];
            badge.color = Color.white;
            badge.type = Image.Type.Simple;
            badge.preserveAspect = true;
            Place(view.Swaps.rectTransform, new Rect(50, 30, 43, 34));
            view.Swaps.color = HoardView.Hex(0x623922);

            Remove(view.Stage, "Enemy entries and active paths");
            Remove(view.Stage, "Foreground entry dust");
            SetupEntryTabs(view);

            view.TipArrow = SetGlyph(view.TipBox.parent.Find("Guide to source cell"), font, "\u2193", 25, ink);
            view.TipArrow.enabled = false;
            view.Home.transform.Find("Title little hamster").GetComponent<Image>().sprite = view.Art.HamsterIdle;
            view.Overlay.transform.Find("Modal star").GetComponent<Image>().sprite = view.Art.Chests[0];
        }

        static void SetupEntryTabs(HoardView view)
        {
            RectTransform root = FindOrCreateRect(view.BoardRoot, "Gift box entry tabs",
                new Rect(0, 0, HoardView.BoardWidth, HoardView.BoardHeight));
            root.SetAsLastSibling();
            root.SetSiblingIndex(view.GroundUnits.GetSiblingIndex());
            Vector2 size = HoardView.EntryTabSize;
            view.EntryTabs = new Image[HoardBoard.Cols];
            for (int lane = 0; lane < view.EntryTabs.Length; lane++)
            {
                Vector2 at = HoardView.GuestFoot(lane, HoardBattle.StartY);
                Vector2 topLeft = new Vector2(at.x, -at.y) + (root.rect.size - size) * .5f;
                var rect = FindOrCreateRect(root, $"Paper tab {lane + 1}", new Rect(topLeft, size));
                if (!rect.TryGetComponent<Image>(out var image)) image = rect.gameObject.AddComponent<Image>();
                image.sprite = view.Art.EntryTabClosed;
                image.raycastTarget = false;
                view.EntryTabs[lane] = image;
            }
            view.Backdrop.FrontTab = (RectTransform)view.Castle.transform.parent;
            view.Backdrop.SetVerticesDirty();
        }

        static Text SetGlyph(Transform icon, Font font, string glyph, int size, Color color)
        {
            if (icon.TryGetComponent<Image>(out var image)) Object.DestroyImmediate(image);
            if (!icon.TryGetComponent<Text>(out var text)) text = icon.gameObject.AddComponent<Text>();
            icon.localRotation = Quaternion.identity;
            text.font = font;
            text.text = glyph;
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        static void Remove(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child) Object.DestroyImmediate(child.gameObject);
        }

        static RectTransform FindOrCreateRect(Transform parent, string name, Rect bounds)
        {
            var rect = parent.Find(name) as RectTransform;
            if (!rect)
            {
                rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                rect.SetParent(parent, false);
            }
            Place(rect, bounds);
            return rect;
        }

        static void Place(RectTransform rect, Rect bounds) => HoardView.PlaceUiRect(rect, bounds);

        static void RecordOverride(Object target)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }
    }
}
