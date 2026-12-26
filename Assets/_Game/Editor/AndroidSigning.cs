using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;

namespace Game.Editor
{
    /// <summary>
    /// The Google Play upload key, read from android-signing.properties in the project root. That file holds passwords and
    /// is ignored by git; create-keystore.ps1 writes it. Nothing from it is left in ProjectSettings after a build.
    /// </summary>
    sealed class AndroidSigning
    {
        const string FileName = "android-signing.properties";

        string _storeFile, _storePassword, _keyAlias, _keyPassword;

        public static bool TryLoad(out AndroidSigning signing, out string error)
        {
            signing = null;
            if (!File.Exists(FileName)) // the working directory is always the project root
            {
                error = $"{FileName} not found, so a release bundle can't be signed. Run ./create-keystore.ps1 once " +
                        "(see Ideas/Release 0.1/ReleasePlan.md), or make a development build.";
                return false;
            }

            var values = new Dictionary<string, string>();
            foreach (string line in File.ReadAllLines(FileName))
            {
                int separator = line.IndexOf('=');
                if (separator > 0 && !line.StartsWith("#")) values[line.Substring(0, separator).Trim()] = line.Substring(separator + 1);
            }

            foreach (string key in new[] { "storeFile", "storePassword", "keyAlias", "keyPassword" })
            {
                if (values.TryGetValue(key, out string value) && value.Length > 0) continue;
                error = $"{FileName} has no value for {key}.";
                return false;
            }

            if (!File.Exists(values["storeFile"]))
            {
                error = $"The keystore named in {FileName} does not exist: {values["storeFile"]}";
                return false;
            }

            error = null;
            signing = new AndroidSigning
            {
                _storeFile = values["storeFile"],
                _storePassword = values["storePassword"],
                _keyAlias = values["keyAlias"],
                _keyPassword = values["keyPassword"],
            };
            return true;
        }

        /// <summary>Signs builds with this key until the result is disposed.</summary>
        public IDisposable Use()
        {
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = _storeFile;
            PlayerSettings.Android.keystorePass = _storePassword;
            PlayerSettings.Android.keyaliasName = _keyAlias;
            PlayerSettings.Android.keyaliasPass = _keyPassword;
            return new Scope();
        }

        sealed class Scope : IDisposable
        {
            public void Dispose()
            {
                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.Android.keystoreName = string.Empty;
                PlayerSettings.Android.keystorePass = string.Empty;
                PlayerSettings.Android.keyaliasName = string.Empty;
                PlayerSettings.Android.keyaliasPass = string.Empty;
                AssetDatabase.SaveAssets();
            }
        }
    }
}
