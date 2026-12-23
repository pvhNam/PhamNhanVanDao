using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PhamNhanVanDao.World
{
    public sealed partial class TongMonBackdrop
    {
        [Header("Cây rừng và vách núi")]
        [SerializeField] private Texture2D treeSheet, cliffSheet;
        [SerializeField] private Texture2D shoreSheet, crossingSheet;
        [SerializeField] private TextAsset plantLocations;

        private const int PlantStride = 20;
        private readonly Sprite[] plants = new Sprite[64];
        private readonly List<Mesh> forestMeshes = new();
        private Material distantTrees;
        private int lastPlant;
        private bool windReady;

        public void ConfigureNature(Texture2D trees, Texture2D cliffs, TextAsset locations, Texture2D shoreline,
            Texture2D crossings)
        {
            treeSheet = trees;
            cliffSheet = cliffs;
            shoreSheet = shoreline;
            crossingSheet = crossings;
            plantLocations = locations;
        }

        // Three bamboo groves precede the buildings. All the trees, shrubs and
        // stones then share one contiguous run in the Blender occlusion pass.
        private bool ReplacedPlant(int id) =>
            lastPlant != 0 && ((id >= 30 && id <= 32) || (id >= 115 && id <= lastPlant));

        // Override the shared sprites once inside the player loop, after the
        // original rectangles have been used for the occlusion map in Awake.
        private void PrepareWind()
        {
            windReady = true;
            var crown = WindGrid(6, 0, 16, 32, 48, 64, 80, 96, 112, 128);
            var shrub = WindGrid(4, 0, 12, 24, 36, 48, 128);
            for (int i = 0; i < 56; i++)
            {
                var grid = i < 48 ? crown : shrub;
                plants[i].OverrideGeometry(grid.vertices, grid.triangles);
            }
        }

        private void PrepareNature()
        {
            if (!treeSheet || !plantLocations || !cliffSheet) return;
            var locations = plantLocations.bytes;
            if (locations.Length < PlantStride || locations.Length % PlantStride != 0 ||
                treeSheet.width != 1024 || treeSheet.height != 1024 || !treeSheet.isReadable)
            {
                Debug.LogError("Kiểm tra dữ liệu cây và thiết lập Read/Write của CayRungPixel.", this);
                return;
            }
            distantTrees = new Material(Surface(treeSheet, false)) { hideFlags = HideFlags.DontSave };
            distantTrees.SetFloat("_Foliage", 2);
            string[] names = {"Cây xanh", "Anh đào", "Phong đỏ", "Tùng", "Liễu", "Trúc", "Bụi cây", "Đá rêu"};
            for (int i = 0; i < plants.Length; i++)
            {
                var cell = new Rect(i%8 * 128, (7-i/8) * 128, 128, 128);
                plants[i] = Sprite.Create(treeSheet, cell, new Vector2(.5f, 6f/128), 24, 0, SpriteMeshType.FullRect);
                plants[i].name = "CayRungPixel/" + names[i/8];
            }

            // Plant IDs and positions come from the exact Blender build, not
            // estimates from a canopy's partly occluded bounding box.
            var forest = new Dictionary<Vector2Int, ForestBatch>();
            using var reader = new BinaryReader(new MemoryStream(locations));
            for (int i = 0; i < locations.Length; i += PlantStride)
            {
                int id = reader.ReadUInt16();
                int cell = reader.ReadByte();
                bool mirror = reader.ReadByte() != 0;
                float x = reader.ReadSingle(), y = reader.ReadSingle();
                float z = reader.ReadSingle(), size = reader.ReadSingle();
                lastPlant = id;
                // Keep the new pass and the stairs beyond the northern gate clear.
                if (Mathf.Abs(x - 20) < 3f && y >= 70 && y <= 86) continue;
                // The stream starts a little south of the waterfall mask. Set
                // the decorative bushes at that join back on the dry banks.
                if (shoreSheet && cell/8 == 6 && y > 72.5f && y < 76 &&
                    Mathf.Abs(Mathf.Abs(x)-29.2f) < 1.7f)
                    x = Mathf.Sign(x) * (29.2f + Mathf.Sign(Mathf.Abs(x)-29.2f)*1.76f);
                // Match the bank-side trunk in tong_mon_walls.clear_bridge_decks.
                if (id == 127 && x == 30.5f && y == 19.5f) y = 20.75f;
                var root = TongMonView.ToView(new Vector2(x,y),z);
                if (root.x+size*.5f < -80 || root.x-size*.5f > 80 ||
                    root.y+size < -40 || root.y-size/16 > 64) continue;
                // The distant mountain forest has no walkable paths. Batch its
                // crowns by region, keeping the foreground trees individually
                // selectable by the same occlusion test as the buildings.
                if (id > 498 && z != 0)
                {
                    var key = Vector2Int.FloorToInt((Vector2)root/16);
                    if (!forest.TryGetValue(key, out var batch)) forest.Add(key, batch = new ForestBatch());
                    batch.Add(root, size, cell, mirror);
                }
                else
                {
                    PlaceArt(names[cell/8], plants[cell], id, x, root.y, y, size, size, mirror);
                    if (cell < 48) AddFallingLeaves(id, cell, root, size, mirror);
                }
            }
            PrepareLeaves();
            foreach (var batch in forest.Values)
            {
                var treeMesh = new Mesh { name = "Rừng ven núi", hideFlags = HideFlags.DontSave };
                treeMesh.SetVertices(batch.points);
                treeMesh.SetUVs(0, batch.uv);
                treeMesh.SetTriangles(batch.triangles, 0);
                var bounds = treeMesh.bounds;
                bounds.Expand(new Vector3(.65f, .18f, 0));
                treeMesh.bounds = bounds;
                forestMeshes.Add(treeMesh);
                var region = new GameObject("Rừng ven núi");
                region.transform.SetParent(transform, false);
                region.AddComponent<MeshFilter>().sharedMesh = treeMesh;
                var renderer = region.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = distantTrees;
                renderer.sortingOrder = -994;
            }
        }

        // Inset the top vertices by less than half a texel so the shader can
        // identify their atlas row. No visible pixel centre is cropped.
        private static float RowPixel(float y) => Mathf.Min(y, 127.875f);

        private static (Vector2[] vertices, ushort[] triangles) WindGrid(int columns, params int[] rows)
        {
            int stride = columns + 1;
            var vertices = new Vector2[stride * rows.Length];
            var indices = new ushort[columns * (rows.Length - 1) * 6];
            int t = 0;
            for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x <= columns; x++)
            {
                int a = y * stride + x;
                vertices[a] = new Vector2(x*128f/columns, RowPixel(rows[y]));
                if (y == 0 || x == 0) continue;
                indices[t++] = (ushort)(a-stride-1);
                indices[t++] = (ushort)(a-1);
                indices[t++] = (ushort)(a-stride);
                indices[t++] = (ushort)(a-stride);
                indices[t++] = (ushort)(a-1);
                indices[t++] = (ushort)a;
            }
            return (vertices, indices);
        }

        private sealed class ForestBatch
        {
            // Two columns suffice for distant silhouettes. They remain batched.
            private static readonly (Vector2[] vertices, ushort[] triangles) Grid = WindGrid(2, 0, 16, 56, 92, 128);
            internal readonly List<Vector3> points = new();
            internal readonly List<Vector2> uv = new();
            internal readonly List<int> triangles = new();

            internal void Add(Vector3 root, float size, int cell, bool mirror)
            {
                int start = points.Count;
                foreach (var pixel in Grid.vertices)
                {
                    float u = pixel.x/128f, v = pixel.y/128f;
                    float rise = (v-6f/128)*size;
                    points.Add(root+new Vector3((u-.5f)*size, rise, -.18f-rise*DepthPerHeight));
                    uv.Add(new Vector2((cell%8+(mirror ? 1-u : u))/8f, (7-cell/8+v)/8f));
                }
                foreach (int index in Grid.triangles) triangles.Add(start+index);
            }
        }

        private void ReleaseNature()
        {
            if (leafMesh) Destroy(leafMesh);
            if (leafSheet) Destroy(leafSheet);
            foreach (var plant in plants) if (plant) Destroy(plant);
            foreach (var mesh in forestMeshes) if (mesh) Destroy(mesh);
            if (distantTrees) Destroy(distantTrees);
        }
    }
}
