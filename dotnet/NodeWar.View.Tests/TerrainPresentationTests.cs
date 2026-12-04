using System.Linq;
using System.IO;
using NodeWar.Simulation;
using NodeWar.View;
using NUnit.Framework;

namespace NodeWar.View.Tests
{
    /// <summary>
    /// What the board shows for each cell, before any Unity object exists: which cells
    /// are node targets, which are legal for the piece in hand, and the non-colour cue
    /// every highlighted cell carries.
    /// </summary>
    public class TerrainPresentationTests
    {
        private static readonly BoardConfigData Board = PremadeMaps.Hourglass01();

        private static CellDescriptor At(CellDescriptor[] cells, int x, int z) => cells[z * 7 + x];

        private static DraftPlacement Pier() =>
            new DraftPlacement { playerID = 0, districtType = DistrictType.Pier, gridX = 1, gridZ = 3 };

        [Test]
        public void ShoalsAppearFromFirstTurnAndRiseOnlyOnCompletion()
        {
            var placed = new[]
            {
                new DraftPlacement { playerID = 0, districtType = DistrictType.Farm, gridX = 1, gridZ = 1 },
                Pier()
            };
            var first = TerrainPresentation.Describe(Board, null, false, DistrictType.None);
            var during = TerrainPresentation.Describe(Board, placed, false, DistrictType.None, false);
            var after = TerrainPresentation.Describe(Board, placed, false, DistrictType.None, true);
            CollectionAssert.AreEqual(first.Select(c => c.shoal), during.Select(c => c.shoal));
            Assert.AreEqual(2, first.Count(c => c.shoal));
            Assert.IsTrue(At(first, 3, 2).shoal && At(first, 3, 4).shoal);
            Assert.AreEqual(TerrainType.Lake, At(during, 3, 2).terrain);
            Assert.IsFalse(At(during, 3, 2).hasNodeTarget);
            Assert.AreEqual(TerrainType.Land, At(after, 3, 2).terrain);
            Assert.IsTrue(At(after, 3, 2).hasNodeTarget);
            Assert.IsFalse(after.Any(c => c.shoal));
            Assert.AreEqual(TerrainType.Lake, At(first, 2, 3).terrain, "DeepLake draws as Lake");
            Assert.IsFalse(At(first, 2, 3).hasNodeTarget);
            Assert.AreEqual(TerrainType.Land, At(during, 1, 1).terrain);
            Assert.IsTrue(At(during, 1, 1).hasNodeTarget);
            Assert.AreEqual(TerrainType.Lake, At(during, 1, 3).terrain);
            Assert.IsTrue(At(during, 1, 3).bridge);
            int[] map = MatchFactory.CellToNode(Board, placed);
            for (int i = 0; i < map.Length; i++) Assert.AreEqual(map[i] >= 0, after[i].hasNodeTarget, "cell " + i);
            Assert.AreEqual(TerrainType.Lake, Board.terrain[1 * 7 + 1], "Presentation never mutates the board");
        }

        private static string Source(string path)
        {
            DirectoryInfo root = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (root != null && !File.Exists(Path.Combine(root.FullName, "CLAUDE.md"))) root = root.Parent;
            Assert.IsNotNull(root, "Find the checkout whose runtime wiring is under test.");
            return File.ReadAllText(Path.Combine(root.FullName, path));
        }

        [Test]
        public void TerrainAndCuesDrawBelowDraftPieces()
        {
            Assert.Less(TerrainPresentation.GroundSortingOrder, TerrainPresentation.TintSortingOrder);
            Assert.Less(TerrainPresentation.TintSortingOrder, TerrainPresentation.OutlineSortingOrder);
            Assert.Less(TerrainPresentation.OutlineSortingOrder, 0, "Draft preview groups use order zero.");
        }

        [TestCase(DistrictType.Farm, 1, 1)]
        [TestCase(DistrictType.Pier, 1, 3)]
        public void PlacementRemovesBothCuesFromTheOccupiedCell(DistrictType pick, int x, int z)
        {
            var draft = new DraftState(Board);
            draft.player0Picks = new[] { new DraftPick { districtType = pick } };
            var before = TerrainPresentation.Describe(Board, null, true, pick);
            Assert.IsTrue(At(before, x, z).tint && At(before, x, z).outline);
            draft.Apply(0, 0, x, z, false);
            var after = TerrainPresentation.Describe(Board, draft.confirmedPlacements.ToArray(), true, pick);
            Assert.IsFalse(At(after, x, z).tint || At(after, x, z).outline);
            Assert.IsFalse(TerrainPresentation.Describe(Board, draft.confirmedPlacements.ToArray(), false, pick)
                .Any(c => c.tint || c.outline));
        }

        [Test]
        public void RuntimeEntryPathsBuildTerrainAndUseTheFactory()
        {
            string game = Source("Assets/Scripts/Game/Core/MatchSession.cs");
            Assert.IsFalse(game.Contains("InitializeNodes"), "Testing must not retain a second board generator.");
            Assert.IsTrue(game.Contains("DraftPlanner.TestingPlacements"));
            Assert.IsTrue(game.Contains("BoardTerrainView.Create"), "Code-only terrain needs an actual runtime owner.");
            Assert.IsTrue(game.Contains(".ShowMatch("));
            string draft = Source("Assets/Scripts/Game/Core/DraftManager.cs");
            Assert.IsTrue(draft.Contains(".ShowDraft("));
            Assert.IsFalse(draft.Contains("occupiedCells"));
            Assert.IsFalse(draft.Contains("boardConfig.baseDraftDistricts"), "The map catalog owns the base pool.");
            string terrain = Source("Assets/Scripts/Game/View/BoardTerrainView.cs");
            Assert.IsFalse(terrain.Contains("if (terrain == TerrainType.Land) continue"),
                "The land routes must be visible during draft, before NodeViews are spawned.");
        }

        [TestCase("Assets/Scripts/Game/UI/DraftPlacementController.cs")]
        [TestCase("Assets/UI/Scripts/Gameplay/DraftScreenController.cs")]
        public void BothDraftSurfacesUseDistrictLegalityAndUpdateHighlights(string path)
        {
            string source = Source(path);
            Assert.IsFalse(source.Contains("IsCellAvailable"), "Occupancy alone cannot distinguish Farm and Pier.");
            Assert.IsTrue(source.Contains(".CanPlace("));
            Assert.IsTrue(source.Contains(".SetHighlightedPick("), "Highlights must follow the piece in hand.");
        }

        [Test]
        public void PierFallbackIntentIsABridgeWithANodeTargetAndNoLandPrefab()
        {
            var cells = TerrainPresentation.Describe(Board, new[] { Pier() }, false, DistrictType.None);
            Assert.IsTrue(At(cells, 1, 3).bridge);
            Assert.IsTrue(At(cells, 1, 3).hasNodeTarget);
            // The runtime fallback must not cover the bridge with the default land node.
            string game = Source("Assets/Scripts/Game/Core/MatchSession.cs");
            Assert.IsTrue(game.Contains("BoardTerrainView.CreatePierNode"));
            string terrain = Source("Assets/Scripts/Game/View/BoardTerrainView.cs");
            Assert.IsTrue(terrain.Contains("PierDeck_"));
            Assert.IsTrue(terrain.Contains("Walkway_"));
            Assert.IsTrue(terrain.Contains("AddComponent<NodeView>"));
        }

        [Test]
        public void OceanAndEmptyLakeHaveNoNodeTargets()
        {
            CellDescriptor[] cells = TerrainPresentation.Describe(Board, null, false, DistrictType.None);

            Assert.AreEqual(49, cells.Length);
            Assert.AreEqual(3, cells.Count(c => c.hasNodeTarget), "three authored land targets during draft");
            Assert.AreEqual(3, TerrainPresentation.NodeTargetCount(cells));
            foreach (CellDescriptor c in cells)
            {
                if (c.terrain == TerrainType.Ocean) Assert.IsFalse(c.hasNodeTarget, "ocean " + c.x + "," + c.z);
                if (c.terrain == TerrainType.Lake) Assert.IsFalse(c.hasNodeTarget, "lake " + c.x + "," + c.z);
                Assert.AreEqual(c.z * 7 + c.x, c.cell);
            }
            Assert.IsFalse(At(cells, 1, 3).hasNodeTarget, "No pier-slot target until a Pier is placed.");
            Assert.IsTrue(At(cells, 1, 3).isSlot, "but it is a slot");
            Assert.IsFalse(At(cells, 2, 2).isSlot, "open lake is no slot");

            CellDescriptor[] withPier = TerrainPresentation.Describe(Board, new[] { Pier() }, false, DistrictType.None);
            Assert.AreEqual(4, TerrainPresentation.NodeTargetCount(withPier));
            Assert.IsTrue(At(withPier, 1, 3).hasNodeTarget);
            Assert.IsTrue(At(withPier, 1, 3).bridge, "A Pier is drawn as a bridge to its neighbours.");
            Assert.AreEqual(1, withPier.Count(c => c.bridge));
            Assert.IsFalse(At(withPier, 2, 2).hasNodeTarget, "open lake stays untargetable");
            Assert.IsFalse(At(withPier, 0, 0).hasNodeTarget);
        }

        [Test]
        public void LegalCellsCarryAnOutlineAsWellAsATint()
        {
            CellDescriptor[] farm = TerrainPresentation.Describe(Board, null, true, DistrictType.Farm);

            int legal = 0;
            foreach (CellDescriptor c in farm)
            {
                Assert.AreEqual(c.legalForPick, c.tint, "tint follows legality at " + c.x + "," + c.z);
                Assert.AreEqual(c.legalForPick, c.outline, "so does the outline, which does not rely on colour");
                if (c.legalForPick) legal++;
            }
            Assert.AreEqual(14, legal);
            Assert.IsTrue(At(farm, 1, 1).legalForPick);
            Assert.IsFalse(At(farm, 3, 5).legalForPick, "a Core is taken");
            Assert.IsFalse(At(farm, 0, 0).legalForPick, "Ocean is never legal");
            Assert.IsFalse(At(farm, 2, 2).legalForPick, "open lake is never legal");
            Assert.IsTrue(At(farm, 1, 3).legalForPick, "a Farm can raise a lake slot");

            CellDescriptor[] pier = TerrainPresentation.Describe(Board, null, true, DistrictType.Pier);
            Assert.AreEqual(14, pier.Count(c => c.legalForPick));
            Assert.IsTrue(At(pier, 1, 3).legalForPick);
            Assert.IsTrue(At(pier, 1, 3).outline);
        }

        [Test]
        public void NothingInHandHighlightsNothing_AndPlacedPiecesAreNotLegal()
        {
            CellDescriptor[] none = TerrainPresentation.Describe(Board, null, false, DistrictType.Farm);
            Assert.AreEqual(0, none.Count(c => c.legalForPick || c.tint || c.outline));

            var placed = new[] { new DraftPlacement { playerID = 1, districtType = DistrictType.Farm, gridX = 1, gridZ = 1 } };
            CellDescriptor[] cells = TerrainPresentation.Describe(Board, placed, true, DistrictType.Mine);
            Assert.IsTrue(At(cells, 1, 1).occupied);
            Assert.IsFalse(At(cells, 1, 1).legalForPick, "an occupied cell is not offered");
            Assert.AreEqual(13, cells.Count(c => c.legalForPick));
            Assert.IsTrue(At(cells, 3, 5).occupied, "the Core's cell is occupied from the start");
        }

        [Test]
        public void TheHighlightIsTheSameAnswerAsThePureLegalityRule()
        {
            var occupied = new bool[49];
            occupied[2 * 7 + 5] = true;
            var placed = new[] { new DraftPlacement { playerID = 0, districtType = DistrictType.Mine, gridX = 5, gridZ = 2 } };
            foreach (DistrictType pick in new[] { DistrictType.Farm, DistrictType.Pier, DistrictType.Village })
            {
                CellDescriptor[] cells = TerrainPresentation.Describe(Board, placed, true, pick);
                Assert.Greater(cells.Count(c => c.legalForPick), 0, pick + " has somewhere to go");
                var state = new DraftState(Board);
                state.OccupyCell(5, 2);
                foreach (CellDescriptor c in cells)
                    Assert.AreEqual(state.CanPlace(pick, c.x, c.z), c.legalForPick, pick + "@" + c.x + "," + c.z);
            }
        }
    }
}
