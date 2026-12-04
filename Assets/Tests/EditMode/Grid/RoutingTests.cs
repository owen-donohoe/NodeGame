using NUnit.Framework;

namespace NodeWar.Grid.Tests
{
    public class RoutingTests
    {
        private static GridMap Pair(int x, int z)
        {
            var map = Fixtures.Map();
            map.Homes[0].X = 1;
            map.Homes[0].Z = 1;
            map.Neutrals = new[]
            {
                new NeutralDistrict
                {
                    TypeId = 0,
                    X = x,
                    Z = z
                }
            };
            return map;
        }

        [Test]
        public void TouchingBodiesHaveNoWalkingTiles()
        {
            var b = GridBoard.Create(Pair(2, 1), Fixtures.Rules());
            Link l = b.Graph.GetLink(0);
            Assert.That(l.Tiles, Is.Zero);
            Assert.That(l.RouteLength, Is.Zero);
            Assert.That(l.Cost, Is.EqualTo(10));
        }

        [Test]
        public void DiagonalCostsFourteen()
        {
            var b = GridBoard.Create(Pair(2, 2), Fixtures.Rules());
            Assert.That(b.Graph.GetLink(0).Cost, Is.EqualTo(14));
        }

        [TestCase(3, true)]
        [TestCase(2, false)]
        public void CapCountsWalkingTiles(int cap, bool linked)
        {
            var map = Pair(5, 1);
            map.MaxLinkTiles = cap;
            map.Neutrals = new NeutralDistrict[0];
            var b = GridBoard.Create(map, Fixtures.Rules());
            Assert.That(b.Check(-1, 0, 5, 1), Is.EqualTo(linked ? PlacementRefusal.None : PlacementRefusal.NoLink));
            if (linked)
            {
                b.Place(-1, 0, 5, 1);
                Assert.That(b.Graph.GetLink(0).Tiles, Is.EqualTo(3));
            }
        }

        [Test]
        public void WaterBlocksDiagonalCorner()
        {
            var map = Pair(2, 2);
            map.Terrain[1 * 8 + 2] = 0;
            var b = GridBoard.Create(map, Fixtures.Rules());
            Assert.That(b.Graph.GetLink(0).Cost, Is.EqualTo(20));
        }

        [Test]
        public void ThirdDistrictBlocksDiagonalCorner()
        {
            var map = Pair(2, 2);
            map.Neutrals = new[]
            {
                map.Neutrals[0],
                new NeutralDistrict
                {
                    X = 2,
                    Z = 1
                }
            };
            var b = GridBoard.Create(map, Fixtures.Rules());
            Assert.That(b.Graph.GetLink(b.Graph.LinkIndex(0, 1)).Cost, Is.EqualTo(20));
        }

        [Test]
        public void LakeBreaksLinkAndBridgeRestoresTwoLinks()
        {
            var map = Fixtures.Map(5, 7);
            for (int x = 0; x < 5; x++)
            {
                for (int z = 2; z <= 4; z++)
                {
                    map.Terrain[z * 5 + x] = 0;
                }
            }

            map.Homes[0].X = 2;
            map.Homes[0].Z = 1;
            var b = GridBoard.Create(map, Fixtures.Rules());
            Assert.That(b.Check(-1, 0, 2, 5), Is.EqualTo(PlacementRefusal.NoLink));
            int bridge = b.Place(-1, 2, 2, 2);
            int south = b.Place(-1, 0, 2, 5);
            Assert.That(b.Graph.LinkCount, Is.EqualTo(2));
            Assert.That(b.Graph.LinkIndex(0, south), Is.EqualTo(-1));
            Assert.That(b.Graph.GetLink(b.Graph.LinkIndex(0, bridge)).DoorB, Is.EqualTo(12));
            Assert.That(b.Graph.GetLink(b.Graph.LinkIndex(bridge, south)).DoorA, Is.EqualTo(22));
        }

        [Test]
        public void IntermediateDistrictSplitsCorridorLink()
        {
            var map = Fixtures.Map(7, 3);
            for (int x = 0; x < 7; x++)
            {
                map.Terrain[x] = 0;
                map.Terrain[14 + x] = 0;
            }

            map.Homes[0].Z = 1;
            map.Neutrals = new[]
            {
                new NeutralDistrict
                {
                    X = 6,
                    Z = 1
                }
            };
            var b = GridBoard.Create(map, Fixtures.Rules());
            Assert.That(b.Graph.LinkCount, Is.EqualTo(1));
            b.Place(0, 0, 3, 1);
            Assert.That(b.Graph.LinkIndex(0, 1), Is.EqualTo(-1));
            Assert.That(b.Graph.LinkCount, Is.EqualTo(2));
        }

        [Test]
        public void SymmetricDoorsChooseLowerTargetThenSource()
        {
            var map = Fixtures.Map();
            map.Homes[0] = new Home
            {
                TypeId = 1,
                X = 1,
                Z = 1
            };
            map.Neutrals = new[]
            {
                new NeutralDistrict
                {
                    TypeId = 1,
                    X = 5,
                    Z = 1
                }
            };
            var b = GridBoard.Create(map, Fixtures.Rules());
            Link l = b.Graph.GetLink(0);
            Assert.That(l.DoorB, Is.EqualTo(13));
            Assert.That(l.DoorA, Is.EqualTo(10));
            Assert.That(l.RouteLength, Is.EqualTo(2));
            Assert.That(l.RouteTile(0), Is.EqualTo(11));
            Assert.That(l.RouteTile(1), Is.EqualTo(12));
        }

        [Test]
        public void NeighboursAscendAndPairLookupIsSymmetric()
        {
            var map = Pair(5, 1);
            map.Neutrals = new[]
            {
                map.Neutrals[0],
                new NeutralDistrict
                {
                    X = 5,
                    Z = 5
                },
                new NeutralDistrict
                {
                    X = 1,
                    Z = 5
                }
            };
            var b = GridBoard.Create(map, Fixtures.Rules());
            for (int id = 0; id < b.DistrictCount; id++)
            {
                int last = -1;
                for (int i = 0; i < b.Graph.NeighbourCount(id); i++)
                {
                    int next = b.Graph.Neighbour(id, i);
                    Assert.That(next, Is.GreaterThan(last));
                    last = next;
                    Assert.That(b.Graph.LinkIndex(id, next), Is.EqualTo(b.Graph.LinkIndex(next, id)));
                }
            }
        }
    }
}
