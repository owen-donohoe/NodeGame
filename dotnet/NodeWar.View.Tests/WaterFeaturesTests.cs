using NUnit.Framework;

namespace NodeWar.View.Tests
{
    public class WaterTierSettingsTests
    {
        [Test]
        public void BoardScaleIsIdentityAndLobbyPreservesWaveDensity()
        {
            Assert.That(WaterTierSettings.WorldToBoard(6f), Is.EqualTo(1f));
            Assert.That(WaterTierSettings.WorldToBoard(1f), Is.EqualTo(6f));
            foreach (int tier in new[] { 0, 1 })
                foreach (float scale in new[] { 0.25f, 0.6f, 1f, 4f })
                    Assert.That(WaterTierSettings.SubdivisionsFor(tier, scale, 1f),
                        Is.EqualTo(WaterTierSettings.SubdivisionsFor(tier, scale, 6f)));
        }

        [TestCase(0, false, 0.8f, 1, 6, 3)]
        [TestCase(1, true, 1f, 2, 10, 6)]
        public void PresetsMatchRendererAndMeshBudgets(int tier, bool isHigh, float renderScale, int msaa, int padding, int minimum)
        {
            var preset = WaterTierSettings.For(tier);
            Assert.That(preset.IsHigh, Is.EqualTo(isHigh));
            Assert.That(preset.RenderScale, Is.EqualTo(renderScale));
            Assert.That(preset.MsaaSamples, Is.EqualTo(msaa));
            Assert.That(preset.Padding, Is.EqualTo(padding));
            Assert.That(preset.MinSubdivisions, Is.EqualTo(minimum));
            Assert.That(WaterMeshBuilder.SubdivisionsForTier(tier), Is.EqualTo(minimum));
            float[] scales = { 0.25f, 0.6f, 1f, 4f };
            int[] expected = isHigh ? new[] { 23, 10, 6, 6 } : new[] { 3, 3, 3, 3 };
            for (int i = 0; i < scales.Length; i++)
                Assert.That(WaterMeshBuilder.SubdivisionsForTier(tier, scales[i]), Is.EqualTo(expected[i]));
        }

        [Test]
        public void GerstnerSubdivisionResolvesShortestWave()
        {
            const float shortest = 4.248f;
            foreach (float scale in new[] { 0.25f, 0.6f, 1f, 4f })
            {
                int subdivisions = WaterTierSettings.Subdivisions(true, scale, 6f);
                Assert.That(shortest * scale / (6f / subdivisions), Is.GreaterThanOrEqualTo(4f), $"scale {scale}");
            }
        }
    }
}
