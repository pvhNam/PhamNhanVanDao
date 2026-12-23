using System;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.Interaction;
using UnityEngine;

namespace PhamNhanVanDao.Quests
{
    /// <summary>Loại mục tiêu. Lưu trong asset thành số: chỉ thêm loại mới vào cuối.</summary>
    public enum ObjectiveKind
    {
        /// <summary>Nói chuyện với một NPC (theo mã NPC). NPC nói <c>lines</c> của mục tiêu thay cho lời thường.</summary>
        Talk,
        /// <summary>Đi tới trong bán kính quanh một điểm trên mặt bằng tông môn.</summary>
        Reach,
        /// <summary>Thắng một đối thủ (theo mã trong sự kiện EnemyDefeated).</summary>
        Defeat,
        /// <summary>Đạt tới một cảnh giới và tầng.</summary>
        Realm,
        /// <summary>Có đủ <c>count</c> món vật phẩm (mã trong <c>target</c>) trong túi. Đã có sẵn từ trước cũng tính.</summary>
        Collect
    }

    /// <summary>
    /// Một nhiệm vụ phụ, khai báo bằng dữ liệu: ai giao, điều kiện nhận, các mục tiêu (làm lần lượt) và phần thưởng.
    /// Asset đặt trong <c>Assets/Data/Resources/NhiemVu</c>, sửa trong Inspector. Tạo mới: chuột phải trong Project →
    /// Create → Phàm Nhân Vấn Đạo → Nhiệm vụ. Tiến độ lúc chơi nằm trong bản lưu (<see cref="QuestLog"/>), theo
    /// <see cref="id"/>: đã phát hành thì đừng đổi mã, đừng xoá hay chèn mục tiêu vào giữa nhiệm vụ người chơi đang làm.
    /// </summary>
    [CreateAssetMenu(fileName = "NhiemVu", menuName = "Phàm Nhân Vấn Đạo/Nhiệm vụ")]
    public sealed class QuestDefinition : ScriptableObject
    {
        [Serializable]
        public struct Objective
        {
            [SerializeField] internal ObjectiveKind kind;
            [Tooltip("Talk: mã NPC. Defeat: mã đối thủ. Reach: tên chỗ cần tới (hiện trong sổ). Collect: mã vật phẩm.")]
            [SerializeField] internal string target;
            [Tooltip("Dòng hiện trong sổ nhiệm vụ. Để trống thì tự viết theo loại mục tiêu.")]
            [SerializeField] internal string text;
            [Tooltip("Reach: tâm vùng cần tới, toạ độ mặt bằng tông môn (như chỗ đứng NPC).")]
            [SerializeField] internal Vector2 point;
            [Tooltip("Reach: bán kính vùng cần tới.")]
            [SerializeField, Min(0.5f)] internal float radius;
            [Tooltip("Defeat: số trận phải thắng sau khi nhận. Để 1 thì trận đã thắng từ trước cũng tính. " +
                     "Collect: số món cần có trong túi.")]
            [SerializeField, Min(1)] internal int count;
            [Tooltip("Realm: cảnh giới cần đạt.")]
            [SerializeField] internal Realm realm;
            [Tooltip("Realm: tầng cần đạt (Luyện Khí 1–9; Trúc Cơ trở lên 1 sơ kỳ, 2 trung kỳ, 3 hậu kỳ).")]
            [SerializeField, Range(0, 9)] internal int stage;
            [Tooltip("Talk: lời NPC nói khi người chơi tới làm mục tiêu này. Người nói để trống là NPC đó.")]
            [SerializeField] internal DialogueData.Line[] lines;
            [Tooltip("Collect: lấy số vật phẩm này khỏi túi khi xong nhiệm vụ (nộp đồ). Bỏ trống thì người chơi giữ lại.")]
            [SerializeField] internal bool consume;

            internal int Needed => Mathf.Max(1, count);
        }

        [Serializable]
        public struct ItemReward
        {
            [Tooltip("Mã vật phẩm, theo ItemDefinition trong Assets/Data/Resources/VatPham.")]
            [SerializeField] internal string itemId;
            [SerializeField, Min(1)] internal int quantity;
        }

        [Tooltip("Mã cố định, ghi vào tệp lưu. Không dấu, không khoảng trắng, không đổi sau khi phát hành.")]
        [SerializeField] internal string id = "";
        [SerializeField] internal string title = "";
        [Tooltip("Tóm tắt hiện trong sổ nhiệm vụ (J).")]
        [SerializeField, TextArea(2, 4)] internal string summary = "";

        [Header("Người giao")]
        [Tooltip("Mã NPC giao nhiệm vụ. Nói chuyện với NPC này khi đủ điều kiện là nhận.")]
        [SerializeField] internal string giver = "";
        [Tooltip("Lời NPC nói lúc giao việc. Người nói để trống là NPC giao.")]
        [SerializeField] internal DialogueData.Line[] offer = Array.Empty<DialogueData.Line>();

        [Header("Điều kiện nhận")]
        [Tooltip("Mã các nhiệm vụ phải xong trước.")]
        [SerializeField] internal string[] after = Array.Empty<string>();
        [SerializeField] internal Realm minRealm;
        [SerializeField, Range(0, 9)] internal int minStage;
        [SerializeField] internal SectRank minRank;

        [Header("Mục tiêu (làm lần lượt)")]
        [SerializeField] internal Objective[] objectives = Array.Empty<Objective>();

        [Header("Phần thưởng")]
        [SerializeField, Min(0)] internal int merit;
        [Tooltip("Tu vi cộng vào PlayerState.cultivationXP.")]
        [SerializeField, Min(0)] internal int cultivation;
        [SerializeField] internal ItemReward[] items = Array.Empty<ItemReward>();

        public string Id => id;
        public string Title => title;
    }
}
