using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HamsterHoard
{
    public static class BeaconBuild
    {
        [MenuItem("Tools/Hamster Hoard/Build Android preview")]
        public static void AndroidPreview()
        {
            const BuildTargetGroup android = BuildTargetGroup.Android;
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new InvalidOperationException("Switch the active build target to Android first.");
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/HamsterHoard/Art/Port/AppIcon.png");
            if (!icon) throw new FileNotFoundException("AppIcon.png");
            var previousIcons = PlayerSettings.GetIconsForTargetGroup(BuildTargetGroup.Unknown);
            using var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            const string overrideKey = "overrideDefaultApplicationIdentifier";
            bool hadOverride = settings.FindProperty(overrideKey).boolValue;
            var previousId = PlayerSettings.GetApplicationIdentifier(android);
            string product = PlayerSettings.productName;
            bool bundle = EditorUserBuildSettings.buildAppBundle;
            try
            {
                // A preview installs alongside the old game and keeps the editor's PlayerPrefs separate.
                PlayerSettings.productName = "喵守灯塔";
                PlayerSettings.SetApplicationIdentifier(android, "com.hamsterhoard.beacon.preview");
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icon });
                EditorUserBuildSettings.buildAppBundle = false;
                Directory.CreateDirectory("Builds");
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/HamsterHoard/Scenes/HamsterHoard.unity" },
                    locationPathName = "Builds/Beacon-preview.apk",
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException("Android build: " + report.summary.result);
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = bundle;
                PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, previousIcons);
                PlayerSettings.productName = product;
                PlayerSettings.SetApplicationIdentifier(android, previousId);
                settings.Update();
                settings.FindProperty(overrideKey).boolValue = hadOverride;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
