using System;
using NodeWar.Lobby;
using NodeWar.MapEditing;
using NodeWar.View;
using UnityEngine;
using UnityEngine.UIElements;

namespace NodeWar.MapBuilder
{
    internal sealed class MapBuilderScreen
    {
        private const string SelectedClass = "builder-selected";
        private const string PanelClass = "builder-panel";

        private readonly VisualElement root;
        private readonly SafeAreaBinder safeArea;
        private readonly TerrainEditor editor;
        private readonly GridBoardView board;
        private readonly Label hint;
        private readonly Button[] tools, brushes, symmetries;
        private readonly Button undo, redo, grid, heights;
        private bool gridVisible = true;
        private bool heightsVisible;

        public MapBuilderScreen(VisualElement root, TerrainEditor editor, GridBoardView board)
        {
            this.root = root ?? throw new ArgumentNullException(nameof(root));
            this.editor = editor ?? throw new ArgumentNullException(nameof(editor));
            this.board = board ?? throw new ArgumentNullException(nameof(board));
            VisualElement layout = Require<VisualElement>("builder-layout");
            safeArea = new SafeAreaBinder(layout);
            hint = Require<Label>("hotkey-hint");

            Button back = Bind("back", null, Back);
#if !UNITY_EDITOR
            back.style.display = DisplayStyle.None;
#endif
            undo = Bind("undo", "Undo (Ctrl+Z)", () => EditHistory(forward: false));
            redo = Bind("redo", "Redo (Ctrl+Y or Ctrl+Shift+Z)", () => EditHistory(forward: true));
            tools = new[]
            {
                Bind("raise", "Raise (1)", () => SetTool(TerrainTool.Raise)),
                Bind("lower", "Lower (2)", () => SetTool(TerrainTool.Lower)),
                Bind("lake", "Lake (3)", () => SetTool(TerrainTool.Lake)),
                Bind("ocean", "Ocean (4)", () => SetTool(TerrainTool.Ocean))
            };
            brushes = new[]
            {
                Bind("single", "Single brush (B)", () => SetBrush(BrushMode.Single)),
                Bind("rectangle", "Rectangle brush (B)", () => SetBrush(BrushMode.Rectangle))
            };
            symmetries = new[]
            {
                Bind("symmetry-none", "No symmetry (M)", () => SetSymmetry(Symmetry.None)),
                Bind("mirror-h", "Mirror horizontal (M)", () => SetSymmetry(Symmetry.MirrorHorizontal)),
                Bind("mirror-v", "Mirror vertical (M)", () => SetSymmetry(Symmetry.MirrorVertical))
            };

            grid = Bind("grid-lines", "Toggle grid lines (G)", ToggleGrid);
            heights = Bind("heights", "Toggle heights (H)", ToggleHeights);
            board.SetGridLines(gridVisible);
            grid.EnableInClassList(SelectedClass, gridVisible);
            SetTool(editor.Tool);
            SetBrush(editor.Brush);
            SetSymmetry(editor.Symmetry);
            PresentEdit();
        }

        public void UpdateLayout() => safeArea.Update();

        public bool BlocksPointer(Vector2 pointer)
        {
            IPanel panel = root.panel;
            if (panel == null) return false;

            Vector2 panelPoint = RuntimePanelUtils.ScreenToPanel(panel,
                new Vector2(pointer.x, Screen.height - pointer.y));
            for (VisualElement element = panel.Pick(panelPoint); element != null; element = element.parent)
                if (element.ClassListContains(PanelClass))
                    return true;

            return false;
        }

        public void SetTool(TerrainTool tool)
        {
            editor.Tool = tool;
            Select(tools, (int)tool);
        }

        public void ToggleBrush() =>
            SetBrush(editor.Brush == BrushMode.Single ? BrushMode.Rectangle : BrushMode.Single);

        public void CycleSymmetry() => SetSymmetry((Symmetry)(((int)editor.Symmetry + 1) % symmetries.Length));

        public void ToggleGrid()
        {
            gridVisible = !gridVisible;
            board.SetGridLines(gridVisible);
            grid.EnableInClassList(SelectedClass, gridVisible);
        }

        public void ToggleHeights()
        {
            heightsVisible = !heightsVisible;
            board.SetHeightLabels(heightsVisible);
            heights.EnableInClassList(SelectedClass, heightsVisible);
        }

        public void EditHistory(bool forward)
        {
            if (forward) editor.Redo();
            else editor.Undo();

            PresentEdit();
        }

        public void PresentEdit()
        {
            board.TilesChanged(editor.LastChangedTiles);
            editor.TryGetPreview(out int from, out int to);
            board.SetRectanglePreview(from, to);
            undo.SetEnabled(editor.CanUndo);
            redo.SetEnabled(editor.CanRedo);
        }

        private void SetBrush(BrushMode brush)
        {
            editor.Brush = brush;
            Select(brushes, (int)brush);
        }

        private void SetSymmetry(Symmetry symmetry)
        {
            editor.Symmetry = symmetry;
            Select(symmetries, (int)symmetry);
        }

        private static void Select(Button[] group, int selection)
        {
            for (int index = 0; index < group.Length; index++)
                group[index].EnableInClassList(SelectedClass, index == selection);
        }

        private Button Bind(string name, string hotkey, Action pressed)
        {
            Button button = Require<Button>(name);
            button.clicked += pressed;
            if (hotkey != null)
            {
                button.tooltip = hotkey;
                button.RegisterCallback<PointerEnterEvent>(_ =>
                {
                    hint.text = hotkey;
                    hint.style.display = DisplayStyle.Flex;
                });
                button.RegisterCallback<PointerLeaveEvent>(_ => hint.style.display = DisplayStyle.None);
            }
            return button;
        }

        private T Require<T>(string name) where T : VisualElement =>
            root.Q<T>(name) ?? throw new InvalidOperationException($"Map Builder layout is missing {name}.");

        private static void Back()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
