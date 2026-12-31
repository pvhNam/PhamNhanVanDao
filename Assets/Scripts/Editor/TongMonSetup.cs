using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PhamNhanVanDao.Player;
using PhamNhanVanDao.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PhamNhanVanDao.EditorTools
{
    /// <summary>
    /// Dựng scene Thanh Huyền Tông từ cảnh Blender mới (Tools/Blender/tong_mon.py): nền render sẵn theo ô kèm độ sâu,
    /// va chạm theo mép đi được, nhân vật và camera gần (<see cref="TongMonView"/>), truyền tống trận, đèn đêm, khói
    /// hương, cá chép, đom đóm, bản đồ nhìn từ trên xuống và tên các khu. Dữ liệu đọc từ Assets/Art/TongMon/TongMon.json;
    /// ảnh nền nằm trong Assets/Art/TongMon/Tiles (kiểu nhập do <see cref="TongMonImport"/> đặt).
    /// </summary>
    public static class TongMonSetup
    {
        private const string ScenePath = "Assets/Scenes/ThanhHuyenTong.unity";
        private const string Folder = TongMonImport.Folder;
        private const string TileFolder = Folder + "Tiles/";
        private const string LitPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
        internal const string UnlitPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        internal const string BackdropName = "Thanh Huyền Tông • nền Blender";
        private const string CollisionName = TongMonBackdrop.CollisionName;
        private const string LifeName = "Thanh Huyền Tông • truyền tống, đèn đêm, sinh khí";
        // mặt đài truyền tống trận (Tools/Blender/sect_assets.py, phóng 1.15 lần)
        internal const float DaisTop = 0.2f * 1.15f;
        internal const float DaisRing = 0.98f * 1.15f;

#pragma warning disable 0649 // JsonUtility điền
        [Serializable] private sealed class Data
        {
            public float depthHalf = 128f;
            public TileInfo[] tiles;
            public GridInfo grid;
            public WallInfo[] walls;
            public ArrayInfo[] arrays;
            public LampInfo[] lamps;
            public SmokeInfo[] smoke;
            public PondInfo[] ponds;
            public FallsInfo[] falls;
            public AreaInfo[] fireflies;
            public DistrictInfo[] districts;
            public PointInfo spawn;
            public AreaInfo map;
            public BackInfo back;
            public CoverInfo cover;
        }

        [Serializable] private sealed class TileInfo { public string name; public float u, v, w, h; }
        [Serializable] private sealed class GridInfo { public float x0, y0, cell; public int nx, ny; }
        [Serializable] private sealed class WallInfo { public float[] points; }
        [Serializable] private sealed class ArrayInfo { public string name; public float x, y, z; }
        [Serializable] private sealed class LampInfo { public float x, y, z, r, g, b, intensity, radius; }
        [Serializable] private sealed class SmokeInfo { public float x, y, z, height; }
        [Serializable] private sealed class PondInfo { public string name; public float x, y, rx, ry, z, islandX, islandY, islandR; }
        [Serializable] private sealed class FallsInfo { public string name; public float x, y, z, w; }
        [Serializable] private sealed class AreaInfo { public float x0, y0, x1, y1; }
        [Serializable] private sealed class DistrictInfo { public string name; public float x0, y0, x1, y1; }
        [Serializable] private sealed class PointInfo { public float x, y; }
        [Serializable] private sealed class BackInfo { public float u0, v0, u1, v1; }
        [Serializable] private sealed class CoverInfo { public float u0, v0, ppu; public int nx, ny; }
#pragma warning restore 0649

        [MenuItem("Tools/Phàm Nhân Vấn Đạo/Dựng Thanh Huyền Tông 3D")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Hãy dừng Play trước khi dựng lại Thanh Huyền Tông.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            AssetDatabase.Refresh();
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(Folder + "TongMon.json");
            if (json == null)
                throw new FileNotFoundException("Thiếu " + Folder + "TongMon.json — chạy tong_mon.py data rồi chép vào đây.");
            Data data = JsonUtility.FromJson<Data>(json.text);
            TongMonBackdrop.Tile[] tiles = LoadTiles(data);
            var heights = AssetDatabase.LoadAssetAtPath<TextAsset>(Folder + "TongMon_Height.bytes");
            var wallGrid = AssetDatabase.LoadAssetAtPath<TextAsset>(Folder + "TongMon_Walls.bytes");
            var shade = AssetDatabase.LoadAssetAtPath<TextAsset>(Folder + "TongMon_Shade.bytes");
            var cover = AssetDatabase.LoadAssetAtPath<TextAsset>(Folder + "TongMon_Cover.bytes");
            var mapPicture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "TongMon_Map.jpg");
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Folder + "TongMonBackdrop.shader");
            var lit = AssetDatabase.LoadAssetAtPath<Material>(LitPath);
            var unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitPath);
            if (heights == null || mapPicture == null || shader == null || lit == null || unlit == null)
                throw new InvalidOperationException("Thiếu lưới độ cao, bản đồ, shader nền hoặc vật liệu sprite của URP.");
            int cells = data.grid.nx * data.grid.ny;
            if (!wallGrid || wallGrid.bytes.Length != cells * 2)
                throw new InvalidOperationException("Hãy xuất lại TongMon_Walls.bytes bằng tong_mon.py data.");
            if (heights.bytes.Length != cells * 2 || (shade != null && shade.bytes.Length != cells))
                throw new InvalidOperationException("Lưới độ cao / độ rọi không khớp kích thước trong TongMon.json.");

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var player = Find<PlayerController>(scene);
            Camera camera = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>(true)).First();
            var map = Find<SectMapDisplay>(scene);
            var districts = Find<SectDistrictDisplay>(scene);
            var daylight = Find<DayNightCycle>(scene);
            var global = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Light2D>(true))
                .Single(light => light.lightType == Light2D.LightType.Global);
            var keep = new HashSet<GameObject> { player.gameObject, camera.transform.root.gameObject,
                map.transform.root.gameObject, global.transform.root.gameObject, daylight.transform.root.gameObject };
            foreach (GameObject root in scene.GetRootGameObjects())
                if (!keep.Contains(root))
                    Object.DestroyImmediate(root);

            // nền
            var backdrop = new GameObject(BackdropName).AddComponent<TongMonBackdrop>();
            var bounds = Rect.MinMaxRect(data.back.u0, data.back.v0, data.back.u1, data.back.v1);
            backdrop.Configure(shader, tiles, data.depthHalf, bounds, heights, wallGrid, shade,
                new Vector2(data.grid.x0, data.grid.y0), data.grid.cell, new Vector2Int(data.grid.nx, data.grid.ny),
                daylight, global);
            Sprite Art(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/ThanhHuyenTong/{name}Pixel.png")
                ?? throw new FileNotFoundException(name + "Pixel.png");
            var architecture = AssetDatabase.LoadAssetAtPath<Shader>(Folder + "TongMonArchitecture.shader");
            if (!architecture) throw new FileNotFoundException("TongMonArchitecture.shader");
            const string forest = "Assets/Art/ThanhHuyenTong/";
            backdrop.ConfigureArchitecture(architecture, Art("CongTamQuan"), Art("MaiNha"), Art("MaiRom"),
                Art("SuTuDa"), Art("LuHuong"), Art("ThanNha"),
                AssetDatabase.LoadAssetAtPath<Texture2D>(forest + "BaoThapPixel.png"));
            backdrop.ConfigureNature(AssetDatabase.LoadAssetAtPath<Texture2D>(forest + "CayRungPixel.png"),
                AssetDatabase.LoadAssetAtPath<Texture2D>(forest + "VachNuiPixel.png"),
                AssetDatabase.LoadAssetAtPath<TextAsset>(forest + "ThamThucVat.bytes"),
                AssetDatabase.LoadAssetAtPath<Texture2D>(forest + "BoSuoiPixel.png"),
                AssetDatabase.LoadAssetAtPath<Texture2D>(forest + "CauDaGuongNuocPixel.png"));
            backdrop.ConfigureVillage(AssetDatabase.LoadAssetAtPath<Texture2D>(forest + "LinhDienPixel.png"));
            if (cover != null && data.cover != null && data.cover.nx > 0)
                backdrop.ConfigureCover(cover, new Vector2(data.cover.u0, data.cover.v0), data.cover.ppu,
                    new Vector2Int(data.cover.nx, data.cover.ny));
            else
                Debug.LogWarning("Thiếu " + Folder + "TongMon_Cover.bytes (tong_mon.py cover): vật che nhân vật sẽ không mờ đi.");

            // va chạm: mép vùng đi được (mặt bằng)
            var walls = new GameObject(CollisionName);
            foreach (WallInfo wall in data.walls)
            {
                int n = wall.points.Length / 2;
                var points = new Vector2[n + 1];
                for (int i = 0; i < n; i++)
                    points[i] = new Vector2(wall.points[2 * i], wall.points[2 * i + 1]);
                points[n] = points[0];
                walls.AddComponent<EdgeCollider2D>().points = points;
            }

            SetUpPlayer(player, backdrop, camera, new Vector2(data.spawn.x, data.spawn.y));
            var grid = new HeightGrid(heights.bytes, data.grid);
            BuildLife(data, grid, daylight, global, lit, unlit);
            SetUpMap(map, districts, mapPicture, data);
            // NPC, phím E và hộp thoại (NpcSetup.cs)
            NpcSetup.Build(player, map.GetComponentInParent<Canvas>(true), lit);

            var lighting = new SerializedObject(daylight);
            lighting.FindProperty("dayColor").colorValue = Color.white;
            lighting.ApplyModifiedPropertiesWithoutUndo();
            daylight.SetNight(false);

            CheckPlaces(player, data);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Không lưu được scene Thanh Huyền Tông.");
            AssetDatabase.SaveAssets();
            Debug.Log($"Thanh Huyền Tông 3D: {tiles.Length} ô nền, {data.walls.Length} vòng va chạm, {data.arrays.Length} " +
                      $"truyền tống trận, {data.lamps.Length} đèn đêm, {data.ponds.Length} hồ cá, {data.districts.Length} khu.");
        }

        private static T Find<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();

        private static TongMonBackdrop.Tile[] LoadTiles(Data data)
        {
            var tiles = new List<TongMonBackdrop.Tile>();
            foreach (TileInfo t in data.tiles)
            {
                var tile = new TongMonBackdrop.Tile
                {
                    name = t.name,
                    area = new Rect(t.u, t.v, t.w, t.h),
                    color = AssetDatabase.LoadAssetAtPath<Texture2D>(TileFolder + "A_" + t.name + ".jpg"),
                    behind = AssetDatabase.LoadAssetAtPath<Texture2D>(TileFolder + "B_" + t.name + ".jpg"),
                    depth = AssetDatabase.LoadAssetAtPath<Texture2D>(TileFolder + "D_" + t.name + ".png"),
                    ids = AssetDatabase.LoadAssetAtPath<Texture2D>(TileFolder + "O_" + t.name + ".png"),
                    lamps = AssetDatabase.LoadAssetAtPath<Texture2D>(TileFolder + "L_" + t.name + ".jpg"),
                    motion = AssetDatabase.LoadAssetAtPath<Texture2D>(TileFolder + "M_" + t.name + ".png"),
                };
                if (tile.color == null || tile.depth == null)
                    throw new FileNotFoundException($"Thiếu ảnh màu hoặc độ sâu của ô {t.name} trong {TileFolder}.");
                if (tile.depth.format != TextureFormat.R16 || (tile.ids != null && tile.ids.format != TextureFormat.R16))
                    Debug.LogWarning($"Ảnh độ sâu / số hiệu ô {t.name} không ở dạng R16: hãy Reimport thư mục {Folder}.");
                if (tile.ids == null)
                    Debug.LogWarning($"Thiếu ảnh số hiệu vật che O_{t.name}.png: vật che ở ô này sẽ không mờ đi.");
                if (tile.motion == null)
                    Debug.LogWarning($"Thiếu mặt nạ chuyển động M_{t.name}.png: nước, thác, cây ở ô này sẽ đứng yên.");
                tiles.Add(tile);
            }
            return tiles.ToArray();
        }

        private static void SetUpPlayer(PlayerController player, TongMonBackdrop backdrop, Camera camera, Vector2 spawn)
        {
            GameObject go = player.gameObject;
            // bỏ các thành phần của bản đồ cũ (thành trì FBX, đi trên cầu sprite)
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
            foreach (ArchWalker walker in go.GetComponents<ArchWalker>())
                Object.DestroyImmediate(walker);
            if (!go.TryGetComponent(out TongMonView view))
                view = go.AddComponent<TongMonView>();
            view.Configure(backdrop, camera);
            go.transform.position = spawn;
            if (go.TryGetComponent(out BoxCollider2D feet))
            {
                feet.offset = Vector2.zero;
                feet.size = new Vector2(0.42f, 0.3f);
            }
            // chạy khinh công đi hơn nửa thân mỗi bước vật lý: va chạm liên tục để không lọt qua mép va chạm mỏng
            if (go.TryGetComponent(out Rigidbody2D body))
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            if (camera.TryGetComponent(out FollowCamera2D follow))
                follow.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = 8f;
            camera.nearClipPlane = 1f;
            camera.farClipPlane = 1000f;
            camera.transform.SetPositionAndRotation(
                new Vector3(spawn.x, spawn.y * 0.5f + 0.9f, -500f), Quaternion.identity);
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        }

        // ------------------------------------------------------------------ truyền tống trận, đèn, sinh khí

        private static void BuildLife(Data data, HeightGrid grid, DayNightCycle daylight, Light2D global, Material lit,
            Material unlit)
        {
            var root = new GameObject(LifeName).transform;

            Transform arrays = Group(root, "Truyền tống trận");
            foreach (ArrayInfo place in data.arrays)
            {
                var array = new GameObject("Truyền tống trận • " + place.name);
                array.transform.SetParent(arrays, false);
                array.transform.position = new Vector2(place.x, place.y);
                var gate = array.AddComponent<TruyenTongTran>();
                gate.Configure(place.name, unlit);
                var serialized = new SerializedObject(gate);
                serialized.FindProperty("radius").floatValue = DaisRing;
                // vòng nằm cao topHeight / cos 30° trên mặt đất: nhích trên mặt đài 6 cm để không lẫn với độ sâu của ảnh nền
                serialized.FindProperty("topHeight").floatValue = (DaisTop - grid.Lift(place.x, place.y) + 0.06f) *
                                                                  Mathf.Cos(30f * Mathf.Deg2Rad);
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            Transform lampRoot = Group(root, "Đèn đêm");
            var points = new List<Vector3>();
            var lights = new List<Light2D>();
            for (int i = 0; i < data.lamps.Length; i++)
            {
                LampInfo lamp = data.lamps[i];
                var go = new GameObject($"Đèn {i + 1}");
                go.transform.SetParent(lampRoot, false);
                go.transform.position = new Vector2(lamp.x, lamp.y);
                var light = go.AddComponent<Light2D>();
                light.lightType = Light2D.LightType.Point;
                light.color = new Color(lamp.r, lamp.g, lamp.b);
                light.intensity = lamp.intensity * 0.8f;
                light.pointLightInnerRadius = lamp.radius * 0.15f;
                light.pointLightOuterRadius = lamp.radius * 1.1f;
                light.falloffIntensity = 0.6f;
                light.targetSortingLayers = SortingLayer.layers.Select(layer => layer.id).ToArray();
                points.Add(new Vector3(lamp.x, lamp.y, lamp.z));
                lights.Add(light);
            }
            lampRoot.gameObject.AddComponent<TongMonNight>().Configure(daylight, points.ToArray(), lights.ToArray());

            var life = new GameObject("Sinh khí").AddComponent<SectAmbience>();
            life.transform.SetParent(root, false);
            // khói: độ cao miệng lư tính từ mặt đất dưới chân lư
            var smoke = data.smoke.Select(s => new SectAmbience.Smoke
            {
                foot = new Vector2(s.x, s.y),
                height = s.z + s.height - grid.At(s.x, s.y),
            }).ToArray();
            // cá bơi ở mặt nước: độ cao mặt nước so với mặt đất ở tâm hồ (tâm có thể là đảo)
            var ponds = data.ponds.Select(p => new SectAmbience.Pond
            {
                centre = new Vector2(p.x, p.y),
                radii = new Vector2(p.rx, p.ry),
                level = p.z - grid.At(p.x, p.y),
                islandOffset = new Vector2(p.islandX, p.islandY),
                islandRadii = new Vector2(p.islandR, p.islandR),
            }).ToArray();
            var fireflies = data.fireflies.Select(a => Rect.MinMaxRect(a.x0, a.y0, a.x1, a.y1)).ToArray();
            // chân thác: hơi nước bốc lên và sóng gợn ra từ chỗ nước rơi xuống (thân thác do shader nền làm chảy)
            var falls = (data.falls ?? Array.Empty<FallsInfo>()).Select(f => new SectAmbience.Falls
            {
                bottom = new Vector2(f.x, f.y),
                level = f.z - grid.At(f.x, f.y),
                width = f.w,
            }).ToArray();
            life.Configure(unlit, lit, smoke, ponds, fireflies, falls,
                AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/ThanhHuyenTong/CaChepPixel.png"));

            // đèn 2D sáng lên lúc chạng vạng; nền tự tối theo ánh sáng chung
            daylight.Configure(global, lights.ToArray(), Array.Empty<SpriteRenderer>(), Array.Empty<SpriteRenderer>());
            var lighting = new SerializedObject(daylight);
            // nhớ lại độ sáng đầy đủ của đèn trước khi ban ngày vặn nhỏ
            lighting.FindProperty("lampIntensity").arraySize = 0;
            lighting.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform Group(Transform root, string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(root, false);
            return group;
        }

        // ------------------------------------------------------------------ bản đồ (phím M) và tên khu

        private static void SetUpMap(SectMapDisplay map, SectDistrictDisplay districts, Texture2D picture, Data data)
        {
            Rect bounds = Rect.MinMaxRect(data.map.x0, data.map.y0, data.map.x1, data.map.y1);
            var serialized = new SerializedObject(map);
            serialized.FindProperty("mapBounds").rectValue = bounds;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var views = map.transform.root.GetComponentsInChildren<RawImage>(true);
            var images = map.transform.root.GetComponentsInChildren<Image>(true);
            foreach (string name in new[] { "Minimap image", "Full map image" })
            {
                RawImage image = views.Single(candidate => candidate.name == name);
                image.texture = picture;
                image.uvRect = new Rect(0f, 0f, 1f, 1f);
                Vector2 size = image.rectTransform.sizeDelta;
                float newHeight = size.x * bounds.height / bounds.width;
                image.rectTransform.sizeDelta = new Vector2(size.x, newHeight);
                Image border = images.SingleOrDefault(candidate => candidate.name == name + " border");
                if (border != null)
                    border.rectTransform.sizeDelta += new Vector2(0f, newHeight - size.y);
            }
            RawImage largeMap = views.Single(candidate => candidate.name == "Full map image");
            foreach (Transform child in largeMap.transform)
                if (child.name != "Full map player")
                    child.gameObject.SetActive(false);

            // khu nhỏ trước: tên khu là khu nhỏ nhất chứa nhân vật
            DistrictInfo[] areas = data.districts.OrderBy(d => (d.x1 - d.x0) * (d.y1 - d.y0)).ToArray();
            var display = new SerializedObject(districts);
            SerializedProperty array = display.FindProperty("districts");
            array.arraySize = areas.Length;
            for (int i = 0; i < areas.Length; i++)
            {
                SerializedProperty element = array.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("name").stringValue = areas[i].name;
                element.FindPropertyRelative("bounds").rectValue =
                    Rect.MinMaxRect(areas[i].x0, areas[i].y0, areas[i].x1, areas[i].y1);
            }
            display.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ kiểm tra

        /// <summary>Chỗ xuất hiện và các truyền tống trận phải trống (không dính tường, vách, nhà).</summary>
        private static void CheckPlaces(PlayerController player, Data data)
        {
            Collider2D own = player.GetComponent<Collider2D>();
            bool was = own != null && own.enabled;
            if (own != null)
                own.enabled = false;
            try
            {
                Physics2D.SyncTransforms();
                CheckClear("Chỗ xuất hiện", new Vector2(data.spawn.x, data.spawn.y));
                foreach (ArrayInfo a in data.arrays)
                    CheckClear("Truyền tống trận " + a.name, new Vector2(a.x, a.y));
            }
            finally
            {
                if (own != null)
                    own.enabled = was;
            }
        }

        private static void CheckClear(string name, Vector2 point)
        {
            Collider2D hit = Physics2D.OverlapCircle(point, 0.45f);
            if (hit != null)
                throw new InvalidOperationException($"{name} ({point.x}, {point.y}) đè lên va chạm {hit.name}: kiểm tra tong_mon_layout.py.");
        }

        /// <summary>Lưới độ cao như lúc chạy (song tuyến), để tính độ cao tương đối khi dựng.</summary>
        private sealed class HeightGrid
        {
            private readonly float[] h;
            private readonly GridInfo g;

            public HeightGrid(byte[] raw, GridInfo grid)
            {
                g = grid;
                h = new float[grid.nx * grid.ny];
                for (int i = 0; i < h.Length; i++)
                    h[i] = (short)(raw[2 * i] | (raw[2 * i + 1] << 8)) * 0.01f;
            }

            public float At(float x, float y)
            {
                float fx = (x - g.x0) / g.cell - 0.5f, fy = (y - g.y0) / g.cell - 0.5f;
                int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, g.nx - 2), y0 = Mathf.Clamp(Mathf.FloorToInt(fy), 0, g.ny - 2);
                float tx = Mathf.Clamp01(fx - x0), ty = Mathf.Clamp01(fy - y0);
                int i = y0 * g.nx + x0;
                return Mathf.Lerp(Mathf.Lerp(h[i], h[i + 1], tx), Mathf.Lerp(h[i + g.nx], h[i + g.nx + 1], tx), ty);
            }

            /// <summary>Lưới độ cao đã nâng mặt đài lên chừng này ở tâm đài (so với nền quanh đài).</summary>
            public float Lift(float x, float y) => At(x, y) - At(x + 2.2f, y);
        }
    }
}
