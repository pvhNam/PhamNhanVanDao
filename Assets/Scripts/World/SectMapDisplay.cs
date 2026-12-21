using System.Collections.Generic;
using PhamNhanVanDao.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PhamNhanVanDao.World
{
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

        private static readonly Color ArrayColor = new Color(0.45f, 1f, 0.9f, 1f);
        private static readonly Color Cream = new Color(0.953f, 0.902f, 0.773f, 1f);
        /// <summary>The top-down render of Thanh Huyền Tông (Tools/Blender/tong_mon.py), which gets the district names.</summary>
        internal const string MapPictureName = "TongMon_Map";

        private InputAction toggleMap;
        private InputAction click;
        private InputAction pickByNumber;
        private bool restorePlayerControls;
        private CanvasGroup cinematicFade;
        private readonly List<RectTransform> arrayMarkers = new List<RectTransform>();
        private Text hint;

        /// <summary>The corner minimap panel (hidden while the full map is open).</summary>
        public GameObject Minimap => minimap;

        /// <summary>The world area the map pictures cover.</summary>
        public Rect MapBounds => mapBounds;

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
            Texture2D paths = Resources.Load<Texture2D>("SkillTrial/PixelFX/SectPlan");
            if (paths)
            {
                ShowPaths(minimapMarker, paths);
                ShowPaths(fullMapMarker, paths);
            }
            var order = new GameObject("Thanh Huyền Tông • Các phong").AddComponent<SectPeaks>();
            order.Setup(player,this);
        }

        private static void ShowPaths(RectTransform marker, Texture2D paths)
        {
            if (!marker.parent.TryGetComponent(out RawImage map) || !map.texture || map.texture.name != MapPictureName) return;
            var roads = new GameObject("Đường và võ đài", typeof(RawImage)).GetComponent<RawImage>();
            roads.texture = paths;
            roads.raycastTarget = false;
            var r = roads.rectTransform;
            r.SetParent(map.transform, false);
            r.SetAsFirstSibling();
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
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
            Vector2 worldPosition = Normalized(player.transform.position);
            minimapMarker.anchorMin = minimapMarker.anchorMax = worldPosition;
            fullMapMarker.anchorMin = fullMapMarker.anchorMax = worldPosition;
            minimapMarker.anchoredPosition = fullMapMarker.anchoredPosition = Vector2.zero;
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
                overview.texture == null || overview.texture.name != MapPictureName)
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

            TruyenTongTran best = null;
            float bestDistance = pickDistance;
            foreach (TruyenTongTran array in TruyenTongTran.All)
            {
                float d = Vector2.Distance(array.transform.position, world);
                if (d < bestDistance)
                {
                    best = array;
                    bestDistance = d;
                }
            }
            if (best != null)
                TeleportTo(best);
            else if (hint != null)
                hint.text = "Chưa có truyền tống trận ở đó — bấm gần một vòng sáng trên bản đồ";
        }

        private void OnNumber(InputAction.CallbackContext context)
        {
            if (!fullMap.activeSelf || context.control == null)
                return;
            string key = context.control.name.Replace("numpad", "");
            if (!int.TryParse(key, out int number))
                return;
            IReadOnlyList<TruyenTongTran> arrays = TruyenTongTran.All;
            if (number >= 1 && number <= arrays.Count)
                TeleportTo(arrays[number - 1]);
        }

        private void TeleportTo(TruyenTongTran array)
        {
            TruyenTongTran from = Nearest(player.transform.position, 2.5f);
            if (from != null)
                from.Flash();
            SetMapOpen(false);
            player.TeleportTo(array.ArrivalPoint);
            array.Flash();
            UpdateMarkers();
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

        /// <summary>A glowing ring and a numbered name on the full map for every teleport array.</summary>
        private void ShowArrays()
        {
            IReadOnlyList<TruyenTongTran> arrays = TruyenTongTran.All;
            if (!(fullMapMarker.parent is RectTransform area))
                return;
            Font font = null;
            Text sample = fullMap.GetComponentInChildren<Text>(true);
            if (sample == null && minimap != null)
                sample = minimap.GetComponentInChildren<Text>(true);
            font = sample != null ? sample.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            for (int i = 0; i < arrays.Count; i++)
            {
                if (i >= arrayMarkers.Count)
                {
                    var marker = new GameObject("Truyền tống trận (bản đồ)", typeof(RectTransform)).GetComponent<RectTransform>();
                    marker.SetParent(area, false);
                    marker.sizeDelta = new Vector2(26f, 26f);
                    var ring = marker.gameObject.AddComponent<Image>();
                    ring.sprite = AmbienceSprites.Ring;
                    ring.color = ArrayColor;
                    ring.raycastTarget = false;
                    var label = new GameObject("Tên", typeof(RectTransform)).GetComponent<RectTransform>();
                    label.SetParent(marker, false);
                    label.anchorMin = label.anchorMax = new Vector2(0.5f, 0f);
                    label.pivot = new Vector2(0.5f, 1f);
                    label.anchoredPosition = new Vector2(0f, -1f);
                    label.sizeDelta = new Vector2(220f, 22f);
                    var text = label.gameObject.AddComponent<PhamNhanVanDao.UI.CrispLabel>();
                    text.font = font;
                    text.fontSize = 15;
                    text.fontStyle = FontStyle.Bold;
                    text.alignment = TextAnchor.UpperCenter;
                    text.color = Cream;
                    text.raycastTarget = false;
                    label.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.85f);
                    arrayMarkers.Add(marker);
                }
                RectTransform m = arrayMarkers[i];
                m.gameObject.SetActive(true);
                m.anchorMin = m.anchorMax = Normalized(arrays[i].transform.position);
                m.anchoredPosition = Vector2.zero;
                m.GetComponentInChildren<Text>().text = (i + 1) + ". " + arrays[i].DisplayName;
                m.SetAsLastSibling();
            }
            for (int i = arrays.Count; i < arrayMarkers.Count; i++)
                arrayMarkers[i].gameObject.SetActive(false);
            fullMapMarker.SetAsLastSibling();

            if (arrays.Count == 0)
                return;
            if (hint == null)
            {
                var rect = new GameObject("Hướng dẫn truyền tống", typeof(RectTransform)).GetComponent<RectTransform>();
                rect.SetParent(area, false);
                rect.anchorMin = new Vector2(0f, 0f);
                rect.anchorMax = new Vector2(1f, 0f);
                rect.pivot = new Vector2(0.5f, 0f);
                rect.anchoredPosition = new Vector2(0f, 10f);
                rect.sizeDelta = new Vector2(0f, 26f);
                hint = rect.gameObject.AddComponent<PhamNhanVanDao.UI.CrispLabel>();
                hint.font = font;
                hint.fontSize = 17;
                hint.fontStyle = FontStyle.Bold;
                hint.alignment = TextAnchor.LowerCenter;
                hint.color = Cream;
                hint.raycastTarget = false;
                rect.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.9f);
            }
            hint.text = "Bấm vào một truyền tống trận (vòng sáng) hoặc phím 1–" + Mathf.Min(9, arrays.Count) +
                        " để dịch chuyển · Shift: khinh công · M: đóng bản đồ";
        }
    }
}
