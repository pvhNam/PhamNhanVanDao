using PhamNhanVanDao.Core;
using PhamNhanVanDao.Player;
using PhamNhanVanDao.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PhamNhanVanDao.UI
{
    /// <summary>
    /// Giao diện thường trực trong Thanh Huyền Tông: thanh trạng thái ở góc dưới trái (chân dung, cảnh giới, thân
    /// phận, khí huyết, linh lực), dòng báo (đột phá, nhận và xong nhiệm vụ), dòng nhận vật phẩm ở mép phải, khung theo
    /// dõi nhiệm vụ phụ, dấu trên đầu NPC và bảng hướng dẫn phím (phím H hoặc nút quyển sách ở góc trên trái). Tự dựng mỗi khi scene tông môn nạp xong, nên không cần đặt vào scene hay chạy lại menu dựng scene.
    /// Chạy sau các script khác trong mỗi khung hình, để biết túi đồ, sổ, hội thoại đã mở hay đóng ở khung hình đó.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    internal sealed partial class GameHud : MonoBehaviour
    {
        private const float ToastSeconds = 3.5f;
        // chân dung: hình vuông quanh đầu và vai trong khung đứng nhìn thẳng (tính theo chiều cao khung)
        private const float BustCentre = 0.556f, BustSize = 0.61f;

        internal static GameHud Instance { get; private set; }

        private PlayerController player;
        private Font font;
        private RectTransform root;

        private RectTransform status, hpFill, qiFill;
        private Text realmLabel, rankLabel, hpName, hpValue, qiValue, toastText;
        private CanvasGroup toast;
        private float toastUntil;
        private float hpShown = -1f, qiShown = -1f;
        private int poisonShown;
        private float qiShortUntil;
        private Sprite bust;
        private int stageShown = -1;
        private Realm realmShown;
        private SectRank rankShown = (SectRank)(-1);

        // ------------------------------------------------------------------ tự dựng theo scene

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear()
        {
            // project tắt nạp lại domain khi Play: xoá trạng thái của lần Play trước
            Instance = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AfterFirstScene() => Ensure(SceneManager.GetActiveScene());

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Ensure(scene);

        private static void Ensure(Scene scene)
        {
            // tông môn và scene gốc của thế giới mở (các scene vùng nạp thêm vào thì không dựng lại)
            if (scene.name != PeakTraining.Home && scene.name != WorldStreamer.SceneName ||
                Instance != null && Instance.gameObject.scene == scene) return;
            var hud = new GameObject("Giao diện");
            SceneManager.MoveGameObjectToScene(hud, scene);
            hud.AddComponent<GameHud>();
        }

        // ------------------------------------------------------------------ vòng đời

        private void Awake()
        {
            player = FindAnyObjectByType<PlayerController>();
            if (player == null)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildCanvas();
            BuildStatus();
            BuildCultivationKey();
            BuildToast();
            BuildGuide();
            BuildQuests();
            BuildPickups();
            GameEvents.RealmChanged += OnRealmChanged;
            GameEvents.QiShort += OnQiShort;
        }

        private void OnDestroy()
        {
            GameEvents.RealmChanged -= OnRealmChanged;
            GameEvents.QiShort -= OnQiShort;
            ForgetQuests();
            ForgetPickups();
            if (bust != null) Destroy(bust);
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            TickCultivation();
            // chỉ hiện khi đang đi lại tự do: mở túi đồ, bản đồ, hội thoại thì ẩn
            bool free = player.enabled && player.Actions?.Combat.ScrollCinematic!=true;
            if (status.gameObject.activeSelf != free) status.gameObject.SetActive(free);
            if (free) RefreshStatus();
            TickGuide(player.enabled);
            TickQuests(free);
            TickPickups();
            TickToast();
        }

        private void BuildCanvas()
        {
            root = new GameObject("Giao diện • khung", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster)).GetComponent<RectTransform>();
            root.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            canvas.sortingOrder = 100;                  // trên sổ bái sư (45), bản đồ và hộp thoại
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440f, 810f);     // cùng cỡ với các nút góc trái của sổ bái sư
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("Điều khiển giao diện", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform, false);
                events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
        }

        // ------------------------------------------------------------------ thanh trạng thái

        private void BuildStatus()
        {
            status = UiKit.Rect("Trạng thái", root, Vector2.zero, Vector2.zero, new Vector2(20f, 20f), new Vector2(344f, 90f));
            UiKit.Rounded(status, 14, UiKit.CardBack, catchClicks: true);
            var gold = UiKit.Gold;
            UiKit.Border(status, 14, new Color(gold.r, gold.g, gold.b, 0.32f));

            // chân dung trong khung tròn viền vàng
            RectTransform frame = UiKit.TopLeft("Chân dung", status, 10f, 10f, 70f, 70f);
            UiKit.Circle(frame, UiKit.Row);
            frame.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var look = player.GetComponentInChildren<PlayerSpriteAnimation>(true);
            bust = look != null && look.Portrait != null ? Bust(look.Portrait) : null;
            if (bust != null)
            {
                RectTransform picture = UiKit.Rect("Ảnh", frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(70f, 70f));
                Image image = UiKit.Paint(picture, Color.white);
                image.sprite = bust;
                image.preserveAspect = true;
            }
            UiKit.Circle(UiKit.TopLeft("Vòng", status, 10f, 10f, 70f, 70f), gold, stroke: 5f);

            realmLabel = UiKit.Shadowed(UiKit.Label(status, 92f, 9f, 148f, 26f, "", font, 17, gold, bold: true));
            realmLabel.resizeTextForBestFit = true;
            realmLabel.resizeTextMinSize = 12;
            realmLabel.resizeTextMaxSize = 17;
            rankLabel = UiKit.Label(status, 242f, 12f, 90f, 20f, "", font, 12, UiKit.Muted, TextAnchor.MiddleRight);
            hpFill = UiKit.Bar(status, 92f, 41f, 240f, 16f, UiKit.Blood);
            hpValue = BarText(hpFill.parent, "Khí huyết");
            hpName = hpFill.parent.GetComponentInChildren<Text>();
            qiFill = UiKit.Bar(status, 92f, 63f, 240f, 16f, UiKit.Qi);
            qiValue = BarText(qiFill.parent, "Linh lực");
            status.gameObject.SetActive(false);
        }

        /// <summary>
        /// Chân dung nhìn thẳng: cắt hình vuông quanh đầu và vai từ khung đứng nhìn xuống. Mặt nằm trên trục đứng
        /// của nhân vật (chốt ngang của sprite), không phải giữa khung, vì khung còn chừa chỗ cho bóng đổ bên phải.
        /// </summary>
        private static Sprite Bust(Sprite body)
        {
            Rect frame = body.rect;
            float side = Mathf.Min(frame.height * BustSize, frame.width);
            float x = Mathf.Clamp(frame.x + body.pivot.x - side * 0.5f, frame.xMin, frame.xMax - side);
            float y = Mathf.Clamp(frame.y + frame.height * BustCentre - side * 0.5f, frame.yMin, frame.yMax - side);
            Sprite crop = Sprite.Create(body.texture, new Rect(x, y, side, side), new Vector2(0.5f, 0.5f),
                body.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            crop.name = body.name + " (chân dung)";
            return crop;
        }

        /// <summary>Tên thanh ở đầu trái và con số ở đầu phải, nằm trên thanh. Trả về chữ con số.</summary>
        private Text BarText(Transform track, string name)
        {
            UiKit.Shadowed(UiKit.Label(track, 9f, 0f, 120f, 16f, name, font, 11, UiKit.Paper, bold: true), 1f, 0.9f);
            return UiKit.Shadowed(UiKit.Label(track, 111f, 0f, 120f, 16f, "", font, 11, UiKit.Paper, TextAnchor.MiddleRight,
                bold: true), 1f, 0.9f);
        }

        private void RefreshStatus()
        {
            PlayerState state = SaveGame.Player;
            if (state.realm != realmShown || state.stage != stageShown)
            {
                realmShown = state.realm;
                stageShown = state.stage;
                realmLabel.text = RealmText(state.realm, state.stage);
                hpShown = qiShown = -1;
            }
            if (state.sectRank != rankShown)
            {
                rankShown = state.sectRank;
                rankLabel.text = RankText(state.sectRank);
            }
            // thanh trượt dần tới giá trị mới thay vì nhảy
            float step = Time.unscaledDeltaTime * 2.5f;
            float hp = state.hp / state.HpLimit, qi = state.qi / state.QiLimit;
            if (!Mathf.Approximately(hp, hpShown))
            {
                hpShown = hpShown < 0f ? hp : Mathf.MoveTowards(hpShown, hp, step);
                UiKit.SetFill(hpFill, hpShown);
                hpValue.text = $"{Mathf.CeilToInt(state.hp)} / {Mathf.RoundToInt(state.HpLimit)}";
            }
            int poison = Mathf.CeilToInt(HeroHealth.PoisonLeft(player));
            if (poison != poisonShown)
            {
                // đang nhiễm độc: thanh khí huyết ngả xanh, tên thanh đổi thành số giây còn lại
                poisonShown = poison;
                hpName.text = poison > 0 ? $"Trúng độc · {poison} giây" : "Khí huyết";
                hpFill.GetComponent<Image>().color = poison > 0 ? PoisonBar : UiKit.Blood;
            }
            bool warn = Time.unscaledTime < qiShortUntil;
            if (!Mathf.Approximately(qi, qiShown) || warn || qiValue.text.Length == 0 || qiValue.color != UiKit.Paper)
            {
                qiShown = qiShown < 0f ? qi : Mathf.MoveTowards(qiShown, qi, step);
                UiKit.SetFill(qiFill, qiShown);
                // vừa thiếu linh lực: thanh nháy đỏ, con số đổi thành lời báo
                float pulse = warn ? 0.5f + 0.5f * Mathf.Sin((qiShortUntil - Time.unscaledTime) * 18f) : 0f;
                qiFill.GetComponent<Image>().color = Color.Lerp(UiKit.Qi, UiKit.Blood, pulse);
                qiValue.color = warn ? new Color(1f, 0.82f, 0.78f) : UiKit.Paper;
                qiValue.text = warn ? "Không đủ linh lực"
                    : $"{Mathf.FloorToInt(state.qi)} / {Mathf.RoundToInt(state.QiLimit)}";
            }
        }

        private void OnQiShort() => qiShortUntil = Time.unscaledTime + 1.1f;

        // ------------------------------------------------------------------ dòng báo (đột phá, nhiệm vụ)

        private void BuildToast()
        {
            RectTransform banner = UiKit.Rect("Dòng báo", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -88f), new Vector2(520f, 58f));
            var ink = UiKit.Ink;
            UiKit.Rounded(banner, 14, new Color(ink.r, ink.g, ink.b, 0.92f));
            UiKit.Border(banner, 14, new Color(UiKit.Gold.r, UiKit.Gold.g, UiKit.Gold.b, 0.65f));
            toastText = UiKit.Shadowed(UiKit.Label(banner, 12f, 0f, 496f, 58f, "", font, 22, UiKit.Gold, TextAnchor.MiddleCenter,
                bold: true));
            // dòng báo nhiệm vụ có thêm dòng phần thưởng: chữ tự nhỏ lại cho vừa khung
            toastText.resizeTextForBestFit = true;
            toastText.resizeTextMinSize = 13;
            toastText.resizeTextMaxSize = 22;
            toastText.verticalOverflow = VerticalWrapMode.Truncate;
            toast = banner.gameObject.AddComponent<CanvasGroup>();
            toast.blocksRaycasts = false;
            toast.interactable = false;
            banner.gameObject.SetActive(false);
        }

        private void TickToast()
        {
            if (!toast.gameObject.activeSelf) return;
            if (cultivation != null)
            {
                // Để người chơi đọc phần thưởng nhiệm vụ khi xuất định.
                toastUntil += Time.unscaledDeltaTime;
                return;
            }
            float left = toastUntil - Time.unscaledTime;
            toast.alpha = Mathf.Clamp01(left / 0.6f) * Mathf.Clamp01((ToastSeconds - left) / 0.25f);
            if (left > 0f) return;
            toast.gameObject.SetActive(false);
            ShowNextNews();
        }

        private void OnRealmChanged(Realm realm, int stage)
        {
            questsDirty = true;
            if (cultivation == null) Announce("Đột phá   ·   " + RealmText(realm, stage));
        }

        // ------------------------------------------------------------------ chữ về cảnh giới, thân phận

        internal static string RealmName(Realm realm) => realm switch
        {
            Realm.PhamNhan => "Phàm nhân",
            Realm.LuyenKhi => "Luyện Khí",
            Realm.TrucCo => "Trúc Cơ",
            Realm.KetDan => "Kim Đan",
            Realm.NguyenAnh => "Nguyên Anh",
            Realm.HoaThan => "Hóa Thần",
            Realm.LuyenHu => "Luyện Hư",
            Realm.HopThe => "Hợp Thể",
            Realm.DaiThua => "Đại Thừa",
            Realm.ChanTien => "Chân Tiên",
            _ => realm.ToString()
        };

        internal static string RealmText(Realm realm, int stage)
        {
            if (realm is Realm.PhamNhan or Realm.ChanTien || stage <= 0) return RealmName(realm);
            if (realm == Realm.LuyenKhi) return $"{RealmName(realm)} tầng {stage}";
            return RealmName(realm) + (stage == 1 ? " sơ kỳ" : stage == 2 ? " trung kỳ" : " hậu kỳ");
        }

        internal static string RankText(SectRank rank) => rank switch
        {
            SectRank.ChuaNhapMon => "Chưa nhập môn",
            SectRank.TapDich => "Đệ tử tạp dịch",
            SectRank.NgoaiMon => "Đệ tử ngoại môn",
            SectRank.NoiMon => "Đệ tử nội môn",
            SectRank.ChanTruyen => "Đệ tử chân truyền",
            _ => ""
        };
    }
}
