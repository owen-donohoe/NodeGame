using NodeWar.Lobby;
using NodeWar.Simulation;
using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.Diagnostics;
using Unity.Profiling;
using System.Threading.Tasks;

namespace NodeWar.View
{
    /// <summary>Owns the runtime water resources; terrain is copied, never modified.</summary>
    public sealed class WaterSurfaceView : MonoBehaviour
    {
        private static readonly ProfilerMarker BakeMarker = new ProfilerMarker("Water.ShoreBake");
        private static readonly ProfilerMarker UploadMarker = new ProfilerMarker("Water.ShoreUpload");
        private static readonly ProfilerMarker MeshMarker = new ProfilerMarker("Water.MeshRebuild");

        public static double LastBakeMs { get; private set; }
        public static double LastUploadMs { get; private set; }
        public static double LastMeshMs { get; private set; }
        public static string PlacementTimings => $"Water ms ({LastBakePath}): bake {LastBakeMs:F2}, upload {LastUploadMs:F2}, mesh {LastMeshMs:F2}";
        private static double Milliseconds(long start) => (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
        private int Padding => WaterFeatures.PaddingFor(WaterQuality.Current);
        private int meshPadding;
        private bool ownsSharedResources;
        private static readonly List<WaterSurfaceView> active = new List<WaterSurfaceView>();
        private int cols, rows, subdivisions, skirtCells;
        private float scale, surfaceY, blend = 1f;
        private TerrainType[] terrain;
        private MaterialPropertyBlock properties;
        private Vector4 shoreST;
        private BoardTerrainView boardView;
        private Mesh mesh;
        private MeshFilter filter;
        private MeshRenderer surfaceRenderer;
        private Texture2D current, previous;
        private ShoreField.Workspace shoreWorkspace;
        private TerrainType[] bakingTerrain;
        private ShoreRectangle[] rectangles, bakingRectangles;
        private byte[] currentBytes, previousBytes;
        private Task<double> bakeTask;
        private int requestVersion, bakingVersion, appliedVersion;
        private int fullBakeVersion;
        private bool bakingFull;
        public static string LastBakePath { get; private set; } = "pending";

        private static bool ReducedMotion => PlayerProfile.Instance != null && PlayerProfile.Instance.Settings.reducedMotion;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => active.Clear();

        private void OnEnable()
        {
            if (!active.Contains(this)) active.Add(this);
            WaterQuality.Apply();
        }

        private void OnDisable() => active.Remove(this);

        public static void RefreshAll() => WaterQuality.Apply();

        internal static void RefreshActive()
        {
            for (int i = 0; i < active.Count; i++) active[i].RefreshQuality();
        }

        private void RefreshQuality()
        {
            if (surfaceRenderer == null) return; // AddComponent enables before Initialize.
            surfaceRenderer.sharedMaterials = new[] { WaterMaterialFactory.Runtime, WaterMaterialFactory.Far() };
            ApplyProperties();
            int next = WaterFeatures.SubdivisionsFor(WaterQuality.Current, WaterQuality.Waves, WaterMaterialFactory.Runtime.GetFloat("_WaveScale"), scale);
            surfaceRenderer.receiveShadows = WaterQuality.Has(GraphicsFeature.Shadows);
            WaterMaterialFactory.WarmCurrentTier();
            if (next == subdivisions && meshPadding == Padding) return;
            subdivisions = next;
            meshPadding = Padding;
            if (terrain != null) RebuildMesh(terrain);
        }

        public void Initialize(int columns, int rowCount, float cellScale, float y, int skirtCells = 40, ShoreRectangle[] landRectangles = null)
        {
            if (!ownsSharedResources)
            {
                WaterMaterialFactory.RetainResources();
                ownsSharedResources = true;
            }
            // Default board water moves to Water for camera visibility.
            // An owner that chose a layer keeps its camera-mask choice.
            int waterLayer = LayerMask.NameToLayer("Water");
            if (waterLayer >= 0 && gameObject.layer == 0) gameObject.layer = waterLayer;
            boardView = GetComponentInParent<BoardTerrainView>();
            cols = columns; rows = rowCount; scale = cellScale; surfaceY = y;
            this.skirtCells = skirtCells;
            shoreWorkspace = new ShoreField.Workspace(cols, rows, rectangles: landRectangles);
            rectangles = landRectangles == null ? System.Array.Empty<ShoreRectangle>() : (ShoreRectangle[])landRectangles.Clone();
            bakingRectangles = new ShoreRectangle[rectangles.Length];
            terrain = new TerrainType[cols * rows];
            bakingTerrain = new TerrainType[terrain.Length];
            currentBytes = new byte[shoreWorkspace.Field.rgba.Length];
            previousBytes = new byte[currentBytes.Length];
            subdivisions = WaterFeatures.SubdivisionsFor(WaterQuality.Current, WaterQuality.Waves, WaterMaterialFactory.Runtime.GetFloat("_WaveScale"), scale);
            WaterQuality.Apply();
            properties = new MaterialPropertyBlock();
            filter = gameObject.AddComponent<MeshFilter>();
            surfaceRenderer = gameObject.AddComponent<MeshRenderer>();
            surfaceRenderer.sharedMaterials = new[] { WaterMaterialFactory.Runtime, WaterMaterialFactory.Far() };
            ApplyProperties();
            surfaceRenderer.sortingOrder = TerrainPresentation.WaterSortingOrder;
            surfaceRenderer.shadowCastingMode = ShadowCastingMode.Off;
            surfaceRenderer.receiveShadows = WaterQuality.Has(GraphicsFeature.Shadows);
            WaterMaterialFactory.WarmCurrentTier();
        }

        public void SetTerrain(TerrainType[] resolved, bool fullRebake = false)
        {
            if (requestVersion > 0 && SameTerrain(resolved)) return;
            ShoreField.Validate(cols, rows, resolved, 16, 4);
            LastBakeMs = LastUploadMs = LastMeshMs = 0;
            LastBakePath = "pending";
            System.Array.Copy(resolved, terrain, terrain.Length);
            requestVersion++;
            if (fullRebake) fullBakeVersion = requestVersion;
            if (mesh == null)
            {
                meshPadding = Padding;
                RebuildMesh(resolved);
            }
            StartBake();
        }

        private void StartBake()
        {
            if (bakeTask != null || requestVersion == appliedVersion) return;
            System.Array.Copy(terrain, bakingTerrain, terrain.Length);
            System.Array.Copy(rectangles, bakingRectangles, rectangles.Length);
            bakingVersion = requestVersion;
            bakingFull = fullBakeVersion > appliedVersion;
            bakeTask = Task.Run(BakeRequestedTerrain);
        }

        private double BakeRequestedTerrain()
        {
            long started = Stopwatch.GetTimestamp();
            using (BakeMarker.Auto())
            {
                shoreWorkspace.SetRectangles(bakingRectangles);
                bool incremental = !bakingFull && shoreWorkspace.TryAddLand(bakingTerrain);
                if (!incremental) shoreWorkspace.Bake(bakingTerrain);
                // Task completion publishes this result along with its byte buffer.
                workerIncremental = incremental;
            }
            return Milliseconds(started);
        }

        private bool workerIncremental;

        public void SetLandRectangles(ShoreRectangle[] next)
        {
            if (next.Length != rectangles.Length) throw new System.ArgumentException("Reinitialize water when rectangle count changes.");
            bool changed = false;
            for (int i = 0; i < next.Length; i++) changed |= !rectangles[i].Equals(next[i]);
            if (!changed) return;
            System.Array.Copy(next, rectangles, next.Length);
            requestVersion++;
            StartBake();
        }

        private void PollBake()
        {
            if (bakeTask == null || !bakeTask.IsCompleted) return; // Never wait on a frame.
            if (!bakeTask.IsFaulted && bakingVersion == requestVersion && boardView != null && !boardView.ShoreReady) return;
            Task<double> finished = bakeTask;
            bakeTask = null;
            if (finished.IsFaulted)
            {
                UnityEngine.Debug.LogException(finished.Exception, this);
                appliedVersion = bakingVersion; // Retry only when new terrain arrives.
            }
            else if (bakingVersion == requestVersion)
            {
                LastBakeMs = finished.Result;
                LastBakePath = workerIncremental ? "incremental worker" : "full EDT worker";
                UploadField(shoreWorkspace.Field);
                appliedVersion = bakingVersion;
                LogPlacementTimings();
            }
            StartBake(); // Newer terrain replaces stale results; at most one worker owns the buffers.
        }

        private void UploadField(ShoreFieldData field)
        {
            long started = Stopwatch.GetTimestamp();
            using (UploadMarker.Auto())
            {
                bool first = current == null;
                if (first)
                {
                    current = CreateShoreTexture(field);
                    previous = CreateShoreTexture(field);
                }
                // Flatten the visible blend into the old source before swapping both reusable textures.
                // No GetPixels32 arrays and no texture/buffer allocation during subsequent placements.
                if (!first && blend < 1f)
                    for (int i = 0; i < currentBytes.Length; i++)
                        previousBytes[i] = (byte)Mathf.RoundToInt(Mathf.Lerp(previousBytes[i], currentBytes[i], blend));
                else if (!first) System.Array.Copy(currentBytes, previousBytes, currentBytes.Length);
                bool uploadPrevious = first || blend < 1f;
                Texture2D swap = current; current = previous; previous = swap;
                System.Array.Copy(field.rgba, currentBytes, currentBytes.Length);
                if (first) System.Array.Copy(currentBytes, previousBytes, currentBytes.Length);
                if (uploadPrevious)
                {
                    previous.SetPixelData(previousBytes, 0);
                    previous.Apply(false, false);
                }
                current.SetPixelData(currentBytes, 0);
                current.Apply(false, false);
                blend = first || ReducedMotion ? 1f : 0f;
                Vector3 origin = transform.TransformPoint(new Vector3(field.originX * scale, surfaceY, field.originZ * scale));
                shoreST = new Vector4(origin.x, origin.z,
                    1f / (field.width * field.worldPerTexel * scale), 1f / (field.height * field.worldPerTexel * scale));
                ApplyProperties();
            }
            LastUploadMs = Milliseconds(started);
        }

        private static Texture2D CreateShoreTexture(ShoreFieldData field) =>
            new Texture2D(field.width, field.height, TextureFormat.RGBA32, false, true)
            { name = "Water shore field", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        private void RebuildMesh(TerrainType[] resolved)
        {
            long started = Stopwatch.GetTimestamp();
            using (MeshMarker.Auto())
            {
                var data = WaterMeshBuilder.Build(cols, rows, resolved, subdivisions, Padding, skirtCells);
                var vertices = new Vector3[data.positions.Length / 3];
                for (int i = 0; i < vertices.Length; i++)
                    vertices[i] = new Vector3(data.positions[i * 3] * scale, surfaceY, data.positions[i * 3 + 2] * scale);
                var nextMesh = new Mesh { name = "Water surface", indexFormat = IndexFormat.UInt32 };
                nextMesh.vertices = vertices;
                nextMesh.subMeshCount = 2;
                nextMesh.SetTriangles(data.nearIndices, 0);
                nextMesh.SetTriangles(data.farIndices, 1);
                nextMesh.RecalculateBounds();
                // Recalculated bounds include the whole skirt; expand further for GPU Gerstner displacement.
                Bounds bounds = nextMesh.bounds;
                bounds.Expand(40f); // Supports the full wave/group/steepness slider range.
                nextMesh.bounds = bounds;
                filter.sharedMesh = nextMesh;
                Release(mesh);
                mesh = nextMesh;
            }
            LastMeshMs = Milliseconds(started);
        }

        private bool SameTerrain(TerrainType[] resolved)
        {
            if (terrain == null || resolved == null || terrain.Length != resolved.Length) return false;
            for (int i = 0; i < terrain.Length; i++) if (terrain[i] != resolved[i]) return false;
            return true;
        }

        private void Update()
        {
            PollBake();
            if (surfaceRenderer == null) return;

            if (blend >= 1f) return;
            blend = ReducedMotion ? 1f : Mathf.Min(1f, blend + Time.unscaledDeltaTime / 0.4f);
            ApplyProperties();
        }

        private void ApplyProperties()
        {
            properties.Clear();
            if (current != null) properties.SetTexture("_ShoreTex", current);
            if (previous != null) properties.SetTexture("_ShorePrevTex", previous);
            properties.SetFloat("_ShoreBlend", blend);
            properties.SetVector("_ShoreST", shoreST);
            Vector3 min = transform.TransformPoint(new Vector3(-0.5f * scale, surfaceY, -0.5f * scale));
            Vector3 max = transform.TransformPoint(new Vector3((cols - 0.5f) * scale, surfaceY, (rows - 0.5f) * scale));
            properties.SetVector("_BoardRect", new Vector4(min.x, min.z, max.x, max.z));
            properties.SetFloat("_CellSize", scale);
            properties.SetFloat("_WorldToBoard", WaterFeatures.WorldToBoard(scale));
            properties.SetFloat("_WaveFadeEnd", Mathf.Min(Padding, WaterMaterialFactory.Runtime.GetFloat("_WaveFadeEnd")));
            properties.SetFloat("_DetailFadeEnd", Padding);
            Material material = surfaceRenderer.sharedMaterial;
            bool generatedSurfaceFoam = WaterMaterialFactory.NeedsFoam(material, "_FoamTex");
            bool generatedSwell = WaterMaterialFactory.NeedsSwell(material);
            if (generatedSurfaceFoam) properties.SetTexture("_FoamTex", WaterMaterialFactory.SurfaceFoam());
            if (generatedSwell) properties.SetTexture("_SwellTex", WaterMaterialFactory.Swell());
            surfaceRenderer.SetPropertyBlock(properties);
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        private void LogPlacementTimings() => UnityEngine.Debug.Log(PlacementTimings, this);

        private void OnDestroy()
        {
            // Teardown is the only fence: a worker must finish before its buffers lose their owner.
            if (bakeTask != null)
            {
                try { bakeTask.GetAwaiter().GetResult(); }
                catch (System.Exception error) { UnityEngine.Debug.LogException(error, this); }
                bakeTask = null;
            }
            if (previous != current) Release(previous);
            Release(current); Release(mesh);
            if (ownsSharedResources) WaterMaterialFactory.ReleaseResources();
        }

        private static void Release(Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) Destroy(value);
            else DestroyImmediate(value);
        }
    }
}
