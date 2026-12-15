using System;
using UnityEngine;
using UnityEngine.UI;

namespace PhamNhanVanDao.UI
{
    /// <summary>
    /// Thẻ bấm được ở góc màn hình (nhiệm vụ, sổ bái sư, túi đồ): dòng tiêu đề nhỏ màu vàng, dòng nội dung bên dưới
    /// và phím tắt ở góc phải. Nền mực trong, bo góc, viền vàng mờ; sáng lên khi lướt chuột.
    /// </summary>
    internal sealed class HudCard
    {
        private const int Radius = 10;

        internal RectTransform Root { get; }
        private readonly Text heading, detail;

        private HudCard(RectTransform root, Text heading, Text detail)
        {
            Root = root;
            this.heading = heading;
            this.detail = detail;
        }

        /// <param name="accent">Vạch vàng bên trái, cho thẻ quan trọng nhất (nhiệm vụ đang làm).</param>
        internal static HudCard Create(Transform parent, float x, float y, float width, float height, string key, Font font,
            Action click, bool accent = false)
        {
            RectTransform root = UiKit.TopLeft("Thẻ " + key, parent, x, y, width, height);
            Image back = UiKit.Rounded(root, Radius, UiKit.CardBack, catchClicks: true);
            var gold = UiKit.Gold;
            Image edge = UiKit.Border(root, Radius, new Color(gold.r, gold.g, gold.b, 0.32f));
            float left = 14f;
            if (accent)
            {
                UiKit.Rounded(UiKit.TopLeft("Vạch", root, 9f, 11f, 3f, height - 22f), 1, UiKit.Gold);
                left = 20f;
            }

            RectTransform cap = UiKit.KeyCap(root, key, font, new Vector2(1f, 1f), new Vector2(-9f, -8f));
            float textWidth = width - left - cap.sizeDelta.x - 16f;
            Text title = UiKit.Label(root, left, 8f, textWidth, 16f, "", font, 11, UiKit.Gold, bold: true);
            Text body = UiKit.Shadowed(UiKit.Label(root, left, 25f, width - left - 10f, height - 31f, "", font, 16, UiKit.Paper,
                TextAnchor.UpperLeft, bold: true));
            // tên dài thì chữ nhỏ lại cho vừa thẻ, không tràn xuống dưới
            body.verticalOverflow = VerticalWrapMode.Truncate;
            body.resizeTextForBestFit = true;
            body.resizeTextMinSize = 11;
            body.resizeTextMaxSize = 16;

            var button = root.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => click());
            root.gameObject.AddComponent<HoverTint>().Setup(back, UiKit.CardHover, edge, new Color(gold.r, gold.g, gold.b, 0.8f));
            return new HudCard(root, title, body);
        }

        /// <summary>Nút tròn chỉ có icon (ví dụ quyển sách hướng dẫn), phím tắt ở góc dưới phải.</summary>
        internal static RectTransform Icon(Transform parent, float x, float y, float size, Texture icon, string key, Font font,
            Action click)
        {
            RectTransform root = UiKit.TopLeft("Nút " + key, parent, x, y, size, size);
            Image back = UiKit.Circle(root, UiKit.CardBack, catchClicks: true);
            var gold = UiKit.Gold;
            Image ring = UiKit.Circle(UiKit.Covering("Vòng", root), new Color(gold.r, gold.g, gold.b, 0.45f), stroke: 5f);
            var picture = UiKit.Rect("Icon", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(size * 0.56f, size * 0.56f)).gameObject.AddComponent<RawImage>();
            picture.texture = icon;
            picture.color = UiKit.Paper;
            picture.raycastTarget = false;
            UiKit.KeyCap(root, key, font, new Vector2(1f, 0f), new Vector2(6f, -4f), 10, 16f);

            var button = root.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => click());
            root.gameObject.AddComponent<HoverTint>().Setup(back, UiKit.CardHover, ring, new Color(gold.r, gold.g, gold.b, 0.95f));
            return root;
        }

        /// <summary>Đổi chữ trên thẻ. Chỉ gán khi khác để khỏi dựng lại lưới chữ mỗi khung hình.</summary>
        internal void Set(string title, string body, Color? bodyColor = null)
        {
            if (heading.text != title) heading.text = title;
            if (detail.text != body) detail.text = body;
            Color color = bodyColor ?? UiKit.Paper;
            if (detail.color != color) detail.color = color;
        }

        internal void Show(bool visible)
        {
            if (Root.gameObject.activeSelf != visible) Root.gameObject.SetActive(visible);
        }
    }
}
