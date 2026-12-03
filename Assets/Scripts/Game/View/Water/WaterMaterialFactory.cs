using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace NodeWar.View
{
    public static class WaterMaterialFactory
    {
        private static Texture2D surfaceFoam, swell;
        private static int resourceUsers;
        internal static void RetainResources() => resourceUsers++;
        internal static void ReleaseResources()
        {
            if (--resourceUsers == 0) ResetTextures();
        }
        private static Material fallback, runtime, far;

        private static int warmedTiers;

        /// <summary>Warm the selected local tier and its URP pass variants.</summary>
        public static void WarmCurrentTier()
        {
            int tier = WaterQuality.Current;
            int bit = 1 << tier;
            if ((warmedTiers & bit) != 0) return;
            warmedTiers |= bit;
            var variants = new ShaderVariantCollection { name = "Board water warm-up" };
            Shader water = Runtime.shader;
            var keywords = new List<string>();
            if (tier == 1) keywords.Add("_WATER_HIGH");
            // Forward shadows and depth-normal encoding are separate pass variants.
            for (int shadows = 0; shadows < (tier == 1 ? 3 : 1); shadows++)
            {
                var combination = new List<string>(keywords);
                if (shadows > 0) combination.Add(shadows == 1 ? "_MAIN_LIGHT_SHADOWS" : "_MAIN_LIGHT_SHADOWS_CASCADE");
                TryAdd(variants, water, PassType.ScriptableRenderPipeline, combination.ToArray());
            }
            var normals = new List<string>(keywords) { "_GBUFFER_NORMALS_OCT" };
            TryAdd(variants, water, PassType.ScriptableRenderPipeline, normals.ToArray());
            // Far ocean is LightMode SRPDefaultUnlit, which is a different pass type.
            TryAdd(variants, Resources.Load<Shader>("Water/WaterFar"), PassType.ScriptableRenderPipelineDefaultUnlit);
            Shader plinth = Resources.Load<Shader>("Board/NodeWarPlinth");
            TryAdd(variants, plinth, PassType.ScriptableRenderPipeline);
            TryAdd(variants, plinth, PassType.ScriptableRenderPipeline, "_GBUFFER_NORMALS_OCT");
            TryAdd(variants, plinth, PassType.ShadowCaster);
            TryAdd(variants, plinth, PassType.ShadowCaster, "_CASTING_PUNCTUAL_LIGHT_SHADOW");
            variants.WarmUp();
            Release(variants);
        }

        // Warm-up is an optimisation: a variant Unity rejects must never abort building the board.
        private static void TryAdd(ShaderVariantCollection collection, Shader shader, PassType pass, params string[] keywords)
        {
            if (shader == null) return;
            try { collection.Add(new ShaderVariantCollection.ShaderVariant(shader, pass, keywords)); }
            catch (System.ArgumentException e) { Debug.LogWarning($"Skipped water warm-up variant: {e.Message}"); }
        }
        public static Material ForQuality(bool isHigh)
        {
            if (runtime == null)
                runtime = new Material(Shared()) { name = "NodeWarWater runtime", hideFlags = HideFlags.HideAndDontSave };
            else runtime.CopyPropertiesFromMaterial(Shared()); // Keep deliberate bench edits live.
            // CopyPropertiesFromMaterial also copies keywords; always apply the tier afterward.
            if (isHigh) runtime.EnableKeyword("_WATER_HIGH");
            else runtime.DisableKeyword("_WATER_HIGH");
            return runtime;
        }

        public static Material Runtime => runtime != null ? runtime : ForQuality(WaterQuality.IsHigh);

        internal static Material FarMaterial => far != null ? far : Far();

        public static Material Far()
        {
            if (far == null) far = new Material(Resources.Load<Shader>("Water/WaterFar")) { name = "Water far ocean", hideFlags = HideFlags.HideAndDontSave };
            Material source = Runtime;
            far.SetColor("_OceanDeepColor", source.GetColor("_OceanDeepColor"));
            return far;
        }

        public static Material Shared()
        {
            if (fallback != null) return fallback;
            Material asset = Resources.Load<Material>("Water/NodeWarWater");
            Shader shader = Resources.Load<Shader>("Water/NodeWarWater");
            // The bench edits this view-owned tuning copy. Never dirty the imported .mat.
            fallback = asset != null ? new Material(asset) : new Material(shader);
            fallback.name = "NodeWarWater tuning";
            fallback.hideFlags = HideFlags.HideAndDontSave;

            return fallback;
        }

        public static bool NeedsFoam(Material material)
        {
            Texture texture = material.GetTexture("_FoamTex");
            return texture == null || texture == Texture2D.blackTexture || texture.name == "black";
        }

        public static bool NeedsSwell(Material material)
        {
            Texture texture = material.GetTexture("_SwellTex");
            return texture == null || texture == Texture2D.blackTexture || texture.name == "black";
        }

        public static Texture2D SurfaceFoam()
        {
            if (surfaceFoam == null) surfaceFoam = Bake("Water surface foam", FoamNoise.BakeVoronoi(256, 0x71ab, 6, 0.65));
            return surfaceFoam;
        }

        public static Texture2D Swell()
        {
            if (swell == null) swell = Bake("Water swell", FoamNoise.BakeSwell(256, 0x5e19));
            return swell;
        }

        private static Texture2D Bake(string name, byte[] rgba, int size = 256)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixelData(rgba, 0);
            texture.Apply(true, true);
            return texture;
        }

        private static void Release(Object value)
        {
            if (Application.isPlaying) Object.Destroy(value);
            else Object.DestroyImmediate(value);
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTextures()
        {
            resourceUsers = 0;
            if (surfaceFoam != null) Release(surfaceFoam);
            if (swell != null) Release(swell);
            surfaceFoam = swell = null;
            warmedTiers = 0;
            if (fallback != null) Release(fallback);
            fallback = null;
            if (far != null) Release(far);
            far = null;
            if (runtime != null) Release(runtime);
            runtime = null;
        }
    }
}
