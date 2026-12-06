using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using PhamNhanVanDao.Player;
using PhamNhanVanDao.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace PhamNhanVanDao.EditorTools
{
    /// <summary>
    /// Swaps the hand-painted scenery of the sect map (ThanhHuyenTong) for the Blender renders of
    /// Tools/Blender/sect_assets.py and the Cửu Tầng Tháp of Tools/Blender/cuu_tang_thap.py (all in Assets/Art/Sect3D):
    /// lit colour sprite with normal map, glow layer, ground shadow, collider from the model's
    /// footprint, walk-behind fade, night lights. The courtyard walls become 3D walls, the player becomes the Blender
    /// Ninji, and the scene gets post-processing and the day/night toggle (N).
    /// Each piece keeps a <see cref="SceneryArtSource"/> with its old look, so the swap can be re-run or undone.
    /// </summary>
    public static class SectArtSwap
    {
        private const string MapScenePath = "Assets/Scenes/ThanhHuyenTong.unity";
        private const string ArtRoot = "Assets/Art/Sect3D";
        private const string TowerAsset = "CuuTangThap3D";
        private const string SceneryRoot = "Sect buildings and scenery";
        private const string ShadowRoot = "Bóng đổ cảnh vật (Blender)";
        private const string WallRoot = "Tường bao (Blender)";
        private const string LightRoot = "Đèn đêm (Blender)";
        private const string DayNightName = "Ngày đêm (phím N)";
        private const string PostName = "Hậu kỳ (bloom, màu)";
        private const string CollisionRoot = "Map collision";
        private const string WaterTilemap = "Water and gardens";
        private const string GroundTilemap = "Grass and paths";
        private const string DeckGuardChild = "Chặn hai bên mặt cầu (Blender)";
        private const string GlowChild = "Glow (Blender)";
        private const string AttachChild = "Lan can trước (Blender)";
        private const string BackupDir = "Logs/SceneBackups";
        private const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
        private const string UnlitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private const int ShadowOrder = WalkBehindSetup.DepthOrder - 1;   // over the ground and flat decoration, under everything standing

        // hand-painted sprite (by sprite name) -> Blender asset(s); several = variants picked per position
        private static readonly Dictionary<string, string[]> Swap = new Dictionary<string, string[]>
        {
            ["Painted pine"] = new[] { "Pine", "Pine2" },
            ["Ochre tree"] = new[] { "OchreTree", "OchreTree2" },
            ["Meadow flowers"] = new[] { "MeadowFlowers" },
            ["Flowering shrub"] = new[] { "PeonyShrub" },
            ["Low stone shelf"] = new[] { "StoneShelf" },
            ["Stone lantern"] = new[] { "StoneLantern" },
            ["Lantern"] = new[] { "PathLantern" },
            ["Jade pots"] = new[] { "JadePots" },
            ["Lotus"] = new[] { "Lotus" },
            ["NhaMonDe"] = new[] { "DiscipleHouse" },
            ["Post"] = new[] { "TrainingPost" },
            ["Guardian"] = new[] { "GuardianLion" },
            ["Tea stall"] = new[] { "TeaStall" },
            ["Jade karst peaks"] = new[] { "KarstPeaks" },
            ["Jade fountain"] = new[] { "JadeFountain" },
            ["Wooden bridge"] = new[] { "Bridge" },
            ["Cổng Tông Môn"] = new[] { "SectGate" },
            ["Mossy boulder"] = new[] { "MossyBoulder" },
            ["Fountain"] = new[] { "IncenseUrn" },
            ["Kệ dược liệu"] = new[] { "HerbShelf" },
            ["TangKinhCac"] = new[] { "Library" },
            ["VoDuong"] = new[] { "MartialHall" },
            ["CuuTangThap"] = new[] { TowerAsset },
            ["ChinhDien_Concept"] = new[] { "MainHall" },
            ["Lò luyện đan"] = new[] { "AlchemyCauldron" },
            ["Vạn Khí Các"] = new[] { "ArtifactPavilion" },
        };

        // lying on the ground or water: keep their old (low) sorting order, no collider
        private static readonly HashSet<string> FlatAssets = new HashSet<string> { "Lotus", "Bridge" };

        // the tower's lamps, as in the art pilot (offset from the tower's base at scale 1)
        private static readonly (Vector2 offset, Color color, float intensity, float inner, float outer, float height)[] TowerLamps =
        {
            (new Vector2(-0.89f, 0.19f), new Color(1f, 0.5f, 0.22f), 1.7f, 0.15f, 3.2f, 0.9f),
            (new Vector2(0.89f, 0.19f), new Color(1f, 0.5f, 0.22f), 1.7f, 0.15f, 3.2f, 0.9f),
            (new Vector2(0f, -0.9f), new Color(1f, 0.62f, 0.3f), 0.9f, 0.3f, 2.6f, 1.2f),
        };

#pragma warning disable 0649 // filled by JsonUtility
        [Serializable]
        private sealed class SpriteMeta
        {
            public int[] box;
            public float[] pivot;
            public int[] size;

            public bool Valid => box != null && box.Length == 4 && pivot != null && pivot.Length == 2;
        }

        [Serializable]
        private sealed class SpriteSet
        {
            public SpriteMeta Color;
            public SpriteMeta Shadow;
            public SpriteMeta Normal;
            public SpriteMeta Glow;
        }

        [Serializable]
        private sealed class LightMeta
        {
            public float[] pos;
            public float height;
            public float[] color;
            public float intensity;
            public float radius;
        }

        [Serializable]
        private sealed class TileMeta
        {
            public string axis;
            public float from;
            public float to;
        }

        [Serializable]
        private sealed class AttachMeta
        {
            public string to;
            public float[] offset;
        }

        /// <summary>Arched bridge deck, in model units: length end to end, width rail to rail, rise of the middle over the ends.</summary>
        [Serializable]
        private sealed class DeckMeta
        {
            public float length;
            public float width;
            public float rise;
        }

        [Serializable]
        private sealed class AssetMeta
        {
            public float ppu;
            public SpriteSet sprites;
            public float designedFor;
            public LightMeta[] lights;
            public TileMeta tile;
            public AttachMeta attach;
            public float lift;
            public DeckMeta deck;
        }
#pragma warning restore 0649

        private sealed class Art
        {
            public string Name;
            public AssetMeta Meta;
            public Sprite Color, Glow, Shadow;
            public List<Vector2[]> Footprint;

            /// <summary>Width of the old picture this model stands for at scale 1.</summary>
            public float RefWidth => Meta.designedFor > 0f ? Meta.designedFor : Color.rect.width / Color.pixelsPerUnit;
        }

        private static readonly Dictionary<string, Art> Cache = new Dictionary<string, Art>();

        // ------------------------------------------------------------------ menus

        private const string MenuRoot = "Phàm Nhân/Cảnh 3D (Blender)/";
        private const string ApplyMenuPath = MenuRoot + "BẬT bản 3D: Ninji, tháp, nhà, cây, tường, cầu";
        private const string RevertMenuPath = MenuRoot + "Hoàn tác: quay về ảnh vẽ tay cũ";

        [MenuItem(ApplyMenuPath, true)]
        [MenuItem(RevertMenuPath, true)]
        private static bool NotPlaying() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(ApplyMenuPath, false, 0)]
        public static void Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            string summary;
            try
            {
                summary = Apply();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog("Cảnh 3D", "Có lỗi khi thay ảnh 3D:\n\n" + e.Message +
                    "\n\nScene gốc đã được sao lưu trong Logs/SceneBackups.", "OK");
                return;
            }
            Debug.Log("[Sect3D] " + summary);
            EditorUtility.DisplayDialog("Cảnh 3D", "Đã thay xong:\n\n" + summary +
                "\n\nBấm Play để chạy thử, phím N đổi ngày/đêm.", "OK");
        }

        [MenuItem(RevertMenuPath, false, 100)]
        public static void RevertMenu()
        {
            if (!EditorUtility.DisplayDialog("Hoàn tác cảnh 3D",
                    "Bỏ toàn bộ ảnh 3D (Blender) và quay về ảnh vẽ tay cũ?", "Quay về ảnh cũ", "Huỷ"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log("[Sect3D] " + Revert());
        }


        /// <summary>Batch entry: Unity.exe -batchmode -executeMethod PhamNhanVanDao.EditorTools.SectArtSwap.FromCommandLine</summary>
        public static void FromCommandLine()
        {
            int code = 0;
            try
            {
                Debug.Log("[Sect3D] " + Apply());
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                code = 1;
            }
            EditorApplication.Exit(code);
        }

        // ------------------------------------------------------------------ swap

        public static string Apply()
        {
            AssetDatabase.Refresh();
            Cache.Clear();
            Backup();
            WalkBehindSetup.UseDepthSorting();
            Scene scene = EditorSceneManager.OpenScene(MapScenePath, OpenSceneMode.Single);
            var lit = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
            var unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath);

            GameObject scenery = Root(scene, SceneryRoot);
            Transform shadowRoot = FreshRoot(scene, ShadowRoot);
            Transform lightRoot = FreshRoot(scene, LightRoot);
            Transform wallRoot = FreshRoot(scene, WallRoot);
            var glows = new List<SpriteRenderer>();
            var shadows = new List<SpriteRenderer>();
            var lamps = new List<Light2D>();
            var blocks = new List<Transform>();
            var skipped = new List<string>();
            int standing = 0, decoration = 0, bridges = 0;
            GameObject player = Root(scene, "Player");
            PlayerFootBox(player, out float footBelow, out float footAbove);

            foreach (Transform child in scenery.transform.Cast<Transform>().ToList())
            {
                var sr = child.GetComponent<SpriteRenderer>();
                if (sr == null)
                    continue;
                var source = child.GetComponent<SceneryArtSource>();
                Sprite original = source != null ? source.originalSprite : sr.sprite;
                if (original == null)
                    continue;
                if (original.texture.name == "Block")
                {
                    blocks.Add(child);
                    continue;
                }
                if (!Swap.TryGetValue(Key(original), out string[] options))
                {
                    skipped.Add(child.name + " (" + original.name + ")");
                    continue;
                }
                if (source == null)
                {
                    source = child.gameObject.AddComponent<SceneryArtSource>();
                    source.Remember(sr);
                }
                string assetName = options[options.Length == 1 ? 0 : Variant(source.originalPosition, options.Length)];
                Art art = Load(assetName);
                source.asset = assetName;
                EditorUtility.SetDirty(source);

                ClearGenerated(child);
                source.RestoreTiles();
                float scale = PlaceLike(child, source, art);
                if (art.Meta.deck != null && art.Meta.deck.length > 0f)
                {
                    if (OpenRiverUnder(scene, child, source, art.Meta.deck, scale, footBelow, footAbove))
                        bridges++;
                }
                else
                {
                    RemoveComponent<BridgeArch>(child);
                }
                bool flat = FlatAssets.Contains(assetName);
                bool walkThrough = !flat && (WalkBehindSetup.Walkable.Contains(child.name) ||
                                             (art.Footprint.Count == 0 && assetName != TowerAsset));
                int order = flat ? source.originalOrder : WalkBehindSetup.DepthOrder;

                sr.sprite = art.Color;
                sr.sharedMaterial = lit;
                sr.color = new Color(1f, 1f, 1f, source.originalColor.a);
                sr.flipX = false;
                sr.flipY = false;
                sr.drawMode = SpriteDrawMode.Simple;
                sr.spriteSortPoint = SpriteSortPoint.Pivot;
                sr.enabled = true;

                // body and glow sort together, at the object's base
                SpriteRenderer glow = null;
                var group = child.GetComponent<SortingGroup>();
                if (art.Glow != null)
                {
                    if (group == null)
                        group = child.gameObject.AddComponent<SortingGroup>();
                    group.sortingLayerID = sr.sortingLayerID;
                    group.sortingOrder = order;
                    sr.sortingOrder = 0;
                    glow = NewSprite(child, GlowChild, art.Glow, unlit, 1, sr.sortingLayerID);
                    glow.transform.localPosition = Vector3.zero;
                    glows.Add(glow);
                }
                else
                {
                    if (group != null)
                        Object.DestroyImmediate(group);
                    sr.sortingOrder = order;
                }

                var poly = child.GetComponent<PolygonCollider2D>();
                var fade = child.GetComponent<OccluderFade>();
                if (flat || walkThrough)
                {
                    if (poly != null)
                        Object.DestroyImmediate(poly);
                    if (fade != null)
                        Object.DestroyImmediate(fade);
                    decoration++;
                }
                else
                {
                    if (art.Footprint.Count > 0)
                        SetCollider(child, art.Footprint);
                    else
                        WalkBehindSetup.SetFootprintCollider(sr);
                    if (fade == null)
                        fade = child.gameObject.AddComponent<OccluderFade>();
                    fade.Configure(new[] { sr }, glow != null ? new[] { glow } : null);
                    EditorUtility.SetDirty(fade);
                    standing++;
                }
                EditorUtility.SetDirty(sr);

                int shadowOrder = flat ? Mathf.Max(-18, source.originalOrder - 1) : ShadowOrder;
                shadows.Add(NewShadow(shadowRoot, child.name, art.Shadow, child.position, scale, shadowOrder, unlit, sr.sortingLayerID));
                AddLamps(lightRoot, child.name, child.position, art, scale, lamps);

                // the bridge's near railing is drawn over the player who walks on the deck
                if (assetName == "Bridge")
                {
                    Art rail = Load("BridgeRail");
                    SpriteRenderer railSr = NewSprite(child, AttachChild, rail.Color, lit, WalkBehindSetup.DepthOrder, sr.sortingLayerID);
                    float[] off = rail.Meta.attach != null && rail.Meta.attach.offset != null && rail.Meta.attach.offset.Length == 2
                        ? rail.Meta.attach.offset : new[] { 0f, -0.33f };
                    railSr.transform.localPosition = new Vector3(off[0], off[1], 0f);
                    railSr.spriteSortPoint = SpriteSortPoint.Pivot;
                    shadows.Add(NewShadow(shadowRoot, child.name + " (lan can)", rail.Shadow, railSr.transform.position, scale,
                        shadowOrder, unlit, sr.sortingLayerID));
                }
            }

            int walls = BuildWalls(blocks, wallRoot, shadowRoot, shadows, lit, unlit);

            // the player: the Blender Ninji, depth-sorted with the scenery, climbing over arched bridges
            BlenderArtTools.UseBlenderNinji(player);
            WalkBehindSetup.SetupPlayer(player);
            SetupArchWalker(player);

            SetupLighting(scene, lamps, glows, shadows);
            SetupHud(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            if (skipped.Count > 0)
                Debug.LogWarning("[Sect3D] Chưa có bản 3D, giữ nguyên: " + string.Join(", ", skipped));
            return $"{standing} công trình/cây/đồ vật 3D, {decoration} hoa cỏ/cầu/sen, {walls} đoạn tường, {lamps.Count} đèn đêm; " +
                   $"{bridges} cầu có nước chảy bên dưới và đi vồng theo mặt cầu; nhân vật Ninji 3D; nhấn N trong Play để đổi ngày/đêm";
        }

        /// <summary>Put the hand-painted pictures back (and their old colliders).</summary>
        public static string Revert()
        {
            Scene scene = EditorSceneManager.OpenScene(MapScenePath, OpenSceneMode.Single);
            int restored = 0;
            foreach (SceneryArtSource source in Root(scene, SceneryRoot).GetComponentsInChildren<SceneryArtSource>(true))
            {
                Transform t = source.transform;
                var sr = t.GetComponent<SpriteRenderer>();
                ClearGenerated(t);
                source.RestoreTiles();
                RemoveComponent<BridgeArch>(t);
                var group = t.GetComponent<SortingGroup>();
                if (group != null)
                    Object.DestroyImmediate(group);
                if (source.asset == "Wall")
                {
                    sr.enabled = source.originalEnabled;
                }
                else
                {
                    sr.sprite = source.originalSprite;
                    sr.sharedMaterial = source.originalMaterial;
                    sr.color = source.originalColor;
                    sr.flipX = source.originalFlipX;
                    sr.sortingOrder = source.originalOrder;
                    sr.enabled = source.originalEnabled;
                    t.position = source.originalPosition;
                    t.localScale = source.originalScale;
                    var poly = t.GetComponent<PolygonCollider2D>();
                    if (poly != null && !source.originalHadCollider)
                        Object.DestroyImmediate(poly);
                    var fade = t.GetComponent<OccluderFade>();
                    if (fade != null)
                        Object.DestroyImmediate(fade);
                }
                EditorUtility.SetDirty(sr);
                Object.DestroyImmediate(source);
                restored++;
            }
            foreach (string name in new[] { ShadowRoot, WallRoot, LightRoot, DayNightName, PostName })
            {
                GameObject go = scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);
                if (go != null)
                    Object.DestroyImmediate(go);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            // colliders and fades of the hand-painted pictures
            string walk = WalkBehindSetup.ApplyToMapScene();
            return $"{restored} món đã trả về ảnh vẽ tay; {walk}";
        }

        // ------------------------------------------------------------------ placing

        /// <summary>
        /// Same width as the old picture (or the model's own size for pieces with a designed size), standing on the
        /// old picture's bottom line, centred where it was. Returns the uniform scale.
        /// </summary>
        private static float PlaceLike(Transform t, SceneryArtSource source, Art art)
        {
            Sprite o = source.originalSprite;
            Vector3 parent = t.parent != null ? t.parent.lossyScale : Vector3.one;
            float sx = Mathf.Abs(source.originalScale.x * parent.x), sy = Mathf.Abs(source.originalScale.y * parent.y);
            float ow = o.rect.width / o.pixelsPerUnit * sx, oh = o.rect.height / o.pixelsPerUnit * sy;
            var op = new Vector2(o.pivot.x / o.rect.width, o.pivot.y / o.rect.height);
            if (source.originalFlipX)
                op.x = 1f - op.x;
            float bottom = source.originalPosition.y - op.y * oh;
            float centerX = source.originalPosition.x + (0.5f - op.x) * ow;

            float scale = ow / art.RefWidth;
            Sprite n = art.Color;
            float nw = n.rect.width / n.pixelsPerUnit * scale, nh = n.rect.height / n.pixelsPerUnit * scale;
            var np = new Vector2(n.pivot.x / n.rect.width, n.pivot.y / n.rect.height);
            t.position = new Vector3(centerX - (0.5f - np.x) * nw, bottom + np.y * nh, source.originalPosition.z);
            t.localScale = new Vector3(scale / parent.x, scale / parent.y, 1f);
            return scale;
        }

        private static int Variant(Vector3 p, int n)
        {
            unchecked
            {
                int h = (Mathf.RoundToInt(p.x * 10f) * 73856093) ^ (Mathf.RoundToInt(p.y * 10f) * 19349663);
                return (h & 0x7fffffff) % n;
            }
        }

        private static string Key(Sprite sprite)
        {
            return sprite.name.Normalize(NormalizationForm.FormC);
        }

        private static void ClearGenerated(Transform t)
        {
            foreach (Transform c in t.Cast<Transform>().ToList())
                if (c.name == GlowChild || c.name == AttachChild || c.name == DeckGuardChild)
                    Object.DestroyImmediate(c.gameObject);
        }

        private static void RemoveComponent<T>(Component on) where T : Component
        {
            var c = on.GetComponent<T>();
            if (c != null)
                Object.DestroyImmediate(c);
        }

        // ------------------------------------------------------------------ arched bridges

        /// <summary>
        /// Under an arched bridge: the river flows where the paving used to cross it, the deck sits in the middle of
        /// the crossing, two strips of collision over the water keep walkers on the deck between its railings, and a
        /// <see cref="BridgeArch"/> lifts them over the arch. Needs the river's boxes in "Map collision" just below and
        /// above the bridge; without them the bridge is left as placed.
        /// </summary>
        private static bool OpenRiverUnder(Scene scene, Transform bridge, SceneryArtSource source, DeckMeta deck, float scale,
                                           float footBelow, float footAbove)
        {
            GameObject collision = scene.GetRootGameObjects().FirstOrDefault(g => g.name == CollisionRoot);
            if (collision == null)
            {
                Debug.LogWarning("[Sect3D] Không thấy '" + CollisionRoot + "', cầu '" + bridge.name + "' giữ nguyên");
                return false;
            }
            float x = bridge.position.x, y = bridge.position.y, halfSpan = deck.length * 0.5f * scale;
            Rect below = default, above = default;
            bool hasBelow = false, hasAbove = false;
            foreach (BoxCollider2D box in collision.GetComponentsInChildren<BoxCollider2D>())
            {
                if (!box.enabled)
                    continue;
                Rect r = WorldRect(box);
                // the river runs under the bridge, narrower than the deck
                if (r.xMin > x || r.xMax < x || r.xMin < x - halfSpan || r.xMax > x + halfSpan)
                    continue;
                if (r.yMax <= y + 0.25f)
                {
                    if (!hasBelow || r.yMax > below.yMax)
                        below = r;
                    hasBelow = true;
                }
                else if (r.yMin >= y - 0.25f)
                {
                    if (!hasAbove || r.yMin < above.yMin)
                        above = r;
                    hasAbove = true;
                }
            }
            if (!hasBelow || !hasAbove || above.yMin <= below.yMax)
            {
                Debug.LogWarning("[Sect3D] Không thấy khúc sông dưới cầu '" + bridge.name + "', cầu giữ nguyên");
                return false;
            }
            float gapBottom = below.yMax, gapTop = above.yMin;
            float waterMin = Mathf.Max(below.xMin, above.xMin), waterMax = Mathf.Min(below.xMax, above.xMax);

            // deck in the middle of the crossing
            float deckY = (gapBottom + gapTop) * 0.5f;
            bridge.position = new Vector3(bridge.position.x, deckY, bridge.position.z);

            // feet stay between the railings: just behind the near one, a little short of the far one
            float halfDepth = deck.width * 0.5f * 0.5f * scale;
            float feetLow = deckY - halfDepth * 0.8f, feetHigh = deckY + halfDepth * 0.6f;
            var guard = new GameObject(DeckGuardChild);
            guard.transform.SetParent(bridge, false);
            float lowTop = feetLow + footBelow, highBottom = feetHigh + footAbove;
            if (lowTop > gapBottom)
                AddWorldBox(guard.transform, Rect.MinMaxRect(waterMin, gapBottom, waterMax, lowTop));
            if (highBottom < gapTop)
                AddWorldBox(guard.transform, Rect.MinMaxRect(waterMin, highBottom, waterMax, gapTop));

            var arch = bridge.GetComponent<BridgeArch>();
            if (arch == null)
                arch = bridge.gameObject.AddComponent<BridgeArch>();
            arch.Configure(deck.length, deck.width, deck.rise);
            EditorUtility.SetDirty(arch);

            // water where the paving crossed the river, copied from the river just above (or below) the crossing
            Tilemap water = FindTilemap(scene, WaterTilemap), ground = FindTilemap(scene, GroundTilemap);
            if (water == null)
            {
                Debug.LogWarning("[Sect3D] Không thấy tilemap '" + WaterTilemap + "', dưới cầu vẫn là đường gạch");
                return true;
            }
            Vector3Int a = water.WorldToCell(new Vector3(waterMin + 0.01f, gapBottom + 0.01f, 0f));
            Vector3Int b = water.WorldToCell(new Vector3(waterMax - 0.01f, gapTop - 0.01f, 0f));
            var rows = new Vector3Int(0, b.y - a.y + 1, 0);
            for (int cx = a.x; cx <= b.x; cx++)
            {
                for (int cy = a.y; cy <= b.y; cy++)
                {
                    var cell = new Vector3Int(cx, cy, a.z);
                    Vector3Int from = cell + rows;
                    if (water.GetTile(from) == null)
                        from = cell - rows;
                    if (water.GetTile(from) == null)
                        continue;
                    CopyTile(source, water, from, cell);
                    if (ground != null)
                        CopyTile(source, ground, from, cell);
                }
            }
            EditorUtility.SetDirty(source);
            return true;
        }

        private static void CopyTile(SceneryArtSource source, Tilemap map, Vector3Int from, Vector3Int to)
        {
            source.RememberTile(map, to);
            TileBase tile = map.GetTile(from);
            map.SetTile(to, tile);
            if (tile != null)
                SceneryArtSource.SetLook(map, to, map.GetTransformMatrix(from), map.GetColor(from));
            EditorUtility.SetDirty(map);
        }

        private static Tilemap FindTilemap(Scene scene, string name)
        {
            return scene.GetRootGameObjects()
                .SelectMany(g => g.GetComponentsInChildren<Tilemap>(true))
                .FirstOrDefault(m => m.name == name);
        }

        private static Rect WorldRect(BoxCollider2D box)
        {
            Transform t = box.transform;
            Vector2 center = t.TransformPoint(box.offset);
            Vector3 s = t.lossyScale;
            var size = new Vector2(Mathf.Abs(box.size.x * s.x), Mathf.Abs(box.size.y * s.y));
            return new Rect(center - size * 0.5f, size);
        }

        private static void AddWorldBox(Transform on, Rect world)
        {
            var box = on.gameObject.AddComponent<BoxCollider2D>();
            Vector3 s = on.lossyScale;
            box.offset = on.InverseTransformPoint(world.center);
            box.size = new Vector2(world.width / Mathf.Abs(s.x), world.height / Mathf.Abs(s.y));
        }

        /// <summary>
        /// The player's collider relative to its feet (the sprite's pivot): how far its bottom and top edges are
        /// above the feet. Falls back to a small box standing on the feet.
        /// </summary>
        private static void PlayerFootBox(GameObject player, out float below, out float above)
        {
            below = 0f;
            above = 0.25f;
            var box = player.GetComponent<BoxCollider2D>();
            var picture = player.GetComponentInChildren<PlayerSpriteAnimation>(true);
            if (box == null)
                return;
            float feet = picture != null ? picture.transform.localPosition.y : box.offset.y - box.size.y * 0.5f;
            below = box.offset.y - box.size.y * 0.5f - feet;
            above = box.offset.y + box.size.y * 0.5f - feet;
        }

        private static void SetupArchWalker(GameObject player)
        {
            var picture = player.GetComponentInChildren<PlayerSpriteAnimation>(true);
            if (picture == null)
                return;
            var walker = player.GetComponent<ArchWalker>();
            if (walker == null)
                walker = player.AddComponent<ArchWalker>();
            walker.Configure(new[] { picture.transform }, picture.transform.localPosition);
            EditorUtility.SetDirty(walker);
        }

        private static void SetCollider(Transform t, List<Vector2[]> paths)
        {
            var poly = t.GetComponent<PolygonCollider2D>();
            if (poly == null)
                poly = t.gameObject.AddComponent<PolygonCollider2D>();
            poly.offset = Vector2.zero;
            poly.pathCount = paths.Count;
            for (int i = 0; i < paths.Count; i++)
                poly.SetPath(i, paths[i]);
            EditorUtility.SetDirty(poly);
        }

        private static SpriteRenderer NewSprite(Transform parent, string name, Sprite sprite, Material material, int order, int layer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = material;
            sr.sortingLayerID = layer;
            sr.sortingOrder = order;
            return sr;
        }

        private static SpriteRenderer NewShadow(Transform root, string name, Sprite sprite, Vector3 position, float scale, int order,
            Material unlit, int layer)
        {
            SpriteRenderer sr = NewSprite(root, name, sprite, unlit, order, layer);
            sr.transform.position = position;
            sr.transform.localScale = new Vector3(scale, scale, 1f);
            return sr;
        }

        private static void AddLamps(Transform root, string name, Vector3 basePosition, Art art, float scale, List<Light2D> lamps)
        {
            var parent = new GameObject(name).transform;
            parent.SetParent(root, false);
            if (art.Name == TowerAsset)
            {
                foreach (var l in TowerLamps)
                    lamps.Add(BlenderArtTools.PointLight(parent.gameObject, "Đèn", (Vector2)basePosition + l.offset * scale, l.color,
                        l.intensity, l.inner * scale, l.outer * scale, l.height * scale));
            }
            else if (art.Meta.lights != null)
            {
                foreach (LightMeta l in art.Meta.lights)
                {
                    if (l.pos == null || l.pos.Length < 2)
                        continue;
                    var at = (Vector2)basePosition + new Vector2(l.pos[0], l.pos[1]) * scale;
                    var color = l.color != null && l.color.Length >= 3 ? new Color(l.color[0], l.color[1], l.color[2]) : new Color(1f, 0.55f, 0.25f);
                    lamps.Add(BlenderArtTools.PointLight(parent.gameObject, "Đèn", at, color, l.intensity, l.radius * 0.08f * scale,
                        l.radius * scale, Mathf.Max(0.4f, l.height * scale * 0.7f)));
                }
            }
            if (parent.childCount == 0)
                Object.DestroyImmediate(parent.gameObject);
        }

        // ------------------------------------------------------------------ walls

        /// <summary>
        /// The courtyard walls were flat coloured blocks (wall + lighter cap). They keep their colliders; the blocks
        /// are hidden and a 3D wall stands in their place: one repeating strip along east-west walls; along
        /// north-south walls the tiled coping seen from above plus the wall's south end.
        /// </summary>
        private static int BuildWalls(List<Transform> blocks, Transform wallRoot, Transform shadowRoot, List<SpriteRenderer> shadows,
            Material lit, Material unlit)
        {
            if (blocks.Count == 0)
                return 0;
            Art h = Load("WallH"), v = Load("WallV"), end = Load("WallVEnd");
            var cap = new Regex(@"\bcap\b", RegexOptions.IgnoreCase);
            int count = 0;
            foreach (Transform b in blocks)
            {
                var sr = b.GetComponent<SpriteRenderer>();
                var source = b.GetComponent<SceneryArtSource>();
                if (source == null)
                {
                    source = b.gameObject.AddComponent<SceneryArtSource>();
                    source.Remember(sr);
                }
                source.asset = "Wall";
                EditorUtility.SetDirty(source);
                sr.enabled = false;
                EditorUtility.SetDirty(sr);
                if (cap.IsMatch(b.name) || !source.originalEnabled || !b.gameObject.activeInHierarchy)
                    continue;

                Sprite o = source.originalSprite;
                Vector3 s = b.lossyScale;
                var size = new Vector2(Mathf.Abs(o.bounds.size.x * s.x), Mathf.Abs(o.bounds.size.y * s.y));
                Vector2 center = (Vector2)b.position + Vector2.Scale((Vector2)o.bounds.center, (Vector2)s);
                int layer = sr.sortingLayerID;

                if (size.x >= size.y)
                {
                    var go = new GameObject(b.name);
                    go.transform.SetParent(wallRoot, false);
                    go.transform.position = center;
                    SpriteRenderer wall = Tiled(go.transform, "Tường", h.Color, lit, WalkBehindSetup.DepthOrder, layer, size.x, true);
                    go.AddComponent<OccluderFade>().Configure(new[] { wall }, null);
                    SpriteRenderer sh = Tiled(shadowRoot, b.name, h.Shadow, unlit, ShadowOrder, layer, size.x, true);
                    sh.transform.position = center;
                    shadows.Add(sh);
                }
                else
                {
                    float south = center.y - size.y * 0.5f, north = center.y + size.y * 0.5f;
                    float lift = v.Meta.lift > 0f ? v.Meta.lift : 0.82f;
                    // sorted at the north end: whoever stands beyond it is behind the wall
                    var go = new GameObject(b.name);
                    go.transform.SetParent(wallRoot, false);
                    go.transform.position = new Vector3(center.x, north, 0f);
                    var group = go.AddComponent<SortingGroup>();
                    group.sortingLayerID = layer;
                    group.sortingOrder = WalkBehindSetup.DepthOrder;
                    SpriteRenderer strip = Tiled(go.transform, "Mái tường", v.Color, lit, 0, layer, size.y, false);
                    strip.transform.position = new Vector3(center.x, south + lift, 0f);
                    go.AddComponent<OccluderFade>().Configure(new[] { strip }, null);
                    SpriteRenderer sh = Tiled(shadowRoot, b.name, v.Shadow, unlit, ShadowOrder, layer, size.y, false);
                    sh.transform.position = new Vector3(center.x, south, 0f);
                    shadows.Add(sh);

                    SpriteRenderer face = NewSprite(go.transform.parent, b.name + " (đầu tường)", end.Color, lit, WalkBehindSetup.DepthOrder, layer);
                    face.transform.position = new Vector3(center.x, south, 0f);
                    face.spriteSortPoint = SpriteSortPoint.Pivot;
                    shadows.Add(NewShadow(shadowRoot, b.name + " (đầu tường)", end.Shadow, face.transform.position, 1f, ShadowOrder, unlit, layer));
                }
                count++;
            }
            return count;
        }

        private static SpriteRenderer Tiled(Transform parent, string name, Sprite sprite, Material material, int order, int layer,
            float length, bool alongX)
        {
            SpriteRenderer sr = NewSprite(parent, name, sprite, material, order, layer);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            Vector2 native = sprite.rect.size / sprite.pixelsPerUnit;
            sr.size = alongX ? new Vector2(length, native.y) : new Vector2(native.x, length);
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            return sr;
        }

        // ------------------------------------------------------------------ lights, post-processing, day/night

        /// <summary>Bigger, bold labels on the corner minimap so they read clearly next to the day/night clock.</summary>
        private static void SetupHud(Scene scene)
        {
            GameObject hud = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Sect map UI");
            if (hud == null)
                return;
            (string path, int size, bool bold)[] labels =
            {
                ("Minimap/Zone title", 19, true),
                ("Minimap/Map shortcut", 18, false),
            };
            foreach (var (path, size, bold) in labels)
            {
                Transform t = hud.transform.Find(path);
                var text = t != null ? t.GetComponent<UnityEngine.UI.Text>() : null;
                if (text == null)
                    continue;
                text.fontSize = size;
                text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
                // long district names shrink to fit instead of being cut off
                text.resizeTextForBestFit = true;
                text.resizeTextMinSize = 12;
                text.resizeTextMaxSize = size;
                EditorUtility.SetDirty(text);
            }
        }

        private static void SetupLighting(Scene scene, List<Light2D> lamps, List<SpriteRenderer> glows, List<SpriteRenderer> shadows)
        {
            Light2D global = Object.FindObjectsByType<Light2D>(FindObjectsInactive.Include)
                .FirstOrDefault(l => l.lightType == Light2D.LightType.Global && l.gameObject.scene == scene);
            if (global == null)
            {
                global = new GameObject("Global Light 2D").AddComponent<Light2D>();
                global.lightType = Light2D.LightType.Global;
                global.targetSortingLayers = SortingLayer.layers.Select(l => l.id).ToArray();
            }
            global.intensity = 1f;
            EditorUtility.SetDirty(global);

            GameObject post = scene.GetRootGameObjects().FirstOrDefault(g => g.name == PostName) ?? new GameObject(PostName);
            var volume = post.GetComponent<Volume>();
            if (volume == null)
                volume = post.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = BlenderArtTools.LoadOrCreateVolumeProfile();
            EditorUtility.SetDirty(volume);

            GameObject cameraObject = scene.GetRootGameObjects().FirstOrDefault(g => g.GetComponent<Camera>() != null);
            if (cameraObject != null)
            {
                var data = cameraObject.GetComponent<Camera>().GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                EditorUtility.SetDirty(data);
            }

            GameObject dayNightObject = scene.GetRootGameObjects().FirstOrDefault(g => g.name == DayNightName) ?? new GameObject(DayNightName);
            var dayNight = dayNightObject.GetComponent<DayNightCycle>();
            if (dayNight == null)
                dayNight = dayNightObject.AddComponent<DayNightCycle>();
            dayNight.Configure(global, lamps.ToArray(), glows.ToArray(), shadows.ToArray());
            dayNight.SetNight(false);
            EditorUtility.SetDirty(dayNight);
        }

        // ------------------------------------------------------------------ art import

        private static Art Load(string name)
        {
            if (Cache.TryGetValue(name, out Art art))
                return art;
            string dir = ArtRoot + "/" + name;
            string jsonPath = dir + "/" + name + ".json";
            if (!File.Exists(jsonPath))
                throw new FileNotFoundException("Thiếu ảnh Blender (chạy Tools/Blender/sect_assets.py rồi chép vào " + ArtRoot + ")", jsonPath);
            string json = File.ReadAllText(jsonPath);
            var meta = JsonUtility.FromJson<AssetMeta>(json);
            bool tiled = meta.tile != null && !string.IsNullOrEmpty(meta.tile.axis);
            bool tiledY = tiled && meta.tile.axis == "y";
            string normal = dir + "/" + name + "_Normal.png";
            ImportNormalMap(normal);
            art = new Art { Name = name, Meta = meta, Footprint = ParseFootprint(json) };
            art.Color = ImportSprite(dir + "/" + name + "_Color.png", meta.ppu, Pivot(meta.sprites.Color, tiledY), normal, !tiled, tiled);
            if (meta.sprites.Glow != null && meta.sprites.Glow.Valid && File.Exists(dir + "/" + name + "_Glow.png"))
                art.Glow = ImportSprite(dir + "/" + name + "_Glow.png", meta.ppu, Pivot(meta.sprites.Glow, tiledY), null, false, tiled);
            art.Shadow = ImportSprite(dir + "/" + name + "_Shadow.png", meta.ppu, Pivot(meta.sprites.Shadow, tiledY), null, false, tiled);
            Cache[name] = art;
            return art;
        }

        /// <summary>Strips along y repeat from their bottom edge; everything else pivots on the model's origin.</summary>
        private static Vector2 Pivot(SpriteMeta meta, bool bottom)
        {
            return new Vector2(meta.pivot[0], bottom ? 0f : meta.pivot[1]);
        }

        private static void ImportNormalMap(string path)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti == null)
                throw new FileNotFoundException("Thiếu normal map", path);
            if (ti.textureType == TextureImporterType.NormalMap && !ti.mipmapEnabled && ti.maxTextureSize == 2048)
                return;
            ti.textureType = TextureImporterType.NormalMap;
            ti.convertToNormalmap = false;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }

        private static Sprite ImportSprite(string path, float ppu, Vector2 pivot, string normalMapPath, bool physicsShape, bool fullRect)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti == null)
                throw new FileNotFoundException("Thiếu ảnh", path);
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            SpriteMeshType mesh = fullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            Texture2D normal = normalMapPath != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(normalMapPath) : null;
            bool same = ti.textureType == TextureImporterType.Sprite && ti.spriteImportMode == SpriteImportMode.Single &&
                        Mathf.Approximately(settings.spritePixelsPerUnit, ppu) && settings.spriteMeshType == mesh &&
                        settings.spriteAlignment == (int)SpriteAlignment.Custom && (settings.spritePivot - pivot).sqrMagnitude < 1e-10f &&
                        settings.spriteGenerateFallbackPhysicsShape == physicsShape && !settings.mipmapEnabled &&
                        ti.maxTextureSize == 2048 &&
                        (ti.secondarySpriteTextures?.Length ?? 0) == (normal != null ? 1 : 0) &&
                        (normal == null || ti.secondarySpriteTextures[0].texture == normal);
            if (!same)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.ReadTextureSettings(settings);
                settings.spritePixelsPerUnit = ppu;
                settings.spriteMeshType = mesh;
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot;
                settings.spriteGenerateFallbackPhysicsShape = physicsShape;
                settings.mipmapEnabled = false;
                settings.filterMode = FilterMode.Bilinear;
                settings.wrapMode = TextureWrapMode.Clamp;
                settings.alphaIsTransparency = true;
                ti.SetTextureSettings(settings);
                ti.maxTextureSize = 2048;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.secondarySpriteTextures = normal == null
                    ? new SecondarySpriteTexture[0]
                    : new[] { new SecondarySpriteTexture { name = "_NormalMap", texture = normal } };
                ti.SaveAndReimport();
            }
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
                throw new InvalidOperationException("Không tải được sprite " + path);
            return sprite;
        }

        /// <summary>The "footprint" of the JSON: polygons of [x, y] points (JsonUtility cannot read nested arrays).</summary>
        private static List<Vector2[]> ParseFootprint(string json)
        {
            var result = new List<Vector2[]>();
            int at = json.IndexOf("\"footprint\"", StringComparison.Ordinal);
            if (at < 0)
                return result;
            at = json.IndexOf('[', at);
            int depth = 0;
            var polygon = new List<Vector2>();
            var number = new StringBuilder();
            var point = new List<float>();
            for (int i = at; i < json.Length; i++)
            {
                char c = json[i];
                if (c == '[')
                {
                    depth++;
                    if (depth == 2)
                        polygon.Clear();
                    if (depth == 3)
                        point.Clear();
                }
                else if (c == ']' || c == ',')
                {
                    if (number.Length > 0)
                    {
                        point.Add(float.Parse(number.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture));
                        number.Clear();
                    }
                    if (c == ']')
                    {
                        if (depth == 3 && point.Count >= 2)
                            polygon.Add(new Vector2(point[0], point[1]));
                        if (depth == 2 && polygon.Count >= 3)
                            result.Add(polygon.ToArray());
                        depth--;
                        if (depth == 0)
                            break;
                    }
                }
                else if (char.IsDigit(c) || c == '-' || c == '.' || c == 'e' || c == 'E' || c == '+')
                {
                    number.Append(c);
                }
            }
            return result;
        }

        // ------------------------------------------------------------------ scene helpers

        private static void Backup()
        {
            Directory.CreateDirectory(BackupDir);
            string file = Path.Combine(BackupDir, "ThanhHuyenTong_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity");
            File.Copy(MapScenePath, file, true);
        }

        private static GameObject Root(Scene scene, string name)
        {
            GameObject go = scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);
            if (go == null)
                throw new InvalidOperationException("Không thấy '" + name + "' trong " + scene.path);
            return go;
        }

        private static Transform FreshRoot(Scene scene, string name)
        {
            foreach (GameObject old in scene.GetRootGameObjects().Where(g => g.name == name).ToList())
                Object.DestroyImmediate(old);
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            return go.transform;
        }
    }
}
