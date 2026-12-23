using System;
using System.Collections.Generic;
using System.Linq;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.Interaction;
using PhamNhanVanDao.Items;
using PhamNhanVanDao.UI;
using PhamNhanVanDao.World;
using UnityEngine;

namespace PhamNhanVanDao.Quests
{
    /// <summary>Nhiệm vụ đang ở đâu với người chơi. Chỉ dùng lúc chơi, không lưu.</summary>
    internal enum QuestStage
    {
        Locked,
        Available,
        Active,
        Done
    }

    /// <summary>
    /// Sổ nhiệm vụ phụ: đọc mọi <see cref="QuestDefinition"/> trong Resources/NhiemVu, cho NPC giao việc, nghe sự kiện
    /// chung (<see cref="GameEvents"/>, NPC nói chuyện xong, người chơi tới nơi, nhận vật phẩm) để đẩy mục tiêu, trao
    /// thưởng khi xong.
    /// Mọi thay đổi ghi ngay vào bản lưu (<see cref="SaveGame"/>) rồi mới phát sự kiện cho giao diện.
    /// Chạy ở mọi scene: thắng trận ở sân thử chiêu cũng được tính.
    /// </summary>
    internal static class QuestBook
    {
        internal const string Folder = "NhiemVu";
        private const float DefaultRadius = 2.5f;

        private static QuestDefinition[] all;
        // vật phẩm vừa trao làm phần thưởng: phát ItemCollected sau khi đã ghi bản lưu và báo nhiệm vụ xong
        private static readonly List<(string id, int quantity)> granted = new();

        /// <summary>Mọi nhiệm vụ, xếp theo tên asset (Q01_…, Q02_…).</summary>
        public static IReadOnlyList<QuestDefinition> All => all ??= Load();

        private static QuestLog Log => SaveGame.Current.quests;

        // Project tắt nạp lại domain khi bấm Play: đọc lại asset ở lần dùng đầu của mỗi lần Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Unload()
        {
            all = null;
            granted.Clear();
        }

        // Sau SubsystemRegistration (lúc GameEvents và Npc xoá người nghe cũ) mới đăng ký.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            GameEvents.EnemyDefeated += OnEnemyDefeated;
            GameEvents.ItemCollected += OnItemCollected;
            GameEvents.RealmChanged += OnRealmChanged;
            Npc.Script = ScriptFor;
            Npc.VerbFor = VerbOf;
        }

        private static QuestDefinition[] Load()
        {
            var found = Resources.LoadAll<QuestDefinition>(Folder).OrderBy(q => q.name, StringComparer.Ordinal).ToList();
            var ids = new HashSet<string>();
            found.RemoveAll(q =>
            {
                if (string.IsNullOrWhiteSpace(q.id))
                {
                    Debug.LogWarning($"[Nhiệm vụ] {q.name} chưa có mã (id): bỏ qua.", q);
                    return true;
                }
                if (!ids.Add(q.id))
                {
                    Debug.LogWarning($"[Nhiệm vụ] {q.name} trùng mã {q.id} với nhiệm vụ khác: bỏ qua.", q);
                    return true;
                }
                return false;
            });
            return found.ToArray();
        }

        // ------------------------------------------------------------------ tra cứu

        internal static QuestDefinition Find(string id)
        {
            foreach (var quest in All)
                if (quest.id == id) return quest;
            return null;
        }

        internal static QuestRecord RecordOf(QuestDefinition quest) => Log.Find(quest.id);

        internal static QuestStage StageOf(QuestDefinition quest)
        {
            var record = RecordOf(quest);
            if (record != null) return record.status == QuestStatus.Done ? QuestStage.Done : QuestStage.Active;
            return Unlocked(quest) ? QuestStage.Available : QuestStage.Locked;
        }

        /// <summary>Đủ điều kiện nhận: các nhiệm vụ trước đã xong, đủ cảnh giới và thân phận.</summary>
        private static bool Unlocked(QuestDefinition quest)
        {
            var player = SaveGame.Player;
            if (player.sectRank < quest.minRank) return false;
            if (!AtLeast(player.realm, player.stage, quest.minRealm, quest.minStage)) return false;
            foreach (string id in quest.after)
            {
                if (string.IsNullOrEmpty(id)) continue;
                var before = Log.Find(id);
                if (before == null || before.status != QuestStatus.Done) return false;
            }
            return true;
        }

        private static bool AtLeast(Realm realm, int stage, Realm needRealm, int needStage) =>
            realm > needRealm || realm == needRealm && stage >= needStage;

        /// <summary>Mục tiêu đang làm của một nhiệm vụ đang làm.</summary>
        internal static bool TryCurrent(QuestDefinition quest, out QuestDefinition.Objective objective, out int count)
        {
            var record = RecordOf(quest);
            if (record != null && record.status == QuestStatus.Active && record.objective < quest.objectives.Length)
            {
                objective = quest.objectives[record.objective];
                count = record.count;
                return true;
            }
            objective = default;
            count = 0;
            return false;
        }

        /// <summary>Nhiệm vụ cho sổ J: đang làm, có thể nhận, rồi đã xong. Nhiệm vụ chưa mở thì ẩn.</summary>
        internal static List<QuestDefinition> Listed() =>
            All.Where(q => StageOf(q) != QuestStage.Locked)
               .OrderBy(q => StageOf(q) switch { QuestStage.Active => 0, QuestStage.Available => 1, _ => 2 })
               .ToList();

        internal static IEnumerable<QuestDefinition> Active => All.Where(q => StageOf(q) == QuestStage.Active);

        // ------------------------------------------------------------------ chữ cho giao diện

        internal static string NpcName(string npcId)
        {
            var npc = FindNpc(npcId);
            return npc != null ? npc.Title : npcId;
        }

        internal static string ObjectiveText(QuestDefinition.Objective objective)
        {
            if (!string.IsNullOrWhiteSpace(objective.text)) return objective.text;
            return objective.kind switch
            {
                ObjectiveKind.Talk => "Nói chuyện với " + NpcName(objective.target),
                ObjectiveKind.Reach => "Tới " + objective.target,
                ObjectiveKind.Defeat => "Đánh bại " + objective.target,
                ObjectiveKind.Realm => "Đạt " + GameHud.RealmText(objective.realm, objective.stage),
                ObjectiveKind.Collect => "Thu thập " + ItemBook.NameOf(objective.target),
                _ => objective.target
            };
        }

        /// <summary>Dòng mục tiêu đang làm, kèm số lần nếu cần nhiều lần.</summary>
        internal static string CurrentText(QuestDefinition quest)
        {
            if (!TryCurrent(quest, out var objective, out int count)) return "";
            string text = ObjectiveText(objective);
            return objective.Needed > 1 ? $"{text}  ({Progress(objective, count)}/{objective.Needed})" : text;
        }

        /// <summary>Số đã làm được của một mục tiêu: số trận đã thắng, hoặc số món đang có trong túi (không quá số cần).</summary>
        internal static int Progress(QuestDefinition.Objective objective, int count) =>
            objective.kind == ObjectiveKind.Collect ? Mathf.Min(ItemBook.Count(objective.target), objective.Needed) : count;

        internal static string RewardText(QuestDefinition quest)
        {
            var parts = new List<string>();
            if (quest.merit > 0) parts.Add($"+{quest.merit} cống hiến");
            if (quest.cultivation > 0) parts.Add($"+{quest.cultivation} tu vi");
            foreach (var item in quest.items)
                if (!string.IsNullOrEmpty(item.itemId))
                    parts.Add($"{ItemBook.NameOf(item.itemId)} ×{Mathf.Max(1, item.quantity)}");
            return parts.Count > 0 ? string.Join("   ", parts) : "Không có";
        }

        /// <summary>
        /// Chỗ đứng để làm mục tiêu: trước mặt NPC cần gặp, giữa vùng cần tới, hoặc cạnh điểm hái gần nhất đang hái
        /// được (mục tiêu thu thập). Thắng trận, cảnh giới thì không có.
        /// </summary>
        internal static bool TryLocate(QuestDefinition.Objective objective, out Vector2 spot)
        {
            spot = default;
            switch (objective.kind)
            {
                case ObjectiveKind.Talk:
                    return TryFront(objective.target, out spot);
                case ObjectiveKind.Reach:
                    spot = objective.point;
                    return true;
                case ObjectiveKind.Collect:
                    var hero = UnityEngine.Object.FindAnyObjectByType<Player.PlayerController>();
                    var node = GatherNode.Nearest(objective.target, hero != null ? (Vector2)hero.transform.position : Vector2.zero);
                    if (node == null) return false;
                    spot = node.StandPoint;
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Tên chỗ cần tới của mục tiêu, hiện trên nút "Tới chỗ" trong sổ.</summary>
        internal static string PlaceName(QuestDefinition.Objective objective) => objective.kind switch
        {
            ObjectiveKind.Talk => NpcName(objective.target),
            ObjectiveKind.Collect => (GatherSpawner.All.FirstOrDefault(k => k.itemId == objective.target)?.title ??
                                      ItemBook.NameOf(objective.target)) + " gần nhất",
            _ => objective.target,
        };

        /// <summary>Chỗ đứng trước mặt một NPC.</summary>
        internal static bool TryFront(string npcId, out Vector2 spot)
        {
            var npc = FindNpc(npcId);
            if (npc == null)
            {
                spot = default;
                return false;
            }
            Vector2 ahead = npc.Rest switch
            {
                Npc.Facing.Up => Vector2.up,
                Npc.Facing.Left => Vector2.left,
                Npc.Facing.Right => Vector2.right,
                _ => Vector2.down
            };
            spot = npc.Position + ahead * 1.3f;
            return true;
        }

        private static Npc FindNpc(string npcId)
        {
            if (string.IsNullOrEmpty(npcId)) return null;
            foreach (var item in Interactable.All)
                if (item is Npc npc && npc.Id == npcId) return npc;
            return null;
        }

        // ------------------------------------------------------------------ NPC giao việc, nghe báo tin

        /// <summary>Dấu trên đầu NPC: có việc để nhận, hoặc đang có mục tiêu cần gặp người này.</summary>
        internal enum Mark { None, Offer, Objective }

        internal static Mark MarkOf(Npc npc)
        {
            if (TalkObjective(npc) != null) return Mark.Objective;
            return OfferOf(npc) != null ? Mark.Offer : Mark.None;
        }

        /// <summary>Nhiệm vụ đang làm có mục tiêu hiện tại là nói chuyện với NPC này.</summary>
        private static QuestDefinition TalkObjective(Npc npc)
        {
            foreach (var quest in All)
                if (TryCurrent(quest, out var objective, out _) && objective.kind == ObjectiveKind.Talk &&
                    objective.target == npc.Id)
                    return quest;
            return null;
        }

        /// <summary>Nhiệm vụ NPC này đang có để giao.</summary>
        private static QuestDefinition OfferOf(Npc npc)
        {
            foreach (var quest in All)
                if (quest.giver == npc.Id && StageOf(quest) == QuestStage.Available)
                    return quest;
            return null;
        }

        private static string VerbOf(Npc npc) => MarkOf(npc) switch
        {
            Mark.Objective => "Nhiệm vụ",
            Mark.Offer => "Nhận nhiệm vụ",
            _ => null
        };

        private static Npc.Talk ScriptFor(Npc npc)
        {
            var quest = TalkObjective(npc);
            if (quest != null)
            {
                var record = RecordOf(quest);
                int step = record.objective;
                var objective = quest.objectives[step];
                IReadOnlyList<DialogueData.Line> lines = objective.lines is { Length: > 0 }
                    ? objective.lines
                    : new[] { new DialogueData.Line("", ObjectiveText(objective)) };
                // nói xong mới tính, và chỉ khi nhiệm vụ vẫn đang chờ đúng mục tiêu này
                return new Npc.Talk { Lines = lines, Done = () => FinishTalk(quest, step) };
            }
            var offer = OfferOf(npc);
            if (offer != null)
                return new Npc.Talk { Lines = offer.offer, Done = () => Accept(offer) };
            return null;
        }

        private static void FinishTalk(QuestDefinition quest, int step)
        {
            var record = RecordOf(quest);
            if (record == null || record.status != QuestStatus.Active || record.objective != step) return;
            Advance(quest, record);
        }

        // ------------------------------------------------------------------ đổi trạng thái

        /// <summary>Nhận nhiệm vụ (khi đủ điều kiện và chưa nhận). Mục tiêu đã đạt sẵn thì qua luôn.</summary>
        internal static bool Accept(QuestDefinition quest)
        {
            if (quest == null || StageOf(quest) != QuestStage.Available) return false;
            var record = new QuestRecord { id = quest.id };
            Log.records.Add(record);
            bool finished = Settle(quest, record);
            SaveGame.Save();
            GameEvents.RaiseQuestStarted(quest.id);
            if (finished) GameEvents.RaiseQuestCompleted(quest.id);
            RaiseGranted();
            return true;
        }

        /// <summary>Xong mục tiêu đang làm: sang mục tiêu sau, hết mục tiêu thì trao thưởng. Ghi bản lưu.</summary>
        private static void Advance(QuestDefinition quest, QuestRecord record)
        {
            record.objective++;
            record.count = 0;
            bool finished = Settle(quest, record);
            SaveGame.Save();
            if (finished) GameEvents.RaiseQuestCompleted(quest.id);
            else GameEvents.RaiseQuestAdvanced(quest.id);
            RaiseGranted();
        }

        /// <summary>
        /// Bỏ qua các mục tiêu đã đạt sẵn (cảnh giới đủ, đối thủ đã thắng, đủ vật phẩm). Hết mục tiêu thì trao thưởng và trả true.
        /// Không ghi bản lưu, không phát sự kiện: người gọi ghi trước rồi mới phát.
        /// </summary>
        private static bool Settle(QuestDefinition quest, QuestRecord record)
        {
            while (record.objective < quest.objectives.Length && Reached(quest.objectives[record.objective]))
            {
                record.objective++;
                record.count = 0;
            }
            if (record.objective < quest.objectives.Length) return false;
            Grant(quest, record);
            return true;
        }

        private static bool Reached(QuestDefinition.Objective objective) => objective.kind switch
        {
            ObjectiveKind.Realm => AtLeast(SaveGame.Player.realm, SaveGame.Player.stage, objective.realm, objective.stage),
            ObjectiveKind.Defeat => objective.Needed == 1 && Beaten(objective.target),
            ObjectiveKind.Collect => ItemBook.Count(objective.target) >= objective.Needed,
            _ => false
        };

        private static void Grant(QuestDefinition quest, QuestRecord record)
        {
            record.status = QuestStatus.Done;
            record.objective = quest.objectives.Length;
            record.count = 0;
            SaveGame.Current.story.merit += quest.merit;
            SaveGame.Player.GainCultivation(quest.cultivation);
            // nộp đồ trước, rồi mới nhận thưởng (thưởng có thể cùng loại với đồ vừa nộp)
            foreach (var objective in quest.objectives)
                if (objective.kind == ObjectiveKind.Collect && objective.consume)
                    ItemBook.Take(objective.target, objective.Needed);
            foreach (var item in quest.items)
            {
                if (string.IsNullOrEmpty(item.itemId)) continue;
                int added = ItemBook.Put(item.itemId, Mathf.Max(1, item.quantity));
                if (added > 0) granted.Add((item.itemId, added));
            }
        }

        /// <summary>Phát ItemCollected cho phần thưởng vừa trao. Gọi sau khi đã ghi bản lưu và báo tin nhiệm vụ.</summary>
        private static void RaiseGranted()
        {
            if (granted.Count == 0) return;
            // chép ra trước: người nghe có thể làm xong nhiệm vụ khác và trao thêm thưởng ngay trong lúc này
            var items = granted.ToArray();
            granted.Clear();
            foreach (var (id, quantity) in items) GameEvents.RaiseItemCollected(id, quantity);
        }

        /// <summary>Đã từng thắng đối thủ này: ghi trong sổ, hoặc là trận trong cốt truyện mà người chơi đã qua.</summary>
        internal static bool Beaten(string enemyId)
        {
            if (string.IsNullOrEmpty(enemyId)) return false;
            if (Log.beaten.Contains(enemyId)) return true;
            var story = SaveGame.Current.story;
            foreach (var fight in new[] { ChapterStep.Outer, ChapterStep.Duel, ChapterStep.Inner, ChapterStep.Tiger })
                if (SectStory.OpponentId(fight) == enemyId && story.step > fight) return true;
            return false;
        }

        /// <summary>Xét lại mọi nhiệm vụ đang làm (gọi khi vào tông môn): mục tiêu đã đạt từ lúc nào đó thì qua.</summary>
        internal static void SettleAll()
        {
            foreach (var quest in Active.ToList())
            {
                var record = RecordOf(quest);
                int before = record.objective;
                bool finished = Settle(quest, record);
                if (!finished && record.objective == before) continue;
                SaveGame.Save();
                if (finished) GameEvents.RaiseQuestCompleted(quest.id);
                else GameEvents.RaiseQuestAdvanced(quest.id);
                RaiseGranted();
            }
        }

        /// <summary>Người chơi đang đứng ở <paramref name="feet"/>: xong các mục tiêu "tới nơi" có vùng chứa điểm này.</summary>
        internal static void Visit(Vector2 feet)
        {
            foreach (var quest in All)
            {
                if (!TryCurrent(quest, out var objective, out _) || objective.kind != ObjectiveKind.Reach) continue;
                float radius = objective.radius > 0f ? objective.radius : DefaultRadius;
                if ((feet - objective.point).sqrMagnitude <= radius * radius) Advance(quest, RecordOf(quest));
            }
        }

        private static void OnEnemyDefeated(string enemyId)
        {
            if (string.IsNullOrEmpty(enemyId)) return;
            bool changed = false;
            if (!Log.beaten.Contains(enemyId))
            {
                Log.beaten.Add(enemyId);
                changed = true;
            }
            foreach (var quest in All)
            {
                if (!TryCurrent(quest, out var objective, out _) || objective.kind != ObjectiveKind.Defeat ||
                    objective.target != enemyId) continue;
                var record = RecordOf(quest);
                changed = false;            // Advance hoặc nhánh dưới đã ghi cả danh sách đối thủ đã thắng
                if (++record.count >= objective.Needed) Advance(quest, record);
                else
                {
                    SaveGame.Save();
                    GameEvents.RaiseQuestAdvanced(quest.id);
                }
            }
            if (changed) SaveGame.Save();
        }

        /// <summary>Vừa nhận vật phẩm: mục tiêu "thu thập" món này đủ số thì qua, chưa đủ thì báo số mới cho giao diện.</summary>
        private static void OnItemCollected(string itemId, int quantity)
        {
            foreach (var quest in All)
            {
                if (!TryCurrent(quest, out var objective, out _) || objective.kind != ObjectiveKind.Collect ||
                    objective.target != itemId) continue;
                if (Reached(objective)) Advance(quest, RecordOf(quest));
                else GameEvents.RaiseQuestAdvanced(quest.id);
            }
        }

        private static void OnRealmChanged(Realm realm, int stage) => SettleAll();
    }
}
