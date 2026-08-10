using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace WebUIBridge.POC.Editor
{
    /// <summary>
    /// Unity Editor Tool for WebUI Bridge.
    /// Sets up and configures the interactive WebUI Bridge Demo Scene automatically.
    /// </summary>
    public static class WebUIBridgeDemoSetup
    {
        private const string ScenePath = "Assets/Scenes/WebUIBridgeDemoScene.unity";

        [MenuItem("WebUI Bridge/Setup Demo Scene", false, 1)]
        public static void SetupDemoScene()
        {
            // 1. Ensure Assets/Scenes directory exists
            if (!Directory.Exists("Assets/Scenes"))
            {
                Directory.CreateDirectory("Assets/Scenes");
                AssetDatabase.Refresh();
            }

            // 2. Create or Open Scene
            Scene scene;
            if (File.Exists(ScenePath))
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            }

            // 3. Find and clean existing Demo Manager GameObject
            GameObject demoGO = GameObject.Find("WebUIBridge_Phase0Demo");
            if (demoGO != null)
            {
                Object.DestroyImmediate(demoGO);
            }
            demoGO = new GameObject("WebUIBridge_Phase0Demo");

            // 4. Attach UIDocument and assign PanelSettings asset
            var uiDoc = demoGO.AddComponent<UIDocument>();
            
            // Create PanelSettings asset if needed
            string panelSettingsPath = "Assets/Scenes/WebUIBridgePanelSettings.asset";
            string themePath = "Assets/Scenes/WebUIBridgeTheme.tss";
            ThemeStyleSheet themeTss = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(themePath);

            PanelSettings settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(panelSettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<PanelSettings>();
                if (themeTss != null)
                {
                    settings.themeStyleSheet = themeTss;
                }
                AssetDatabase.CreateAsset(settings, panelSettingsPath);
                AssetDatabase.SaveAssets();
            }
            else if (themeTss != null && settings.themeStyleSheet == null)
            {
                settings.themeStyleSheet = themeTss;
                EditorUtility.SetDirty(settings);
            }
            uiDoc.panelSettings = settings;

            // 5. Attach WebUIBridgePhase0DemoRunner
            var runner = demoGO.AddComponent<WebUIBridgePhase0DemoRunner>();

            // 6. Save Scene
            EditorSceneManager.SaveScene(scene, ScenePath);

            // 6. Ensure scene is added to Build Settings
            AddSceneToBuildSettings(ScenePath);

            Selection.activeGameObject = demoGO;
            EditorUtility.DisplayDialog(
                "WebUI Bridge Demo Setup",
                "Successfully set up WebUIBridgeDemoScene!\n\nLocation: Assets/Scenes/WebUIBridgeDemoScene.unity\n\nPress Play in Unity to interact with the Phase 0 Technical Proof Demo.",
                "OK"
            );

            Debug.Log($"[WebUI Bridge] Demo Scene successfully created and saved at '{ScenePath}'.");
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            var scenes = EditorBuildSettings.scenes;
            foreach (var s in scenes)
            {
                if (s.path == scenePath) return;
            }

            var newScenes = new EditorBuildSettingsScene[scenes.Length + 1];
            System.Array.Copy(scenes, newScenes, scenes.Length);
            newScenes[scenes.Length] = new EditorBuildSettingsScene(scenePath, true);
            EditorBuildSettings.scenes = newScenes;
        }
    }
}
