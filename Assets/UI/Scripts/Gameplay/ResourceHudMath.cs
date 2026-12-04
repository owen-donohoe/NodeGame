using System;
using NodeWar.Simulation;

namespace NodeWar.UI
{
    public static class ResourceHudMath
    {
        // ---- caps

        public const int DefaultFoodCap = 30;
        public const int DefaultMaterialsCap = 30;
        public const int DefaultMetalCap = 10;
        public const int DefaultMagicCap = 10;
        public static bool IsFull(int value, int cap)
        {
            return cap > 0 && value >= cap;
        }

        // ---- metal visibility
        public const int MetalArena = 2;
        public const int MagicArena = 3;

        // Metal is hidden at first and shows once the player's arena reaches
        // MetalArena, or whenever they actually hold some.
        public static bool MetalVisible(int arena, int metal, bool debugOverride = false)
        {
            return debugOverride || arena >= MetalArena || metal > 0;
        }

        public static bool MagicVisible(int arena, bool debugOverride = false)
        {
            return debugOverride || arena >= MagicArena;
        }
        public static int DisplayOnlyMagicAmount() { return 0; }

        // ---- the metal bar
        public static float BarSegmentFraction(float value, int segment)
        {
            float local = value - segment;
            if (local <= 0f) return 0f;
            if (local >= 1f) return 1f;
            return local;
        }
        public static float BarFill(int value, int cap)
        {
            if (cap <= 0 || value <= 0) return 0f;
            if (value >= cap) return 1f;
            return (float)value / cap;
        }

        // ---- semicircle size
        public static float RingThickness(float width)
        {
            float t = width * 0.07f;
            if (t < 8f) return 8f;
            if (t > 20f) return 20f;
            return t;
        }
        public static float RingGap(float thickness)
        {
            return thickness * 0.35f;
        }
        public static float HostHeight(float width)
        {
            return width * 0.5f + RingThickness(width) * 0.5f;
        }

        // ---- the full state: pulse and wave
        public const float FullPeriodSeconds = 1.8f;
        public const float WavePeriodSeconds = FullPeriodSeconds;
        public const float WaveTravelSeconds = 0.95f;

        // Half the wave's width as a share of the arc or bar, so the line is soft-edged.
        public const float WaveHalfWidth = 0.13f;

        public const float WavePeakAlpha = 0.9f;
        public const float WaveEndStrength = 0.15f;
        public const float PulsePeriodSeconds = FullPeriodSeconds;

        // Global unscaled time -> cycle phase. Joining full never resets it.
        public static float FullPhase(double globalSeconds)
        {
            return globalSeconds < 0 ? -1f : (float)((globalSeconds % FullPeriodSeconds) / FullPeriodSeconds);
        }

        private static float WaveAtPhase(float phase)
        {
            if (phase < 0f) return -1f;
            float seconds = phase * FullPeriodSeconds;
            return seconds >= WaveTravelSeconds ? -1f : seconds / WaveTravelSeconds;
        }

        private static float PulseAtPhase(float phase)
        {
            if (phase < 0f) return 0f;
            return (float)(0.5 + 0.5 * Math.Cos(phase * 2.0 * Math.PI));
        }
        public static void FullEffectAt(double globalSeconds, bool reducedMotion, out float whiteMix, out float waveProgress)
        {
            float phase = FullPhase(globalSeconds);
            whiteMix = reducedMotion ? StaticWhiteMix : 0.08f + 0.2f * PulseAtPhase(phase);
            waveProgress = reducedMotion ? -1f : WaveAtPhase(phase);
        }
        public static float WaveProgress(float elapsed)
        {
            return WaveAtPhase(FullPhase(elapsed));
        }
        public static float WaveAlpha(float position, float progress)
        {
            if (progress < 0f || progress > 1f) return 0f;
            float centre = 1f - progress;
            float distance = Math.Abs(position - centre);
            if (distance >= WaveHalfWidth) return 0f;
            float shape = 1f - distance / WaveHalfWidth;
            float strength = 1f - (1f - WaveEndStrength) * progress;
            return WavePeakAlpha * shape * strength;
        }
        public static float SliceWaveAlpha(int segment, int segments, int slice, int slices, float progress)
        {
            if (segments <= 0 || slices <= 0) return 0f;
            float position = (segment + (slice + 0.5f) / slices) / segments;
            return WaveAlpha(position, progress);
        }
        public static float SegmentWaveAlpha(int segment, int segments, float progress, int slices = 3)
        {
            float best = 0f;
            for (int s = 0; s < slices; s++)
            {
                float a = SliceWaveAlpha(segment, segments, s, slices, progress);
                if (a > best) best = a;
            }
            return best;
        }
        public static float PulseAmount(float elapsed)
        {
            return PulseAtPhase(FullPhase(elapsed));
        }
        public const float StaticWhiteMix = 0.22f;
        public static float FullWhiteMix(float elapsed, bool reducedMotion)
        {
            if (reducedMotion) return StaticWhiteMix;
            return 0.08f + 0.2f * PulseAmount(elapsed);
        }
        public static float EffectiveWaveProgress(float elapsed, bool reducedMotion)
        {
            return reducedMotion ? -1f : WaveProgress(elapsed);
        }
    }
    public static class ResourceCaps
    {
        public static int Food(GameBalanceData balance)
        {
            return balance.foodCap > 0 ? balance.foodCap : ResourceHudMath.DefaultFoodCap;
        }

        public static int Materials(GameBalanceData balance)
        {
            return balance.materialsCap > 0 ? balance.materialsCap : ResourceHudMath.DefaultMaterialsCap;
        }

        public static int Metal(GameBalanceData balance)
        {
            return balance.metalCap > 0 ? balance.metalCap : ResourceHudMath.DefaultMetalCap;
        }
    }
}
