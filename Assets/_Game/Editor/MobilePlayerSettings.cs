using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Single source of truth for Android + iOS player settings, applied from code so both
    /// platforms stay in sync and CI builds are reproducible. Change the constants to your own.
    /// </summary>
    public static class MobilePlayerSettings
    {
        public const string CompanyName = "VladSupr";
        public const string ProductName = "VS Tap";
        public const string BundleId = "com.vladsupr.vstapgame";
        public const string Version = "0.2.0";
        public const int BuildNumber = 2;

        const int AndroidMinApiLevel = 26;      // Android 8.0
        const string IosMinVersion = "15.0";

        [MenuItem("Game/Apply Mobile Player Settings")]
        public static void Apply()
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = Version;
            // Always portrait: no auto-rotation (not even upside down), no resizable window, full screen on iPad
            // (iPad multitasking would otherwise force every orientation). GameController also locks it at runtime.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.Android.resizeableActivity = false;
            PlayerSettings.iOS.requiresFullScreen = true;

            // Shared: same id, same scripting backend (IL2CPP is required on iOS and for Google Play 64-bit).
            foreach (var target in new[] { NamedBuildTarget.Android, NamedBuildTarget.iOS })
            {
                PlayerSettings.SetApplicationIdentifier(target, BundleId);
                PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.IL2CPP);
            }

            // Android
            PlayerSettings.Android.bundleVersionCode = BuildNumber;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)AndroidMinApiLevel;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            // iOS
            PlayerSettings.iOS.buildNumber = BuildNumber.ToString();
            PlayerSettings.iOS.targetOSVersionString = IosMinVersion;

            AppIcons.Apply();
            AdMobSettings.Apply(); // AdMob app IDs and the iOS tracking text, from AdMobIds

            AssetDatabase.SaveAssets();
            Debug.Log($"[Game] Applied mobile player settings ({BundleId} {Version} #{BuildNumber}).");
        }
    }
}
