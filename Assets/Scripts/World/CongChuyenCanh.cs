using System.Collections;
using System.Collections.Generic;
using PhamNhanVanDao.Player;
using PhamNhanVanDao.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Cổng chuyển cảnh: một khung trên mặt bằng (x đông, y bắc, mét). Nhân vật bước vào khung, đang đi về phía cổng
    /// (<see cref="Into"/>), thì màn hình đen ngay, nhân vật sang cổng đích (cùng scene, hoặc nạp scene khác), nạp xong
    /// thì hình hiện lại ngay với nhân vật đứng sẵn ở chỗ tới (<see cref="Arrive"/>) của cổng đó, không mờ dần. Đi dọc
    /// mép khung thì không sao. <see cref="Jump"/> dùng cùng màn đen cho dịch chuyển xa trong thế giới (bản đồ M).
    /// Hộ Sơn Đại Trận: thế giới chưa dựng chung với tông môn (giai đoạn 5), nên dải đất quanh tông môn mà camera thấy ô
    /// nền tông môn là kết giới. Mỗi đường đi vào kết giới có một trận môn (cổng của thế giới), ghép một đối một với đầu
    /// một con đường ngoài tường tông môn. Cả hai phía có quầng sáng, màn sáng, và biển ghi nơi đến (<see cref="BienChiDuong"/>).
    /// Cổng của thế giới khai báo ở Tools/Blender/quy_hoach.py (PORTALS), menu Dựng thế giới mở đặt vào TheGioi.unity.
    /// Cổng của tông môn khai báo trong <see cref="SectGates"/>, dựng lúc scene nạp nên không cần chạy lại menu.
    /// Không dừng thời gian: chỉ khoá điều khiển nhân vật trong lúc chuyển.
    /// </summary>
    public sealed class CongChuyenCanh : MonoBehaviour
    {
        private const string CurtainName = "Cổng chuyển cảnh • màn tối";
        // bấm hướng lệch khỏi hướng bước vào dưới 60° thì mới đi qua cổng
        private const float IntoCos = 0.5f;
        private const float NoticeNear = 7f, NoticeFar = 12f;
        private static readonly Color VeilColor = new Color(0.62f, 0.93f, 1f, 1f);

        /// <summary>Một cổng khai báo trong code (phía tông môn).</summary>
        private readonly struct Gate
        {
            public readonly string Id, Title, ToGate, Side, Region, Place, Hint, MapLabel;
            public readonly Rect Area;
            public readonly Vector2 Arrive, Into, Near, Fork;

            /// <param name="side">Tên ngả đường phía tông môn (biển của trận môn ghép với cổng này ghi tên đó).</param>
            /// <param name="region">Vùng tới, dòng lớn trên biển chỉ đường.</param>
            /// <param name="place">Chỗ tới trong vùng, dòng nhỏ trên biển; để trống thì biển một dòng.</param>
            /// <param name="fork">Ngã rẽ dẫn tới cổng: đứng gần đó thì biển luôn hiện, cổng ngoài khung hình thì biển nằm
            /// ở mép. Để 0 khi cổng không có ngã rẽ.</param>
            public Gate(string id, string title, string side, Rect area, Vector2 arrive, Vector2 into, string toGate,
                string region, string place, Vector2 near, string hint, string mapLabel, Vector2 fork = default)
            {
                Id = id;
                Title = title;
                Side = side;
                Area = area;
                Arrive = arrive;
                Into = into;
                ToGate = toGate;
                Region = region;
                Place = place;
                Near = near;
                Hint = hint;
                MapLabel = mapLabel;
                Fork = fork;
            }
        }

        private static readonly Vector2 SouthFork = new Vector2(3f, -66f), EastFork = new Vector2(71.5f, -45f);

        /// <summary>
        /// Cổng của Thanh Huyền Tông. Mỗi cổng là đầu một con đường ở mép bản đồ và ghép với đúng một trận môn của thế
        /// giới; khung chỉ phủ đầu đường, chỗ khác của mép bản đồ thì không chuyển cảnh. Ngoài Cổng Tạp Dịch (giữa tường
        /// nam) có hai đường: đi thẳng, và nhánh rẽ phải. Ngoài cổng đông (tường ngoài, y −45) có ba ngả: bắc, giữa, nam.
        /// Cổng hậu sơn ở chân núi sau Sân Triệu Tập (20, 70.5): bước qua cổng là sang trận môn Bắc. Đường vẽ bằng
        /// Tools/SectPaving.mjs (các dòng path "Side gates", "Branches"): dời cổng thì dời cả đường. Toạ độ soát trên
        /// _walk.png của tong_mon.py data.
        /// </summary>
        private static readonly Gate[] SectGates =
        {
            new Gate("cong_tay", "Cổng tây Thanh Huyền Tông", "Cổng tây",
                Rect.MinMaxRect(-75f, -47.4f, -72.6f, -42.6f), new Vector2(-71f, -45f), Vector2.left,
                "tran_mon_tay", "Vạn Yêu Lâm", "", new Vector2(-69f, -45f),
                "Cổng tây\nRa trận môn Tây · Vạn Yêu Lâm", "Cổng tây → Vạn Yêu Lâm"),
            new Gate("cong_nam", "Cổng Tạp Dịch Thanh Huyền Tông", "Cổng Tạp Dịch · đường thẳng",
                Rect.MinMaxRect(-4.2f, -73f, 4.2f, -70.4f), new Vector2(0f, -66f), Vector2.down,
                "tran_mon_nam", "Thần Thảo Cốc", "Đồng Linh Thảo", new Vector2(0f, -62f),
                "Cổng Tạp Dịch\nĐi thẳng: Đồng Linh Thảo   ·   Rẽ phải: bờ đông Thần Thảo Cốc",
                "Cổng Tạp Dịch → Thần Thảo Cốc", SouthFork),
            new Gate("cong_nam_phai", "Cổng Tạp Dịch Thanh Huyền Tông", "Cổng Tạp Dịch · nhánh phải",
                Rect.MinMaxRect(19.1f, -73f, 23.9f, -70.4f), new Vector2(16.4f, -67.9f), Vector2.down,
                "duong_than_thao", "Thần Thảo Cốc", "Bờ đông, bên phải cầu gỗ", new Vector2(21.5f, -69.6f),
                "Nhánh phải\nRa bờ đông Thần Thảo Cốc, bên phải cầu gỗ", "Rẽ phải → bờ đông Thần Thảo", SouthFork),
            new Gate("cong_dong", "Cổng đông Thanh Huyền Tông", "Cổng đông · ngả giữa",
                Rect.MinMaxRect(72.6f, -47.4f, 75f, -42.6f), new Vector2(71f, -45f), Vector2.right,
                "tran_mon_dong", "Huyết Thú Nguyên", "Sa Nguyên Huyết Thú", new Vector2(69f, -45f),
                "Cổng đông\nNgả bắc, ngả giữa: Huyết Thú Nguyên   ·   Ngả nam: Bách Dược Sơn",
                "Ngả giữa → Huyết Thú Nguyên", EastFork),
            new Gate("cong_dong_bac", "Cổng đông Thanh Huyền Tông", "Cổng đông · ngả bắc",
                Rect.MinMaxRect(72.6f, -36.4f, 75f, -31.6f), new Vector2(71.3f, -37f), Vector2.right,
                "tran_mon_dong_bac", "Huyết Thú Nguyên", "Cầu đá, kết giới Trúc Cơ", new Vector2(72f, -34f),
                "Ngả bắc\nRa Huyết Thú Nguyên, cạnh cầu đá kết giới Trúc Cơ", "Ngả bắc → cầu đá Trúc Cơ", EastFork),
            new Gate("cong_dong_nam", "Cổng đông Thanh Huyền Tông", "Cổng đông · ngả nam",
                Rect.MinMaxRect(72.6f, -58.4f, 75f, -53.6f), new Vector2(71.3f, -53f), Vector2.right,
                "cau_go_bach_duoc", "Bách Dược Sơn", "Cầu gỗ Suối Dược", new Vector2(72f, -56f),
                "Ngả nam\nRa cầu gỗ Suối Dược · Bách Dược Sơn", "Ngả nam → Bách Dược Sơn", EastFork),
            new Gate("cong_hau_son", "Cổng hậu sơn Thanh Huyền Tông", "Cổng hậu sơn",
                Rect.MinMaxRect(18.3f, 71.05f, 21.7f, 72.6f), new Vector2(20f, 68.5f), Vector2.up,
                "tran_mon_bac", "Huyền Tinh Sơn Mạch", "", new Vector2(20f, 70.5f),
                "Cổng hậu sơn\nRa trận môn Bắc · Huyền Tinh Sơn Mạch", "Cổng hậu sơn → Huyền Tinh"),
        };

        private static readonly List<CongChuyenCanh> all = new List<CongChuyenCanh>();
        private static string pendingGate;
        private static float pendingHour = -1f;
        private static bool travelling;
        private static CanvasGroup curtain;
        private static Runner runner;

        [SerializeField] private string id;
        [SerializeField] private string title;
        [Tooltip("Khung bước vào (mặt bằng, mét).")]
        [SerializeField] private Rect area;
        [Tooltip("Chỗ đứng khi tới từ cổng khác. Phải nằm ngoài khung và trên chỗ đi tới được.")]
        [SerializeField] private Vector2 arrive;
        [Tooltip("Hướng bước vào cổng (mặt bằng). Để 0 thì lấy hướng từ chỗ tới về giữa khung.")]
        [SerializeField] private Vector2 into;
        [Tooltip("Scene đích (tên scene trong Build Settings).")]
        [SerializeField] private string toScene;
        [Tooltip("Mã cổng đích trong scene đó.")]
        [SerializeField] private string toGate;
        [Tooltip("Chỗ báo tên cổng khi tới gần (mặt bằng). Để 0 thì lấy giữa khung.")]
        [SerializeField] private Vector2 near;
        [Tooltip("Dòng báo khi tới gần. Để trống thì lấy tên cổng.")]
        [SerializeField] private string hint;
        [Tooltip("Nhãn trên bản đồ M. Để trống thì lấy tên cổng.")]
        [SerializeField] private string mapLabel;

        private PlayerController player;
        private bool armed, noticed, barrier;
        private Veil veil;

        /// <summary>Các cổng đang bật (mọi scene đang nạp).</summary>
        public static IReadOnlyList<CongChuyenCanh> All => all;

        public string Id => id;
        public string Title => title;
        public Rect Area => area;
        public Vector2 Arrive => arrive;
        /// <summary>Chỗ đặt dấu trên bản đồ và báo tên khi tới gần.</summary>
        public Vector2 MapPoint => near.sqrMagnitude > 1e-4f ? near : area.center;
        public string MapLabel => !string.IsNullOrEmpty(mapLabel) ? mapLabel
            : TryPair(out Gate home) ? "Về " + home.Side : title;
        /// <summary>Trận môn của thế giới, không phải cổng tông môn.</summary>
        public bool IsBarrierGate => barrier;

        /// <summary>Dòng lớn trên biển chỉ đường: vùng tới, hoặc tông môn.</summary>
        internal string SignTitle => TrySelf(out Gate own) ? own.Region : TryPair(out _) ? "Thanh Huyền Tông" : title;
        /// <summary>Dòng nhỏ trên biển chỉ đường: chỗ tới trong vùng, hoặc cổng của tông môn; có thể trống.</summary>
        internal string SignNote => TrySelf(out Gate own) ? own.Place : TryPair(out Gate home) ? home.Side : "";
        /// <summary>Ngã rẽ dẫn tới cổng này; false khi cổng không có ngã rẽ.</summary>
        internal bool TryFork(out Vector2 fork)
        {
            fork = TrySelf(out Gate own) ? own.Fork : default;
            return fork.sqrMagnitude > 1e-4f;
        }

        private bool TrySelf(out Gate gate) => TryGate(id, out gate);
        private bool TryPair(out Gate gate) => TryGate(toGate, out gate);

        private static bool TryGate(string gateId, out Gate gate)
        {
            foreach (Gate g in SectGates)
                if (g.Id == gateId)
                {
                    gate = g;
                    return true;
                }
            gate = default;
            return false;
        }

        /// <summary>Hướng bước vào cổng (độ dài 1).</summary>
        public Vector2 Into
        {
            get
            {
                Vector2 d = into.sqrMagnitude > 1e-4f ? into : area.center - arrive;
                return d.sqrMagnitude > 1e-4f ? d.normalized : Vector2.up;
            }
        }

        public void Configure(string gateId, string gateTitle, Rect gateArea, Vector2 arrivePoint, string scene,
            string gate, Vector2 intoDirection = default, Vector2 nearPoint = default, string nearHint = null,
            string label = null)
        {
            id = gateId;
            title = gateTitle;
            area = gateArea;
            arrive = arrivePoint;
            into = intoDirection;
            toScene = scene;
            toGate = gate;
            near = nearPoint;
            hint = nearHint;
            mapLabel = label;
            transform.position = new Vector3(gateArea.center.x, gateArea.center.y, 0f);
        }

        // Project tắt nạp lại domain khi bấm Play: xoá trạng thái cũ và nghe lại sự kiện nạp scene.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            all.Clear();
            pendingGate = null;
            pendingHour = -1f;
            travelling = false;
            curtain = null;
            runner = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AfterFirstScene() => SpawnSectGates(SceneManager.GetActiveScene());

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive)
                return;     // scene vùng của thế giới
            SpawnSectGates(scene);
            if (pendingGate == null)
                return;
            CongChuyenCanh target = Find(pendingGate, scene);
            if (target == null)
                Debug.LogError($"[Cổng] Không thấy cổng {pendingGate} trong scene {scene.name}: nhân vật đứng ở chỗ xuất hiện.");
            else
                target.Receive();
            if (pendingHour >= 0f)
            {
                var sky = FindAnyObjectByType<DayNightCycle>();
                if (sky != null)
                    sky.SetHour(pendingHour);
            }
            pendingGate = null;
            pendingHour = -1f;
        }

        private static void SpawnSectGates(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || scene.name != PeakTraining.Home)
                return;
            foreach (Gate g in SectGates)
            {
                if (Find(g.Id, scene) != null)
                    continue;
                var go = new GameObject("Cổng chuyển cảnh • " + g.Title);
                SceneManager.MoveGameObjectToScene(go, scene);
                go.AddComponent<CongChuyenCanh>().Configure(g.Id, g.Title, g.Area, g.Arrive, WorldStreamer.SceneName,
                    g.ToGate, g.Into, g.Near, g.Hint, g.MapLabel);
            }
        }

        private static CongChuyenCanh Find(string gateId, Scene scene)
        {
            foreach (CongChuyenCanh gate in all)
                if (gate.id == gateId && gate.gameObject.scene == scene)
                    return gate;
            return null;
        }

        private void OnEnable()
        {
            if (!all.Contains(this))
                all.Add(this);
        }

        private void OnDisable() => all.Remove(this);

        private void Start()
        {
            player = FindAnyObjectByType<PlayerController>();
            armed = player == null || !Inside(player.transform.position);
            barrier = WorldStreamer.Active != null;
            veil = new Veil(this);      // quầng sáng trên đất và màn sáng ở đầu đường, cả hai phía
        }

        private bool Inside(Vector2 at) => area.Contains(at);

        private void Update()
        {
            if (player == null)
            {
                player = FindAnyObjectByType<PlayerController>();
                if (player == null)
                    return;
            }
            Vector2 feet = player.transform.position;
            veil.Tick(feet);
            if (travelling)
                return;
            if (WorldStreamer.Active != null && !WorldStreamer.Active.Ready)
                return;
            bool inside = Inside(feet);
            if (!armed)
            {
                armed = !inside;    // vừa tới đây: phải bước ra khỏi khung một lần rồi mới đi tiếp được
                return;
            }
            AnnounceNear(feet);
            if (!inside || !player.enabled)
                return;
            Vector2 move = player.MoveInput;
            if (move.sqrMagnitude > 0.04f && Vector2.Dot(move.normalized, Into) >= IntoCos)
                Travel(player, toScene, toGate);
        }

        /// <summary>
        /// Tới gần cổng thì báo một lần cổng dẫn đi đâu (đi xa rồi quay lại thì báo lại). Cổng tông môn báo khi đứng sát
        /// cổng (chỗ xuất hiện đầu game cách Cổng Tạp Dịch 5 m, không báo), trận môn báo từ xa hơn.
        /// </summary>
        private void AnnounceNear(Vector2 feet)
        {
            if (!barrier && string.IsNullOrEmpty(hint))
                return;
            float d = Vector2.Distance(feet, MapPoint);
            float radius = barrier ? NoticeNear : 3.5f;
            if (!noticed && d < radius)
            {
                noticed = true;
                GameHud.Notice(!string.IsNullOrEmpty(hint) ? hint : title + "\nĐi tiếp vào trận môn để về tông môn");
            }
            else if (noticed && d > NoticeFar)
            {
                noticed = false;
            }
        }

        /// <summary>Đặt nhân vật xuống chỗ tới của cổng này (vừa sang từ cổng khác).</summary>
        private void Receive()
        {
            player = FindAnyObjectByType<PlayerController>();
            if (player != null)
                player.TeleportTo(arrive);
            armed = false;
            noticed = true;     // vừa ra từ tông môn: không báo tên trận môn ngay
        }

        private static void Travel(PlayerController hero, string scene, string gate)
        {
            if (travelling || string.IsNullOrEmpty(scene) || string.IsNullOrEmpty(gate))
                return;
            travelling = true;
            EnsureCurtain();
            runner.StartCoroutine(Go(hero, scene, gate));
        }

        /// <summary>
        /// Dịch chuyển xa trong scene đang mở (truyền tống trận của thế giới): màn đen ngay, đặt nhân vật, chờ các vùng
        /// quanh chỗ tới nạp xong, rồi hiện lại ngay. <paramref name="arrived"/> chạy lúc hình vừa hiện lại.
        /// </summary>
        internal static void Jump(PlayerController hero, Vector2 to, System.Action arrived = null)
        {
            if (travelling || hero == null)
                return;
            travelling = true;
            EnsureCurtain();
            runner.StartCoroutine(JumpTo(hero, to, arrived));
        }

        private static IEnumerator JumpTo(PlayerController hero, Vector2 to, System.Action arrived)
        {
            bool could = hero.enabled;
            hero.enabled = false;
            Black(true);
            yield return null;
            hero.TeleportTo(to);
            if (WorldStreamer.Active != null)
                while (!WorldStreamer.Active.PrepareAt(to))
                    yield return null;
            yield return Settle();
            if (hero != null)
                hero.enabled = could;
            Black(false);
            travelling = false;
            arrived?.Invoke();
        }

        /// <summary>Hai khung hình cho camera, hình nhân vật và nền mới kịp đặt theo chỗ tới trước khi bỏ màn đen.</summary>
        private static IEnumerator Settle()
        {
            yield return null;
            yield return null;
        }

        private static IEnumerator Go(PlayerController hero, string scene, string gate)
        {
            hero.enabled = false;
            Black(true);
            yield return null;      // một khung đen trước khi nạp (nạp scene làm đứng hình)
            Scene here = SceneManager.GetActiveScene();
            if (scene == here.name)
            {
                CongChuyenCanh target = Find(gate, here);
                if (target == null)
                {
                    Debug.LogError($"[Cổng] Không thấy cổng {gate} trong scene {scene}.");
                }
                else
                {
                    target.Receive();
                    // thế giới mở: chờ nạp xong các vùng quanh chỗ tới (va chạm), camera kịp theo nhân vật. Tên vùng mới
                    // do WorldStreamer báo
                    if (WorldStreamer.Active != null)
                        while (!WorldStreamer.Active.PrepareAt(target.arrive))
                            yield return null;
                }
                if (hero != null)
                    hero.enabled = true;
            }
            else
            {
                var sky = FindAnyObjectByType<DayNightCycle>();
                pendingHour = sky != null ? sky.Hour : -1f;
                pendingGate = gate;
                AsyncOperation op = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
                if (op == null)
                {
                    Debug.LogError($"[Cổng] Không nạp được scene {scene}: có trong Build Settings chưa?");
                    pendingGate = null;
                    if (hero != null)
                        hero.enabled = true;
                }
                else
                {
                    while (!op.isDone)
                        yield return null;
                    yield return null;
                    while (WorldStreamer.Active != null && !WorldStreamer.Active.Ready)
                        yield return null;
                    // vào thế giới thì WorldStreamer báo tên vùng; vào tông môn thì báo tên chỗ tới
                    CongChuyenCanh target = Find(gate, SceneManager.GetActiveScene());
                    if (target != null && WorldStreamer.Active == null)
                        GameHud.Notice(target.title);
                }
            }
            yield return Settle();
            Black(false);
            travelling = false;
        }

        /// <summary>Bật, tắt màn đen tức thì (không mờ dần).</summary>
        private static void Black(bool on)
        {
            curtain.alpha = on ? 1f : 0f;
            curtain.blocksRaycasts = on;
        }

        /// <summary>Màn tối phủ cả màn hình, sống qua mọi lần nạp scene; giữ luôn coroutine chuyển cảnh.</summary>
        private static void EnsureCurtain()
        {
            if (curtain != null)
                return;
            var root = new GameObject(CurtainName, typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            DontDestroyOnLoad(root);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var black = new GameObject("Đen", typeof(RectTransform), typeof(Image));
            black.transform.SetParent(root.transform, false);
            var rect = (RectTransform)black.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            black.GetComponent<Image>().color = Color.black;
            curtain = root.GetComponent<CanvasGroup>();
            curtain.alpha = 0f;
            curtain.interactable = false;
            curtain.blocksRaycasts = false;
            runner = root.AddComponent<Runner>();
        }

        /// <summary>Chạy coroutine chuyển cảnh trên màn tối (không bị huỷ khi đổi scene).</summary>
        private sealed class Runner : MonoBehaviour
        {
        }

        /// <summary>
        /// Hình của cổng: quầng sáng nằm trên đất phủ khung, vài dải sáng đứng ở mép ngoài khung, phía bước vào (màn của
        /// đại trận) chập chờn, đốm sáng bay lên; ban đêm sáng hơn. Đặt khi nền của vùng chứa cổng đã nạp (cần
        /// độ cao mặt đất), đặt lại khi vùng nạp lại.
        /// </summary>
        private sealed class Veil
        {
            private const int Motes = 6;
            private readonly CongChuyenCanh gate;
            private readonly SpriteRenderer pool;
            private readonly SpriteRenderer[] beams;
            private readonly SpriteRenderer[] motes = new SpriteRenderer[Motes];
            private readonly Vector3[] beamBase;
            private readonly float seed;
            private TongMonBackdrop placedOn;
            private DayNightCycle sky;
            private bool dressed;

            public Veil(CongChuyenCanh owner)
            {
                gate = owner;
                seed = Mathf.Repeat((owner.id ?? "").Length * 1.37f + owner.area.center.x * 0.11f, 10f);
                pool = NewSprite("Quầng trận môn");
                int n = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(owner.area.width, owner.area.height) / 1.3f), 3, 6);
                beams = new SpriteRenderer[n];
                beamBase = new Vector3[n];
                for (int i = 0; i < n; i++)
                    beams[i] = NewSprite("Màn sáng");
                for (int i = 0; i < Motes; i++)
                    motes[i] = NewSprite("Đốm sáng");
                Show(false);
            }

            private SpriteRenderer NewSprite(string label)
            {
                var go = new GameObject(label);
                go.transform.SetParent(gate.transform, false);
                var image = go.AddComponent<SpriteRenderer>();
                image.sprite = AmbienceSprites.SoftDot;
                return image;
            }

            /// <summary>Vật liệu phát sáng của truyền tống trận và thứ tự vẽ ngay sau nhân vật; lấy lúc đặt hình, khi
            /// các vùng và nhân vật đã nạp.</summary>
            private void Dress()
            {
                if (dressed)
                    return;
                dressed = true;
                Material glow = null;
                var array = UnityEngine.Object.FindAnyObjectByType<TruyenTongTran>();
                if (array != null)
                    glow = array.Glow;
                if (glow == null)
                    glow = new Material(Shader.Find("Sprites/Default"));
                SpriteRenderer hero = TongMonView.Active != null && TongMonView.Active.Hero != null
                    ? TongMonView.Active.Hero.GetComponent<SpriteRenderer>()
                    : null;
                int order = hero != null ? hero.sortingOrder - 1 : 0;
                int layer = hero != null ? hero.sortingLayerID : 0;
                foreach (SpriteRenderer image in All())
                {
                    image.sharedMaterial = glow;
                    image.sortingLayerID = layer;
                    image.sortingOrder = order;
                }
            }

            private IEnumerable<SpriteRenderer> All()
            {
                yield return pool;
                foreach (SpriteRenderer b in beams)
                    yield return b;
                foreach (SpriteRenderer m in motes)
                    yield return m;
            }

            private void Show(bool on)
            {
                foreach (SpriteRenderer image in All())
                    image.enabled = on;
            }

            /// <summary>Đặt hình theo mặt đất của nền đang nạp.</summary>
            private void Place(TongMonBackdrop ground)
            {
                Dress();
                placedOn = ground;
                Rect a = gate.area;
                Vector2 mid = a.center;
                // quầng nằm trên đất, phủ khung rộng thêm một chút
                pool.transform.SetPositionAndRotation(
                    TongMonView.ToView(mid, WorldGround.HeightAt(mid) + 0.06f) + new Vector3(0f, 0f, -0.03f),
                    TongMonView.GroundRotation * Quaternion.Euler(90f, 0f, 0f));
                pool.transform.localScale = new Vector3(a.width * 1.6f + 1f, a.height * 1.6f + 1f, 1f);
                // dải sáng đứng dọc mép khung phía kết giới, vuông góc với hướng bước vào
                Vector2 into = gate.Into;
                Vector2 side = new Vector2(-into.y, into.x);
                float halfDepth = 0.5f * Mathf.Abs(Vector2.Dot(new Vector2(a.width, a.height), new Vector2(
                    Mathf.Abs(into.x), Mathf.Abs(into.y))));
                float halfSpan = 0.5f * Mathf.Abs(Vector2.Dot(new Vector2(a.width, a.height), new Vector2(
                    Mathf.Abs(side.x), Mathf.Abs(side.y))));
                for (int i = 0; i < beams.Length; i++)
                {
                    float t = beams.Length == 1 ? 0f : (float)i / (beams.Length - 1) * 2f - 1f;
                    Vector2 p = mid + into * halfDepth + side * (t * halfSpan);
                    beamBase[i] = TongMonView.ToView(p, WorldGround.HeightAt(p)) + new Vector3(0f, 0f, -0.5f);
                }
            }

            public void Tick(Vector2 feet)
            {
                Vector2 mid = gate.area.center;
                if ((feet - mid).sqrMagnitude > 90f * 90f)
                    return;
                TongMonBackdrop ground = WorldGround.At(mid);
                bool ready = ground != null && ground.DistanceTo(mid) <= 0f;
                if (!ready)
                {
                    if (placedOn != null)
                    {
                        placedOn = null;
                        Show(false);
                    }
                    return;
                }
                if (ground != placedOn)
                {
                    Place(ground);
                    Show(true);
                }
                if (sky == null)
                    sky = UnityEngine.Object.FindAnyObjectByType<DayNightCycle>();
                float night = sky != null ? sky.Darkness : 0f;
                float time = Time.time + seed;
                float strength = Mathf.Lerp(0.45f, 0.9f, night);
                float breath = 0.8f + 0.2f * Mathf.Sin(time * 1.7f);
                pool.color = new Color(VeilColor.r, VeilColor.g, VeilColor.b, 0.32f * strength * breath);
                // cỏ rạp quanh chân màn sáng
                for (int i = 0; i < beamBase.Length; i++)
                    WorldSun.Tread(beamBase[i] + new Vector3(0f, 0f, 0.5f), 1.2f, false);
                for (int i = 0; i < beams.Length; i++)
                {
                    float flicker = 0.65f + 0.35f * Mathf.Sin(time * 2.3f + i * 1.9f);
                    float height = 2.4f + 0.5f * Mathf.Sin(time * 0.9f + i * 2.7f);
                    beams[i].transform.SetPositionAndRotation(beamBase[i] + new Vector3(0f, height * 0.5f, 0f),
                        Quaternion.identity);
                    beams[i].transform.localScale = new Vector3(0.9f, height, 1f);
                    beams[i].color = new Color(VeilColor.r, VeilColor.g, VeilColor.b, 0.38f * strength * flicker);
                }
                // màn sáng hắt lên đất và người đứng gần
                if (night > 0f)
                    WorldSun.Shine((beamBase[0] + beamBase[beamBase.Length - 1]) * 0.5f + new Vector3(0f, 1.1f, 0f), VeilColor,
                        2f * breath, 4f, 0.8f);
                // đốm sáng bay lên dọc màn rồi tan
                for (int i = 0; i < Motes; i++)
                {
                    float t = Mathf.Repeat(time * 0.28f + (float)i / Motes, 1f);
                    Vector3 from = beamBase[i % beamBase.Length];
                    float x = Mathf.Sin(seed * 3.1f + i * 2.2f + t * 3f) * 0.35f;
                    motes[i].transform.SetPositionAndRotation(from + new Vector3(x, 0.2f + t * 2.8f, -0.05f),
                        Quaternion.identity);
                    motes[i].transform.localScale = Vector3.one * Mathf.Lerp(0.16f, 0.07f, t);
                    motes[i].color = new Color(VeilColor.r, VeilColor.g, VeilColor.b,
                        Mathf.Sin(t * Mathf.PI) * Mathf.Min(1f, strength * 1.6f));
                }
            }
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 1f, 0.9f, 0.8f);
            Gizmos.DrawWireCube(new Vector3(area.center.x, area.center.y, 0f), new Vector3(area.width, area.height, 0f));
            Gizmos.DrawWireSphere(new Vector3(arrive.x, arrive.y, 0f), 0.4f);
            Vector2 c = area.center;
            Gizmos.DrawLine(new Vector3(c.x, c.y, 0f), new Vector3(c.x + Into.x * 2f, c.y + Into.y * 2f, 0f));
        }
    }
}
