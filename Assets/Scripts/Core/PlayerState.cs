using System;
using PhamNhanVanDao.Player;
using PhamNhanVanDao.World;
using UnityEngine;

namespace PhamNhanVanDao.Core
{
    /// <summary>
    /// Cảnh giới tu luyện. Lưu thành số trong tệp lưu: chỉ thêm cảnh giới mới vào cuối, không đổi thứ tự.
    /// </summary>
    internal enum Realm
    {
        PhamNhan,
        LuyenKhi,
        TrucCo,
        KetDan,
        NguyenAnh
    }

    /// <summary>
    /// Thân phận trong tông môn. Lưu thành số như <see cref="Realm"/>: chỉ thêm vào cuối.
    /// </summary>
    internal enum SectRank
    {
        ChuaNhapMon,
        TapDich,
        NgoaiMon,
        NoiMon,
        ChanTruyen
    }

    /// <summary>
    /// Trạng thái của người chơi theo hợp đồng dữ liệu trong PLANNING.md: mã, tên, máu, linh lực, cảnh giới, tầng,
    /// tu vi, thân phận trong tông và túi đồ. Sư phụ nằm ở <see cref="PeakProgress.school"/>. Chỉ có một bản, nằm
    /// trong <see cref="SaveGame.Current"/>; sửa xong thì gọi <see cref="SaveGame.Save"/>.
    /// </summary>
    [Serializable]
    internal sealed class PlayerState
    {
        public const float MaxHp = 100f;
        public const float MaxQi = 100f;

        public string id = "player_01";
        public string name = "";
        public float hp = MaxHp;
        public float qi;
        public Realm realm;
        /// <summary>Tầng trong cảnh giới: Luyện Khí 1–9; Trúc Cơ trở lên 1 = sơ kỳ, 2 = trung kỳ, 3 = hậu kỳ.</summary>
        public int stage;
        public int cultivationXP;
        public SectRank sectRank;
        public HeroBag bag = new();

        /// <summary>Sửa giá trị hỏng hoặc thiếu sau khi đọc tệp lưu.</summary>
        internal void Validate()
        {
            if (string.IsNullOrEmpty(id)) id = "player_01";
            name ??= "";
            hp = Mathf.Clamp(hp, 0f, MaxHp);
            qi = Mathf.Clamp(qi, 0f, MaxQi);
            if (!Enum.IsDefined(typeof(Realm), realm)) realm = Realm.PhamNhan;
            if (!Enum.IsDefined(typeof(SectRank), sectRank)) sectRank = SectRank.ChuaNhapMon;
            stage = Mathf.Max(0, stage);
            cultivationXP = Mathf.Max(0, cultivationXP);
            bag ??= new HeroBag();
            bag.Validate();
        }

        /// <summary>
        /// Nâng cảnh giới và thân phận theo các mốc của cốt truyện (cùng mốc với <see cref="SectStory.Rank"/>).
        /// Chỉ nâng, không hạ, để sau này hệ thống tu luyện có thể đưa người chơi đi xa hơn truyện.
        /// </summary>
        internal void FollowStory(ChapterStep step, bool announce)
        {
            if (step >= ChapterStep.Water) Promote(SectRank.TapDich);
            if (step >= ChapterStep.Duel) Promote(SectRank.NgoaiMon);
            if (step >= ChapterStep.Elder) Promote(SectRank.NoiMon);

            var (toRealm, toStage) =
                step >= ChapterStep.Inner ? (Realm.TrucCo, 3) :
                step >= ChapterStep.Outer ? (Realm.LuyenKhi, 9) :
                step >= ChapterStep.Jade ? (Realm.LuyenKhi, 5) :
                step >= ChapterStep.Breath ? (Realm.LuyenKhi, 1) :
                (Realm.PhamNhan, 0);
            if (toRealm < realm || toRealm == realm && toStage <= stage) return;
            realm = toRealm;
            stage = toStage;
            if (announce) GameEvents.RaiseRealmChanged(realm, stage);
        }

        private void Promote(SectRank rank)
        {
            if (rank > sectRank) sectRank = rank;
        }
    }
}
