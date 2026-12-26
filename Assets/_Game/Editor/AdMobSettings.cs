using System;
using System.Reflection;
using Game.Runtime.Platform;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Writes the AdMob app IDs and the iOS tracking text from <see cref="AdMobIds"/> into the Google Mobile Ads plugin's
    /// settings asset (Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset), so they have one source of truth.
    /// The plugin's settings class is internal: it is loaded by reflection and its serialized fields are set through
    /// <see cref="SerializedObject"/>. If that fails (a later plugin version), the log says how to set them by hand.
    /// </summary>
    public static class AdMobSettings
    {
        const string SettingsType = "GoogleMobileAds.Editor.GoogleMobileAdsSettings, GoogleMobileAds.Editor";

        public static void Apply()
        {
            try
            {
                var type = Type.GetType(SettingsType);
                var load = type?.GetMethod("LoadInstance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (!(load?.Invoke(null, null) is ScriptableObject settings))
                {
                    Warn("the plugin's settings class was not found");
                    return;
                }

                var serialized = new SerializedObject(settings);
                bool changed = Set(serialized, "adMobAndroidAppId", AdMobIds.AndroidAppId)
                    | Set(serialized, "adMobIOSAppId", AdMobIds.IosAppId)
                    | Set(serialized, "userTrackingUsageDescription", AdMobIds.TrackingUsageDescription);
                if (!changed) return;

                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
                Debug.Log("[Game] Wrote the AdMob app IDs and the tracking text into the Google Mobile Ads settings.");
            }
            catch (Exception e)
            {
                Warn(e.Message);
            }
        }

        static bool Set(SerializedObject serialized, string field, string value)
        {
            var property = serialized.FindProperty(field);
            if (property == null) throw new InvalidOperationException("the plugin's settings have no field " + field);
            if (property.stringValue == value) return false;
            property.stringValue = value;
            return true;
        }

        static void Warn(string reason) =>
            Debug.LogWarning("[Game] Could not update the Google Mobile Ads settings (" + reason + "). Set them by hand in " +
                             "Assets > Google Mobile Ads > Settings: the Android and iOS app IDs and the user tracking " +
                             "usage description from Game.Runtime.Platform.AdMobIds.");
    }
}
