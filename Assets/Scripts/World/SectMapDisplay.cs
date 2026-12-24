using System.Collections.Generic;
using PhamNhanVanDao.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Bản đồ góc và bản đồ lớn (phím M) của tông môn và của thế giới mở: dấu nhân vật, truyền tống trận (bấm hoặc phím
    /// số để dịch chuyển), cổng ra vào. Ngoài thế giới, <see cref="WorldMap"/> cùng object thêm sương mờ, tên vùng và
    /// danh sách trận theo dữ liệu; bản đồ góc chỉ hiện một khung <see cref="minimapSpan"/> mét quanh nhân vật.
    /// </summary>
    public sealed class SectMapDisplay : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Rect mapBounds;
        [SerializeField] private GameObject minimap;
        [SerializeField] private GameObject fullMap;
        [SerializeField] private RectTransform minimapMarker;
        [SerializeField] private RectTransform fullMapMarker;

        [Header("Truyền tống trận")]
        [Tooltip("A click on the full map picks the teleport array nearest to it, if one is this close (world units).")]
        [SerializeField, Min(1f)] private float pickDistance = 10f;
        [Tooltip("0: bản đồ góc hiện cả ảnh (tông môn). Lớn hơn 0: chỉ hiện khung rộng chừng này mét quanh nhân vật " +
                 "(thế giới mở).")]
        [SerializeField, Min(0f)] private float minimapSpan;

        private static readonly Color ArrayColor = new Color(0.45f, 1f, 0.9f, 1f);
        private static readonly Color GateColor = new Color(1f, 0.8f, 0.32f, 1f);
        private static readonly Color SleepColor = new Color(0.7f, 0.76f, 0.78f, 0.75f);
        private static readonly Color Cream = new Color(0.953f, 0.902f, 0.773f, 1f);
        // Districts can initialize before or after the pixel plan replaces the original.
        internal const string MapPictureName = "TongMon_Map";
        private const string PixelPlanName = "SectPlan";

        private InputAction toggleMap;
        private InputAction click;
        private InputAction pickByNumber;
        private bool restorePlayerControls;
        private CanvasGroup cinematicFade;
        private readonly List<RectTransform> arrayMarkers = new List<RectTransform>();
        private readonly List<RectTransform> gateMarkers = new List<RectTransform>();
        private readonly List<RawImage> minimapLayers = new List<RawImage>();
        private Text hint;

        /// <summary>The corner minimap panel (hidden while the full map is open).</summary>
        public GameObject Minimap => minimap;
        internal Texture MapTexture => minimapMarker && minimapMarker.parent.TryGetComponent(out RawImage map)
            ? map.texture : null;

        /// <summary>The world area the map pictures cover.</summary>
        public Rect MapBounds => mapBounds;

        /// <summary>Ảnh bản đồ lớn (dấu, chữ trên bản đồ là con của ảnh này).</summary>
        internal RawImage FullPicture => fullMapMarker.parent != null ? fullMapMarker.parent.GetComponent<RawImage>() : null;

        /// <summary>Ảnh bản đồ góc.</summary>
        internal RawImage MinimapPicture =>
            minimapMarker.parent != null ? minimapMarker.parent.GetComponent<RawImage>() : null;

        /// <summary>Phông chữ của giao diện bản đồ.</summary>
        internal Font LabelFont
        {
            get
            {
                Text sample = fullMap.GetComponentInChildren<Text>(true);
                if (sample == null && minimap != null)
                    sample = minimap.GetComponentInChildren<Text>(true);
                return sample != null ? sample.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
        }

        /// <summary>Một lớp phủ kín ảnh bản đồ góc (sương mờ), luôn hiện đúng khung bản đồ góc đang hiện.</summary>
        internal void AddMinimapLayer(RawImage layer)
        {
            if (layer != null && !minimapLayers.Contains(layer))
                minimapLayers.Add(layer);
        }

        private void Awake()
        {
            // text snapped to whole screen pixels stays sharp at any window size
            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
                canvas.pixelPerfect = true;

            toggleMap = new InputAction("Toggle map", InputActionType.Button, "<Keyboard>/m");
            toggleMap.performed += OnToggleMap;
            click = new InputAction("Map click", InputActionType.Button, "<Mouse>/leftButton");
            click.performed += OnMapClick;
            pickByNumber = new InputAction("Teleport by number", InputActionType.Button);
            for (int i = 1; i <= 9; i++)
            {
                pickByNumber.AddBinding("<Keyboard>/" + i);
                pickByNumber.AddBinding("<Keyboard>/numpad" + i);
            }
            pickByNumber.performed += OnNumber;
        }

        private void Start()
        {
            if (gameObject.scene.name != PeakTraining.Home || !player || !TongMonView.Active) return;
            Texture2D plan = Resources.Load<Texture2D>("SkillTrial/PixelFX/"+PixelPlanName);
            if (plan)
            {
                ShowPlan(minimapMarker, plan);
                ShowPlan(fullMapMarker, plan);
            }
            var order = new GameObject("Thanh Huyền Tông • Các phong").AddComponent<SectPeaks>();
            order.Setup(player,this);
        }

        private static void ShowPlan(RectTransform marker, Texture2D plan)
        {
            if (!marker.parent.TryGetComponent(out RawImage map) || !map.texture || map.texture.name != MapPictureName) return;
            map.texture = plan;
        }

        private void OnEnable()
        {
            toggleMap.Enable();
            click.Enable();
            pickByNumber.Enable();
            UpdateMarkers();
        }

        private void OnDisable()
        {
            if(cinematicFade) cinematicFade.alpha=1;
            toggleMap.Disable();
            click.Disable();
            pickByNumber.Disable();
            if (fullMap && fullMap.activeSelf && player && minimap)
                SetMapOpen(false);
        }

        private void OnDestroy()
        {
            toggleMap.Dispose();
            click.Dispose();
            pickByNumber.Dispose();
        }

        private void LateUpdate()
        {
            UpdateMarkers();
            // Keep the minimap active. Its active state also gates the journal
            // and inventory shortcuts. The clock inherits the same fade.
            bool hide=player && player.Actions?.Combat.ScrollCinematic==true;
            if(hide && !cinematicFade)cinematicFade=minimap.AddComponent<CanvasGroup>();
            if(cinematicFade) cinematicFade.alpha=Mathf.MoveTowards(cinematicFade.alpha,hide?0:1,Time.unscaledDeltaTime*10);
        }

        private void OnToggleMap(InputAction.CallbackContext context)
        {
            // đang nói chuyện thì không mở bản đồ đè lên hộp thoại
            if (!fullMap.activeSelf && Interaction.DialogueBox.IsOpen)
                return;
            SetMapOpen(!fullMap.activeSelf);
        }

        private void SetMapOpen(bool open)
        {
            if (open)
            {
                restorePlayerControls = player.enabled;
                player.enabled = false;
                ShowArrays();
            }
            else if (restorePlayerControls)
            {
                player.enabled = true;
                restorePlayerControls = false;
            }

            minimap.SetActive(!open);
            fullMap.SetActive(open);
        }

        private void UpdateMarkers()
        {
            Vector2 at = player.transform.position;
            minimapMarker.anchorMin = minimapMarker.anchorMax = MinimapPoint(at);
            fullMapMarker.anchorMin = fullMapMarker.anchorMax = Normalized(at);
            minimapMarker.anchoredPosition = fullMapMarker.anchoredPosition = Vector2.zero;
        }

        /// <summary>
        /// Chỗ của <paramref name="world"/> trên bản đồ góc. Khi có <see cref="minimapSpan"/>: dời khung ảnh bản đồ góc
        /// theo nhân vật (giữ trong ảnh), lớp phủ dời theo.
        /// </summary>
        private Vector2 MinimapPoint(Vector2 world)
        {
            RawImage picture = minimapSpan > 0f ? MinimapPicture : null;
            if (picture == null)
                return Normalized(world);
            Rect area = picture.rectTransform.rect;
            float w = Mathf.Min(minimapSpan, mapBounds.width);
            float h = Mathf.Min(w * area.height / Mathf.Max(1f, area.width), mapBounds.height);
            var min = new Vector2(Mathf.Clamp(world.x - w * 0.5f, mapBounds.xMin, mapBounds.xMax - w),
                                  Mathf.Clamp(world.y - h * 0.5f, mapBounds.yMin, mapBounds.yMax - h));
            var view = new Rect((min.x - mapBounds.xMin) / mapBounds.width, (min.y - mapBounds.yMin) / mapBounds.height,
                                w / mapBounds.width, h / mapBounds.height);
            picture.uvRect = view;
            foreach (RawImage layer in minimapLayers)
                if (layer != null)
                    layer.uvRect = view;
            return new Vector2((world.x - min.x) / w, (world.y - min.y) / h);
        }

        private Vector2 Normalized(Vector2 world)
        {
            return new Vector2(Mathf.InverseLerp(mapBounds.xMin, mapBounds.xMax, world.x),
                               Mathf.InverseLerp(mapBounds.yMin, mapBounds.yMax, world.y));
        }

        // ------------------------------------------------------------------ map labels

        /// <summary>A district name written on the Thanh Huyền Tông map (only when the full map shows that picture).</summary>
        internal void AddOverviewLabel(string name, Vector2 position, Font font)
        {
            if (!fullMapMarker.parent.TryGetComponent(out RawImage overview) ||
                overview.texture == null || (overview.texture.name != MapPictureName && overview.texture.name != PixelPlanName))
                return;

            var item = new GameObject(name, typeof(RectTransform), typeof(PhamNhanVanDao.UI.CrispLabel), typeof(Outline));
            var rect = (RectTransform)item.transform;
            rect.SetParent(overview.transform, false);
            rect.SetSiblingIndex(fullMapMarker.GetSiblingIndex());
            rect.anchorMin = rect.anchorMax = Normalized(position);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(155f, 18f);
            var label = item.GetComponent<Text>();
            label.font = font;
            label.text = name;
            label.fontSize = 12;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            label.color = new Color32(249, 237, 205, 255);
            var outline = item.GetComponent<Outline>();
            outline.effectColor = new Color32(39, 34, 25, 230);
            outline.effectDistance = new Vector2(1f, -1f);
        }

        // ------------------------------------------------------------------ teleport arrays

        /// <summary>Một truyền tống trận trên bản đồ lớn.</summary>
        internal struct Spot
        {
            /// <summary>Tên ghi cạnh vòng sáng.</summary>
            public string Name;
            /// <summary>Chỗ đứng khi tới (mặt bằng).</summary>
            public Vector2 At;
            /// <summary>Dịch chuyển tới được: trận của tông môn, hoặc trận ngoài thế giới đã kích hoạt.</summary>
            public bool Ready;
            /// <summary>Mã trận ngoài thế giới; rỗng ở tông môn.</summary>
            public string Id;
            /// <summary>Trận đang có trong scene (ở tông môn); ngoài thế giới tìm theo mã vì vùng có thể chưa nạp.</summary>
            public TruyenTongTran Array;
        }

        private readonly List<Spot> spots = new List<Spot>();
        private readonly List<Spot> readySpots = new List<Spot>();

        /// <summary>Bản đồ thế giới mở cùng scene (sương mờ, trận theo dữ liệu), hoặc null ở tông môn.</summary>
        private WorldMap World =>
            WorldMap.Active != null && WorldMap.Active.gameObject.scene == gameObject.scene ? WorldMap.Active : null;

        private void CollectSpots()
        {
            spots.Clear();
            WorldMap world = World;
            if (world != null)
                world.CollectArrays(spots);
            else
                foreach (TruyenTongTran array in TruyenTongTran.All)
                    spots.Add(new Spot { Name = array.DisplayName, At = array.ArrivalPoint, Ready = true, Array = array });
            readySpots.Clear();
            foreach (Spot spot in spots)
                if (spot.Ready)
                    readySpots.Add(spot);
        }

        private void OnMapClick(InputAction.CallbackContext context)
        {
            if (!fullMap.activeSelf || Mouse.current == null || !(fullMapMarker.parent is RectTransform area))
                return;
            var canvas = GetComponentInParent<Canvas>();
            Camera eye = canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, Mouse.current.position.ReadValue(), eye, out Vector2 local))
                return;
            Rect r = area.rect;
            var n = new Vector2((local.x - r.xMin) / r.width, (local.y - r.yMin) / r.height);
            if (n.x < 0f || n.x > 1f || n.y < 0f || n.y > 1f)
                return;
            var world = new Vector2(Mathf.Lerp(mapBounds.xMin, mapBounds.xMax, n.x), Mathf.Lerp(mapBounds.yMin, mapBounds.yMax, n.y));

            int best = -1;
            float bestDistance = pickDistance;
            for (int i = 0; i < spots.Count; i++)
            {
                float d = Vector2.Distance(spots[i].At, world);
                if (d < bestDistance)
                {
                    best = i;
                    bestDistance = d;
                }
            }
            if (best >= 0 && spots[best].Ready)
                TeleportTo(spots[best]);
            else if (hint != null)
                hint.text = best >= 0
                    ? spots[best].Name + ": trận chưa kích hoạt — tới đứng lên trận một lần"
                    : "Chưa có truyền tống trận ở đó — bấm gần một vòng sáng trên bản đồ";
        }

        private void OnNumber(InputAction.CallbackContext context)
        {
            if (!fullMap.activeSelf || context.control == null)
                return;
            string key = context.control.name.Replace("numpad", "");
            if (!int.TryParse(key, out int number))
                return;
            if (number >= 1 && number <= readySpots.Count)
                TeleportTo(readySpots[number - 1]);
        }

        private void TeleportTo(Spot spot)
        {
            TruyenTongTran from = Nearest(player.transform.position, 2.5f);
            if (from != null)
                from.Flash();
            SetMapOpen(false);
            if (World != null)
            {
                // thế giới mở: vùng của trận có thể chưa nạp; màn đen ngay, nạp xong thì hiện ngay ở trận
                string id = spot.Id;
                CongChuyenCanh.Jump(player, spot.At, () => FlashArray(id));
                return;
            }
            player.TeleportTo(spot.At);
            if (spot.Array != null)
                spot.Array.Flash();
            UpdateMarkers();
        }

        private static void FlashArray(string id)
        {
            foreach (TruyenTongTran array in TruyenTongTran.All)
                if (array.Id == id)
                    array.Flash();
        }

        private static TruyenTongTran Nearest(Vector2 point, float within)
        {
            TruyenTongTran best = null;
            foreach (TruyenTongTran array in TruyenTongTran.All)
            {
                float d = Vector2.Distance(array.transform.position, point);
                if (d < within)
                {
                    best = array;
                    within = d;
                }
            }
            return best;
        }

        /// <summary>
        /// Cổng ra vào trên bản đồ lớn: vòng vàng nhỏ, nhãn bên cạnh ghi cổng dẫn đi đâu (cổng tông môn → vùng của thế
        /// giới), để người chơi thấy tông môn nối với thế giới ở đâu. Nhãn nằm ngang vòng, về phía trong bản đồ: cổng ở mép
        /// tây thì nhãn bên phải, còn lại bên trái (bên phải Cổng Tạp Dịch là nhãn truyền tống trận cùng tên).
        /// </summary>
        private void ShowGates(RectTransform area, Font font)
        {
            int shown = 0;
            foreach (CongChuyenCanh gate in CongChuyenCanh.All)
            {
                Vector2 at = gate.MapPoint;
                if (gate.gameObject.scene != gameObject.scene || !mapBounds.Contains(at))
                    continue;
                if (shown >= gateMarkers.Count)
                {
                    var marker = new GameObject("Cổng (bản đồ)", typeof(RectTransform)).GetComponent<RectTransform>();
                    marker.SetParent(area, false);
                    marker.sizeDelta = new Vector2(16f, 16f);
                    var ring = marker.gameObject.AddComponent<Image>();
                    ring.sprite = AmbienceSprites.Ring;
                    ring.color = GateColor;
                    ring.raycastTarget = false;
                    var label = new GameObject("Tên", typeof(RectTransform)).GetComponent<RectTransform>();
                    label.SetParent(marker, false);
                    label.sizeDelta = new Vector2(240f, 20f);
                    var text = label.gameObject.AddComponent<Text>();
                    text.font = font;
                    text.fontSize = 14;
                    text.fontStyle = FontStyle.Bold;
                    text.color = GateColor;
                    text.raycastTarget = false;
                    label.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.85f);
                    gateMarkers.Add(marker);
                }
                RectTransform m = gateMarkers[shown++];
                m.gameObject.SetActive(true);
                m.anchorMin = m.anchorMax = Normalized(at);
                m.anchoredPosition = Vector2.zero;
                bool right = at.x < mapBounds.center.x - mapBounds.width * 0.25f;
                Text caption = m.GetComponentInChildren<Text>();
                var tag = (RectTransform)caption.transform;
                tag.anchorMin = tag.anchorMax = new Vector2(right ? 1f : 0f, 0.5f);
                tag.pivot = new Vector2(right ? 0f : 1f, 0.5f);
                tag.anchoredPosition = new Vector2(right ? 3f : -3f, 0f);
                caption.alignment = right ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
                caption.text = gate.MapLabel;
                m.SetAsLastSibling();
            }
            for (int i = shown; i < gateMarkers.Count; i++)
                gateMarkers[i].gameObject.SetActive(false);
        }

        /// <summary>
        /// Vòng sáng và tên đánh số trên bản đồ lớn cho mỗi truyền tống trận dịch chuyển tới được; ngoài thế giới, trận
        /// đã thấy mà chưa kích hoạt hiện vòng mờ, không số.
        /// </summary>
        private void ShowArrays()
        {
            if (!(fullMapMarker.parent is RectTransform area))
                return;
            WorldMap world = World;
            if (world != null)
                world.Refresh();
            CollectSpots();
            Font font = LabelFont;

            int number = 0;
            for (int i = 0; i < spots.Count; i++)
            {
                if (i >= arrayMarkers.Count)
                {
                    var marker = new GameObject("Truyền tống trận (bản đồ)", typeof(RectTransform)).GetComponent<RectTransform>();
                    marker.SetParent(area, false);
                    marker.sizeDelta = new Vector2(26f, 26f);
                    var ring = marker.gameObject.AddComponent<Image>();
                    ring.sprite = world == null ? AmbienceSprites.FlagSeal : AmbienceSprites.Ring;
                    ring.color = ArrayColor;
                    ring.raycastTarget = false;
                    var label = new GameObject("Tên", typeof(RectTransform)).GetComponent<RectTransform>();
                    label.SetParent(marker, false);
                    label.anchorMin = label.anchorMax = new Vector2(0.5f, 0f);
                    label.pivot = new Vector2(0.5f, 1f);
                    label.anchoredPosition = new Vector2(0f, -1f);
                    label.sizeDelta = new Vector2(260f, 22f);
                    var text = label.gameObject.AddComponent<PhamNhanVanDao.UI.CrispLabel>();
                    text.font = font;
                    text.fontSize = 15;
                    text.fontStyle = FontStyle.Bold;
                    text.alignment = TextAnchor.UpperCenter;
                    text.raycastTarget = false;
                    label.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.85f);
                    arrayMarkers.Add(marker);
                }
                Spot spot = spots[i];
                RectTransform m = arrayMarkers[i];
                m.gameObject.SetActive(true);
                m.anchorMin = m.anchorMax = Normalized(spot.At);
                m.anchoredPosition = Vector2.zero;
                m.sizeDelta = spot.Ready ? new Vector2(26f, 26f) : new Vector2(20f, 20f);
                m.GetComponent<Image>().color = spot.Ready ? ArrayColor : SleepColor;
                Text caption = m.GetComponentInChildren<Text>();
                caption.text = spot.Ready ? ++number + ". " + spot.Name : spot.Name + " (chưa kích hoạt)";
                caption.color = spot.Ready ? Cream : SleepColor;
                caption.fontSize = spot.Ready ? 15 : 13;
                m.SetAsLastSibling();
            }
            for (int i = spots.Count; i < arrayMarkers.Count; i++)
                arrayMarkers[i].gameObject.SetActive(false);
            ShowGates(area, font);
            fullMapMarker.SetAsLastSibling();

            if (spots.Count == 0 && world == null)
                return;
            if (hint == null)
            {
                var rect = new GameObject("Hướng dẫn truyền tống", typeof(RectTransform)).GetComponent<RectTransform>();
                rect.SetParent(area, false);
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2(0f, 31f);
                rect.sizeDelta = new Vector2(0f, 26f);
                hint = rect.gameObject.AddComponent<PhamNhanVanDao.UI.CrispLabel>();
                hint.font = font;
                hint.fontSize = 17;
                hint.resizeTextForBestFit = true;
                hint.resizeTextMinSize = 12;
                hint.resizeTextMaxSize = 17;
                hint.fontStyle = FontStyle.Bold;
                hint.alignment = TextAnchor.MiddleCenter;
                hint.color = Cream;
                hint.raycastTarget = false;
                rect.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.9f);
            }
            hint.transform.SetAsLastSibling();
            if (readySpots.Count == 0)
                hint.text = "Đứng lên một truyền tống trận để kích hoạt, rồi dịch chuyển tới đó từ bản đồ này · M: đóng bản đồ";
            else if (world != null)
                hint.text = "Bấm vào trận đã kích hoạt hoặc phím 1–" + Mathf.Min(9, readySpots.Count) +
                            " để dịch chuyển · M: đóng bản đồ";
            else
                hint.text = "Bấm vào một truyền tống trận (vòng sáng) hoặc phím 1–" + Mathf.Min(9, readySpots.Count) +
                            " để dịch chuyển · Shift: khinh công · M: đóng bản đồ";
        }
    }
}
