using UnityEngine;

namespace PhamNhanVanDao.Enemies
{
    /// <summary>
    /// Một cú đánh vào quái, dùng cho <see cref="Enemy.TakeHit"/>. Bên ra đòn tính sẵn sát thương (sức chiêu, trang bị,
    /// cảnh giới); quái chỉ trừ máu, lùi và khựng theo các số ở đây.
    /// </summary>
    internal readonly struct HitInfo
    {
        /// <summary>Từ chừng này giây choáng trở lên thì là đòn nặng: luôn ngắt được cú lao cắn.</summary>
        internal const float HeavyStun = 0.25f;

        public readonly float Damage;
        /// <summary>Người đánh (nhân vật); có thể null với bẫy, độc.</summary>
        public readonly GameObject Attacker;
        /// <summary>Đẩy lùi trên mặt bằng: hướng và số mét.</summary>
        public readonly Vector2 Push;
        /// <summary>Choáng thêm bao nhiêu giây sau dáng trúng đòn.</summary>
        public readonly float Stun;
        /// <summary>Nhãn hệ của chiêu (hoả, băng…), để trống nếu không có. Chưa loài nào dùng.</summary>
        public readonly string Element;

        public HitInfo(float damage, GameObject attacker, Vector2 push = default, float stun = 0f, string element = null)
        {
            Damage = damage;
            Attacker = attacker;
            Push = push;
            Stun = stun;
            Element = element;
        }
    }
}
