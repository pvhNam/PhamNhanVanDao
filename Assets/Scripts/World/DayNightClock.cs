using UnityEngine;
using UnityEngine.UI;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Small panel under the minimap: a sun that wanes into a moon, the traditional two-hour period (canh giờ),
    /// the time of day and the N hint. <see cref="DayNightCycle"/> builds it when play starts, so the scene needs no UI objects for it.
    /// </summary>
    public sealed class DayNightClock : MonoBehaviour
    {
        private static readonly string[] Periods = { "Tý", "Sửu", "Dần", "Mão", "Thìn", "Tỵ", "Ngọ", "Mùi", "Thân", "Dậu", "Tuất", "Hợi" };

        // same colours as the minimap frame and labels
        private static readonly Color Frame = new Color(0.631f, 0.502f, 0.275f, 1f);
        private static readonly Color Panel = new Color(0.0745f, 0.137f, 0.122f, 1f);
        private static readonly Color Cream = new Color(0.953f, 0.902f, 0.773f, 1f);
        private static readonly Color Gold = new Color(1f, 0.839f, 0.443f, 1f);
        private static readonly Color Sun = new Color(1f, 0.78f, 0.34f, 1f);
        private static readonly Color Moon = new Color(0.84f, 0.89f, 1f, 1f);

        // compact, as tall as a minimap label row pair: phase and time on top (bold), period and N hint below
        private const float Height = 60f;
        private const float IconSize = 30f;
        private const int TopSize = 19;
        private const int BottomSize = 16;

        private static Sprite disc;

        private DayNightCycle cycle;
        private Text title;
        private Text time;
        private Text period;
        private Text hint;
        private Image body;
        private RectTransform shade;
        private int shownMinute = -1;
        private string shownTitle;

        /// <summary>Build the panel under the minimap (or in the top-right corner when the scene has no minimap).</summary>
        public static DayNightClock Attach(DayNightCycle cycle)
        {
            Font font = null;
            RectTransform parent;
            float width = 260f;
            bool underMinimap = false;

            var map = FindAnyObjectByType<SectMapDisplay>(FindObjectsInactive.Include);
            GameObject minimap = map != null ? map.Minimap : null;
            if (minimap != null && minimap.transform is RectTransform minimapRect)
            {
                parent = minimapRect;
                width = minimapRect.rect.width;
                underMinimap = true;
                Text label = minimap.GetComponentInChildren<Text>(true);
                if (label != null)
                    font = label.font;
            }
            else
            {
                var canvasObject = new GameObject("Đồng hồ ngày đêm (UI)", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
                var canvas = canvasObject.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 10;
                canvas.pixelPerfect = true;
                var scaler = canvasObject.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1600f, 900f);
                parent = (RectTransform)canvasObject.transform;
            }
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            RectTransform root = NewRect("Đồng hồ ngày đêm", parent);
            if (underMinimap)
            {
                // hangs below the minimap, so it hides with it when the full map opens
                root.anchorMin = root.anchorMax = new Vector2(0.5f, 0f);
                root.pivot = new Vector2(0.5f, 1f);
                root.anchoredPosition = new Vector2(0f, -8f);
            }
            else
            {
                root.anchorMin = root.anchorMax = root.pivot = new Vector2(1f, 1f);
                root.anchoredPosition = new Vector2(-30f, -28f);
            }
            root.sizeDelta = new Vector2(width, Height);
            AddImage(root, Frame);

            RectTransform inside = NewRect("Background", root);
            inside.anchorMin = Vector2.zero;
            inside.anchorMax = Vector2.one;
            inside.offsetMin = new Vector2(2f, 2f);
            inside.offsetMax = new Vector2(-2f, -2f);
            AddImage(inside, Panel);

            RectTransform icon = NewRect("Mặt trời / mặt trăng", inside);
            icon.anchorMin = icon.anchorMax = new Vector2(0f, 0.5f);
            icon.anchoredPosition = new Vector2(12f + IconSize / 2f, 0f);
            icon.sizeDelta = new Vector2(IconSize, IconSize);
            Image body = AddImage(icon, Sun);
            body.sprite = Disc();

            // a disc in the panel colour slides over the sun to cut it into a crescent moon; off the sun it blends into the panel
            RectTransform shade = NewRect("Bóng trăng", icon);
            shade.anchorMin = shade.anchorMax = new Vector2(0.5f, 0.5f);
            shade.sizeDelta = new Vector2(IconSize, IconSize);
            AddImage(shade, Panel).sprite = Disc();

            float textLeft = 22f + IconSize;
            Text title = AddText(inside, "Buổi", font, TopSize, Cream, TextAnchor.MiddleLeft);
            title.fontStyle = FontStyle.Bold;
            Row(title, textLeft, 3f, 26f);
            Text time = AddText(inside, "Giờ phút", font, TopSize, Cream, TextAnchor.MiddleRight);
            time.fontStyle = FontStyle.Bold;
            Row(time, textLeft, 3f, 26f);
            Text period = AddText(inside, "Canh giờ", font, BottomSize, Cream, TextAnchor.MiddleLeft);
            Row(period, textLeft, 29f, 23f);
            Text hint = AddText(inside, "Phím N", font, BottomSize, Gold, TextAnchor.MiddleRight);
            Row(hint, textLeft, 29f, 23f);

            var clock = root.gameObject.AddComponent<DayNightClock>();
            clock.cycle = cycle;
            clock.title = title;
            clock.time = time;
            clock.period = period;
            clock.hint = hint;
            clock.body = body;
            clock.shade = shade;
            clock.Refresh();
            return clock;
        }

        private void LateUpdate()
        {
            Refresh();
        }

        private void Refresh()
        {
            if (cycle == null)
            {
                Destroy(gameObject);
                return;
            }

            float dark = cycle.Darkness;
            float moon = Mathf.SmoothStep(0f, 1f, dark);
            body.color = Color.Lerp(Sun, Moon, moon);
            shade.gameObject.SetActive(moon > 0.02f);
            shade.anchoredPosition = new Vector2(Mathf.Lerp(IconSize, IconSize * 0.32f, moon), IconSize * 0.12f * moon);

            int minute = Mathf.FloorToInt(cycle.Hour * 60f);
            if (minute == shownMinute)
                return;
            shownMinute = minute;

            string phase = cycle.IsDawn ? "Bình minh" : cycle.IsDusk ? "Hoàng hôn" : cycle.IsNight ? "Ban đêm" : "Ban ngày";
            if (phase != shownTitle)
            {
                shownTitle = phase;
                title.text = phase;
            }
            string newHint = cycle.IsNight ? "[N] Tới sáng" : "[N] Tới đêm";
            if (hint.text != newHint)
                hint.text = newHint;
            string newPeriod = "Giờ " + Periods[Mathf.FloorToInt(Mathf.Repeat(cycle.Hour + 1f, 24f) / 2f) % 12];
            if (period.text != newPeriod)
                period.text = newPeriod;
            time.text = (minute / 60 % 24).ToString("00") + ":" + (minute % 60).ToString("00");
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static Image AddImage(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text AddText(RectTransform parent, string name, Font font, int size, Color color, TextAnchor align)
        {
            RectTransform rect = NewRect(name, parent);
            var text = rect.gameObject.AddComponent<PhamNhanVanDao.UI.CrispLabel>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>Stretch a text across the panel as a row <paramref name="top"/> units below the top edge.</summary>
        private static void Row(Text text, float left, float top, float height)
        {
            RectTransform rect = text.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-8f, -top);
        }

        /// <summary>A soft-edged white disc, made once.</summary>
        private static Sprite Disc()
        {
            if (disc != null)
                return disc;
            const int n = 64;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                name = "Clock disc",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color32[n * n];
            float r = n / 2f - 1f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                    byte a = (byte)(Mathf.Clamp01(r - d + 0.5f) * 255f);
                    pixels[y * n + x] = new Color32(255, 255, 255, a);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            disc = Sprite.Create(texture, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f);
            return disc;
        }
    }
}
