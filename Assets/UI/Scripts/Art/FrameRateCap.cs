using UnityEngine;
using NodeWar.Settings;

namespace NodeWar.Core
{
    /// <summary>Applies frame caps; Unity vSync must be disabled for them to take effect.</summary>
    public static class FrameRateCap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyDefault()
        {
            Apply(NodeWar.Settings.GameSettingsData.DefaultFrameCap);
        }

        /// <summary>Sets Application.targetFrameRate from a stored frame-cap index.</summary>
        public static void Apply(int frameCap)
        {
            int rate = NodeWar.Settings.GameSettingsData.TargetFrameRate(frameCap);
            if (Application.targetFrameRate != rate) Application.targetFrameRate = rate;
        }
    }
}
