# Water strip-down implementation plan

Planning baseline: `b9bbc5ce`. This plan is the only output; no implementation or commit was performed. The owner's latest decision supersedes the original saved-settings migration request: assume saved data is deleted, keep CurrentVersion=8, and add no version step or old-tier mapping.

Owner implementation amendments: delete all macro/detail normal code and properties; retain displaced geometry normals only. Do not add a shader/material consistency test or material csproj copy link. Leave stale material entries untouched.

## 1. Survivors table

This inventory covers water-specific declarations and APIs in the scoped files. Unrelated public APIs in GameSettingsData, SettingsPage, UiRequiredNames, MatchSettingsPanel, LobbyStage and BoardTerrainView remain outside deletion scope. Private resource/bake/mesh/lifecycle implementation supporting the listed survivors remains. Anything else water-specific is deleted, not disabled.

Exactly Low=0 and High=1. Low retains old Medium's surviving behavior; High retains old High's surviving behavior. One local `_WATER_HIGH` selects all shader differences. No public wave-mode picker or feature mask remains.

### Surface shader properties and cbuffer fields

Each row identifies one symbol; the declaration column says whether it survives in Properties, UnityPerMaterial, or both. Texture ST/texel-size uniforms have no explicit Property. This covers every surviving property and cbuffer member.

| Symbol | Declaration | KEEP-list justification |
|---|---|---|
| `_OceanShallowColor` | Properties + cbuffer | Stylised body palette, depth bands, border/body steps and noise |
| `_OceanDeepColor` | Properties + cbuffer | Stylised body palette, depth bands, border/body steps and noise |
| `_LakeShallowColor` | Properties + cbuffer | Stylised body palette, depth bands, border/body steps and noise |
| `_LakeDeepColor` | Properties + cbuffer | Stylised body palette, depth bands, border/body steps and noise |
| `_DeepLakeShallowColor` | Properties + cbuffer | Stylised body palette, depth bands, border/body steps and noise |
| `_DeepLakeDeepColor` | Properties + cbuffer | Stylised body palette, depth bands, border/body steps and noise |
| `_DepthRange` | Properties + cbuffer | Stylised body palette, depth bands, border/body steps and noise |
| `_ColorSteps` | Properties + cbuffer | Stylised body palette, depth bands, border/body steps and noise |
| `_BorderStepWidth` | Properties + cbuffer | Stylised body palette, depth bands, border/body steps and noise |
| `_BorderOceanStep` | Properties + cbuffer | Stylised body palette, depth bands, border/body steps and noise |
| `_BorderLakeStep` | Properties + cbuffer | Stylised body palette, depth bands, border/body steps and noise |
| `_BorderNoise` | Properties + cbuffer | Stylised body palette, depth bands, border/body steps and noise |
| `_BodyStepA` | Properties + cbuffer | Stylised body palette, depth bands, border/body steps and noise |
| `_BodyStepB` | Properties + cbuffer | Stylised body palette, depth bands, border/body steps and noise |
| `_DeepLakeEdge` | Properties + cbuffer | Stylised body palette, depth bands, border/body steps and noise |
| `_FoamTex` | Properties | Single surface foam layer and distortion |
| `_SurfaceFoamTiling` | Properties + cbuffer | Single surface foam layer and distortion |
| `_SurfaceFoamDirection` | Properties + cbuffer | Single surface foam layer and distortion |
| `_SurfaceFoamSpeed` | Properties + cbuffer | Single surface foam layer and distortion |
| `_SurfaceFoamWidth` | Properties + cbuffer | Single surface foam layer and distortion |
| `_SurfaceFoamDistortion` | Properties + cbuffer | Single surface foam layer and distortion |
| `_SurfaceFoamColor` | Properties + cbuffer | Single surface foam layer and distortion |
| `_SwellTex` | Properties | Noise swell, High calm patches and normals |
| `_NormalsScale` | Properties + cbuffer | High single detail sample; speed also drives macro normals |
| `_NormalsSpeed` | Properties + cbuffer | High single detail sample; speed also drives macro normals |
| `_NormalsStrength` | Properties + cbuffer | High single detail sample; speed also drives macro normals |
| `_ShoreFoamWidth` | Properties + cbuffer | Shore foam band and wobble |
| `_ShoreFoamWobble` | Properties + cbuffer | Shore foam band and wobble |
| `_ShoreFoamWobbleScale` | Properties + cbuffer | Shore foam band and wobble |
| `_ShoreFoamColor` | Properties + cbuffer | Shore foam band and wobble |
| `_BodyNoiseAmount` | Properties + cbuffer | Stylised body palette, depth bands, border/body steps and noise |
| `_ShoreNoiseAmount` | Properties + cbuffer | Stylised body palette, depth bands, border/body steps and noise |
| `_SwashDesync` | Properties + cbuffer | Swash lines and wet darkening |
| `_SwashWetStrength` | Properties + cbuffer | Swash lines and wet darkening |
| `_SwashSpeed` | Properties + cbuffer | Swash lines and wet darkening |
| `_SwashRange` | Properties + cbuffer | Swash lines and wet darkening |
| `_SwashWidth` | Properties + cbuffer | Swash lines and wet darkening |
| `_SwashOpacity` | Properties + cbuffer | Swash lines and wet darkening |
| `_SwashColor` | Properties + cbuffer | Swash lines and wet darkening |
| `_WorldToBoard` | Properties + cbuffer | Board scaling, rectangle distance and far-ocean fades |
| `_CellSize` | Properties + cbuffer | Board scaling, rectangle distance and far-ocean fades |
| `_BoardRect` | Properties + cbuffer | Board scaling, rectangle distance and far-ocean fades |
| `_WaveFadeStart` | Properties + cbuffer | Board scaling, rectangle distance and far-ocean fades |
| `_WaveFadeEnd` | Properties + cbuffer | Board scaling, rectangle distance and far-ocean fades |
| `_DetailFadeEnd` | Properties + cbuffer | Board scaling, rectangle distance and far-ocean fades |
| `_WaveA` | Properties + cbuffer | High four Gerstner waves, wind, calm patches, shore damping/cap |
| `_WaveB` | Properties + cbuffer | High four Gerstner waves, wind, calm patches, shore damping/cap |
| `_WaveC` | Properties + cbuffer | High four Gerstner waves, wind, calm patches, shore damping/cap |
| `_WaveD` | Properties + cbuffer | High four Gerstner waves, wind, calm patches, shore damping/cap |
| `_NoiseWaveHeight` | Properties + cbuffer | Low noise swell |
| `_NoiseWaveScale` | Properties + cbuffer | Low noise swell |
| `_NoiseWaveSpeed` | Properties + cbuffer | Low noise swell |
| `_WaveSpeed` | Properties + cbuffer | High four Gerstner waves, wind, calm patches, shore damping/cap |
| `_WindDirection` | Properties + cbuffer | High four Gerstner waves, wind, calm patches, shore damping/cap |
| `_WindSpread` | Properties + cbuffer | High four Gerstner waves, wind, calm patches, shore damping/cap |
| `_WaveSteepnessScale` | Properties + cbuffer | High four Gerstner waves, wind, calm patches, shore damping/cap |
| `_WaveScale` | Properties + cbuffer | High four Gerstner waves, wind, calm patches, shore damping/cap |
| `_ShoreWaveDamping` | Properties + cbuffer | High four Gerstner waves, wind, calm patches, shore damping/cap |
| `_ShoreMaxAmplitude` | Properties + cbuffer | High four Gerstner waves, wind, calm patches, shore damping/cap |
| `_ShoreCalmDistance` | Properties + cbuffer | High four Gerstner waves, wind, calm patches, shore damping/cap |
| `_WaveGroupScale` | Properties + cbuffer | High four Gerstner waves, wind, calm patches, shore damping/cap |
| `_WaveGroupSpeed` | Properties + cbuffer | High four Gerstner waves, wind, calm patches, shore damping/cap |
| `_WaveGroupStrength` | Properties + cbuffer | High four Gerstner waves, wind, calm patches, shore damping/cap |
| `_WaveCalmLow` | Properties + cbuffer | High four Gerstner waves, wind, calm patches, shore damping/cap |
| `_WaveCalmHigh` | Properties + cbuffer | High four Gerstner waves, wind, calm patches, shore damping/cap |
| `_CrestColor` | Properties + cbuffer | Wave crest colour |
| `_CrestStrength` | Properties + cbuffer | Wave crest colour |
| `_CrestThreshold` | Properties + cbuffer | Wave crest colour |
| `_CrestSharpness` | Properties + cbuffer | Wave crest colour |
| `_MacroNormalsScale` | Properties + cbuffer | Both-tier macro normals; see normal-consumer risk |
| `_MacroNormalsStrength` | Properties + cbuffer | Both-tier macro normals; see normal-consumer risk |
| `_ShoreTex` | Properties | Shore field and previous/current transition blend |
| `_ShorePrevTex` | Properties | Shore field and previous/current transition blend |
| `_ShoreBlend` | Properties + cbuffer | Shore field and previous/current transition blend |
| `_ShoreST` | Properties + cbuffer | Shore field and previous/current transition blend |
| `_FoamTex_ST` | cbuffer | Single surface foam layer and distortion |
| `_SwellTex_ST` | cbuffer | Noise swell, High calm patches and normals |
| `_ShoreTex_TexelSize` | cbuffer | Shore field and previous/current transition blend |

Set both shader defaults and shipped material scalars to `_DeepLakeEdge=0.2`, `_BodyStepA=0.65`, `_BodyStepB=0.85`, `_BodyNoiseAmount=0.1`. Retain colour alpha components used as foam/swash overlay strengths. Only output-transparency bookkeeping goes. Wave vectors stay float4 for serialized compatibility; Gerstner uses z/w and derives direction from wind. Keep one identical cbuffer layout across both variants and all three passes.

### Shader inputs, textures, varyings, keywords and passes

| Declaration | KEEP-list justification |
|---|---|
| WaterCore `Attributes.positionOS : POSITION` | Near-water mesh |
| WaterCore `Varyings.positionCS : SV_POSITION` | Rasterization and unconditional dither |
| WaterCore `Varyings.positionWS : TEXCOORD0` | Foam, board distance, swash, High shadows |
| WaterCore `Varyings.normalWS : TEXCOORD1` | Displaced geometry normal and retained normal composition |
| WaterCore `Varyings.shoreUV : TEXCOORD2` | Shore and body sampling |
| WaterCore `Varyings.crest : TEXCOORD3` | Crest tint |
| `TEXTURE2D(_ShoreTex)` / `sampler_ShoreTex` | Current shore field |
| `TEXTURE2D(_ShorePrevTex)` / `sampler_ShorePrevTex` | Transition blend |
| `TEXTURE2D(_FoamTex)` / `sampler_FoamTex` | Single foam layer, noise, wobble |
| `TEXTURE2D(_SwellTex)` / `sampler_SwellTex` | Swell, calm patches, normals |
| `_WATER_HIGH` (new local keyword) | High G4/detail normals/shadows/9-sine versus Low noise/2-sine |
| `_MAIN_LIGHT_SHADOWS` (URP global) | High main-light shadows |
| `_MAIN_LIGHT_SHADOWS_CASCADE` (URP global) | High cascaded shadows |
| `_GBUFFER_NORMALS_OCT` (URP fragment keyword) | DepthNormals encoding |
| UniversalForward / WaterVertex / WaterFragment | Opaque colour; alpha literal 1 |
| DepthOnly / WaterVertex / WaterDepth | Displaced opaque URP depth |
| DepthNormals / WaterVertex / WaterDepthNormals | SSAO geometry normals |
| WaterFar `_OceanDeepColor` Property | Flat far-ocean seam colour |
| WaterFar `_OceanDeepColor` cbuffer member | Flat far-ocean seam colour |
| WaterFar `Attributes.positionOS : POSITION` | Far skirt geometry |
| WaterFar `Varyings.positionCS : SV_POSITION` | Rasterization; no TEXCOORD remains |
| WaterFar FarVertex / FarFragment / SRPDefaultUnlit | Flat unlit colour, alpha 1 |
| Plinth `_WaterY` Property/cbuffer | Underwater darkening relative to surface |

Plinth decision: make the opaque fade **literal 0.3 in NodeWarPlinth.shader**. Remove the `_UnderwaterFade` Property and cbuffer field and substitute `0.3` for `saturate(_UnderwaterFade)` in the underwater expression. This cannot be overridden by stale material entries. No C# setter or renderer fade registry remains. Other plinth shader declarations are unchanged and outside this water-only inventory.

Use `#pragma multi_compile_local _ _WATER_HIGH` in each water pass. Both variants are selected at runtime even if no authored material carries High; multi_compile_local retains both better than shader_feature_local. Static specialization removes the unused wave path, detail texture instructions and distortion arithmetic on Low; dynamic_branch retains both paths and their register/resource burden. Never set this keyword globally. Keep URP shadow keywords only in Forward and the oct keyword only in DepthNormals. There are two local tier variants, not two total programs after URP variant axes.

### C# water-facing public API

Replace the WaterFeatures type in its existing file with a pure readonly `WaterTierSettings` value. No new Unity script or .meta is needed. Delete GraphicsFeature and WaterWaveBounds. `For(int tier)` returns High only for 1, otherwise Low; external inputs are normalized first. Two immutable preset values centralize renderer and mesh budgets. No record stores flags, wave counts, distortion quality or normal sample counts.

| Public member after change | KEEP-list justification |
|---|---|
| `WaterTierSettings.For(int tier)` | Two immutable preset values |
| `WaterTierSettings.IsHigh` | Single tier distinction |
| `WaterTierSettings.RenderScale` | Low .8 / High 1 |
| `WaterTierSettings.MsaaSamples` | Low 1 / High 2 |
| `WaterTierSettings.Padding` | Low 6 / High 10 |
| `WaterTierSettings.MinSubdivisions` | Low 3 / High 6 |
| `WaterTierSettings.WorldToBoard(float cellSize)` | Existing 6f/cellSize scaling |
| `WaterTierSettings.Subdivisions(bool isHigh,float waveScale=1f,float cellSize=6f)` | Noise or four-wave density formula |
| `WaterTierSettings.SubdivisionsFor(int tier,float waveScale=1f,float cellSize=6f)` | Density with tier minimum |
| `WaterQuality.Override` | -1 follows profile; overrides only 0/1 |
| `WaterQuality.Current` | Normalized index 0/1 |
| `WaterQuality.IsHigh` (new) | Replaces water feature checks |
| `WaterQuality.SelectOverride(int tier)` | Clamp to -1..1, apply; no capture |
| `WaterQuality.Apply()` | Single refresh coordinator |
| `WaterMaterialFactory.WarmCurrentTier()` | Selected local variant and URP passes |
| `WaterMaterialFactory.ForQuality(bool isHigh)` | Copy tuning state and set local keyword every time |
| `WaterMaterialFactory.Runtime` | Shared runtime water material |
| `WaterMaterialFactory.Far()` | Shared flat material; sync one colour |
| `WaterMaterialFactory.Shared()` | View-owned tuning material |
| `WaterMaterialFactory.NeedsFoam(Material material)` (simplified) | Only _FoamTex slot remains |
| `WaterMaterialFactory.NeedsSwell(Material material)` | Swell fallback |
| `WaterMaterialFactory.SurfaceFoam()` | Generated single-layer foam |
| `WaterMaterialFactory.Swell()` | Generated swell |
| `WaterSurfaceView.LastBakeMs` | Shore bake diagnostic |
| `WaterSurfaceView.LastUploadMs` | Shore upload diagnostic |
| `WaterSurfaceView.LastMeshMs` | Mesh diagnostic |
| `WaterSurfaceView.LastBakePath` | Full/incremental diagnostic |
| `WaterSurfaceView.PlacementTimings` | Bake/upload/mesh only |
| `WaterSurfaceView.Initialize(int columns,int rowCount,float cellScale,float y,int skirtCells=40,ShoreRectangle[] landRectangles=null)` | Board/lobby resources; no reflectionLayers argument |
| `WaterSurfaceView.SetTerrain(TerrainType[] resolved,bool fullRebake=false)` | Shore publication |
| `WaterSurfaceView.SetLandRectangles(ShoreRectangle[] next)` | Exact moving lobby shores |
| `WaterMeshBuilder.SubdivisionsForTier(int tier,float waveScale=1f,float cellSize=6f)` | Existing wrapper delegates to preset |
| `WaterMeshBuilder.Build(...)` | Full-grid near mesh and shared-edge far skirt |
| `GraphicsTierRenderer.UseFsr` | Optional Low FSR |
| `GraphicsTierRenderer.FsrSharpness` | FSR tuning |
| `GraphicsTierRenderer.Apply(int tier)` | Runtime URP copy, authored shadow distance |
| `PlinthFactory(Color topColor,float waterY)` | Existing plinth constructor |
| `PlinthFactory.Create(...)` | Board plinths |
| `PlinthFactory.CreateBlock(...)` | Lobby rectangular plinths |
| `PlinthFactory.Dispose()` | Resource teardown |
| `BoardVisualsBench.ReplayDraft()` | Visual harness |
| `GameSettingsData.CurrentVersion` | Remains 8 |
| `GameSettingsData.GraphicsQualityCount` | Exactly 2 |
| `GameSettingsData.DefaultGraphicsQuality` | Mobile 0 / desktop 1 |
| `GameSettingsData.graphicsQuality` | Only stored graphics choice |
| `GameSettingsData.CreateDefault()` | New defaults, no custom fields |
| `GameSettingsData.Normalized(...)` | Existing unrelated normalization plus quality clamp |
| `GameSettingsData.Differ(...)` | Quality comparison, no custom fields |
| `GameSettingsData.WithGraphicsQuality(...)` | Normalize then clamp/assign |
| `GameSettingsData.NextGraphicsQuality(int current)` | Two-tier cycle |
| `GameSettingsData.GraphicsQualityLabel(int quality)` | Low/High names |
| `UiRequiredNames.Settings.SettingsGraphics` | Tier label lookup |
| `UiRequiredNames.Settings.SettingsRowGraphics` | Tier cycle row |
| `UiRequiredNames.Settings.All` | Keep unrelated names and tier row; prune deleted children |
| `UiRequiredNames.MatchSettings.HudSettingsGraphics` | Match tier label |
| `UiRequiredNames.MatchSettings.HudSettingsRowGraphics` | Match tier cycle |

GraphicsQualityNames remains private, exactly {"Low","High"}. SettingsPage, MatchSettingsPanel and LobbyStage retain their unrelated APIs. RecreateRuntime becomes private or is inlined; RetainResources/ReleaseResources and RefreshActive stay internal. Delete RefreshAll; update its external callers in section 2.

### Check-only API inventory (unchanged)

| Public member | KEEP-list justification |
|---|---|
| `ShoreRectangle.minX` | Exact rectangle shore |
| `ShoreRectangle.minZ` | Exact rectangle shore |
| `ShoreRectangle.maxX` | Exact rectangle shore |
| `ShoreRectangle.maxZ` | Exact rectangle shore |
| `ShoreRectangle(...)` | Rectangle construction |
| `ShoreRectangle.Equals(ShoreRectangle)` | Change detection |
| `ShoreFieldData.width` | Shore upload |
| `ShoreFieldData.height` | Shore upload |
| `ShoreFieldData.rgba` | Packed distance/body data, not transparency |
| `ShoreFieldData.originX` | Shore mapping |
| `ShoreFieldData.originZ` | Shore mapping |
| `ShoreFieldData.worldPerTexel` | Shore mapping |
| `ShoreField.WaterBodyOf(TerrainType)` | Palette categories |
| `ShoreField.Bake(...)` | Shore generation |
| `ShoreField.Workspace.Field` | Reusable shore data |
| `ShoreField.Workspace(...)` | Reusable baker |
| `ShoreField.Workspace.Bake(...)` | Full bake |
| `ShoreField.Workspace.SetRectangles(...)` | Lobby moving rectangles |
| `ShoreField.Workspace.TryAddLand(...)` | Incremental bake |
| `FoamNoise.BakeVoronoi(...)` | Surface foam |
| `FoamNoise.Voronoi(...)` | Surface foam |
| `FoamNoise.DerivativeRange` | Swell gradient encoding |
| `FoamNoise.BakeSwell(...)` | Noise swell, calm patches, normals |
| `FoamNoise.Warped(...)` | Existing tested periodic utility; check-only file |
| `FoamNoise.Fbm(...)` | Shore phase/foam generation |
| `LobbyLandBounds.minX` | Lobby water extent |
| `LobbyLandBounds.minZ` | Lobby water extent |
| `LobbyLandBounds.maxX` | Lobby water extent |
| `LobbyLandBounds.maxZ` | Lobby water extent |
| `LobbyLandBounds(...)` | Lobby footprints |
| `LobbyWaterGridData.cols` | Lobby mesh |
| `LobbyWaterGridData.rows` | Lobby mesh |
| `LobbyWaterGridData.originX` | Lobby placement |
| `LobbyWaterGridData.originZ` | Lobby placement |
| `LobbyWaterGridData.cellSize` | Scaling |
| `LobbyWaterGridData.terrain` | Ocean/land grid |
| `LobbyWaterGrid.Build(...)` | Footprint and camera-shot extent |

## 2. Deletions, per file

Locations refer to the planning baseline; quoted anchors, rather than shifted line numbers, are authoritative. Paths below are relative to the root. Delete empty wrappers and obsolete explanatory comments along with their bodies. Do not replace removed features with false switches.

### Assets/Resources/Water/NodeWarWater.shader

Delete these exact Properties declarations (each name uniquely anchors its full line):

- `_HorizonColor`, `_HorizonDistance`.
- `_Smoothness`, `_Hardness`, `_GlintElevation`, `_GlintFollowCamera`, `_GlintStrength`, `_SpecularColor`.
- `_SrcBlend`, `_DstBlend`, `_ZWrite`, `_ShallowAlpha`, `_ClearDepth`, `_FloorDepth`.
- `_ReflectionStrength`, `_ReflectionMin`, `_ReflectionSteps`.
- `_FoamDistortionQuality`, `_DetailNormalSamples`: tier specialization replaces both hidden runtime floats.

Delete `#define _REFLECTION_PROBE_BOX_PROJECTION 1`. Delete `Blend [_SrcBlend] [_DstBlend]` and `ZWrite [_ZWrite]` from Forward. Existing SubShader `ZWrite On` suffices; opaque default blending suffices (no need to write Blend One Zero). Keep Opaque/Geometry tags permanently.

In **each** of UniversalForward, DepthOnly and DepthNormals delete:

- `#pragma multi_compile_local _ _WATER_LITE`.
- `#pragma multi_compile _ _WATER_WAVES_NOISE _WATER_WAVES_2 _WATER_WAVES_4`.
- All twelve `#pragma dynamic_branch` lines: `_WATER_TRANSPARENCY`, `_WATER_SURFACE_FOAM_DISTORTION`, `_WATER_HORIZON_FRESNEL`, `_WATER_SPECULAR`, `_WATER_SHADOWS`, `_WATER_DETAIL_NORMALS`, `_WATER_MACRO_NORMALS`, `_WATER_REFLECTIONS`, `_WATER_CREST_COLOUR`, `_WATER_LAPPING_LINES`, `_WATER_SECOND_FOAM_LAYER`, `_WATER_DITHER`.

Replace with one `#pragma multi_compile_local _ _WATER_HIGH` per pass. Retain target 3.5, entry points and existing pass-specific URP pragmas. Change the four tuned defaults as specified in section 1.

### Assets/Resources/Water/WaterCore.hlsl

Delete the cbuffer symbols listed for removed properties above wherever present; split comma declarations to preserve their surviving siblings. `_FloorDepth` and blend/ZWrite properties have no matching core fields. Delete Varyings `half3 farOcean : TEXCOORD4` and `half horizonWeight : TEXCOORD5`; do not replace either.

WaterVertex:

- Delete outer `#if !defined(_WATER_LITE) && (defined(_WATER_WAVES_NOISE) || defined(_WATER_WAVES_2) || defined(_WATER_WAVES_4))` and its closing directive: displacement always runs.
- Replace `_WATER_WAVES_NOISE` condition with `#if !defined(_WATER_HIGH)`; its else is the only Gerstner branch. Retain common shore sample/blend, damping, WaveFade and shore cap in both paths exactly as old Medium/High did. KEEP list does not authorize dropping Low's existing damping/cap.
- Fold both `_WATER_WAVES_4` blocks unconditionally into the High branch: amplitudeSum/steepnessSum include A/B/C/D, and all four Gerstner calls execute. No two-wave base or waves-off default remains.
- Delete the entire seam-fresnel block from `// Same seam formula as WaterFar` through `output.horizonWeight = farWeight;`, including viewDir/geometricNormal/farWeight and output.farOcean assignment. Preserve position/normal/clip outputs.

WaterNormal:

- Delete its `_WATER_LITE` outer guard.
- Unwrap `if (_WATER_MACRO_NORMALS)` to execute macro sampling unconditionally.
- Replace `if (_WATER_DETAIL_NORMALS)` with `#if defined(_WATER_HIGH)`.
- Delete the whole `if (_DetailNormalSamples > 1)` block, including second sample/second-normal composition. Keep the first detail sample and tangent-space composition. See section 7: after the removals this function has no visible forward colour consumer; preserve the owner-required normal code, do not silently add diffuse lighting or texture normals to SSAO.

DistortFoam:

- Delete lite `return uv` path and `if (!_WATER_SURFACE_FOAM_DISTORTION) return uv`.
- Replace `if (_FoamDistortionQuality <= 2)` with compile-time Low branch; its existing two sine expressions return there. Put the existing nine-sine code in High's branch. No quality scalar or dynamic tier branch remains.

WaterFragment:

- Delete entire `_WATER_SECOND_FOAM_LAYER` block from rotated second-layer UV through coverage max; noise remains first foam.g.
- Delete `half alpha = 1`, transparency block, `alpha = lerp(alpha,1,deepBlend)`, every `alpha = max(...)` after foam/swash/glints, final alpha lerp, and return alpha reference. Return `half4(color, 1)`.
- Remove `_WATER_CREST_COLOUR &&` from the crest condition, retain deepBlend/outside-distance guards, crest math and tint. Remove the comment claiming glints carry the remaining wave read.
- Keep normal composition function and its inputs; remove dead local `half3 normal = WaterNormal(...)` and `half3 view = GetWorldSpaceNormalizeViewDir(...)` from Forward once their consumers are deleted. A dead call does not preserve a rendered effect.
- Delete the complete `if (_WATER_HORIZON_FRESNEL || _WATER_REFLECTIONS)` block including fresnel, reflection weight, GlossyEnvironmentReflection, reflection luminance quantization, horizon blend, and Custom comment. Delete the associated `#else color = lerp(color,_HorizonColor.rgb,input.horizonWeight)` lite branch and obsolete outer lite guards.
- Unwrap `if (_WATER_LAPPING_LINES)` into unconditional swash/wet code; preserve colour-strength alpha components.
- Replace `if (_WATER_SHADOWS)` with High compile-time guard. Keep shadow scalar scoped inside it, MainLightRealtimeShadow/TransformWorldToShadowCoord and tint. No shadow scalar is needed on Low.
- Delete entire `if (_WATER_SPECULAR)` block from GetMainLight through specular alpha update, including camera-forward light construction, half direction, smooth/hard specular and glint-light clamp.
- Unwrap `if (_WATER_DITHER)`; dither always runs.
- Collapse `float normalFade = DetailFade(...)` plus `half detailFade = normalFade` to one `half detailFade = DetailFade(...)` after the normal call is removed.
- Replace final `color = lerp(input.farOcean, color, detailFade)` with `color = lerp(_OceanDeepColor.rgb, color, detailFade)`. Update convergence comment to surviving foam/shadows/dither only.

Keep Shore(), FoamOverlay(), FoamLine(), rotation/scroll helpers, OutsideBoard, WaveFade, DetailFade, both displacement formulas, WaterDepth and WaterDepthNormals. Keep geometry normals in DepthNormals, including oct encoding. Do not confuse packed shore A with transparency: it remains necessary body-distance data. Lighting.hlsl still supplies shadow and normal packing support; delete only imports demonstrated unused by shader compilation.

### Assets/Resources/Water/WaterFar.shader

Delete Properties/cbuffer members `_HorizonColor`, `_HorizonDistance`, `_ReflectionMin`, `_ReflectionStrength`, `_HorizonEnabled`. Delete `Varyings.farOcean : TEXCOORD0` and all of FarVertex's fresnel and palette lerp. Vertex only transforms position; fragment returns `half4(_OceanDeepColor.rgb,1)`. Keep Opaque/Geometry, ZWrite On, Cull Back and Core.hlsl.

### Whole file deletion

Delete `Assets/Resources/Water/WaterFloor.shader` **and** `Assets/Resources/Water/WaterFloor.shader.meta`. No other water shader/material/meta is deleted. Never hand-edit meta content. Remove runtime references and warm-up entry in the same finished step.

### Assets/Resources/Water/NodeWarWater.mat

Only change the four scalar lines to section 1's values; `_DeepLakeEdge: 0.2` is already correct and should stay. Do not touch GUIDs/fileIDs, texture references, shader reference, render queue or tags.

Recommendation under the scalar-line-only constraint: **leave stale removed-property entries for Unity to drop on a later material save**. They are inert because neither the shader nor C# reads them. This is a deliberate asset-serialization exception to deletion of source traces, not permission to retain feature code. Stale entries include `_ClearDepth`, `_DetailNormalSamples`, `_DstBlend`, `_FloorDepth`, `_FoamDistortionQuality`, `_GlintElevation`, `_GlintFollowCamera`, `_GlintStrength`, `_Hardness`, `_HorizonDistance`, `_ReflectionMin`, `_ReflectionSteps`, `_ReflectionStrength`, `_ShallowAlpha`, `_Smoothness`, `_SrcBlend`, `_ZWrite`, `_HorizonColor`, `_SpecularColor`; `_ShoreFoamMin` is already stale and can go on that editor save too. Do not manually delete YAML blocks as part of this task. Confirm the Editor actually prunes saved properties; do not assume opening the inspector removes them.

### Assets/Resources/Board/NodeWarPlinth.shader

Remove `_UnderwaterFade("Underwater fade", Float) = 0.3`, `float _UnderwaterFade;` and replace the use in `float underwater = ... * saturate(_UnderwaterFade);` with literal `0.3`. Preserve `_WaterY`, underwater depth division by 0.3, palette and all passes. DistrictPlinth.mat currently stores `_UnderwaterFade: 0.3`; leave that inert entry for Editor cleanup, no need to edit that material.

### Assets/Scripts/Game/View/Water/WaterFeatures.cs

Delete `using System;` only if the replacement uses fully qualified System.Math (otherwise keep). Delete entire `[Flags] public enum GraphicsFeature`, every bit and retired-bit comment, and WaterFeatures' `All`, Medium/High masks, FeaturesFor, WavesFor, PaddingFor, WaveName, NormalizeWaves, NextWaves. Replace only scaling/density/preset responsibilities with section 1's WaterTierSettings. Delete the second namespace block containing all of WaterWaveBounds (Amplitude, MaxTrough): its only runtime consumer is the deleted floor positioning, and its other references are floor tests.

New density math must retain the existing formula, specialized without removed modes:

```csharp
WorldToBoard(cellSize) => 6f / cellSize;
Subdivisions(isHigh, waveScale, cellSize) => !isHigh ? 3
    : (int)System.Math.Ceiling(4 * cellSize * WorldToBoard(cellSize)
        / (4.248f * System.Math.Max(0.25f, waveScale)));
SubdivisionsFor(tier, waveScale, cellSize) =>
    System.Math.Max(For(tier).MinSubdivisions,
        Subdivisions(For(tier).IsHigh, waveScale, cellSize));
```

Low minimum 3; High minimum 6. At waveScale=1 High=6; at .6 High=10; at .25 High=23. Do not accidentally use 6.876 (retired G2 shortest wavelength).

### Assets/Scripts/Game/View/Water/WaterQuality.cs

Delete CustomFeatures/CustomWaves, flags/keywords arrays, Features, Waves, Has(GraphicsFeature), SelectOverride's Custom capture, global SetKeyword helper and every old keyword call. Remove BlendMode/RenderQueue import usage, blend/ZWrite floats, queue/tag switching, _Hardness/_FoamDistortionQuality/_DetailNormalSamples setters and ApplyTransparency call. ResetOverride only resets Override=-1.

Current follows normalized settings or clamps an override to 0..1; Settings is read through the profile's normalization boundary or explicitly GameSettingsData.Normalized before reading. IsHigh is `Current == 1`. Apply obtains one snapshot (tier and preset), applies GraphicsTierRenderer, asks ForQuality(preset.IsHigh) to copy tuning/apply keyword, syncs Far once, warms once, then calls RefreshActive. Do not recurse through RefreshAll. No caching may suppress live bench tuning updates.

### Assets/Scripts/Game/View/Water/WaterMaterialFactory.cs

Delete runtimeFeatures/runtimeWaves/runtimeTier cache keys. Replace ForQuality(int features,int waves,int tier) with ForQuality(bool isHigh); keep one runtime material allocation until resource teardown, CopyPropertiesFromMaterial(Shared()) on each apply, then explicitly set/clear the local _WATER_HIGH keyword **after** copying. A copy can overwrite keyword state. Runtime's lazy path must use the same tier initialization, never expose an unconfigured High material as Low by accident.

WarmCurrentTier: delete `mode = ...`, waves-off/lite mode -1 handling and old keyword list construction; use tier index 0/1 or a two-bit warmed mask. Low list is empty, High list contains only `_WATER_HIGH`. Keep selected-tier base SRP variant, URP shadow alternatives (needed on High), and oct normals alternative. Low need not warm main-shadow combinations because its water code has no shadow sample; keep base depth/forward coverage. Keep far and plinth warm-up, remove `Resources.Load<Shader>("Water/WaterFloor")` TryAdd. Preserve TryAdd's null/ArgumentException handling, warm collection release and reset behavior. With ShaderVariantCollection's pass-type granularity, verify actual pass coverage in Editor rather than assuming each TryAdd identifies a named pass.

Far(): remove every SetColor/SetFloat except `_OceanDeepColor` synchronization from Runtime. No horizon/reflection data remains.

Shared(): delete the entire `if (asset != null)` runtime legacy-default migration block, including defaults Material creation, MigrateFloat/MigrateWave local functions, previousDeepLake loop and Release(defaults). The checked-in material already has the intended surviving wave/swash/palette values, and the four new tuned scalars are updated in that asset directly. No runtime migration should override deliberate tuning; when the asset is absent, shader defaults supply all values. Preserve cloning, names/hideFlags, textures and fallback load behavior.

NeedsFoam(): remove slot string parameter; read `_FoamTex` directly, updating the sole call in WaterSurfaceView. Preserve NeedsSwell and procedural texture generation/ownership. ResetTextures deletes cache-key reset, resets two-tier warm mask, and releases existing resources normally. RecreateRuntime no longer needs public visibility or tier-triggered material recreation.

### Assets/Scripts/Game/View/Water/WaterSurfaceView.cs

Delete ProbeMarker, GlintStrengthOverride and its comment, LastProbeMs, probe segment in PlacementTimings, probe member in chained timing reset. Delete all fields `reflectionProbe`, `probeDirty`, `probeNotBefore`, `lastProbeAt`, `probeRenderId`, `reflectionLayers`, `floorY`, `floorMesh`, `floorMaterial`, `floorRenderer`.

Delete entire methods UpdateFloorPosition, RefreshFloor, RefreshProbe, SubmitProbe and LateUpdate. Delete all their calls in RefreshQuality/Initialize, both probeDirty/probeNotBefore assignment pairs in SetTerrain and SetLandRectangles, and Release(floorMesh)/Release(floorMaterial) in OnDestroy. Delete ApplyProperties' GlintStrengthOverride setter and entire `if (floorRenderer != null)` property-copy block. Remove Initialize's reflectionLayers parameter/assignment and rewrite probe-only layer comments. Keep assignment from Default to Water if needed by existing camera masks; lobby explicitly chooses Water. Keep boardView: PollBake still uses ShoreReady, unrelated to probe settling.

Delete public RefreshAll forwarding alias. RefreshActive stays internal and iterates active views. RefreshQuality uses centralized padding/subdivisions, `receiveShadows=WaterQuality.IsHigh`, and existing material array; no probe/floor calls or warm-up per view. Initialize follows the same setup once the renderer exists. Preserve OnEnable registry, terrain snapshots, async bake single-owner/fault/stale-result handling, 0.4s crossfade, ReducedMotion, shore texture format/channel semantics, mesh bounds, sorting, disabled shadow casting and teardown fence. Move `WaterQuality.Apply()` before initial subdivision read so the scale is from freshly copied tuning; avoid the current double subdivision/setup work. Do not access uncreated properties or renderer during OnEnable.

ApplyProperties retains Clear, current/previous texture binding, blend, ShoreST, BoardRect, CellSize, WorldToBoard, per-view wave/detail fade endpoints, fallback foam/swell and SetPropertyBlock. Its block is private to the view; Clear is correct. Do not strip foam colour alpha just because surface output alpha is constant.

### Assets/Scripts/Game/View/Water/WaterMeshBuilder.cs

Change only SubdivisionsForTier's delegation to WaterTierSettings.SubdivisionsFor. Build and near/far indices remain: padding/subdivision minima are not a reason to rewrite proven mesh topology. All existing geometry validation survives.

### Assets/Scripts/Game/View/GraphicsTierRenderer.cs

Delete `int budget = tier == 4 ? 2 : tier` and all four-tier budget ternaries. Read `WaterTierSettings.For(tier)` once. Assign RenderScale and MsaaSamples from it; always assign authoredShadowDistance. FSR iff !IsHigh && UseFsr, otherwise Auto; preserve fsrOverrideSharpness/fsrSharpness. Preserve originalQualityAsset, one runtime clone, HDR/renderer features, teardown and editor callbacks. No zero shadowDistance on Low and no MSAA 4 path.

### Assets/Scripts/Game/View/PlinthFactory.cs

Delete active list, ApplyTransparency, SetUnderwaterFade, renderers registry and fadeProperties block. Delete constructor's active.Add/ApplyTransparency, Create's _UnderwaterFade assignment and renderers.Add, Dispose's active.Remove. Keep _WaterY property assignment via MPB, GetPropertyBlock/SetPropertyBlock, all geometry/resource ownership and other renderer settings. Do not replace removed switching with another setter: shader literal owns 0.3.

### Assets/Scripts/Game/Debug/BoardVisualsBench.cs

Change serialized Range(-1,4) to Range(-1,1). Replace both five-name arrays (static field and local in OnGUI) with one used {"Low","High"} array. Delete waveModes. Delete Waves label and entire waves-button row (Off/Noise/G2/G4); delete all twelve FeatureToggle calls, FeatureToggle method and SelectCustom method. Delete sliders referencing `_ShallowAlpha`, `_ClearDepth`, `_ReflectionMin`, `_ReflectionStrength`, `_Smoothness`, `_GlintStrength`, `_GlintElevation`, `_GlintFollowCamera`. No slider for _Hardness exists here; do not add one. Keep sliders for surviving properties, including body tuning, shore foam, distortion and swash, plus alpha-strength sliders for foam colours. Keep FSR controls with label `FSR upscaling (Low)`. Keep replay/pause/timing/step controls. OnDestroy's RefreshAll call becomes WaterQuality.Apply after resetting Override; MaterialSlider and ResetMaterial still Apply so tuning remains live.

### Assets/Scripts/Lobby/Stage/LobbyStage.cs and LobbyWaterGrid.cs

LobbyStage: delete `private const float LobbyGlintStrength = 0.06f` and `water.GlintStrengthOverride = LobbyGlintStrength`. Delete named `reflectionLayers: 1 << StageLayer` argument in RebuildWater; preserve landRectangles, skirtCells=80, Water layer and camera culling. Rewrite probe-only comment above ocean.layer. No lobby-specific waves-off assignment exists in the inspected callers: the stage simply follows WaterQuality. Low now animates noise swell and High G4. LobbyWaterGrid and LobbyWaterGridTests are unchanged: they have no quality/wave-mode dependency and preserve expanded camera-shot extent.

### Assets/Scripts/Lobby/Data/GameSettingsData.cs

Implement section 4. Delete graphicsFeatures and waterWaves fields, their comments, CreateDefault assignments, Normalized result assignments, Differ clauses, all custom capture in WithGraphicsQuality, and the entire `if (source.version < 8)` seeding block. Delete `if (source.version < 7) source.graphicsQuality = DefaultGraphicsQuality` as it affects no other field and exists solely for obsolete graphics migration. Remove all View.WaterFeatures references. Keep CurrentVersion=8 and unrelated pre-v7 migration steps exactly as before. Update graphics field comment and version-history prose so they do not advertise a custom feature matrix; no v9 entry.

### Assets/UI/Scripts/SettingsPage.cs

Delete fields wavesLabel, graphicsDetails, graphicsToggles, graphicsFlags. Delete constructor block from `graphicsDetails = ...GraphicsDetails...` through the loop binding GraphicsRows/GraphicsToggles, including wavesLabel query and wavesRow click handler. Delete RenderGraphicsDetails() and its call in UpdateGraphicsLabel. Delete Capture's entire `if (graphicsIndex == 4)` loop. Keep graphicsLabel, graphicsIndex, CycleGraphics, UpdateGraphicsLabel and graphics capture. Existing cycle delegates to GameSettingsData and saves/applies normally.

### Assets/UI/Layouts/SettingsPage.uxml

Delete the whole balanced `<engine:VisualElement name="graphics-details" ...>` subtree, including waves row and all feature switches. Preserve preceding settings-row-graphics/settings-graphics (High placeholder is valid desktop text; Load overrides it on mobile), following controls and all unrelated settings.

### Assets/UI/Scripts/UiRequiredNames.cs

In Settings class delete GraphicsDetails, SettingsWaves, SettingsRowWaves, GraphicsToggles, GraphicsRows; delete both GraphicsX/GraphicsRowX constants for each suffix Transparency, SurfaceFoamDistortion, HorizonFresnel, Specular, CrestColour, Dither, Shadows, DetailNormals, MacroNormals, Reflections, LappingLines, SecondFoamLayer. Remove those same names from Settings.All. Keep SettingsGraphics/SettingsRowGraphics and MatchSettings's tier names; these are not custom controls.

### Assets/UI/Scripts/Gameplay/MatchSettingsPanel.cs

No structural change required. Existing CycleGraphics uses WithGraphicsQuality + NextGraphicsQuality; UpdateGraphicsLabel uses GraphicsQualityLabel. Both now cycle 0->1->0. Preserve persistence and Changed behavior. Verify in Editor; no custom rows exist here to delete.

### Additional files justified by references

- `Assets/Scripts/Lobby/PlayerProfile.cs:126`: replace sole external `WaterSurfaceView.RefreshAll()` with `WaterQuality.Apply()`. Required to remove redundant forwarding alias; do not otherwise modify profile persistence.
- `Assets/Scripts/Game/View/BoardTerrainView.cs:182`: delete entire `public bool PlinthsSettled { get ... }` property. Its sole consumer is deleted WaterSurfaceView.LateUpdate. Keep adjacent ShoreReady and all rise/emergence code, used by PollBake. This removes a probe-only API.
- `Assets/Resources/Board/DistrictPlinth.mat`: read-only check found `_UnderwaterFade: 0.3`; leave inert entry, shader literal wins. No planned tracked edit.
- `Assets/Scripts/Game/View/Outline/OutlineMaskPass.cs`: check-only evidence at lines 133/198-230: outline uses its own depth attachment, not camera depth or water DepthNormals. No edit.
- `Assets/Settings/PC_Renderer.asset` and `Mobile_Renderer.asset`: check-only renderer evidence. PC has active ScreenSpaceAmbientOcclusion; no manual asset edits. Verify depth use in Editor.
- `Assets/Scripts/Game/View/Water/ShoreField.cs`, `FoamNoise.cs`: checked channel/scale and API responsibilities; leave unchanged. FoamNoise.Warped currently serves periodic-noise tests, not any removed experimental switch; do not broaden into a noise-library cleanup.

No Simulation files, especially ShoalPath.cs, are in scope. No scenes, prefabs or meta content may be hand-edited.

### Test projects and documentation

Test changes are enumerated in section 5. In NodeWar.Lobby.Tests.csproj delete the exact Compile link to `../../Assets/Scripts/Game/View/Water/WaterFeatures.cs` (Link="View/Water/WaterFeatures.cs") once GameSettingsData/tests no longer depend on it. View.Tests keeps its same link because WaterTierSettings lives in that existing file; update its descriptive name only if needed, not the file's .meta.

Stale documentation lines found by scoped `rg -n -i 'water|gerstner|graphicsquality|graphics quality' docs`:

| File:line | Stale text/required replacement |
|---|---|
| docs/systems/input.md:39 | Five tiers, Custom feature mask/wave picker, WithGraphicsQuality seeding, Medium mobile default: replace with Low/High, mobile Low/desktop High, no custom fields or graphics migration |
| docs/systems/lobby-ui.md:158 | Five-tier cycle and custom rows: replace with two-tier live refresh |
| docs/systems/lobby-ui.md:181 | Walls below floor / probes render stage land only: remove floor/probe claims; preserve rectangular shores, Water layer camera visibility and ownership |
| docs/systems/world-view.md:66 | `floor clearance` in six-unit normalization sentence: remove floor reference |
| docs/systems/world-view.md:68 | Entire WaterFeatures tier/wave/lite/sheen/probe matrix: replace with two tiers, unconditional survivors, High-only differences, opaque water; retain runtime URP/HDR and DepthNormals facts |
| docs/systems/world-view.md:69 | `renderer blocks hold water height/fade`: height only; fade is shader literal |
| docs/systems/world-view.md:71 | `probe-submission` in timing diagnostics: remove; keep bake/upload/mesh/worst frame |
| docs/systems/match-ui.md:75 | Five-tier graphics cycle: replace with Low/High |

Other hits (docs/game.md:32 terrain/water gameplay and docs/design-history/lobby-mockup.html:559 Pier water-node text) concern gameplay, not removed renderer features; leave them. Do not add line-number references inside system cards. No verified/verified_at_commit stamping in this planning task or as an automatic claim in this plan. Future documentation edits must respect budgets and explicitly re-read against actual implementation.

## 3. Refactors after deletion

| Before shape | After shape | Why safe / limits |
|---|---|---|
| Three passes each repeat 14 water keyword pragmas | One identical `_WATER_HIGH` pragma per pass; retain pass-specific URP axes | Deletes the feature matrix without a new include file. Three single lines are clearer than a separate include_with_pragmas asset plus meta. Keep shared function/cbuffer HLSLINCLUDE. Do not put ordinary pragma text into an include and assume Unity imports it. |
| Integer waves mode combined with tier across WaterFeatures/WaterQuality/mesh/renderer | One immutable per-tier record and IsHigh; one specialized density formula | No independently variable mode remains. Low always noise/3-min/6-padding/.8/1-MSAA; High always G4/6-min/10-padding/1/2-MSAA. Distortion/detail/shadows derive directly from the same bool, no duplicated settings fields. |
| ForQuality recreates material on feature/wave/tier cache changes; Apply mutates it afterward | One runtime material; copy Shared each Apply, then set one local keyword | All render states are fixed opaque, so tier changes no longer require material reallocation. Refresh views even when the tier is unchanged because bench edits can change waveScale and colours. Preserve resource lifetime and fallback texture behavior. |
| WaterQuality.Apply -> RefreshAll wrapper -> Apply in external paths; repeated Far and warm-up per view | Public Apply coordinates renderer, material, far sync and warm-up once; internal RefreshActive updates view geometry/MPB | Remove only the forwarding API; update PlayerProfile and bench teardown together. Registry iteration must never call Apply again. OnEnable can register an uninitialized view; RefreshQuality must still early-return when renderer is null. |
| Initialize duplicates material/shadow/probe/floor/mesh setup from RefreshQuality | Initialize creates resources, renderer and MPB, then calls common per-view RefreshQuality for surviving setup | Keep Initialize's sorting/shadow-casting and terrain workspace construction. Ensure initial subdivisions and Padding are established once; RebuildMesh only if terrain exists and requested geometry changes. No general lifecycle abstraction is needed. |
| Three Scroll+RotateNoise paired swell reads: Low waves and High calm-patch sampling | A small `SampleSwellPairLod(float2 uv,float speed,out float4 a,out float4 b)` helper with the exact two directions, rotation, golden scale and ST transforms | These two vertex sites really match and both require explicit LOD 0. Low needs height plus derivatives; High uses average R. Keep normalization (sum-minus-one vs average) in callers. Do not force macro/detail samples into this helper: their speeds/directions and implicit-derivative fragment reads differ. Shader-source assertion tests must follow semantic formulas after helper extraction. |
| Fragment Shore() repeats current/previous categorical body correction; vertex repeats only raw R blend | Keep vertex LOD0 R sample+blend and fragment Shore() separate; optionally name the vertex helper only if reused | They are intentionally different: fragment corrects categorical B/A at texel centers, vertex needs filtered land-distance R only. Calling Shore() from vertex loses explicit LOD semantics; passing interpolated vertex samples into fragment destroys body/shore fidelity. No new helper for a single vertex site. |
| MPB shared with floor and per-view glint override, plinth fade registry | One private water block, one per-created-plinth water-height block | Remove cross-renderer floor writes and fade registry. Water Clear is valid because it owns its block; plinth GetPropertyBlock preserves unrelated per-renderer data. Do not invent generic MPB builders or optimize unrelated per-plinth allocation. |
| normalFade and detailFade aliases, normal/view locals for deleted reflection/specular | One detailFade value; delete dead forward locals | Keep WaterNormal implementation per authoritative list, explicitly acknowledge its lack of consumer. Do not claim that keeping a dead call preserves a visual effect. |
| Runtime migration of old checked-in material defaults | Authoritative shader defaults + directly updated shipped scalars | The tuning copy still preserves artist/bench changes and assigned textures. No hidden default-rewrite layer remains. |

No simulation architecture changes. This reduces the world-view pressure point of process-global presentation refresh and runtime resources; it does not alter lockstep, network, trust boundaries or server quotas. Interface changes are confined to local water/view callers and removal of the lobby settings dependency on WaterFeatures. Storage loses two fields under the owner's deleted-save assumption. Runtime allocation work decreases (no probes/floor, no tier material recreation); actual GPU/mobile frame cost still needs device measurements.

## 4. Settings defaults and normalization — NO migration

Authoritative owner override: assume all saved data is deleted. **Keep `CurrentVersion = 8`. Do not create version 9, a v9 migration block, or any old-index mapping.** Quality index 0 means Low and 1 means High for every read after this change. Delete graphicsFeatures/waterWaves from the struct completely; unknown old JSON fields are irrelevant to this plan, not a reason to preserve migration scaffolding.

Constants:

```csharp
public const int CurrentVersion = 8; // unchanged
public const int GraphicsQualityCount = 2;
private static readonly string[] GraphicsQualityNames = { "Low", "High" };
#if UNITY_ANDROID || UNITY_IOS
public const int DefaultGraphicsQuality = 0;
#else
public const int DefaultGraphicsQuality = 1;
#endif
```

Exact Normalized edit: keep the existing body and all unrelated returned fields verbatim, with only these deletions. Its opening/control flow becomes:

```csharp
if (source.version <= 0) return CreateDefault();
if (source.version < 2) source.opponentRoutes = true;
if (source.version < 3) source.opponentEmotes = true;
if (source.version < 4) source.frameCap = DefaultFrameCap;
// No graphics migration here: remove the old <7 assignment and <8 block.
if (source.version < 5)
{
    source.inputBindings = null;
    source.holdTime = DefaultHoldTime;
    source.showCameraButton = true;
    source.cameraButtonZoom = true;
    source.controlsSide = 0;
    source.showSelectionBar = true;
    source.tooltips = true;
    source.cameraButtonTarget = 0;
}
// Existing return initializer remains, minus graphicsFeatures and waterWaves.
// Its quality/version entries remain:
// version = CurrentVersion,
// graphicsQuality = ClampGraphicsQuality(source.graphicsQuality),
// All unrelated entries and InputBindings.Normalized remain unchanged.
```

The existing v7 step is only `source.graphicsQuality = DefaultGraphicsQuality`; it serves no other field, so delete it. The v8 block only seeded obsolete custom graphics state, so delete it. The version-6 input-binding behavior belongs to InputBindings.Normalized and stays. Preserve migrations for unrelated preferences; no other version or format changes are implied.

Keep the existing clamp exactly:

```csharp
private static int ClampGraphicsQuality(int value) =>
    value < 0 || value >= GraphicsQualityCount ? DefaultGraphicsQuality : value;
```

CreateDefault sets only graphicsQuality=DefaultGraphicsQuality for graphics. WithGraphicsQuality becomes:

```csharp
source = Normalized(source);
source.graphicsQuality = ClampGraphicsQuality(quality);
return source;
```

NextGraphicsQuality keeps `(ClampGraphicsQuality(current) + 1) % GraphicsQualityCount`. GraphicsQualityLabel keeps indexing the two-name array with that clamp. Differ retains quality comparison and removes both deleted-field comparisons. No reference to NodeWar.View or WaterFeatures remains anywhere in GameSettingsData or its tests.

Graphics tests: replace the old graphics migration/custom suite with **one parameterized two-tier clamp/default/cycle test**. Cases 0->Low, 1->High; invalid -1, 2, 4, int.MinValue, int.MaxValue->platform default. Assert CreateDefault/default struct normalization use platform default, quality count=2, version constant remains 8, selected normalized quality and labels, cycles 0->1->0, WithGraphicsQuality delegates to the same clamp and Differ notices a quality change. Exercise mobile constants in an appropriate symbol-configured run or compile inspection; ordinary dotnet build takes desktop branch. No v7/v8 old-tier mapping test, custom state test, or new migration test. Existing tests for unrelated settings/migrations remain.

## 5. Tests and verification plan

### dotnet/NodeWar.View.Tests/WaterFeaturesTests.cs

Keep the filename/Compile include; rename class to WaterTierSettingsTests if desired without creating another file. Replace exact mask assertions and four-preset `[TestCase(0,2048,0,1)]` etc. with two preset assertions covering IsHigh, renderScale, MSAA, padding and min subdivisions. Delete all GraphicsFeature references and waves=0/2/4 preset assertions. BoardScaleIsIdentityAndLobbyPreservesWaveDensity keeps 6->1 and 1->6 scaling and tests both bool tier paths; remove mode 2 loop. GerstnerSubdivisionResolvesShortestWave keeps only four-wave shortest=4.248 over scales .25/.6/1/4; no G2 case or G2 comment.

Add or fold into those preset tests: actual subdivision values Low=3 at all tested scales, High=23 at .25, 10 at .6, 6 at 1, 6 at 4. Minimum and cell-size invariance (1 vs 6) must hold. This catches accidental tier-index reuse, Ultra min 8 leakage and wave-scale density regressions.

### dotnet/NodeWar.View.Tests/WaterTests.cs

- TenByTenOpenBoardVertexBudgetIncludesPaddingAndSkirt (lines 95-103): remove all old cases. New cases `(0,4761,1f)`, `(0,4761,.6f)`, `(1,33489,1f)`, `(1,91809,.6f)`. Counts copy old Medium/High geometry exactly. At High .25 subdivisions=23, padding10, expected count=480249 if adding that cost check; retain minimum-scale density assertion regardless.
- MeshCountsMatchTierAndIncludeCoveredLand (line 314): replace tier cases `(0,1),(1,3),(2,6),(3,8)` with `(0,3),(1,6)`; preserve topology assertions.
- Keep EDT/brute-force/incremental, categorical body/deep-lake, signed border, swash phase, clamp borders, analytic rectangles, shared edges, no T-junctions and skirt constant-cost tests. Their numeric resolutions/subdivision arguments (including 8) are generic geometry cases, not obsolete Ultra presets: do not delete these solely for containing 8.

### dotnet/NodeWar.View.Tests/WaterWaveDefaultsTests.cs

Delete entire FloorBoundMatchesShaderPerWaveFormula including all mode cases, amplitude/trough bound assertions and floor-only formula source checks. WaterWaveBounds is deleted, not moved. Keep retained swell-height formula coverage only if it guards a surviving behavior meaningfully; it can live in the noise test, with helper-aware assertions.

ScaledWavesResolveAtDefaultAndMinimumScale changes `[TestCase(2,4)] [TestCase(3,4)]` to one High case index 1/count4. Preserve default amplitude >.4, shore cap <=.4, and shortest-wave resolution over .25/default/1/4. These verify surviving wave behavior rather than floor clearance; rename any misleading floor text. Keep DefaultWavesStayWithinWindSpreadWithoutIntegerWavelengthRatios unchanged in behavior (all four directions, spread, phase offsets and noncommensurate wavelengths).

Add one consistency assertion for the four tuned body scalar values in both shader and shipped .mat; use invariant parsing. This checks the explicitly required authored/fallback agreement, not an implementation-mirroring feature test. Add a View.Tests.csproj None/CopyToOutputDirectory link for `../../Assets/Resources/Water/NodeWarWater.mat` as `Water/NodeWarWater.mat` if the test reads copied assets. Existing NodeWarWater.shader and WaterCore.hlsl copy links remain. Update string-based formula assertions only when extraction changes their locations; do not weaken numerical guarantees to make refactoring pass.

No broad new source-text test suite for every removed keyword: use a final reference audit plus Unity shader compilation. C# compile-check cannot validate HLSL.

### dotnet/NodeWar.Lobby.Tests

GameSettingsTests.cs: delete VersionSevenSeedsFeaturesWithoutLosingPreferences, CustomValuesAreNormalizedAndDifferTracksThem, CustomStartsFromPresetAndPresetKeepsStoredCustomMask, RetiredWaterBitsAreMaskedWithoutChangingLiveFlags, WaveModeCycleIncludesNoiseAndReturnsToOff. Delete Normalized_OlderSave_GetsGraphicsDefaultAndKeepsPreferences (graphics-only migration test), GraphicsDefaultAppliesToNewAndVersionZeroSettings, old five-tier GraphicsQualityPreservesChoicesLabelsAndCycles and InvalidGraphicsQualityFallsBackToDefault; replace their current graphics coverage with the single parameterized test specified in section 4. Preserve all unrelated defaults, audio/accessibility/input/emote/frame-cap migration assertions.

Remove WaterFeatures Compile link from Lobby.Tests.csproj; keep all settings/input/terrain/grid links. LobbyWaterGridTests stays unchanged; it proves layout/ocean geometry, not shader waves. MatchSettingsPanel's two-tier cycle is covered by shared cycle tests plus manual UI click verification; no new fake UI harness needed.

### Required implementation verification

Every finished implementation commit must run `dotnet test dotnet/NodeWar.sln` and `powershell -File scripts/compile-check.ps1`, and record actual outcomes. Follow docs/skills/run-dotnet-tests.md for the then-current test receipt/count policy; expect counts to decrease when removed behavior tests are deleted, do not fake old counts. Compile-check in a fresh worktree requires the gitignored Library junction to `C:\Dev\NodeGame\Library` as described in AGENTS.md; report if that path is unavailable. Do not create the junction in this planning-only task.

Run `powershell -File scripts/doc-budget.ps1` when implementation edits docs. Audit references with rg across Assets/Scripts, Assets/UI, shaders, dotnet and docs for all removed keywords, symbols and tier names. Exclude generic Low/High/Medium words outside water and allowed inert material entries; no stale water source/UI/docs mentions may be dismissed as harmless. Search resource path Water/WaterFloor and its GUID before deleting the file; a serialized reference is a connected-Editor cleanup requirement, not permission to edit scene/prefab YAML.

This planning task does not run implementation tests or claim shader compilation. Only WATER_PLAN.md content and unchanged tracked-file status are verified here.

## 6. Ordered commit sequence

Use small coherent behavior deletions first, then one atomic two-tier interface conversion. Temporary existing enum bits/old presets may survive **between** removal commits solely while callers still compile; no new compatibility API or migration is introduced. Final state must match sections 1-5. Each step includes affected tests/UI/docs, so no finished commit contains broken references. No commit uses `done:`. Every step must pass both checks in section 5 before committing; shader Editor validation is additionally required before shipping.

1. `refactor: remove transparent water and sea floor` — Delete transparency property/code/setters, floor shader+meta/runtime mesh, WaterWaveBounds and floor-only tests; make opaque render state and shader-owned plinth .3 constant. Remove corresponding toggle/required names/sliders and enum bit/mask usages with exact mask test expectations updated temporarily. Remove ApplyTransparency registry and probe-independent floor diagnostics/docs references. Keep all surviving tier behavior intact at this step.
2. `refactor: remove water sheen glints and reflections` — Delete horizon/reflection/specular shader code/properties and forward normal/view locals, simplify Far and sync, delete probe lifecycle/arguments/timings, LobbyGlintStrength, PlinthsSettled, related UI controls/enum bits/mask assertions and docs prose. Remove stale material runtime migration entries for these properties if any. Preserve required normal implementation and depth passes; record normal-consumer limitation. No tier-index conversion yet.
3. `refactor: remove ultra water layers and sample controls` — Delete second foam and second normal sample, their keyword/hidden sample property/setter, enum bit/UI references and tests depending on those removed capabilities. Preserve first samples/surviving foam. Ultra's temporary remaining budget need not be redesigned because the next atomic step deletes it.
4. `refactor: standardize water on low and high tiers` — Atomic interface change across WaterFeatures/WaterQuality/GraphicsTierRenderer/material factory/surface/mesh/settings/bench/settings UI/required names and linked tests: delete Lite and waves-off/G2, five-tier/custom code, graphicsFeatures/waterWaves, v7 graphics-only/v8 seeding steps; install WaterTierSettings/IsHigh/local keyword and two variants, unconditional survivor bodies, exact budgets/padding/subdivision minima and section 4 constants/clamp. Keep CurrentVersion=8, add no mapping. Update all changed consumers in this same commit; remove Lobby.Tests water link and replace graphics tests with one two-tier test. Update affected cards without verification stamps. This is the necessary wider commit: splitting type deletion from its consumers would leave compile-check red. Do not add a transition adapter to make it artificially smaller.
5. `refactor: consolidate water material refresh and swell sampling` — Remove cache keys/recreation on tier change, RefreshAll alias and external calls; centralize apply/warm/sync and per-view setup; simplify NeedsFoam; extract matching vertex swell pair only; remove Shared's legacy-default migration now superseded by authored values. Update helper-sensitive tests and comments. No new rendering effect or general-purpose abstraction.
6. `chore: align water shader and material body tuning` — Four shader/material scalar changes, consistency test and its material copy link. Run tests and compile-check; keep GUID/fileID identity. Final scoped deletion-reference/doc audit and doc-budget. Keep tests in the same commit as behavior they protect rather than deferring broken assertions to a later test-only commit.

A later connected-Editor asset-cleanup commit may prune inert saved properties and fix any actual serialized references, only with authorized Editor operations. It is not a prerequisite for opaque source correctness, but unresolved serialized missing-shader references would block shipping. Preserve the project's explicit re-verification policy when implementation is actually committed; this plan does not stamp docs or authorize invented verification.

## 7. Risks / connected Unity Editor confirmation

- **Depth passes retained.** PC_Renderer.asset has an active ScreenSpaceAmbientOcclusion feature with Source=1; the world-view card explicitly says SSAO needs DepthNormals. DepthOnly is retained for displaced depth under URP prepass/depth consumers. OutlineMaskPass uses its own D24 depth attachment, so outline is not evidence for requiring camera DepthNormals. Editor Frame Debugger/render graph must confirm active PC/mobile SSAO source, depth prepass/copy selection and normals encoding; don't delete either water depth pass based on current opaque forward depth alone.
- Verify all three shader passes compile on target APIs and both _WATER_HIGH variants survive build stripping and warm-up. Check material-local keyword state after CopyPropertiesFromMaterial, scene load, profile update and repeated Low/High changes. C# dotnet/compile-check do not compile HLSL or prove shader variant inclusion.
- Check Resources/scene/prefab references to WaterFloor shader GUID and removed runtime components/materials before asset deletion. WaterSurfaceView currently constructs floor/probe children at runtime; an authored prefab may still contain an old child. Delete/fix such objects through connected Editor only with instruction; never hand-edit .unity/.prefab/.meta content. Deleting whole WaterFloor.shader.meta alongside shader is allowed by the brief.
- Saved bench tierOverride serialized as old 2/3/4 may survive in a scene despite saved player-data deletion. Its new Range and SelectOverride clamp must prevent an invalid runtime tier; inspect scene/bench values in Editor to choose intended Low/High. No old-tier migration is added to settings or bench.
- Check opaque draw ordering against plinths and units, no visible floor/probe, deep-lake palette/body steps, shore foam, swash wet darkening, shadow tint only on High, and constant output alpha. Compare Low against old Medium with removed effects excluded and High against old High similarly. Removed glints/reflections/horizon are intended visual changes.
- Confirm far skirt seam stays flat OceanDeepColor at every camera angle with wave/detail fade endpoints clamped to padding (6/10) and no wave displacement across the shared seam. Verify motion during 0.4s shore transitions and rapid board updates, including stale bake rejection and reduced-motion snapping.
- Lobby shots are steep and cover different extents; Low now has noise waves where old Low had none. Check Home, loadout, Social/Guild, Queue and lazy market shots, Water layer masks and moving analytic rectangles. The deleted probe mask argument must not change camera culling. Preserve ShotWaterViews extent and skirt80.
- Verify runtime URP clone preserves authored HDR, shadow distance and renderer-feature wiring; Low .8/1-MSAA uses FSR only when UseFsr, High 1/2-MSAA never FSR. Measure both tiers on representative mobile hardware; no probe work or floor draw should remain in profiler.
- In Settings and MatchSettingsPanel, click Low->High->Low, reopen, change during an active board/lobby, and confirm labels/persistence/live mesh and shadow refresh. Fresh mobile defaults Low, desktop defaults High. No Custom/waves/feature rows remain. No saved-data migration is promised or tested.
- Last-water teardown must still fence the bake worker and release current/previous textures, near/far/tuning materials and generated textures once. Removing floor/probe state must not remove boardView's ShoreReady gating, resource reference counting or the subsystem registry reset.
