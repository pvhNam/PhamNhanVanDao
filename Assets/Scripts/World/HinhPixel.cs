using UnityEngine;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Lưới điểm của cảnh: ảnh nền, quái, điểm hái đều vẽ 24 điểm mỗi mét. Mức phóng của camera được giữ sao cho mỗi điểm vẽ
    /// bằng đúng một số nguyên điểm màn hình (<see cref="ZoomFor"/>). Nhân vật chính và NPC vẽ bằng hình gốc, mịn hơn cảnh
    /// (người chơi chọn 01/01/2027).
    /// </summary>
    internal static class HinhPixel
    {
        /// <summary>Số điểm vẽ mỗi mét của cả cảnh.</summary>
        internal const float Density = 24f;

        /// <summary>Tắt để so với mức phóng tự do cũ (phím F6, chỉ để thử).</summary>
        internal static bool On { get; private set; } = true;

        // Project tắt nạp lại domain khi bấm Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => On = true;

        internal static void Toggle() => On = !On;

        /// <summary>Nửa bề cao khung nhìn (m) khi mỗi điểm vẽ to bằng <paramref name="size"/> điểm màn hình.</summary>
        internal static float ZoomFor(int size, int screenHeight) => screenHeight / (2f * Density * size);

        /// <summary>Cỡ điểm vẽ (số nguyên điểm màn hình) gần nhất với một mức phóng, nằm trong khoảng cho phép.</summary>
        internal static int SizeFor(float zoom, Vector2 range, int screenHeight)
        {
            float one = ZoomFor(1, screenHeight);
            int most = Mathf.Max(1, Mathf.FloorToInt(one / range.x + 0.001f));
            int least = Mathf.Clamp(Mathf.CeilToInt(one / range.y - 0.001f), 1, most);
            int near = Mathf.Max(1, Mathf.FloorToInt(one / zoom));
            if (one / near - zoom > zoom - one / (near + 1))
                near++;
            return Mathf.Clamp(near, least, most);
        }

        /// <summary>
        /// Dời một vật đứng yên về đúng lưới điểm của ảnh nền (lệch nhiều nhất nửa điểm, 2 cm), để điểm vẽ của nó và của
        /// mặt đất thẳng hàng. Tâm xoay của hình phải nằm ở góc một điểm.
        /// </summary>
        internal static void Align(Transform image)
        {
            Vector3 at = image.position;
            image.position = new Vector3(Mathf.Round(at.x * Density) / Density, Mathf.Round(at.y * Density) / Density, at.z);
        }
    }
}
