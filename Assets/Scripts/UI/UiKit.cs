using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PhamNhanVanDao.UI
{
    /// <summary>
    /// Màu, hình bo góc và các hàm dựng khung, chữ dùng chung cho giao diện trong game. Cùng bảng màu với sổ bái sư
    /// (<c>SectPeaks</c>): nền mực xanh thẫm, viền vàng, điểm nhấn ngọc bích. Các hình (khung bo góc, vòng tròn, icon
    /// hướng dẫn) được vẽ bằng code nên không cần tệp ảnh.
    /// </summary>
    internal static class UiKit
    {
        internal static readonly Color Ink = new Color32(13, 30, 36, 255);
        internal static readonly Color Panel = new Color32(20, 44, 49, 255);
        internal static readonly Color Row = new Color32(31, 62, 66, 255);
        internal static readonly Color Jade = new Color32(31, 100, 93, 255);
        internal static readonly Color Gold = new Color32(252, 211, 135, 255);
        internal static readonly Color Paper = new Color32(245, 239, 217, 255);
        internal static readonly Color Muted = new Color32(178, 210, 200, 255);
        internal static readonly Color Blood = new Color32(214, 78, 62, 255);
        internal static readonly Color Qi = new Color32(86, 196, 210, 255);

        /// <summary>Nền thẻ: mực thẫm hơi trong để vẫn thấy cảnh phía sau.</summary>
        internal static readonly Color CardBack = new Color(Ink.r, Ink.g, Ink.b, 0.84f);
        internal static readonly Color CardHover = new Color(Row.r, Row.g, Row.b, 0.94f);

        /// <summary>Tên ảnh icon hướng dẫn trong một thư mục Resources (không có thì dùng icon vẽ sẵn).</summary>
        internal const string GuideIconResource = "HuongDan";

        private static readonly Dictionary<string, Sprite> sprites = new();
        private static Texture2D guideIcon;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget()
        {
            // project tắt nạp lại domain khi Play: bỏ hình của lần Play trước
            foreach (Sprite sprite in sprites.Values)
                if (sprite)
                {
                    Object.Destroy(sprite.texture);
                    Object.Destroy(sprite);
                }
            sprites.Clear();
            guideIcon = null;
        }

        // ------------------------------------------------------------------ khung

        /// <summary>Khung chữ nhật neo theo <paramref name="anchor"/> của cha, đặt ở <paramref name="position"/>.</summary>
        internal static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        /// <summary>Khung neo góc trên trái của cha, toạ độ tính từ góc đó xuống dưới (như trên giấy).</summary>
        internal static RectTransform TopLeft(string name, Transform parent, float x, float y, float width, float height) =>
            Rect(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(width, height));

        /// <summary>Khung con phủ kín cha.</summary>
        internal static RectTransform Covering(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        internal static Image Paint(RectTransform rect, Color color, bool catchClicks = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = catchClicks;
            return image;
        }

        /// <summary>Tô khung bằng hình bo góc bán kính <paramref name="radius"/> (co giãn không méo góc).</summary>
        internal static Image Rounded(RectTransform rect, int radius, Color color, bool catchClicks = false)
        {
            Image image = Paint(rect, color, catchClicks);
            image.sprite = RoundedSprite(radius, 0f);
            image.type = Image.Type.Sliced;
            return image;
        }

        /// <summary>Viền bo góc phủ kín <paramref name="parent"/>, nét dày <paramref name="stroke"/> điểm ảnh.</summary>
        internal static Image Border(Transform parent, int radius, Color color, float stroke = 1.6f)
        {
            Image image = Paint(Covering("Viền", parent), color);
            image.sprite = RoundedSprite(radius, stroke);
            image.type = Image.Type.Sliced;
            return image;
        }

        /// <summary>Hình tròn (đặc hoặc chỉ viền nếu <paramref name="stroke"/> &gt; 0) phủ kín khung.</summary>
        internal static Image Circle(RectTransform rect, Color color, float stroke = 0f, bool catchClicks = false)
        {
            Image image = Paint(rect, color, catchClicks);
            image.sprite = CircleSprite(stroke);
            return image;
        }

        internal static Text Label(Transform parent, float x, float y, float width, float height, string text, Font font, int size,
            Color color, TextAnchor align = TextAnchor.MiddleLeft, bool bold = false)
        {
            var label = TopLeft("Chữ", parent, x, y, width, height).gameObject.AddComponent<CrispLabel>();
            label.font = font;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.color = color;
            label.alignment = align;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            label.text = text;
            return label;
        }

        /// <summary>Bóng đổ nhẹ dưới chữ để đọc được trên nền cảnh.</summary>
        internal static T Shadowed<T>(T graphic, float distance = 1.2f, float alpha = 0.8f) where T : Graphic
        {
            var shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, alpha);
            shadow.effectDistance = new Vector2(distance, -distance);
            return graphic;
        }

        /// <summary>
        /// Nút phím nhỏ (ví dụ "Tab") đặt ở góc <paramref name="anchor"/> của cha, cách góc <paramref name="offset"/>.
        /// Rộng theo độ dài chữ.
        /// </summary>
        internal static RectTransform KeyCap(Transform parent, string key, Font font, Vector2 anchor, Vector2 offset,
            int size = 11, float height = 18f)
        {
            RectTransform cap = Rect("Phím " + key, parent, anchor, anchor, offset, new Vector2(height, height));
            Rounded(cap, 5, new Color(0f, 0f, 0f, 0.38f));
            Border(cap, 5, new Color(Muted.r, Muted.g, Muted.b, 0.45f), 1.2f);
            Text label = Label(cap, 0f, 0f, 10f, height, key, font, size, Paper, TextAnchor.MiddleCenter, bold: true);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            float width = Mathf.Max(height, Mathf.Ceil(label.preferredWidth) + 12f);
            cap.sizeDelta = new Vector2(width, height);
            label.rectTransform.sizeDelta = new Vector2(width, height);
            return cap;
        }

        /// <summary>
        /// Thanh ngang bo tròn (khí huyết, linh lực). Trả về phần màu bên trong để kéo dài theo tỉ lệ bằng
        /// <see cref="SetFill"/>.
        /// </summary>
        internal static RectTransform Bar(Transform parent, float x, float y, float width, float height, Color color)
        {
            RectTransform track = TopLeft("Rãnh", parent, x, y, width, height);
            int radius = Mathf.RoundToInt(height * 0.5f);
            Rounded(track, radius, new Color(0f, 0f, 0f, 0.5f));
            RectTransform fill = Covering("Phần đầy", track);
            Rounded(fill, radius, color);
            RectTransform shine = Covering("Ánh", fill);
            shine.anchorMin = new Vector2(0f, 0.5f);
            shine.offsetMin = new Vector2(2f, 0f);
            shine.offsetMax = new Vector2(-2f, -1.5f);
            Rounded(shine, Mathf.Max(1, radius / 2), new Color(1f, 1f, 1f, 0.2f));
            Border(track, radius, new Color(0f, 0f, 0f, 0.55f), 1.2f);
            return fill;
        }

        internal static void SetFill(RectTransform fill, float fraction)
        {
            fill.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
            fill.offsetMax = Vector2.zero;
            // thanh rỗng thì ẩn hẳn, khỏi còn một chấm tròn ở đầu rãnh
            bool visible = fraction > 0.004f;
            if (fill.gameObject.activeSelf != visible) fill.gameObject.SetActive(visible);
        }

        // ------------------------------------------------------------------ hình vẽ bằng code

        /// <summary>Icon hướng dẫn: ảnh <c>Resources/HuongDan</c> nếu có, không thì icon quyển sách vẽ sẵn (nét trắng).</summary>
        internal static Texture2D GuideIcon()
        {
            if (guideIcon) return guideIcon;
            guideIcon = Resources.Load<Texture2D>(GuideIconResource);
            if (!guideIcon) guideIcon = DrawBook(96);
            return guideIcon;
        }

        private static Sprite RoundedSprite(int radius, float stroke)
        {
            string key = $"bo{radius}_{stroke:0.0}";
            if (sprites.TryGetValue(key, out Sprite cached) && cached) return cached;
            int size = radius * 2 + 4;
            float half = size * 0.5f;
            Texture2D texture = Blank(size, $"Bo góc {radius}", false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = RoundBox(x + 0.5f - half, y + 0.5f - half, half - 0.5f, half - 0.5f, radius);
                if (stroke > 0f) d = Mathf.Abs(d + stroke * 0.5f) - stroke * 0.5f;
                pixels[y * size + x] = White(Mathf.Clamp01(0.5f - d));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            float border = radius + 2f;
            var sprite = Sprite.Create(texture, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            sprite.name = texture.name;
            sprites[key] = sprite;
            return sprite;
        }

        private static Sprite CircleSprite(float stroke)
        {
            string key = $"tron_{stroke:0.0}";
            if (sprites.TryGetValue(key, out Sprite cached) && cached) return cached;
            const int size = 128;
            const float half = size * 0.5f;
            Texture2D texture = Blank(size, "Tròn", false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt(Sq(x + 0.5f - half) + Sq(y + 0.5f - half)) - (half - 1f);
                if (stroke > 0f) d = Mathf.Abs(d + stroke * 0.5f) - stroke * 0.5f;
                pixels[y * size + x] = White(Mathf.Clamp01(0.5f - d));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new UnityEngine.Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = texture.name;
            sprites[key] = sprite;
            return sprite;
        }

        /// <summary>Quyển sách đóng có dải đánh dấu và mấy dòng chữ, nét trắng trên nền trong suốt.</summary>
        private static Texture2D DrawBook(int size)
        {
            Texture2D texture = Blank(size, "Icon hướng dẫn", true);
            float s = size / 96f;                 // nét vẽ theo lưới 96, trục y hướng xuống
            float pen = 2.7f * s;                 // nửa bề dày nét
            var pixels = new Color32[size * size];
            for (int py = 0; py < size; py++)
            for (int px = 0; px < size; px++)
            {
                float x = (px + 0.5f) / s, y = (size - py - 0.5f) / s;
                // bìa sách và gáy
                float d = Mathf.Abs(RoundBox(x - 48f, y - 50f, 25f, 36f, 7f)) * s;
                d = Mathf.Min(d, Segment(x, y, 34f, 15f, 34f, 85f) * s);
                // ba dòng chữ
                d = Mathf.Min(d, Segment(x, y, 43f, 47f, 63f, 47f) * s);
                d = Mathf.Min(d, Segment(x, y, 43f, 58f, 63f, 58f) * s);
                d = Mathf.Min(d, Segment(x, y, 43f, 69f, 56f, 69f) * s);
                // dải đánh dấu thò ra trên bìa
                d = Mathf.Min(d, Segment(x, y, 53f, 6f, 53f, 33f) * s);
                d = Mathf.Min(d, Segment(x, y, 53f, 33f, 60.5f, 26f) * s);
                d = Mathf.Min(d, Segment(x, y, 60.5f, 26f, 68f, 33f) * s);
                d = Mathf.Min(d, Segment(x, y, 68f, 33f, 68f, 6f) * s);
                d = Mathf.Min(d, Segment(x, y, 53f, 6f, 68f, 6f) * s);
                pixels[py * size + px] = White(Mathf.Clamp01(pen + 0.5f - d));
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private static Texture2D Blank(int size, string name, bool mipmaps) =>
            new(size, size, TextureFormat.RGBA32, mipmaps)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = name,
                hideFlags = HideFlags.DontSave
            };

        private static Color32 White(float alpha) => new(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));

        private static float Sq(float v) => v * v;

        /// <summary>Khoảng cách có dấu tới hình chữ nhật bo góc tâm gốc toạ độ (âm ở bên trong).</summary>
        private static float RoundBox(float x, float y, float halfWidth, float halfHeight, float radius)
        {
            float qx = Mathf.Abs(x) - (halfWidth - radius), qy = Mathf.Abs(y) - (halfHeight - radius);
            float outside = Mathf.Sqrt(Sq(Mathf.Max(qx, 0f)) + Sq(Mathf.Max(qy, 0f)));
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }

        /// <summary>Khoảng cách từ điểm tới đoạn thẳng.</summary>
        private static float Segment(float x, float y, float ax, float ay, float bx, float by)
        {
            float vx = bx - ax, vy = by - ay;
            float t = Mathf.Clamp01(((x - ax) * vx + (y - ay) * vy) / (vx * vx + vy * vy));
            return Mathf.Sqrt(Sq(x - ax - t * vx) + Sq(y - ay - t * vy));
        }
    }
}
