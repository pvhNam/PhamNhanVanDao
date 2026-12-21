using System.Collections.Generic;
#if UNITY_5_3_OR_NEWER
using UnityEngine;
#endif

namespace PhamNhanVanDao.World
{
    // Slot values are stable, one-based save IDs. Zero leaves that slot empty.
    internal readonly struct TreasureStats
    {
        public readonly int Power, Guard, Focus, Reach, Run, Flight;
        public TreasureStats(int power=0, int guard=0, int focus=0, int reach=0, int run=0, int flight=0)
        {
            Power=power; Guard=guard; Focus=focus; Reach=reach; Run=run; Flight=flight;
        }

        public static TreasureStats operator +(TreasureStats a,TreasureStats b) => new(
            a.Power+b.Power,a.Guard+b.Guard,a.Focus+b.Focus,a.Reach+b.Reach,a.Run+b.Run,a.Flight+b.Flight);

        // Same order as TreasureCatalog. A second row of tradeoffs for each family
        // lets an early item keep a reason to be worn alongside a late-game relic.
        private static readonly TreasureStats[] Arms =
        {
            default,
            new(5,run:5), new(4,reach:9), new(8,3), new(10,2), new(6,reach:14),
            new(6,focus:6), new(14,run:3), new(8,reach:18), new(11,reach:14),
            new(11,flight:8), new(5,focus:8,run:4), new(11,reach:10,run:3),
            new(5,reach:15), new(9,run:8), new(8,focus:8), new(16,reach:9),
            new(11,reach:20), new(10,focus:7,reach:7), new(5,8,6), new(19,4),
            new(12,run:10), new(20,3), new(13,reach:18), new(9,focus:9,flight:6),
            new(16,7), new(8,focus:9,run:5), new(14,6), new(11,focus:5),
            new(16,flight:4), new(19,run:4), new(10,focus:8,flight:8), new(6,focus:9,reach:9),
            new(17,6), new(11,run:8,flight:4), new(17,reach:10), new(13,focus:4,run:6),
            new(12,reach:12), new(10,focus:9,reach:8)
        };
        private static readonly TreasureStats[] Artifacts =
        {
            default,
            new(guard:4), new(run:5), new(guard:5,focus:2), new(flight:18), new(reach:9,flight:10),
            new(focus:4), new(guard:3,run:4), new(focus:6), new(guard:5,focus:3),
            new(guard:7), new(run:8), new(focus:7), new(run:8,flight:4), new(4,focus:5),
            new(guard:9), new(6,focus:4), new(run:12), new(4,9), new(guard:5,run:3),
            new(guard:6), new(guard:4,focus:4), new(4,5), new(5,reach:4), new(guard:6,flight:4),
            new(8,reach:4), new(focus:8,run:3), new(9,focus:4), new(guard:7,focus:8), new(10,reach:6)
        };
        public static bool Valid(int weapon, int relic) =>
            (uint)weapon < Arms.Length && (uint)relic < Artifacts.Length;
        public static TreasureStats Weapon(int id)=>Arms[id];
        public static TreasureStats Relic(int id)=>Artifacts[id];
        public static TreasureStats Sum(int weapon,int relic) => Arms[weapon]+Artifacts[relic];

        public string Effects()
        {
            var lines=new List<string>();
            if(Power>0) lines.Add($"+{Power}% sát thương");
            if(Guard>0) lines.Add($"Giảm {Guard}% sát thương nhận vào");
            if(Focus>0) lines.Add($"Giảm {Focus}% linh lực tiêu hao");
            if(Reach>0) lines.Add($"+{Reach}% tầm đánh đòn K");
            if(Run>0) lines.Add($"+{Run}% tốc độ chạy");
            if(Flight>0) lines.Add($"+{Flight}% tốc độ ngự kiếm");
            return string.Join("\n",lines);
        }
    }

#if UNITY_5_3_OR_NEWER
    internal sealed class SacredBeast
    {
        public readonly string Name, Domain, Lore;
        public readonly Color Tint;

        private SacredBeast(string name,string domain,string lore,int rgb)
        {
            Name=name; Domain=domain; Lore=lore;
            Tint=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        }

        public static Rect Cell(int index) => new((index%3)/3f,index<3?.5f:0f,1f/3f,.5f);
        public static Texture2D Atlas => Resources.Load<Texture2D>("SkillTrial/SacredBeasts");
        public static readonly SacredBeast[] All =
        {
            new("Bạch Kỳ Lân","Điềm lành","Khi chuông tháp ngân tiếng thứ chín, dấu móng vàng hiện trên nền sương. Kỳ Lân đã nhận ra người giữ ngọc.",0xffdc93),
            new("Bạch Long","Thiên môn","Bạch Long từng ngủ dưới hồ sen. Một lần trở mình của nó đã mở con đường mây tới Tháp Truyền Thừa.",0x76ead9),
            new("Phượng Hoàng","Chu Tước","Sau trận hỏa hoạn ở Đan phong, người ta tìm thấy một chiếc lông đỏ. Đến nay nó vẫn ấm như than hồng.",0xff9663)
        };
    }
#endif
}
