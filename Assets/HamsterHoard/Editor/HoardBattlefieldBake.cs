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
        const string BurrowPath = ArtPath + "MouseBurrow.png";
        static readonly string[] SpriteFiles = { "BoardMat", "SnackCastle", "HamsterExpressions", "EnemyMouse",
            "SeedDevices", "CookieDevices", "JellyDevices", "WalnutBarriers", "RewardChests", "HeartIcon", "MoveBadge" };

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
            Sprite[] Levels(string family, int count) => Enumerable.Range(1, count)
                .Select(level => sprites.Values.Single(sprite => sprite.name.StartsWith($"{family}_Lv{level:00}_", StringComparison.Ordinal)))
                .ToArray();

            art.FieldMat = sprites["Board_Shortbread_8x8"];
            art.Castle = sprites["Base_SnackCastle"];
            art.HamsterIdle = sprites["Hero_Hamster_Idle"];
            art.HamsterWorried = sprites["Hero_Hamster_Worried"];
            art.HamsterCute = sprites["Hero_Hamster_Cute"];
            art.HamsterSleep = sprites["Hero_Hamster_Sleep"];
            art.HamsterStrict = sprites["Hero_Hamster_Strict"];
            art.HamsterSurprised = sprites["Hero_Hamster_Surprised"];
            art.HamsterHappy = sprites["Hero_Hamster_Happy"];
            art.HamsterBigHappy = sprites["Hero_Hamster_BigHappy"];
            art.MouseRunUp = Enumerable.Range(0, 4).Select(i => sprites[$"Enemy_Mouse_Run_Up_{i:00}"]).ToArray();
            art.Chests = Levels("Chest", 4);
            art.Seed.Snack = sprites["Snack_SunflowerSeed"];
            art.Cookie.Snack = sprites["Snack_Cookie"];
            art.Jelly.Snack = sprites["Snack_Jelly"];
            art.Walnut.Snack = sprites["Snack_Walnut"];
            art.Seed.Devices = Levels("Tower_Seed", 3);
            art.Cookie.Devices = Levels("Tower_Cookie", 3);
            art.Jelly.Devices = Levels("Tower_Jelly", 3);
            art.Walnut.Devices = Levels("Barrier_Walnut", 3);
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
            Transform background = canvas.Find("Bakery ground");
            if (background)
            {
                if (background.TryGetComponent<AspectRatioFitter>(out var fitter)) Object.DestroyImmediate(fitter);
                var rect = (RectTransform)background;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                var image = background.GetComponent<Image>();
                image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + "BakeryGround.png");
                image.color = Color.white;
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
            badge.sprite = sprites["MoveUI"];
            badge.color = Color.white;
            badge.type = Image.Type.Simple;
            badge.preserveAspect = true;
            Place(view.Swaps.rectTransform, new Rect(50, 30, 43, 34));
            view.Swaps.color = HoardView.Hex(0x623922);

            Remove(view.Stage, "Enemy entries and active paths");
            Remove(view.Stage, "Foreground entry dust");
            SetupEntryHoles(view);

            view.TipArrow = SetGlyph(view.TipBox.parent.Find("Guide to source cell"), font, "\u2193", 25, ink);
            view.TipArrow.enabled = false;
            view.Home.transform.Find("Title little hamster").GetComponent<Image>().sprite = view.Art.HamsterIdle;
            view.Overlay.transform.Find("Modal star").GetComponent<Image>().sprite = view.Art.Chests[0];
        }

        static void SetupEntryHoles(HoardView view)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(BurrowPath);
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 512;
                importer.SaveAndReimport();
            }
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BurrowPath);
            RectTransform root = FindOrCreateRect(view.BoardRoot, "Mouse burrows",
                new Rect(0, 0, HoardView.BoardWidth, HoardView.BoardHeight));
            root.SetAsLastSibling();
            root.SetSiblingIndex(view.GroundUnits.GetSiblingIndex());
            const float width = 68;
            float height = width * sprite.rect.height / sprite.rect.width;
            view.EntryHoles = new Image[HoardBoard.Cols];
            for (int lane = 0; lane < view.EntryHoles.Length; lane++)
            {
                Vector2 at = HoardView.GuestFoot(lane, HoardBattle.StartY);
                var rect = FindOrCreateRect(root, $"Burrow {lane + 1}",
                    new Rect(at.x + (HoardView.BoardWidth - width) * .5f, (HoardView.BoardHeight - height) * .5f - at.y, width, height));
                if (!rect.TryGetComponent<Image>(out var image)) image = rect.gameObject.AddComponent<Image>();
                image.sprite = sprite;
                image.raycastTarget = false;
                view.EntryHoles[lane] = image;
            }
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
