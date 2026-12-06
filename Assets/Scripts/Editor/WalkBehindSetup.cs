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
using Object = UnityEngine.Object;

namespace PhamNhanVanDao.EditorTools
{
    /// <summary>
    /// Walk-behind setup for the sect map (ThanhHuyenTong):
    /// - buildings, trees, lanterns... block the player only at their base (foundation, pillar feet, trunk);
    ///   the rest of the picture can be walked behind;
    /// - they share one sorting order with the player and are depth-sorted on Y (Renderer2D custom axis),
    ///   so walking up behind a house puts the player behind it;
    /// - an <see cref="OccluderFade"/> on each one fades it while it covers the player.
    /// Used by <see cref="SectArtSwap"/> (depth sorting, player setup) and by its undo, which puts this setup back
    /// on the hand-painted pictures. Re-runnable: it rewrites the colliders and settings each time.
    /// </summary>
    public static class WalkBehindSetup
    {
        /// <summary>Sorting order shared by the player and everything standing on the map.</summary>
        public const int DepthOrder = 7;

        private const string MapScenePath = "Assets/Scenes/ThanhHuyenTong.unity";
        private const string SceneryRoot = "Sect buildings and scenery";
        private const string CollisionRoot = "Map collision";
        private const float BandWorld = 0.2f;   // height of one step of the collider outline, world units
        private const byte AlphaMin = 128;

        // flat ground decoration: no collider, drawn under the player as before
        internal static readonly HashSet<string> Walkable = new HashSet<string>
        {
            "Meadow flowers", "Garden blossoms", "Flower bed", "Lotus pad", "Wooden river bridge", "Scattered landscape detail",
        };

        // boxes of the old "Map collision" layer that always stay: walls, map edges and water
        private static readonly string[] KeptBoxes = { "wall", "boundary", "river", "pond", "pool", "Alchemy room" };

        private enum Shape
        {
            Band,   // everything opaque in the bottom rows
            Trunk,  // only the middle columns (tree trunks, not the grass around them)
            Gate,   // the two piers, leaving the opening between them free
        }

        private readonly struct Footprint
        {
            public readonly float Height;  // fraction of the sprite height, from its bottom
            public readonly Shape Shape;
            public readonly float Width;   // Trunk: fraction of the sprite width around the centre

            public Footprint(float height, Shape shape = Shape.Band, float width = 1f)
            {
                Height = height;
                Shape = shape;
                Width = width;
            }
        }

        // The part of each picture that stands on the ground, keyed by sprite name.
        private static readonly Dictionary<string, Footprint> Footprints = new Dictionary<string, Footprint>
        {
            // buildings: stone platform, steps and pillar feet
            ["NhaMonDe"] = new Footprint(0.15f),
            ["TangKinhCac"] = new Footprint(0.12f),
            ["VoDuong"] = new Footprint(0.11f),
            ["ChinhDien_Concept"] = new Footprint(0.12f),
            ["Vạn Khí Các"] = new Footprint(0.15f),
            ["CuuTangThap"] = new Footprint(0.09f),
            ["CuuTangThap3D_Color"] = new Footprint(0.26f),   // the octagonal platform of the Blender tower
            ["Cổng Tông Môn"] = new Footprint(0.15f, Shape.Gate),
            ["Tea stall"] = new Footprint(0.35f),
            ["Lò luyện đan"] = new Footprint(0.25f),
            ["Kệ dược liệu"] = new Footprint(0.12f),
            // trees: the trunk only
            ["Ochre tree"] = new Footprint(0.12f, Shape.Trunk, 0.22f),
            ["Painted pine"] = new Footprint(0.12f, Shape.Trunk, 0.22f),
            // props
            ["Stone lantern"] = new Footprint(0.3f),
            ["Flowering shrub"] = new Footprint(0.25f),
            ["Jade fountain"] = new Footprint(0.55f),
            ["Jade pots"] = new Footprint(0.3f),
            ["Jade karst peaks"] = new Footprint(0.3f),
            ["Mossy boulder"] = new Footprint(0.45f),
            ["Low stone shelf"] = new Footprint(0.5f),
            ["Guardian"] = new Footprint(0.3f),
            ["Lantern"] = new Footprint(0.35f),
            ["Post"] = new Footprint(0.35f),
            ["Fountain"] = new Footprint(0.4f),
        };

        private static readonly Footprint DefaultFootprint = new Footprint(0.25f);

        private sealed class Pixels
        {
            public int Width;
            public byte[] Alpha;
        }

        private static readonly Dictionary<string, Pixels> PixelCache = new Dictionary<string, Pixels>();

        public static string ApplyToMapScene()
        {
            PixelCache.Clear();
            UseDepthSorting();
            Scene scene = EditorSceneManager.OpenScene(MapScenePath, OpenSceneMode.Single);

            var standing = new List<(Bounds bounds, float footprintTop)>();
            foreach (Transform child in Root(scene, SceneryRoot).transform)
            {
                var sr = child.GetComponent<SpriteRenderer>();
                if (!IsStanding(child.gameObject, sr))
                    continue;
                float top = SetupStanding(sr);
                standing.Add((sr.bounds, top));
            }

            // the hand-placed boxes under standing objects would still block the area behind them
            int disabled = 0;
            GameObject collision = scene.GetRootGameObjects().FirstOrDefault(g => g.name == CollisionRoot);
            if (collision != null)
            {
                foreach (BoxCollider2D box in collision.GetComponentsInChildren<BoxCollider2D>(true))
                {
                    if (!box.enabled || KeptBoxes.Any(k => box.name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0))
                        continue;
                    Rect r = WorldRect(box);
                    bool covered = standing.Any(s =>
                        s.bounds.min.x <= r.center.x && r.center.x <= s.bounds.max.x &&
                        s.bounds.min.y - 0.5f <= r.center.y && r.center.y <= s.bounds.max.y &&
                        r.yMax > s.footprintTop + 0.05f);
                    if (!covered)
                        continue;
                    box.enabled = false;
                    EditorUtility.SetDirty(box);
                    disabled++;
                }
            }

            SetupPlayer(Root(scene, "Player"));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{standing.Count} công trình/cây chỉ chặn ở nền, {disabled} hộp va chạm cũ đã tắt";
        }

        /// <summary>Sort sprites of the same order by Y: higher on screen is further away.</summary>
        public static void UseDepthSorting()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Renderer2DData", new[] { "Assets" }))
            {
                var data = AssetDatabase.LoadAssetAtPath<Renderer2DData>(AssetDatabase.GUIDToAssetPath(guid));
                if (data == null)
                    continue;
                var so = new SerializedObject(data);
                so.FindProperty("m_TransparencySortMode").intValue = (int)TransparencySortMode.CustomAxis;
                so.FindProperty("m_TransparencySortAxis").vector3Value = Vector3.up;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(data);
            }
        }

        private static bool IsStanding(GameObject go, SpriteRenderer sr)
        {
            // scenery swapped for its Blender render is set up by SectArtSwap (collider from the model's footprint)
            return sr != null && go.activeInHierarchy && sr.enabled && sr.sprite != null &&
                   sr.drawMode == SpriteDrawMode.Simple && sr.sprite.texture.name != "Block" &&
                   !Walkable.Contains(go.name) && go.GetComponent<SceneryArtSource>() == null;
        }

        /// <summary>
        /// Depth-sort the sprite with the player, give it a collider at its base only and let it fade while it
        /// hides the player. Returns the world y of the top of the base.
        /// </summary>
        public static float SetupStanding(SpriteRenderer sr)
        {
            sr.sortingOrder = DepthOrder;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            float top = SetFootprintCollider(sr);
            var fade = sr.GetComponent<OccluderFade>();
            if (fade == null)
                fade = sr.gameObject.AddComponent<OccluderFade>();
            fade.Configure(new[] { sr }, null);
            EditorUtility.SetDirty(fade);
            EditorUtility.SetDirty(sr);
            return top;
        }

        /// <summary>Replace the sprite's PolygonCollider2D by the outline of its base. Returns the base's top (world y).</summary>
        public static float SetFootprintCollider(SpriteRenderer sr)
        {
            Footprint fp = Footprints.TryGetValue(sr.sprite.name, out Footprint f) ? f : DefaultFootprint;
            List<Vector2[]> paths = FootprintPaths(sr, fp, out float topLocal);
            var poly = sr.GetComponent<PolygonCollider2D>();
            if (poly == null)
                poly = sr.gameObject.AddComponent<PolygonCollider2D>();
            poly.offset = Vector2.zero;
            poly.pathCount = paths.Count;
            for (int i = 0; i < paths.Count; i++)
                poly.SetPath(i, paths[i]);
            EditorUtility.SetDirty(poly);
            return sr.transform.TransformPoint(new Vector3(0f, topLocal, 0f)).y;
        }

        /// <summary>The player: sorted by its feet with the scenery, a small collider at the feet, never hidden.</summary>
        public static void SetupPlayer(GameObject player)
        {
            var animation = player.GetComponentInChildren<PlayerSpriteAnimation>(true);
            if (animation == null)
                throw new InvalidOperationException("Player has no PlayerSpriteAnimation");
            var sr = animation.GetComponent<SpriteRenderer>();
            sr.sortingOrder = DepthOrder;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            EditorUtility.SetDirty(sr);
            if (animation.GetComponent<OcclusionTarget>() == null)
                animation.gameObject.AddComponent<OcclusionTarget>();

            // collide with the feet, so they can reach the foot of a wall or the steps of a house
            var box = player.GetComponent<BoxCollider2D>();
            if (box != null)
            {
                float feet = player.transform.InverseTransformPoint(animation.transform.position).y;
                box.size = new Vector2(0.42f, 0.22f);
                box.offset = new Vector2(0f, feet + 0.11f);
                EditorUtility.SetDirty(box);
            }

            Transform blob = player.transform.Find("Shadow");
            if (blob != null && blob.TryGetComponent(out SpriteRenderer shadow))
            {
                shadow.sortingOrder = DepthOrder - 1;
                EditorUtility.SetDirty(shadow);
            }
        }

        // ------------------------------------------------------------------ footprint outline

        private static List<Vector2[]> FootprintPaths(SpriteRenderer sr, Footprint fp, out float topLocal)
        {
            Sprite sprite = sr.sprite;
            Pixels px = LoadPixels(sprite.texture);
            float k = px.Width / (float)sprite.texture.width;   // source PNG may be larger than the imported texture
            Rect rect = sprite.rect;
            int rx = Mathf.RoundToInt(rect.x * k), ry = Mathf.RoundToInt(rect.y * k);
            int rw = Mathf.RoundToInt(rect.width * k), rh = Mathf.RoundToInt(rect.height * k);
            Vector2 pivot = sprite.pivot * k;                    // pixels from the rect's bottom-left corner
            float ppu = sprite.pixelsPerUnit * k;
            float worldPerPx = Mathf.Abs(sr.transform.lossyScale.y) / ppu;
            int band = Mathf.Max(1, Mathf.RoundToInt(BandWorld / worldPerPx));
            int cut = Mathf.Clamp(Mathf.CeilToInt(rh * fp.Height), 1, rh);

            var ranges = new List<(int from, int to)>();
            switch (fp.Shape)
            {
                case Shape.Trunk:
                    int half = Mathf.Max(1, Mathf.RoundToInt(rw * fp.Width * 0.5f));
                    ranges.Add((rw / 2 - half, rw / 2 + half));
                    break;
                case Shape.Gate:
                    (int c0, int c1) = GateOpening(px, rx, ry, rw, rh);
                    if (c1 > c0)
                    {
                        ranges.Add((0, c0));
                        ranges.Add((c1, rw));
                    }
                    else
                    {
                        ranges.Add((0, rw));
                    }
                    break;
                default:
                    ranges.Add((0, rw));
                    break;
            }

            var paths = new List<Vector2[]>();
            int topPx = 0;
            foreach ((int from, int to) in ranges)
            {
                foreach (List<Vector2Int> path in BandOutline(px, rx, ry, from, to, cut, band))
                {
                    paths.Add(path.Select(p =>
                    {
                        float x = (p.x - pivot.x) / ppu;
                        return new Vector2(sr.flipX ? -x : x, (p.y - pivot.y) / ppu);
                    }).ToArray());
                    topPx = Mathf.Max(topPx, path.Max(p => p.y));
                }
            }
            topLocal = (topPx - pivot.y) / ppu;
            return paths;
        }

        /// <summary>Staircase outline of the opaque pixels in rows [0, cut) and columns [from, to) of a sprite rect.</summary>
        private static List<List<Vector2Int>> BandOutline(Pixels px, int rx, int ry, int from, int to, int cut, int band)
        {
            var paths = new List<List<Vector2Int>>();
            var run = new List<(int y0, int y1, int lo, int hi)>();
            for (int y0 = 0; ; y0 += band)
            {
                bool done = y0 >= cut;
                int lo = int.MaxValue, hi = -1, y1 = Mathf.Min(cut, y0 + band);
                for (int y = y0; !done && y < y1; y++)
                {
                    int row = (ry + y) * px.Width + rx;
                    for (int x = from; x < to; x++)
                    {
                        if (px.Alpha[row + x] < AlphaMin)
                            continue;
                        lo = Mathf.Min(lo, x);
                        break;
                    }
                    for (int x = to - 1; x >= from; x--)
                    {
                        if (px.Alpha[row + x] < AlphaMin)
                            continue;
                        hi = Mathf.Max(hi, x);
                        break;
                    }
                }
                if (!done && hi >= 0)
                {
                    run.Add((y0, y1, lo, hi + 1));
                    continue;
                }
                if (run.Count > 0)
                    paths.Add(Staircase(run));
                run.Clear();
                if (done)
                    break;
            }
            return paths;
        }

        private static List<Vector2Int> Staircase(List<(int y0, int y1, int lo, int hi)> run)
        {
            var ring = new List<Vector2Int>();
            foreach (var b in run)
            {
                ring.Add(new Vector2Int(b.lo, b.y0));
                ring.Add(new Vector2Int(b.lo, b.y1));
            }
            for (int i = run.Count - 1; i >= 0; i--)
            {
                ring.Add(new Vector2Int(run[i].hi, run[i].y1));
                ring.Add(new Vector2Int(run[i].hi, run[i].y0));
            }
            // drop repeated and collinear corners
            var clean = new List<Vector2Int>();
            foreach (Vector2Int p in ring)
            {
                if (clean.Count > 0 && clean[clean.Count - 1] == p)
                    continue;
                if (clean.Count >= 2 && Collinear(clean[clean.Count - 2], clean[clean.Count - 1], p))
                    clean.RemoveAt(clean.Count - 1);
                clean.Add(p);
            }
            while (clean.Count > 3 && Collinear(clean[clean.Count - 2], clean[clean.Count - 1], clean[0]))
                clean.RemoveAt(clean.Count - 1);
            while (clean.Count > 3 && Collinear(clean[clean.Count - 1], clean[0], clean[1]))
                clean.RemoveAt(0);
            return clean;
        }

        private static bool Collinear(Vector2Int a, Vector2Int b, Vector2Int c)
        {
            return (long)(b.x - a.x) * (c.y - a.y) - (long)(b.y - a.y) * (c.x - a.x) == 0;
        }

        /// <summary>Columns of the transparent opening between a gate's piers (rows 15–40 % of its height).</summary>
        private static (int, int) GateOpening(Pixels px, int rx, int ry, int rw, int rh)
        {
            var opaque = new bool[rw];
            for (int y = (int)(rh * 0.15f); y < (int)(rh * 0.4f); y++)
            {
                int row = (ry + y) * px.Width + rx;
                for (int x = 0; x < rw; x++)
                    opaque[x] |= px.Alpha[row + x] >= AlphaMin;
            }
            (int, int) best = (0, 0);
            int start = -1;
            for (int x = 0; x <= rw; x++)
            {
                bool solid = x == rw || opaque[x];
                if (!solid && start < 0)
                {
                    start = x;
                }
                else if (solid && start >= 0)
                {
                    // the transparent margins at the edges of the picture are not the opening
                    if (start > 0 && x < rw && x - start > best.Item2 - best.Item1)
                        best = (start, x);
                    start = -1;
                }
            }
            return best;
        }

        private static Pixels LoadPixels(Texture2D texture)
        {
            string path = AssetDatabase.GetAssetPath(texture);
            if (PixelCache.TryGetValue(path, out Pixels cached))
                return cached;
            var copy = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!copy.LoadImage(File.ReadAllBytes(path)))
                throw new InvalidOperationException("Cannot read " + path);
            Color32[] colors = copy.GetPixels32();
            var pixels = new Pixels { Width = copy.width, Alpha = new byte[colors.Length] };
            for (int i = 0; i < colors.Length; i++)
                pixels.Alpha[i] = colors[i].a;
            Object.DestroyImmediate(copy);
            PixelCache[path] = pixels;
            return pixels;
        }

        private static GameObject Root(Scene scene, string name)
        {
            GameObject root = scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);
            if (root == null)
                throw new InvalidOperationException("Not found in " + scene.path + ": " + name);
            return root;
        }

        private static Rect WorldRect(BoxCollider2D box)
        {
            Transform t = box.transform;
            Vector2 center = t.TransformPoint(box.offset);
            Vector2 size = Vector2.Scale(box.size, new Vector2(Mathf.Abs(t.lossyScale.x), Mathf.Abs(t.lossyScale.y)));
            return new Rect(center - size * 0.5f, size);
        }
    }
}
