using UnityEngine;
using UnityEngine.Rendering;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Cờ phướn: hangs the cloth (a separate Blender render) from the banner pole's crossbar when play starts and lets it
    /// sway in the wind. Pole and cloth sort together at the pole's foot.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class BannerSway : MonoBehaviour
    {
        [SerializeField] private Sprite cloth;
        [Tooltip("Where the cloth hangs from, above the pole's foot (screen units at scale 1).")]
        [SerializeField] private Vector2 attach = new Vector2(0.27f, 2.667f);
        [Tooltip("Height of the cloth's top edge above its own pivot (screen units).")]
        [SerializeField] private float clothTop = 2.035f;
        [SerializeField, Range(0f, 15f)] private float swayDegrees = 5f;
        [SerializeField, Min(0.05f)] private float swaySpeed = 1.2f;

        private Transform hinge;
        private float phase;

        public void Configure(Sprite clothSprite, Vector2 attachPoint, float clothTopHeight)
        {
            cloth = clothSprite;
            attach = attachPoint;
            clothTop = clothTopHeight;
        }

        private void Start()
        {
            if (cloth == null)
                return;
            var pole = GetComponent<SpriteRenderer>();
            var group = GetComponent<SortingGroup>();
            if (group == null)
            {
                group = gameObject.AddComponent<SortingGroup>();
                group.sortingLayerID = pole.sortingLayerID;
                group.sortingOrder = pole.sortingOrder;
                pole.sortingOrder = 0;
            }

            Vector3 s = transform.lossyScale;
            hinge = new GameObject("Vải cờ").transform;
            hinge.SetParent(transform, false);
            hinge.localPosition = new Vector3(attach.x / s.x, attach.y / s.y, 0f);
            var piece = new GameObject("Vải").AddComponent<SpriteRenderer>();
            piece.transform.SetParent(hinge, false);
            piece.transform.localPosition = new Vector3(0f, -clothTop, 0f);
            piece.sprite = cloth;
            piece.sharedMaterial = pole.sharedMaterial;
            piece.sortingLayerID = pole.sortingLayerID;
            piece.sortingOrder = pole.sortingOrder + 1;
            phase = transform.position.x * 0.37f + transform.position.y * 0.61f;
        }

        private void Update()
        {
            if (hinge == null)
                return;
            float t = Time.time * swaySpeed + phase;
            // a slow swing with a quicker flutter on top, and the cloth narrowing a little as it turns
            float angle = swayDegrees * (0.7f * Mathf.Sin(t) + 0.3f * Mathf.Sin(t * 2.7f + 1.1f));
            hinge.localRotation = Quaternion.Euler(0f, 0f, angle);
            hinge.localScale = new Vector3(1f - 0.06f * Mathf.Abs(Mathf.Sin(t * 1.6f)), 1f, 1f);
        }
    }
}
