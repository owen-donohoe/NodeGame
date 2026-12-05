using NUnit.Framework;

namespace NodeWar.View.Tests
{
    public sealed class GridRayWalkTests
    {
        [Test]
        public void VerticalRayPicksLandTop()
        {
            float[] tops = { 0, 0, 0, 2 };
            bool hit = GridRayWalk.TryPick(2, 2, tops, 1.5, 6, 1.5, 0, -1, 0, out int tile);
            Assert.That(hit, Is.True);
            Assert.That(tile, Is.EqualTo(3));
        }

        [Test]
        public void SlantedRayPicksTallTopBeforeLowColumn()
        {
            float[] tops = { 0, 3, 1, 0 };
            bool hit = GridRayWalk.TryPick(4, 1, tops, -0.5, 5, 0.5, 1, -1, 0, out int tile);
            Assert.That(hit, Is.True);
            Assert.That(tile, Is.EqualTo(1));
        }

        [Test]
        public void SlantedRayThatMissesLandPicksWaterPlane()
        {
            float[] tops = { 1, 0, 0, 0 };
            bool hit = GridRayWalk.TryPick(4, 1, tops, 0.5, 2, 0.5, 1, -1, 0, out int tile);
            Assert.That(hit, Is.True);
            Assert.That(tile, Is.EqualTo(2));
        }

        [Test]
        public void RayBelowAColumnTopDoesNotPickTheWaterUnderThatColumn()
        {
            float[] tops = { 0, 2 };
            bool hit = GridRayWalk.TryPick(2, 1, tops, 0.5, 1, 0.5, 1, -1, 0, out int tile);
            Assert.That(hit, Is.False);
            Assert.That(tile, Is.EqualTo(-1));
        }
    }
}
