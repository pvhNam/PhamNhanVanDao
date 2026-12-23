using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Thanh Huyền Tông dựng lại bằng Blender (Tools/Blender/tong_mon.py): cả tông môn là các ô ảnh render sẵn, mỗi ô có
    /// ảnh màu, ảnh độ sâu, số hiệu vật che, ảnh khi bỏ vật che và ảnh đèn đêm (shader TongMonBackdrop). Kèm theo là lưới
    /// độ cao của mặt đất đi được và độ rọi nắng, để <see cref="TongMonView"/> đặt nhân vật đúng độ cao và tối đi khi vào
    /// bóng râm, và bản đồ che (số hiệu + độ sâu thô) để biết vật nào đang che nhân vật: cả vật đó mờ đi.
    /// Toạ độ: mặt bằng (x đông, y bắc, mét) cho va chạm; màn hình u = x, v = 0.5 y + 0.866 z, độ sâu d = 0.866 y − 0.5 z.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class TongMonBackdrop : MonoBehaviour
    {
        [Serializable]
        public sealed class Tile
        {
            public string name;
            [Tooltip("Vùng màn hình (u, v) ô ảnh phủ.")] public Rect area;
            public Texture2D color;
            public Texture2D behind;
            public Texture2D depth;
            [Tooltip("Số hiệu vật che (16 bit): cả vật cùng số hiệu mờ đi cùng nhau.")] public Texture2D ids;
            public Texture2D lamps;
            [Tooltip("Mặt nạ chuyển động: R mặt nước, G thác (1) và bọt chân thác (0,5), B lá đung đưa.")]
            public Texture2D motion;
        }

        private static readonly int SkyId = Shader.PropertyToID("_TongMonSky");
        private static readonly int LookId = Shader.PropertyToID("_TongMonLook");
        private static readonly int FadeId = Shader.PropertyToID("_TongMonFade");
        private static readonly int MotionId = Shader.PropertyToID("_TongMonMotion");
        // hình đứng thẳng: lên cao một đơn vị màn hình thì gần camera thêm tan 30°
        private static readonly float DepthPerHeight = Mathf.Tan(30f * Mathf.Deg2Rad);
        private static readonly float SinElevation = Mathf.Sin(30f * Mathf.Deg2Rad);
        private static readonly float CosElevation = Mathf.Cos(30f * Mathf.Deg2Rad);
        private const int FadeTableSize = 256;

        // Tọa độ TrainingPost trong tong_mon_layout.py. Cùng một danh sách cho nền sân và bia tập.
        internal static readonly Vector2[] TrainingSites =
            Array.ConvertAll(Core.PostState.TrainingSites, site => new Vector2(site.x, site.y));

        [SerializeField] private Shader shader;
        [SerializeField] private Tile[] tiles = Array.Empty<Tile>();
        [Tooltip("Độ sâu trong ảnh 16 bit đi từ −depthHalf đến +depthHalf.")]
        [SerializeField] private float depthHalf = 128f;
        [Tooltip("Vùng màn hình cả nền phủ (camera không đi ra ngoài).")]
        [SerializeField] private Rect bounds;

        [Header("Lưới mặt bằng")]
        [SerializeField] private TextAsset heights;
        [SerializeField] private TextAsset wallGrid;
        private byte[] wallCells;
        [SerializeField] private TextAsset shade;
        [SerializeField] private Vector2 gridOrigin;
        [SerializeField, Min(0.01f)] private float gridCell = 0.25f;
        [SerializeField] private Vector2Int gridSize;

        [Header("Vật che nhân vật")]
        [Tooltip("Bản đồ che (gzip): số hiệu vật rồi độ sâu, uint16, theo lưới màn hình.")]
        [SerializeField] private TextAsset cover;
        [SerializeField] private Vector2 coverOrigin;
        [SerializeField, Min(1f)] private float coverPpu = 8f;
        [SerializeField] private Vector2Int coverSize;
        [Tooltip("Vật che mờ tới mức này (0 = rõ, 1 = mất hẳn).")]
        [SerializeField, Range(0f, 1f)] private float seeThrough = 0.6f;
        [SerializeField, Min(0.01f)] private float fadeSeconds = 0.2f;
        [Tooltip("Vật phải che ít nhất chừng này điểm của hình nhân vật (mỗi điểm 1/8 đơn vị) mới mờ.")]
        [SerializeField, Min(1)] private int minCoveredPoints = 3;
        [Tooltip("Chỗ vật che thấp hơn chân nhân vật cộng chừng này (mét) không tính là che: sàn, bệ, bậc thềm dưới " +
                 "chân hay cạnh chân không làm cả toà nhà mờ đi. Chỉ phần cao hơn (tường, cột, mái, tán cây) mới tính.")]
        [SerializeField, Min(0f)] private float lowCover = 0.7f;

        [Header("Ngày đêm")]
        [SerializeField] private DayNightCycle sky;
        [SerializeField] private Light2D globalLight;
        [Tooltip("Độ sáng lớp đèn đêm khi trời tối hẳn.")]
        [SerializeField, Min(0f)] private float lampStrength = 1.25f;

        [Header("Chuyển động (mặt nạ M)")]
        [SerializeField] private bool animate = true;
        [Tooltip("Độ lay của tán cây. Mặc định 0,06 cho gió nhẹ. Đặt 0 để cây đứng yên và giữ chuyển động của nước.")]
        [SerializeField, Range(0f, 0.2f)] private float swayAmount = 0.06f;
        [Tooltip("Nhịp gợn sóng và dòng chảy, 0,025 là tốc độ mặc định.")]
        [SerializeField, Range(0f, 0.1f)] private float rippleAmount = 0.025f;
        [Tooltip("Vệt nước thác trôi xuống nhanh chừng này (đơn vị màn hình mỗi giây).")]
        [SerializeField, Range(0f, 10f)] private float fallsSpeed = 3.2f;

        private float[] height;
        private byte[] light;
        private ushort[] coverIds;
        private ushort[] coverDepth;
        private Material[] materials = Array.Empty<Material>();
        private Mesh[] meshes = Array.Empty<Mesh>();

        private Texture2D fadeTable;
        private readonly byte[] fadeBytes = new byte[FadeTableSize * FadeTableSize];
        private readonly float[] fades = new float[FadeTableSize * FadeTableSize];
        private readonly List<int> fading = new List<int>();
        private readonly HashSet<int> fadingSet = new HashSet<int>();
        private readonly HashSet<int> covering = new HashSet<int>();
        private readonly Dictionary<int, int> counts = new Dictionary<int, int>();
        private Vector3 heroFeet;
        private float heroGround;
        private Rect heroImage;
        private int heroFrame = -10;

        public Rect Bounds => bounds;
        internal float ForegroundDepth => -depthHalf;
        public const string CollisionName = "Thanh Huyền Tông • va chạm";

        public void Configure(Shader backdropShader, Tile[] backdropTiles, float halfDepth, Rect area, TextAsset heightData,
            TextAsset wallData, TextAsset shadeData, Vector2 origin, float cell, Vector2Int size, DayNightCycle cycle, Light2D global)
        {
            shader = backdropShader;
            tiles = backdropTiles;
            depthHalf = halfDepth;
            bounds = area;
            heights = heightData;
            wallGrid = wallData;
            shade = shadeData;
            gridOrigin = origin;
            gridCell = cell;
            gridSize = size;
            sky = cycle;
            globalLight = global;
        }

        /// <summary>Bản đồ che: lưới màn hình bắt đầu ở <paramref name="origin"/>, <paramref name="ppu"/> điểm mỗi đơn vị.</summary>
        public void ConfigureCover(TextAsset coverData, Vector2 origin, float ppu, Vector2Int size)
        {
            cover = coverData;
            coverOrigin = origin;
            coverPpu = ppu;
            coverSize = size;
        }

        private void Awake()
        {
            ReadGrid();
            ReadCover();
            PrepareCourtyard();
            PrepareArchitecture();
            fadeTable = new Texture2D(FadeTableSize, FadeTableSize, TextureFormat.R8, false, true)
            {
                name = "Độ mờ vật che", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            fadeTable.SetPixelData(fadeBytes, 0);
            fadeTable.Apply(false);
            Shader.SetGlobalTexture(FadeId, fadeTable);
            if (shader == null)
            {
                Debug.LogError("Thiếu shader nền Thanh Huyền Tông.", this);
                return;
            }
            materials = new Material[tiles.Length];
            meshes = new Mesh[tiles.Length];
            for (int i = 0; i < tiles.Length; i++)
                (materials[i], meshes[i]) = BuildTile(tiles[i]);
            UpdateSky();
        }

        private void LateUpdate()
        {
            if (!windReady && plants[0]) PrepareWind();
            UpdateSky();
            UpdateFades();
            FadeArchitecture();
            UpdateLeaves();
        }

        private void UpdateSky()
        {
            Color tint = Color.white;
            if (globalLight != null)
                tint = globalLight.color * globalLight.intensity;
            float night = sky != null ? sky.Darkness : 0f;
            Shader.SetGlobalVector(SkyId, new Vector4(tint.r, tint.g, tint.b, night));
            Shader.SetGlobalVector(LookId, new Vector4(lampStrength, seeThrough, coverIds != null ? 1f : 0f, 0f));
            Shader.SetGlobalVector(MotionId, new Vector4(swayAmount, rippleAmount, fallsSpeed, animate ? 1f : 0f));
        }

        /// <summary>
        /// Chỗ hình nhân vật trên màn hình lúc này: <paramref name="feet"/> là bàn chân (u, v, độ sâu của hình),
        /// <paramref name="image"/> là khung hình nhân vật (u, v), <paramref name="ground"/> là độ cao bàn chân (mét, cả
        /// khi đang nhảy, bay). Vật nào nằm trước, cao hơn đầu gối và đè lên hình thì cả vật mờ đi.
        /// </summary>
        public void TrackHero(Vector3 feet, Rect image, float ground)
        {
            heroFeet = feet;
            heroGround = ground;
            heroImage = image;
            heroFrame = Time.frameCount;
        }

        /// <summary>Không còn nhân vật trong cảnh: mọi vật hiện rõ lại.</summary>
        public void ForgetHero() => heroFrame = -10;

        private void UpdateFades()
        {
            covering.Clear();
            if (coverIds != null && Time.frameCount - heroFrame <= 1)
                FindCovering();
            foreach (int id in covering)
                if (fadingSet.Add(id))
                    fading.Add(id);
            if (fading.Count == 0)
                return;

            float step = Time.deltaTime / fadeSeconds;
            bool changed = false;
            for (int k = fading.Count - 1; k >= 0; k--)
            {
                int id = fading[k];
                bool hides = covering.Contains(id);
                float value = Mathf.MoveTowards(fades[id], hides ? 1f : 0f, step);
                fades[id] = value;
                byte stored = (byte)Mathf.RoundToInt(value * 255f);
                if (fadeBytes[id] != stored)
                {
                    fadeBytes[id] = stored;
                    changed = true;
                }
                if (!hides && value <= 0f)
                {
                    fading.RemoveAt(k);
                    fadingSet.Remove(id);
                }
            }
            if (changed && fadeTable != null)
            {
                fadeTable.SetPixelData(fadeBytes, 0);
                fadeTable.Apply(false);
            }
        }

        /// <summary>
        /// Vật che: số hiệu ở các điểm của hình nhân vật (phần trên bàn chân) mà vật nằm trước hình và cao hơn đầu gối
        /// nhân vật. Sàn, bệ, bậc thềm của một toà nhà thuộc cùng số hiệu với toà nhà; nếu tính cả chúng thì đứng sát
        /// bệ (hay trên bệ mà lưới độ cao thấp hơn mặt bệ) cũng làm cả toà nhà mờ, dù nhân vật không hề bị che.
        /// </summary>
        private void FindCovering()
        {
            counts.Clear();
            float step = 1f / coverPpu;
            // dưới bàn chân là mặt đất, sàn nhà, mặt cầu nhân vật đang đứng: không tính
            float bottom = Mathf.Max(heroImage.yMin, heroFeet.y + 0.12f);
            int rows = Mathf.FloorToInt((heroImage.yMax - bottom) * coverPpu);
            int columns = Mathf.FloorToInt(heroImage.width * coverPpu);
            float toDepth = 2f * depthHalf / 65535f;
            float knee = heroGround + lowCover;
            for (int r = 0; r < rows; r++)
            {
                float v = bottom + (r + 0.5f) * step;
                int cy = Mathf.FloorToInt((v - coverOrigin.y) * coverPpu);
                if (cy < 0 || cy >= coverSize.y)
                    continue;
                // độ sâu của hình nhân vật ở độ cao này (hình đứng thẳng trong cảnh, nghiêng về camera)
                float heroDepth = heroFeet.z - (v - heroFeet.y) * DepthPerHeight;
                for (int c = 0; c < columns; c++)
                {
                    float u = heroImage.xMin + (c + 0.5f) * step;
                    int cx = Mathf.FloorToInt((u - coverOrigin.x) * coverPpu);
                    if (cx < 0 || cx >= coverSize.x)
                        continue;
                    int i = cy * coverSize.x + cx;
                    int id = coverIds[i];
                    if (id == 0)
                        continue;
                    float depth = coverDepth[i] * toDepth - depthHalf;
                    if (depth >= heroDepth - 0.05f)
                        continue;
                    // độ cao thật của chỗ vật đó (v = y sin + z cos, d = y cos − z sin nên z = v cos − d sin)
                    if (v * CosElevation - depth * SinElevation < knee)
                        continue;
                    counts[id] = counts.TryGetValue(id, out int n) ? n + 1 : 1;
                }
            }
            foreach (KeyValuePair<int, int> pair in counts)
                if (pair.Value >= minCoveredPoints)
                    covering.Add(pair.Key);
        }

        // Lớp B có sẵn mặt sân trống. Lấy số hiệu cọc ở giữa thân để giữ nguyên tường phía trước.
        private void ClearTrainingPosts(Material material, Rect area)
        {
            if (coverIds == null) return;
            Vector4[] sites = null;
            int count = 0;
            foreach (Vector2 feet in TrainingSites)
            {
                Vector3 p = TongMonView.ToView(feet, HeightAt(feet));
                if (!area.Overlaps(new Rect(p.x - .5f, p.y - .4f, 1.7f, 2.4f))) continue;
                int x = Mathf.FloorToInt((p.x - coverOrigin.x) * coverPpu);
                int y = Mathf.FloorToInt((p.y + .85f - coverOrigin.y) * coverPpu);
                if (x < 0 || x >= coverSize.x || y < 0 || y >= coverSize.y) continue;
                int id = coverIds[y * coverSize.x + x];
                if (id == 0) continue;
                sites ??= new Vector4[TrainingSites.Length];
                sites[count++] = new Vector4(p.x, p.y, id, 0f);
            }
            if (count == 0) return;
            material.SetVectorArray("_TrainingSites", sites);
            material.SetInt("_TrainingCount", count);
        }

        private (Material, Mesh) BuildTile(Tile tile)
        {
            var material = new Material(shader) { name = "Nền " + tile.name, hideFlags = HideFlags.DontSave };
            material.SetTexture("_MainTex", tile.color);
            if (shoreSheet) material.SetTexture("_ShoreSheet", shoreSheet);
            if (crossingSheet) material.SetTexture("_CrossingSheet", crossingSheet);
            if (VillageReady)
            {
                material.SetTexture("_VillageSheet", villageSheet);
                material.SetFloatArray("_GardenRows",gardenRows);
                material.SetVectorArray("_Doorsteps", doorsteps);
                material.SetFloat("_FullPixelMap", FullPixelMap ? 1 : 0);
            }
            SetPaving(material);
            if (tiledArt)
            {
                material.SetVectorArray("_BuildingCuts", trims);
                if (lastPlant != 0)
                {
                    material.SetFloat("_LastPlant", lastPlant);
                    material.SetTexture("_CliffSheet", cliffSheet);
                }
            }
            material.SetTexture("_BehindTex", tile.behind != null ? tile.behind : tile.color);
            material.SetTexture("_DepthTex", tile.depth);
            material.SetTexture("_IdTex", tile.ids != null ? tile.ids : Texture2D.blackTexture);
            // số hiệu chỉ đọc đúng khi ảnh giữ nguyên 16 bit, không sRGB, không mipmap (TongMonImport đặt sẵn)
            if (tile.ids != null && (tile.ids.format != TextureFormat.R16 || tile.ids.mipmapCount > 1))
                Debug.LogError($"Ảnh số hiệu vật che {tile.ids.name} đang ở dạng {tile.ids.format}, không phải R16: vật che " +
                               "ở ô này sẽ không mờ. Chuột phải thư mục Assets/Art/TongMon → Reimport.", this);
            material.SetTexture("_LampTex", tile.lamps != null ? tile.lamps : Texture2D.blackTexture);
            material.SetTexture("_MotionTex", tile.motion != null ? tile.motion : Texture2D.blackTexture);
            material.SetFloat("_DepthHalf", depthHalf);
            Rect r = tile.area;
            material.SetVector("_Area", new Vector4(r.x, r.y, r.width, r.height));
            if (!FullPixelMap && tile.behind && tile.ids) ClearTrainingPosts(material, r);

            var mesh = new Mesh { name = "Ô nền " + tile.name, hideFlags = HideFlags.DontSave };
            mesh.vertices = new[]
            {
                new Vector3(r.xMin, r.yMin, 0f), new Vector3(r.xMin, r.yMax, 0f),
                new Vector3(r.xMax, r.yMax, 0f), new Vector3(r.xMax, r.yMin, 0f),
            };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            // shader ghi độ sâu riêng: khung bao rộng theo z để không bị loại khỏi khung nhìn
            mesh.bounds = new Bounds(new Vector3(r.center.x, r.center.y, 0f), new Vector3(r.width, r.height, depthHalf * 2f));

            var go = new GameObject("Ô nền " + tile.name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = -1000;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return (material, mesh);
        }

        private void ReadGrid()
        {
            int count = gridSize.x * gridSize.y;
            wallCells = wallGrid ? wallGrid.bytes : null;
            if (wallCells == null || wallCells.Length != count)
            {
                wallCells = null;
                Debug.LogError("Thiếu hoặc sai kích thước TongMon_Walls.bytes.", this);
            }
            height = new float[count];
            light = new byte[count];
            if (heights != null && heights.bytes.Length >= count * 2)
            {
                byte[] raw = heights.bytes;
                for (int i = 0; i < count; i++)
                    height[i] = (short)(raw[2 * i] | (raw[2 * i + 1] << 8)) * 0.01f;
            }
            else
            {
                Debug.LogError("Thiếu hoặc sai kích thước lưới độ cao Thanh Huyền Tông.", this);
            }
            if (shade != null && shade.bytes.Length >= count)
                Array.Copy(shade.bytes, light, count);
            else
                for (int i = 0; i < count; i++)
                    light[i] = 255;
        }

        private void ReadCover()
        {
            coverIds = null;
            coverDepth = null;
            int count = coverSize.x * coverSize.y;
            if (cover == null || count <= 0)
            {
                Debug.LogWarning("Thanh Huyền Tông chưa có bản đồ che: vật che nhân vật sẽ không mờ đi.", this);
                return;
            }
            byte[] raw;
            using (var input = new GZipStream(new MemoryStream(cover.bytes), CompressionMode.Decompress))
            using (var output = new MemoryStream(count * 4))
            {
                input.CopyTo(output);
                raw = output.ToArray();
            }
            if (raw.Length != count * 4)
            {
                Debug.LogError($"Bản đồ che Thanh Huyền Tông sai kích thước ({raw.Length} byte, cần {count * 4}).", this);
                return;
            }
            coverIds = new ushort[count];
            coverDepth = new ushort[count];
            Buffer.BlockCopy(raw, 0, coverIds, 0, count * 2);
            Buffer.BlockCopy(raw, count * 2, coverDepth, 0, count * 2);
        }

        // Giữ mép chân ở tâm ô đầu tiên phía trong viền, đủ xa để đáp sát biên.
        internal bool HasFlightGrid => wallCells != null && gridSize.x > 2 && gridSize.y > 2;
        internal Vector2 ClampFlight(Vector2 point, Vector2 half)
        {
            Vector2 margin = half + Vector2.one * (1.5f * gridCell);
            Vector2 min = gridOrigin + margin;
            Vector2 max = gridOrigin + (Vector2)gridSize * gridCell - margin;
            return new Vector2(Mathf.Clamp(point.x, min.x, max.x), Mathf.Clamp(point.y, min.y, max.y));
        }

        // Tìm theo từng vành quanh chỗ xin đáp. Có thể bay qua cả cụm nhà, hồ và vách núi.
        internal bool FindLanding(Vector2 from, Vector2 half, Func<Vector2, bool> clear, out Vector2 landing)
        {
            landing = from;
            int best = int.MaxValue;
            int limit = Mathf.Max(gridSize.x, gridSize.y);
            for (int r = 1; r < limit && r * r < best; r++)
            {
                for (int i = -r; i < r; i++)
                {
                    int distance = r * r + i * i;
                    if (distance >= best) continue;
                    Vector2 offset = new Vector2(i, r) * gridCell;
                    for (int side = 0; side < 4; side++)
                    {
                        Vector2 point = from + offset;
                        if (WallAt(point, half) == 0 && clear(point))
                        {
                            best = distance;
                            landing = point;
                            break;
                        }
                        offset = new Vector2(offset.y, -offset.x);
                    }
                }
            }
            return best < int.MaxValue;
        }

        // 0 = đất đáp được, 255 = cấm đáp và cấm nhảy qua. Các ô khác là cao độ chân tường (dm + 1).
        internal int WallAt(Vector2 feet, Vector2 half)
        {
            if (wallCells == null) return 255;
            Vector2 lo = (feet - half - gridOrigin) / gridCell;
            Vector2 hi = (feet + half - gridOrigin) / gridCell;
            if (lo.x < 0 || lo.y < 0 || hi.x >= gridSize.x || hi.y >= gridSize.y) return 255;
            int wall = 0;
            for (int y = (int)lo.y; y <= (int)hi.y; y++)
                for (int x = (int)lo.x; x <= (int)hi.x; x++)
                    wall = Mathf.Max(wall, wallCells[y * gridSize.x + x]);
            return wall;
        }

        /// <summary>Độ cao mặt đất đi được (mét) tại một điểm mặt bằng.</summary>
        public float HeightAt(Vector2 plan) => Sample(plan, (i) => height[i]) + PlatformLift(plan);

        /// <summary>Độ rọi nắng của mặt đất: 1 nắng thẳng, 0 bóng râm sâu.</summary>
        public float SunAt(Vector2 plan) => Sample(plan, (i) => light[i] / 255f);

        private float Sample(Vector2 plan, Func<int, float> value)
        {
            if (gridSize.x < 2 || gridSize.y < 2 || height == null)
                return 0f;
            float fx = (plan.x - gridOrigin.x) / gridCell - 0.5f;
            float fy = (plan.y - gridOrigin.y) / gridCell - 0.5f;
            int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, gridSize.x - 2);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(fy), 0, gridSize.y - 2);
            float tx = Mathf.Clamp01(fx - x0), ty = Mathf.Clamp01(fy - y0);
            int i = y0 * gridSize.x + x0;
            float a = Mathf.Lerp(value(i), value(i + 1), tx);
            float b = Mathf.Lerp(value(i + gridSize.x), value(i + gridSize.x + 1), tx);
            return Mathf.Lerp(a, b, ty);
        }

        private void OnDestroy()
        {
            Shader.SetGlobalVector(LookId, new Vector4(lampStrength, seeThrough, 0f, 0f));
            Shader.SetGlobalVector(MotionId, Vector4.zero);
            if (fadeTable != null)
                Destroy(fadeTable);
            if (tiledArt) Destroy(tiledArt);
            if (sanctuaryArt) Destroy(sanctuaryArt);
            if (skirtArt) Destroy(skirtArt);
            ReleaseFronts();
            ReleaseNature();
            foreach (Material m in materials)
                if (m != null)
                    Destroy(m);
            foreach (Mesh m in meshes)
                if (m != null)
                    Destroy(m);
        }
    }
}
