using System;

namespace NodeWar.View
{
    /// <summary>Immutable view-only water and renderer budgets; usable without Unity.</summary>
    public readonly struct WaterTierSettings
    {
        private static readonly WaterTierSettings Low = new WaterTierSettings(false, 0.8f, 1, 6, 3);
        private static readonly WaterTierSettings High = new WaterTierSettings(true, 1f, 2, 10, 6);

        public readonly bool IsHigh;
        public readonly float RenderScale;
        public readonly int MsaaSamples, Padding, MinSubdivisions;

        private WaterTierSettings(bool isHigh, float renderScale, int msaaSamples, int padding, int minSubdivisions)
        {
            IsHigh = isHigh; RenderScale = renderScale; MsaaSamples = msaaSamples;
            Padding = padding; MinSubdivisions = minSubdivisions;
        }

        public static WaterTierSettings For(int tier) => tier == 1 ? High : Low;
        public static float WorldToBoard(float cellSize) => 6f / cellSize;
        // Four vertices per shortest Gerstner wavelength, with the tier's density floor.
        public static int Subdivisions(bool isHigh, float waveScale = 1f, float cellSize = 6f)
            => !isHigh ? 3 : (int)Math.Ceiling(4 * cellSize * WorldToBoard(cellSize)
                / (4.248f * Math.Max(0.25f, waveScale)));
        public static int SubdivisionsFor(int tier, float waveScale = 1f, float cellSize = 6f)
        {
            WaterTierSettings preset = For(tier);
            return Math.Max(preset.MinSubdivisions, Subdivisions(preset.IsHigh, waveScale, cellSize));
        }
    }
}
