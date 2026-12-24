using System;
using System.Collections.Generic;
using UnityEngine;

namespace PhamNhanVanDao.Core
{
    /// <summary>Một loại vật phẩm trong túi: mã (theo <c>ItemDefinition.id</c>) và số lượng đang có.</summary>
    [Serializable]
    internal sealed class ItemStack
    {
        public string id = "";
        public int count;
    }

    /// <summary>
    /// Túi vật phẩm của người chơi trong tệp lưu: mỗi mã một dòng, kèm số lượng. Tên, loại, số mang tối đa và công dụng
    /// nằm trong <c>ItemDefinition</c> (Assets/Data/Resources/VatPham). Lúc chơi, thêm bớt đồ đi qua <c>ItemBook</c>
    /// (ghi bản lưu, phát <see cref="GameEvents.ItemCollected"/>). Lớp này chỉ giữ số liệu.
    /// Mã không còn trong danh mục vẫn được giữ nguyên trong tệp, chỉ không hiện trong túi.
    /// </summary>
    [Serializable]
    internal sealed class Inventory
    {
        /// <summary>Khinh Thân Đan. Người chơi mới có sẵn <see cref="StartingPills"/> viên như túi đồ cũ.</summary>
        internal const string KhinhThanDan = "khinh_than_dan";
        internal const string LinhThao = "linh_thao";
        internal const int StartingPills = 3;

        public List<ItemStack> stacks = new() { new ItemStack { id = KhinhThanDan, count = StartingPills } };

        /// <summary>Túi rỗng, chỉ có những gì được thêm sau đó.</summary>
        internal static Inventory Empty() => new() { stacks = new List<ItemStack>() };

        internal int Count(string id) => Find(id)?.count ?? 0;

        /// <summary>Thêm, nhưng không vượt quá <paramref name="max"/> món cùng mã. Trả về số đã thêm thật.</summary>
        internal int Add(string id, int amount, int max)
        {
            if (string.IsNullOrEmpty(id) || amount <= 0) return 0;
            var stack = Find(id);
            int have = stack?.count ?? 0;
            int added = Mathf.Clamp(max - have, 0, amount);
            if (added == 0) return 0;
            if (stack == null) stacks.Add(stack = new ItemStack { id = id });
            stack.count += added;
            return added;
        }

        /// <summary>Bớt tối đa <paramref name="amount"/> món. Trả về số đã bớt thật. Hết thì xoá dòng.</summary>
        internal int Remove(string id, int amount)
        {
            var stack = Find(id);
            if (stack == null || amount <= 0) return 0;
            int removed = Mathf.Min(amount, stack.count);
            stack.count -= removed;
            if (stack.count <= 0) stacks.Remove(stack);
            return removed;
        }

        /// <summary>Sửa sau khi đọc tệp: bỏ dòng rỗng hoặc số không dương, gộp các dòng trùng mã.</summary>
        internal void Validate()
        {
            var merged = new List<ItemStack>();
            foreach (var stack in stacks ?? new List<ItemStack>())
            {
                if (stack == null || string.IsNullOrEmpty(stack.id) || stack.count <= 0) continue;
                var same = merged.Find(s => s.id == stack.id);
                if (same != null) same.count = (int)Math.Min((long)same.count + stack.count, int.MaxValue);
                else merged.Add(stack);
            }
            stacks = merged;
        }

        private ItemStack Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var stack in stacks)
                if (stack.id == id) return stack;
            return null;
        }
    }
}
