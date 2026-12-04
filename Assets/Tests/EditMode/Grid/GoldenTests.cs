using NUnit.Framework;

namespace NodeWar.Grid.Tests
{
    public class GoldenTests
    {
        private static GridMap GoldenMap()
        {
            var map = Fixtures.Map(16, 16);
            map.Id = "grid-golden";
            map.DraftPlacementsPerSeat = 2;
            for (int z = 0; z < 16; z++)
            {
                for (int x = 0; x < 16; x++)
                {
                    map.Terrain[z * 16 + x] = 1 + (x * 3 + z * 5) % 4;
                }
            }

            for (int z = 6; z <= 8; z++)
            {
                for (int x = 0; x < 16; x++)
                {
                    map.Terrain[z * 16 + x] = 0;
                }
            }

            for (int z = 6; z <= 8; z++)
            {
                map.Terrain[z * 16 + 9] = 1;
            }

            map.Homes = new[]
            {
                new Home
                {
                    Seat = 1,
                    Team = 1,
                    TypeId = 1,
                    X = 12,
                    Z = 12
                },
                new Home
                {
                    Seat = 0,
                    Team = 0,
                    TypeId = 1,
                    X = 1,
                    Z = 1
                }
            };
            map.Neutrals = new[]
            {
                new NeutralDistrict
                {
                    TypeId = 0,
                    X = 7,
                    Z = 4
                },
                new NeutralDistrict
                {
                    TypeId = 0,
                    X = 7,
                    Z = 10
                }
            };
            return map;
        }

        private static GridBoard Build()
        {
            var board = GridBoard.Create(GoldenMap(), Fixtures.Rules());
            board.Place(0, 1, 4, 2);
            board.Place(1, 1, 9, 11);
            board.Place(-1, 2, 7, 6);
            board.Place(0, 0, 10, 4);
            return board;
        }

        [Test]
        public void FixedSixteenBySixteenBoardHash()
        {
            GridBoard board = Build();
            Assert.That(board.DistrictCount, Is.EqualTo(8));
            Assert.That(GridBoardHasher.Hash(board), Is.EqualTo(-1707689906));
        }

        [Test]
        public void RebuildAndOrderedReplayHaveTheSameHash()
        {
            GridBoard first = Build(), second = Build();
            var map = GoldenMap();
            Assert.That(GridMapFormat.TryRead(GridMapFormat.Write(map), Fixtures.Rules(), out var read, out var error), Is.True, error);
            var replay = GridBoard.Create(read, Fixtures.Rules());
            int[] types =
            {
                1,
                1,
                2,
                0
            }, seats =
            {
                0,
                1,
                -1,
                0
            }, xs =
            {
                4,
                9,
                7,
                10
            }, zs =
            {
                2,
                11,
                6,
                4
            };
            for (int i = 0; i < types.Length; i++)
            {
                replay.Place(seats[i], types[i], xs[i], zs[i]);
            }

            Assert.That(GridBoardHasher.Hash(second), Is.EqualTo(GridBoardHasher.Hash(first)));
            Assert.That(GridBoardHasher.Hash(replay), Is.EqualTo(GridBoardHasher.Hash(first)));
        }

        [Test]
        public void CheckDoesNotChangeBoardHash()
        {
            GridBoard board = Build();
            int before = GridBoardHasher.Hash(board);
            board.Check(0, 1, 2, 11);
            board.Check(0, 0, -1, 0);
            Assert.That(GridBoardHasher.Hash(board), Is.EqualTo(before));
        }
    }
}
