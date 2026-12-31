using System;
using System.Collections.Generic;
using UnityEngine;

namespace PhamNhanVanDao.Enemies
{
    /// <summary>
    /// Một loài quái: chỉ số, cách đánh, đồ rơi, hình và các bầy của nó ngoài thế giới. Đặt asset trong
    /// <c>Assets/Data/Resources/Quai</c>, sửa trong Inspector; khi scene của một vùng nạp xong, <see cref="EnemySpawner"/>
    /// dựng các bầy thuộc vùng đó. Mã loài ghi vào nhiệm vụ, mã bầy ghi vào bản lưu (giờ sống lại): không đổi mã đã phát hành.
    /// </summary>
    [CreateAssetMenu(menuName = "Phàm Nhân Vấn Đạo/Quái", fileName = "Q00_Quai")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        /// <summary>Một món có thể rơi khi thắng.</summary>
        [Serializable]
        public sealed class Drop
        {
            [Tooltip("Mã vật phẩm trong Resources/VatPham.")]
            [SerializeField] internal string itemId = "";
            [Tooltip("Tỉ lệ rơi, 0 tới 1.")]
            [SerializeField, Range(0f, 1f)] internal float chance = 0.5f;
            [SerializeField, Min(1)] internal int min = 1;
            [SerializeField, Min(1)] internal int max = 1;
        }

        /// <summary>Một bầy: các con cùng báo động, cùng vây, cùng bỏ đuổi.</summary>
        [Serializable]
        public sealed class Camp
        {
            [Tooltip("Mã cố định của bầy, ví dụ thanh_lang_van_yeu. Mỗi con mang mã <mã bầy>#<số>, ghi vào bản lưu.")]
            [SerializeField] internal string id = "";
            [Tooltip("Scene vùng có bầy này, ví dụ Vung_van_yeu.")]
            [SerializeField] internal string scene = "";
            [Tooltip("Ổ của từng con trên mặt bằng (x đông, y bắc). Phải nằm trên vùng xám của _walk.png. " +
                     "Chỉ thêm vào cuối: thứ tự là số của con quái trong bản lưu.")]
            [SerializeField] internal List<Vector2> spots = new();
        }

        [Tooltip("Mã loài (không dấu). Mục tiêu Defeat của nhiệm vụ dùng mã này.")]
        [SerializeField] internal string id = "";
        [SerializeField] internal string title = "";
        [Tooltip("Dòng nhỏ dưới tên, ví dụ Luyện Khí tầng 3.")]
        [SerializeField] internal string rank = "";
        [Tooltip("Đại cảnh giới dùng khi giao chiến. Không tính tầng hoặc tiểu cảnh giới.")]
        [SerializeField] internal Core.Realm realm;

        [Header("Chỉ số")]
        [SerializeField, Min(1)] internal int hp = 160;
        [Tooltip("Khí huyết người chơi mất mỗi lần bị cắn trúng, trước khi trừ hộ thể và giảm đòn của trang bị.")]
        [SerializeField, Min(0f)] internal float damage = 9f;
        [SerializeField, Min(0.1f)] internal float walkSpeed = 1.15f;
        [Tooltip("Người chơi đi 4,5 m/s, khinh công 8,55 m/s.")]
        [SerializeField, Min(0.1f)] internal float runSpeed = 5.4f;

        [Header("Hành vi")]
        [Tooltip("Thấy người chơi trong chừng này mét (sau lưng thì gần hơn).")]
        [SerializeField, Min(0f)] internal float sight = 8.5f;
        [Tooltip("Người chơi ra xa giữa bầy quá chừng này mét thì cả bầy bỏ đuổi, về ổ và hồi máu.")]
        [SerializeField, Min(1f)] internal float leash = 24f;
        [Tooltip("Lang thang quanh ổ trong chừng này mét.")]
        [SerializeField, Min(0f)] internal float roam = 4.5f;
        [Tooltip("Bắt đầu lao cắn khi cách người chơi không quá chừng này mét.")]
        [SerializeField, Min(0.5f)] internal float lunge = 2.8f;
        [Tooltip("Bán kính vòng đỏ báo trước: đứng trong vòng lúc cắn thì trúng.")]
        [SerializeField, Min(0.1f)] internal float biteRadius = 0.85f;
        [Tooltip("Thu mình bao nhiêu giây trước khi lao (vòng đỏ hiện suốt lúc đó).")]
        [SerializeField, Min(0.1f)] internal float windup = 0.65f;
        [Tooltip("Một con cắn xong phải nghỉ chừng này giây mới cắn tiếp.")]
        [SerializeField, Min(0f)] internal float cooldown = 1.8f;
        [Tooltip("Cắn xong đứng thu mình về chừng này giây: lúc người chơi phản đòn.")]
        [SerializeField, Min(0.1f)] internal float recover = 0.55f;
        [Tooltip("Xoay người nhanh bao nhiêu độ mỗi giây.")]
        [SerializeField, Min(10f)] internal float turnSpeed = 540f;
        [Tooltip("Bao nhiêu con trong bầy được lao vào cùng một lúc.")]
        [SerializeField, Min(1)] internal int biters = 1;

        [Header("Loài hiền (để 0 nếu loài này đánh lại)")]
        [Tooltip("Người chơi tới gần chừng này mét, hoặc đánh nó, thì cả đám quanh đó bỏ chạy. Không bao giờ đánh lại.")]
        [SerializeField, Min(0f)] internal float flee;
        [Tooltip("Bị đuổi liền chừng này giây mà chưa bắt được thì chui xuống hang, coi như hụt. Đánh trúng thì nó chui chậm hơn.")]
        [SerializeField, Min(1f)] internal float fleeSeconds = 9f;
        [Tooltip("Chui hang rồi thì sau chừng này giây hiện lại ở ổ.")]
        [SerializeField, Min(1f)] internal float hideSeconds = 40f;

        [Header("Loài bay (để 0 nếu loài này đi dưới đất)")]
        [Tooltip("Bay cao thêm chừng này mét so với hình vẽ (hình Độc Phong vốn đã cách đất 0,3 m). Vẫn bị vật chắn trên đường chặn lại.")]
        [SerializeField, Min(0f)] internal float hover;

        [Header("Tinh anh (để 0 nếu là quái thường)")]
        [Tooltip("Đứng vững: chỉ đòn nặng mới làm khựng, và chừng này giây mới khựng một lần; không bị hất lên, gần như không bị " +
                 "đẩy lùi, không bị trận của chiêu khoá chân. Đánh tại chỗ chứ không lao tới.")]
        [SerializeField, Min(0f)] internal float steady;
        [Tooltip("Đứng im giả làm cây, người chơi tới gần chừng này mét hoặc đánh nó thì mới hiện nguyên hình. Bỏ đuổi thì về ổ đứng giả lại.")]
        [SerializeField, Min(0f)] internal float disguise;

        [Header("Nấp trên cao (để 0 nếu loài này đi lại dưới đất)")]
        [Tooltip("Treo mình trên tán cây ngay trên ổ, người chơi tới gần chừng này mét thì thả tơ rơi xuống. Bỏ đuổi thì về ổ leo " +
                 "lên lại. Lúc nấp không bị nhắm, không bị đánh; dưới đất có bóng mờ và một sợi tơ để người tinh mắt nhận ra.")]
        [SerializeField, Min(0f)] internal float ambush;
        [Tooltip("Treo cao chừng này mét. Đặt ổ ở chỗ có tán cây phía trên.")]
        [SerializeField, Min(0.5f)] internal float perch = 4.6f;

        [Header("Phun nọc (để tầm xa nhất bằng 0 nếu loài này không phun)")]
        [Tooltip("Phun khi người chơi cách từ x tới y mét.")]
        [SerializeField] internal Vector2 spitRange;
        [SerializeField, Min(0f)] internal float spitDamage = 4f;
        [Tooltip("Bán kính vòng đỏ: đứng trong vòng lúc nọc rơi xuống thì trúng.")]
        [SerializeField, Min(0.1f)] internal float spitRadius = 0.8f;
        [SerializeField, Min(0.1f)] internal float spitWindup = 0.7f;
        [SerializeField, Min(0f)] internal float spitCooldown = 4.5f;

        [Header("Gọi rễ (để tầm xa nhất bằng 0 nếu loài này không có)")]
        [Tooltip("Cắm tay xuống đất gọi rễ khi người chơi cách từ x tới y mét. Rễ đâm lên từng chỗ một theo chân người chơi, vòng đỏ " +
                 "hiện trước ở mỗi chỗ.")]
        [SerializeField] internal Vector2 rootRange;
        [SerializeField, Min(0f)] internal float rootDamage = 12f;
        [SerializeField, Min(0.1f)] internal float rootRadius = 0.9f;
        [Tooltip("Mấy chỗ mỗi lần; còn dưới nửa máu thì thêm hai chỗ.")]
        [SerializeField, Min(1)] internal int rootCount = 3;
        [Tooltip("Vươn tay bao lâu trước khi cắm xuống đất.")]
        [SerializeField, Min(0.1f)] internal float rootWindup = 0.7f;
        [Tooltip("Vòng đỏ hiện bao lâu thì rễ đâm lên.")]
        [SerializeField, Min(0.1f)] internal float rootFuse = 0.85f;
        [Tooltip("Hai chỗ liền nhau cách bao nhiêu giây.")]
        [SerializeField, Min(0.05f)] internal float rootGap = 0.5f;
        [SerializeField, Min(0f)] internal float rootCooldown = 7f;

        [Header("Nổ bào tử (để 0 nếu loài này không có)")]
        [Tooltip("Thay vì lao cắn thì phồng mình rồi nổ tại chỗ, trúng trong bán kính biteRadius. Đám mây bào tử ở lại chừng này giây, " +
                 "đứng trong mây thì nhiễm độc. Hình mây vẽ cho bán kính 1,6 m.")]
        [SerializeField, Min(0f)] internal float sporeSeconds;

        [Header("Doạ trước khi đánh (để 0 nếu loài này thấy là đuổi)")]
        [Tooltip("Cuộn mình ngủ ở ổ. Người chơi vào tầm nhìn thì mới chỉ ngóc đầu doạ, lại gần trong chừng này mét (hoặc đánh nó) thì cả " +
                 "bầy đánh; lùi ra thì thôi.")]
        [SerializeField, Min(0f)] internal float threat;
        [Tooltip("Doạ chừng này giây mà người chơi vẫn đứng đó thì đánh.")]
        [SerializeField, Min(0.5f)] internal float threatSeconds = 4f;

        [Header("Giậm sóng (để tầm xa nhất bằng 0 nếu loài này không có)")]
        [Tooltip("Chồm lên giậm hai chân trước khi người chơi cách từ x tới y mét: một vòng sóng lan ra trên mặt đất. Nhảy qua, đứng ngoài " +
                 "tầm sóng hoặc nép sau vật chắn thì không trúng.")]
        [SerializeField] internal Vector2 waveRange;
        [SerializeField, Min(0f)] internal float waveDamage = 14f;
        [Tooltip("Sóng lan xa bao nhiêu mét, mỗi giây bao nhiêu mét.")]
        [SerializeField, Min(1f)] internal float waveReach = 6.5f;
        [SerializeField, Min(0.5f)] internal float waveSpeed = 5f;
        [SerializeField, Min(0.1f)] internal float waveWindup = 0.9f;
        [SerializeField, Min(0f)] internal float waveCooldown = 8f;

        [Header("Xoay mai (để tầm xa nhất bằng 0 nếu loài này không có)")]
        [Tooltip("Thụt vào mai rồi xoay tròn lao tới khi người chơi cách từ x tới y mét, đụng vật chắn thì nảy lại. Hết xoay thì chui ra, " +
                 "đứng ngẩn một lúc.")]
        [SerializeField] internal Vector2 spinRange;
        [SerializeField, Min(0f)] internal float spinDamage = 16f;
        [Tooltip("Đứng trong chừng này mét quanh cái mai đang xoay thì trúng.")]
        [SerializeField, Min(0.1f)] internal float spinRadius = 1.1f;
        [SerializeField, Min(0.1f)] internal float spinSpeed = 5.6f;
        [SerializeField, Min(0.1f)] internal float spinSeconds = 3.2f;
        [SerializeField, Min(0.1f)] internal float spinWindup = 0.9f;
        [SerializeField, Min(0f)] internal float spinCooldown = 12f;
        [Tooltip("Lúc ở trong mai chỉ mất chừng này phần sát thương.")]
        [SerializeField, Range(0f, 1f)] internal float shellGuard = 0.35f;

        [Header("Đuôi quật sau lưng (để tầm bằng 0 nếu loài này không có)")]
        [Tooltip("Người chơi vòng ra sau lưng trong chừng này mét thì đuôi quật tới. Loài có đuôi rắn thì chỉ cú này mới có độc.")]
        [SerializeField, Min(0f)] internal float tailReach;
        [SerializeField, Min(0f)] internal float tailDamage = 10f;
        [SerializeField, Min(0.1f)] internal float tailRadius = 0.8f;
        [SerializeField, Min(0.1f)] internal float tailWindup = 0.6f;
        [SerializeField, Min(0f)] internal float tailCooldown = 3f;

        [Header("Độc (để 0 nếu loài này không có độc)")]
        [Tooltip("Bị cắn hay trúng nọc mà mất khí huyết thì mỗi giây mất thêm chừng này. Hộ thể đỡ hết cú đánh thì không trúng độc.")]
        [SerializeField, Min(0f)] internal float poisonPerSecond;
        [Tooltip("Độc kéo dài bao nhiêu giây. Trúng lần nữa thì tính lại từ đầu, không cộng dồn.")]
        [SerializeField, Min(0f)] internal float poisonSeconds;

        [Header("Khi thắng")]
        [SerializeField] internal List<Drop> drops = new();
        [Tooltip("Sống lại sau chừng này giây, tính theo giờ thật (tắt game vẫn tính).")]
        [SerializeField, Min(1)] internal int respawnSeconds = 180;

        [Header("Hình (Tools/Blender/quai_dong.py)")]
        [SerializeField] internal Texture2D atlas;
        [Tooltip("Tệp json đi cùng tấm ảnh: chỗ và tâm xoay của từng khung hình.")]
        [SerializeField] internal TextAsset frames;
        [Tooltip("Đi hết một vòng hoạt ảnh thì tiến bao nhiêu mét (để chân không trượt trên đất).")]
        [SerializeField, Min(0.1f)] internal float walkStride = 0.77f;
        [SerializeField, Min(0.1f)] internal float runStride = 2.58f;
        [Tooltip("Dài, rộng của bóng dưới đất (m).")]
        [SerializeField] internal Vector2 shadow = new(1.9f, 0.85f);
        [Tooltip("Từ giữa thân tới mõm (m): lao tới thì mõm vừa chạm giữa vòng đỏ.")]
        [SerializeField, Min(0f)] internal float muzzle = 0.85f;
        [Tooltip("Nửa bề ngang thân (m), để tính trúng đòn.")]
        [SerializeField, Min(0.05f)] internal float radius = 0.38f;

        [Header("Các bầy")]
        [SerializeField] internal List<Camp> camps = new();

        internal bool Ambushes => ambush > 0f;
        internal bool Spits => spitRange.y > 0f;
        internal bool Steady => steady > 0f;
        internal bool Disguised => disguise > 0f;
        internal bool Roots => rootRange.y > 0f;
        internal bool Timid => flee > 0f;
        internal bool Flies => hover > 0f;
        internal bool Bursts => sporeSeconds > 0f;
        internal bool Threatens => threat > 0f;
        internal bool Shelled => spinRange.y > 0f;
        internal bool Lashes => tailReach > 0f;

        public string Id => id;
        public string Title => title;
    }
}
