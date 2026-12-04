using System;
using System.Reflection;
using NUnit.Framework;

namespace NodeWar.Grid.Tests
{
    public class ArrayIsolationTests
    {
        [Test]
        public void CallerMapMutationDoesNotChangeBoardHash()
        {
            var map = Fixtures.Map();
            map.Neutrals = new[]
            {
                new NeutralDistrict
                {
                    X = 3,
                    Z = 3
                }
            };
            var board = GridBoard.Create(map, Fixtures.Rules());
            int hash = GridBoardHasher.Hash(board);
            map.Terrain[1] = TerrainLevel.Ocean;
            map.Homes[0].X = 7;
            map.Neutrals[0].Z = 7;
            map.Version = -1;
            map.Id = "mutated";
            map.Width = 1;
            map.Height = 1;
            map.MaxLinkTiles = 0;
            map.DraftPlacementsPerSeat = 100;
            map.Terrain = null;
            map.Homes = null;
            map.Neutrals = null;
            Assert.That(GridBoardHasher.Hash(board), Is.EqualTo(hash));
            Assert.That(board.Check(0, 0, 1, 0), Is.EqualTo(PlacementRefusal.None));
        }

        [Test]
        public void LinkExposesNoArray()
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
            foreach (FieldInfo field in typeof(Link).GetFields(flags))
            {
                Assert.That(field.FieldType.IsArray, Is.False, field.Name);
                Assert.That(field.IsInitOnly, Is.True, field.Name);
            }

            foreach (PropertyInfo property in typeof(Link).GetProperties(flags))
            {
                Assert.That(property.PropertyType.IsArray, Is.False, property.Name);
            }

            foreach (MethodInfo method in typeof(Link).GetMethods(flags))
            {
                Assert.That(method.ReturnType.IsArray, Is.False, method.Name);
            }

            var map = Fixtures.Map();
            map.Neutrals = new[]
            {
                new NeutralDistrict
                {
                    X = 3,
                    Z = 0
                }
            };
            var board = GridBoard.Create(map, Fixtures.Rules());
            Link link = board.Graph.GetLink(0);
            Assert.That(link.Tiles, Is.EqualTo(link.RouteLength));
            Assert.That(link.RouteLength, Is.EqualTo(2));
            Assert.That(link.RouteTile(0), Is.EqualTo(1));
            Assert.That(link.RouteTile(1), Is.EqualTo(2));
            Assert.Throws<IndexOutOfRangeException>(() => link.RouteTile(2));
        }
    }
}
