using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Taken.Editor
{
    // Runs once when the project is first opened: Android player settings, input handling,
    // a URP pipeline asset, always-included shaders and a Main scene in Build Settings.
    // Re-run any time from the menu: Taken > Apply Project Setup.
    [InitializeOnLoad]
    static class TakenSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string SettingsDir = "Assets/Settings";
        const string UrpAssetPath = SettingsDir + "/TakenURP.asset";

        static readonly string[] RuntimeShaders =
        {
            "Universal Render Pipeline/Lit",
            "Universal Render Pipeline/Unlit",
            "Standard",
            "Unlit/Color",
            "Sprites/Default"
        };

        static TakenSetup()
        {
            string key = "Taken.setup.v2." + Application.dataPath;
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

            // Landscape only, either way up.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.gr4ntcell.taken");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;

            bool restart = EnableBothInputHandlers();
            TrySetupUrp();
            AddAlwaysIncludedShaders();
            EnsureScene();

            if (restart && !Application.isBatchMode)
            {
                if (EditorUtility.DisplayDialog("Taken",
                        "Input handling was switched to \"Both\" so touch, keyboard and gamepad all work. Unity needs to restart once to apply it.",
                        "Restart now", "Later"))
                    EditorApplication.OpenProject(Directory.GetCurrentDirectory());
            }
        }

        // The Input System package is used for pads and touch; the old Input class is the fallback. Value 2 = both.
        static bool EnableBothInputHandlers()
        {
            var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (asset == null || asset.Length == 0) return false;
            var so = new SerializedObject(asset[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null || prop.intValue == 2) return false;
            prop.intValue = 2;
            so.ApplyModifiedProperties();
            return true;
        }

        // Creates a URP pipeline asset through reflection so this script still compiles if the package is absent.
        // If anything about the URP API differs from what is expected, it logs the manual steps instead of failing.
        // It also repairs an asset created earlier with no renderer ("Default Renderer is missing").
        static void TrySetupUrp()
        {
            try
            {
                var existing = GraphicsSettings.defaultRenderPipeline;
                if (existing != null && HasRenderer(existing)) return;

                var assetType = Type.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset, Unity.RenderPipelines.Universal.Runtime");
                if (assetType == null)
                {
                    Debug.Log("[Taken] URP package is not installed yet. Run Taken > Apply Project Setup again once Package Manager has finished.");
                    return;
                }

                Directory.CreateDirectory(SettingsDir);

                ScriptableObject rendererData = null;
                try
                {
                    var createRenderer = assetType.GetMethod("CreateRendererAsset", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                    if (createRenderer != null)
                    {
                        var ps = createRenderer.GetParameters();
                        var args = new object[ps.Length];
                        args[0] = SettingsDir + "/TakenURP_Renderer.asset";
                        for (int i = 1; i < ps.Length; i++)
                            args[i] = ps[i].HasDefaultValue ? ps[i].DefaultValue : (ps[i].ParameterType.IsEnum ? Enum.ToObject(ps[i].ParameterType, 1) : null);
                        // Parameter 2 is the renderer type enum: 1 = Universal Renderer.
                        if (ps.Length > 1 && ps[1].ParameterType.IsEnum) args[1] = Enum.ToObject(ps[1].ParameterType, 1);
                        if (ps.Length > 2 && ps[2].ParameterType == typeof(bool)) args[2] = false; // path is not relative
                        rendererData = createRenderer.Invoke(null, args) as ScriptableObject;
                    }
                }
                catch (Exception e) { Debug.Log("[Taken] CreateRendererAsset failed (" + e.Message + "), creating the renderer directly."); }

                // Fallback: make the Universal Renderer data asset ourselves.
                if (rendererData == null)
                {
                    var rendererType = Type.GetType("UnityEngine.Rendering.Universal.UniversalRendererData, Unity.RenderPipelines.Universal.Runtime");
                    if (rendererType == null) throw new InvalidOperationException("UniversalRendererData type not found");
                    rendererData = ScriptableObject.CreateInstance(rendererType);
                    AssetDatabase.CreateAsset(rendererData, AssetDatabase.GenerateUniqueAssetPath(SettingsDir + "/TakenURP_Renderer.asset"));
                    AssetDatabase.SaveAssets();
                }

                RenderPipelineAsset pipeline = existing;
                if (pipeline != null)
                {
                    // Repair: put the renderer into the existing asset's renderer list and make it the default.
                    var so = new SerializedObject(pipeline);
                    var list = so.FindProperty("m_RendererDataList");
                    if (list == null) throw new InvalidOperationException("m_RendererDataList not found on the pipeline asset");
                    list.arraySize = 1;
                    list.GetArrayElementAtIndex(0).objectReferenceValue = rendererData;
                    var idx = so.FindProperty("m_DefaultRendererIndex");
                    if (idx != null) idx.intValue = 0;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(pipeline);
                    AssetDatabase.SaveAssets();
                    Debug.Log("[Taken] Repaired the renderer on " + AssetDatabase.GetAssetPath(pipeline));
                    return;
                }

                var create = assetType.GetMethod("Create", BindingFlags.Public | BindingFlags.Static);
                pipeline = create?.Invoke(null, new object[] { rendererData, null }) as RenderPipelineAsset
                           ?? create?.Invoke(null, new object[] { rendererData }) as RenderPipelineAsset;
                if (pipeline == null) throw new InvalidOperationException("UniversalRenderPipelineAsset.Create returned nothing");

                AssetDatabase.CreateAsset(pipeline, UrpAssetPath);
                AssetDatabase.SaveAssets();

                GraphicsSettings.defaultRenderPipeline = pipeline;
                for (int i = 0; i < QualitySettings.names.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    QualitySettings.renderPipeline = pipeline;
                }
                Debug.Log("[Taken] Created and assigned " + UrpAssetPath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Taken] Could not create the URP asset automatically (" + e.Message + "). The game still runs on the Built-in pipeline. " +
                                 "To use URP: Project window > Create > Rendering > URP Asset (with Universal Renderer), then assign it in " +
                                 "Project Settings > Graphics and every Quality level.");
            }
        }

        static bool HasRenderer(RenderPipelineAsset pipeline)
        {
            var list = new SerializedObject(pipeline).FindProperty("m_RendererDataList");
            return list != null && list.arraySize > 0 && list.GetArrayElementAtIndex(0).objectReferenceValue != null;
        }

        // Materials and sprites are created at runtime with Shader.Find, so the shaders must be forced into the build.
        static void AddAlwaysIncludedShaders()
        {
            var graphics = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("ProjectSettings/GraphicsSettings.asset");
            if (graphics == null) return;
            var so = new SerializedObject(graphics);
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            if (list == null) return;

            foreach (string name in RuntimeShaders)
            {
                var shader = Shader.Find(name);
                if (shader == null) continue;
                bool present = false;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) { present = true; break; }
                if (present) continue;
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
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
