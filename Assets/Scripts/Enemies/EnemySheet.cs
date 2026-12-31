using System;
using System.Collections.Generic;
using UnityEngine;

namespace PhamNhanVanDao.Enemies
{
    /// <summary>
    /// Bộ hình của một loài quái: một tấm ảnh lớn và tệp json ghi chỗ từng khung (cả hai do <c>quai_dong.py</c> render).
    /// Mỗi động tác có tám hướng; hướng 0 quay mặt về camera (nam), rồi ngược chiều kim đồng hồ: đông nam, đông, đông bắc…
    /// Sprite chỉ tạo khi dùng tới lần đầu.
    /// </summary>
    internal sealed class EnemySheet
    {
        internal const int Facings = 8;
        internal const string Idle = "dung", Walk = "di", Run = "chay", Bite = "can", Hurt = "trung", Die = "chet";
        // chỉ có ở loài phun nọc, loài nấp trên cao; giọt nọc và vũng nọc chỉ có một hướng (0)
        internal const string Spit = "phun", Hang = "roi", Venom = "noc", Splash = "vung";
        // loài giả làm cây: đứng giả, hiện nguyên hình; rễ nhọn đâm lên và bụi toé dưới tay. Đều chỉ có một hướng (0)
        internal const string Feign = "cay", Unveil = "thuc", Roots = "re", Dust = "bui";
        // loài hiền: gặm cỏ, chồm lên ngó
        internal const string Graze = "an", Alarm = "ngong";
        // loài nổ bào tử: đám mây, lớp dưới và lớp trước mọi người; loài doạ trước khi đánh: cuộn ngủ (ngóc đầu doạ là Alarm)
        internal const string Cloud = "bao", CloudFront = "baot", Coil = "cuon";
        // loài có mai: thụt vào, nằm trong mai (mỗi khung nửa ô hướng), đuôi quật ra sau; ngọn sóng khi giậm chân
        internal const string Tuck = "thut", Shell = "mai", Lash = "quat", Wave = "song";

        /// <summary>Một khung hình, kèm phần hình nằm dưới và trên điểm giữa bốn chân (đơn vị màn hình).</summary>
        internal readonly struct Cell
        {
            public readonly Sprite Sprite;
            public readonly float Below, Above;

            public Cell(Sprite sprite, float below, float above)
            {
                Sprite = sprite;
                Below = below;
                Above = above;
            }
        }

        [Serializable]
        private sealed class Frame
        {
            public string clip;
            public int index, facing, x, y, w, h;
            public float px, py;        // tâm xoay, có thể nằm giữa điểm
        }

        [Serializable]
        private sealed class Data
        {
            public float ppu;
            public int width, height;
            public Frame[] frames;
        }

        private static readonly Dictionary<EnemyDefinition, EnemySheet> loaded = new();

        private readonly Texture2D atlas;
        private readonly float ppu, scale;
        private readonly Dictionary<string, Frame[,]> clips = new();
        private readonly Dictionary<Frame, Cell> cells = new();

        // Project tắt nạp lại domain khi bấm Play: sprite của lần Play trước đã bị huỷ.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => loaded.Clear();

        /// <summary>Bộ hình của một loài, hoặc null nếu asset thiếu ảnh hay tệp json hỏng.</summary>
        internal static EnemySheet For(EnemyDefinition kind)
        {
            if (loaded.TryGetValue(kind, out var sheet))
                return sheet;
            try
            {
                sheet = kind.atlas != null && kind.frames != null ? new EnemySheet(kind) : null;
            }
            catch (ArgumentException error)
            {
                Debug.LogError($"[Quái] {kind.name}: tệp khung hình hỏng ({error.Message}).", kind);
            }
            return loaded[kind] = sheet;
        }

        private EnemySheet(EnemyDefinition kind)
        {
            var data = JsonUtility.FromJson<Data>(kind.frames.text);
            if (data?.frames == null || data.frames.Length == 0 || data.width <= 0 || data.ppu <= 0f)
                throw new ArgumentException("không có khung nào");
            atlas = kind.atlas;
            ppu = data.ppu;
            // ảnh bị nhập nhỏ lại (Max Size thấp hơn cỡ thật) thì vẫn cắt đúng chỗ
            scale = (float)atlas.width / data.width;
            var counts = new Dictionary<string, int>();
            foreach (var f in data.frames)
                counts[f.clip] = Mathf.Max(counts.TryGetValue(f.clip, out int n) ? n : 0, f.index + 1);
            foreach (var clip in counts)
                clips[clip.Key] = new Frame[Facings, clip.Value];
            foreach (var f in data.frames)
                clips[f.clip][f.facing, f.index] = f;
        }

        /// <summary>Số khung của một động tác (0 nếu không có).</summary>
        internal int Count(string clip) => clips.TryGetValue(clip, out var frames) ? frames.GetLength(1) : 0;

        /// <summary>Hướng hình gần nhất với một hướng trên mặt bằng.</summary>
        internal static float FacingOf(Vector2 heading) => Mathf.Repeat(Mathf.Atan2(heading.x, -heading.y) * Mathf.Rad2Deg, 360f);

        internal Cell Get(string clip, int facing, int index)
        {
            if (!clips.TryGetValue(clip, out var frames))
                return default;
            var f = frames[facing, Mathf.Clamp(index, 0, frames.GetLength(1) - 1)];
            if (f == null)
                return default;
            if (cells.TryGetValue(f, out var cell))
                return cell;
            var sprite = Sprite.Create(atlas, new Rect(f.x * scale, f.y * scale, f.w * scale, f.h * scale),
                new Vector2(f.px / f.w, f.py / f.h), ppu * scale, 0, SpriteMeshType.FullRect);
            sprite.name = $"{atlas.name}_{clip}_{index}_{facing}";
            return cells[f] = new Cell(sprite, f.py / ppu, (f.h - f.py) / ppu);
        }
    }
}
