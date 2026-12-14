using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PhamNhanVanDao.World
{
    // IDs match the skill catalog. A direct launch of the sandbox stays unrestricted.
    internal static class PeakTraining
    {
        public const string Home = "ThanhHuyenTong";
        public const string Arena = "SanThuChieuThuc";
        public static string School { get; private set; }
        public static ChapterStep Mission { get; private set; }
        public static bool Battle => Mission is ChapterStep.Outer or ChapterStep.Duel or ChapterStep.Inner or ChapterStep.Tiger;
        public static bool Returning { get; private set; }
        public static Vector2 Feet { get; private set; }
        public static float Hour { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear()
        {
            School = null;
            Mission = ChapterStep.Home;
            Returning = false;
        }

        public static void Enter(string group, Vector2 feet, float hour, ChapterStep mission=ChapterStep.Home)
        {
            School = group;
            Mission = mission;
            Feet = feet;
            Hour = hour;
            SceneManager.LoadScene(Arena);
        }

        public static void Return()
        {
            if (School == null || Returning) return;
            Returning = true;
            SceneManager.LoadScene(Home);
        }

        public static void Arrive() => Clear();
    }

    [Serializable]
    internal sealed class PeakProgress
    {
        private const string Key = "PNVD.ThanhHuyenTong.Peaks.v1";
        public string school = "";
        public int shadow, rune, guard;
        public List<string> practised = new();

        public static PeakProgress Read()
        {
            var data = new PeakProgress();
            if (PlayerPrefs.HasKey(Key)) JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(Key),data);
            data.practised ??= new List<string>();
            return data;
        }

        public void Save()
        {
            PlayerPrefs.SetString(Key,JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public int Step(string group) => group switch
        {
            "shadow" => shadow, "rune" => rune, "guard" => guard, _ => 0
        };

        public bool Invited(Peak peak) => Step(peak.Group) >= peak.Tasks.Length;

        public bool Join(Peak peak)
        {
            if (!Invited(peak)) return false;
            school = peak.Group;
            Save();
            return true;
        }

        public void Advance(Peak peak)
        {
            if (Invited(peak)) return;
            switch (peak.Group)
            {
                case "shadow": shadow++; break;
                case "rune": rune++; break;
                case "guard": guard++; break;
            }
            Save();
        }

        public void Practise(string group,string id)
        {
            if (school != group || practised.Contains(id)) return;
            practised.Add(id);
            Save();
        }
    }

    internal sealed class Peak
    {
        public readonly string Group, Name, Mentor, Place, Lesson;
        public readonly Vector2 Position;
        public readonly Color Color;
        public readonly Errand[] Tasks;

        private Peak(string group,string name,string mentor,string place,string lesson,
            float x,float y,uint rgb,params Errand[] tasks)
        {
            Group=group; Name=name; Mentor=mentor; Place=place; Lesson=lesson;
            Position=new Vector2(x,y);
            Color=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            Tasks=tasks;
        }

        internal sealed class Errand
        {
            public readonly string Title, Detail, Action;
            public readonly Vector2 Position;
            public Errand(string title,string detail,string action,float x,float y)
            {
                Title=title; Detail=detail; Action=action;
                Position=new Vector2(x,y);
            }
        }

        public static readonly Vector2 Ceremony = new(-6,24);
        public static readonly Peak[] All =
        {
            new("sword","Kiếm phong","Lý Thanh Phong","Sân Luyện Võ Nội Môn",
                "Đọc nhịp đối thủ, né đòn rồi phản kích. Khi đã giữ vững tâm thế, hãy thử điều khiển Vạn Kiếm Quy Tông.",-12,1,0x77D6FF),
            new("alchemy","Đan phong","Mộc Trường Sinh","Nhà Luyện Đan",
                "Nhận biết linh thảo, luyện đan và hồi phục. Thử chọn đồng môn bị thương để luyện cứu người.",-17,26.75f,0x92E78F),
            new("formation","Trận phong","Thiên Cơ Tử","Đài phía đông Sân Triệu Tập",
                "Đặt mắt trận, nối các trận kỳ rồi kích hoạt trận đồ. Hãy thử khống chế một khu vực trước khi địch ra đòn.",15,28,0xAAB0FF),
            new("forge","Khí phong","Hàn Thiết Sơn","Đình Khí Cụ",
                "Rèn pháp khí, điều khiển phi hoàn và điều chỉnh đường bay khi pháp khí đã rời tay.",15,-2,0xFFA26A),
            new("beast","Ngự Thú phong","Bạch Linh Vân","Vườn dưới Tháp Truyền Thừa",
                "Kết khế ước với linh thú. Triệu hồi linh thú, chọn vị trí rồi phối hợp cùng nó bảo vệ đồng môn.",41,36,0xECCA6D),
            new("shadow","Vô Ảnh phong","Người giữ mật lệnh","Tây viện Khu Chân Truyền",
                "Ẩn thân, thoát vây và trở lại sau lưng đối thủ. Chọn đúng lúc để chấm dứt ẩn thân.",-42,33.25f,0xD19DFF,
                new Errand("Ca gác đêm","Đến trạm gác Ngoại Môn lúc trời tối. Có thể nhấn N để chuyển sang đêm.","Nhận ca gác",9,-24),
                new Errand("Dấu chân bên tường","Theo vết bùn ở chân tường phía tây cổng Ngoại Môn. Những dấu chân hướng về phía sau núi.","Lần theo dấu chân",-7,-30),
                new Errand("Người đưa tin","Người đưa tin đang nấp ở lối sau Khu Chân Truyền. Đỡ người bị thương dậy và đưa về trạm gác.","Dìu người đưa tin",-38,40),
                new Errand("Trở về an toàn","Bàn giao người đưa tin cho đội tuần đêm Ngoại Môn để nhận mật thư.","Bàn giao tại trạm gác",9,-24)),
            new("rune","Huyền Văn phong","Thủ các","Lối vào Tàng Thư Các",
                "Đọc cổ tự, khắc phù và kích nổ dấu ấn. Luyện cách đặt dấu trước khi dùng chiêu liên hoàn.",25,0,0xFFBE99,
                new Errand("Bản dập cổ","Tìm bản dập tại Khu Học Tập Ngoại Môn. Giấy còn lưu sáu nét mờ.","Nhận bản dập",9,-24),
                new Errand("Bia đá cổ","Đặt bản dập lên bia đá dưới Tháp Truyền Thừa. Ghi nhớ thứ tự sáu nét hiện ra.","Đối chiếu cổ tự",41,36),
                new Errand("Ngăn sách bí mật","Ghép sáu nét trên khóa phù ở lối vào Tàng Thư Các để mở ngăn sách.","Ghép sáu nét",25,0)),
            new("guard","Thủ Sơn phong","Người giữ cổng","Cổng Nội Môn",
                "Dựng hộ thể và che chắn đồng môn. Thử đón một đòn phản công khi lá chắn đang hoạt động.",6,0,0xFFE386,
                new Errand("Lời nhờ của Lâm An","Ở Khu Tạp Dịch, Lâm An còn phải chuyển thuốc lên núi trước giờ đóng cổng.","Giúp Lâm An chuyển thuốc",-3,-55),
                new Errand("Giữ cổng phụ","Mang thuốc đến chân cổng. Linh thú đang tràn xuống. Cùng Lâm An giữ vững ba đợt va đập.","Dựng kết giới",8,-40))
        };
    }
}

