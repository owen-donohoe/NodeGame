using System;
using System.Collections.Generic;
using NodeWar.Grid;
using NodeWar.Settings;
using NodeWar.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace NodeWar.View
{
    public sealed class GridBoardView : MonoBehaviour
    {
        private const float TweenDuration = 0.12f;
        // Lit instances carry both object matrices, so keep each submission within 511.
        private const int BatchSize = 511;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private IGameSettingsStore settings = new DefaultSettingsStore();
        private IGridTerrain terrain;
        private float tileSize, levelHeight;
        private float[] tops, initialTops, targetTops, tweenTimes;
        private int[] levels, batchesUsed, pendingTiles;
        private Matrix4x4[][] batches;
        private RenderParams[] renderParams;
        private Mesh column;
        private TextMesh[] labels;
        private Transform labelsRoot;
        private string[] labelText;
        private int[] labelLevels;
        private TerrainType[] waterTerrain;
        private WaterSurfaceView water;
        private GridOverlays overlays;
        private bool gridLines, heightLabels, geometryDirty;
        private int hover = -1;
        private int from = -1, to = -1;

        public void UseSettings(IGameSettingsStore store) =>
            settings = store ?? throw new ArgumentNullException(nameof(store));

        public void Show(IGridTerrain terrain, float tileSize = 1f, float levelHeight = 0.35f)
        {
            if (terrain == null) throw new ArgumentNullException(nameof(terrain));
            if (tileSize <= 0f) throw new ArgumentOutOfRangeException(nameof(tileSize));
            if (levelHeight <= 0f) throw new ArgumentOutOfRangeException(nameof(levelHeight));
            ReleaseBoard();
            this.terrain = terrain;
            this.tileSize = tileSize;
            this.levelHeight = levelHeight;
            int count = terrain.Width * terrain.Height;
            tops = new float[count];
            initialTops = new float[count];
            targetTops = new float[count];
            tweenTimes = new float[count];
            levels = new int[count];
            pendingTiles = new int[count];
            waterTerrain = new TerrainType[count];

            BuildColumns(count);
            BuildLabels(count);
            overlays = new GridOverlays(transform, terrain.Width, terrain.Height, tileSize);
            for (int tile = 0; tile < count; tile++)
            {
                ReadTile(tile, snap: true);
                UpdateLabel(tile);
            }

            var ocean = new GameObject("Grid Water");
            ocean.layer = LayerMask.NameToLayer("Water");
            ocean.transform.SetParent(transform, false);
            // Standalone water places its first cell centre at its local origin.
            ocean.transform.localPosition = new Vector3(tileSize * 0.5f, 0f, tileSize * 0.5f);
            water = ocean.AddComponent<WaterSurfaceView>();
            water.Initialize(AlwaysShoreReady.Instance, terrain.Width, terrain.Height, tileSize, 0f);
            water.SetTerrain(waterTerrain);

            geometryDirty = true;
        }

        public void TilesChanged(IReadOnlyList<int> tiles)
        {
            int pendingCount = tiles.Count;
            for (int i = 0; i < pendingCount; i++)
                pendingTiles[i] = tiles[i];

            if (pendingCount == 0) return;
            bool snap = settings.Settings.reducedMotion;
            for (int i = 0; i < pendingCount; i++)
            {
                int tile = pendingTiles[i];
                ReadTile(tile, snap);
                UpdateLabel(tile);
            }
            water.SetTerrain(waterTerrain);
            geometryDirty = true;
        }

        public void SetGridLines(bool visible)
        {
            gridLines = visible;
            geometryDirty = true;
        }

        public void SetHeightLabels(bool visible)
        {
            heightLabels = visible;
            for (int tile = 0; tile < labels.Length; tile++)
                UpdateLabel(tile);
        }

        public void SetHover(int tile)
        {
            if (hover == tile) return;
            hover = tile;
            geometryDirty = true;
        }

        public void SetRectanglePreview(int fromTile, int toTile)
        {
            if (from == fromTile && to == toTile) return;
            from = fromTile;
            to = toTile;
            geometryDirty = true;
        }

        public bool TryPickTile(Ray ray, out int tile)
        {
            Vector3 origin = transform.InverseTransformPoint(ray.origin);
            Vector3 direction = transform.InverseTransformVector(ray.direction);
            return GridRayWalk.TryPick(terrain.Width, terrain.Height, tops,
                origin.x / tileSize, origin.y, origin.z / tileSize,
                direction.x / tileSize, direction.y, direction.z / tileSize, out tile);
        }

        private void LateUpdate()
        {
            if (terrain == null) return;

            bool snap = settings.Settings.reducedMotion;
            for (int tile = 0; tile < tops.Length; tile++)
            {
                if (tops[tile] == targetTops[tile]) continue;
                tweenTimes[tile] += Time.unscaledDeltaTime;
                float t = snap ? 1f : Mathf.Clamp01(tweenTimes[tile] / TweenDuration);
                tops[tile] = Mathf.Lerp(initialTops[tile], targetTops[tile], 1f - (1f - t) * (1f - t));
                UpdateLabel(tile);
                geometryDirty = true;
            }

            if (geometryDirty || transform.hasChanged)
            {
                UpdateBatches();
                overlays.Update(tops, gridLines, hover, from, to);
                geometryDirty = false;
                transform.hasChanged = false;
            }

            for (int level = 1; level < batches.Length; level++)
            {
                Matrix4x4[] matrices = batches[level];
                int count = batchesUsed[level];
                for (int start = 0; start < count; start += BatchSize)
                    Graphics.RenderMeshInstanced(renderParams[level], column, 0, matrices,
                        Math.Min(count - start, BatchSize), start);
            }
        }

        private void ReadTile(int tile, bool snap)
        {
            int level = terrain.HeightAt(tile);
            waterTerrain[tile] = level == TerrainLevel.Ocean ? TerrainType.Ocean :
                level == TerrainLevel.Lake ? TerrainType.Lake : TerrainType.Land;
            initialTops[tile] = tops[tile];
            targetTops[tile] = Mathf.Max(level, 0) * levelHeight;
            if (level > 0) levels[tile] = level;
            tweenTimes[tile] = 0f;
            if (snap) tops[tile] = targetTops[tile];
        }

        private void BuildColumns(int count)
        {
            var primitive = GameObject.CreatePrimitive(PrimitiveType.Cube);
            primitive.SetActive(false);
            column = primitive.GetComponent<MeshFilter>().sharedMesh;
            Destroy(primitive);

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) throw new InvalidOperationException("URP Lit is required for the grid columns.");

            batches = new Matrix4x4[TerrainLevel.MaxLand + 1][];
            batchesUsed = new int[batches.Length];
            renderParams = new RenderParams[batches.Length];
            for (int level = 1; level < batches.Length; level++)
            {
                batches[level] = new Matrix4x4[count];
                var material = new Material(lit) { enableInstancing = true };
                material.SetColor(BaseColor, Color.Lerp(new Color(0.23f, 0.42f, 0.22f),
                    new Color(0.69f, 0.81f, 0.43f), (level - 1f) / (TerrainLevel.MaxLand - 1f)));
                material.SetFloat("_Smoothness", 0.05f);
                renderParams[level] = new RenderParams(material)
                {
                    shadowCastingMode = ShadowCastingMode.Off,
                    receiveShadows = false
                };
            }
        }

        private void UpdateBatches()
        {
            Array.Clear(batchesUsed, 0, batchesUsed.Length);
            Matrix4x4 localToWorld = transform.localToWorldMatrix;
            for (int tile = 0; tile < tops.Length; tile++)
            {
                float top = tops[tile];
                if (top <= 0) continue;

                int level = levels[tile];
                batches[level][batchesUsed[level]++] = localToWorld * Matrix4x4.TRS(
                    Centre(tile, top * 0.5f), Quaternion.identity, new Vector3(tileSize, top, tileSize));
            }
        }

        private void BuildLabels(int count)
        {
            labelsRoot = new GameObject("Height Labels").transform;
            labelsRoot.SetParent(transform, false);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            labelText = new string[TerrainLevel.MaxLand + 1];
            for (int level = 1; level < labelText.Length; level++)
                labelText[level] = level.ToString(System.Globalization.CultureInfo.InvariantCulture);
            labels = new TextMesh[count];
            labelLevels = new int[count];
            for (int tile = 0; tile < count; tile++)
            {
                var label = new GameObject("Height", typeof(TextMesh)).GetComponent<TextMesh>();
                label.transform.SetParent(labelsRoot, false);
                label.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                label.font = font;
                label.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                label.fontSize = 48;
                label.characterSize = tileSize * 0.1f;
                label.anchor = TextAnchor.MiddleCenter;
                label.color = new Color(1f, 0.98f, 0.87f);
                labels[tile] = label;
            }
        }

        private void UpdateLabel(int tile)
        {
            TextMesh label = labels[tile];
            bool visible = heightLabels && targetTops[tile] > 0f;
            if (label.gameObject.activeSelf != visible) label.gameObject.SetActive(visible);
            if (!visible) return;

            int level = levels[tile];
            if (labelLevels[tile] != level)
            {
                labelLevels[tile] = level;
                label.text = labelText[level];
            }
            label.transform.localPosition = Centre(tile, tops[tile] + 0.025f);
        }

        private Vector3 Centre(int tile, float y) => new Vector3(
            (tile % terrain.Width + 0.5f) * tileSize, y, (tile / terrain.Width + 0.5f) * tileSize);

        private void OnDestroy() => ReleaseBoard();

        private void ReleaseBoard()
        {
            if (terrain == null) return;
            if (water != null)
            {
                water.gameObject.SetActive(false);
                Destroy(water.gameObject);
            }

            if (labelsRoot != null)
            {
                labelsRoot.gameObject.SetActive(false);
                Destroy(labelsRoot.gameObject);
            }

            if (overlays != null) overlays.Release();
            if (renderParams != null)
                for (int level = 1; level < renderParams.Length; level++)
                    Destroy(renderParams[level].material);

            terrain = null;
            hover = from = to = -1;
        }
    }
}
