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
    /// Menu Tools → Phàm Nhân Vấn Đạo → Dựng thế giới mở (các vùng): dựng scene gốc TheGioi.unity và một scene cho mỗi
    /// vùng (Assets/Scenes/TheGioi/Vung_&lt;mã&gt;.unity) từ dữ liệu Tools/Blender/the_gioi.py và ô nền pixel
    /// Tools/Blender/pixel_canh.py xuất ra, đã chép vào Assets/Art/TheGioi. Scene vùng chỉ có nền render sẵn (<see cref="TongMonBackdrop"/> kèm lõi mặt bằng dạng đa
    /// giác) và va chạm. Scene vùng cũ không còn trong TheGioi.json (vùng thử, vùng đổi mã) bị xoá khỏi thư mục và
    /// Build Settings.
    /// Scene gốc chép từ Thanh Huyền Tông rồi bỏ hết phần của tông môn, giữ nhân vật, camera, ánh sáng, ngày đêm và giao
    /// diện bản đồ (đổi sang ảnh TheGioi_Map.png, thêm <see cref="WorldMap"/>: sương mờ, tên vùng, truyền tống trận), thêm
    /// <see cref="WorldStreamer"/> và các cổng chuyển cảnh (<see cref="CongChuyenCanh"/>, mục portals của TheGioi.json).
    /// Truyền tống trận của thế giới (mục teleports) đặt vào scene vùng chứa trận, nên chỉ chạy khi vùng đó đã nạp.
    /// Mọi scene đều thêm vào Build Settings (tông môn vẫn đứng đầu), vì nạp scene lúc chạy cần có trong danh sách đó.
    /// </summary>
    internal static class TheGioiSetup
    {
        private const string ArtFolder = TongMonImport.WorldFolder;
        private const string SectScene = "Assets/Scenes/ThanhHuyenTong.unity";
        private const string WorldScene = "Assets/Scenes/" + WorldStreamer.SceneName + ".unity";
        private const string RegionFolder = "Assets/Scenes/TheGioi";
        private const string ShaderPath = TongMonImport.WorldFolder + "TheGioiPixel.shader";

#pragma warning disable 0649 // JsonUtility điền
        [Serializable] private sealed class WorldData
        {
            public RegionEntry[] regions;
            public Point spawn;
            public PortalEntry[] portals;
            public Box map;
            public TeleportEntry[] teleports;
            public LabelEntry[] labels;
        }
        [Serializable] private sealed class Box { public float x0, y0, x1, y1; }
        [Serializable] private sealed class SectData { public Box map; }
        [Serializable] private sealed class TeleportEntry { public string id, region, name; public float x, y; }
        [Serializable] private sealed class LabelEntry { public string text; public float x, y; public int kind; }
        [Serializable] private sealed class PortalEntry { public string id, title, toScene, toGate; public float[] rect, arrive, into; }
        [Serializable] private sealed class RegionEntry { public string id, title; public float[] core; }
        [Serializable] private sealed class RegionData
        {
            public string id, title;
            public int code;
            public float depthHalf = 128f;
            public TileInfo[] tiles;
            public GridInfo grid;
            public float[] core;
            public Back back;
            public CoverInfo cover;
            public WallInfo[] walls;
        }
        [Serializable] private sealed class TileInfo { public string name; public float u, v, w, h; }
        [Serializable] private sealed class GridInfo { public float x0, y0, cell; public int nx, ny; }
        [Serializable] private sealed class Back { public float u0, v0, u1, v1; }
        [Serializable] private sealed class CoverInfo { public float u0, v0, ppu; public int nx, ny; }
        [Serializable] private sealed class WallInfo { public float[] points; public bool closed; }
        [Serializable] private sealed class Point { public float x, y; }
        [Serializable] private sealed class LampData { public int stride; public float[] lamps; }
#pragma warning restore 0649

        [MenuItem("Tools/Phàm Nhân Vấn Đạo/Dựng thế giới mở (các vùng)")]
        private static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Hãy dừng Play trước khi dựng thế giới.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            AssetDatabase.Refresh();
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(ArtFolder + "TheGioi.json");
            if (json == null)
                throw new FileNotFoundException("Thiếu " + ArtFolder + "TheGioi.json: chạy Tools/Blender/the_gioi.py all " +
                                                "rồi chép thư mục ra vào " + ArtFolder);
            WorldData world = JsonUtility.FromJson<WorldData>(json.text);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader == null)
                throw new FileNotFoundException("Thiếu shader nền " + ShaderPath);
            if (!AssetDatabase.IsValidFolder(RegionFolder))
                AssetDatabase.CreateFolder("Assets/Scenes", "TheGioi");

            var regions = new List<WorldStreamer.Region>();
            foreach (RegionEntry entry in world.regions)
                regions.Add(BuildRegion(entry, shader, world.teleports ?? Array.Empty<TeleportEntry>()));
            BuildWorld(world, regions.ToArray());
            RemoveStale(regions.Select(r => r.scene));
            AddToBuild(regions.Select(r => r.scene));
            EditorSceneManager.OpenScene(WorldScene, OpenSceneMode.Single);
            Debug.Log($"[Thế giới] Dựng {regions.Count} vùng: " + string.Join(", ", regions.Select(r => r.title)) +
                      ". Mở " + WorldScene + " rồi bấm Play; F3 xem bảng đo nạp vùng.");
        }

        // ------------------------------------------------------------------ một vùng

        private static WorldStreamer.Region BuildRegion(RegionEntry entry, Shader shader, TeleportEntry[] teleports)
        {
            string folder = ArtFolder + entry.id + "/";
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(folder + entry.id + ".json");
            if (json == null)
                throw new FileNotFoundException("Thiếu " + folder + entry.id + ".json");
            RegionData data = JsonUtility.FromJson<RegionData>(json.text);
            var heights = AssetDatabase.LoadAssetAtPath<TextAsset>(folder + entry.id + "_Height.bytes");
            var shade = AssetDatabase.LoadAssetAtPath<TextAsset>(folder + entry.id + "_Shade.bytes");
            var cover = AssetDatabase.LoadAssetAtPath<TextAsset>(folder + entry.id + "_Cover.bytes");
            var banks = AssetDatabase.LoadAssetAtPath<TextAsset>(folder + entry.id + "_Bank.bytes");
            var flight = AssetDatabase.LoadAssetAtPath<TextAsset>(folder + entry.id + "_Fly.bytes");
            int cells = data.grid.nx * data.grid.ny;
            if (heights == null || heights.bytes.Length != cells * 2)
                throw new InvalidOperationException($"Lưới độ cao vùng {entry.id} thiếu hoặc không khớp {entry.id}.json.");
            if (shade != null && shade.bytes.Length != cells)
                throw new InvalidOperationException($"Lưới độ rọi vùng {entry.id} không khớp {entry.id}.json.");
            if (banks != null && banks.bytes.Length != cells)
                throw new InvalidOperationException($"Lưới bờ bậc vùng {entry.id} không khớp {entry.id}.json.");
            if (flight == null || flight.bytes.Length != cells * 2)
                throw new InvalidOperationException($"Lưới ngự kiếm vùng {entry.id} thiếu hoặc không khớp {entry.id}.json.");

            EnsureTileImport(folder + "Tiles/", data);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var backdrop = new GameObject("Vùng • " + data.title).AddComponent<TongMonBackdrop>();
            backdrop.Configure(shader, LoadTiles(folder + "Tiles/", data), data.depthHalf,
                Rect.MinMaxRect(data.back.u0, data.back.v0, data.back.u1, data.back.v1), heights, null, shade,
                new Vector2(data.grid.x0, data.grid.y0), data.grid.cell, new Vector2Int(data.grid.nx, data.grid.ny),
                null, null);
            if (data.core == null || data.core.Length < 6)
                throw new InvalidOperationException($"Vùng {entry.id} thiếu lõi mặt bằng (core) trong {entry.id}.json.");
            Vector2[] core = PlanPolygon.FromFlat(data.core);
            backdrop.ConfigureCore(core);
            backdrop.ConfigureBanks(banks);     // vùng không có lưới này thì bờ bậc chỉ chặn, không nhảy qua được
            backdrop.ConfigureFlight(flight);
            backdrop.ConfigureLamps(LoadLamps(folder + entry.id + "_Lamps.json"));
            if (cover != null && data.cover != null && data.cover.nx > 0)
                backdrop.ConfigureCover(cover, new Vector2(data.cover.u0, data.cover.v0), data.cover.ppu,
                    new Vector2Int(data.cover.nx, data.cover.ny));
            else
                Debug.LogWarning($"Vùng {entry.id} thiếu bản đồ che ({entry.id}_Cover.bytes): vật che sẽ không mờ đi.");

            // va chạm: mép vùng đi được; đoạn hở là phần vòng biên vắt qua ranh giới, vùng bên kia giữ phần còn lại
            var walls = new GameObject("Va chạm");
            walls.transform.SetParent(backdrop.transform, false);
            foreach (WallInfo wall in data.walls)
            {
                int n = wall.points.Length / 2;
                var points = new Vector2[wall.closed ? n + 1 : n];
                for (int i = 0; i < n; i++)
                    points[i] = new Vector2(wall.points[2 * i], wall.points[2 * i + 1]);
                if (wall.closed)
                    points[n] = points[0];
                walls.AddComponent<EdgeCollider2D>().points = points;
            }

            // truyền tống trận của vùng: đài đã vẽ trong ảnh nền, vòng phù văn nằm trên mặt đài (lưới độ cao đã nâng tới
            // mặt đài), nhích 6 cm như ở tông môn
            var unlit = AssetDatabase.LoadAssetAtPath<Material>(TongMonSetup.UnlitPath);
            foreach (TeleportEntry t in teleports.Where(t => t.region == entry.id))
            {
                var array = new GameObject("Truyền tống trận • " + t.name);
                array.transform.SetParent(backdrop.transform, false);
                array.transform.position = new Vector2(t.x, t.y);
                var gate = array.AddComponent<TruyenTongTran>();
                gate.Configure(t.name, unlit, t.id);
                var serialized = new SerializedObject(gate);
                serialized.FindProperty("radius").floatValue = TongMonSetup.DaisRing;
                serialized.FindProperty("topHeight").floatValue = 0.06f * Mathf.Cos(30f * Mathf.Deg2Rad);
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            string path = $"{RegionFolder}/Vung_{entry.id}.unity";
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new InvalidOperationException("Không lưu được scene " + path);
            Debug.Log($"[Thế giới] Vùng {data.title}: {data.tiles.Length} ô nền, {data.walls.Length} đường va chạm → {path}");
            return new WorldStreamer.Region
            {
                id = entry.id, title = data.title, scene = path, core = core,
                tiles = data.tiles.Select(t => new Rect(t.u, t.v, t.w, t.h)).ToArray(),
            };
        }

        /// <summary>
        /// Đèn đêm của vùng (Tools/Blender/pixel_den.py): mỗi đèn 13 số, xem đầu tệp đó. Vùng chưa có tệp này thì để trống,
        /// nền dùng vệt đèn vẽ sẵn trong ảnh L_.
        /// </summary>
        private static NightLamp[] LoadLamps(string path)
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            if (json == null)
                return Array.Empty<NightLamp>();
            LampData data = JsonUtility.FromJson<LampData>(json.text);
            if (data.stride != 13 || data.lamps == null || data.lamps.Length % 13 != 0)
                throw new InvalidOperationException(path + " không đúng dạng: chạy lại Tools/Blender/pixel_den.py.");
            var lamps = new NightLamp[data.lamps.Length / 13];
            for (int i = 0; i < lamps.Length; i++)
            {
                float N(int k) => data.lamps[i * 13 + k];
                lamps[i] = new NightLamp
                {
                    at = TongMonView.ToView(new Vector2(N(0), N(1)), N(2)), color = new Vector3(N(3), N(4), N(5)),
                    power = N(6), size = N(7), clear = N(8), kind = (LampKind)(int)N(9),
                    way = TongMonView.ToView(new Vector2(N(10), N(11)), N(12)),
                };
            }
            return lamps;
        }

        /// <summary>
        /// Ảnh ô nền chép vào cùng lúc với thay đổi code có thể được nhập trước khi luật nhập (<see cref="TongMonImport"/>)
        /// kịp biên dịch, nên giữ kiểu mặc định: ảnh độ sâu bị nén 8 bit sRGB, mặt đất "gần" camera hơn và che mất nhân
        /// vật; số hiệu vật che hỏng nên vật che không mờ; ảnh pixel bị nén thì lem màu, nước đứng im. Thấy ảnh nào chưa
        /// đúng kiểu thì nhập lại cả thư mục.
        /// </summary>
        private static void EnsureTileImport(string folder, RegionData data)
        {
            string[] values = data.tiles.SelectMany(t => new[] { "A_", "B_", "D_", "O_", "L_", "M_", "G_", "N_", "E_" }
                .Select(layer => folder + layer + t.name + ".png")).ToArray();
            if (!values.Any(WrongImport))
                return;
            Debug.Log($"[Thế giới] Ảnh ô nền trong {folder} chưa nhập đúng kiểu (độ sâu, số hiệu 16 bit; ảnh pixel không nén): " +
                      "nhập lại cả thư mục.");
            AssetDatabase.ImportAsset(folder.TrimEnd('/'), ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive);
            string still = values.FirstOrDefault(WrongImport);
            if (still != null)
                throw new InvalidOperationException($"{still} vẫn chưa đúng kiểu sau khi nhập lại: kiểm tra TongMonImport.cs.");
        }

        private static bool WrongImport(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                return false;
            if (TongMonImport.IsPixelTile(path))
                return importer.mipmapEnabled || importer.filterMode != FilterMode.Point ||
                       importer.textureCompression != TextureImporterCompression.Uncompressed ||
                       importer.sRGBTexture == TongMonImport.IsPixelData(path);
            return importer.sRGBTexture || importer.GetPlatformTextureSettings("Standalone").format != TextureImporterFormat.R16;
        }

        private static TongMonBackdrop.Tile[] LoadTiles(string folder, RegionData data)
        {
            var tiles = new List<TongMonBackdrop.Tile>();
            foreach (TileInfo t in data.tiles)
            {
                var tile = new TongMonBackdrop.Tile
                {
                    name = t.name,
                    area = new Rect(t.u, t.v, t.w, t.h),
                    color = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "A_" + t.name + ".png"),
                    behind = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "B_" + t.name + ".png"),
                    depth = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "D_" + t.name + ".png"),
                    ids = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "O_" + t.name + ".png"),
                    lamps = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "L_" + t.name + ".png"),
                    motion = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "M_" + t.name + ".png"),
                    // lớp ánh sáng theo giờ: vùng nào chưa có thì để trống, vẽ theo cách cũ
                    plain = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "G_" + t.name + ".png"),
                    facing = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "N_" + t.name + ".png"),
                    // chỉ ô nào có bậc đá, đá, đài trận nằm sau vật che mới có lớp này
                    hidden = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "E_" + t.name + ".png"),
                };
                if (tile.color == null || tile.depth == null)
                    throw new FileNotFoundException($"Thiếu ảnh màu hoặc độ sâu của ô {t.name} trong {folder}.");
                if (tile.depth.format != TextureFormat.R16 || (tile.ids != null && tile.ids.format != TextureFormat.R16))
                    Debug.LogWarning($"Ảnh độ sâu / số hiệu ô {t.name} không ở dạng R16: Reimport thư mục {folder}.");
                tiles.Add(tile);
            }
            return tiles.ToArray();
        }

        // ------------------------------------------------------------------ scene gốc

        private static void BuildWorld(WorldData world, WorldStreamer.Region[] regions)
        {
            // Chép tông môn đè lên nội dung scene gốc cũ, giữ tệp .meta: xoá rồi chép thì GUID đổi mỗi lần dựng, git hiện
            // thay đổi thừa và danh sách scene bản build lệch mã.
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(WorldScene) == null)
            {
                if (!AssetDatabase.CopyAsset(SectScene, WorldScene))
                    throw new InvalidOperationException("Không chép được " + SectScene + " sang " + WorldScene);
            }
            else
            {
                if (SceneManager.GetSceneByPath(WorldScene).isLoaded)
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                File.Copy(SectScene, WorldScene, true);
                AssetDatabase.ImportAsset(WorldScene, ImportAssetOptions.ForceUpdate);
            }
            Scene scene = EditorSceneManager.OpenScene(WorldScene, OpenSceneMode.Single);
            GameObject[] roots = scene.GetRootGameObjects();
            var player = roots.SelectMany(r => r.GetComponentsInChildren<PlayerController>(true)).Single();
            Camera camera = roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true)).First();
            var daylight = roots.SelectMany(r => r.GetComponentsInChildren<DayNightCycle>(true)).Single();
            var global = roots.SelectMany(r => r.GetComponentsInChildren<Light2D>(true))
                .Single(light => light.lightType == Light2D.LightType.Global);
            SectMapDisplay map = roots.SelectMany(r => r.GetComponentsInChildren<SectMapDisplay>(true)).Single();
            var keep = new HashSet<GameObject> { player.transform.root.gameObject, camera.transform.root.gameObject,
                daylight.transform.root.gameObject, global.transform.root.gameObject, map.transform.root.gameObject };
            // bỏ nền, va chạm, NPC, đèn của tông môn; giữ giao diện bản đồ, đổi sang bản đồ thế giới
            foreach (GameObject root in roots)
                if (!keep.Contains(root))
                    Object.DestroyImmediate(root);

            var spawn = new Vector2(world.spawn.x, world.spawn.y);
            player.transform.position = spawn;
            if (player.TryGetComponent(out TongMonView view))
                view.Configure(null, camera);
            camera.transform.position = new Vector3(spawn.x, spawn.y * 0.5f + 0.9f, -500f);

            daylight.Configure(global, Array.Empty<Light2D>(), Array.Empty<SpriteRenderer>(), Array.Empty<SpriteRenderer>());
            daylight.SetNight(false);

            SetUpMap(map, world, player);

            var streamer = new GameObject("Thế giới • nạp vùng").AddComponent<WorldStreamer>();
            streamer.Configure(regions, player);

            // cổng chuyển cảnh: đường, cầu đi vào dải sát tông môn (quy_hoach.PORTALS)
            var gates = new GameObject("Cổng chuyển cảnh");
            foreach (PortalEntry p in world.portals ?? Array.Empty<PortalEntry>())
            {
                if (p.rect == null || p.rect.Length != 4 || p.arrive == null || p.arrive.Length != 2)
                    throw new InvalidOperationException($"Cổng {p.id} trong TheGioi.json thiếu rect hoặc arrive.");
                var gate = new GameObject(p.title);
                gate.transform.SetParent(gates.transform, false);
                gate.AddComponent<CongChuyenCanh>().Configure(p.id, p.title,
                    Rect.MinMaxRect(p.rect[0], p.rect[1], p.rect[2], p.rect[3]), new Vector2(p.arrive[0], p.arrive[1]),
                    p.toScene, p.toGate, p.into is { Length: 2 } ? new Vector2(p.into[0], p.into[1]) : default);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Không lưu được " + WorldScene);
        }

        /// <summary>
        /// Bản đồ M và bản đồ góc của thế giới: ảnh TheGioi_Map.png phủ cả lưới dữ liệu (mục map của TheGioi.json), bản
        /// đồ góc phóng to quanh nhân vật, tên trên bản đồ góc là tên vùng; <see cref="WorldMap"/> giữ danh sách trận và
        /// địa danh. Phần tông môn trên ảnh (khung bản đồ của TongMon.json) luôn sáng. Cỡ khung tính theo cỡ ảnh, để ở
        /// màn hình 1080p một điểm vẽ đúng bằng một điểm màn hình trên cả hai bản đồ.
        /// </summary>
        private static void SetUpMap(SectMapDisplay map, WorldData world, PlayerController player)
        {
            if (world.map == null || world.map.x1 <= world.map.x0 || world.map.y1 <= world.map.y0)
                throw new InvalidOperationException("TheGioi.json thiếu mục map: chạy lại Tools/Blender/the_gioi.py data " +
                                                    "rồi chép TheGioi.json vào " + ArtFolder);
            Rect bounds = Rect.MinMaxRect(world.map.x0, world.map.y0, world.map.x1, world.map.y1);
            string picturePath = ArtFolder + "TheGioi_Map.png";
            // ảnh chép vào khi TongMonImport chưa kịp biên dịch thì còn kiểu cũ (nén, mipmap): nhập lại
            if (AssetImporter.GetAtPath(picturePath) is TextureImporter importer &&
                (importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed))
                AssetDatabase.ImportAsset(picturePath, ImportAssetOptions.ForceUpdate);
            var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(picturePath);
            if (picture == null)
                Debug.LogWarning("[Thế giới] Thiếu " + picturePath + " (Tools/Blender/ban_do_pixel.py): bản đồ M chỉ có " +
                                 "sương mờ.");

            Transform root = map.transform.root;
            RawImage[] views = root.GetComponentsInChildren<RawImage>(true);
            Image[] borders = root.GetComponentsInChildren<Image>(true);
            // đơn vị giao diện cho mỗi điểm vẽ: khung giao diện cao 900, màn hình 1080p
            const float Dot = 900f / 1080f;
            float dotsPerMeter = picture != null ? picture.width / bounds.width : 2.5f;
            RawImage corner = views.Single(v => v.name == "Minimap image");

            var serialized = new SerializedObject(map);
            serialized.FindProperty("mapBounds").rectValue = bounds;
            serialized.FindProperty("minimapSpan").floatValue = corner.rectTransform.sizeDelta.x / Dot / dotsPerMeter;
            serialized.FindProperty("pickDistance").floatValue = 14f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            foreach (RawImage image in views.Where(v => v.name == "Minimap image" || v.name == "Full map image"))
            {
                image.texture = picture;
                image.uvRect = new Rect(0f, 0f, 1f, 1f);
                if (image.name != "Full map image")
                    continue;
                // bản đồ góc giữ khung cũ (chỉ hiện một khung quanh nhân vật); bản đồ lớn theo cỡ ảnh, lệch lên 1,25 để mép
                // rơi đúng điểm màn hình ở 1080p
                var place = new Vector2(0f, 1.25f);
                Vector2 size = bounds.size * dotsPerMeter * Dot;
                image.rectTransform.sizeDelta = size;
                image.rectTransform.anchoredPosition = place;
                Fit(borders, image.name + " border", size + new Vector2(4f, 4f), place);
                // khung ngoài: dòng hướng dẫn nằm trên ảnh, chú thích nằm dưới ảnh
                var frame = new Vector2(size.x + 28f, size.y + 78f);
                ((RectTransform)image.transform.parent).sizeDelta = frame;
                Fit(borders, "Background", frame - new Vector2(4f, 4f), Vector2.zero);
                float foot = place.y - size.y * 0.5f - 19f;
                foreach (Transform child in image.transform.parent)
                {
                    if (child.name == "Map title")
                        child.gameObject.SetActive(false);          // "Thanh Huyền Tông", nằm dưới ảnh
                    else if (child.name == "Player legend" || child.name == "Legend anchor" || child.name == "Close shortcut")
                    {
                        var rect = (RectTransform)child;
                        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, foot);
                    }
                }
            }

            SectDistrictDisplay districts = root.GetComponentInChildren<SectDistrictDisplay>(true);
            if (districts != null)
            {
                var names = new SerializedObject(districts);
                names.FindProperty("districts").arraySize = 0;
                names.ApplyModifiedPropertiesWithoutUndo();
            }

            Rect sect = Rect.zero;
            var sectJson = AssetDatabase.LoadAssetAtPath<TextAsset>(TongMonImport.Folder + "TongMon.json");
            Box box = sectJson != null ? JsonUtility.FromJson<SectData>(sectJson.text).map : null;
            if (box != null)
                sect = Rect.MinMaxRect(box.x0, box.y0, box.x1, box.y1);
            WorldMap.ArrayEntry[] arrays = (world.teleports ?? Array.Empty<TeleportEntry>())
                .Select(t => new WorldMap.ArrayEntry { id = t.id, name = t.name, position = new Vector2(t.x, t.y) })
                .ToArray();
            WorldMap.Label[] labels = (world.labels ?? Array.Empty<LabelEntry>())
                .Select(l => new WorldMap.Label { text = l.text, position = new Vector2(l.x, l.y), kind = l.kind })
                .ToArray();
            if (!map.TryGetComponent(out WorldMap worldMap))
                worldMap = map.gameObject.AddComponent<WorldMap>();
            worldMap.Configure(player, bounds, sect, arrays, labels);
            Debug.Log($"[Thế giới] Bản đồ: {bounds.width:0} x {bounds.height:0} m, {arrays.Length} truyền tống trận, " +
                      $"{labels.Length} tên trên bản đồ.");
        }

        /// <summary>Đặt cỡ và chỗ cho hình có tên này trong khung bản đồ lớn.</summary>
        private static void Fit(Image[] images, string name, Vector2 size, Vector2 place)
        {
            foreach (Image image in images.Where(i => i.name == name && i.transform.parent.name == "Map panel"))
            {
                image.rectTransform.sizeDelta = size;
                image.rectTransform.anchoredPosition = place;
            }
        }

        /// <summary>Xoá scene vùng không còn trong danh sách (cùng mục của nó trong Build Settings).</summary>
        private static void RemoveStale(IEnumerable<string> regionScenes)
        {
            var keep = new HashSet<string>(regionScenes);
            string[] stale = AssetDatabase.FindAssets("t:Scene", new[] { RegionFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => Path.GetFileName(p).StartsWith("Vung_") && !keep.Contains(p)).ToArray();
            foreach (string path in stale)
            {
                AssetDatabase.DeleteAsset(path);
                Debug.Log("[Thế giới] Xoá scene vùng cũ " + path);
            }
            EditorBuildSettings.scenes = EditorBuildSettings.scenes
                .Where(s => !(s.path.StartsWith(RegionFolder + "/") && !keep.Contains(s.path))).ToArray();
        }

        /// <summary>Thêm scene gốc và scene vùng vào Build Settings (bật), giữ nguyên thứ tự các scene đã có.</summary>
        private static void AddToBuild(IEnumerable<string> regionScenes)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            foreach (string path in new[] { WorldScene }.Concat(regionScenes))
            {
                // ghi lại mục cùng đường dẫn cho GUID trong danh sách luôn khớp tệp .meta (sửa cả mục cũ đã lệch)
                scenes.RemoveAll(s => s.path == path);
                scenes.Add(new EditorBuildSettingsScene(path, true));
            }
            BuildOrderMenu.Arrange(scenes);
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
