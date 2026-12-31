using System.Collections.Generic;
using UnityEngine;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Bóng của nhân vật chính ở thế giới mở. Dò bóng trên ảnh cảnh (lượt Bóng) coi hình người là một tấm phẳng đứng yên, nên
    /// nắng chiếu ngang thì bóng chỉ còn một vệt mảnh. Ở đây bóng tính riêng cho từng người: đúng dáng của khung hình đang vẽ,
    /// ngả theo hướng nắng, gập theo bậc thang và tường, có vùng tối ngay dưới chân. Lúc ngự kiếm thì có cả bóng thanh kiếm,
    /// người càng cao bóng càng rời ra. Vẽ bằng lượt Dáng của shader Sun Shadow, nhân vào ảnh bóng nắng.
    /// </summary>
    internal static partial class WorldSun
    {
        private const int FigurePass = 15;
        /// <summary>Đứng dưới đất: nắng xiên mấy thì bóng cũng không dài quá chừng này lần bề cao.</summary>
        private const float LongestShadow = 3.2f;
        /// <summary>Đang bay cao: bóng lệch khỏi chỗ ngay dưới chân nhiều nhất chừng này mét mỗi mét độ cao, để không trôi mất.</summary>
        private const float FarthestShadow = 0.75f;
        /// <summary>Hình đứng cao chừng này mét (nhân vật cộng búi tóc).</summary>
        private const float FigureTall = 1.8f;

        private static readonly int FigureAtId = Shader.PropertyToID("_FigureAt");
        private static readonly int FigureSunId = Shader.PropertyToID("_FigureSun");
        private static readonly int FigureWayId = Shader.PropertyToID("_FigureWay");
        private static readonly int FigureViewId = Shader.PropertyToID("_FigureView");
        private static readonly int OwnId = Shader.PropertyToID("_SunOwn");

        private struct Figure
        {
            internal SpriteRenderer Body;
            internal Vector2 Feet, Way;
            internal float Height, Above, Blade;
        }

        private static readonly List<Figure> figures = new List<Figure>();

        /// <summary>
        /// Người này đang đứng (hay bay) ở đây: gọi mỗi khung hình, trong LateUpdate, cho hình đã <see cref="Cast"/> với
        /// <c>own</c>. <paramref name="feet"/>: chỗ chân trên mặt bằng; <paramref name="height"/>: độ cao của chân;
        /// <paramref name="above"/>: chân cách mặt đất; <paramref name="blade"/>: thanh kiếm đang cưỡi dài mấy mét (0 là
        /// không), mũi hướng về <paramref name="way"/>.
        /// </summary>
        internal static void Stand(SpriteRenderer body, Vector2 feet, float height, float above, Vector2 way, float blade)
        {
            if (off || failed || body == null)
                return;
            figures.Add(new Figure { Body = body, Feet = feet, Height = height, Above = above, Way = way, Blade = blade });
        }

        /// <summary>Nhân bóng của từng người vào ảnh bóng nắng đang là đích vẽ. first, last: phần đang hiện (điểm vẽ).</summary>
        private static void DrawFigures(Vector3 toward, Vector2 first, Vector2 last)
        {
            for (int i = 0; i < figures.Count; i++)
            {
                Figure one = figures[i];
                SpriteRenderer body = one.Body;
                Sprite sprite = body != null ? body.sprite : null;
                // đang ẩn hay tàng hình thì không đổ bóng
                if (sprite == null || !body.enabled || !body.gameObject.activeInHierarchy || body.color.a < 0.44f)
                    continue;
                var side = new Vector2(toward.x, toward.y);
                float high = Mathf.Clamp01((one.Above - 0.3f) / 2.5f);
                float slope = side.magnitude / Mathf.Max(toward.z, 0.02f);
                slope = Mathf.Max(Mathf.Min(slope, Mathf.Lerp(LongestShadow, FarthestShadow, high)), 0.05f);
                Vector2 lean = side.normalized * slope;     // lên một mét thì về phía nắng chừng này

                // bóng rơi trên đường nắng đi qua người xuống tới đất; bên dưới có thể là vực, bờ sông thấp hơn nhiều
                float drop = one.Above + (one.Above > 0.5f ? 12f : 4f);
                Vector2 low = Vector2.positiveInfinity, top = Vector2.negativeInfinity;
                for (int k = 0; k < 4; k++)
                {
                    float from = k < 2 ? 0f : FigureTall, down = (k & 1) == 0 ? 0f : drop + from;
                    Vector2 at = TongMonView.ToView(one.Feet - lean * down, one.Height + from - down);
                    low = Vector2.Min(low, at);
                    top = Vector2.Max(top, at);
                }
                Vector2 margin = Vector2.one * (0.9f + 0.6f * one.Blade);
                low = Vector2.Max(Floor((low - margin) * Ppu), first);
                top = Vector2.Min(Floor((top + margin) * Ppu), last);
                if (low.x >= top.x || low.y >= top.y)
                    continue;

                Vector2 way = one.Way.sqrMagnitude > 0.0001f ? one.Way.normalized : Vector2.right;
                float unit = Mathf.Abs(body.transform.lossyScale.x) * (body.flipX ? -1f : 1f);
                var sun = new Vector3(lean.x, lean.y, 1f).normalized;
                block.Clear();
                block.SetTexture(MainTexId, sprite.texture);
                SetFrame(sprite);
                block.SetFloat(CutId, PaintedCut);
                block.SetVector(FigureAtId, new Vector4(one.Feet.x, one.Feet.y, one.Height, Mathf.Lerp(1f, 0.85f, high)));
                block.SetVector(FigureSunId, With(sun, one.Blade));
                block.SetVector(FigureWayId, new Vector4(way.x, way.y, unit, 0f));
                block.SetVector(FigureViewId, new Vector4(low.x, low.y, top.x, top.y));
                Quad(FigurePass, block);
            }
        }

        /// <summary>Khung hình đang vẽ: chỗ của nó quanh tâm xoay (đơn vị của hình) và trên ảnh (điểm ảnh).</summary>
        private static void SetFrame(Sprite sprite)
        {
            Rect r = sprite.rect;
            Vector2 pivot = sprite.pivot;
            block.SetVector(RectId, new Vector4(-pivot.x, -pivot.y, r.width - pivot.x, r.height - pivot.y) / sprite.pixelsPerUnit);
            block.SetVector(UvId, new Vector4(r.xMin, r.yMin, r.xMax, r.yMax));
        }
    }
}
