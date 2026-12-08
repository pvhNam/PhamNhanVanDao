using System;
using System.Collections.Generic;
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
    /// <summary>Builds the playable collision and map UI for the approved fortress illustration.</summary>
    public static class SectFortressSetup
    {
        private const string ScenePath = "Assets/Scenes/ThanhHuyenTong.unity";
        private const string ArtFolder = "Assets/Art/ThanhHuyenTong/";
        private const string Artwork = ArtFolder + "ThanhTriBaVong.png";
        private const string RoofAsset = ArtFolder + "MaiCongThanhTri.asset";
        private const int Width = 1448;
        private const int Height = 1086;
        private const float PixelsPerUnit = 8f;

        // Trace the pavement and walls in the artwork's top-left pixel coordinates.
        private static Vector2 MapPoint(float x, float y) =>
            new Vector2((x - Width / 2f) / PixelsPerUnit, (Height / 2f - y) / PixelsPerUnit);

        private static Rect MapRect(float left, float top, float right, float bottom) =>
            new Rect(MapPoint(left, bottom), new Vector2(right - left, bottom - top) / PixelsPerUnit);

        [MenuItem("Tools/Phàm Nhân Vấn Đạo/Dựng bản đồ thành trì")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play mode before rebuilding Thanh Huyền Tông.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Sprite art = ImportArtwork();
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var player = Find<PlayerController>(scene);
            var view = Find<FollowCamera2D>(scene);
            var minimap = Find<SectMapDisplay>(scene);
            var districts = Find<SectDistrictDisplay>(scene);
            var daylight = Find<DayNightCycle>(scene);
            var global = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Light2D>(true))
                .Single(light => light.lightType == Light2D.LightType.Global);
            var keep = new HashSet<GameObject> { player.gameObject, view.gameObject, minimap.transform.root.gameObject,
                global.transform.root.gameObject, daylight.transform.root.gameObject };
            foreach (GameObject root in scene.GetRootGameObjects())
                if (!keep.Contains(root))
                    Object.DestroyImmediate(root);

            var artworkRoot = new GameObject("Thành trì ba vòng • ảnh đã duyệt").transform;
            var lit = AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
            AddSprite(artworkRoot, "Toàn cảnh Thanh Huyền Tông", art, Vector2.zero, lit, -30);
            AddVisibleGateRoofs(artworkRoot, art.texture, lit);
            var collisions = new GameObject("Thành trì • va chạm và bậc thang").transform;
            BuildCollisions(collisions);

            player.transform.position = MapPoint(724, 1064);
            var camera = view.GetComponent<Camera>();
            Vector3 cameraPosition = player.transform.position;
            cameraPosition.z = camera.transform.position.z;
            camera.transform.position = cameraPosition;
            camera.orthographicSize = 8.75f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            Rect bounds = MapRect(0, 0, Width, Height);
            SetRect(view, "bounds", bounds);
            SetRect(minimap, "mapBounds", bounds);
            var plan = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Fortress/ThanhTriOverview.png");
            UpdateMapImages(minimap, plan != null ? plan : art.texture);
            UpdateDistricts(districts);

            daylight.Configure(global, Array.Empty<Light2D>(), Array.Empty<SpriteRenderer>(), Array.Empty<SpriteRenderer>());
            var lighting = new SerializedObject(daylight);
            lighting.FindProperty("dayColor").colorValue = Color.white;
            lighting.ApplyModifiedPropertiesWithoutUndo();
            daylight.SetNight(false);

            VerifyRoutes(player);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Không lưu được scene Thanh Huyền Tông.");
            AssetDatabase.SaveAssets();
            Debug.Log("Thanh Huyền Tông: saved the approved fortress art, walkable stairs, collisions, minimap and full map.");
        }

        private static T Find<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();

        private static Sprite ImportArtwork()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Artwork);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            Sprite art = AssetDatabase.LoadAssetAtPath<Sprite>(Artwork);
            if (art.rect.width != Width || art.rect.height != Height)
                throw new InvalidOperationException("Unexpected fortress artwork dimensions.");
            return art;
        }

        private static void AddSprite(Transform root, string name, Sprite sprite, Vector2 position, Material material, int order)
        {
            var child = new GameObject(name);
            child.transform.SetParent(root);
            child.transform.position = position;
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
        }

        private static void AddVisibleGateRoofs(Transform root, Texture2D image, Material material)
        {
            // Sample the exact same artwork over the passage only, so the hero disappears under the roof.
            var roofs = new (string name, int left, int top, int right, int bottom)[]
            {
                ("Mái cổng Tạp Dịch phía nam", 694, 950, 754, 990),
                ("Mái cổng Ngoại Môn phía nam", 692, 818, 756, 860),
                ("Mái cổng Nội Môn phía nam", 692, 700, 755, 747),
                ("Mái cổng Nội Môn phía bắc", 703, 244, 744, 263),
                ("Mái cổng Ngoại Môn phía bắc", 699, 157, 751, 181),
                ("Mái cổng Tạp Dịch phía bắc", 699, 34, 750, 58),
            };
            var existing = AssetDatabase.LoadAllAssetsAtPath(RoofAsset).OfType<Sprite>().ToDictionary(sprite => sprite.name);
            foreach (var roof in roofs)
            {
                if (!existing.TryGetValue(roof.name, out Sprite crop))
                {
                    var rect = new Rect(roof.left, Height - roof.bottom, roof.right - roof.left, roof.bottom - roof.top);
                    crop = Sprite.Create(image, rect, new Vector2(0.5f, 0.5f), PixelsPerUnit, 0, SpriteMeshType.FullRect);
                    crop.name = roof.name;
                    if (AssetDatabase.LoadMainAssetAtPath(RoofAsset) == null)
                        AssetDatabase.CreateAsset(crop, RoofAsset);
                    else
                        AssetDatabase.AddObjectToAsset(crop, RoofAsset);
                }
                AddSprite(root, roof.name, crop, MapPoint((roof.left + roof.right) * 0.5f, (roof.top + roof.bottom) * 0.5f), material, 300);
            }
        }

        private static void BuildCollisions(Transform root)
        {
            Wall(root, "Giới hạn bản đồ", 6, (6, 6), (1442, 6), (1442, 1080), (6, 1080), (6, 6));
            Ring(root, "Tường vòng Tạp Dịch", 53, 94, 1356, 1393, 62, 108, 948, 987, 692, 758);
            Ring(root, "Tường vòng Ngoại Môn", 187, 259, 1188, 1256, 182, 258, 823, 869, 688, 760);
            // The two side residences also have entrances in the south wall, as painted.
            Wall(root, "Tường vòng Nội Môn • tây", 14, (693, 260), (442, 260), (398, 307), (398, 658),
                (430, 699), (447, 699));
            Wall(root, "Tường vòng Nội Môn • bên trái cổng chính", 14, (489, 699), (693, 699));
            Wall(root, "Tường vòng Nội Môn • bên phải cổng chính", 14, (754, 699), (965, 699));
            Wall(root, "Tường vòng Nội Môn • đông", 14, (1009, 699), (1018, 699), (1049, 658), (1049, 307),
                (1007, 260), (754, 260));

            // South-facing stairs are walkable along the painted treads.
            Stair(root, "Bậc thang cổng Tạp Dịch", 694, 754, 985, 1033);
            Stair(root, "Bậc thang cổng Ngoại Môn", 690, 756, 854, 912);
            Stair(root, "Bậc thang cổng Nội Môn", 694, 752, 745, 788);
            Stair(root, "Bậc thang lên Sảnh Chính", 629, 818, 355, 411);
            Wall(root, "Mép nền Thánh Điện phía tây", 11, (537, 401), (627, 401));
            Wall(root, "Mép nền Thánh Điện phía đông", 11, (819, 401), (912, 401));
            Block(root, "Mặt tiền Thánh Điện", 559, 301, 885, 347);
            Block(root, "Mé tây nền Thánh Điện", 528, 334, 539, 402);
            Block(root, "Mé đông nền Thánh Điện", 913, 332, 925, 402);
            Wall(root, "Lan can Sân Triệu Tập phía tây", 8, (544, 408), (544, 513));
            Wall(root, "Lan can Sân Triệu Tập phía tây dưới", 8, (544, 551), (544, 685));
            Wall(root, "Lan can Sân Triệu Tập phía đông", 8, (902, 408), (902, 513));
            Wall(root, "Lan can Sân Triệu Tập phía đông dưới", 8, (902, 551), (902, 685));

            Compound(root, "Khu ở Ngoại Môn", 218, 291, 389, 631, 284, 333);
            Compound(root, "Khu học tập", 1063, 291, 1231, 631, 1125, 1177);
            Wall(root, "Sân luyện võ • tường và cổng", 9, (356, 834), (240, 834), (219, 807),
                (219, 689), (237, 670), (375, 670), (424, 713), (463, 713),
                (486, 738), (486, 806), (462, 834), (394, 834));
            Compound(root, "Nhà Luyện Đan", 514, 722, 658, 832, 564, 609);
            Compound(root, "Vạn Khí Các", 793, 723, 943, 833, 848, 892);
            Wall(root, "Nhà Trưởng Lão Ngoại Môn • tường và cổng", 9, (1060, 832), (992, 832),
                (976, 809), (976, 753), (997, 722), (1026, 717), (1070, 671),
                (1208, 671), (1230, 694), (1230, 804), (1206, 832), (1104, 832));
            Wall(root, "Khu ở Trưởng Lão • tường và cổng", 9, (447, 546), (413, 546), (413, 353), (525, 353), (525, 510));
            Wall(root, "Khu ở Trưởng Lão • góc đông nam", 9, (525, 536), (525, 546), (489, 546));
            Compound(root, "Nhà Chân Truyền", 411, 552, 530, 671, 449, 489);
            Wall(root, "Khu ở Nội Môn • góc tây nam", 9, (964, 680), (916, 680), (916, 553));
            Wall(root, "Khu ở Nội Môn • tường và cổng", 9, (916, 528), (916, 442), (1044, 442), (1044, 680), (1009, 680));

            var footprints = new (string name, int l, int t, int r, int b)[]
            {
                ("Nhà Ngoại Môn phía bắc", 252, 326, 349, 356), ("Nhà Ngoại Môn giữa", 245, 405, 354, 434),
                ("Nhà Ngoại Môn phía nam", 245, 571, 357, 602), ("Giảng đường phía bắc", 1100, 325, 1197, 359),
                ("Giảng đường trái", 1083, 414, 1127, 437), ("Giảng đường phải", 1164, 411, 1207, 437),
                ("Gian học phía nam trái", 1082, 573, 1130, 595), ("Gian học phía nam phải", 1167, 570, 1212, 594),
                ("Võ đường", 273, 709, 379, 735), ("Lò luyện đan", 534, 756, 649, 789),
                ("Bệ khí cụ", 835, 753, 877, 782), ("Nhà Trưởng Lão Ngoại Môn", 1066, 720, 1178, 752),
                ("Nhà Trưởng Lão phía bắc", 446, 390, 506, 411), ("Nhà Trưởng Lão giữa", 426, 449, 472, 468),
                ("Nhà Trưởng Lão phía nam", 442, 527, 491, 545), ("Nhà Chân Truyền", 448, 586, 506, 610),
                ("Nhà Nội Môn phía bắc", 950, 466, 1011, 487), ("Nhà Nội Môn giữa trái", 930, 513, 980, 530),
                ("Nhà Nội Môn giữa phải", 996, 524, 1035, 546), ("Nhà Nội Môn phía nam", 950, 576, 1022, 597),
                ("Tháp Cửu Tầng và hồ", 926, 346, 1025, 434), ("Hồ nhà Trưởng Lão", 1146, 777, 1219, 814),
                ("Nhà Tạp Dịch tây bắc", 69, 290, 117, 310), ("Nhà Tạp Dịch phía tây", 77, 698, 118, 726),
                ("Nhà Tạp Dịch tây nam", 93, 891, 143, 915), ("Nhà Tạp Dịch đông bắc", 1300, 258, 1354, 283),
                ("Nhà Tạp Dịch phía đông", 1310, 576, 1356, 599), ("Nhà Tạp Dịch đông nam", 1170, 915, 1228, 946),
            };
            foreach (var building in footprints)
                Block(root, building.name, building.l, building.t, building.r, building.b);
        }

        private static void Ring(Transform root, string name, int left, int nw, int ne, int right,
            int north, int upperCorner, int lowerCorner, int south, int gateLeft, int gateRight)
        {
            Wall(root, name + " • tây", 14, (gateLeft, north), (nw, north), (left, upperCorner),
                (left, lowerCorner), (nw, south), (gateLeft, south));
            Wall(root, name + " • đông", 14, (gateRight, north), (ne, north), (right, upperCorner),
                (right, lowerCorner), (ne, south), (gateRight, south));
        }

        private static void Compound(Transform root, string name, int left, int top, int right, int bottom,
            int gateLeft, int gateRight) =>
            Wall(root, name + " • tường và cổng", 9, (gateLeft, bottom), (left, bottom), (left, top),
                (right, top), (right, bottom), (gateRight, bottom));

        private static void Stair(Transform root, string name, int left, int right, int top, int bottom)
        {
            var stairs = new GameObject(name).transform;
            stairs.SetParent(root, false);
            Wall(stairs, "Lan can trái", 7, (left, top), (left, bottom));
            Wall(stairs, "Lan can phải", 7, (right, top), (right, bottom));
        }

        private static void Wall(Transform root, string name, float width, params (int x, int y)[] points)
        {
            var wall = new GameObject(name);
            wall.transform.SetParent(root, false);
            EdgeCollider2D edge = wall.AddComponent<EdgeCollider2D>();
            edge.edgeRadius = width * 0.5f / PixelsPerUnit;
            edge.points = points.Select(point => MapPoint(point.x, point.y)).ToArray();
        }

        private static void Block(Transform root, string name, int left, int top, int right, int bottom)
        {
            var block = new GameObject(name);
            block.transform.SetParent(root, false);
            Rect rect = MapRect(left, top, right, bottom);
            block.transform.position = rect.center;
            block.AddComponent<BoxCollider2D>().size = rect.size;
        }

        private static void SetRect(Component owner, string field, Rect rect)
        {
            var serialized = new SerializedObject(owner);
            serialized.FindProperty(field).rectValue = rect;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void UpdateMapImages(SectMapDisplay map, Texture2D art)
        {
            var views = map.transform.root.GetComponentsInChildren<RawImage>(true);
            var images = map.transform.root.GetComponentsInChildren<Image>(true);
            foreach (string name in new[] { "Minimap image", "Full map image" })
            {
                RawImage image = views.Single(candidate => candidate.name == name);
                image.texture = art;
                image.uvRect = new Rect(0f, 0f, 1f, 1f);
                Vector2 size = image.rectTransform.sizeDelta;
                float newHeight = size.x * Height / Width;
                image.rectTransform.sizeDelta = new Vector2(size.x, newHeight);
                var border = images.Single(candidate => candidate.name == name + " border");
                border.rectTransform.sizeDelta += new Vector2(0f, newHeight - size.y);
            }
            // The approved illustration already contains the location labels.
            RawImage largeMap = views.Single(candidate => candidate.name == "Full map image");
            foreach (Transform child in largeMap.transform)
                if (child.name != "Full map player")
                    child.gameObject.SetActive(false);
        }

        private static void UpdateDistricts(SectDistrictDisplay display)
        {
            var areas = new (string name, int l, int t, int r, int b)[]
            {
                ("Sảnh Chính", 533, 303, 918, 414), ("Sân Triệu Tập", 543, 414, 903, 697),
                ("Khu Ở Nội Môn", 916, 442, 1044, 681), ("Nhà Chân Truyền", 410, 551, 532, 675),
                ("Khu Ở Trưởng Lão", 412, 351, 529, 548), ("Tháp Cửu Tầng", 918, 311, 1031, 439),
                ("Khu Ở Ngoại Môn", 217, 290, 391, 635), ("Khu Học Tập", 1061, 287, 1234, 634),
                ("Sân Luyện Võ", 219, 673, 486, 834), ("Nhà Luyện Đan", 512, 719, 659, 833),
                ("Vạn Khí Các", 789, 719, 943, 834), ("Trưởng Lão Ngoại Môn", 985, 673, 1232, 835),
                ("Nội Môn", 399, 260, 1048, 700), ("Ngoại Môn", 190, 179, 1255, 872),
                ("Tạp Dịch", 53, 60, 1393, 987),
            };
            var serialized = new SerializedObject(display);
            SerializedProperty array = serialized.FindProperty("districts");
            array.arraySize = areas.Length;
            for (int i = 0; i < areas.Length; i++)
            {
                var area = areas[i];
                var element = array.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("name").stringValue = area.name;
                element.FindPropertyRelative("bounds").rectValue = MapRect(area.l, area.t, area.r, area.b);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void VerifyRoutes(PlayerController player)
        {
            Collider2D body = player.GetComponent<Collider2D>();
            body.enabled = false;
            try
            {
                Physics2D.SyncTransforms();
                AssertOpen("cổng phía nam và ba vòng tới sảnh", (724, 1064), (724, 352));
                AssertOpen("mặt bậc thang chính", (651, 415), (651, 353));
                AssertOpen("khu ở Ngoại Môn", (307, 652), (307, 612));
                AssertOpen("sân luyện võ", (375, 848), (375, 775));
                AssertOpen("khu học tập", (1151, 657), (1151, 608));
                AssertOpen("khu ở Nội Môn", (986, 710), (986, 608));
                AssertOpen("nhà Chân Truyền", (470, 709), (470, 651));
                AssertOpen("sân nhà Luyện Đan", (585, 848), (585, 802));
                AssertOpen("từ Sân Triệu Tập sang khu Trưởng Lão", (581, 523), (507, 523));
                AssertOpen("từ Sân Triệu Tập sang khu ở Nội Môn", (875, 541), (931, 541));
                AssertBlocked("tường Ngoại Môn", (497, 888), (497, 850));
                AssertBlocked("lan can bậc thang chính", (650, 382), (601, 382));
                AssertBlocked("mặt tiền Sảnh Chính", (725, 352), (725, 328));
            }
            finally
            {
                body.enabled = true;
            }
        }

        private static Collider2D Cast((int x, int y) from, (int x, int y) to)
        {
            Vector2 a = MapPoint(from.x, from.y);
            Vector2 delta = MapPoint(to.x, to.y) - a;
            return Physics2D.CircleCast(a, 0.28f, delta.normalized, delta.magnitude).collider;
        }

        private static void AssertOpen(string name, (int x, int y) from, (int x, int y) to)
        {
            Collider2D hit = Cast(from, to);
            if (hit != null)
                throw new InvalidOperationException($"Lối đi {name} bị chặn bởi {hit.name}.");
        }

        private static void AssertBlocked(string name, (int x, int y) from, (int x, int y) to)
        {
            if (Cast(from, to) == null)
                throw new InvalidOperationException($"Thiếu va chạm tại {name}.");
        }
    }
}
