using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NodeWar.View
{
    /// <summary>Owns one runtime URP copy; tier changes must never dirty a project asset.</summary>
    public static class GraphicsTierRenderer
    {
        private static UniversalRenderPipelineAsset runtime;
        private static RenderPipelineAsset originalQualityAsset;
        private static float authoredShadowDistance;

        /// <summary>Bench-tunable; applied on the next <see cref="Apply"/>.</summary>
        public static bool UseFsr = true;
        public static float FsrSharpness = 0.8f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize() => Apply(WaterQuality.Current);

        public static void Apply(int tier)
        {
            if (runtime == null)
            {
                var source = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                if (source == null) return;
                originalQualityAsset = QualitySettings.renderPipeline;
                authoredShadowDistance = source.shadowDistance;
                // Mutating the active asset changes the user's project in Editor play mode.
                // Clone once and keep renderer-feature wiring from the selected PC/Mobile asset.
                runtime = Object.Instantiate(source);
                runtime.name = source.name + " (runtime graphics tier)";
                runtime.hideFlags = HideFlags.HideAndDontSave;
                QualitySettings.renderPipeline = runtime;
                Application.quitting += Release;
#if UNITY_EDITOR
                UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeChanged;
#endif
            }
            WaterTierSettings preset = WaterTierSettings.For(tier);
            runtime.renderScale = preset.RenderScale;
            runtime.msaaSampleCount = preset.MsaaSamples;
            runtime.shadowDistance = authoredShadowDistance;
            // FSR 1 only acts below full render scale; it restores edges blurred by Low's downscaling.
            runtime.upscalingFilter = !preset.IsHigh && UseFsr ? UpscalingFilterSelection.FSR : UpscalingFilterSelection.Auto;
            runtime.fsrOverrideSharpness = true;
            runtime.fsrSharpness = FsrSharpness;
            // Preserve authored HDR: SampleSceneProfile enables Bloom (0.25) and tonemapping.
        }

#if UNITY_EDITOR
        private static void OnPlayModeChanged(UnityEditor.PlayModeStateChange state)
        {
            if (state == UnityEditor.PlayModeStateChange.ExitingPlayMode) Release();
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Release()
        {
            Application.quitting -= Release;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeChanged;
#endif
            if (runtime == null) return;
            if (QualitySettings.renderPipeline == runtime) QualitySettings.renderPipeline = originalQualityAsset;
            if (Application.isPlaying) Object.Destroy(runtime);
            else Object.DestroyImmediate(runtime);
            runtime = null;
            originalQualityAsset = null;
        }
    }
}
