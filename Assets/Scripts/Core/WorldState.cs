using System;
using System.Collections.Generic;

namespace PhamNhanVanDao.Core
{
    /// <summary>Một mốc hồi: thứ có mã <see cref="id"/> dùng lại được từ giây Unix <see cref="readyAt"/> (giờ UTC).</summary>
    [Serializable]
    internal sealed class WorldTimer
    {
        public string id = "";
        public long readyAt;
    }

    /// <summary>
    /// Trạng thái của thế giới trong bản lưu (<c>SaveGame.Current.world</c>), tách khỏi dữ liệu riêng của người chơi
    /// (<see cref="PlayerState"/>) để sau này máy chủ giữ phần này khi chơi online.
    /// Hiện có giờ hồi của điểm hái, tính theo giờ thật nên vẫn mọc lại khi đang tắt game. Sẽ thêm: vùng và chỗ đứng,
    /// truyền tống trận đã mở, rương đã mở, giờ hồi của trùm (xem KE_HOACH_THE_GIOI.md, mục 5.7).
    /// Bản lưu cũ chưa có phần này thì mọi thứ đều sẵn sàng.
    /// </summary>
    [Serializable]
    internal sealed class WorldState
    {
        /// <summary>Các mốc hồi chưa tới. Mốc đã qua được dọn đi mỗi khi đặt mốc mới.</summary>
        public List<WorldTimer> timers = new();

        /// <summary>Giờ hiện tại, giây Unix UTC.</summary>
        internal static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        /// <summary>Còn bao nhiêu giây nữa thì <paramref name="id"/> dùng lại được (0: dùng được ngay).</summary>
        internal long SecondsLeft(string id, long now)
        {
            foreach (var timer in timers)
                if (timer.id == id) return Math.Max(0L, timer.readyAt - now);
            return 0L;
        }

        /// <summary>Đặt mốc: <paramref name="id"/> chưa dùng được cho tới <paramref name="now"/> + <paramref name="seconds"/>.</summary>
        internal void Wait(string id, long seconds, long now)
        {
            if (string.IsNullOrEmpty(id)) return;
            timers.RemoveAll(t => t.id == id || t.readyAt <= now);
            if (seconds > 0) timers.Add(new WorldTimer { id = id, readyAt = now + seconds });
        }

        internal void Validate()
        {
            timers ??= new List<WorldTimer>();
            timers.RemoveAll(t => t == null || string.IsNullOrEmpty(t.id));
            // trùng mã thì giữ mốc muộn nhất
            var latest = new Dictionary<string, WorldTimer>();
            foreach (var timer in timers)
                if (!latest.TryGetValue(timer.id, out var kept) || timer.readyAt > kept.readyAt) latest[timer.id] = timer;
            timers.RemoveAll(t => latest[t.id] != t);
        }
    }
}
