using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Taken.Editor
{
    // Runs once when the project is first opened: Android player settings and a Main scene in Build Settings.
    [InitializeOnLoad]
    static class TakenSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        static TakenSetup()
        {
            string key = "Taken.setup.v1." + Application.dataPath;
            if (EditorPrefs.GetBool(key, false)) return;
            EditorApplication.delayCall += () =>
            {
                Apply();
                EditorPrefs.SetBool(key, true);
            };
        }

        [MenuItem("Taken/Apply Project Setup")]
        static void Apply()
        {
            PlayerSettings.companyName = "Gr4nt-cell";
            PlayerSettings.productName = "Taken";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.gr4ntcell.taken");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;

            EnsureScene();
        }

        static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                var active = SceneManager.GetActiveScene();
                // Never replace a scene the developer is working in.
                if (!string.IsNullOrEmpty(active.path) || active.isDirty) return;

                Directory.CreateDirectory("Assets/Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }
    }
}
