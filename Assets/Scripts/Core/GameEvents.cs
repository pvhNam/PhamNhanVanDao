using System;
using UnityEngine;

namespace PhamNhanVanDao.Core
{
    /// <summary>
    /// Sự kiện dùng chung giữa các hệ thống (hợp đồng trong PLANNING.md): hệ thống nào đổi trạng thái thì phát,
    /// nhiệm vụ và giao diện nghe để cập nhật. <c>ItemCollected</c> sẽ thêm khi túi đồ chuyển sang ItemDefinition.
    /// </summary>
    internal static class GameEvents
    {
        /// <summary>Thắng một đối thủ. Tham số là mã đối thủ, ví dụ <c>trieu_vu</c>.</summary>
        public static event Action<string> EnemyDefeated;

        /// <summary>Cảnh giới hoặc tầng của người chơi vừa tăng.</summary>
        public static event Action<Realm, int> RealmChanged;

        /// <summary>Định ngự kiếm, khinh công... mà không đủ linh lực. Giao diện nháy thanh linh lực.</summary>
        public static event Action QiShort;

        /// <summary>Vừa nhận một nhiệm vụ. Tham số là mã nhiệm vụ.</summary>
        public static event Action<string> QuestStarted;

        /// <summary>Nhiệm vụ vừa sang mục tiêu mới hoặc tăng số lần của mục tiêu đang làm.</summary>
        public static event Action<string> QuestAdvanced;

        /// <summary>Nhiệm vụ vừa xong và đã trao thưởng.</summary>
        public static event Action<string> QuestCompleted;

        internal static void RaiseEnemyDefeated(string enemyId) => EnemyDefeated?.Invoke(enemyId);
        internal static void RaiseRealmChanged(Realm realm, int stage) => RealmChanged?.Invoke(realm, stage);
        internal static void RaiseQiShort() => QiShort?.Invoke();
        internal static void RaiseQuestStarted(string questId) => QuestStarted?.Invoke(questId);
        internal static void RaiseQuestAdvanced(string questId) => QuestAdvanced?.Invoke(questId);
        internal static void RaiseQuestCompleted(string questId) => QuestCompleted?.Invoke(questId);

        // Project tắt nạp lại domain khi bấm Play: bỏ người nghe của lần chơi trước.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear()
        {
            EnemyDefeated = null;
            RealmChanged = null;
            QiShort = null;
            QuestStarted = null;
            QuestAdvanced = null;
            QuestCompleted = null;
        }
    }
}
