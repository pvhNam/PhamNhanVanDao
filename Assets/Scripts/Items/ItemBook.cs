using System;
using System.Collections.Generic;
using System.Linq;
using PhamNhanVanDao.Core;
using UnityEngine;

namespace PhamNhanVanDao.Items
{
    /// <summary>
    /// Danh mục vật phẩm và cửa vào túi đồ: đọc mọi <see cref="ItemDefinition"/> trong Resources/VatPham, cho người
    /// chơi nhận, dùng và nộp vật phẩm. Số lượng nằm trong <see cref="PlayerState.inventory"/>. Nhận đồ thì ghi bản lưu
    /// trước rồi mới phát <see cref="GameEvents.ItemCollected"/> (nhiệm vụ "thu thập" nghe sự kiện này).
    /// </summary>
    internal static class ItemBook
    {
        internal const string Folder = "VatPham";

        private static ItemDefinition[] all;

        /// <summary>Mọi vật phẩm, xếp theo tên asset (VP01_…, VP02_…).</summary>
        public static IReadOnlyList<ItemDefinition> All => all ??= Load();

        private static Inventory Bag => SaveGame.Player.inventory;

        // Project tắt nạp lại domain khi bấm Play: đọc lại asset ở lần dùng đầu của mỗi lần Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Unload() => all = null;

        private static ItemDefinition[] Load()
        {
            var found = Resources.LoadAll<ItemDefinition>(Folder).OrderBy(i => i.name, StringComparer.Ordinal).ToList();
            var ids = new HashSet<string>();
            found.RemoveAll(item =>
            {
                if (string.IsNullOrWhiteSpace(item.id))
                {
                    Debug.LogWarning($"[Vật phẩm] {item.name} chưa có mã (id): bỏ qua.", item);
                    return true;
                }
                if (!ids.Add(item.id))
                {
                    Debug.LogWarning($"[Vật phẩm] {item.name} trùng mã {item.id} với vật phẩm khác: bỏ qua.", item);
                    return true;
                }
                return false;
            });
            return found.ToArray();
        }

        // ------------------------------------------------------------------ tra cứu

        internal static ItemDefinition Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var item in All)
                if (item.id == id) return item;
            return null;
        }

        /// <summary>Tên hiện cho người chơi. Mã chưa có trong danh mục thì hiện nguyên mã.</summary>
        internal static string NameOf(string id) => Find(id)?.title ?? id;

        internal static int Count(string id) => Bag.Count(id);

        internal static string KindText(ItemKind kind) => kind switch
        {
            ItemKind.Material => "Nguyên liệu",
            ItemKind.Pill => "Đan dược",
            ItemKind.Talisman => "Linh phù",
            ItemKind.Quest => "Vật nhiệm vụ",
            _ => ""
        };

        /// <summary>Những vật phẩm đang có trong túi (có trong danh mục), theo thứ tự danh mục.</summary>
        internal static List<(ItemDefinition item, int count)> Owned(Func<ItemDefinition, bool> which)
        {
            var owned = new List<(ItemDefinition, int)>();
            foreach (var item in All)
            {
                int count = Bag.Count(item.id);
                if (count > 0 && which(item)) owned.Add((item, count));
            }
            return owned;
        }

        // ------------------------------------------------------------------ nhận, nộp

        /// <summary>
        /// Thêm vào túi, không vượt số mang tối đa. Không ghi bản lưu, không phát sự kiện: dùng khi trao nhiều thứ một
        /// lúc (phần thưởng nhiệm vụ), người gọi tự ghi rồi phát. Trả về số đã thêm thật.
        /// </summary>
        internal static int Put(string id, int amount)
        {
            var item = Find(id);
            if (item == null)
            {
                Debug.LogWarning($"[Vật phẩm] Không có vật phẩm mã {id} trong Resources/{Folder}: bỏ qua.");
                return 0;
            }
            int added = Bag.Add(id, amount, item.maxStack);
            if (added < amount)
                Debug.Log($"[Vật phẩm] Túi chỉ mang được {item.maxStack} {item.title}: bỏ {amount - added} món.");
            return added;
        }

        /// <summary>
        /// Nhận vật phẩm (hái thảo, quái rơi đồ...): thêm vào túi, ghi bản lưu rồi phát
        /// <see cref="GameEvents.ItemCollected"/>. Túi đầy thì nhận được bao nhiêu hay bấy nhiêu. Trả về số đã nhận.
        /// </summary>
        internal static int Give(string id, int amount)
        {
            int added = Put(id, amount);
            if (added <= 0) return 0;
            SaveGame.Save();
            GameEvents.RaiseItemCollected(id, added);
            return added;
        }

        /// <summary>Còn mang thêm được bao nhiêu món này (số mang tối đa trừ số đang có). Mã lạ thì 0.</summary>
        internal static int Room(string id)
        {
            var item = Find(id);
            return item == null ? 0 : Math.Max(0, item.maxStack - Bag.Count(id));
        }

        /// <summary>Bớt khỏi túi (nộp cho nhiệm vụ). Không ghi bản lưu. Trả về số đã bớt thật.</summary>
        internal static int Take(string id, int amount) => Bag.Remove(id, amount);

        // ------------------------------------------------------------------ dùng

        /// <summary>Dùng được ngay không. Không được thì <paramref name="reason"/> là dòng hiện trong túi.</summary>
        internal static bool CanUse(ItemDefinition item, out string reason)
        {
            reason = "Đã lưu trong túi";
            if (item == null || item.use == ItemUse.None) return false;
            var player = SaveGame.Player;
            if (Bag.Count(item.id) <= 0)
            {
                reason = "Đã dùng hết";
                return false;
            }
            switch (item.use)
            {
                case ItemUse.Swift when player.bag.Boost > 0:
                    reason = "Đang tăng tốc";
                    return false;
                case ItemUse.Heal when player.hp >= PlayerState.MaxHp:
                    reason = "Khí huyết đang đầy";
                    return false;
                case ItemUse.Qi when player.qi >= PlayerState.MaxQi:
                    reason = "Linh lực đang đầy";
                    return false;
                default:
                    return true;
            }
        }

        /// <summary>Dùng một món: áp công dụng, bớt một khỏi túi, ghi bản lưu.</summary>
        internal static bool Use(ItemDefinition item)
        {
            if (!CanUse(item, out _)) return false;
            var player = SaveGame.Player;
            switch (item.use)
            {
                case ItemUse.Swift:
                    player.bag.StartBoost(item.seconds > 0f ? item.seconds : 60f);
                    break;
                case ItemUse.Heal:
                    player.hp = Mathf.Min(PlayerState.MaxHp, player.hp + item.power);
                    break;
                case ItemUse.Qi:
                    player.qi = Mathf.Min(PlayerState.MaxQi, player.qi + item.power);
                    break;
            }
            Bag.Remove(item.id, 1);
            SaveGame.Save();
            return true;
        }
    }
}
