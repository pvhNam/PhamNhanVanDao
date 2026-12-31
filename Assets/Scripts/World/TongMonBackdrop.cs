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
    /// Thế giới mở dùng chính lớp này cho từng vùng (Tools/Blender/the_gioi.py): nhiều nền nạp cùng lúc, mỗi nền trả lời
    /// độ cao trong lõi mặt bằng của mình (<see cref="WorldGround"/>), bảng mờ vật che dùng chung (<see cref="WorldLook"/>).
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
            [Tooltip("Màu không có bóng nắng vẽ sẵn (G_). Để trống: ô này giữ ánh sáng cũ.")] public Texture2D plain;
            [Tooltip("Hướng mặt, vật liệu, độ dày của cảnh (N_).")] public Texture2D facing;
            [Tooltip("Độ sâu của bậc đá, đá, đài trận nằm sau vật che (E_). Để trống: sau vật che không có thứ nào như vậy.")]
            public Texture2D hidden;
        }

        private static readonly int SkyId = Shader.PropertyToID("_TongMonSky");
        private static readonly int LookId = Shader.PropertyToID("_TongMonLook");
        private static readonly int MotionId = Shader.PropertyToID("_TongMonMotion");
        // hình đứng thẳng: lên cao một đơn vị màn hình thì gần camera thêm tan 30°
        private static readonly float DepthPerHeight = Mathf.Tan(30f * Mathf.Deg2Rad);
        private static readonly float SinElevation = Mathf.Sin(30f * Mathf.Deg2Rad);
        private static readonly float CosElevation = Mathf.Cos(30f * Mathf.Deg2Rad);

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
        [Tooltip("Lưới bờ bậc của vùng (thế giới mở): chỗ nhảy qua được, xem StepJump.")]
        [SerializeField] private TextAsset banks;
        private byte[] bankCells;
        [Tooltip("Lưới ngự kiếm của vùng (thế giới mở): vật cản cao chừng nào, xem WorldFlight.")]
        [SerializeField] private TextAsset flight;
        private byte[] flightCells;
        // chỗ có mái trên đầu: lớp thứ hai (bắt đầu từ roofLayer) của lưới tường ở tông môn, của lưới ngự kiếm ở thế giới mở
        private byte[] roofCells;
        private int roofLayer;
        [SerializeField] private TextAsset shade;
        [SerializeField] private Vector2 gridOrigin;
        [SerializeField, Min(0.01f)] private float gridCell = 0.25f;
        [SerializeField] private Vector2Int gridSize;
        [Tooltip("Lõi mặt bằng của vùng (thế giới mở): đa giác ranh giới vùng; điểm nằm trong thì nền này trả lời độ " +
                 "cao. Để trống là cả lưới.")]
        [SerializeField] private Vector2[] core = Array.Empty<Vector2>();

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

        public Rect Bounds => bounds;
        internal float ForegroundDepth => -depthHalf;
        public const string CollisionName = "Thanh Huyền Tông • va chạm";

        internal bool HasCover => coverIds != null;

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

        /// <summary>Lõi mặt bằng của vùng trong thế giới mở: đa giác ranh giới, điểm nằm trong thì nền này trả lời độ cao.</summary>
        public void ConfigureCore(Vector2[] polygon) => core = polygon ?? Array.Empty<Vector2>();

        /// <summary>Lưới bờ bậc, cùng lưới với độ cao: mỗi ô một byte, 0 là đi được, còn lại là cờ <see cref="Bank"/>, <see cref="Blocked"/>.</summary>
        public void ConfigureBanks(TextAsset data) => banks = data;

        /// <summary>Lưới ngự kiếm (Tools/Blender/the_gioi_bay.py), cùng lưới với độ cao, hai lớp byte nối nhau.</summary>
        public void ConfigureFlight(TextAsset data) => flight = data;

        /// <summary>Nền một vùng của thế giới mở (có lõi mặt bằng); tông môn thì không.</summary>
        private bool IsRegion => core != null && core.Length >= 3;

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
            if (!IsRegion)
            {
                PrepareCourtyard();
                PrepareArchitecture();
            }
            // vùng của thế giới mở nằm trong scene riêng: ngày đêm và ánh sáng chung ở scene gốc, tìm lúc chạy
            if (sky == null)
                sky = FindAnyObjectByType<DayNightCycle>();
            if (globalLight == null)
                foreach (Light2D light in FindObjectsByType<Light2D>())
                    if (light.lightType == Light2D.LightType.Global)
                    {
                        globalLight = light;
                        break;
                    }
            if (shader == null)
            {
                Debug.LogError("Thiếu shader nền Thanh Huyền Tông.", this);
                return;
            }
            materials = new Material[tiles.Length];
            meshes = new Mesh[tiles.Length];
            for (int i = 0; i < tiles.Length; i++)
            {
                (materials[i], meshes[i]) = BuildTile(tiles[i]);
                SetSunLayers(materials[i], i);
            }
        }

        private void OnEnable()
        {
            WorldLook.Add(this);
            UpdateSky();
        }

        private void OnDisable()
        {
            if (!WorldLook.Remove(this))
                return;
            // hết nền: tắt bảng mờ và chuyển động cho các thứ khác còn dùng shader
            Shader.SetGlobalVector(LookId, new Vector4(lampStrength, seeThrough, 0f, 0f));
            Shader.SetGlobalVector(MotionId, Vector4.zero);
        }

        private void LateUpdate()
        {
            if (WorldLook.FirstThisFrame())
            {
                UpdateSky();
                WorldLook.UpdateFades(fadeSeconds, minCoveredPoints);
                if (IsRegion) WorldSun.Tick(sky);
            }
            if (IsRegion) return;
            if (!windReady && plants[0]) PrepareWind();
            FadeArchitecture();
            UpdateLeaves();
        }

        /// <summary>Khoảng cách mặt bằng từ một điểm tới lõi của nền này (0 khi nằm trong).</summary>
        public float DistanceTo(Vector2 plan)
        {
            if (core != null && core.Length >= 3)
                return PlanPolygon.Distance(core, plan);
            var r = new Rect(gridOrigin, new Vector2(gridSize.x * gridCell, gridSize.y * gridCell));
            float dx = Mathf.Max(r.xMin - plan.x, 0f, plan.x - r.xMax);
            float dy = Mathf.Max(r.yMin - plan.y, 0f, plan.y - r.yMax);
            return dx > 0f || dy > 0f ? Mathf.Sqrt(dx * dx + dy * dy) : 0f;
        }

        private void UpdateSky()
        {
            Color tint = Color.white;
            if (globalLight != null)
                tint = globalLight.color * globalLight.intensity;
            float night = sky != null ? sky.Darkness : 0f;
            Shader.SetGlobalVector(SkyId, new Vector4(tint.r, tint.g, tint.b, night));
            Shader.SetGlobalVector(LookId, new Vector4(lampStrength, seeThrough, WorldLook.AnyCover ? 1f : 0f, 0f));
            Shader.SetGlobalVector(MotionId, new Vector4(swayAmount, rippleAmount, fallsSpeed, animate ? 1f : 0f));
        }

        /// <summary>
        /// Đếm điểm che: số hiệu ở các điểm của hình nhân vật (phần trên bàn chân) mà vật nằm trước hình và cao hơn đầu
        /// gối nhân vật (<see cref="WorldLook.HeroFeet"/>, <see cref="WorldLook.HeroImage"/>). Sàn, bệ, bậc thềm của một
        /// toà nhà thuộc cùng số hiệu với toà nhà; nếu tính cả chúng thì đứng sát bệ (hay trên bệ mà lưới độ cao thấp hơn
        /// mặt bệ) cũng làm cả toà nhà mờ, dù nhân vật không hề bị che. Hình nhân vật vắt qua ô của hai vùng thì mỗi vùng
        /// đếm phần nằm trên bản đồ che của mình.
        /// </summary>
        internal void CountCovering(Dictionary<int, int> counts)
        {
            if (coverIds == null)
                return;
            Vector3 heroFeet = WorldLook.HeroFeet;
            Rect heroImage = WorldLook.HeroImage;
            float step = 1f / coverPpu;
            // dưới bàn chân là mặt đất, sàn nhà, mặt cầu nhân vật đang đứng: không tính
            float bottom = Mathf.Max(heroImage.yMin, heroFeet.y + 0.12f);
            int rows = Mathf.FloorToInt((heroImage.yMax - bottom) * coverPpu);
            int columns = Mathf.FloorToInt(heroImage.width * coverPpu);
            float toDepth = 2f * depthHalf / 65535f;
            float knee = WorldLook.HeroGround + lowCover;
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
            if (tile.hidden != null) material.SetTexture("_HiddenTex", tile.hidden);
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
            roofCells = null;
            if (wallCells != null && wallCells.Length == count * 2)
            {
                roofCells = wallCells;
                roofLayer = count;
            }
            else if (wallCells == null || wallCells.Length != count)
            {
                wallCells = null;
                // vùng thế giới chưa có lưới tường: nhảy đôi, ngự kiếm không vượt tường ở đó (WallCrossing)
                if (!IsRegion)
                    Debug.LogError("Thiếu hoặc sai kích thước TongMon_Walls.bytes.", this);
            }
            bankCells = banks ? banks.bytes : null;
            if (bankCells != null && bankCells.Length != count)
            {
                bankCells = null;
                Debug.LogError($"Lưới bờ bậc {banks.name} không khớp lưới độ cao: ở đây không nhảy qua bờ bậc được.", this);
            }
            flightCells = flight ? flight.bytes : null;
            if (flightCells != null && flightCells.Length != count * 2)
            {
                flightCells = null;
                Debug.LogError($"Lưới ngự kiếm {flight.name} không khớp lưới độ cao: ở đây ngự kiếm không bay qua vật cản được.", this);
            }
            if (flightCells != null)
            {
                roofCells = flightCells;
                roofLayer = count;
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

        private const byte Roofed = 255;        // lớp hai của lưới tường và lưới ngự kiếm (do_khoi.py)

        /// <summary>Khung chân này có ô nào nằm dưới mái không.</summary>
        internal bool RoofedAt(Vector2 feet, Vector2 half)
        {
            Vector2 lo = (feet - half - gridOrigin) / gridCell;
            Vector2 hi = (feet + half - gridOrigin) / gridCell;
            if (roofCells == null || lo.x < 0 || lo.y < 0 || hi.x >= gridSize.x || hi.y >= gridSize.y) return false;
            for (int y = (int)lo.y; y <= (int)hi.y; y++)
                for (int x = (int)lo.x; x <= (int)hi.x; x++)
                    if (roofCells[roofLayer + y * gridSize.x + x] == Roofed)
                        return true;
            return false;
        }

        // Bank: sườn bậc; Blocked: chặn hẳn; Ledge: mép đài truyền tống trận nhô cao hơn đất bên ngoài
        internal const int Bank = 1, Blocked = 2, Ledge = 4;

        /// <summary>Khung chân này chạm những loại ô nào: 0 chỉ đất đi được, cờ <see cref="Bank"/>, <see cref="Blocked"/>, <see cref="Ledge"/>.</summary>
        internal int BanksAt(Vector2 feet, Vector2 half)
        {
            if (bankCells == null) return Blocked;
            Vector2 lo = (feet - half - gridOrigin) / gridCell;
            Vector2 hi = (feet + half - gridOrigin) / gridCell;
            if (lo.x < 0 || lo.y < 0 || hi.x >= gridSize.x || hi.y >= gridSize.y) return Blocked;
            int kinds = 0;
            for (int y = (int)lo.y; y <= (int)hi.y; y++)
                for (int x = (int)lo.x; x <= (int)hi.x; x++)
                    kinds |= bankCells[y * gridSize.x + x];
            return kinds;
        }

        private const float FlightTop = 0.1f, FlightLift = 0.05f;       // đơn vị của hai lớp byte (the_gioi_bay.py)
        private const byte NoFlight = 255;

        internal bool HasFlight => flightCells != null;

        /// <summary>
        /// Những ô lưới ngự kiếm dưới khung chân này; false khi khung không nằm trọn trong lưới của vùng. Lưới của mọi vùng
        /// cắt ra từ một lưới chung nên vùng nào có khung này trong lưới thì trả lời cũng như nhau.
        /// </summary>
        internal bool FlightAt(Vector2 feet, Vector2 half, out FlightCells cells)
        {
            cells = new FlightCells { Surface = float.MinValue, Top = float.NegativeInfinity, Land = true };
            Vector2 lo = (feet - half - gridOrigin) / gridCell;
            Vector2 hi = (feet + half - gridOrigin) / gridCell;
            if (flightCells == null || lo.x < 0 || lo.y < 0 || hi.x >= gridSize.x || hi.y >= gridSize.y) return false;
            int count = gridSize.x * gridSize.y;
            for (int y = (int)lo.y; y <= (int)hi.y; y++)
                for (int x = (int)lo.x; x <= (int)hi.x; x++)
                {
                    int i = y * gridSize.x + x;
                    byte lift = flightCells[count + i];
                    float surface = height[i] + (lift == Roofed ? 0 : lift) * FlightLift;
                    cells.Surface = Mathf.Max(cells.Surface, surface);
                    byte top = flightCells[i];
                    if (top == 0) continue;
                    cells.Land = false;
                    cells.Top = top == NoFlight ? float.PositiveInfinity : Mathf.Max(cells.Top, surface + top * FlightTop);
                }
            return true;
        }

        /// <summary>Độ cao mặt đất, hay mặt nước nếu chỗ đó ngập (mét).</summary>
        internal float SurfaceAt(Vector2 plan)
        {
            float ground = HeightAt(plan);
            return FlightAt(plan, Vector2.zero, out FlightCells cells) && !cells.Land ? Mathf.Max(ground, cells.Surface) : ground;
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
