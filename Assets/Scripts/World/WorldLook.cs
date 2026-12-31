using System.Collections.Generic;
using UnityEngine;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Phần dùng chung của mọi nền render sẵn đang nạp (<see cref="TongMonBackdrop"/>: tông môn, hoặc các vùng của thế
    /// giới nạp cùng lúc): danh sách nền đang có, chỗ nhân vật trên màn hình, và bảng mờ vật che <c>_TongMonFade</c>
    /// (một bảng cho cả thế giới, vì số hiệu vật che của mỗi vùng nằm trong dải riêng: mã số vùng × 4096 + số thứ tự).
    /// Mỗi khung hình, nền nào chạy LateUpdate trước thì làm phần chung một lần: đặt biến shader toàn cục, hỏi mọi nền
    /// xem vật nào đang che nhân vật, rồi cho các vật đó mờ dần.
    /// </summary>
    internal static class WorldLook
    {
        private const int FadeTableSize = 256;

        private static readonly List<TongMonBackdrop> loaded = new List<TongMonBackdrop>();
        private static readonly byte[] fadeBytes = new byte[FadeTableSize * FadeTableSize];
        private static readonly float[] fades = new float[FadeTableSize * FadeTableSize];
        private static readonly List<int> fading = new List<int>();
        private static readonly HashSet<int> fadingSet = new HashSet<int>();
        private static readonly HashSet<int> covering = new HashSet<int>();
        private static readonly Dictionary<int, int> counts = new Dictionary<int, int>();
        private static readonly int FadeId = Shader.PropertyToID("_TongMonFade");
        private static Texture2D fadeTable;
        private static int frame = -1;

        /// <summary>Các nền đang nạp, theo thứ tự nạp.</summary>
        internal static IReadOnlyList<TongMonBackdrop> Loaded => loaded;

        // Pixel sprites and the terrain shader must follow the same occlusion state.
        internal static float FadeFor(int id) => fades[id];

        /// <summary>Bàn chân nhân vật trên màn hình (u, v, độ sâu của hình).</summary>
        internal static Vector3 HeroFeet { get; private set; }

        /// <summary>Khung hình nhân vật trên màn hình (u, v).</summary>
        internal static Rect HeroImage { get; private set; }

        /// <summary>Độ cao bàn chân (mét), cả khi đang nhảy, bay.</summary>
        internal static float HeroGround { get; private set; }

        private static int heroFrame = -10;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            // project tắt nạp lại domain khi Play: xoá trạng thái của lần Play trước
            loaded.Clear();
            fading.Clear();
            fadingSet.Clear();
            covering.Clear();
            counts.Clear();
            System.Array.Clear(fadeBytes, 0, fadeBytes.Length);
            System.Array.Clear(fades, 0, fades.Length);
            fadeTable = null;
            frame = -1;
            snap = false;
            heroFrame = -10;
        }

        internal static void Add(TongMonBackdrop backdrop)
        {
            if (!loaded.Contains(backdrop))
                loaded.Add(backdrop);
            if (fadeTable != null)
                return;
            fadeTable = new Texture2D(FadeTableSize, FadeTableSize, TextureFormat.R8, false, true)
            {
                name = "Độ mờ vật che", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            fadeTable.SetPixelData(fadeBytes, 0);
            fadeTable.Apply(false);
            Shader.SetGlobalTexture(FadeId, fadeTable);
        }

        /// <summary>Bỏ một nền ra khỏi danh sách. Hết nền thì xoá bảng mờ và trả về true.</summary>
        internal static bool Remove(TongMonBackdrop backdrop)
        {
            loaded.Remove(backdrop);
            if (loaded.Count > 0)
                return false;
            if (fadeTable != null)
                Object.Destroy(fadeTable);
            fadeTable = null;
            fading.Clear();
            fadingSet.Clear();
            System.Array.Clear(fadeBytes, 0, fadeBytes.Length);
            System.Array.Clear(fades, 0, fades.Length);
            return true;
        }

        /// <summary>Nền đầu tiên gọi trong khung hình này được true: nó làm phần việc chung.</summary>
        internal static bool FirstThisFrame()
        {
            if (frame == Time.frameCount)
                return false;
            frame = Time.frameCount;
            return true;
        }

        /// <summary>Có nền nào đang nạp có bản đồ che không (không có thì shader bỏ qua bảng mờ).</summary>
        internal static bool AnyCover
        {
            get
            {
                foreach (TongMonBackdrop b in loaded)
                    if (b.HasCover)
                        return true;
                return false;
            }
        }

        internal static void TrackHero(Vector3 feet, Rect image, float ground)
        {
            HeroFeet = feet;
            HeroImage = image;
            HeroGround = ground;
            heroFrame = Time.frameCount;
        }

        internal static void ForgetHero() => heroFrame = -10;

        private static bool snap;

        /// <summary>
        /// Nhân vật vừa dịch chuyển (cổng, truyền tống trận): lần tính kế tiếp đặt ngay độ mờ của vật che theo chỗ mới,
        /// không mờ dần, để lúc màn đen bỏ đi thì cảnh đã đúng.
        /// </summary>
        internal static void SnapFades() => snap = true;

        /// <summary>Hỏi mọi nền xem vật nào đang che nhân vật, rồi cho vật che mờ dần, vật thôi che rõ dần.</summary>
        internal static void UpdateFades(float fadeSeconds, int minCoveredPoints)
        {
            covering.Clear();
            if (Time.frameCount - heroFrame <= 1)
            {
                counts.Clear();
                foreach (TongMonBackdrop b in loaded)
                    b.CountCovering(counts);
                foreach (KeyValuePair<int, int> pair in counts)
                    if (pair.Value >= minCoveredPoints)
                        covering.Add(pair.Key);
            }
            foreach (int id in covering)
                if (fadingSet.Add(id))
                    fading.Add(id);
            bool fresh = Time.frameCount - heroFrame <= 1;
            if (fading.Count == 0)
            {
                if (fresh)
                    snap = false;
                return;
            }

            float step = snap && fresh ? 1f : Time.deltaTime / fadeSeconds;
            if (fresh)
                snap = false;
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
    }

    /// <summary>Các ô lưới ngự kiếm dưới một khung chân (<see cref="WorldGround.FlightAt"/>), độ cao tuyệt đối tính bằng mét.</summary>
    internal struct FlightCells
    {
        /// <summary>Mặt đất, mặt nước cao nhất.</summary>
        public float Surface;
        /// <summary>Đỉnh vật cản cao nhất; −∞ khi không có vật nào, +∞ khi không được bay vào.</summary>
        public float Top;
        /// <summary>Mọi ô đều là chỗ chân tới được, trên đầu trống: đáp xuống được.</summary>
        public bool Land;
    }

    /// <summary>
    /// Mặt đất của thế giới: hỏi đúng nền đang nạp chứa điểm mặt bằng đó (lõi của vùng). Điểm nằm ngoài mọi vùng đang
    /// nạp thì hỏi vùng gần nhất. Chưa nạp vùng nào thì độ cao 0, nắng đầy.
    /// </summary>
    public static class WorldGround
    {
        /// <summary>Nền chứa điểm mặt bằng, hoặc nền gần nhất; null khi chưa nạp nền nào.</summary>
        public static TongMonBackdrop At(Vector2 plan)
        {
            TongMonBackdrop best = null;
            float bestDistance = float.MaxValue;
            IReadOnlyList<TongMonBackdrop> all = WorldLook.Loaded;
            for (int i = 0; i < all.Count; i++)
            {
                TongMonBackdrop b = all[i];
                float d = b.DistanceTo(plan);
                if (d <= 0f)
                    return b;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = b;
                }
            }
            return best;
        }

        /// <summary>Độ cao mặt đất đi được (mét) tại một điểm mặt bằng.</summary>
        public static float HeightAt(Vector2 plan)
        {
            TongMonBackdrop b = At(plan);
            return b != null ? b.HeightAt(plan) : 0f;
        }

        /// <summary>Loại ô dưới khung chân (cờ Bank, Blocked của <see cref="TongMonBackdrop"/>); chưa nạp nền thì coi là chặn.</summary>
        internal static int BanksAt(Vector2 plan, Vector2 half)
        {
            TongMonBackdrop b = At(plan);
            return b != null ? b.BanksAt(plan, half) : TongMonBackdrop.Blocked;
        }

        /// <summary>Các vùng đang nạp đều có lưới ngự kiếm. Chưa có (chưa dựng lại thế giới) thì bay vẫn bị vật thấp cản.</summary>
        internal static bool HasFlight
        {
            get
            {
                foreach (TongMonBackdrop b in WorldLook.Loaded)
                    if (!b.HasFlight)
                        return false;
                return WorldLook.Loaded.Count > 0;
            }
        }

        /// <summary>Lưới ngự kiếm dưới khung chân này; false khi ở ngoài mọi vùng đang nạp (coi như không bay vào được).</summary>
        internal static bool FlightAt(Vector2 plan, Vector2 half, out FlightCells cells)
        {
            IReadOnlyList<TongMonBackdrop> all = WorldLook.Loaded;
            for (int i = 0; i < all.Count; i++)
                if (all[i].FlightAt(plan, half, out cells))
                    return true;
            cells = default;
            return false;
        }

        /// <summary>Khung chân này có chỗ nằm dưới mái: hiên nhà, đình, vòm cổng, cửa động, nấm khổng lồ.</summary>
        internal static bool RoofedAt(Vector2 plan, Vector2 half)
        {
            foreach (TongMonBackdrop b in WorldLook.Loaded)
                if (b.RoofedAt(plan, half))
                    return true;
            return false;
        }

        /// <summary>
        /// Phần của bước <paramref name="step"/> không đưa khung chân này vào dưới mái: vướng thì trượt dọc theo mép mái.
        /// Cho người đang cất cánh, hạ cánh sát hiên nhà, thân còn ở ngang mái.
        /// </summary>
        internal static Vector2 KeepOut(Vector2 from, Vector2 step, Vector2 half)
        {
            if (!RoofedAt(from + step, half) || RoofedAt(from, half))
                return step;
            var east = new Vector2(step.x, 0f);
            var north = new Vector2(0f, step.y);
            return !RoofedAt(from + east, half) ? east : !RoofedAt(from + north, half) ? north : Vector2.zero;
        }

        /// <summary>Độ cao mặt đất, hay mặt nước nếu chỗ đó ngập (mét).</summary>
        internal static float SurfaceAt(Vector2 plan)
        {
            TongMonBackdrop b = At(plan);
            return b != null ? b.SurfaceAt(plan) : 0f;
        }

        /// <summary>Độ rọi nắng 0..1 ở một điểm mặt bằng.</summary>
        public static float SunAt(Vector2 plan)
        {
            TongMonBackdrop b = At(plan);
            return b != null ? b.SunAt(plan) : 1f;
        }

        /// <summary>
        /// Độ sâu gần camera nhất mà mọi nền đang nạp còn vẽ (vật vẽ ở độ sâu này đứng trước mọi thứ trong ảnh nền,
        /// như người đang ngự kiếm bay cao, chiêu thức). Chưa nạp nền nào thì lấy theo thế giới (−256).
        /// </summary>
        public static float ForegroundDepth
        {
            get
            {
                float depth = 0f;
                foreach (TongMonBackdrop b in WorldLook.Loaded)
                    depth = Mathf.Min(depth, b.ForegroundDepth);
                return depth < 0f ? depth : -256f;
            }
        }

        /// <summary>Vùng màn hình mọi nền đang nạp cùng phủ (camera không đi ra ngoài).</summary>
        public static bool TryBounds(out Rect bounds)
        {
            bounds = default;
            bool any = false;
            foreach (TongMonBackdrop b in WorldLook.Loaded)
            {
                Rect r = b.Bounds;
                bounds = any ? Rect.MinMaxRect(Mathf.Min(bounds.xMin, r.xMin), Mathf.Min(bounds.yMin, r.yMin),
                    Mathf.Max(bounds.xMax, r.xMax), Mathf.Max(bounds.yMax, r.yMax)) : r;
                any = true;
            }
            return any;
        }
    }
}
