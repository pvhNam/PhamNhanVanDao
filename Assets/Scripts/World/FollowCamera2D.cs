using UnityEngine;

namespace PhamNhanVanDao.World
{
    [RequireComponent(typeof(Camera))]
    public sealed class FollowCamera2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Rect bounds = new Rect(-42f, -32f, 84f, 64f);
        [SerializeField] private Vector2 offset;

        private Camera view;

        private void Awake()
        {
            view = GetComponent<Camera>();
        }

        private void LateUpdate()
        {
            float halfHeight = view.orthographicSize;
            float halfWidth = halfHeight * view.aspect;
            Vector2 center = (Vector2)target.position + offset;
            transform.position = new Vector3(
                ClampToMap(center.x, bounds.xMin, bounds.xMax, halfWidth),
                ClampToMap(center.y, bounds.yMin, bounds.yMax, halfHeight),
                transform.position.z);
        }

        private static float ClampToMap(float center, float min, float max, float extent)
        {
            return extent * 2f >= max - min
                ? (min + max) * 0.5f
                : Mathf.Clamp(center, min + extent, max - extent);
        }
    }
}
