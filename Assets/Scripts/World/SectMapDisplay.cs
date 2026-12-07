using PhamNhanVanDao.Player;
using UnityEngine;
using UnityEngine.InputSystem;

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

            toggleMap = new InputAction("Toggle map", InputActionType.Button, "<Keyboard>/m");
            toggleMap.performed += OnToggleMap;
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
    }
}
