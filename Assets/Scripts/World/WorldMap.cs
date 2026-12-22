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
    /// ảnh nhìn từ trên xuống của cả thế giới (Tools/Blender/the_gioi.py map), sương mờ phủ chỗ chưa đi qua, tên vùng,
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
        private const float RevealRadius = 17f;
        private const float RevealEvery = 0.2f;
        private const float SaveEvery = 30f;
        private static readonly Color32 Mist = new Color32(30, 35, 44, 236);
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
        private Color32[] pixels;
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
            pixels = new Color32[nx * ny];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = Paint(i);
            fog = new Texture2D(nx, ny, TextureFormat.RGBA32, false)
            {
                name = "Sương mờ bản đồ", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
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
                pixels[k] = Paint(k);
                fogChanged = true;
                if (!unsaved)
                {
                    unsaved = true;
                    nextSave = Time.unscaledTime + SaveEvery;
                }
            }
        }

        private void RevealRect(Rect area)
        {
            for (int j = 0; j < ny; j++)
            for (int i = 0; i < nx; i++)
                if (area.Contains(new Vector2(bounds.xMin + (i + 0.5f) * cell.x, bounds.yMin + (j + 0.5f) * cell.y)))
                    seen[j * nx + i] = true;
        }

        /// <summary>Màu một ô sương: trong suốt khi đã đi qua; còn sương thì lốm đốm nhẹ như mây.</summary>
        private Color32 Paint(int k)
        {
            if (seen[k])
                return new Color32(Mist.r, Mist.g, Mist.b, 0);
            uint h = (uint)k * 2654435761u;
            int d = (int)(h >> 28) - 8;
            return new Color32((byte)(Mist.r + d), (byte)(Mist.g + d), (byte)(Mist.b + d), Mist.a);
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
