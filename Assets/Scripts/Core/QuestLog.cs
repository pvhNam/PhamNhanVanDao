using System;
using System.Collections.Generic;

namespace PhamNhanVanDao.Core
{
    /// <summary>Trạng thái một nhiệm vụ đã nhận. Lưu thành số: chỉ thêm giá trị mới vào cuối.</summary>
    internal enum QuestStatus
    {
        Active,
        Done
    }

    /// <summary>Một nhiệm vụ đã nhận: đang làm tới mục tiêu nào, được mấy lần.</summary>
    [Serializable]
    internal sealed class QuestRecord
    {
        public string id = "";
        public QuestStatus status;
        /// <summary>Mục tiêu đang làm. Mục tiêu làm lần lượt, bằng số mục tiêu là đã làm hết.</summary>
        public int objective;
        /// <summary>Số lần đã làm cho mục tiêu đang làm (ví dụ đã thắng 2 trong 3 trận).</summary>
        public int count;
    }

    /// <summary>
    /// Tiến độ nhiệm vụ trong bản lưu (<c>SaveGame.Current.quests</c>): mỗi nhiệm vụ đã nhận một dòng, cùng mã các đối
    /// thủ đã từng thắng. Định nghĩa nhiệm vụ (lời, mục tiêu, thưởng) nằm trong asset <c>QuestDefinition</c>, không lưu ở đây.
    /// Bản lưu cũ chưa có phần này thì bắt đầu với sổ trống.
    /// </summary>
    [Serializable]
    internal sealed class QuestLog
    {
        public List<QuestRecord> records = new();
        public List<string> beaten = new();

        internal QuestRecord Find(string id)
        {
            foreach (var record in records)
                if (record.id == id) return record;
            return null;
        }

        internal void Validate()
        {
            records ??= new List<QuestRecord>();
            beaten ??= new List<string>();
            var seen = new HashSet<string>();
            records.RemoveAll(r => r == null || string.IsNullOrEmpty(r.id) || !seen.Add(r.id));
            foreach (var record in records)
            {
                if (record.status < QuestStatus.Active || record.status > QuestStatus.Done) record.status = QuestStatus.Active;
                if (record.objective < 0) record.objective = 0;
                if (record.count < 0) record.count = 0;
            }
            beaten.RemoveAll(string.IsNullOrEmpty);
        }
    }
}
