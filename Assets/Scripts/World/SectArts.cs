#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Linq;
using PhamNhanVanDao.SkillTrial;
using UnityEngine;
#endif

namespace PhamNhanVanDao.World
{
    internal enum HandStyle { Sword, Saber, Pole, Twin, Lash, Shot, Arrows, Fan, Needle, Chime, Axe, Heavy, Gloves, Banner, Censer, Lyre, Scroll }

    internal readonly struct WeaponForm
    {
        internal const int ScrollId = 38; // Shared by Unity and server builds without the sprite renderer.
        public readonly HandStyle Style;
        public readonly string Description;
        private readonly string first, second, third;
        public readonly float Reach, Speed;
        public float Lane => Style is HandStyle.Fan or HandStyle.Lyre ? .92f : Style==HandStyle.Lash ? .5f : .38f;
        public bool Paired => Style is HandStyle.Twin or HandStyle.Arrows or HandStyle.Gloves;
        public bool Ranged => Style is HandStyle.Shot or HandStyle.Arrows or HandStyle.Needle or
            HandStyle.Lyre or HandStyle.Chime or HandStyle.Fan or HandStyle.Banner or HandStyle.Censer or HandStyle.Scroll;
        public string Name(int move) => move == 0 ? first : move == 1 ? second : third;

        private WeaponForm(HandStyle style, string summary, float range, float speed,
            string a, string b, string c)
        {
            Style=style; Description=summary; Reach=range; Speed=speed;
            first=a; second=b; third=c;
        }

        // HeroBag uses 1-based IDs for the treasury. Slot 0 is the equipped flying sword.
        public static WeaponForm For(int id) => id switch
        {
            2 or 5 or 18 or 23 => new(HandStyle.Pole,"Quét cán · điểm · phá thế",2.32f,1.1f,"Tảo Vân","Điểm Tinh","Phá Thạch"),
            4 or 16 or 35 => new(HandStyle.Saber,"Vung đao · móc · bổ dọc",1.95f,1.12f,"Vân Đao","Câu Nguyệt","Trảm Sơn"),
            7 => new(HandStyle.Twin,"Mỗi tay một kích · Hai nhịp",1.88f,1.31f,"Tả Hữu","Song Viêm","Giao Kích"),
            8 or 17 => new(HandStyle.Lash,"Vung roi · quất · cuốn ngược",3.6f,1.35f,"Liên Tiên","Hồi Tiên","Phá Không"),
            9 or 13 => new(HandStyle.Shot,"Giương cung · bắn tầm xa",7.2f,1.65f,"Truy Phong","Xuyên Diệp","Lưu Quang"),
            11 or 31 => new(HandStyle.Fan,"Mở quạt · phất gió",4.4f,1.4f,"Thanh Phong","Nghịch Vũ","Cuồng Lam"),
            12 or 14 or 34 or 36 => new(HandStyle.Needle,"Phóng ám khí theo hướng nhìn",5.8f,1.2f,"Điểm Ảnh","Xuyên Vân","Tán Hoa"),
            6 or 15 or 26 => new(HandStyle.Chime,"Tụ âm · phát sóng linh lực",4.8f,1.32f,"Dư Âm","Ngân Nguyệt","Chấn Hồn"),
            19 => new(HandStyle.Censer,"Nâng bát · phát vòng sáng",4.1f,1.5f,"Kim Bát","Lưu Ly","Phật Quang"),
            20 or 22 or 33 => new(HandStyle.Axe,"Lấy đà · nện xuống",2.05f,1.44f,"Phá Nham","Chấn Sơn","Băng Địa"),
            24 => new(HandStyle.Banner,"Phất cờ · truyền ấn",5.4f,1.55f,"Khai Kỳ","Dẫn Hồn","Tụ Ấn"),
            25 => new(HandStyle.Gloves,"Hai tay · liên quyền",1.57f,1,"Tả Quyền","Hữu Quyền","Song Chưởng"),
            27 => new(HandStyle.Heavy,"Trọng kiếm · tụ lực bổ xuống",2.17f,1.38f,"Trầm Kiếm","Bạt Sơn","Phá Nhạc"),
            32 => new(HandStyle.Lyre,"Gảy đàn · phát âm ba",5.5f,1.48f,"Cầm Âm","Đoạn Khúc","Triều Dâng"),
            37 => new(HandStyle.Arrows,"Hai tay · hai lượt linh tiễn",7,1.86f,"Song Tiễn","Liên Tinh","Nhật Nguyệt"),
            ScrollId => new(HandStyle.Scroll,"Khai thư · phóng bút · kết ấn",6,1.5f,"Điểm Bút","Phi Ấn","Kim Mặc"),
            _ => new(HandStyle.Sword,"Chém ngang · chém ngược · đâm",1.65f,1,"Hoành trảm","Nghịch trảm","Đột thứ")
        };
    }

#if UNITY_5_3_OR_NEWER
    // Inputs generated from the original authoring curves in Tools/PixelCasts.mjs.
    [Serializable] internal sealed class SectMotion
    {
        public string id;
        public int[] stops;
        public float Sample(int axis, float frame)
        {
            int index = frame < 4 ? 0 : frame < 8 ? 1 : frame < 11 ? 2 : 3;
            float start = index==3 ? 11 : index*4;
            int i = index*10+axis;
            return Mathf.SmoothStep(stops[i],stops[i+10],(frame-start)/(index==2?3:4));
        }
    }

    [Serializable] internal sealed class SectClip
    {
        public string name, skill, family, glow;
        public int grid,w,h,x,y;
        public float duration;
        private Color? emission;
        public Color Light(Color fallback)
        {
            if (!emission.HasValue)
                emission = ColorUtility.TryParseHtmlString(glow, out var color) ? color : fallback;
            return emission.Value;
        }
    }

    internal static class SectArts
    {
        [Serializable] private sealed class Moves { public SectMotion[] moves = Array.Empty<SectMotion>(); }
        [Serializable] private sealed class Sheets { public SectClip[] clips = Array.Empty<SectClip>(); }
        private static T Load<T>(string path) => JsonUtility.FromJson<T>(Resources.Load<TextAsset>("SkillTrial/"+path).text);
        public static readonly TrialCatalog Catalog = Load<TrialCatalog>("catalog");
        public static readonly Dictionary<string,TrialSkill> ById = Catalog.skills.ToDictionary(x=>x.id);
        public static readonly Dictionary<string,SectMotion> Motion = Load<Moves>("SectMotions").moves.ToDictionary(x=>x.id);
        public static readonly Dictionary<string,SectClip> Clips = Load<Sheets>("PixelFX/clips").clips.ToDictionary(x=>x.skill);
        public static readonly TrialSkill[][] Schools = Catalog.skills.GroupBy(x=>x.group).Select(g=>g.ToArray()).ToArray();
        public static readonly TrialSkill[] Flames = Load<TrialCatalog>("DiHoa").skills;

        // The lotus is a synthesis, kept out of the 15 collectible groups.
        public static readonly TrialSkill Lotus = new()
        {
            id=NineLotus.Id, name=NineLotus.Name, manual=NineLotus.Name, realm="Hợp kỹ", kind="Cửu hỏa",
            group="flame", mode="DiHoa", fire=14, gesture=12, fx="FFD075", cd=24,
            range=NineLotus.Range, radius=NineLotus.Radius, span=NineLotus.Span,
            contacts=NineLotus.Contacts, waves=NineLotus.Waves,
            description="Cần đầy linh lực. Rút cạn ngay khi kết sen. Chín dị hỏa cháy thêm 5 giây, gây sát thương mỗi 0,5 giây. Tu luyện hoặc dùng đan để hồi đầy trước lần sau."
        };

        static SectArts()
        {
            foreach (var skill in Flames.Append(Lotus))
            {
                ById.Add(skill.id,skill);
                int pose=skill.gesture;
                Motion.Add(skill.id,Motion[$"CP{1+pose/2:00}-{1+pose%2}"]);
            }
        }

        public static Color Tint(string group) => group switch
        {
            "sword"=>new Color32(97,214,255,255), "alchemy"=>new Color32(116,246,170,255),
            "formation"=>new Color32(206,164,255,255), "forge"=>new Color32(255,165,93,255),
            "beast"=>new Color32(250,207,102,255), "shadow"=>new Color32(193,157,248,255),
            "rune"=>new Color32(255,138,117,255), "guard"=>new Color32(248,211,140,255),
            _=>new Color32(157,226,213,255)
        };
    }
#endif
}
