using UnityEngine;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Đa giác mặt bằng (x đông, y bắc, mét): lõi của một vùng trong thế giới mở là ranh giới vùng đã duyệt
    /// (Tools/Blender/quy_hoach.py), không phải hình chữ nhật. Điểm nằm trong lõi thì vùng đó trả lời độ cao.
    /// </summary>
    public static class PlanPolygon
    {
        /// <summary>Điểm nằm trong đa giác (quy tắc chẵn lẻ).</summary>
        public static bool Contains(Vector2[] polygon, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                Vector2 a = polygon[i], b = polygon[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < a.x + (p.y - a.y) * (b.x - a.x) / (b.y - a.y))
                    inside = !inside;
            }
            return inside;
        }

        /// <summary>Khoảng cách từ điểm tới đa giác (0 khi nằm trong).</summary>
        public static float Distance(Vector2[] polygon, Vector2 p)
        {
            if (Contains(polygon, p))
                return 0f;
            float best = float.MaxValue;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                Vector2 a = polygon[j], ab = polygon[i] - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-9f));
                best = Mathf.Min(best, (p - (a + ab * t)).sqrMagnitude);
            }
            return Mathf.Sqrt(best);
        }

        /// <summary>Đa giác từ mảng phẳng x0, y0, x1, y1, ...</summary>
        public static Vector2[] FromFlat(float[] flat)
        {
            var points = new Vector2[flat.Length / 2];
            for (int i = 0; i < points.Length; i++)
                points[i] = new Vector2(flat[2 * i], flat[2 * i + 1]);
            return points;
        }
    }
}
