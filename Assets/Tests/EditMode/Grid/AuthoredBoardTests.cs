using System;
using NUnit.Framework;

namespace NodeWar.Grid.Tests
{
    public class AuthoredBoardTests
    {
        [Test]
        public void IsolatedAuthoredDistrictIsRefusedByCreateAndTryRead()
        {
            var map = Fixtures.Map();
            map.MaxLinkTiles = 0;
            map.Neutrals = new[]
            {
                new NeutralDistrict
                {
                    X = 6,
                    Z = 6
                }
            };
            AssertRefusal(map, "NoLink: district 0.");
        }

        [Test]
        public void LinkedButSeparateHomeComponentsAreRefusedByCreateAndTryRead()
        {
            var map = Fixtures.Map();
            map.MaxLinkTiles = 0;
            map.Homes = new[]
            {
                new Home
                {
                    Seat = 1,
                    Team = 1,
                    X = 6,
                    Z = 6
                },
                new Home
                {
                    Seat = 0,
                    X = 0,
                    Z = 0
                }
            };
            map.Neutrals = new[]
            {
                new NeutralDistrict
                {
                    X = 1,
                    Z = 0
                },
                new NeutralDistrict
                {
                    X = 7,
                    Z = 6
                }
            };
            AssertRefusal(map, "CutsHome: seats 0 and 1.");
        }

        private static void AssertRefusal(GridMap map, string expected)
        {
            var rules = Fixtures.Rules();
            var exception = Assert.Throws<InvalidOperationException>(() => GridBoard.Create(map, rules));
            Assert.That(exception.Message, Is.EqualTo(expected));
            Assert.That(GridMapFormat.TryRead(GridMapFormat.Write(map), rules, out var read, out var error), Is.False);
            Assert.That(read, Is.Null);
            Assert.That(error, Is.EqualTo(expected));
        }
    }
}
