using System;
using System.Collections.Generic;
using NodeWar.Grid;

namespace NodeWar.MapEditing
{
    public enum TerrainTool { Raise, Lower, Lake, Ocean }
    public enum BrushMode { Single, Rectangle }
    public enum Symmetry { None, MirrorHorizontal, MirrorVertical }

    public sealed class TerrainEditor
    {
        private readonly struct Change
        {
            public Change(int tile, int before, int after)
            {
                Tile = tile;
                Before = before;
                After = after;
            }

            public readonly int Tile;
            public readonly int Before;
            public readonly int After;
        }

        private readonly MapDocument document;
        private readonly int undoLimit;
        private readonly LinkedList<List<Change>> undo = new LinkedList<List<Change>>();
        private readonly Stack<List<Change>> redo = new Stack<List<Change>>();
        private readonly List<int> lastChanged = new List<int>();
        private readonly bool[] visited;
        private List<Change> stroke;
        private TerrainTool strokeTool;
        private BrushMode strokeBrush;
        private Symmetry strokeSymmetry;
        private int start;
        private int current;

        public TerrainEditor(MapDocument document, int undoLimit = 200)
        {
            this.document = document ?? throw new ArgumentNullException(nameof(document));
            if (undoLimit < 0) throw new ArgumentOutOfRangeException(nameof(undoLimit));
            this.undoLimit = undoLimit;
            visited = new bool[document.Width * document.Height];
            LastChangedTiles = lastChanged.AsReadOnly();
        }

        public TerrainTool Tool { get; set; }
        public BrushMode Brush { get; set; }
        public Symmetry Symmetry { get; set; }
        public bool CanUndo => stroke == null && undo.Count != 0;
        public bool CanRedo => stroke == null && redo.Count != 0;
        public IReadOnlyList<int> LastChangedTiles { get; }

        public void BeginStroke(int tile)
        {
            int level = document.HeightAt(tile);
            if (stroke != null) throw new InvalidOperationException("A stroke is already active.");
            lastChanged.Clear();
            Array.Clear(visited, 0, visited.Length);
            stroke = new List<Change>();
            strokeTool = Tool;
            strokeBrush = Brush;
            strokeSymmetry = Symmetry;
            start = current = tile;

            if (strokeBrush == BrushMode.Single)
                PaintPair(tile, ToolResult(level));
            AdvanceRevision();
        }

        public void DragTo(int tile)
        {
            int level = document.HeightAt(tile);
            lastChanged.Clear();
            if (stroke == null) return;

            current = tile;
            if (strokeBrush == BrushMode.Single && !visited[tile])
                PaintPair(tile, ToolResult(level));
            AdvanceRevision();
        }

        public void EndStroke()
        {
            lastChanged.Clear();
            if (stroke == null) return;
            if (strokeBrush == BrushMode.Rectangle)
                PaintRectangle();

            redo.Clear();
            if (stroke.Count > 0 && undoLimit > 0)
            {
                if (undo.Count == undoLimit) undo.RemoveFirst();
                undo.AddLast(stroke);
            }
            stroke = null;
            AdvanceRevision();
        }

        public void CancelStroke()
        {
            lastChanged.Clear();
            if (stroke == null) return;

            Replay(stroke, forward: false);
            stroke = null;
        }

        public bool TryGetPreview(out int fromTile, out int toTile)
        {
            bool visible = stroke != null && strokeBrush == BrushMode.Rectangle;
            fromTile = visible ? start : -1;
            toTile = visible ? current : -1;
            return visible;
        }

        public void Undo()
        {
            lastChanged.Clear();
            if (!CanUndo) return;

            List<Change> entry = undo.Last.Value;
            undo.RemoveLast();
            Replay(entry, forward: false);
            redo.Push(entry);
        }

        public void Redo()
        {
            lastChanged.Clear();
            if (!CanRedo) return;

            List<Change> entry = redo.Pop();
            Replay(entry, forward: true);
            undo.AddLast(entry);
        }

        private void PaintRectangle()
        {
            int width = document.Width;
            int minX = Math.Min(start % width, current % width);
            int maxX = Math.Max(start % width, current % width);
            int minZ = Math.Min(start / width, current / width);
            int maxZ = Math.Max(start / width, current / width);
            int level = ToolResult(document.HeightAt(start));
            for (int z = minZ; z <= maxZ; z++)
                for (int x = minX; x <= maxX; x++)
                    PaintPair(z * width + x, level);
        }

        private int ToolResult(int level) => strokeTool switch
        {
            TerrainTool.Raise => Math.Min(level + 1, TerrainLevel.MaxLand),
            TerrainTool.Lower => Math.Max(level - 1, TerrainLevel.Ocean),
            TerrainTool.Lake => TerrainLevel.Lake,
            TerrainTool.Ocean => TerrainLevel.Ocean,
            _ => throw new InvalidOperationException("Unknown terrain tool.")
        };

        private void PaintPair(int tile, int level)
        {
            int width = document.Width;
            int mirror = strokeSymmetry switch
            {
                Symmetry.None => tile,
                Symmetry.MirrorHorizontal => tile / width * width + width - 1 - tile % width,
                Symmetry.MirrorVertical => (document.Height - 1 - tile / width) * width + tile % width,
                _ => throw new InvalidOperationException("Unknown terrain symmetry.")
            };

            Paint(tile, level);
            Paint(mirror, level);
        }

        private void Paint(int tile, int level)
        {
            if (visited[tile]) return;
            visited[tile] = true;
            int before = document.HeightAt(tile);
            if (level == before) return;

            stroke.Add(new Change(tile, before, level));
            SetHeight(tile, level);
        }

        private void Replay(List<Change> changes, bool forward)
        {
            foreach (Change change in changes)
                SetHeight(change.Tile, forward ? change.After : change.Before);
            AdvanceRevision();
        }

        private void SetHeight(int tile, int level)
        {
            document.SetHeight(tile, level);
            lastChanged.Add(tile);
        }

        private void AdvanceRevision()
        {
            if (lastChanged.Count > 0) document.AdvanceRevision();
        }
    }
}
