using PhamNhanVanDao.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PhamNhanVanDao.UI
{
    // Bảng hướng dẫn phím: mở bằng H hoặc nút quyển sách, đóng bằng H, Esc hay nút ×. Không khoá nhân vật, nên vừa
    // xem vừa đi được; tự đóng khi mở túi đồ, sổ, bản đồ hay hội thoại.
    internal sealed partial class GameHud
    {
        private const float GuideWidth = 720f, GuideHeight = 638f, Column = 318f, DescriptionAt = 134f, RowHeight = 30f;

        private RectTransform guide;
        internal static bool GuideOpen => Instance && Instance.guide && Instance.guide.gameObject.activeInHierarchy;
        private int guideFrame = -1;

        /// <summary>Mở hoặc đóng bảng hướng dẫn (cho nút quyển sách ở góc trên trái).</summary>
        internal static void ToggleGuide()
        {
            if (Instance) Instance.SetGuide(!Instance.guide.gameObject.activeSelf);
        }

        private void SetGuide(bool open)
        {
            if (open && (!player.enabled || DialogueBox.IsOpen)) return;
            if (guideFrame == Time.frameCount) return;            // nút và phím H cùng khung hình chỉ tính một lần
            guideFrame = Time.frameCount;
            guide.gameObject.SetActive(open);
        }

        private void TickGuide(bool free)
        {
            bool open = guide.gameObject.activeSelf;
            if (open && (!free || DialogueBox.IsOpen))
            {
                guide.gameObject.SetActive(false);
                return;
            }
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.hKey.wasPressedThisFrame && (open || free))
                SetGuide(!open);
            else if (open && keys.escapeKey.wasPressedThisFrame)
                SetGuide(false);
        }

        private void BuildGuide()
        {
            guide = UiKit.Rect("Hướng dẫn", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(GuideWidth, GuideHeight));
            var ink = UiKit.Ink;
            var gold = UiKit.Gold;
            UiKit.Rounded(guide, 16, new Color(ink.r, ink.g, ink.b, 0.95f), catchClicks: true);
            UiKit.Border(guide, 16, new Color(gold.r, gold.g, gold.b, 0.5f));

            var icon = UiKit.TopLeft("Icon", guide, 28f, 22f, 30f, 30f).gameObject.AddComponent<RawImage>();
            icon.texture = UiKit.GuideIcon();
            icon.color = gold;
            icon.raycastTarget = false;
            UiKit.Label(guide, 68f, 18f, 300f, 38f, "Hướng dẫn", font, 24, UiKit.Paper, bold: true);
            CloseButton();
            UiKit.Paint(UiKit.TopLeft("Gạch", guide, 28f, 70f, GuideWidth - 56f, 1f), new Color(gold.r, gold.g, gold.b, 0.28f));

            float y = Section(28f, 88f, "DI CHUYỂN");
            y = Entry(28f, y, "Đi lại", "W A S D", "Mũi tên");
            y = Entry(28f, y, "Khinh công (giữ để chạy)", "Shift");
            y = Entry(28f, y, "Nhảy · bấm đôi vượt tường", "Space");
            y = Entry(28f, y, "Nhảy xuống bờ bậc", "Đi + Space");
            y = Entry(28f, y, "Ngự kiếm / hạ xuống", "F");
            y = Section(28f, y + 12f, "CHIẾN ĐẤU");
            y = Entry(28f, y, "Đánh thường · giữ liên đòn", "K");
            y = Entry(28f, y, "Đánh theo hướng trỏ", "Chuột trái");
            y = Entry(28f, y, "Đặt / thu người rơm", "T");
            y = Entry(28f, y, "Mở sổ chiêu thức", "B");
            y = Entry(28f, y, "Thi triển chiêu đã gán", "1 – 5");
            y = Section(28f, y + 12f, "LINH LỰC");
            UiKit.Label(guide, 28f, y, Column, 44f, "Ngự kiếm tốn 1 mỗi 2 giây trên không, khinh công tốn 1 mỗi lần chạy. " +
                "Nghỉ tay một lúc thì linh lực tự hồi.", font, 13, UiKit.Muted);

            float right = 28f + Column + 26f;
            y = Section(right, 88f, "TÔNG MÔN");
            y = Entry(right, y, "Trò chuyện, tương tác", "E");
            y = Entry(right, y, "Hái thảo, đào linh thạch", "Giữ E");
            y = Entry(right, y, "Nhật ký nhiệm vụ", "J");
            y = Entry(right, y, "Sổ bái sư", "P");
            y = Entry(right, y, "Túi trữ vật", "Tab");
            y = Entry(right, y, "Tu luyện · đột phá / đỡ sét", "C", "Space");
            y = Section(right, y + 12f, "BẢN ĐỒ");
            y = Entry(right, y, "Bản đồ lớn", "M");
            y = Entry(right, y, "Truyền tống khi mở bản đồ", "1 – 6");
            y = Entry(right, y, "Chuyển ngày / đêm", "N");
            y = Entry(right, y, "Phóng to, thu nhỏ", "Lăn chuột", "+ -");
            y = Section(right, y + 12f, "LUYỆN CHIÊU");
            y = Entry(right, y, "Bia bền / bia bay", "Shift + T", "Alt + T");
            y = Entry(right, y, "Gán chiêu trong sổ B", "1 – 5");
            Entry(right, y, "Thử ngay chiêu đang chọn", "Enter");

            UiKit.Paint(UiKit.TopLeft("Gạch", guide, 28f, GuideHeight - 52f, GuideWidth - 56f, 1f),
                new Color(gold.r, gold.g, gold.b, 0.18f));
            RectTransform footer = UiKit.TopLeft("Chân", guide, 28f, GuideHeight - 42f, GuideWidth - 56f, 30f);
            float x = Caps(footer, 0f, 6f, "H");
            UiKit.Label(footer, x + 8f, 0f, 220f, 30f, "Mở / đóng bảng này", font, 13, UiKit.Muted);
            x = Caps(footer, 230f, 6f, "Esc");
            UiKit.Label(footer, x + 8f, 0f, 220f, 30f, "Đóng cửa sổ đang mở", font, 13, UiKit.Muted);
            guide.gameObject.SetActive(false);
        }

        private float Section(float x, float y, string title)
        {
            UiKit.Label(guide, x, y, Column, 20f, title, font, 12, UiKit.Gold, bold: true);
            return y + 24f;
        }

        /// <summary>Một dòng: các phím bên trái, việc làm bên phải. Trả về toạ độ dòng sau.</summary>
        private float Entry(float x, float y, string action, params string[] keys)
        {
            RectTransform row = UiKit.TopLeft("Dòng " + action, guide, x, y, Column, RowHeight);
            float at = 0f;
            foreach (string key in keys)
                at = Caps(row, at, 5f, key) + 6f;
            UiKit.Label(row, DescriptionAt, 0f, Column - DescriptionAt, RowHeight, action, font, 15, UiKit.Paper);
            return y + RowHeight;
        }

        /// <summary>Đặt một nút phím ở (x, y) trong <paramref name="parent"/>, trả về mép phải của nó.</summary>
        private float Caps(Transform parent, float x, float y, string key)
        {
            RectTransform cap = UiKit.KeyCap(parent, key, font, new Vector2(0f, 1f), new Vector2(x, -y), 12, 20f);
            return x + cap.sizeDelta.x;
        }

        private void CloseButton()
        {
            RectTransform close = UiKit.Rect("Đóng", guide, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -20f),
                new Vector2(34f, 34f));
            Image back = UiKit.Circle(close, new Color(0f, 0f, 0f, 0.3f), catchClicks: true);
            var gold = UiKit.Gold;
            Image ring = UiKit.Circle(UiKit.Covering("Vòng", close), new Color(gold.r, gold.g, gold.b, 0.4f), stroke: 6f);
            UiKit.Label(close, 0f, -1f, 34f, 34f, "×", font, 24, UiKit.Paper, TextAnchor.MiddleCenter);
            var button = close.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => SetGuide(false));
            close.gameObject.AddComponent<HoverTint>().Setup(back, new Color(1f, 1f, 1f, 0.12f), ring,
                new Color(gold.r, gold.g, gold.b, 0.9f));
        }
    }
}
