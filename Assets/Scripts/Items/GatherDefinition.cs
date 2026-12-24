using System;
using System.Collections.Generic;
using UnityEngine;

namespace PhamNhanVanDao.Items
{
    /// <summary>
    /// Một loại điểm hái (bụi linh thảo, mạch linh thạch...) cùng mọi chỗ đặt nó trong một scene. Đặt asset trong
    /// <c>Assets/Data/Resources/DiemHai</c>, sửa trong Inspector; khi scene nạp, <see cref="GatherSpawner"/> dựng một
    /// <see cref="GatherNode"/> cho mỗi chỗ. Mã chỗ (<see cref="Spot.id"/>) ghi vào bản lưu để nhớ giờ mọc lại: không
    /// đổi mã đã phát hành, chỗ mới thì đặt mã mới.
    /// </summary>
    [CreateAssetMenu(menuName = "Phàm Nhân Vấn Đạo/Điểm hái", fileName = "DH00_DiemHai")]
    public sealed class GatherDefinition : ScriptableObject
    {
        /// <summary>Một chỗ đặt điểm hái trên mặt bằng.</summary>
        [Serializable]
        public sealed class Spot
        {
            [Tooltip("Mã cố định của chỗ này, không trùng với chỗ nào khác (ví dụ linh_thao_08). Ghi vào bản lưu.")]
            [SerializeField] internal string id = "";
            [Tooltip("Toạ độ mặt bằng (x đông, y bắc). Phải nằm trên vùng xám của _walk.png, không bị nhà cây phía trước che.")]
            [SerializeField] internal Vector2 point;
        }

        [Tooltip("Mã loại điểm hái (không dấu, không khoảng trắng).")]
        [SerializeField] internal string id = "";
        [Tooltip("Tên trên lời nhắc E, ví dụ Linh Thảo.")]
        [SerializeField] internal string title = "";
        [Tooltip("Việc làm trên lời nhắc E, ví dụ Hái.")]
        [SerializeField] internal string verb = "Hái";
        [Tooltip("Tên scene có các chỗ này: ThanhHuyenTong, hoặc scene vùng của thế giới mở (Vung_van_yeu...).")]
        [SerializeField] internal string scene = "ThanhHuyenTong";

        [Header("Nhận được")]
        [Tooltip("Mã vật phẩm trong Resources/VatPham.")]
        [SerializeField] internal string itemId = "";
        [Tooltip("Mỗi lần hái được ngẫu nhiên từ min tới max món.")]
        [SerializeField, Min(1)] internal int min = 1;
        [SerializeField, Min(1)] internal int max = 1;
        [Tooltip("Giữ E chừng này giây mới hái được (0: bấm là hái).")]
        [SerializeField, Min(0f)] internal float holdSeconds = 1f;
        [Tooltip("Mọc lại sau chừng này giây, tính theo giờ thật (tắt game vẫn tính).")]
        [SerializeField, Min(1)] internal int respawnSeconds = 300;

        [Header("Hình")]
        [Tooltip("Sprite render từ Blender (Tools/Blender/diem_hai.py hoặc sect_assets.py), tâm xoay ở gốc.")]
        [SerializeField] internal Sprite sprite;
        [Tooltip("Hình sau khi hái, chờ mọc lại. Để trống thì ẩn hẳn.")]
        [SerializeField] internal Sprite spent;
        [Tooltip("Màu quầng linh quang quanh điểm hái (alpha là độ đậm lúc ban ngày).")]
        [SerializeField] internal Color glow = new(0.45f, 1f, 0.8f, 0.35f);
        [Tooltip("Bán kính chặn đường quanh gốc, đơn vị mặt bằng (0: đi xuyên qua được).")]
        [SerializeField, Min(0f)] internal float block;

        [Header("Chỗ đặt")]
        [SerializeField] internal List<Spot> spots = new();

        public string Id => id;
        public string Title => title;

#if UNITY_EDITOR
        // chỗ mới thêm trong Inspector chưa có mã thì tự đặt mã kế tiếp (id_01, id_02...)
        private void OnValidate()
        {
            if (string.IsNullOrEmpty(id) || spots == null) return;
            var used = new HashSet<string>();
            foreach (var spot in spots)
                if (spot != null && !string.IsNullOrEmpty(spot.id)) used.Add(spot.id);
            int next = 1;
            foreach (var spot in spots)
            {
                if (spot == null || !string.IsNullOrEmpty(spot.id)) continue;
                while (used.Contains($"{id}_{next:00}")) next++;
                spot.id = $"{id}_{next:00}";
                used.Add(spot.id);
            }
        }
#endif
    }
}
