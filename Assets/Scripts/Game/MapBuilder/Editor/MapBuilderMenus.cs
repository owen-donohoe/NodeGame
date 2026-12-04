using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace NodeWar.MapBuilder.Editor
{
    internal static class MapBuilderMenus
    {
        private const string SetupMenu = "Tools/Node War/Set Up Map Builder Scene";
        private const string OpenMenu = "Tools/Node War/Map Builder";
        private const string ScenePath = "Assets/Scenes/MapBuilder.unity";
        private const string PanelPath = "Assets/UI/LobbyPanelSettings.asset";
        private const string LayoutPath = "Assets/UI/MapBuilder/MapBuilder.uxml";

        [MenuItem(SetupMenu)]
        private static void SetUp()
        {
            if (File.Exists(ScenePath))
            {
                Debug.Log($"The Map Builder scene already exists at {ScenePath}.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // A Single-mode NewScene unloads unreferenced assets, so load them afterwards.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PanelSettings panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            VisualTreeAsset layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(LayoutPath);
            if (panel == null || layout == null)
            {
                Debug.LogError($"Map Builder requires the imported assets {PanelPath} and {LayoutPath}.");
                return;
            }
            var root = new GameObject("Map Builder Bootstrap");
            root.SetActive(false);
            var bootstrap = new SerializedObject(root.AddComponent<MapBuilderBootstrap>());
            bootstrap.FindProperty("panelSettings").objectReferenceValue = panel;
            bootstrap.FindProperty("layout").objectReferenceValue = layout;
            bootstrap.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(true);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                Debug.LogError($"Unity could not save the Map Builder scene at {ScenePath}.");
                return;
            }

            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            int index = System.Array.FindIndex(scenes, entry => entry.path == ScenePath);
            if (index < 0)
            {
                index = scenes.Length;
                System.Array.Resize(ref scenes, index + 1);
            }
            scenes[index] = new EditorBuildSettingsScene(ScenePath, true);
            EditorBuildSettings.scenes = scenes;
            Selection.activeGameObject = root;
            Debug.Log($"Created {ScenePath} and enabled it in Build Settings.");
        }

        [MenuItem(OpenMenu)]
        private static void Open()
        {
            if (!File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog("Map Builder scene missing", $"Run {SetupMenu} first.", "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }

        [MenuItem(SetupMenu, true)]
        [MenuItem(OpenMenu, true)]
        private static bool CanUseMenus() => !EditorApplication.isPlayingOrWillChangePlaymode;
    }
}
