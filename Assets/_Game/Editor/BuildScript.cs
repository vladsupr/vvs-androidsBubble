using System;
using System.IO;
using System.Linq;
using Game.Runtime.Platform;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// One build pipeline for both platforms. Usable from the "Game/Build" menu or from the
    /// command line / CI, e.g.:
    ///   Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod Game.Editor.BuildScript.BuildAndroidApk
    /// Add "-development" for a development build.
    /// </summary>
    public static class BuildScript
    {
        const string OutputRoot = "Builds";

        [MenuItem("Game/Build/Android APK (device testing)")]
        public static void BuildAndroidApk() => BuildAndroid(appBundle: false);

        /// <summary>Release bundles are signed with the upload key (see <see cref="AndroidSigning"/>); development ones with the debug key.</summary>
        [MenuItem("Game/Build/Android AAB (Google Play)")]
        public static void BuildAndroidAab()
        {
            if (IsDevelopmentBuild())
            {
                BuildAndroid(appBundle: true);
                return;
            }

            if (!AndroidSigning.TryLoad(out var signing, out string error))
            {
                Fail(error);
                return;
            }

            using (signing.Use()) BuildAndroid(appBundle: true);
        }

        /// <summary>Produces an Xcode project. Building/signing the .ipa itself requires a Mac with Xcode.</summary>
        [MenuItem("Game/Build/iOS Xcode Project")]
        public static void BuildIos()
        {
            MobilePlayerSettings.Apply();
            Build(BuildTarget.iOS, BuildTargetGroup.iOS, Path.Combine(OutputRoot, "iOS"));
        }

        static void BuildAndroid(bool appBundle)
        {
            MobilePlayerSettings.Apply();
            EditorUserBuildSettings.buildAppBundle = appBundle;
            string file = $"{SafeFileName(PlayerSettings.productName)}.{(appBundle ? "aab" : "apk")}";
            Build(BuildTarget.Android, BuildTargetGroup.Android, Path.Combine(OutputRoot, "Android", file));
        }

        static void Build(BuildTarget target, BuildTargetGroup group, string locationPath)
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                Fail("No enabled scenes in Build Settings. Run Game/Recreate Main Scene first.");
                return;
            }

            if (EditorUserBuildSettings.activeBuildTarget != target)
                EditorUserBuildSettings.SwitchActiveBuildTarget(group, target);

            var options = BuildOptions.None;
            if (IsDevelopmentBuild())
                options |= BuildOptions.Development;
            else if (AdMobIds.UsesTestIds(target == BuildTarget.iOS))
                Debug.LogWarning("[Game] This release build still uses Google's test AdMob IDs: it shows test ads and earns " +
                                 "nothing. Set the real IDs in Game.Runtime.Platform.AdMobIds " +
                                 "(see Ideas/Release 0.1/ReleasePlan.md).");

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(locationPath)));

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = locationPath,
                target = target,
                targetGroup = group,
                options = options,
            });

            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Game] {target} build succeeded: {Path.GetFullPath(locationPath)} " +
                          $"({summary.totalSize / (1024f * 1024f):F1} MB, {summary.totalTime.TotalSeconds:F0}s)");
                if (!Application.isBatchMode) EditorUtility.RevealInFinder(locationPath);
            }
            else
            {
                Fail($"{target} build {summary.result} with {summary.totalErrors} error(s).");
            }
        }

        static bool IsDevelopmentBuild() =>
            Environment.GetCommandLineArgs().Contains("-development") || EditorUserBuildSettings.development;

        static void Fail(string message)
        {
            Debug.LogError("[Game] " + message);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }

        static string SafeFileName(string name) =>
            new string(name.Where(c => !Path.GetInvalidFileNameChars().Contains(c) && c != ' ').ToArray());
    }
}
