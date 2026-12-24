using System;
using System.Collections.Generic;
using System.IO;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.Items;
using PhamNhanVanDao.World;
using UnityEditor;
using UnityEngine;

namespace PhamNhanVanDao.EditorTools
{
    /// <summary>
    /// Menu Tools → Phàm Nhân Vấn Đạo → Lưu game: mở thư mục chứa tệp lưu, xoá tệp lưu để chơi lại từ đầu, thêm đủ
    /// mọi vật phẩm vào túi để xem thử, và tự kiểm tra <see cref="SaveGame"/> (ghi rồi đọc lại, tệp hỏng, chuyển tiến
    /// độ cũ từ PlayerPrefs). Phần tự kiểm tra chạy trong một thư mục tạm, không đụng tới tệp lưu thật.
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

        private const int Sample = 5;

        [MenuItem(Root + "Thêm đủ mọi vật phẩm vào túi (để thử)")]
        private static void FillBag()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Lưu game", "Hãy bấm Play, vào tông môn rồi mới chọn menu này.", "OK");
                return;
            }
            if (!EditorUtility.DisplayDialog("Thêm vật phẩm để thử",
                    $"Cho mỗi loại trong {ItemBook.All.Count} vật phẩm đủ {Sample} món. Số này ghi vào bản lưu đang chơi.",
                    "Thêm", "Huỷ"))
                return;
            var added = new List<(string id, int count)>();
            foreach (var item in ItemBook.All)
            {
                int count = ItemBook.Put(item.id, Sample - ItemBook.Count(item.id));
                if (count > 0) added.Add((item.id, count));
            }
            SaveGame.Save();
            foreach (var (id, count) in added) GameEvents.RaiseItemCollected(id, count);
            Debug.Log($"[Lưu game] Đã thêm {added.Count} loại vật phẩm vào túi. Bấm Tab, ngăn Vật phẩm để xem.");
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
            check(!migrated && data.story.step == ChapterStep.Home && Pills(data) == 3 &&
                  data.player.inventory.stacks.Count == 1 &&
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
            data.player.inventory.Add("linh_thao", 7, 999);
            data.player.inventory.stacks.Add(new ItemStack { id = "linh_thao", count = 2 });
            data.player.inventory.stacks.Add(new ItemStack { id = "", count = 5 });
            data.player.inventory.stacks.Add(new ItemStack { id = "linh_thach", count = -4 });
            const long now = 1_800_000_000;
            data.world.Wait("bui_linh_thao_01", 300, now);
            data.world.timers.Add(new WorldTimer { id = "bui_linh_thao_01", readyAt = now + 50 });
            data.world.timers.Add(new WorldTimer { id = "", readyAt = now + 99 });
            SaveGame.Write(dir, data);
            var back = SaveGame.LoadFrom(dir, null, out _);
            check(back.version == SaveGame.Version && Pills(back) == 3 && back.player.inventory.Count("linh_thao") == 9 &&
                  back.player.inventory.stacks.Count == 2,
                "Túi vật phẩm ghi rồi đọc lại: gộp dòng trùng mã, bỏ dòng rỗng và số âm");
            bool timerKept = back.world.timers.Count == 1 && back.world.SecondsLeft("bui_linh_thao_01", now) == 300 &&
                             back.world.SecondsLeft("chua_hai", now) == 0;
            back.world.Wait("mach_linh_thach_01", 600, now + 400);
            check(timerKept && back.world.timers.Count == 1 && back.world.SecondsLeft("bui_linh_thao_01", now + 400) == 0 &&
                  back.world.SecondsLeft("mach_linh_thach_01", now + 400) == 600 && data.world != null,
                "Giờ mọc lại điểm hái ghi rồi đọc lại: trùng mã giữ mốc muộn, mốc đã qua được dọn đi");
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
                  moved.peaks.practised.Contains("CP10-1") && Pills(moved) == 1 &&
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
            check(Pills(odd) == 0 && odd.player.bag.sword == HeroBagLast && odd.player.bag.charm == 3 &&
                  odd.player.hp == 0 && odd.player.realm == Realm.PhamNhan && odd.story.step == ChapterStep.Home &&
                  odd.peaks.practised.Count == 1,
                "Số vô lý trong tệp (kiếm 99, đan âm, bước truyện 999...) được đưa về giới hạn");

            // 7. Tệp phiên bản 1: Khinh Thân Đan là con số bag.pills, chuyển sang túi vật phẩm.
            dir = Folder(root, "phienban1");
            File.WriteAllText(Path.Combine(dir, SaveGame.FileName),
                "{\"version\":1,\"player\":{\"bag\":{\"pills\":2,\"sword\":1}},\"story\":{\"step\":0}}");
            var v1 = SaveGame.LoadFrom(dir, null, out _);
            SaveGame.Write(dir, v1);
            var v1Back = SaveGame.LoadFrom(dir, null, out _);
            check(Pills(v1) == 2 && v1.player.inventory.stacks.Count == 1 && v1.player.bag.sword == 1 &&
                  v1Back.version == SaveGame.Version && Pills(v1Back) == 2 && v1.world.timers.Count == 0,
                "Tệp phiên bản 1 (2 viên đan) chuyển sang túi vật phẩm, ghi lại thành phiên bản mới vẫn còn 2 viên");
            dir = Folder(root, "phienban1_thieu");
            File.WriteAllText(Path.Combine(dir, SaveGame.FileName), "{\"version\":1,\"story\":{\"step\":0}}");
            check(Pills(SaveGame.LoadFrom(dir, null, out _)) == Inventory.StartingPills,
                "Tệp phiên bản 1 không ghi số đan thì giữ 3 viên như người chơi mới");

            // 8. Cảnh giới chỉ tăng và phát sự kiện RealmChanged.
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
            File.WriteAllText(Path.Combine(folder, SaveGame.FileName),
                "{\"version\":1,\"player\":{\"bag\":{\"pills\":2,\"herbs\":1}}}");
            var data = SaveGame.LoadFrom(folder, null, out _);
            var bag = data.player.inventory;
            check(bag.Remove(Inventory.LinhThao, 1) == 1, "Chuyển linh thảo từ bản lưu cũ vào kho vật phẩm");
            var garden = data.garden;
            long now = HerbGarden.Now;
            check(bag.Count(Inventory.LinhThao) == 0 && bag.Count(Inventory.KhinhThanDan) == 2 && garden.readyAt.Length == HerbGarden.Plots &&
                  !garden.StartBrew(bag,now), "Bản lưu cũ giữ nguyên đan dược, chưa có linh thảo thì chưa luyện được");
            check(garden.Tend(0,bag,now) && garden.Tend(0,bag,now) &&
                  garden.Stage(0,now) == HerbGarden.Crop.Sprout &&
                  garden.Stage(0,now + HerbGarden.GrowMs/2) == HerbGarden.Crop.Leaf &&
                  !garden.Tend(0,bag,now + HerbGarden.GrowMs-1) &&
                  garden.Tend(1,bag,now) && bag.Count(Inventory.LinhThao) == 2*HerbGarden.Yield,
                  "Từng thửa độc lập, cây chưa chín không thu hoạch được");
            check(garden.StartBrew(bag,now) && !garden.StartBrew(bag,now) &&
                  !garden.FinishBrew(bag,now+HerbGarden.BrewMs-1),
                  "Mỗi lần chỉ luyện một mẻ và không nhận đan sớm");
            SaveGame.Write(folder,data);
            var loaded = SaveGame.LoadFrom(folder,null,out _);
            var restored = loaded.player.inventory;
            var fields = loaded.garden;
            check(fields.readyAt[0]==now+HerbGarden.GrowMs && fields.readyAt[1]==-1 &&
                  fields.Stage(0,now+HerbGarden.GrowMs)==HerbGarden.Crop.Ripe &&
                  restored.Count(Inventory.LinhThao)==2*HerbGarden.Yield-HerbGarden.Cost &&
                  fields.brewUntil==now+HerbGarden.BrewMs && fields.FinishBrew(restored,fields.brewUntil) &&
                  !fields.FinishBrew(restored,now+HerbGarden.GrowMs) && restored.Count(Inventory.KhinhThanDan)==3,
                  "Tải lại giữ vụ mùa và mẻ đan, chỉ nhận đúng một viên khi hoàn thành");
        }

        private static int HeroBagLast => Player.HeroBag.Models.Length - 1;

        private static int Pills(SaveData data) => data.player.inventory.Count(Inventory.KhinhThanDan);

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
