using UnityEngine;
using NodeWar.Settings;

namespace NodeWar.View
{
    public static class WaterQuality
    {
        private static IGameSettingsStore settingsStore;

        public static void Bind(IGameSettingsStore store)
        {
            settingsStore = store ?? throw new System.ArgumentNullException(nameof(store));
        }

        /// <summary>Low=0, High=1; -1 follows the profile.</summary>
        public static int Override = -1;
        internal static GameSettingsData Settings => GameSettingsData.Normalized(settingsStore != null
            ? settingsStore.Settings : GameSettingsData.CreateDefault());
        public static int Current => Override >= 0 ? Mathf.Clamp(Override, 0, 1) : GameSettingsData.EffectiveGraphicsQuality(Settings);
        public static bool IsHigh => Current == 1;

        public static void SelectOverride(int tier)
        {
            Override = Mathf.Clamp(tier, -1, 1);
            Apply();
        }

        public static void Apply()
        {
            int tier = Current;
            GraphicsTierRenderer.Apply(tier);
            WaterMaterialFactory.ForQuality(WaterTierSettings.For(tier).IsHigh);
            WaterMaterialFactory.Far();
            WaterMaterialFactory.WarmCurrentTier();
            WaterSurfaceView.RefreshActive();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOverride()
        {
            Override = -1;
            settingsStore = null;
        }
    }
}
