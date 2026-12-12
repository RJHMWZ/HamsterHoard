using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HamsterHoard
{
    [InitializeOnLoad]
    public static class HoardCaptureEditor
    {
        const string Work = HoardCapturePilot.Work;
        static string launching;

        static HoardCaptureEditor()
        {
            EditorApplication.update += Update;
            EditorApplication.playModeStateChanged += PlayMode;
        }

        static void Update()
        {
            if (EditorApplication.isCompiling) return;
            string mode = File.Exists(Work + ".mode") ? File.ReadAllText(Work + ".mode").Trim() : "";
            if (EditorApplication.isPlaying)
            {
                if (mode.Length > 0 && File.Exists(Work + "." + mode + ".result")) EditorApplication.isPlaying = false;
                return;
            }
            if (launching != null && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                string start = launching;
                launching = null;
                EditorApplication.isPlaying = true;
                return;
            }
            if (!File.Exists(Work + ".request") || EditorApplication.isPlayingOrWillChangePlaymode) return;
            mode = File.ReadAllText(Work + ".request").Trim();
            File.Delete(Work + ".request");
            try
            {
                var scene = EditorSceneManager.GetActiveScene();
                if (scene.path != "Assets/HamsterHoard/Scenes/HamsterHoard.unity" || scene.isDirty)
                    throw new InvalidOperationException("Open saved HamsterHoard before running pilot.");
                int index = SelectSize(HoardCapturePilot.Resolution(mode));
                SessionState.SetInt("HoardPilotOriginalGameView", index);
                File.WriteAllText(Work + ".mode", mode);
                launching = mode;
            }
            catch (Exception error) { File.WriteAllText(Work + "." + mode + ".result", error.ToString()); }
        }

        static void PlayMode(PlayModeStateChange state)
        {
            if (!File.Exists(Work + ".mode")) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
                new GameObject("Temporary rendered Game View verification").AddComponent<HoardCapturePilot>();
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                File.Delete(Work + ".mode");
                int index = SessionState.GetInt("HoardPilotOriginalGameView", -1);
                if (index >= 0) SelectSize(default, index);
            }
        }

        static int SelectSize(Vector2Int size, int restore = -1)
        {
            var asm = typeof(EditorWindow).Assembly;
            var editorType = asm.GetType("UnityEditor.GameView");
            var sizesType = asm.GetType("UnityEditor.GameViewSizes");
            var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var sizes = singleton.GetProperty("instance").GetValue(null);
            var group = sizesType.GetMethod("GetGroup").Invoke(sizes, new[] { Enum.Parse(asm.GetType("UnityEditor.GameViewSizeGroupType"), "Standalone") });
            var type = group.GetType();
            int index = restore;
            if (restore < 0)
            {
                string[] labels = (string[])type.GetMethod("GetDisplayTexts").Invoke(group, null);
                index = Array.FindIndex(labels, s => s.Replace(" ", "").Contains($"{size.x}x{size.y}"));
                if (index < 0)
                {
                    var fixedSize = Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
                    var preset = Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),
                        new object[] { fixedSize, size.x, size.y, "Hoard test" });
                    type.GetMethod("AddCustomSize").Invoke(group, new[] { preset });
                    index = labels.Length;
                    SessionState.SetInt("HoardTemporarySize", index);
                }
            }
            var window = EditorWindow.GetWindow(editorType);
            var property = editorType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            int previous = (int)property.GetValue(window);
            property.SetValue(window, index);
            int temporary = SessionState.GetInt("HoardTemporarySize", -1);
            if (restore >= 0 && temporary >= 0)
            {
                SessionState.EraseInt("HoardTemporarySize");
                type.GetMethod("RemoveCustomSize").Invoke(group, new object[] { temporary });
            }
            window.Focus();
            window.Repaint();
            return previous;
        }
    }
}
