using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Assigns the app icon to every Android and iOS slot. The PNGs are drawn by Store/icon/render.mjs; they live in an
    /// Editor folder, so only the sizes the platforms need are shipped.
    /// </summary>
    static class AppIcons
    {
        const string Folder = "Assets/_Game/Editor/AppIcon/";

        public static void Apply()
        {
            var full = Load("icon-full.png");
            // Android adaptive icons: background, foreground and, in the slots for themed icons, a one-colour version.
            var layers = new[] { Load("icon-background.png"), Load("icon-foreground.png"), Load("icon-monochrome.png") };

            foreach (var target in new[] { NamedBuildTarget.Android, NamedBuildTarget.iOS })
            {
                foreach (var kind in PlayerSettings.GetSupportedIconKinds(target))
                {
                    var icons = PlayerSettings.GetPlatformIcons(target, kind);
                    foreach (var icon in icons)
                    {
                        if (icon.minLayerCount > 1) icon.SetTextures(layers.Take(icon.minLayerCount).ToArray());
                        else icon.SetTextures(full);
                    }
                    PlayerSettings.SetPlatformIcons(target, kind, icons);
                }
            }
        }

        static Texture2D Load(string file)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + file);
            if (texture == null) throw new BuildFailedException($"App icon {Folder + file} is missing. Run Store/icon/render.mjs.");
            return texture;
        }

        /// <summary>Icons are scaled down from the source, so keep it at full size and uncompressed.</summary>
        sealed class Import : AssetPostprocessor
        {
            void OnPreprocessTexture()
            {
                if (!assetPath.StartsWith(Folder)) return;

                var importer = (TextureImporter)assetImporter;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 1024;
            }
        }
    }
}
