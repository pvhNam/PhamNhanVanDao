using System;
using UnityEngine;

namespace PhamNhanVanDao.World
{
    /// <summary>Cách lung linh của một nguồn sáng. Số ghi trong tệp &lt;vùng&gt;_Lamps.json: chỉ thêm vào cuối.</summary>
    public enum LampKind
    {
        Steady = 0,
        Fire = 1,
        Lantern = 2,
        Spirit = 3,
        Lava = 4,
    }

    /// <summary>Một nguồn sáng ban đêm của cảnh thế giới mở.</summary>
    [Serializable]
    public struct NightLamp
    {
        [Tooltip("Chỗ của đèn trong khung màn hình: u, v, độ sâu d (mét).")] public Vector3 at;
        [Tooltip("Màu tuyến tính.")] public Vector3 color;
        public float power;
        [Tooltip("Cỡ (mét): càng lớn vệt sáng càng rộng.")] public float size;
        [Tooltip("Quanh đèn chừng này mét không vật nào chắn: vỏ đèn, mũ nấm không che chính đèn của nó.")] public float clear;
        public LampKind kind;
        [Tooltip("Hướng rọi (u, v, d) của cửa sổ; 0 là rọi mọi phía.")] public Vector3 way;
    }

    /// <summary>
    /// Đèn đêm của một vùng (tệp &lt;vùng&gt;_Lamps.json, Tools/Blender/pixel_den.py), <see cref="WorldSun"/> chiếu lúc chạy.
    /// Vùng có danh sách này thì ảnh L_ chỉ còn những chỗ tự sáng; vùng chưa có thì ảnh L_ có sẵn vệt đèn trên đất như trước.
    /// </summary>
    public sealed partial class TongMonBackdrop
    {
        [Header("Đèn đêm (thế giới mở)")]
        [SerializeField] private NightLamp[] nightLamps = Array.Empty<NightLamp>();

        internal NightLamp[] NightLamps => nightLamps;

        /// <summary>Đèn đêm của vùng; để trống thì nền dùng vệt đèn vẽ sẵn trong ảnh L_.</summary>
        public void ConfigureLamps(NightLamp[] lamps) => nightLamps = lamps ?? Array.Empty<NightLamp>();
    }
}
