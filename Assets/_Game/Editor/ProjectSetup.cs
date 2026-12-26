using System.IO;
using System.Linq;
using Game.Runtime;
using Game.Runtime.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Editor
{
    /// <summary>
    /// Bootstraps the sample on first open: creates Assets/Scenes/Main.unity with a GameController,
    /// registers it in Build Settings and applies mobile player settings. Safe to run repeatedly.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        public const string MainScenePath = "Assets/Scenes/Main.unity";

        static ProjectSetup()
        {
            EditorApplication.delayCall += EnsureSetup;
        }

        [MenuItem("Game/Recreate Main Scene")]
        static void RecreateMainScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            CreateMainScene();
            EnsureSceneInBuildSettings();
        }

        static void EnsureSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            EnsureLitMaterial();

            if (!File.Exists(MainScenePath))
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                CreateMainScene();
                MobilePlayerSettings.Apply();
            }

            EnsureSceneInBuildSettings();

            // Keep the ads plugin's settings filled in for builds started outside BuildScript (it fails without an app ID).
            AdMobSettings.Apply();
        }

        /// <summary>
        /// The single lit material used by all 3D visuals. It lives in a Resources folder so the
        /// Standard shader (and only the variants this material needs) ships in mobile builds.
        /// </summary>
        static void EnsureLitMaterial()
        {
            string path = $"Assets/_Game/Resources/{RenderAssets.LitMaterialResourcePath}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;

            var shader = Shader.Find("Standard");
            if (shader == null)
            {
                Debug.LogError("[Game] Standard shader not found; is the project using the Built-in render pipeline?");
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var material = new Material(shader) { name = "GameLit", enableInstancing = true };
            material.SetFloat("_Glossiness", 0.8f);
            material.SetFloat("_Metallic", 0f);
            AssetDatabase.CreateAsset(material, path);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Game] Created {path}.");
        }

        static void CreateMainScene()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(MainScenePath));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            new GameObject("Game").AddComponent<GameController>();
            EditorSceneManager.SaveScene(scene, MainScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"[Game] Created {MainScenePath}. Press Play to try the sample.");
        }

        static void EnsureSceneInBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == MainScenePath)) return;

            scenes.Insert(0, new EditorBuildSettingsScene(MainScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
