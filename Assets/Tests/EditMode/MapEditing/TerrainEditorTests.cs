using System;
using NUnit.Framework;

namespace NodeWar.MapEditing.Tests
{
    public sealed class TerrainEditorTests
    {
        private MapDocument document;
        private TerrainEditor editor;

        [SetUp]
        public void SetUp()
        {
            document = new MapDocument(5, 3);
            editor = new TerrainEditor(document);
        }

        [Test]
        public void ToolsStepBetweenOceanAndNineAndCapBothEnds()
        {
            Assert.That(document.HeightAt(0), Is.EqualTo(-1));
            for (int level = 0; level <= 9; level++)
            {
                Click(0);
                Assert.That(document.HeightAt(0), Is.EqualTo(level));
            }
            Click(0);
            Assert.That(document.HeightAt(0), Is.EqualTo(9));
            editor.Tool = TerrainTool.Lower;
            for (int level = 8; level >= -1; level--)
            {
                Click(0);
                Assert.That(document.HeightAt(0), Is.EqualTo(level));
            }
            Click(0);
            Assert.That(document.HeightAt(0), Is.EqualTo(-1));
            editor.Tool = TerrainTool.Lake;
            Click(0);
            Assert.That(document.HeightAt(0), Is.Zero);
            editor.Tool = TerrainTool.Ocean;
            Click(0);
            Assert.That(document.HeightAt(0), Is.EqualTo(-1));
        }

        [Test]
        public void SingleStrokeVisitsTilesOnceAndReportsEachActualChange()
        {
            editor.BeginStroke(0);
            Assert.That(editor.LastChangedTiles, Is.EqualTo(new[] { 0 }));
            editor.DragTo(1);
            Assert.That(editor.LastChangedTiles, Is.EqualTo(new[] { 1 }));
            editor.DragTo(0);
            Assert.That(editor.LastChangedTiles, Is.Empty);
            editor.EndStroke();
            Assert.That(editor.LastChangedTiles, Is.Empty);
            Assert.That(document.Revision, Is.EqualTo(2));
            Assert.That(document.HeightAt(0), Is.Zero);
            editor.Undo();
            Assert.That(editor.LastChangedTiles, Is.EqualTo(new[] { 0, 1 }));
            Assert.That(document.HeightAt(0), Is.EqualTo(-1));
            editor.Redo();
            Assert.That(editor.LastChangedTiles, Is.EqualTo(new[] { 0, 1 }));
            Assert.That(document.Revision, Is.EqualTo(4));
            Click(0);
            Assert.That(document.HeightAt(0), Is.EqualTo(1));
        }

        [TestCase(TerrainTool.Raise, 2)]
        [TestCase(TerrainTool.Lower, 0)]
        public void RectangleTakesResultFromStartOnRelease(TerrainTool tool, int expected)
        {
            Click(6);
            Click(6);
            editor.Tool = tool;
            editor.Brush = BrushMode.Rectangle;
            editor.BeginStroke(6);
            editor.DragTo(0);
            Assert.That(editor.TryGetPreview(out int from, out int to), Is.True);
            Assert.That((from, to), Is.EqualTo((6, 0)));
            Assert.That(editor.LastChangedTiles, Is.Empty);
            Assert.That(document.HeightAt(0), Is.EqualTo(-1));
            editor.EndStroke();
            Assert.That(editor.TryGetPreview(out _, out _), Is.False);
            Assert.That(editor.LastChangedTiles, Is.EqualTo(new[] { 0, 1, 5, 6 }));
            foreach (int tile in editor.LastChangedTiles)
                Assert.That(document.HeightAt(tile), Is.EqualTo(expected));
        }

        [TestCase(Symmetry.MirrorHorizontal, 4)]
        [TestCase(Symmetry.MirrorVertical, 10)]
        public void MirrorCopiesTheResultAndCountsAxisOnlyOnce(Symmetry symmetry, int mirror)
        {
            Click(0);
            Click(0);
            editor.Symmetry = symmetry;
            editor.BeginStroke(0);
            Assert.That(editor.LastChangedTiles, Is.EqualTo(new[] { 0, mirror }));
            Assert.That(document.HeightAt(mirror), Is.EqualTo(2));
            editor.DragTo(mirror);
            Assert.That(editor.LastChangedTiles, Is.Empty);
            int axis = symmetry == Symmetry.MirrorHorizontal ? 2 : 5;
            editor.DragTo(axis);
            Assert.That(editor.LastChangedTiles, Is.EqualTo(new[] { axis }));
            editor.EndStroke();
        }

        [Test]
        public void MirroredRectanglePaintsBothFootprints()
        {
            editor.Symmetry = Symmetry.MirrorHorizontal;
            editor.Brush = BrushMode.Rectangle;
            editor.BeginStroke(0);
            editor.DragTo(6);
            editor.EndStroke();
            Assert.That(editor.LastChangedTiles, Is.EquivalentTo(new[] { 0, 1, 3, 4, 5, 6, 8, 9 }));
        }

        [Test]
        public void UndoDropsOldestAndNewStrokeClearsRedo()
        {
            editor = new TerrainEditor(document, undoLimit: 1);
            Click(0);
            Click(1);
            editor.Undo();
            Assert.That(editor.CanUndo, Is.False);
            Assert.That(editor.CanRedo, Is.True);
            Assert.That(document.HeightAt(0), Is.Zero);
            Click(2);
            Assert.That(editor.CanRedo, Is.False);
        }

        [Test]
        public void CancelRestoresOnlyTheEditedTiles()
        {
            editor.BeginStroke(1);
            editor.DragTo(7);
            editor.CancelStroke();
            Assert.That(editor.LastChangedTiles, Is.EqualTo(new[] { 1, 7 }));
            Assert.That(document.HeightAt(1), Is.EqualTo(-1));
            Assert.That(document.HeightAt(7), Is.EqualTo(-1));
            Assert.That(editor.CanUndo, Is.False);
        }

        [Test]
        public void NoOpStrokeDoesNotCreateUndoEntry()
        {
            editor.Tool = TerrainTool.Ocean;
            Click(0);
            Assert.That(editor.CanUndo, Is.False);
            Assert.That(document.Revision, Is.Zero);
            Assert.Throws<ArgumentOutOfRangeException>(() => editor.BeginStroke(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => editor.DragTo(15));
        }

        [Test]
        public void LevelLabelsCoverEveryLevel()
        {
            string[] expected = { "Ocean", "Lake", "1", "2", "3", "4", "5", "6", "7", "8", "9" };
            for (int index = 0; index < expected.Length; index++)
                Assert.That(LevelLabel.For(index - 1), Is.EqualTo(expected[index]));
        }

        private void Click(int tile)
        {
            editor.BeginStroke(tile);
            editor.EndStroke();
        }
    }
}
