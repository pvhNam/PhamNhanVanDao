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

        internal static void RaiseEnemyDefeated(string enemyId) => EnemyDefeated?.Invoke(enemyId);
        internal static void RaiseRealmChanged(Realm realm, int stage) => RealmChanged?.Invoke(realm, stage);

        // Project tắt nạp lại domain khi bấm Play: bỏ người nghe của lần chơi trước.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear()
        {
            EnemyDefeated = null;
            RealmChanged = null;
        }
    }
}
