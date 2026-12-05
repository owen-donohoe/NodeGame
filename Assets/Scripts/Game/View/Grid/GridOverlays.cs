using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace NodeWar.View
{
    internal sealed class GridOverlays
    {
        private sealed class Overlay
        {
            private readonly GameObject root;
            private readonly Mesh mesh;
            private readonly Material material;
            private readonly MeshTopology topology;
            private readonly Vector3[] vertices;
            private readonly int[] indices;
            private int count;

            public Overlay(Transform parent, string name, int quads, MeshTopology topology, Color color, int queue)
            {
                this.topology = topology;
                root = new GameObject(name);
                root.transform.SetParent(parent, false);
                var filter = root.AddComponent<MeshFilter>();
                var renderer = root.AddComponent<MeshRenderer>();
                mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                mesh.MarkDynamic();
                filter.sharedMesh = mesh;

                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) throw new InvalidOperationException("URP Unlit is required for grid overlays.");
                material = new Material(shader) { renderQueue = queue };
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Surface", 1f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;

                vertices = new Vector3[quads * 4];
                int[] pattern = topology == MeshTopology.Lines
                    ? new[] { 0, 1, 1, 2, 2, 3, 3, 0 }
                    : new[] { 0, 1, 2, 0, 2, 3 };
                indices = new int[quads * pattern.Length];
                for (int quad = 0; quad < quads; quad++)
                    for (int i = 0; i < pattern.Length; i++)
                        indices[quad * pattern.Length + i] = quad * 4 + pattern[i];
            }

            public void Add(float x, float y, float z, float size, float inset)
            {
                float left = x + inset;
                float right = x + size - inset;
                float bottom = z + inset;
                float top = z + size - inset;
                vertices[count++] = new Vector3(left, y, bottom);
                vertices[count++] = new Vector3(left, y, top);
                vertices[count++] = new Vector3(right, y, top);
                vertices[count++] = new Vector3(right, y, bottom);
            }

            public void Upload()
            {
                root.SetActive(count != 0);
                if (count == 0) return;
                mesh.SetVertices(vertices, 0, count);
                int indexCount = count / 4 * (topology == MeshTopology.Lines ? 8 : 6);
                mesh.SetIndices(indices, 0, indexCount, topology, 0);
                count = 0;
            }

            public void Release()
            {
                if (root != null)
                {
                    root.SetActive(false);
                    UnityEngine.Object.Destroy(root);
                }
                UnityEngine.Object.Destroy(mesh);
                UnityEngine.Object.Destroy(material);
            }
        }

        private readonly int width;
        private readonly float size;
        private readonly Overlay grid, hover, preview;

        public GridOverlays(Transform parent, int width, int height, float size)
        {
            this.width = width;
            this.size = size;
            grid = new Overlay(parent, "Grid Lines", width * height, MeshTopology.Lines,
                new Color(0.11f, 0.16f, 0.22f, 0.4f), 3010);
            preview = new Overlay(parent, "Rectangle Preview", width * height, MeshTopology.Triangles,
                new Color(0.98f, 0.82f, 0.42f, 0.35f), 3011);
            hover = new Overlay(parent, "Tile Hover", 1, MeshTopology.Lines,
                new Color(1f, 0.93f, 0.62f), 3012);
        }

        public void Update(float[] tops, bool visible, int hovered, int from, int to)
        {
            if (visible)
                for (int tile = 0; tile < tops.Length; tile++)
                    Add(grid, tops, tile, 0.012f, 0.003f);

            if (from >= 0 && to >= 0)
            {
                int minX = Math.Min(from % width, to % width);
                int maxX = Math.Max(from % width, to % width);
                int minZ = Math.Min(from / width, to / width);
                int maxZ = Math.Max(from / width, to / width);
                for (int z = minZ; z <= maxZ; z++)
                    for (int x = minX; x <= maxX; x++)
                        Add(preview, tops, z * width + x, 0.016f, 0.015f);
            }

            if (hovered >= 0)
                Add(hover, tops, hovered, 0.02f, 0.04f);
            grid.Upload();
            preview.Upload();
            hover.Upload();
        }

        private void Add(Overlay overlay, float[] tops, int tile, float lift, float inset)
        {
            overlay.Add(tile % width * size, tops[tile] + lift, tile / width * size, size, inset * size);
        }

        public void Release()
        {
            grid.Release();
            preview.Release();
            hover.Release();
        }
    }
}
