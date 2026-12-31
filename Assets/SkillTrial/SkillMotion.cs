namespace PhamNhanVanDao.SkillTrial
{
    internal enum Pose { Idle, Run, Swing, Cast, Hurt, Down, Fly, Recoil, Fold, Brace, Kneel, Lift, Block, Twist, Inhale, Centre, Spring, Retreat, Root, Invoke, Extend, Hide, Spasm, Step, Watch }

    // PixelCourt sheet rows. Times in ms, distances relative to the arena canvas.
    internal readonly struct SkillMotion
    {
        public readonly Pose Contact, Recover;
        public readonly float Span, Tilt, Lift, Push;
        public readonly int Pulses;
        public SkillMotion(Pose contact, Pose recover, int ms, int tilt, int lift, int push, int pulses=0)
        {
            Contact=contact; Recover=recover; Span=ms*.001f;
            Tilt=tilt; Lift=lift; Push=push; Pulses=pulses;
        }

        public static SkillMotion For(string id, int beat=0, bool rapid=false) => id switch
        {
            NineLotus.Id when beat==0 => new(Pose.Fold, Pose.Brace, 339, -10, 2, -6),
            NineLotus.Id when beat==1 => new(Pose.Lift, Pose.Fly, 462, 21, 82, 29),
            NineLotus.Id => new(Pose.Recoil, Pose.Kneel, 646, 18, 28, 55),
            "CP13-1" when beat==0 => new(Pose.Twist, Pose.Step, 159, 6, 0, 4),
            "CP13-1" when beat==1 => new(Pose.Fold, Pose.Brace, 168, -6, 3, 5),
            "VK01-1" when rapid => new(beat%2==0?Pose.Recoil:Pose.Twist, Pose.Brace, 125, 4, 0, 4),
            "CP01-1" => new(Pose.Inhale, Pose.Centre, 820, -2, 0, 0), // Tụ Tức
            "CP01-2" => new(Pose.Centre, Pose.Inhale, 740, 3, 0, 0), // Tĩnh Mạch
            "CP02-1" => new(Pose.Spring, Pose.Step, 350, -6, 10, 0), // Bộ Qua Khe
            "CP02-2" => new(Pose.Retreat, Pose.Brace, 420, 5, 9, 0), // Hồi Bộ
            "CP03-1" => new(Pose.Twist, Pose.Step, 335, 7, 2, 19), // Quét Lá Trúc
            "CP03-2" => new(Pose.Lift, Pose.Brace, 510, 13, 47, 28), // Chấn Trúc
            "CP04-1" => new(Pose.Invoke, Pose.Inhale, 930, -3, 3, 0), // Khê Tức
            "CP04-2" => new(Pose.Extend, Pose.Centre, 680, -4, 0, 0), // Mạch Nối Dòng
            "CP05-1" => new(Pose.Fold, Pose.Inhale, 760, 4, 0, 0), // Sương Hồi Xuân
            "CP05-2" => new(Pose.Spasm, Pose.Centre, 660, 4, 0, 0), // Dược Vụ Thanh Tâm
            "CP06-1" => new(Pose.Recoil, Pose.Twist, 325, 8, 5, 22), // Phất Liễu
            "CP06-2" => new(Pose.Fold, Pose.Retreat, 385, -8, 0, 29), // Liễu Tàng Phong
            "CP07-1" => new(Pose.Watch, Pose.Extend, 700, -3, 0, 0), // Dạ Văn Hiện Lộ
            "CP07-2" => new(Pose.Invoke, Pose.Extend, 630, 4, 0, 0), // Đăng Tâm Ấn
            "CP08-1" => new(Pose.Centre, Pose.Block, 530, -3, 0, 0), // Bế Mạch Hộ Tâm
            "CP08-2" => new(Pose.Root, Pose.Brace, 720, -5, 0, 0), // Trụ Khí
            "CP09-1" => new(Pose.Extend, Pose.Inhale, 845, 3, 2, 0), // Nạp Linh
            "CP09-2" => new(Pose.Block, Pose.Centre, 620, -3, 0, 0), // Mạch Vững
            "CP10-1" => new(Pose.Centre, Pose.Invoke, 840, 3, 4, 0), // Hợp Mạch
            "CP10-2" => new(Pose.Retreat, Pose.Root, 535, 11, 17, 77), // Thanh Huyền Chấn
            "CP11-1" => new(Pose.Recoil, Pose.Brace, 390, 10, 9, 31), // Trúc Lâm Trảm
            "CP11-2" => new(Pose.Twist, Pose.Kneel, 460, 9, 0, 35), // Hồi Phong Phản Kiếm
            "CP12-1" => new(Pose.Fold, Pose.Step, 365, -9, 2, 25), // Xuyên Vân Kiếm Khí
            "CP12-2" => new(Pose.Spasm, Pose.Root, 880, 5, 0, 9, 4), // Ngưng Sương Kiếm
            "CP13-1" => new(Pose.Recoil, Pose.Kneel, 440, 12, 21, 28), // Diệp Vũ Liên Hoàn
            "CP13-2" => new(Pose.Twist, Pose.Retreat, 410, 10, 8, 33), // Thu Phong Tán Diệp
            "CP14-1" => new(Pose.Block, Pose.Kneel, 570, 14, 0, 42), // Bích Hà Phá Thuẫn
            "CP14-2" => new(Pose.Lift, Pose.Retreat, 490, 12, 24, 51), // Khai Hà Kiếm Thế
            "CP15-1" => new(Pose.Spring, Pose.Block, 410, -7, 15, 0), // Bộ Kiếm Lăng Vân
            "CP15-2" => new(Pose.Kneel, Pose.Root, 655, -10, 0, 39), // Cửu Vân Hợp Kiếm
            "CP16-1" => new(Pose.Centre, Pose.Step, 770, 2, 0, 0), // Thanh Diệp Dược Vụ
            "CP16-2" => new(Pose.Fold, Pose.Centre, 690, -4, 0, 0), // Tịnh Thảo Giải Chướng
            "CP17-1" => new(Pose.Root, Pose.Invoke, 570, -4, 0, 0), // Dư Hỏa Ôn Mạch
            "CP17-2" => new(Pose.Lift, Pose.Fold, 490, 9, 32, 14), // Lô Hỏa Tán
            "CP18-1" => new(Pose.Spasm, Pose.Inhale, 795, 3, 3, 0), // Ngọc Lộ Tịnh Mạch
            "CP18-2" => new(Pose.Inhale, Pose.Block, 615, -3, 0, 0), // Tẩy Trần Hộ Mạch
            "CP19-1" => new(Pose.Kneel, Pose.Inhale, 980, -5, 6, 0), // Linh Chi Hồi Dương
            "CP19-2" => new(Pose.Brace, Pose.Centre, 760, 3, 0, 0), // Hộ Tức Hoãn Thương
            "CP20-1" => new(Pose.Inhale, Pose.Invoke, 990, -3, 7, 0), // Đan Hà Dưỡng Sinh
            "CP20-2" => new(Pose.Centre, Pose.Extend, 880, 2, 0, 0), // Hợp Dược Chuyển Khí
            "CP21-1" => new(Pose.Step, Pose.Root, 870, -6, 0, 0), // Tốn Kỳ Trói Bước
            "CP21-2" => new(Pose.Twist, Pose.Brace, 740, 6, 0, 0), // Định Mắt Trận
            "CP22-1" => new(Pose.Root, Pose.Extend, 550, -4, 0, 0), // Cắm Nghi Kỳ
            "CP22-2" => new(Pose.Retreat, Pose.Step, 405, 4, 13, 0), // Nghịch Vị
            "CP23-1" => new(Pose.Spring, Pose.Kneel, 985, -7, 0, 0), // Khảm Thủy Phược
            "CP23-2" => new(Pose.Spasm, Pose.Kneel, 620, 8, 12, 27, 5), // Chấn Lôi Động Mắt
            "CP24-1" => new(Pose.Block, Pose.Root, 650, -4, 0, 0), // Cấn Thổ Bình Phong
            "CP24-2" => new(Pose.Lift, Pose.Root, 630, 8, 22, 8), // Phong Môn Khép Trận
            "CP25-1" => new(Pose.Root, Pose.Block, 820, 3, 0, 0), // Khai Môn Hộ Trận
            World.ScrollWeapon.Source when beat==0 => new(Pose.Recoil, Pose.Step, 265, 13, 0, 12),
            World.ScrollWeapon.Source when beat==1 => new(Pose.Twist, Pose.Block, 310, -15, 14, -9),
            World.ScrollWeapon.Source => new(Pose.Fold, Pose.Kneel, 455, 23, 23, 34),
            HeavenScroll.Id when beat==0 => new(Pose.Root, Pose.Brace, 535, -14, 0, -22),
            HeavenScroll.Id when beat==1 => new(Pose.Lift, Pose.Kneel, 675, 19, 48, 12),
            "CP25-2" => new(Pose.Fold, Pose.Brace, 820, 32, 81, 79), // Bế Môn Hoán Thế
            "CP26-1" => new(Pose.Brace, Pose.Invoke, 750, 3, 0, 0), // Ô Kim Hàn Mạch
            "CP26-2" => new(Pose.Recoil, Pose.Root, 425, 11, 6, 45), // Chấn Khí Đầu Tiên
            "CP27-1" => new(Pose.Invoke, Pose.Block, 600, 4, 0, 0), // Đồng Tâm Điện Ấn
            "CP27-2" => new(Pose.Extend, Pose.Twist, 815, 4, 2, 0), // Hồi Ấn Hoàn Linh
            "CP28-1" => new(Pose.Twist, Pose.Fold, 305, 8, 3, 12), // Kích Phóng Phi Hoàn
            "CP28-2" => new(Pose.Retreat, Pose.Twist, 360, 9, 7, 16), // Dẫn Hoàn Chuyển Quỹ
            "CP29-1" => new(Pose.Root, Pose.Watch, 690, -3, 0, 0), // Lôi Đỉnh Tích Điện
            "CP29-2" => new(Pose.Spasm, Pose.Brace, 670, 11, 19, 32, 6), // Khai Đỉnh Tỏa Lôi
            "CP30-1" => new(Pose.Twist, Pose.Block, 530, -5, 0, 0), // Hợp Ấn Chuyển Thức
            "CP30-2" => new(Pose.Lift, Pose.Kneel, 610, 14, 36, 50), // Vạn Khí Kích Phát
            "CP31-1" => new(Pose.Hide, Pose.Watch, 865, -4, 0, 0), // Thính Tích
            "CP31-2" => new(Pose.Block, Pose.Inhale, 810, 6, 0, 0), // An Thú Thanh
            "CP32-1" => new(Pose.Watch, Pose.Twist, 710, 5, 0, 0), // Hạc Dực Trinh Sát
            "CP32-2" => new(Pose.Extend, Pose.Spring, 560, -6, 6, 0), // Hạc Hồi Hộ Chủ
            "CP33-1" => new(Pose.Recoil, Pose.Hide, 540, 13, 14, 40), // Hổ Dược Áp Trận
            "CP33-2" => new(Pose.Twist, Pose.Recoil, 375, 9, 4, 10), // Đồng Tâm Truy Kích
            "CP34-1" => new(Pose.Brace, Pose.Block, 785, -2, 0, 0), // Quy Giáp Che Chở
            "CP34-2" => new(Pose.Block, Pose.Twist, 590, -6, 0, 0), // Tĩnh Hồ Phân Thủy
            "CP35-1" => new(Pose.Extend, Pose.Invoke, 655, 5, 0, 0), // Hoán Thú Tiếp Chiến
            "CP35-2" => new(Pose.Lift, Pose.Twist, 725, 16, 44, 53), // Vạn Linh Hiệp Sức
            "CP36-1" => new(Pose.Hide, Pose.Centre, 725, -6, 0, 0), // Dạ Ảnh Liễm Tức
            "CP36-2" => new(Pose.Retreat, Pose.Hide, 475, 7, 14, 0), // Mượn Bóng Rút Lui
            "CP37-1" => new(Pose.Twist, Pose.Hide, 565, -5, 0, 0), // Mê Vân Dụ Ảnh
            "CP37-2" => new(Pose.Hide, Pose.Retreat, 425, 6, 8, 0), // Hoán Ảnh Triệt Thoái
            "CP38-1" => new(Pose.Spring, Pose.Hide, 385, -8, 8, 0), // Tàng Nguyệt Bộ
            "CP38-2" => new(Pose.Step, Pose.Hide, 665, -4, 0, 0), // Đoạn Tích
            "CP39-1" => new(Pose.Fold, Pose.Kneel, 530, -12, 0, 13), // Nhất Kích Đoạt Thế
            "CP39-2" => new(Pose.Brace, Pose.Hide, 705, -3, 2, 0), // Sương Dạ Triệt Ảnh
            "CP40-1" => new(Pose.Centre, Pose.Twist, 615, 4, 0, 0), // Thiên Ảnh Lưu Mốc
            "CP40-2" => new(Pose.Lift, Pose.Hide, 485, 5, 20, 0), // Vô Thanh Quy Ảnh
            "CP41-1" => new(Pose.Invoke, Pose.Watch, 795, 2, 0, 0), // Hiện Văn
            "CP41-2" => new(Pose.Centre, Pose.Fold, 720, -5, 0, 0), // Áp Văn Định Khí
            "CP42-1" => new(Pose.Twist, Pose.Inhale, 705, 4, 0, 0), // Chu Sa Tẩy Ấn
            "CP42-2" => new(Pose.Retreat, Pose.Kneel, 605, 12, 13, 116), // Hộ Linh Trấn Phù
            "CP43-1" => new(Pose.Spasm, Pose.Twist, 690, 5, 0, 0, 3), // Tam Triện Khắc Dấu
            "CP43-2" => new(Pose.Recoil, Pose.Fold, 515, 12, 16, 33), // Liên Văn Phát Hỏa
            "CP44-1" => new(Pose.Block, Pose.Fold, 550, 7, 0, 0), // Phản Phong Triện
            "CP44-2" => new(Pose.Spasm, Pose.Fold, 640, -7, 0, 10, 2), // Nghịch Văn Khóa Mạch
            "CP45-1" => new(Pose.Watch, Pose.Invoke, 870, -3, 0, 0), // Lục Ấn Khai Thư
            ThanhQuang.EmperorId when beat==2 => new(Pose.Spasm, Pose.Brace, 130, -5, 0, 0), // Long tức và mưa kiếm
            ThanhQuang.EmperorId when beat==0 => new(Pose.Fold, Pose.Kneel, 1120, -21, 13, 19, 2), // Đế Kiếm hạ xuống
            ThanhQuang.EmperorId => new(Pose.Root, Pose.Kneel, 460, -6, 0, 0), // Trùng Văn Áp Chế
            "CP46-1" => new(Pose.Root, Pose.Centre, 655, 3, 0, 0), // Thạch Tâm Hộ Thể
            "CP46-2" => new(Pose.Spring, Pose.Brace, 485, -6, 4, 0), // Hộ Sơn Chắn Lối
            "CP47-1" => new(Pose.Brace, Pose.Root, 950, -4, 0, 0), // Huyền Nham Định Thế
            "CP47-2" => new(Pose.Lift, Pose.Step, 610, 10, 28, 46), // Trấn Cước Phản Xung
            "CP48-1" => new(Pose.Extend, Pose.Block, 715, -3, 0, 0), // Hộ Hành Liên Kết
            "CP48-2" => new(Pose.Step, Pose.Spring, 385, -6, 0, 0), // Sơn Môn Triệu Hộ
            "CP49-1" => new(Pose.Kneel, Pose.Block, 815, -4, 0, 0), // Phục Địa Thủ Ấn
            "CP49-2" => new(Pose.Recoil, Pose.Retreat, 625, 15, 26, 54), // Trấn Sơn Hoàn Chấn
            "CP50-1" => new(Pose.Invoke, Pose.Root, 875, 4, 0, 0), // Sơn Hà Kết Giới
            "CP50-2" => new(Pose.Centre, Pose.Brace, 885, -3, 0, 0), // Hộ Thành Vô Gián
            "VK01-1" => new(Pose.Lift, Pose.Recoil, 755, 17, 53, 54), // Vạn Kiếm Quy Tông
            "PT01-1" => new(Pose.Kneel, Pose.Recoil, 830, 26, 19, 64, 1), // Pháp Tướng Trấn Sơn
            "HA01-1" => new(Pose.Twist, Pose.Spasm, 219, 12, 0, 11),
            "HA01-2" when beat<4 => new(Pose.Recoil, Pose.Brace, 170, beat%2==0 ? 9 : -9, 2, 4),
            "HA01-2" => new(Pose.Lift, Pose.Spasm, 297, -14, 24, 13),
            "HA01-3" when beat==3 => new(Pose.Lift, Pose.Kneel, 535, -24, 53, 49),
            "HA01-3" => new(Pose.Root, Pose.Fold, 354, 13, 5, -26, 2),
            "HA01-4" when beat<8 => new(Pose.Twist, Pose.Step, 201, beat%2==0?16:-16, 7, 8),
            "HA01-4" => new(Pose.Retreat, Pose.Fold, 465, 22, 29, 44),
            CrimsonArts.Prison when beat==BloodStorm.LastBeat => new(Pose.Lift, Pose.Kneel, 895, 49, 121, 144),
            CrimsonArts.Prison when beat==BloodStorm.RainBeats => new(Pose.Lift, Pose.Brace, 572, -32, 61, -26),
            CrimsonArts.Prison when beat==BloodStorm.RainBeats+1 => new(Pose.Fold, Pose.Kneel, 684, 36, 83, -38),
            CrimsonArts.Prison when beat%4==0 => new(Pose.Fold, Pose.Brace, 287, 23, 27, 15),
            CrimsonArts.Prison => new(Pose.Twist, Pose.Root, 244, beat%2==0?16:-17, 13, 8),
            // Keep enemies in the telegraph until the last wave. These are
            // hit poses, not replacements for the existing school techniques.
            string key when key.StartsWith("DH",System.StringComparison.Ordinal) => FireHit(key,beat),
            _ => default
        };

        private static SkillMotion FireHit(string id,int beat)
        {
            if(id.Length!=6 || id[4]!='-')return default;
            int n=(id[2]-'0')*10+id[3]-'0';
            bool finish=beat==2;
            int side=beat==1?-1:1;
            int grade=(n-1)/5;
            SkillMotion hit=n switch
            {
                1 or 7 => new(Pose.Twist,Pose.Step,finish?248:137,side*10,3,finish?9:0),
                2 or 14 => new(Pose.Root,Pose.Brace,finish?375:176,-7,0,finish?-8:0),
                3 or 12 or 13 => new(Pose.Lift,Pose.Step,finish?334:208,side*9,finish?21:8,finish?14:0),
                5 or 10 => new(Pose.Fold,Pose.Kneel,finish?422:203,-15,0,finish?13:0),
                6 => new(Pose.Spasm,Pose.Recoil,finish?307:132,side*12,4,0,2),
                8 => new(Pose.Brace,Pose.Root,finish?391:188,5,0,0),
                11 => new(Pose.Recoil,Pose.Retreat,finish?320:184,side*17,7,finish?23:0),
                _ => new(Pose.Recoil,Pose.Brace,finish?307:178,side*12,finish?12:4,finish?12:0)
            };
            if(grade<1)return hit;
            int force=grade*(finish?2:1);
            // Preserve roots, pulls and planted stances. Strong fire launches
            // higher and kicks harder on the final contact.
            return new SkillMotion(hit.Contact,hit.Recover,(int)System.Math.Round(hit.Span*1000)+14*force,
                (int)hit.Tilt+System.Math.Sign(hit.Tilt)*force*2,
                hit.Lift>0?(int)hit.Lift+force*4:0,
                (int)hit.Push+System.Math.Sign(hit.Push)*force*3,hit.Pulses);
        }
    }
}
