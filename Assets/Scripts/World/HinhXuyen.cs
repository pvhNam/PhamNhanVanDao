using UnityEngine;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Bóng xuyên của một hình người: một bản sao của sprite, vẽ mờ một màu ở chỗ thân bị ảnh nền che (bờ dốc, đá,
    /// tường nằm trước), nhờ shader HinhXuyen chỉ vẽ ở chỗ độ sâu của nền gần camera hơn. Vật che đang mờ thì nền không
    /// ghi độ sâu, nên ở đó không có bóng xuyên. Gắn bằng <see cref="Attach"/>; dùng được cho nhân vật chính và sau này
    /// cho người chơi khác.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class HinhXuyen : MonoBehaviour
    {
        private static Material shared;

        private SpriteRenderer source;
        private SpriteRenderer image;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Unload() => shared = null;

        /// <summary>Gắn bóng xuyên làm con của sprite <paramref name="body"/>.</summary>
        public static HinhXuyen Attach(SpriteRenderer body)
        {
            if (shared == null)
            {
                Shader shader = Resources.Load<Shader>("HinhXuyen");
                if (shader == null)
                {
                    Debug.LogError("Thiếu shader Resources/HinhXuyen.");
                    return null;
                }
                shared = new Material(shader) { name = "Bóng xuyên" };
            }
            var go = new GameObject("Bóng xuyên");
            go.transform.SetParent(body.transform, false);
            var xuyen = go.AddComponent<HinhXuyen>();
            xuyen.source = body;
            xuyen.image = go.AddComponent<SpriteRenderer>();
            xuyen.image.sharedMaterial = shared;
            return xuyen;
        }

        private void LateUpdate()
        {
            if (source == null)
            {
                Destroy(gameObject);
                return;
            }
            image.enabled = source.enabled && source.sprite != null;
            if (!image.enabled)
                return;
            image.sprite = source.sprite;
            image.flipX = source.flipX;
            image.flipY = source.flipY;
            image.sortingLayerID = source.sortingLayerID;
            image.sortingOrder = source.sortingOrder + 1;
            image.color = new Color(1f, 1f, 1f, source.color.a);
        }
    }
}
