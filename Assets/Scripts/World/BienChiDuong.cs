using System.Collections.Generic;
using PhamNhanVanDao.Interaction;
using PhamNhanVanDao.Player;
using PhamNhanVanDao.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Biển chỉ đường: trên mỗi cổng chuyển cảnh (<see cref="CongChuyenCanh"/>) treo một biển ghi nơi đến (vùng, chỗ tới
    /// trong vùng), nhìn là biết đường nào dẫn đi đâu. Đứng ở ngã rẽ ngoài cổng tông môn mà đầu đường nằm ngoài khung hình
    /// thì biển của đường đó nằm ở mép màn hình, mũi nhọn chỉ về phía ấy. Tự dựng khi scene tông môn hay thế giới nạp xong,
    /// không cần chạy lại menu dựng scene. Biển nằm dưới mọi giao diện khác, ẩn khi mở túi đồ, bản đồ, hội thoại.
    /// </summary>
    [DefaultExecutionOrder(1000)]       // sau khi camera đã theo nhân vật trong khung hình đó
    internal sealed class BienChiDuong : MonoBehaviour
    {
        private const float SeeDistance = 30f;          // xa hơn thì không hiện (mét)
        private const float ForkDistance = 15f;         // đứng cách ngã rẽ chừng này thì biển ngoài khung hình nằm ở mép
        private const float Lift = 3.3f;                // biển cao hơn mặt đất đầu đường, trên màn sáng
        private const float Pointer = 11f;
        private const float Gap = 16f;                  // hai biển xếp chồng cách nhau chừng này (đủ chỗ cho mũi nhọn)
        // chừa mép màn hình cho thanh trạng thái, ô chiêu thức (dưới), nút sổ (trên)
        private const float SideRoom = 14f, TopRoom = 60f, BottomRoom = 124f;

        private sealed class Plate
        {
            public RectTransform Panel, Tip;
            public Vector2 Size, At, Way;               // At: giữa đáy biển; Way: hướng mũi nhọn
            public float Far;
        }

        private static readonly System.Comparison<Plate> FarFirst = (a, b) => b.Far.CompareTo(a.Far);

        private readonly Dictionary<CongChuyenCanh, Plate> plates = new();
        private readonly List<Plate> shown = new();
        private static BienChiDuong instance;
        private static Sprite tip;

        private PlayerController player;
        private RectTransform root;
        private Font font;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear()
        {
            // project tắt nạp lại domain khi Play: xoá trạng thái của lần Play trước
            instance = null;
            if (tip)
            {
                Destroy(tip.texture);
                Destroy(tip);
            }
            tip = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AfterFirstScene() => Ensure(SceneManager.GetActiveScene());

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Ensure(scene);

        private static void Ensure(Scene scene)
        {
            if (scene.name != PeakTraining.Home && scene.name != WorldStreamer.SceneName ||
                instance != null && instance.gameObject.scene == scene)
                return;
            var go = new GameObject("Biển chỉ đường");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<BienChiDuong>();
        }

        private void Awake()
        {
            instance = this;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            root = new GameObject("Biển • khung", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler))
                .GetComponent<RectTransform>();
            root.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            canvas.sortingOrder = -5;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440f, 810f);      // cùng cỡ với GameHud
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        private void OnDestroy()
        {
            if (instance == this)
                instance = null;
        }

        private void LateUpdate()
        {
            if (player == null)
                player = FindAnyObjectByType<PlayerController>();
            Camera eye = TongMonView.Active != null ? TongMonView.Active.View : null;
            bool show = eye != null && player != null && player.enabled && !DialogueBox.IsOpen &&
                        player.Actions?.Combat.ScrollCinematic != true;
            if (root.gameObject.activeSelf != show)
                root.gameObject.SetActive(show);
            if (!show)
                return;
            Vector2 feet = player.transform.position;
            shown.Clear();
            IReadOnlyList<CongChuyenCanh> gates = CongChuyenCanh.All;
            for (int i = 0; i < gates.Count; i++)
            {
                CongChuyenCanh gate = gates[i];
                if (gate.gameObject.scene != gameObject.scene)
                    continue;
                bool on = (feet - gate.Area.center).sqrMagnitude < SeeDistance * SeeDistance && Hang(gate, eye, feet);
                if (!on && plates.TryGetValue(gate, out Plate plate) && plate.Panel.gameObject.activeSelf)
                    plate.Panel.gameObject.SetActive(false);
            }
            Arrange();
        }

        /// <summary>
        /// Đặt các biển đang hiện. Hai đầu đường cùng ở ngoài một mép màn hình thì biển của chúng rơi vào một chỗ: biển ở
        /// xa giữ mép, biển ở gần lùi vào trong.
        /// </summary>
        private void Arrange()
        {
            shown.Sort(FarFirst);
            for (int i = 0; i < shown.Count; i++)
            {
                Plate plate = shown[i];
                for (int k = 0; k < i; k++)
                {
                    Plate other = shown[k];
                    if (Mathf.Abs(plate.At.x - other.At.x) >= (plate.Size.x + other.Size.x) * 0.5f ||
                        plate.At.y >= other.At.y + other.Size.y + Gap || other.At.y >= plate.At.y + plate.Size.y + Gap)
                        continue;
                    plate.At.y = other.At.y > 0f ? other.At.y - plate.Size.y - Gap : other.At.y + other.Size.y + Gap;
                }
                plate.Panel.anchoredPosition = plate.At;
                Point(plate, plate.Way);
                if (!plate.Panel.gameObject.activeSelf)
                    plate.Panel.gameObject.SetActive(true);
            }
        }

        /// <summary>Tính chỗ của biển một cổng, thêm vào <see cref="shown"/>; trả false khi biển không hiện ở khung hình này.</summary>
        private bool Hang(CongChuyenCanh gate, Camera eye, Vector2 feet)
        {
            Vector2 mid = gate.Area.center;
            TongMonBackdrop ground = WorldGround.At(mid);
            if (ground == null || ground.DistanceTo(mid) > 0f)
                return false;       // vùng chứa cổng chưa nạp: chưa biết độ cao
            Vector3 screen = eye.WorldToScreenPoint(TongMonView.ToView(mid, ground.HeightAt(mid)) + Vector3.up * Lift);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 at);

            if (!plates.TryGetValue(gate, out Plate plate))
                plates[gate] = plate = Build(gate);
            // khung được phép đặt đáy biển (gốc ở giữa màn hình)
            Rect frame = root.rect;
            float half = plate.Size.x * 0.5f + SideRoom;
            var room = Rect.MinMaxRect(frame.xMin + half, frame.yMin + BottomRoom, frame.xMax - half,
                frame.yMax - TopRoom - plate.Size.y);
            var held = new Vector2(Mathf.Clamp(at.x, room.xMin, room.xMax), Mathf.Clamp(at.y, room.yMin, room.yMax));
            Vector2 off = at - held;
            bool away = off.sqrMagnitude > 1f;
            // đầu đường ở ngoài khung hình: chỉ hiện khi đang đứng ở ngã rẽ dẫn tới nó
            bool inFrame = frame.Contains(at);
            if (!inFrame && !(gate.TryFork(out Vector2 fork) && (feet - fork).sqrMagnitude < ForkDistance * ForkDistance))
                return false;

            plate.At = held;
            plate.Way = away ? off : Vector2.down;
            plate.Far = (feet - mid).sqrMagnitude;
            shown.Add(plate);
            return true;
        }

        /// <summary>Đặt mũi nhọn ở cạnh biển quay về phía cổng (một trong bốn phía).</summary>
        private static void Point(Plate plate, Vector2 way)
        {
            bool flat = Mathf.Abs(way.x) > Mathf.Abs(way.y);
            Vector2 side = flat ? new Vector2(Mathf.Sign(way.x), 0f) : new Vector2(0f, Mathf.Sign(way.y));
            plate.Tip.anchorMin = plate.Tip.anchorMax = new Vector2(0.5f, 0.5f) + side * 0.5f;
            plate.Tip.anchoredPosition = side * (Pointer * 0.5f - 1f);
            plate.Tip.localRotation = Quaternion.Euler(0f, 0f, flat ? (side.x > 0f ? 90f : -90f) : side.y > 0f ? 180f : 0f);
        }

        private Plate Build(CongChuyenCanh gate)
        {
            string note = gate.SignNote;
            bool two = !string.IsNullOrEmpty(note);
            float height = two ? 46f : 30f;
            RectTransform panel = UiKit.Rect(gate.Id, root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero,
                new Vector2(100f, height));
            UiKit.Rounded(panel, 8, UiKit.CardBack);
            Color gold = UiKit.Gold;
            UiKit.Border(panel, 8, new Color(gold.r, gold.g, gold.b, 0.55f));
            Text title = UiKit.Shadowed(UiKit.Label(panel, 0f, two ? 5f : 4f, 100f, 22f, gate.SignTitle, font, 17, gold,
                TextAnchor.MiddleCenter, bold: true));
            Text line = two
                ? UiKit.Shadowed(UiKit.Label(panel, 0f, 25f, 100f, 16f, note, font, 13, UiKit.Paper, TextAnchor.MiddleCenter))
                : null;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            float width = title.preferredWidth;
            if (line != null)
            {
                line.horizontalOverflow = HorizontalWrapMode.Overflow;
                width = Mathf.Max(width, line.preferredWidth);
            }
            var size = new Vector2(Mathf.Ceil(width) + 28f, height);
            panel.sizeDelta = size;
            title.rectTransform.sizeDelta = new Vector2(size.x, 22f);
            if (line != null)
                line.rectTransform.sizeDelta = new Vector2(size.x, 16f);

            RectTransform point = UiKit.Rect("Mũi", panel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(Pointer * 2f, Pointer));
            UiKit.Paint(point, gold).sprite = Tip;
            return new Plate { Panel = panel, Tip = point, Size = size };
        }

        /// <summary>Mũi tam giác chỉ xuống, 11 x 6 điểm vẽ.</summary>
        private static Sprite Tip
        {
            get
            {
                if (tip)
                    return tip;
                const int w = 11, h = 6;
                var picture = new Texture2D(w, h, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Mũi biển chỉ đường" };
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        picture.SetPixel(x, y, Mathf.Abs(x - w / 2) <= y ? Color.white : Color.clear);
                picture.Apply(false, true);
                return tip = Sprite.Create(picture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f);
            }
        }
    }
}
