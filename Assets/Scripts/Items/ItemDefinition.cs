using UnityEngine;

namespace PhamNhanVanDao.Items
{
    /// <summary>Loại vật phẩm, quyết định nằm ở ngăn nào trong túi. Lưu trong asset thành số: chỉ thêm loại mới vào cuối.</summary>
    public enum ItemKind
    {
        /// <summary>Nguyên liệu: linh thảo, linh thạch, đồ quái rơi. Ngăn "Vật phẩm".</summary>
        Material,
        /// <summary>Đan dược, thường dùng được. Ngăn "Vật phẩm".</summary>
        Pill,
        /// <summary>Linh phù. Ngăn "Vật phẩm".</summary>
        Talisman,
        /// <summary>Vật nhiệm vụ. Ngăn "Kỷ vật".</summary>
        Quest
    }

    /// <summary>Công dụng khi bấm "Dùng" trong túi. Lưu trong asset thành số: chỉ thêm vào cuối.</summary>
    public enum ItemUse
    {
        /// <summary>Không dùng được, chỉ cất trong túi.</summary>
        None,
        /// <summary>Tăng 25% tốc độ đi, chạy và bay trong <c>seconds</c> giây (như Khinh Thân Đan).</summary>
        Swift,
        /// <summary>Hồi <c>power</c> khí huyết.</summary>
        Heal,
        /// <summary>Hồi <c>power</c> linh lực.</summary>
        Qi
    }

    /// <summary>
    /// Một loại vật phẩm, khai báo bằng dữ liệu: tên, loại, mô tả, số mang tối đa, hình và công dụng. Asset đặt trong
    /// <c>Assets/Data/Resources/VatPham</c>, sửa trong Inspector. Tạo mới: chuột phải trong Project → Create →
    /// Phàm Nhân Vấn Đạo → Vật phẩm. Số lượng người chơi đang có nằm trong bản lưu (<c>Inventory</c>), theo
    /// <see cref="id"/>: đã phát hành thì đừng đổi mã.
    /// </summary>
    [CreateAssetMenu(fileName = "VatPham", menuName = "Phàm Nhân Vấn Đạo/Vật phẩm")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [Tooltip("Mã cố định, ghi vào tệp lưu và dùng trong nhiệm vụ. Không dấu, không khoảng trắng, không đổi sau khi phát hành.")]
        [SerializeField] internal string id = "";
        [SerializeField] internal string title = "";
        [SerializeField] internal ItemKind kind;
        [SerializeField, TextArea(2, 5)] internal string description = "";
        [Tooltip("Mang theo tối đa bao nhiêu món cùng loại. Túi chưa chia ô nên đây là giới hạn của cả túi.")]
        [SerializeField, Min(1)] internal int maxStack = 99;

        [Header("Hình trong túi")]
        [Tooltip("Ảnh của vật phẩm. Để trống thì dùng hình vẽ sẵn bên dưới.")]
        [SerializeField] internal Sprite icon;
        [Tooltip("Hình vẽ bằng code khi chưa có ảnh: pill (đan), herb (thảo dược), stone (linh thạch), jade (ngọc), paper (giấy, phù).")]
        [SerializeField] internal string iconKey = "paper";

        [Header("Công dụng")]
        [SerializeField] internal ItemUse use;
        [Tooltip("Heal: số khí huyết hồi. Qi: số linh lực hồi.")]
        [SerializeField, Min(0)] internal float power;
        [Tooltip("Swift: số giây tăng tốc. Để 0 thì 60 giây.")]
        [SerializeField, Min(0)] internal float seconds;

        public string Id => id;
        public string Title => title;
    }
}
