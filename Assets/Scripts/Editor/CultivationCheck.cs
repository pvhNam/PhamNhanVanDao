using System;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.SkillTrial;
using PhamNhanVanDao.UI;
using PhamNhanVanDao.World;
using UnityEditor;
using UnityEngine;

namespace PhamNhanVanDao.EditorTools
{
    // Mô phỏng với nhân vật riêng, không ghi save0 và không phát sự kiện cho nhiệm vụ đang chơi.
    internal static class CultivationCheck
    {
        private const string PreviewMenu = "Tools/Phàm Nhân Vấn Đạo/Xem đột phá/";
        [MenuItem(PreviewMenu + "1. Phàm nhân → Luyện Khí")] private static void First() => Preview(Realm.LuyenKhi);
        [MenuItem(PreviewMenu + "2. Luyện Khí → Trúc Cơ")] private static void Second() => Preview(Realm.TrucCo);
        [MenuItem(PreviewMenu + "3. Trúc Cơ → Kim Đan")] private static void Third() => Preview(Realm.KetDan);
        [MenuItem(PreviewMenu + "4. Kim Đan → Nguyên Anh")] private static void Fourth() => Preview(Realm.NguyenAnh);
        [MenuItem(PreviewMenu + "5. Nguyên Anh → Hóa Thần")] private static void Fifth() => Preview(Realm.HoaThan);
        [MenuItem(PreviewMenu + "6. Hóa Thần → Luyện Hư")] private static void Sixth() => Preview(Realm.LuyenHu);
        [MenuItem(PreviewMenu + "7. Luyện Hư → Hợp Thể")] private static void Seventh() => Preview(Realm.HopThe);
        [MenuItem(PreviewMenu + "8. Hợp Thể → Đại Thừa")] private static void Eighth() => Preview(Realm.DaiThua);
        [MenuItem(PreviewMenu + "9. Đại Thừa → Chân Tiên")] private static void Ninth() => Preview(Realm.ChanTien);

        private static void Preview(Realm target)
        {
            if (!EditorApplication.isPlaying || !GameHud.Instance || !TongMonView.Active)
            {
                Debug.LogWarning("Hãy nhấn Play và vào bản đồ Thanh Huyền Tông để xem đột phá.");
                return;
            }
            var trial = Cultivation.Preview(target, SaveGame.Player.bag.robe, true);
            if (!GameHud.Instance.PreviewBreakthrough(trial))
                Debug.LogWarning("Hãy đứng yên trên mặt đất và đóng các bảng đang mở để xem đột phá.");
        }

        [MenuItem("Tools/Phàm Nhân Vấn Đạo/Tự kiểm tra tu luyện")]
        public static void Run()
        {
            var p = new PlayerState();
            var session = new Cultivation(p, true, true);
            session.Press();
            Require(session.Phase == CultivationPhase.Gathering, "Thiếu tu vi vẫn cho đột phá");
            session.Tick(1);
            Require(p.FreeXP == 11, "Tốc độ khi có sư phụ và ở gần trận");
            p.GainCultivation(27);
            session.Press();
            // Bấm sớm và spam phím đều không được tính đỡ sét.
            for (int i = 0; !session.Finished && i < 900; i++)
            {
                session.Tick(.04f);
                session.Press();
            }
            Require(session.Phase == CultivationPhase.Failure && session.Blocked == 0 &&
                p.hp < 100 && p.hp >= 1 && p.Level == 0 && p.FreeXP == 38, "Trượt sét và giữ tu vi");
            session.Tick(3);
            session.Press();
            Finish(session, .033f, 1);
            Require(p.Level == 1 && p.FreeXP == 8 && session.Blocked == 2 &&
                !session.BlockedAt(0) && session.BlockedAt(1) && session.BlockedAt(2), "Đỡ đúng hai đạo cuối, giữ tu vi dư");

            var old = JsonUtility.FromJson<PlayerState>("{\"realm\":1,\"stage\":9,\"cultivationXP\":67}");
            old.Validate();
            Require(old.FreeXP == 67 && new CultivationPath(old).To == Realm.TrucCo, "Bản lưu thiếu trường mới");
            var story = new SectStory { step = ChapterStep.Study };
            Require(story.CultivationGoal(old) != null, "Điều kiện Trúc Cơ");
            old.realm = Realm.TrucCo;
            old.stage = 3;
            Require(story.CultivationGoal(old) == null, "Đã đạt yêu cầu Nội Môn");

            int major = 0, minor = 0, notifications = 0;
            int lastPenalty = 0, lastRequired = 0;
            var visions = new System.Collections.Generic.HashSet<string>();
            p = new PlayerState();
            session = new Cultivation(p, false, false);
            session.Advanced += (_, _) => notifications++;
            for (int i = 0; i < 31; i++)
            {
                var path = session.Path;
                Require(!path.Complete && !session.Ready && path.Cost > 0, "Cửa ải " + i);
                float hp = p.HpLimit, qi = p.QiLimit;
                p.GainCultivation(path.Cost);
                session.Press();
                Finish(session, i % 2 == 0 ? .016f : .1f, 0);
                Require(session.Strikes == path.Bolts && p.Level == i+1 && p.FreeXP == 0 &&
                    notifications == i+1 && p.hp == hp + path.HpGain && p.qi == qi + path.QiGain, "Sai mốc " + i);
                if (path.Major)
                {
                    Require(visions.Add(path.Manifestation) && path.Manifestation.Length > 0, "Trùng dị tượng " + path.To);
                    Require(path.DamagePercent > lastPenalty && path.Required >= lastRequired &&
                        path.Required < path.Bolts && path.Bolts <= 9, "Độ khó " + path.To);
                    CheckThreshold(path);
                    CheckPreview(path);
                    lastPenalty = path.DamagePercent;
                    lastRequired = path.Required;
                    major++;
                }
                else
                {
                    Require(path.Bolts == 0 && path.Required == 0 && path.DamagePercent == 0, "Tiểu cảnh giới");
                    minor++;
                }
                session.Tick(session.ResultSeconds + .1f);
            }
            session.Press();
            session.Tick(10);
            Require(major == 9 && minor == 22 && lastRequired == 8 && session.Path.Complete && !session.Ready &&
                p.realm == Realm.ChanTien && p.FreeXP == 0 && notifications == 31, "Giới hạn Chân Tiên");
            p = JsonUtility.FromJson<PlayerState>(JsonUtility.ToJson(p));
            p.Validate();
            p.FollowStory(ChapterStep.Inner, false);
            Require(p.Level == 31 && p.FreeXP == 0 && p.hp == p.HpLimit && p.qi == p.QiLimit, "Nạp lại và đồng bộ truyện");
            var arena = new TrialState();
            arena.Reset();
            float normal = arena.OutgoingDamage(100, 0);
            arena.Carry(p.hp,p.qi,p.HpLimit,p.QiLimit,p.PowerFactor);
            Require(arena.Health == p.hp && arena.Qi == p.qi && arena.OutgoingDamage(100,0) > normal, "Chỉ số trận nhiệm vụ");
            arena.Reset();
            Require(arena.OutgoingDamage(100,0) == normal && arena.QiLimit == TrialState.MaxQi, "Sân luyện tự do");
            Debug.Log("[Tu luyện] Đạt 22 tiểu cảnh giới, 9 đại cảnh giới, thử lại, lưu tiến độ và chỉ số chiến đấu.");
        }

        private static void CheckPreview(CultivationPath path)
        {
            var watch = Cultivation.Preview(path.To, 2, true);
            var play = Cultivation.Preview(path.To, 3, false);
            if (path.To == Realm.HopThe)
            {
                foreach (string fish in new[]{"KoiFire","KoiIce"})
                {
                    var sheet=Resources.Load<Texture2D>("SkillTrial/PixelFX/"+fish);
                    Require(sheet && sheet.width==8*184 && sheet.height==8*184 &&
                        sheet.filterMode==FilterMode.Point && sheet.mipmapCount==1, "Hoạt ảnh cá " + fish);
                }
            }
            Require(watch.IsPreview && watch.Player.bag.robe == 2 && !watch.Manifesting, "Xem thử " + path.To);
            if (path.To == Realm.HoaThan)
            {
                Require(watch.Phase == CultivationPhase.Channel && watch.Strikes == 0, "Phải xem đủ sáu đạo Lục Hợp");
                for (int i=0; !watch.Finished && i<1200; i++) watch.Tick(.03f);
                Require(watch.Manifesting && watch.Blocked == 6 && watch.ResultSeconds > 28.5f,
                    "Tự độ đủ sáu đạo trước khi hiện Bát Tướng");
                var skip = Cultivation.Preview(path.To, 1, true);
                skip.Tick(.6f);
                skip.Press();
                Require(!skip.WatchingStorm && skip.LastWave && skip.Blocked == 5 && skip.Guarded,
                    "Bỏ qua vẫn phải đỡ đủ các đạo trước");
            }
            else Require(watch.LastWave && watch.Guarded && watch.Blocked == path.Bolts-1, "Đạo cuối " + path.To);
            Require(play.IsPreview && play.Phase == CultivationPhase.Channel && play.Strikes == 0 &&
                play.Player.bag.robe == 3 && play.Player != watch.Player, "Tự độ kiếp " + path.To);
            Finish(watch,.03f,0);
            Require(play.Player.realm == path.From && play.Ready, "Hai lần thử phải độc lập");
            Require(watch.Revelation && watch.Finale==1 && watch.CrestAge<0 &&
                watch.CrestTime+.66f<watch.ResultSeconds-1.72f, "Thời điểm hiện dị tượng " + path.To);
            var timed = Cultivation.Preview(path.To, 1, true);
            Finish(timed,.017f,0);
            timed.Tick(timed.CrestTime);
            Require(timed.Recoil>0 && timed.Finale==1, "Chấn động khi vượt kiếp " + path.To);
            if (!timed.Manifesting)
            {
                var note=Resources.Load<AudioClip>("SkillTrial/Resonance/Realm"+path.To);
                Require(note && note.length>0 && note.length<timed.ResultSeconds-timed.CrestTime, "Âm thanh " + path.To);
                Require(timed.Homecoming==0 && timed.Recoil<=.3f && timed.AscensionLift>0 &&
                    timed.ResultSeconds>=5 && timed.ResultSeconds<10, "Nhịp hiện cảnh " + path.To);
            }
            timed.Tick(timed.ResultSeconds-timed.CrestTime-.87f);
            if (!timed.Manifesting)
                Require(timed.Homecoming==1 && timed.AscensionLift==0, "Hạ xuống trước khi mở bảng " + path.To);
            Require(timed.Finale==0 && timed.Phase==CultivationPhase.Success && timed.Recoil<.001f,
                "Hiện lại bảng chỉ số " + path.To);
            timed.Tick(1f);
            Require(!timed.Revelation && timed.Finale==0 && timed.Recoil==0 && timed.BodyFocus==0,
                "Trả lại góc nhìn " + path.To);
            if (path.To != Realm.HoaThan) return;
            Require(watch.Manifesting && watch.BodyGrowth == 0, "Nguyên Anh chưa bay lên");
            watch.Tick(Cultivation.SpiritRisen);
            Require(watch.BodyGrowth == 0, "Pháp thân hiện quá sớm");
            watch.Tick((Cultivation.BodyFormed-Cultivation.SpiritRisen)*.5f);
            Require(Mathf.Abs(watch.BodyGrowth-.5f)<.01f, "Pháp thân đang lớn dần");
            watch.Tick((Cultivation.BodyFormed-Cultivation.SpiritRisen)*.5f+.03f);
            Require(watch.BodyGrowth == 1 && watch.BodyFocus == 1, "Pháp thân đại thành");
            watch.Tick(watch.ResultSeconds);
            Require(!watch.Manifesting && watch.BodyFocus == 0, "Thu pháp thân và trả lại camera");
        }

        private static void CheckThreshold(CultivationPath path)
        {
            for (int attempt = 0; attempt < 2; attempt++)
            {
                var p = new PlayerState { realm = path.From, stage = path.Stage, cultivationXP = path.Cost };
                p.hp = p.HpLimit;
                int damage = Mathf.CeilToInt(p.HpLimit * path.DamagePercent / 100f);
                int target = path.Required - attempt;
                var trial = new Cultivation(p, false, false);
                trial.Press();
                int wave = 0;
                float window = 0;
                for (int frame=0; frame<2400 && !trial.Finished; frame++)
                {
                    if (trial.CanGuard) window += .02f;
                    if (window >= .38f && trial.CanGuard && trial.Strikes >= path.Bolts - target) trial.Press();
                    trial.Tick(.02f);
                    if (wave == trial.Strikes) continue;
                    wave++;
                    Require(window >= .38f && (wave != 1 || trial.LastDamage == damage), "Nhịp sét " + path.To);
                    window = 0;
                }
                Require(trial.Birth == (path.To == Realm.NguyenAnh && attempt == 0), "Thời điểm kết anh");
                Require(trial.Manifesting == (path.To == Realm.HoaThan && attempt == 0), "Điều kiện hóa thần");
                Require(trial.Revelation == (attempt==0) && (attempt==0 || trial.Finale==0 && trial.Recoil==0),
                    "Không phát dị tượng khi thất bại " + path.To);
                Require(trial.Finished && trial.Blocked == target && p.hp >= 1 && (attempt == 0
                    ? trial.Phase == CultivationPhase.Success && p.realm == path.To && p.FreeXP == 0
                    : trial.Phase == CultivationPhase.Failure && p.realm == path.From && p.FreeXP == path.Cost),
                    "Ngưỡng vượt kiếp " + path.To);
            }
        }

        private static void Finish(Cultivation session, float dt, int miss)
        {
            for (int i=0; !session.Finished && i<3000; i++)
            {
                if (session.CanGuard && session.Strikes >= miss) session.Press();
                session.Tick(dt);
            }
            Require(session.Phase == CultivationPhase.Success, "Chưa vượt ải " + session.Path.To);
        }

        private static void Require(bool ok, string step)
        {
            if (!ok) throw new InvalidOperationException("Lỗi tu luyện ở bước " + step);
        }
    }
}
