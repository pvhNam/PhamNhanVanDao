using System;
using System.Collections;
using System.Diagnostics;
using System.Text;
using PhamNhanVanDao.Player;
using PhamNhanVanDao.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Nạp, dỡ vùng của thế giới mở theo chỗ nhân vật đứng (KE_HOACH_THE_GIOI.md, mục 5.2). Scene gốc TheGioi.unity chỉ
    /// có nhân vật, camera, ánh sáng và ngày đêm; mỗi vùng là một scene riêng (Vung_&lt;mã&gt;.unity, menu Dựng thế giới) chứa
    /// nền render sẵn và va chạm của vùng đó. Vùng được nạp thêm (không màn hình chờ) khi nhân vật cách lõi mặt bằng của
    /// vùng dưới <see cref="loadDistance"/> mét, hoặc khi trên màn hình chỗ nhân vật đứng cách một ô nền của vùng dưới
    /// <see cref="loadScreen"/>: ô nền chia theo tầm nhìn (the_gioi.py) nên một ô của vùng bên cạnh có thể lọt vào khung
    /// hình dù lõi vùng đó còn xa. Dỡ khi xa quá cả hai ngưỡng dỡ; ngưỡng dỡ lớn hơn ngưỡng nạp để đứng ở ranh giới không
    /// nạp rồi dỡ liên tục.
    /// Lúc vào: màn hình tối, nạp các vùng quanh chỗ xuất hiện, xong mới cho đi. Bước sang vùng khác thì hiện tên vùng.
    /// Phím F3 bật bảng đo: vùng đang nạp, thời gian nạp, khung hình dài nhất lúc nạp, bộ nhớ ảnh (đo trong bản build).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorldStreamer : MonoBehaviour
    {
        /// <summary>Tên scene gốc của thế giới mở.</summary>
        public const string SceneName = "TheGioi";

        [Serializable]
        public sealed class Region
        {
            public string id;
            public string title;
            [Tooltip("Đường dẫn scene của vùng (phải có trong Build Settings).")]
            public string scene;
            [Tooltip("Lõi mặt bằng của vùng: đa giác ranh giới (x đông, y bắc, mét).")]
            public Vector2[] core = Array.Empty<Vector2>();
            [Tooltip("Các ô nền của vùng trên màn hình (u, v).")]
            public Rect[] tiles = Array.Empty<Rect>();
        }

        private enum State { Unloaded, Loading, Loaded, Unloading, Failed }

        [SerializeField] private Region[] regions = Array.Empty<Region>();
        [SerializeField] private PlayerController player;
        [Tooltip("Nạp vùng khi nhân vật cách lõi vùng dưới chừng này (mét).")]
        [SerializeField, Min(1f)] private float loadDistance = 50f;
        [Tooltip("Dỡ vùng khi nhân vật cách lõi vùng quá chừng này (mét). Phải lớn hơn khoảng nạp.")]
        [SerializeField, Min(1f)] private float unloadDistance = 80f;
        [Tooltip("Nạp vùng khi trên màn hình nhân vật cách một ô nền của vùng dưới chừng này (đơn vị màn hình). Phải lớn " +
                 "hơn nửa đường chéo khung hình xa nhất (khoảng 30) cộng quãng chạy trong lúc nạp.")]
        [SerializeField, Min(1f)] private float loadScreen = 40f;
        [Tooltip("Dỡ vùng khi trên màn hình nhân vật cách mọi ô nền của vùng quá chừng này. Phải lớn hơn ngưỡng nạp.")]
        [SerializeField, Min(1f)] private float unloadScreen = 56f;
        [SerializeField, Min(0.05f)] private float checkSeconds = 0.25f;

        private State[] states = Array.Empty<State>();
        private Scene[] scenes = Array.Empty<Scene>();
        private readonly Stopwatch clock = new Stopwatch();
        private long[] startedAt = Array.Empty<long>();
        private float worstFrame;
        private float recentWorst;
        private float recentSince;
        private string lastReport = "";
        private int current = -1;
        private float nextCheck;
        private bool ready;
        private bool showStats;
        private CanvasGroup curtain;
        private GUIStyle statsStyle;

        /// <summary>Thế giới đang chạy, hoặc null ngoài thế giới mở.</summary>
        public static WorldStreamer Active { get; private set; }

        /// <summary>Đã nạp xong các vùng quanh chỗ xuất hiện.</summary>
        public bool Ready => ready;

        /// <summary>Tên vùng nhân vật đang đứng (lõi mặt bằng chứa chân), hoặc null khi chưa vào lõi vùng nào.</summary>
        public string CurrentTitle => current >= 0 && current < regions.Length ? regions[current].title : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear()
        {
            Active = null;
            openedFirst = false;
        }

        /// <summary>Scene tông môn: game luôn bắt đầu ở đó, cạnh Cổng Tạp Dịch.</summary>
        internal const string SectScene = "ThanhHuyenTong";

        /// <summary>
        /// Bấm Play trong editor khi đang mở scene thế giới (không qua cổng). Bản build thử đặt <c>TheGioi</c> lên đầu
        /// danh sách scene để đo thì vẫn bắt đầu trong thế giới.
        /// </summary>
        private static bool openedFirst;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void FirstScene() => openedFirst = Application.isEditor && Active != null;

        public void Configure(Region[] worldRegions, PlayerController hero)
        {
            regions = worldRegions;
            player = hero;
        }

        private void Awake()
        {
            Active = this;
            if (player == null)
                player = FindAnyObjectByType<PlayerController>();
            if (unloadDistance <= loadDistance)
                unloadDistance = loadDistance + 10f;
            if (unloadScreen <= loadScreen)
                unloadScreen = loadScreen + 10f;
            states = new State[regions.Length];
            scenes = new Scene[regions.Length];
            startedAt = new long[regions.Length];
            clock.Start();
            BuildCurtain();
        }

        private void OnDestroy()
        {
            if (Active == this)
                Active = null;
        }

        private void Start()
        {
            if (openedFirst)
            {
                // bấm Play ngay ở scene thế giới: vẫn bắt đầu ở cửa tông môn như khi chạy game, ra thế giới qua cổng
                openedFirst = false;
                if (Application.CanStreamedLevelBeLoaded(SectScene))
                {
                    curtain.alpha = 1f;
                    if (player != null)
                        player.enabled = false;
                    SceneManager.LoadScene(SectScene);
                    return;
                }
                Debug.LogWarning($"Thế giới mở: chưa có scene {SectScene} trong Build Settings, bắt đầu ngay trong thế giới.",
                    this);
            }
            StartCoroutine(Begin());
        }

        /// <summary>
        /// Lúc vào thế giới: giữ nhân vật đứng yên sau màn đen tới khi các vùng quanh đó nạp xong, rồi hiện ngay (không
        /// sáng dần), nhân vật đã đứng sẵn ở chỗ tới.
        /// </summary>
        private IEnumerator Begin()
        {
            if (player == null)
            {
                Debug.LogError("Thế giới mở: không tìm thấy nhân vật.", this);
                yield break;
            }
            bool could = player.enabled;
            player.enabled = false;
            curtain.alpha = 1f;
            // chỗ đứng trên màn hình tính theo độ cao, mà độ cao chỉ biết khi nền vùng đó đã nạp (trước đó là 0, lệch cả
            // chục mét ở núi cao): nạp thêm theo chỗ trên màn hình cho tới khi không còn vùng nào phải nạp
            Vector2 at = player.transform.position;
            do
            {
                PrepareAt(at);
                while (Array.IndexOf(states, State.Loading) >= 0)
                    yield return null;
            }
            while (NeedsMore(at));
            if (Array.IndexOf(states, State.Loaded) < 0)
                Debug.LogError("Thế giới mở: chỗ xuất hiện không nằm gần vùng nào (hoặc chưa nạp được vùng nào).", this);
            ready = true;
            // hai khung cho camera và hình nhân vật đặt theo chỗ đứng trước khi bỏ màn đen
            yield return null;
            yield return null;
            player.enabled = could;
            curtain.alpha = 0f;
            curtain.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame)
                showStats = !showStats;
            TrackFrames();
            if (!ready || player == null || Time.unscaledTime < nextCheck)
                return;
            nextCheck = Time.unscaledTime + checkSeconds;
            Vector2 at = player.transform.position;
            Vector2 screen = TongMonView.GroundPoint(at);
            for (int i = 0; i < regions.Length; i++)
            {
                if (states[i] == State.Unloaded && Near(i, at, screen))
                    Load(i);
                else if (states[i] == State.Loaded && Far(i, at, screen))
                    Unload(i);
            }
            int inside = Array.FindIndex(regions, r => r.core.Length >= 3 && PlanPolygon.Contains(r.core, at));
            if (inside >= 0 && inside != current)
            {
                current = inside;
                GameHud.Notice(regions[inside].title);
            }
        }

        /// <summary>
        /// Dịch chuyển xa trong cùng thế giới (cổng chuyển cảnh): nạp ngay các vùng quanh chỗ tới, không chờ lượt kiểm tra.
        /// Trả true khi không còn vùng nào đang nạp, tức là va chạm quanh chỗ tới đã sẵn.
        /// </summary>
        public bool PrepareAt(Vector2 at)
        {
            Vector2 screen = TongMonView.GroundPoint(at);
            for (int i = 0; i < regions.Length; i++)
                if (states[i] == State.Unloaded && Near(i, at, screen))
                    Load(i);
            return Array.IndexOf(states, State.Loading) < 0;
        }

        /// <summary>Còn vùng chưa nạp mà ở gần chỗ đứng (theo độ cao của nền đã nạp).</summary>
        private bool NeedsMore(Vector2 at)
        {
            Vector2 screen = TongMonView.GroundPoint(at);
            for (int i = 0; i < regions.Length; i++)
                if (states[i] == State.Unloaded && Near(i, at, screen))
                    return true;
            return false;
        }

        /// <summary>Khung hình dài nhất trong lúc có vùng đang nạp hay dỡ, và trong 2 giây gần nhất.</summary>
        private void TrackFrames()
        {
            float dt = Time.unscaledDeltaTime;
            if (Array.IndexOf(states, State.Loading) >= 0 || Array.IndexOf(states, State.Unloading) >= 0)
                worstFrame = Mathf.Max(worstFrame, dt);
            if (Time.unscaledTime - recentSince > 2f)
            {
                recentSince = Time.unscaledTime;
                recentWorst = 0f;
            }
            recentWorst = Mathf.Max(recentWorst, dt);
        }

        private bool Near(int i, Vector2 at, Vector2 screen) =>
            Distance(i, at) <= loadDistance || ScreenDistance(i, screen) <= loadScreen;

        private bool Far(int i, Vector2 at, Vector2 screen) =>
            Distance(i, at) > unloadDistance && ScreenDistance(i, screen) > unloadScreen;

        /// <summary>Khoảng cách mặt bằng từ nhân vật tới lõi vùng (0 khi đứng trong).</summary>
        private float Distance(int i, Vector2 at) =>
            regions[i].core.Length >= 3 ? PlanPolygon.Distance(regions[i].core, at) : float.MaxValue;

        /// <summary>Khoảng cách trên màn hình từ chỗ nhân vật đứng tới ô nền gần nhất của vùng.</summary>
        private float ScreenDistance(int i, Vector2 screen)
        {
            float best = float.MaxValue;
            foreach (Rect r in regions[i].tiles)
            {
                float dx = Mathf.Max(r.xMin - screen.x, 0f, screen.x - r.xMax);
                float dy = Mathf.Max(r.yMin - screen.y, 0f, screen.y - r.yMax);
                best = Mathf.Min(best, dx * dx + dy * dy);
            }
            return Mathf.Sqrt(best);
        }

        private void Load(int i)
        {
            Region region = regions[i];
            AsyncOperation op = SceneManager.LoadSceneAsync(region.scene, LoadSceneMode.Additive);
            if (op == null)
            {
                states[i] = State.Failed;
                Debug.LogError($"Thế giới mở: không nạp được vùng {region.title} ({region.scene}). Scene vùng có trong " +
                               "Build Settings chưa? Chạy lại menu Dựng thế giới.", this);
                return;
            }
            states[i] = State.Loading;
            if (Array.IndexOf(states, State.Unloading) < 0)
                worstFrame = 0f;
            startedAt[i] = clock.ElapsedMilliseconds;
            op.completed += _ =>
            {
                scenes[i] = SceneManager.GetSceneByPath(region.scene);
                states[i] = scenes[i].IsValid() ? State.Loaded : State.Failed;
                Report("Nạp", region, clock.ElapsedMilliseconds - startedAt[i]);
            };
        }

        private void Unload(int i)
        {
            Region region = regions[i];
            AsyncOperation op = scenes[i].IsValid() ? SceneManager.UnloadSceneAsync(scenes[i]) : null;
            if (op == null)
            {
                states[i] = State.Unloaded;
                return;
            }
            states[i] = State.Unloading;
            startedAt[i] = clock.ElapsedMilliseconds;
            op.completed += _ =>
            {
                states[i] = State.Unloaded;
                scenes[i] = default;
                // dỡ scene không tự trả bộ nhớ ảnh nền: dọn tài nguyên không còn ai dùng
                Resources.UnloadUnusedAssets().completed += __ =>
                    Report("Dỡ", region, clock.ElapsedMilliseconds - startedAt[i]);
            };
        }

        private void Report(string verb, Region region, long ms)
        {
            lastReport = $"{verb} {region.title}: {ms} ms, khung hình dài nhất {worstFrame * 1000f:0} ms, " +
                         $"bộ nhớ ảnh {Texture.currentTextureMemory / (1024f * 1024f):0} MB";
            Debug.Log("[Thế giới] " + lastReport);
        }

        private void BuildCurtain()
        {
            var go = new GameObject("Màn tối nạp vùng", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;
            curtain = go.GetComponent<CanvasGroup>();
            curtain.blocksRaycasts = false;
            var black = new GameObject("Đen", typeof(RectTransform), typeof(Image));
            black.transform.SetParent(go.transform, false);
            var rect = (RectTransform)black.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            black.GetComponent<Image>().color = Color.black;
        }

        private void OnGUI()
        {
            if (!showStats)
                return;
            statsStyle ??= new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.UpperLeft, fontSize = 14, richText = false, padding = new RectOffset(10, 10, 8, 8),
            };
            var text = new StringBuilder("Thế giới mở (F3)\n");
            Vector2 at = player != null ? (Vector2)player.transform.position : Vector2.zero;
            text.Append($"Nhân vật ({at.x:0.0}, {at.y:0.0}), vùng: {(current >= 0 ? regions[current].title : "-")}\n");
            Vector2 screen = TongMonView.GroundPoint(at);
            for (int i = 0; i < regions.Length; i++)
                text.Append($"  {regions[i].title}: {Name(states[i])}, cách lõi {Distance(i, at):0} m, " +
                            $"cách ô nền {ScreenDistance(i, screen):0}\n");
            text.Append($"Nạp khi dưới {loadDistance:0} m hoặc {loadScreen:0} trên màn hình, " +
                        $"dỡ khi quá {unloadDistance:0} m và {unloadScreen:0}\n");
            text.Append($"Bộ nhớ ảnh {Texture.currentTextureMemory / (1024f * 1024f):0} MB, " +
                        $"khung hình dài nhất 2 giây qua {recentWorst * 1000f:0} ms\n");
            if (lastReport.Length > 0)
                text.Append(lastReport);
            GUI.Box(new Rect(12, 12, 560, 34 + 19 * (regions.Length + 4)), text.ToString(), statsStyle);
        }

        private static string Name(State s) => s switch
        {
            State.Loading => "đang nạp",
            State.Loaded => "đã nạp",
            State.Unloading => "đang dỡ",
            State.Failed => "LỖI",
            _ => "chưa nạp",
        };
    }
}
