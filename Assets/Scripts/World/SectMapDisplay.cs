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

        private InputAction toggleMap;
        private bool restorePlayerControls;

        /// <summary>The corner minimap panel (hidden while the full map is open).</summary>
        public GameObject Minimap => minimap;

        private void Awake()
        {
            // text snapped to whole screen pixels stays sharp at any window size
            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
                canvas.pixelPerfect = true;

            Texture2D fortressOverview = Resources.Load<Texture2D>("Fortress/ThanhTriOverview");
            if (fortressOverview != null)
            {
                minimapMarker.parent.GetComponent<RawImage>().texture = fortressOverview;
                fullMapMarker.parent.GetComponent<RawImage>().texture = fortressOverview;
            }

            toggleMap = new InputAction("Toggle map", InputActionType.Button, "<Keyboard>/m");
            toggleMap.performed += OnToggleMap;
            if (Resources.Load<Texture2D>("Fortress/HouseMaterials") != null)
                AddArchitectureCredit();
        }

        private void OnEnable()
        {
            toggleMap.Enable();
            UpdateMarkers();
        }

        private void OnDisable()
        {
            toggleMap.Disable();
            if (fullMap.activeSelf)
                SetMapOpen(false);
        }

        private void OnDestroy()
        {
            toggleMap.Dispose();
        }

        private void LateUpdate()
        {
            UpdateMarkers();
        }

        private void OnToggleMap(InputAction.CallbackContext context)
        {
            SetMapOpen(!fullMap.activeSelf);
        }

        private void SetMapOpen(bool open)
        {
            if (open)
            {
                restorePlayerControls = player.enabled;
                player.enabled = false;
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
            Vector3 position = player.transform.position;
            var worldPosition = new Vector2(
                Mathf.InverseLerp(mapBounds.xMin, mapBounds.xMax, position.x),
                Mathf.InverseLerp(mapBounds.yMin, mapBounds.yMax, position.y));
            minimapMarker.anchorMin = minimapMarker.anchorMax = worldPosition;
            fullMapMarker.anchorMin = fullMapMarker.anchorMax = worldPosition;
            minimapMarker.anchoredPosition = fullMapMarker.anchoredPosition = Vector2.zero;
        }

        internal void AddOverviewLabel(string name, Vector2 position, Font font)
        {
            if (!fullMapMarker.parent.TryGetComponent(out RawImage overview) ||
                overview.texture == null || overview.texture.name != "ThanhTriOverview")
                return;

            var item = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline));
            var rect = (RectTransform)item.transform;
            rect.SetParent(overview.transform, false);
            rect.SetSiblingIndex(fullMapMarker.GetSiblingIndex());
            rect.anchorMin = rect.anchorMax = new Vector2(
                Mathf.InverseLerp(mapBounds.xMin, mapBounds.xMax, position.x),
                Mathf.InverseLerp(mapBounds.yMin, mapBounds.yMax, position.y));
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

        private void AddArchitectureCredit()
        {
            Transform panel = fullMapMarker.parent.parent;
            var title = panel.Find("Map title")?.GetComponent<Text>();
            if (title == null)
                return;

            var item = new GameObject("Nguồn mô hình nhà cổ", typeof(RectTransform), typeof(Text));
            var rect = (RectTransform)item.transform;
            rect.SetParent(panel, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 22f);
            rect.sizeDelta = new Vector2(690f, 22f);
            var credit = item.GetComponent<Text>();
            credit.font = title.font;
            credit.alignment = TextAnchor.MiddleCenter;
            credit.fontSize = 12;
            credit.color = new Color32(218, 206, 174, 255);
            credit.raycastTarget = false;
            credit.text = "Chinese Teahouse và Stilt House · Vinish.dev · CC BY 4.0 · Đã chỉnh tỷ lệ";
        }
    }
}
