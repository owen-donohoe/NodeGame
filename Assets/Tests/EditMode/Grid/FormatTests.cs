using System;
using NUnit.Framework;

namespace NodeWar.Grid.Tests
{
    internal static class Fixtures
    {
        internal static GridRules Rules() => new GridRules(new[] { DistrictLayout.Standard(0, 1, 1), DistrictLayout.Standard(1, 2, 2), DistrictLayout.Bridge(2), DistrictLayout.Standard(3, 3, 1), new DistrictLayout(4, 1, 3, AllowedTerrain.Land, true, new[] { new Gate(0, 0), new Gate(0, 2) }) });
        internal static GridMap Map(int width = 8, int height = 8)
        {
            var terrain = new int[width * height];
            for (int i = 0; i < terrain.Length; i++)
            {
                terrain[i] = 1;
            }

            return new GridMap
            {
                Version = GridMapFormat.Version,
                Id = "fixture",
                Width = width,
                Height = height,
                Terrain = terrain,
                MaxLinkTiles = 8,
                Homes = new[]
                {
                    new Home
                    {
                        Seat = 0,
                        TypeId = 0,
                        X = 0,
                        Z = 0
                    }
                },
                Neutrals = Array.Empty<NeutralDistrict>()
            };
        }
    }

    public class FormatTests
    {
        [Test]
        public void RoundTripPreservesEveryFieldAndHash()
        {
            GridMap map = Fixtures.Map();
            map.Id = "lake\u03bb";
            map.DraftPlacementsPerSeat = 4;
            map.Homes[0].Team = 3;
            map.Neutrals = new[]
            {
                new NeutralDistrict
                {
                    TypeId = 1,
                    X = 3,
                    Z = 3
                }
            };
            byte[] bytes = GridMapFormat.Write(map);
            Assert.That(GridMapFormat.TryRead(bytes, Fixtures.Rules(), out var copy, out var error), Is.True, error);
            Assert.That(GridMapFormat.Write(copy), Is.EqualTo(bytes));
            Assert.That(GridMapHasher.Hash(copy), Is.EqualTo(GridMapHasher.Hash(map)));
        }

        [TestCase("null")]
        [TestCase("truncated")]
        [TestCase("trailing")]
        [TestCase("magic")]
        [TestCase("version")]
        [TestCase("size")]
        [TestCase("terrain")]
        [TestCase("terrainLength")]
        [TestCase("id")]
        [TestCase("type")]
        [TestCase("duplicateSeats")]
        [TestCase("missingSeat")]
        [TestCase("team")]
        [TestCase("cap")]
        [TestCase("board")]
        [TestCase("noHomes")]
        [TestCase("neutralType")]
        public void RefusesMalformedMap(string kind)
        {
            GridMap map = Fixtures.Map();
            switch (kind)
            {
                case "version":
                    map.Version++;
                    break;
                case "size":
                    map.Width = 65;
                    break;
                case "terrain":
                    map.Terrain[4] = 10;
                    break;
                case "terrainLength":
                    map.Terrain = new int[1];
                    break;
                case "id":
                    map.Id = new string ('x', 65);
                    break;
                case "type":
                    map.Homes[0].TypeId = 99;
                    break;
                case "neutralType":
                    map.Neutrals = new[]
                    {
                        new NeutralDistrict
                        {
                            TypeId = 99
                        }
                    };
                    break;
                case "duplicateSeats":
                    map.Homes = new[]
                    {
                        map.Homes[0],
                        map.Homes[0]
                    };
                    break;
                case "missingSeat":
                    map.Homes[0].Seat = 1;
                    break;
                case "team":
                    map.Homes[0].Team = -1;
                    break;
                case "cap":
                    map.MaxLinkTiles = 65;
                    break;
                case "board":
                    map.Homes[0].X = -1;
                    break;
                case "noHomes":
                    map.Homes = Array.Empty<Home>();
                    break;
            }

            byte[] bytes = GridMapFormat.Write(map);
            switch (kind)
            {
                case "null":
                    bytes = null;
                    break;
                case "truncated":
                    Array.Resize(ref bytes, bytes.Length - 1);
                    break;
                case "trailing":
                    Array.Resize(ref bytes, bytes.Length + 1);
                    break;
                case "magic":
                    bytes[0] ^= 1;
                    break;
            }

            Assert.That(GridMapFormat.TryRead(bytes, Fixtures.Rules(), out var result, out var error), Is.False);
            Assert.That(result, Is.Null);
            Assert.That(error, Is.Not.Empty);
            if (kind == "board")
            {
                Assert.That(error, Does.Contain("OffMap"));
            }
        }

        [Test]
        public void EveryTruncationIsRefused()
        {
            byte[] full = GridMapFormat.Write(Fixtures.Map());
            for (int length = 0; length < full.Length; length++)
            {
                var bytes = new byte[length];
                Array.Copy(full, bytes, length);
                Assert.That(GridMapFormat.TryRead(bytes, Fixtures.Rules(), out _, out _), Is.False, length.ToString());
            }
        }

        [Test]
        public void NullAndEmptyArraysHashDifferently()
        {
            var map = Fixtures.Map();
            int empty = GridMapHasher.Hash(map);
            map.Neutrals = null;
            Assert.That(GridMapHasher.Hash(map), Is.Not.EqualTo(empty));
        }

        [Test]
        public void LayoutAndRulesContractsThrow()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => DistrictLayout.Standard(0, 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => DistrictLayout.Standard(0, 1, 0));
            Assert.Throws<ArgumentException>(() => new DistrictLayout(0, 3, 3, gates: new[] { new Gate(1, 1) }));
            Assert.Throws<ArgumentException>(() => new DistrictLayout(0, 3, 3, gates: new[] { new Gate(0, 0), new Gate(0, 0) }));
            Assert.Throws<ArgumentException>(() => new GridRules(new[] { DistrictLayout.Standard(1, 1, 1) }));
            var rules = new GridRules(new DistrictLayout[] { null });
            Assert.That(rules.HasLayout(0), Is.False);
            Assert.That(rules.DefaultMaxLinkTiles, Is.EqualTo(8));
            Assert.Throws<ArgumentOutOfRangeException>(() => rules.Layout(0));
        }
    }
}
