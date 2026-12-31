using System;
using System.Collections.Generic;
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
        NguyenAnh,
        HoaThan,
        LuyenHu,
        HopThe,
        DaiThua,
        ChanTien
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
    /// tu vi, thân phận trong tông, trang bị (<see cref="bag"/>) và túi vật phẩm (<see cref="inventory"/>). Sư phụ nằm
    /// ở <see cref="PeakProgress.school"/>. Chỉ có một bản, nằm trong <see cref="SaveGame.Current"/>; sửa xong thì gọi
    /// <see cref="SaveGame.Save"/>.
    /// </summary>
    [Serializable]
    internal sealed class PlayerState
    {
        public const float MaxHp = 100f;
        public const float MaxQi = 100f;
        /// <summary>Linh lực tự hồi mỗi giây khi nghỉ tay.</summary>
        public const float QiRegenPerSecond = 3f;
        /// <summary>Tiêu linh lực xong phải nghỉ chừng này giây mới bắt đầu hồi.</summary>
        public const float QiRegenDelay = 1.5f;
        /// <summary>Khí huyết tự hồi mỗi giây (sau trận nhiệm vụ, hoặc bị quái cắn).</summary>
        public const float HpRegenPerSecond = 1f;
        /// <summary>Bị đánh xong phải yên chừng này giây khí huyết mới tự hồi.</summary>
        public const float HpRegenDelay = 5f;

        public string id = "player_01";
        public string name = "";
        public float hp = MaxHp;
        public float qi;
        public Realm realm;
        /// <summary>Tầng trong cảnh giới: Luyện Khí 1–9; Trúc Cơ trở lên 1 = sơ kỳ, 2 = trung kỳ, 3 = hậu kỳ.</summary>
        public int stage;
        // Tổng tu vi kiếm được (kể cả nhiệm vụ) và phần đã dùng. Tệp cũ có spent = 0.
        public int cultivationXP;
        public int cultivationSpent;
        // Mỗi bit ứng với một dị hỏa trong Hỏa phổ. Tệp cũ bắt đầu từ 0.
        public int collectedFires;
        // Sau Kim Liên, chỉ tu luyện, đan dược hoặc hồi lực chủ động mới nạp lại khí.
        // Lưu cùng thanh linh lực để việc tải lại màn chơi không bật tự hồi.
        public bool lotusExhausted;
        internal int FreeXP => cultivationXP - cultivationSpent;
        internal int Level => CultivationPath.Level(realm, stage);
        internal float HpLimit => MaxHp + CultivationPath.HpBonus(Level, realm);
        internal float QiLimit => MaxQi + CultivationPath.QiBonus(Level, realm);
        internal float PowerFactor => 1f + CultivationPath.AttackBonus(Level, realm) * .01f;
        public SectRank sectRank;
        /// <summary>Kiếm, đạo bào, ngọc bội đang dùng.</summary>
        public HeroBag bag = new();
        /// <summary>Vật phẩm đang có (đan dược, nguyên liệu, vật nhiệm vụ). Thêm bớt qua <c>ItemBook</c>.</summary>
        public Inventory inventory = new();
        /// <summary>
        /// Chỗ đã đi qua ngoài thế giới (bản đồ M phủ sương chỗ chưa tới): dãy bit base64, mỗi bit một ô vuông của lưới
        /// bản đồ thế giới (<c>WorldMap</c>). Lưới đổi cỡ thì chuỗi cũ bị bỏ, đi lại từ đầu.
        /// </summary>
        public string worldSeen = "";
        /// <summary>Mã các truyền tống trận ngoài thế giới đã kích hoạt (đứng lên trận một lần), dịch chuyển tới được.</summary>
        public List<string> worldArrays = new();
        /// <summary>Mã các cảnh đỉnh ngoài thế giới đã tới (<c>CanhDinh</c>): lần đầu mới hiện tên.</summary>
        public List<string> sightsSeen = new();

        // lúc (Time.time) bắt đầu được hồi linh lực; chỉ dùng lúc chơi, không ghi vào tệp lưu
        [NonSerialized] private float qiRestUntil;
        // tương tự cho khí huyết, tính từ lần bị đánh gần nhất
        [NonSerialized] private float hpRestUntil;

        /// <summary>Sửa giá trị hỏng hoặc thiếu sau khi đọc tệp lưu.</summary>
        internal void Validate()
        {
            if (string.IsNullOrEmpty(id)) id = "player_01";
            name ??= "";
            if (!Enum.IsDefined(typeof(Realm), realm)) realm = Realm.PhamNhan;
            if (!Enum.IsDefined(typeof(SectRank), sectRank)) sectRank = SectRank.ChuaNhapMon;
            stage = realm == Realm.PhamNhan ? 0 : Mathf.Clamp(stage, 1, CultivationPath.Stages(realm));
            hp = Mathf.Clamp(hp, 0f, HpLimit);
            qi = Mathf.Clamp(qi, 0f, QiLimit);
            if (qi >= QiLimit) lotusExhausted = false;
            cultivationXP = Mathf.Max(0, cultivationXP);
            cultivationSpent = Mathf.Clamp(cultivationSpent, 0, cultivationXP);
            collectedFires &= SkillTrial.NineLotus.All;
            bag ??= new HeroBag();
            bag.Validate();
            inventory ??= new Inventory();
            inventory.Validate();
            worldSeen ??= "";
            worldArrays ??= new List<string>();
            var seen = new HashSet<string>();
            worldArrays.RemoveAll(id => string.IsNullOrEmpty(id) || !seen.Add(id));
            sightsSeen ??= new List<string>();
            seen.Clear();
            sightsSeen.RemoveAll(id => string.IsNullOrEmpty(id) || !seen.Add(id));
        }

        /// <summary>
        /// Tiêu linh lực nếu đủ. Thiếu thì không trừ gì, phát <see cref="GameEvents.QiShort"/> và trả về false.
        /// Chưa ghi tệp: linh lực đổi liên tục, nó được lưu cùng lần <see cref="SaveGame.Save"/> kế tiếp.
        /// </summary>
        internal bool TrySpendQi(float amount)
        {
            if (qi < amount)
            {
                GameEvents.RaiseQiShort();
                return false;
            }
            if (qi >= QiLimit) lotusExhausted = false;
            qi -= amount;
            qiRestUntil = Time.time + QiRegenDelay;
            return true;
        }

        internal bool TrySpendLotus()
        {
            if (!TrySpendQi(QiLimit)) return false;
            qi = 0f;
            lotusExhausted = true;
            return true;
        }

        /// <summary>Hồi linh lực theo thời gian, sau quãng nghỉ <see cref="QiRegenDelay"/> kể từ lần tiêu gần nhất.</summary>
        internal void RegenerateQi(float deltaTime)
        {
            if (qi >= QiLimit)
            {
                lotusExhausted = false;
                return;
            }
            if (lotusExhausted || Time.time < qiRestUntil) return;
            qi = Mathf.Min(QiLimit, qi + QiRegenPerSecond * deltaTime);
        }

        /// <summary>
        /// Trừ khí huyết, trả về true nếu vừa hết. Đòn đánh vào nhân vật đi qua <c>HeroHealth.Hurt</c> (tính giảm đòn, hộ thể)
        /// chứ không gọi thẳng hàm này. Chưa ghi tệp: khí huyết được lưu cùng lần <see cref="SaveGame.Save"/> kế tiếp.
        /// </summary>
        internal bool LoseHp(float amount)
        {
            if (amount <= 0f || hp <= 0f) return false;
            hp = Mathf.Max(0f, hp - amount);
            hpRestUntil = Time.time + HpRegenDelay;
            return hp <= 0f;
        }

        /// <summary>Hồi khí huyết theo thời gian, sau quãng yên <see cref="HpRegenDelay"/> kể từ lần bị đánh gần nhất.</summary>
        internal void RegenerateHp(float deltaTime)
        {
            if (Time.time < hpRestUntil) return;
            if (hp < HpLimit) hp = Mathf.Min(HpLimit, hp + HpRegenPerSecond * deltaTime);
        }

        internal void GainCultivation(int amount)
        {
            cultivationXP += Mathf.Clamp(amount, 0, int.MaxValue - cultivationXP);
        }

        /// <summary>
        /// Giữ các mốc tu luyện trong truyện và bản lưu cũ. Không hạ cảnh giới người chơi đã tự luyện.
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
                (Realm.PhamNhan, 0);
            if (toRealm < realm || toRealm == realm && toStage <= stage) return;
            float oldHp = HpLimit, oldQi = QiLimit;
            realm = toRealm;
            stage = toStage;
            if (announce)
            {
                hp += HpLimit - oldHp;
                qi += QiLimit - oldQi;
            }
            if (announce) GameEvents.RaiseRealmChanged(realm, stage);
        }

        private void Promote(SectRank rank)
        {
            if (rank > sectRank) sectRank = rank;
        }
    }
}
