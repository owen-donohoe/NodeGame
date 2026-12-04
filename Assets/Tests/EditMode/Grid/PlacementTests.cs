using System;
using NUnit.Framework;

namespace NodeWar.Grid.Tests
{
    public class PlacementTests
    {
        [TestCase(-1, 0, PlacementRefusal.OffMap)]
        [TestCase(0, 0, PlacementRefusal.Overlap)]
        [TestCase(1, 0, PlacementRefusal.None)]
        public void BasicRefusals(int x, int z, PlacementRefusal expected)
        {
            GridBoard b = GridBoard.Create(Fixtures.Map(), Fixtures.Rules());
            Assert.That(b.Check(0, 0, x, z), Is.EqualTo(expected));
            if (expected != PlacementRefusal.None)
            {
                Assert.Throws<InvalidOperationException>(() => b.Place(0, 0, x, z));
            }
        }

        [Test]
        public void TerrainPrecedesOverlap()
        {
            var map = Fixtures.Map();
            map.Terrain[1] = 0;
            var board = GridBoard.Create(map, Fixtures.Rules());
            Assert.That(board.Check(0, 1, 0, 0), Is.EqualTo(PlacementRefusal.BadTerrain));
        }

        [Test]
        public void NoOpenDoorPrecedesNoLink()
        {
            var map = Fixtures.Map();
            map.Terrain[3 * 8 + 4] = 0;
            map.Terrain[5 * 8 + 4] = 0;
            map.Terrain[4 * 8 + 3] = 0;
            map.Terrain[4 * 8 + 5] = 0;
            var b = GridBoard.Create(map, Fixtures.Rules());
            Assert.That(b.Check(-1, 0, 4, 4), Is.EqualTo(PlacementRefusal.NoOpenDoor));
        }

        [Test]
        public void NoLinkRefusedWithoutMutation()
        {
            var map = Fixtures.Map();
            map.MaxLinkTiles = 0;
            var b = GridBoard.Create(map, Fixtures.Rules());
            Assert.That(b.Check(0, 0, 4, 4), Is.EqualTo(PlacementRefusal.NoLink));
            Assert.That(b.DistrictCount, Is.EqualTo(1));
            Assert.That(b.DistrictAt(36), Is.EqualTo(-1));
        }

        [TestCase(2, 3, 3, 3, 3)]
        [TestCase(2, 3, 3, 2, 2)]
        public void FlattenModeAndTie(int a, int b, int c, int d, int expected)
        {
            var map = Fixtures.Map();
            map.Terrain[9] = a;
            map.Terrain[10] = b;
            map.Terrain[17] = c;
            map.Terrain[18] = d;
            var board = GridBoard.Create(map, Fixtures.Rules());
            board.Place(0, 1, 1, 1);
            foreach (int tile in new[]
            {
                9,
                10,
                17,
                18
            }

            )
            {
                Assert.That(board.HeightAt(tile), Is.EqualTo(expected));
            }

            Assert.That(map.Terrain[9], Is.EqualTo(a));
        }

        [Test]
        public void EitherLayoutFlattensLandWithoutRaisingLake()
        {
            var map = Fixtures.Map();
            map.Terrain[9] = 0;
            map.Terrain[10] = 3;
            map.Terrain[17] = 2;
            map.Terrain[18] = 3;
            var rules = new GridRules(new[] { DistrictLayout.Standard(0, 1, 1), new DistrictLayout(1, 2, 2, AllowedTerrain.Either) });
            var board = GridBoard.Create(map, rules);
            board.Place(0, 1, 1, 1);
            Assert.That(board.HeightAt(9), Is.EqualTo(TerrainLevel.Lake));
            Assert.That(board.HeightAt(10), Is.EqualTo(3));
            Assert.That(board.HeightAt(17), Is.EqualTo(3));
            Assert.That(board.HeightAt(18), Is.EqualTo(3));
        }

        [Test]
        public void LakeBridgeKeepsLakeAndOnlyEndGates()
        {
            var map = Fixtures.Map();
            map.Terrain[10] = map.Terrain[18] = map.Terrain[26] = 0;
            var board = GridBoard.Create(map, Fixtures.Rules());
            int id = board.Place(-1, 2, 2, 1);
            Assert.That(board.HeightAt(18), Is.Zero);
            Assert.That(board.DistrictAt(18), Is.EqualTo(id));
            Assert.That(board.Graph.GetLink(board.Graph.LinkIndex(0, id)).DoorB, Is.EqualTo(10));
        }

        [Test]
        public void CutsHomeWhenWallClosesTheOnlyCorridor()
        {
            var map = Fixtures.Map(7, 5);
            for (int i = 0; i < map.Terrain.Length; i++)
            {
                map.Terrain[i] = 0;
            }

            for (int x = 0; x < 7; x++)
            {
                map.Terrain[2 * 7 + x] = 1;
            }

            map.Terrain[1 * 7 + 3] = map.Terrain[3 * 7 + 3] = 1;
            for (int x = 0; x <= 3; x++)
            {
                map.Terrain[x] = 1;
            }

            map.Terrain[7] = 1;
            map.Homes[0].Z = 2;
            map.Neutrals = new[]
            {
                new NeutralDistrict
                {
                    TypeId = 0,
                    X = 6,
                    Z = 2
                }
            };
            var rules = new GridRules(new[] { DistrictLayout.Standard(0, 1, 1), new DistrictLayout(1, 1, 3, AllowedTerrain.Land, true, new[] { new Gate(0, 0) }) });
            var board = GridBoard.Create(map, rules);
            Assert.That(board.Graph.LinkIndex(0, 1), Is.GreaterThanOrEqualTo(0));
            Assert.That(board.Check(0, 1, 3, 1), Is.EqualTo(PlacementRefusal.CutsHome));
            Assert.That(board.DistrictCount, Is.EqualTo(2));
        }

        [Test]
        public void FourSeatsBuildInSeatOrderWithTeams()
        {
            var map = Fixtures.Map();
            map.Homes = new[]
            {
                new Home
                {
                    Seat = 3,
                    Team = 1,
                    X = 6,
                    Z = 6
                },
                new Home
                {
                    Seat = 1,
                    Team = 0,
                    X = 6,
                    Z = 0
                },
                new Home
                {
                    Seat = 0,
                    Team = 0,
                    X = 0,
                    Z = 0
                },
                new Home
                {
                    Seat = 2,
                    Team = 1,
                    X = 0,
                    Z = 6
                }
            };
            var board = GridBoard.Create(map, Fixtures.Rules());
            for (int i = 0; i < 4; i++)
            {
                Assert.That(board.District(i).Id, Is.EqualTo(i));
                Assert.That(board.District(i).OwnerSeat, Is.EqualTo(i));
            }

            Assert.That(board.District(3).X, Is.EqualTo(6));
            Assert.That(board.District(3).Z, Is.EqualTo(6));
        }
    }
}
