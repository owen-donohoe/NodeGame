using System;
using NodeWar.MapEditing;
using NodeWar.View;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NodeWar.MapBuilder
{
    internal sealed class MapBuilderInput : MonoBehaviour
    {
        private TerrainEditor editor;
        private GridBoardView board;
        private Camera cameraView;
        private MapBuilderScreen screen;
        private bool stroke;
        private int lastTile;

        public void Initialize(TerrainEditor editor, GridBoardView board, Camera cameraView, MapBuilderScreen screen)
        {
            this.editor = editor ?? throw new ArgumentNullException(nameof(editor));
            this.board = board != null ? board : throw new ArgumentNullException(nameof(board));
            this.cameraView = cameraView != null ? cameraView : throw new ArgumentNullException(nameof(cameraView));
            this.screen = screen ?? throw new ArgumentNullException(nameof(screen));
        }

        private void Update()
        {
            screen.UpdateLayout();
            if (!Application.isFocused) return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                CancelStroke();
                return;
            }

            if (keyboard != null) ReadHotkeys(keyboard);

            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                CancelStroke();
                board.SetHover(-1);
                return;
            }

            Vector2 pointer = mouse.position.ReadValue();
            int tile = -1;
            if (!screen.BlocksPointer(pointer))
                board.TryPickTile(cameraView.ScreenPointToRay(pointer), out tile);

            board.SetHover(tile);
            if (mouse.leftButton.wasPressedThisFrame && tile >= 0)
            {
                editor.BeginStroke(tile);
                lastTile = tile;
                stroke = true;
                screen.PresentEdit();
            }

            if (!stroke) return;
            if (tile >= 0 && tile != lastTile)
            {
                editor.DragTo(tile);
                lastTile = tile;
                screen.PresentEdit();
            }

            if (mouse.leftButton.wasReleasedThisFrame || !mouse.leftButton.isPressed)
            {
                editor.EndStroke();
                stroke = false;
                screen.PresentEdit();
            }
        }

        private void ReadHotkeys(Keyboard keyboard)
        {
            bool control = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
            bool shift = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            if (control)
            {
                if (keyboard.yKey.wasPressedThisFrame) screen.EditHistory(forward: true);
                else if (keyboard.zKey.wasPressedThisFrame) screen.EditHistory(forward: shift);
                return;
            }

            if (keyboard.digit1Key.wasPressedThisFrame) screen.SetTool(TerrainTool.Raise);
            if (keyboard.digit2Key.wasPressedThisFrame) screen.SetTool(TerrainTool.Lower);
            if (keyboard.digit3Key.wasPressedThisFrame) screen.SetTool(TerrainTool.Lake);
            if (keyboard.digit4Key.wasPressedThisFrame) screen.SetTool(TerrainTool.Ocean);
            if (keyboard.bKey.wasPressedThisFrame) screen.ToggleBrush();
            if (keyboard.mKey.wasPressedThisFrame) screen.CycleSymmetry();
            if (keyboard.gKey.wasPressedThisFrame) screen.ToggleGrid();
            if (keyboard.hKey.wasPressedThisFrame) screen.ToggleHeights();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused || board == null) return;
            CancelStroke();
            board.SetHover(-1);
        }

        private void CancelStroke()
        {
            if (!stroke) return;
            editor.CancelStroke();
            stroke = false;
            screen.PresentEdit();
        }
    }
}
