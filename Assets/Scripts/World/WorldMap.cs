using System;
using System.Collections.Generic;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.Player;
using PhamNhanVanDao.UI;
using UnityEngine;
using UnityEngine.UI;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Bản đồ thế giới mở, dùng chung giao diện bản đồ của tông môn (<see cref="SectMapDisplay"/>: phím M, bản đồ góc):
    /// tranh pixel nhìn từ trên xuống của cả thế giới (Tools/Blender/ban_do_pixel.py), sương mờ phủ chỗ chưa đi qua, tên vùng,
    /// địa danh và truyền tống trận. Đi tới đâu sương tan tới đó (bán kính <see cref="RevealRadius"/> mét quanh nhân
    /// vật); phần tông môn luôn sáng. Chỗ đã đi qua lưu ở <see cref="PlayerState.worldSeen"/>.
    /// Truyền tống trận: trận đã kích hoạt (<see cref="PlayerState.worldArrays"/>, đứng lên trận một lần) được đánh số,
    /// bấm vào thì dịch chuyển tới (<see cref="CongChuyenCanh.Jump"/>); trận ở chỗ đã đi qua mà chưa kích hoạt hiện mờ;
    /// trận còn trong sương thì ẩn. Địa danh cũng chỉ hiện khi chỗ đó đã đi qua.
    /// Menu Dựng thế giới mở đặt component này cạnh <see cref="SectMapDisplay"/> và điền dữ liệu từ TheGioi.json.
    /// </summary>
    public sealed class WorldMap : MonoBehaviour
    {
        /// <summary>Một truyền tống trận của thế giới (TheGioi.json, mục teleports).</summary>
        [Serializable]
        public struct ArrayEntry
        {
            public string id;
            public string name;
            public Vector2 position;
        }

        /// <summary>Chữ trên bản đồ: kind 0 tên vùng (luôn hiện), 1 và 2 địa danh (hiện khi đã đi qua).</summary>
        [Serializable]
        public struct Label
        {
            public string text;
            public Vector2 position;
            public int kind;
        }

        // ô sương khoảng 4 m: đủ mịn để mép sương bám theo đường đã đi, chuỗi lưu chỉ vài KB
        private const float CellTarget = 4f;
        // điểm vẽ của sương trên mỗi cạnh ô: một điểm sương bằng hai điểm vẽ của ảnh bản đồ
        private const int Dots = 5;
        private const float RevealRadius = 17f;
        private const float RevealEvery = 0.2f;
        private const float SaveEvery = 30f;
        private static readonly Color32 Mist = new Color32(30, 35, 44, 236);
        private static readonly Color32 MistEdge = new Color32(62, 74, 88, 150);
        private static readonly Color32 Clear32 = new Color32(30, 35, 44, 0);
        private static readonly Color RegionColor = new Color(0.98f, 0.86f, 0.58f, 1f);
        private static readonly Color PlaceColor = new Color(0.953f, 0.902f, 0.773f, 1f);

        [SerializeField] private PlayerController player;
        [Tooltip("Vùng ảnh bản đồ phủ (mặt bằng, mét). Bằng mapBounds của SectMapDisplay.")]
        [SerializeField] private Rect bounds;
        [Tooltip("Phần tông môn trên ảnh: luôn sáng.")]
        [SerializeField] private Rect sectArea;
        [SerializeField] private ArrayEntry[] arrays = Array.Empty<ArrayEntry>();
        [SerializeField] private Label[] labels = Array.Empty<Label>();

        private SectMapDisplay display;
        private int nx, ny;
        private Vector2 cell;
        private bool[] seen;
        private float[] ragged;
        private Color32[] cloud, pixels;
        private Texture2D fog;
        private bool fogChanged, unsaved;
        private float nextReveal, nextSave;
        private readonly List<KeyValuePair<Text, Vector2>> places = new List<KeyValuePair<Text, Vector2>>();

        /// <summary>Bản đồ của thế giới đang chạy, hoặc null ngoài thế giới mở.</summary>
        public static WorldMap Active { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear() => Active = null;

        public void Configure(PlayerController hero, Rect area, Rect sect, ArrayEntry[] worldArrays, Label[] names)
        {
            player = hero;
            bounds = area;
            sectArea = sect;
            arrays = worldArrays ?? Array.Empty<ArrayEntry>();
            labels = names ?? Array.Empty<Label>();
        }

        // ------------------------------------------------------------------ truyền tống trận đã kích hoạt

        /// <summary>Trận ngoài thế giới có mã <paramref name="id"/> đã kích hoạt.</summary>
        internal static bool IsActive(string id) => SaveGame.Player.worldArrays.Contains(id);

        /// <summary>Kích hoạt một trận (người chơi vừa đứng lên): ghi tệp lưu, báo trên màn hình.</summary>
        internal static void Activate(string id, string name)
        {
            List<string> list = SaveGame.Player.worldArrays;
            if (string.IsNullOrEmpty(id) || list.Contains(id))
                return;
            list.Add(id);
            if (Active != null)
                Active.Flush();
            SaveGame.Save();
            GameHud.Notice("Kích hoạt truyền tống trận · " + name + "\nMở bản đồ (M) để dịch chuyển tới đây");
        }

        /// <summary>Các trận để vẽ lên bản đồ lớn: trận đã kích hoạt, và trận đã thấy (chỗ đã đi qua) mà chưa kích hoạt.</summary>
        internal void CollectArrays(List<SectMapDisplay.Spot> into)
        {
            foreach (ArrayEntry a in arrays)
            {
                bool ready = IsActive(a.id);
                if (!ready && !Seen(a.position))
                    continue;
                into.Add(new SectMapDisplay.Spot { Name = a.name, At = a.position, Ready = ready, Id = a.id });
            }
        }

        // ------------------------------------------------------------------ sương mờ

        private void Awake()
        {
            Active = this;
            display = GetComponent<SectMapDisplay>();
            if (player == null)
                player = FindAnyObjectByType<PlayerController>();
            nx = Mathf.Max(1, Mathf.RoundToInt(bounds.width / CellTarget));
            ny = Mathf.Max(1, Mathf.RoundToInt(bounds.height / CellTarget));
            cell = new Vector2(bounds.width / nx, bounds.height / ny);
            seen = new bool[nx * ny];
            Load(SaveGame.Player.worldSeen);
            RevealRect(sectArea);
            DrawCloud();
            pixels = new Color32[nx * Dots * ny * Dots];
            Paint(0, 0, nx - 1, ny - 1);
            fog = new Texture2D(nx * Dots, ny * Dots, TextureFormat.RGBA32, false)
            {
                name = "Sương mờ bản đồ", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
            };
            fog.SetPixels32(pixels);
            fog.Apply(false);
        }

        private void Start()
        {
            if (display == null)
                return;
            Font font = display.LabelFont;
            RawImage full = display.FullPicture;
            if (full != null)
            {
                Overlay(full, "Sương mờ");
                AddLabel(full, "Thanh Huyền Tông", sectArea.center, 0, font);
                foreach (Label label in labels)
                {
                    Text text = AddLabel(full, label.text, label.position, label.kind, font);
                    if (label.kind > 0)
                        places.Add(new KeyValuePair<Text, Vector2>(text, label.position));
                }
            }
            RawImage corner = display.MinimapPicture;
            if (corner != null)
                display.AddMinimapLayer(Overlay(corner, "Sương mờ"));
            Refresh();
        }

        private void OnDestroy()
        {
            if (Active == this)
                Active = null;
            if (unsaved)
            {
                Flush();
                SaveGame.Save();
            }
            if (fog != null)
                Destroy(fog);
        }

        private void OnApplicationQuit()
        {
            if (!unsaved)
                return;
            Flush();
            SaveGame.Save();
        }

        private void Update()
        {
            if (player == null || Time.unscaledTime < nextReveal)
                return;
            // đang nạp vùng chỗ tới (hoặc vừa bấm Play ở scene thế giới, sắp chuyển về tông môn): chưa tính là đi qua
            if (WorldStreamer.Active != null && !WorldStreamer.Active.Ready)
                return;
            nextReveal = Time.unscaledTime + RevealEvery;
            Reveal(player.transform.position);
            if (fogChanged)
            {
                fog.SetPixels32(pixels);
                fog.Apply(false);
                fogChanged = false;
            }
            if (unsaved && Time.unscaledTime >= nextSave)
            {
                Flush();
                SaveGame.Save();
            }
        }

        /// <summary>Chỗ <paramref name="at"/> đã đi qua (không còn sương).</summary>
        internal bool Seen(Vector2 at)
        {
            int i = Mathf.FloorToInt((at.x - bounds.xMin) / cell.x), j = Mathf.FloorToInt((at.y - bounds.yMin) / cell.y);
            return i >= 0 && j >= 0 && i < nx && j < ny && seen[j * nx + i];
        }

        /// <summary>Hiện địa danh ở chỗ đã đi qua (gọi khi mở bản đồ lớn).</summary>
        internal void Refresh()
        {
            FitPixels();
            foreach (KeyValuePair<Text, Vector2> place in places)
            {
                bool show = Seen(place.Value);
                if (place.Key.gameObject.activeSelf != show)
                    place.Key.gameObject.SetActive(show);
            }
        }

        private void Reveal(Vector2 at)
        {
            int i0 = Mathf.Max(0, Mathf.FloorToInt((at.x - RevealRadius - bounds.xMin) / cell.x));
            int i1 = Mathf.Min(nx - 1, Mathf.FloorToInt((at.x + RevealRadius - bounds.xMin) / cell.x));
            int j0 = Mathf.Max(0, Mathf.FloorToInt((at.y - RevealRadius - bounds.yMin) / cell.y));
            int j1 = Mathf.Min(ny - 1, Mathf.FloorToInt((at.y + RevealRadius - bounds.yMin) / cell.y));
            float r2 = RevealRadius * RevealRadius;
            for (int j = j0; j <= j1; j++)
            for (int i = i0; i <= i1; i++)
            {
                int k = j * nx + i;
                if (seen[k])
                    continue;
                var center = new Vector2(bounds.xMin + (i + 0.5f) * cell.x, bounds.yMin + (j + 0.5f) * cell.y);
                if ((center - at).sqrMagnitude > r2)
                    continue;
                seen[k] = true;
                fogChanged = true;
                if (!unsaved)
                {
                    unsaved = true;
                    nextSave = Time.unscaledTime + SaveEvery;
                }
            }
            if (fogChanged)
                Paint(i0 - 1, j0 - 1, i1 + 1, j1 + 1);
        }

        private void RevealRect(Rect area)
        {
            for (int j = 0; j < ny; j++)
            for (int i = 0; i < nx; i++)
                if (area.Contains(new Vector2(bounds.xMin + (i + 0.5f) * cell.x, bounds.yMin + (j + 0.5f) * cell.y)))
                    seen[j * nx + i] = true;
        }

        /// <summary>
        /// Vẽ lại sương của các ô từ (i0, j0) tới (i1, j1): mỗi điểm vẽ hoặc còn sương, hoặc là mép mỏng, hoặc trong hẳn
        /// (không mờ dần), mép lồi lõm như mây chứ không theo ô.
        /// </summary>
        private void Paint(int i0, int j0, int i1, int j1)
        {
            int wide = nx * Dots;
            int x0 = Mathf.Max(0, i0) * Dots, x1 = (Mathf.Min(nx - 1, i1) + 1) * Dots;
            int y0 = Mathf.Max(0, j0) * Dots, y1 = (Mathf.Min(ny - 1, j1) + 1) * Dots;
            for (int y = y0; y < y1; y++)
            {
                float v = (y + 0.5f) / Dots - 0.5f;
                int j = Mathf.FloorToInt(v);
                float fv = v - j;
                int below = Mathf.Max(j, 0) * nx, above = Mathf.Min(j + 1, ny - 1) * nx;
                for (int x = x0; x < x1; x++)
                {
                    float u = (x + 0.5f) / Dots - 0.5f;
                    int i = Mathf.FloorToInt(u);
                    float fu = u - i;
                    int left = Mathf.Max(i, 0), right = Mathf.Min(i + 1, nx - 1);
                    float open = ((seen[below + left] ? 1f - fu : 0f) + (seen[below + right] ? fu : 0f)) * (1f - fv) +
                                 ((seen[above + left] ? 1f - fu : 0f) + (seen[above + right] ? fu : 0f)) * fv;
                    int k = y * wide + x;
                    float edge = open + ragged[k];
                    pixels[k] = edge < 0.42f ? cloud[k] : edge < 0.6f ? MistEdge : Clear32;
                }
            }
        }

        /// <summary>Vân mây của sương (bốn nấc màu) và độ lồi lõm của mép, tính một lần.</summary>
        private void DrawCloud()
        {
            int wide = nx * Dots, high = ny * Dots;
            cloud = new Color32[wide * high];
            ragged = new float[wide * high];
            for (int y = 0; y < high; y++)
            for (int x = 0; x < wide; x++)
            {
                float fine = Noise(x / 7f, y / 7f, 1) * 0.65f + Noise(x / 3f, y / 3f, 2) * 0.35f;
                float puff = fine + (Noise(x / 22f, y / 22f, 3) - 0.5f) * 0.8f;
                int step = puff > 0.72f ? 15 : puff > 0.5f ? 7 : puff > 0.3f ? 0 : -6;
                int k = y * wide + x;
                ragged[k] = (fine - 0.5f) * 0.55f;
                cloud[k] = new Color32((byte)(Mist.r + step), (byte)(Mist.g + step), (byte)(Mist.b + step), Mist.a);
            }
        }

        /// <summary>Nhiễu mịn 0..1 (nội suy giữa các nút lưới).</summary>
        private static float Noise(float x, float y, int seed)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
            float u = x - i, v = y - j;
            u = u * u * (3f - 2f * u);
            v = v * v * (3f - 2f * v);
            return Mathf.Lerp(Mathf.Lerp(Hash(i, j, seed), Hash(i + 1, j, seed), u),
                Mathf.Lerp(Hash(i, j + 1, seed), Hash(i + 1, j + 1, seed), u), v);
        }

        private static float Hash(int i, int j, int seed)
        {
            unchecked
            {
                uint h = (uint)i * 374761393u + (uint)j * 668265263u + (uint)seed * 974634777u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffffu) / 65535f;
            }
        }

        /// <summary>
        /// Ảnh bản đồ và sương giữ điểm vẽ vuông vắn khi hiện từ cỡ thật trở lên. Cửa sổ nhỏ hơn 1080p thì ảnh bị thu
        /// lại: lấy mẫu từng điểm sẽ mất nét mảnh, nên lúc đó trộn điểm lân cận.
        /// </summary>
        private void FitPixels()
        {
            RawImage full = display != null ? display.FullPicture : null;
            var canvas = GetComponentInParent<Canvas>();
            if (full == null || full.texture == null || canvas == null)
                return;
            float scale = full.rectTransform.rect.width * canvas.scaleFactor / full.texture.width;
            full.texture.filterMode = scale < 0.98f ? FilterMode.Bilinear : FilterMode.Point;
        }

        /// <summary>Ghi chỗ đã đi qua vào <see cref="PlayerState.worldSeen"/> (chưa ghi tệp).</summary>
        private void Flush()
        {
            var bytes = new byte[(seen.Length + 7) / 8];
            for (int k = 0; k < seen.Length; k++)
                if (seen[k])
                    bytes[k >> 3] |= (byte)(1 << (k & 7));
            SaveGame.Player.worldSeen = Convert.ToBase64String(bytes);
            unsaved = false;
        }

        private void Load(string saved)
        {
            if (string.IsNullOrEmpty(saved))
                return;
            byte[] bytes;
            try
            {
                bytes = Convert.FromBase64String(saved);
            }
            catch (FormatException)
            {
                return;
            }
            // lưới đổi cỡ (đổi khung bản đồ): bỏ chuỗi cũ, đi lại từ đầu
            if (bytes.Length != (seen.Length + 7) / 8)
                return;
            for (int k = 0; k < seen.Length; k++)
                seen[k] = (bytes[k >> 3] & (1 << (k & 7))) != 0;
        }

        // ------------------------------------------------------------------ hình trên bản đồ

        /// <summary>Lớp sương phủ kín một ảnh bản đồ, nằm dưới mọi dấu và chữ trên ảnh đó.</summary>
        private RawImage Overlay(RawImage picture, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(picture.transform, false);
            rect.SetAsFirstSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = fog;
            image.raycastTarget = false;
            return image;
        }

        private Text AddLabel(RawImage picture, string caption, Vector2 at, int kind, Font font)
        {
            var rect = new GameObject(caption, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(picture.transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(Mathf.InverseLerp(bounds.xMin, bounds.xMax, at.x),
                Mathf.InverseLerp(bounds.yMin, bounds.yMax, at.y));
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(kind == 0 ? 220f : 170f, kind == 0 ? 24f : 18f);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.text = kind == 0 ? caption.ToUpperInvariant() : caption;
            text.fontSize = kind == 0 ? 16 : kind == 1 ? 13 : 11;
            text.fontStyle = kind == 0 ? FontStyle.Bold : FontStyle.Normal;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = kind == 0 ? RegionColor : PlaceColor;
            text.raycastTarget = false;
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(20, 18, 14, 235);
            outline.effectDistance = new Vector2(1f, -1f);
            return text;
        }
    }
}
