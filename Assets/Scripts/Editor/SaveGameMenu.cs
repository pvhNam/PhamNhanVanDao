using System;
using System.Collections.Generic;
using System.IO;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.World;
using UnityEditor;
using UnityEngine;

namespace PhamNhanVanDao.EditorTools
{
    /// <summary>
    /// Menu Tools → Phàm Nhân Vấn Đạo → Lưu game: mở thư mục chứa tệp lưu, xoá tệp lưu để chơi lại từ đầu, và tự
    /// kiểm tra <see cref="SaveGame"/> (ghi rồi đọc lại, tệp hỏng, chuyển tiến độ cũ từ PlayerPrefs). Phần tự kiểm
    /// tra chạy trong một thư mục tạm, không đụng tới tệp lưu thật.
    /// </summary>
    internal static class SaveGameMenu
    {
        private const string Root = "Tools/Phàm Nhân Vấn Đạo/Lưu game/";

        [MenuItem(Root + "Mở thư mục lưu")]
        private static void Reveal()
        {
            Directory.CreateDirectory(SaveGame.Folder);
            EditorUtility.RevealInFinder(SaveGame.HasSave ? SaveGame.FilePath : SaveGame.Folder);
        }

        [MenuItem(Root + "Xoá bản lưu (chơi lại từ đầu)")]
        private static void Delete()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Lưu game", "Hãy dừng Play rồi mới xoá bản lưu.", "OK");
                return;
            }
            if (!EditorUtility.DisplayDialog("Xoá bản lưu",
                    "Xoá toàn bộ tiến độ trên máy này (cốt truyện, sư môn, túi đồ, cảnh giới)? Không lấy lại được.",
                    "Xoá", "Huỷ"))
                return;
            SaveGame.Delete();
            Debug.Log($"[Lưu game] Đã xoá bản lưu trong {SaveGame.Folder}. Lần Play tới sẽ bắt đầu từ đầu.");
        }

        [MenuItem(Root + "Tự kiểm tra lưu game")]
        private static void SelfTest()
        {
            var results = new List<(bool ok, string what)>();
            string root = Path.Combine(Path.GetTempPath(), "PNVD_KiemTraLuuGame_" + Guid.NewGuid().ToString("N"));
            var logger = Debug.unityLogger;
            bool logging = logger.logEnabled;
            logger.logEnabled = false; // các ca tệp hỏng cố ý sinh cảnh báo
            try
            {
                Run(root, (ok, what) => results.Add((ok, what)));
            }
            catch (Exception e)
            {
                results.Add((false, "Lỗi bất ngờ: " + e));
            }
            finally
            {
                logger.logEnabled = logging;
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }

            int failed = 0;
            foreach (var (ok, what) in results)
            {
                if (ok) Debug.Log("[Tự kiểm tra lưu game] ĐẠT  " + what);
                else
                {
                    failed++;
                    Debug.LogError("[Tự kiểm tra lưu game] HỎNG  " + what);
                }
            }
            string summary = failed == 0
                ? $"Đạt cả {results.Count} mục."
                : $"{failed} / {results.Count} mục hỏng. Xem Console để biết mục nào.";
            Debug.Log("[Tự kiểm tra lưu game] " + summary);
            EditorUtility.DisplayDialog("Tự kiểm tra lưu game", summary, "OK");
        }

        private static void Run(string root, Action<bool, string> check)
        {
            // 1. Chưa có gì: bắt đầu mới.
            string dir = Folder(root, "moi");
            var data = SaveGame.LoadFrom(dir, null, out bool migrated);
            check(!migrated && data.story.step == ChapterStep.Home && data.player.bag.pills == 3 &&
                  data.player.realm == Realm.PhamNhan && data.version == SaveGame.Version,
                "Chưa có tệp lưu thì bắt đầu mới (3 viên đan, chưa nhập môn)");

            // 2. Ghi rồi đọc lại.
            data.story.step = ChapterStep.Outer;
            data.story.merit = 500;
            data.peaks.school = "sword";
            data.peaks.practised.Add("CP03-1");
            data.player.bag.sword = 2;
            data.player.bag.robe = 1;
            data.player.cultivationXP = 42;
            data.quests.records.Add(new QuestRecord { id = "thu_nghiem", status = QuestStatus.Active, objective = 1, count = 2 });
            data.quests.records.Add(new QuestRecord { id = "thu_nghiem", status = QuestStatus.Done });
            data.quests.beaten.Add("trieu_vu");
            SaveGame.Write(dir, data);
            var back = SaveGame.LoadFrom(dir, null, out _);
            var record = back.quests.Find("thu_nghiem");
            check(back.quests.records.Count == 1 && record != null && record.status == QuestStatus.Active &&
                  record.objective == 1 && record.count == 2 && back.quests.beaten.Contains("trieu_vu"),
                "Ghi rồi đọc lại giữ tiến độ nhiệm vụ, nhiệm vụ trùng mã chỉ giữ dòng đầu");
            check(back.story.step == ChapterStep.Outer && back.story.merit == 500 && back.peaks.school == "sword" &&
                  back.peaks.practised.Contains("CP03-1") && back.player.bag.sword == 2 && back.player.bag.robe == 1 &&
                  back.player.cultivationXP == 42,
                "Ghi rồi đọc lại giữ nguyên cốt truyện, sư môn, túi đồ, tu vi");
            check(back.player.realm == Realm.LuyenKhi && back.player.stage == 9 && back.player.sectRank == SectRank.TapDich,
                "Cảnh giới theo cốt truyện: khảo hạch Ngoại Môn là Luyện Khí 9, thân phận tạp dịch");

            // 3. Tệp chính hỏng: dùng bản sao lưu của lần ghi trước, tệp hỏng được giữ lại.
            back.story.merit = 600;
            SaveGame.Write(dir, back);
            string main = Path.Combine(dir, SaveGame.FileName);
            File.WriteAllText(main, "{ \"version\": 1, \"story\": { hỏng");
            var rescued = SaveGame.LoadFrom(dir, null, out _);
            check(rescued.story.merit == 500 && File.Exists(main + ".hong"),
                "Tệp lưu hỏng thì dùng bản .bak của lần ghi trước, tệp hỏng đổi tên thành .hong");

            // 4. Tệp hỏng, không có bản sao lưu: bắt đầu mới, không ném lỗi, không lấy tiến độ cũ.
            dir = Folder(root, "hong");
            File.WriteAllText(Path.Combine(dir, SaveGame.FileName), "không phải JSON");
            var fresh = SaveGame.LoadFrom(dir, Legacy(), out migrated);
            check(!migrated && fresh.story.step == ChapterStep.Home,
                "Tệp hỏng và không có .bak thì bắt đầu mới");

            // 5. Chuyển tiến độ cũ từ PlayerPrefs.
            dir = Folder(root, "cu");
            var moved = SaveGame.LoadFrom(dir, Legacy(), out migrated);
            check(migrated && moved.story.step == ChapterStep.Jade && moved.story.merit == 400 &&
                  moved.story.friendship == 1 && moved.peaks.school == "rune" && moved.peaks.rune == 3 &&
                  moved.peaks.practised.Contains("CP10-1") && moved.player.bag.pills == 1 &&
                  moved.player.bag.sword == 3 && moved.player.bag.robe == 2 && moved.player.bag.charm == 1,
                "Chuyển đủ ba khoá PlayerPrefs cũ (cốt truyện, sư môn, túi đồ)");
            check(moved.player.realm == Realm.LuyenKhi && moved.player.stage == 5,
                "Bản chuyển từ PlayerPrefs có cảnh giới theo cốt truyện (Luyện Khí 5)");

            var partial = SaveGame.FromLegacy(Legacy(storyJson: "{ hỏng"));
            check(partial != null && partial.story.step == ChapterStep.Home && partial.player.bag.sword == 3,
                "Một khoá cũ hỏng không làm mất hai khoá còn lại");
            check(SaveGame.FromLegacy(_ => null) == null, "Không có khoá cũ nào thì không chuyển gì");

            // 6. Giá trị vô lý được sửa khi đọc.
            dir = Folder(root, "voly");
            File.WriteAllText(Path.Combine(dir, SaveGame.FileName),
                "{\"version\":1,\"player\":{\"hp\":-20,\"realm\":99,\"bag\":{\"pills\":-5,\"sword\":99,\"charm\":7}}," +
                "\"story\":{\"step\":999},\"peaks\":{\"practised\":[\"\",\"CP01-1\"]}}");
            var odd = SaveGame.LoadFrom(dir, null, out _);
            check(odd.player.bag.pills == 0 && odd.player.bag.sword == HeroBagLast && odd.player.bag.charm == 3 &&
                  odd.player.hp == 0 && odd.player.realm == Realm.PhamNhan && odd.story.step == ChapterStep.Home &&
                  odd.peaks.practised.Count == 1,
                "Số vô lý trong tệp (kiếm 99, đan âm, bước truyện 999...) được đưa về giới hạn");

            // 7. Cảnh giới chỉ tăng và phát sự kiện RealmChanged.
            var player = new PlayerState();
            var heard = new List<(Realm, int)>();
            void Listen(Realm realm, int stage) => heard.Add((realm, stage));
            GameEvents.RealmChanged += Listen;
            try
            {
                player.FollowStory(ChapterStep.Outer, true);
                player.FollowStory(ChapterStep.Jade, true);
            }
            finally
            {
                GameEvents.RealmChanged -= Listen;
            }
            check(heard.Count == 1 && heard[0] == (Realm.LuyenKhi, 9) && player.stage == 9,
                "Cảnh giới chỉ tăng, không hạ, và báo RealmChanged một lần");

            CheckGarden(Folder(root, "linh-dien"), check);
        }

        private static void CheckGarden(string folder, Action<bool,string> check)
        {
            // Exercise the actual JSON round trip without touching the current play session.
            var data = JsonUtility.FromJson<SaveData>("{\"version\":1,\"player\":{\"bag\":{\"pills\":2}}}");
            data.Validate();
            var bag = data.player.bag;
            var garden = data.garden;
            long now = HerbGarden.Now;
            check(bag.herbs == 0 && bag.pills == 2 && garden.readyAt.Length == HerbGarden.Plots &&
                  !garden.StartBrew(bag,now), "Bản lưu cũ giữ nguyên đan dược, chưa có linh thảo thì chưa luyện được");
            check(garden.Tend(0,bag,now) && garden.Tend(0,bag,now) &&
                  garden.Stage(0,now) == HerbGarden.Crop.Sprout &&
                  garden.Stage(0,now + HerbGarden.GrowMs/2) == HerbGarden.Crop.Leaf &&
                  !garden.Tend(0,bag,now + HerbGarden.GrowMs-1) &&
                  garden.Tend(1,bag,now) && bag.herbs == 2*HerbGarden.Yield,
                  "Từng thửa độc lập, cây chưa chín không thu hoạch được");
            check(garden.StartBrew(bag,now) && !garden.StartBrew(bag,now) &&
                  !garden.FinishBrew(bag,now+HerbGarden.BrewMs-1),
                  "Mỗi lần chỉ luyện một mẻ và không nhận đan sớm");
            SaveGame.Write(folder,data);
            var loaded = SaveGame.LoadFrom(folder,null,out _);
            var restored = loaded.player.bag;
            var fields = loaded.garden;
            check(fields.readyAt[0]==now+HerbGarden.GrowMs && fields.readyAt[1]==-1 &&
                  fields.Stage(0,now+HerbGarden.GrowMs)==HerbGarden.Crop.Ripe &&
                  restored.herbs==2*HerbGarden.Yield-HerbGarden.Cost &&
                  fields.brewUntil==now+HerbGarden.BrewMs && fields.FinishBrew(restored,fields.brewUntil) &&
                  !fields.FinishBrew(restored,now+HerbGarden.GrowMs) && restored.pills==3,
                  "Tải lại giữ vụ mùa và mẻ đan, chỉ nhận đúng một viên khi hoàn thành");
        }

        private static int HeroBagLast => Player.HeroBag.Models.Length - 1;

        private static string Folder(string root, string name)
        {
            string dir = Path.Combine(root, name);
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static Func<string, string> Legacy(string storyJson = "{\"step\":7,\"merit\":400,\"friendship\":1}")
        {
            var prefs = new Dictionary<string, string>
            {
                [SaveGame.LegacyStory] = storyJson,
                [SaveGame.LegacyPeaks] = "{\"school\":\"rune\",\"rune\":3,\"practised\":[\"CP10-1\"]}",
                [SaveGame.LegacyBag] = "{\"pills\":1,\"sword\":3,\"robe\":2,\"charm\":1}"
            };
            return key => prefs.TryGetValue(key, out string value) ? value : null;
        }
    }
}
