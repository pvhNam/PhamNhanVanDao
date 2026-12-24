using System;
using System.IO;
using PhamNhanVanDao.World;
using UnityEngine;

namespace PhamNhanVanDao.Core
{
    /// <summary>
    /// Mọi thứ cần lưu của một lần chơi, ghi thành một tệp JSON: người chơi (kèm trang bị và túi vật phẩm), cốt truyện,
    /// sư môn, nhiệm vụ và trạng thái thế giới (giờ hồi điểm hái).
    /// Thêm dữ liệu mới thì thêm trường vào đây (có giá trị mặc định), tăng <see cref="SaveGame.Version"/> nếu
    /// cần chuyển đổi dữ liệu cũ.
    /// </summary>
    [Serializable]
    internal sealed class SaveData
    {
        public int version;
        public string savedAt = "";
        public PlayerState player = new();
        public SectStory story = new();
        public PeakProgress peaks = new();
        public QuestLog quests = new();
        public WorldState world = new();
        public HerbGarden garden = new();

        internal static SaveData Fresh()
        {
            var data = new SaveData { version = SaveGame.Version };
            data.Validate();
            return data;
        }

        /// <summary>Sửa phần thiếu hoặc hỏng sau khi đọc, rồi cho cảnh giới theo kịp cốt truyện.</summary>
        internal void Validate()
        {
            player ??= new PlayerState();
            story ??= new SectStory();
            peaks ??= new PeakProgress();
            quests ??= new QuestLog();
            world ??= new WorldState();
            garden ??= new HerbGarden();
            garden.Validate();
            player.Validate();
            story.Validate();
            peaks.Validate();
            quests.Validate();
            world.Validate();
            player.FollowStory(story.step, false);
        }
    }

    /// <summary>
    /// Lưu game chung: một tệp <c>save0.json</c> trong <see cref="Application.persistentDataPath"/>, đọc một lần rồi
    /// giữ trong <see cref="Current"/> qua mọi scene. Hệ thống nào đổi dữ liệu thì gọi <see cref="Save"/>.
    /// Ghi qua tệp tạm rồi mới thay tệp chính, bản trước đó giữ ở <c>save0.json.bak</c>: tệp chính hỏng thì dùng
    /// bản sao lưu. Lần đầu chạy, tiến độ cũ trong PlayerPrefs (ba khoá <c>PNVD.ThanhHuyenTong.*.v1</c>) được
    /// chuyển sang tệp; các khoá cũ để nguyên cho nhánh code cũ.
    /// </summary>
    internal static class SaveGame
    {
        /// <summary>
        /// Phiên bản cấu trúc tệp lưu. 1: bản đầu. 2: Khinh Thân Đan chuyển từ con số <c>bag.pills</c> sang túi vật phẩm
        /// <see cref="PlayerState.inventory"/> (xem <see cref="FromVersion1"/>).
        /// </summary>
        public const int Version = 2;
        internal const string FileName = "save0.json";
        internal const string LegacyStory = "PNVD.ThanhHuyenTong.Story.v1";
        internal const string LegacyPeaks = "PNVD.ThanhHuyenTong.Peaks.v1";
        internal const string LegacyBag = "PNVD.ThanhHuyenTong.Bag.v1";
        private const string MigratedFlag = "PNVD.Save.DaChuyenPlayerPrefs";

        private static SaveData current;
        private static Action<string> onlineSave;

        public static string Folder => Application.persistentDataPath;
        public static string FilePath => Path.Combine(Folder, FileName);
        public static bool HasSave => File.Exists(FilePath);

        /// <summary>Bản lưu đang chơi. Đọc tệp ở lần dùng đầu tiên.</summary>
        public static SaveData Current => current ??= Load();
        public static PlayerState Player => Current.player;

        // Project tắt nạp lại domain khi bấm Play: mỗi lần Play đọc lại tệp, không giữ bản của lần trước.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Unload()
        {
            current = null;
            onlineSave = null;
        }

        internal static void BeginOnline(string name, string json, Action<string> send)
        {
            var data = string.IsNullOrEmpty(json) ? SaveData.Fresh() : JsonUtility.FromJson<SaveData>(json);
            if (data == null || data.version != Version) throw new InvalidDataException();
            data.Validate();
            data.player.id = data.player.name = name;
            onlineSave = send ?? throw new ArgumentNullException(nameof(send));
            current = data;
        }

        public static void Save()
        {
            if (onlineSave == null) Write(Folder, Current);
            else
            {
                Current.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                onlineSave(JsonUtility.ToJson(Current));
            }
        }

        /// <summary>Bỏ tiến độ đang có, bắt đầu lại từ đầu và ghi đè tệp lưu.</summary>
        public static void NewGame()
        {
            current = SaveData.Fresh();
            Save();
        }

        /// <summary>Xoá tệp lưu và bản sao lưu. Lần đọc sau bắt đầu lại từ đầu, không lấy lại tiến độ PlayerPrefs cũ.</summary>
        public static void Delete()
        {
            if (onlineSave != null) throw new InvalidOperationException("Đang chơi Online.");
            foreach (string path in Files(Folder)) File.Delete(path);
            PlayerPrefs.SetInt(MigratedFlag, 1);
            PlayerPrefs.Save();
            current = null;
        }

        private static SaveData Load()
        {
            Func<string, string> legacy = PlayerPrefs.GetInt(MigratedFlag, 0) == 0 ? ReadPref : null;
            var data = LoadFrom(Folder, legacy, out bool migrated);
            if (migrated)
            {
                Write(Folder, data);
                PlayerPrefs.SetInt(MigratedFlag, 1);
                PlayerPrefs.Save();
                Debug.Log($"[Lưu game] Đã chuyển tiến độ cũ trong PlayerPrefs sang {FilePath}");
            }
            return data;
        }

        private static string ReadPref(string key) => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;

        /// <summary>
        /// Đọc bản lưu trong <paramref name="folder"/>: tệp chính, hỏng thì bản sao lưu (tệp hỏng được đổi tên thành
        /// <c>save0.json.hong</c> để còn xem lại), không có tệp nào thì lấy tiến độ cũ qua <paramref name="legacy"/>
        /// (null: bỏ qua), không có nữa thì bắt đầu mới. Không bao giờ ném lỗi vì tệp hỏng.
        /// </summary>
        internal static SaveData LoadFrom(string folder, Func<string, string> legacy, out bool migrated)
        {
            migrated = false;
            string main = Path.Combine(folder, FileName), backup = main + ".bak";
            if (File.Exists(main) || File.Exists(backup))
            {
                var data = TryRead(main, out string text);
                if (data == null)
                {
                    if (File.Exists(main)) SetAside(main);
                    data = TryRead(backup, out text);
                    Debug.LogWarning(data != null
                        ? $"[Lưu game] Tệp lưu hỏng, dùng bản sao lưu trước đó. Tệp hỏng đổi tên thành {main}.hong"
                        : "[Lưu game] Tệp lưu hỏng và không có bản sao lưu dùng được: bắt đầu lại từ đầu.");
                }
                if (data != null)
                {
                    if (data.version > Version)
                        Debug.LogWarning($"[Lưu game] Tệp lưu của bản game mới hơn (phiên bản {data.version}), có thể thiếu dữ liệu.");
                    data.Validate();
                    if (data.version < 2) FromVersion1(data, text);
                    return data;
                }
                return SaveData.Fresh();
            }

            var old = legacy != null ? FromLegacy(legacy) : null;
            migrated = old != null;
            return old ?? SaveData.Fresh();
        }

        /// <summary>Ghép tiến độ cũ (mỗi hệ thống một khoá PlayerPrefs) thành một bản lưu. Không có khoá nào thì null.</summary>
        internal static SaveData FromLegacy(Func<string, string> read)
        {
            string story = read(LegacyStory), peaks = read(LegacyPeaks), bag = read(LegacyBag);
            if (story == null && peaks == null && bag == null) return null;
            var data = new SaveData { version = Version };
            Overwrite(story, data.story);
            Overwrite(peaks, data.peaks);
            Overwrite(bag, data.player.bag);
            var oldBag = new V1Bag();
            Overwrite(bag, oldBag);
            data.Validate();
            data.player.inventory = FromBag(oldBag);
            return data;
        }

        // Tệp lưu phiên bản 1 và túi đồ PlayerPrefs cũ: Khinh Thân Đan chỉ là con số player.bag.pills (mặc định 3).
        [Serializable] private sealed class V1Save { public V1Player player = new(); }
        [Serializable] private sealed class V1Player { public V1Bag bag = new(); }
        [Serializable] private sealed class V1Bag { public int pills = Inventory.StartingPills; public int herbs; }

        /// <summary>Chuyển tệp phiên bản 1: số Khinh Thân Đan trong <c>bag.pills</c> thành túi vật phẩm.</summary>
        private static void FromVersion1(SaveData data, string json)
        {
            var old = new V1Save();
            Overwrite(json, old);
            data.player.inventory = FromBag(old.player?.bag ?? new V1Bag());
        }

        private static Inventory FromBag(V1Bag bag)
        {
            var inventory = Inventory.Empty();
            inventory.Add(Inventory.KhinhThanDan, bag.pills, int.MaxValue);
            inventory.Add(Inventory.LinhThao, bag.herbs, int.MaxValue);
            return inventory;
        }

        /// <summary>Ghi <paramref name="data"/> vào <paramref name="folder"/>: tệp tạm trước, rồi thay tệp chính và giữ bản cũ làm .bak.</summary>
        internal static void Write(string folder, SaveData data)
        {
            data.version = Version;
            data.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string main = Path.Combine(folder, FileName), temp = main + ".tmp";
            try
            {
                Directory.CreateDirectory(folder);
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));
                if (File.Exists(main)) File.Replace(temp, main, main + ".bak");
                else File.Move(temp, main);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Lưu game] Không ghi được {main}: {e.Message}");
            }
        }

        internal static string[] Files(string folder)
        {
            string main = Path.Combine(folder, FileName);
            return Array.FindAll(new[] { main, main + ".bak", main + ".tmp", main + ".hong" }, File.Exists);
        }

        private static SaveData TryRead(string path, out string text)
        {
            text = null;
            try
            {
                if (!File.Exists(path)) return null;
                text = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(text)) return null;
                var data = JsonUtility.FromJson<SaveData>(text);
                return data != null && data.version > 0 ? data : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void SetAside(string path)
        {
            try
            {
                string aside = path + ".hong";
                if (File.Exists(aside)) File.Delete(aside);
                File.Move(path, aside);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Lưu game] Không đổi tên được tệp hỏng {path}: {e.Message}");
            }
        }

        private static void Overwrite(string json, object target)
        {
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                JsonUtility.FromJsonOverwrite(json, target);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Lưu game] Bỏ qua một phần tiến độ cũ không đọc được ({target.GetType().Name}): {e.Message}");
            }
        }
    }
}
