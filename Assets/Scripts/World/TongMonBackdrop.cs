using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Thanh Huyền Tông dựng lại bằng Blender (Tools/Blender/tong_mon.py): cả tông môn là các ô ảnh render sẵn, mỗi ô có
    /// ảnh màu, ảnh độ sâu, ảnh khi bỏ vật che và ảnh đèn đêm (shader TongMonBackdrop). Kèm theo là lưới độ cao của mặt
    /// đất đi được và độ rọi nắng, để <see cref="TongMonView"/> đặt nhân vật đúng độ cao và tối đi khi vào bóng râm.
    /// Toạ độ: mặt bằng (x đông, y bắc, mét) cho va chạm; màn hình u = x, v = 0.5 y + 0.866 z, độ sâu d = 0.866 y − 0.5 z.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TongMonBackdrop : MonoBehaviour
    {
        [Serializable]
        public sealed class Tile
        {
            public string name;
            [Tooltip("Vùng màn hình (u, v) ô ảnh phủ.")] public Rect area;
            public Texture2D color;
            public Texture2D behind;
            public Texture2D depth;
            public Texture2D lamps;
        }

        private static readonly int SkyId = Shader.PropertyToID("_TongMonSky");
        private static readonly int LookId = Shader.PropertyToID("_TongMonLook");
        private static readonly int HeroId = Shader.PropertyToID("_TongMonHero");

        [SerializeField] private Shader shader;
        [SerializeField] private Tile[] tiles = Array.Empty<Tile>();
        [Tooltip("Độ sâu trong ảnh 16 bit đi từ −depthHalf đến +depthHalf.")]
        [SerializeField] private float depthHalf = 128f;
        [Tooltip("Vùng màn hình cả nền phủ (camera không đi ra ngoài).")]
        [SerializeField] private Rect bounds;

        [Header("Lưới mặt bằng")]
        [SerializeField] private TextAsset heights;
        [SerializeField] private TextAsset shade;
        [SerializeField] private Vector2 gridOrigin;
        [SerializeField, Min(0.01f)] private float gridCell = 0.25f;
        [SerializeField] private Vector2Int gridSize;

        [Header("Ngày đêm")]
        [SerializeField] private DayNightCycle sky;
        [SerializeField] private Light2D globalLight;
        [Tooltip("Độ sáng lớp đèn đêm khi trời tối hẳn.")]
        [SerializeField, Min(0f)] private float lampStrength = 1.25f;
        [Tooltip("Vật che nhân vật mờ tới mức này (1 = mất hẳn).")]
        [SerializeField, Range(0f, 1f)] private float seeThrough = 0.88f;

        private float[] height;
        private byte[] light;
        private Material[] materials = Array.Empty<Material>();
        private Mesh[] meshes = Array.Empty<Mesh>();

        public Rect Bounds => bounds;

        public void Configure(Shader backdropShader, Tile[] backdropTiles, float halfDepth, Rect area, TextAsset heightData,
            TextAsset shadeData, Vector2 origin, float cell, Vector2Int size, DayNightCycle cycle, Light2D global)
        {
            shader = backdropShader;
            tiles = backdropTiles;
            depthHalf = halfDepth;
            bounds = area;
            heights = heightData;
            shade = shadeData;
            gridOrigin = origin;
            gridCell = cell;
            gridSize = size;
            sky = cycle;
            globalLight = global;
        }

        private void Awake()
        {
            ReadGrid();
            if (shader == null)
            {
                Debug.LogError("Thiếu shader nền Thanh Huyền Tông.", this);
                return;
            }
            materials = new Material[tiles.Length];
            meshes = new Mesh[tiles.Length];
            for (int i = 0; i < tiles.Length; i++)
                (materials[i], meshes[i]) = BuildTile(tiles[i]);
            Shader.SetGlobalVector(HeroId, Vector4.zero);
            UpdateSky();
        }

        private void LateUpdate() => UpdateSky();

        private void UpdateSky()
        {
            Color tint = Color.white;
            if (globalLight != null)
                tint = globalLight.color * globalLight.intensity;
            float night = sky != null ? sky.Darkness : 0f;
            Shader.SetGlobalVector(SkyId, new Vector4(tint.r, tint.g, tint.b, night));
            Shader.SetGlobalVector(LookId, new Vector4(lampStrength, seeThrough, 0f, 0f));
        }

        /// <summary>Báo cho shader chỗ nhân vật đứng (để làm mờ vật che quanh nhân vật); bán kính 0 để tắt.</summary>
        public static void ShowHero(Vector3 feetOnScreen, float radius)
        {
            Shader.SetGlobalVector(HeroId, new Vector4(feetOnScreen.x, feetOnScreen.y, feetOnScreen.z, radius));
        }

        private (Material, Mesh) BuildTile(Tile tile)
        {
            var material = new Material(shader) { name = "Nền " + tile.name, hideFlags = HideFlags.DontSave };
            material.SetTexture("_MainTex", tile.color);
            material.SetTexture("_BehindTex", tile.behind != null ? tile.behind : tile.color);
            material.SetTexture("_DepthTex", tile.depth);
            material.SetTexture("_LampTex", tile.lamps != null ? tile.lamps : Texture2D.blackTexture);
            material.SetFloat("_DepthHalf", depthHalf);

            var mesh = new Mesh { name = "Ô nền " + tile.name, hideFlags = HideFlags.DontSave };
            Rect r = tile.area;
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

        /// <summary>Độ cao mặt đất đi được (mét) tại một điểm mặt bằng.</summary>
        public float HeightAt(Vector2 plan) => Sample(plan, (i) => height[i]);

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
            Shader.SetGlobalVector(HeroId, Vector4.zero);
            foreach (Material m in materials)
                if (m != null)
                    Destroy(m);
            foreach (Mesh m in meshes)
                if (m != null)
                    Destroy(m);
        }
    }
}
