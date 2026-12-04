using System;
using NodeWar.MapEditing;
using NodeWar.Settings;
using NodeWar.View;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace NodeWar.MapBuilder
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class MapBuilderBootstrap : MonoBehaviour
    {
        private PanelSettings desktopPanel;
        private GameObject toolbar;

        private void Awake()
        {
            // The setup menu uses the built-in document as the scene's asset provider.
            var assets = GetComponent<UIDocument>();
            if (assets.panelSettings == null || assets.visualTreeAsset == null)
                throw new InvalidOperationException("Set up the Map Builder scene from the Node War Editor menu.");

            IGameSettingsStore settings = FindSettings();
            Camera cameraView = NewChild("Map Camera").AddComponent<Camera>();
            cameraView.clearFlags = CameraClearFlags.SolidColor;
            cameraView.backgroundColor = new Color(0.27f, 0.36f, 0.56f);
            var gridCamera = cameraView.gameObject.AddComponent<GridCamera>();
            gridCamera.UseSettings(settings);

            Light sun = NewChild("Board Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.15f;
            sun.transform.rotation = Quaternion.Euler(78f, -30f, 0f);

            var document = new MapDocument(30, 30);
            var editor = new TerrainEditor(document);
            var board = NewChild("Grid Board").AddComponent<GridBoardView>();
            board.UseSettings(settings);
            board.Show(document);
            gridCamera.Frame(document.Width, document.Height, 1f);

            desktopPanel = Instantiate(assets.panelSettings);
            desktopPanel.scaleMode = PanelScaleMode.ConstantPixelSize;
            desktopPanel.scale = 1f;
            toolbar = new GameObject("Map Builder UI");
            SceneManager.MoveGameObjectToScene(toolbar, gameObject.scene);
            toolbar.SetActive(false);
            var ui = toolbar.AddComponent<UIDocument>();
            ui.panelSettings = desktopPanel;
            ui.visualTreeAsset = assets.visualTreeAsset;
            toolbar.SetActive(true);

            var screen = new MapBuilderScreen(ui.rootVisualElement, editor, board);
            gridCamera.UsePointerBlocker(screen.BlocksPointer);
            gameObject.AddComponent<MapBuilderInput>().Initialize(editor, board, cameraView, screen);
        }

        private static IGameSettingsStore FindSettings()
        {
            foreach (MonoBehaviour component in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (component is IGameSettingsStore settings)
                    return settings;

            return new DefaultSettingsStore();
        }

        private GameObject NewChild(string label)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            return child;
        }

        private void OnDestroy()
        {
            if (toolbar != null)
            {
                toolbar.SetActive(false);
                Destroy(toolbar);
            }
            if (desktopPanel != null) Destroy(desktopPanel);
        }
    }
}
