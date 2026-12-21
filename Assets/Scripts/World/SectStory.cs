using System;
using PhamNhanVanDao.Core;
using UnityEngine;

namespace PhamNhanVanDao.World
{
    internal enum ChapterStep
    {
        Home, Rescue, Test, Water, Wood, Meal, Breath, Jade, Secret, Outer, Duel, Greet,
        Study, Inner, Elder, Vow, Lesson, Depart, Tiger, Stone, Report, Tower, End
    }

    // Lưu trong bản lưu chung (SaveGame.Current.story). ChapterStep lưu thành số: chỉ thêm bước mới vào cuối.
    [Serializable]
    internal sealed class SectStory
    {
        public ChapterStep step;
        public int merit, friendship, trust, rivalry, jadeChoice, lastReport;
        public string pupil="";
        public bool Started => step!=ChapterStep.Home;
        public bool CanJoin => !Started || step>=ChapterStep.Vow;
        public bool Ended => step==ChapterStep.End;
        // Những đêm luyện tập trong truyện có thể giúp lên tầng, nhưng phải tự vượt đại cảnh giới.
        public string CultivationGoal(PlayerState player) => step switch
        {
            ChapterStep.Breath when player.realm < Realm.LuyenKhi => "Luyện Khí tầng 1",
            ChapterStep.Study when player.Level < CultivationPath.Level(Realm.TrucCo, 3) => "Trúc Cơ hậu kỳ",
            _ => null
        };
        public bool Combat => step is ChapterStep.Outer or ChapterStep.Duel or ChapterStep.Inner or ChapterStep.Tiger;
        public string Opponent => step switch
        {
            ChapterStep.Outer=>"Giáo tập", ChapterStep.Duel=>"Triệu Vũ",
            ChapterStep.Inner=>"Giáo đầu", ChapterStep.Tiger=>"Linh Hổ dị biến", _=>""
        };
        /// <summary>Mã đối thủ của một trận trong truyện, dùng cho sự kiện <see cref="GameEvents.EnemyDefeated"/>.</summary>
        public static string OpponentId(ChapterStep fight) => fight switch
        {
            ChapterStep.Outer=>"giao_tap_ngoai_mon", ChapterStep.Duel=>"trieu_vu",
            ChapterStep.Inner=>"giao_dau_noi_mon", ChapterStep.Tiger=>"linh_ho_di_bien", _=>""
        };

        internal void Validate()
        {
            if(step<ChapterStep.Home || step>ChapterStep.End) step=ChapterStep.Home;
            merit=Mathf.Max(0,merit);
            pupil??="";
        }

        // One persistent checkpoint per encounter, never per frame or per retry.
        public void Next(int choice=0)
        {
            if(Ended || CultivationGoal(SaveGame.Player) != null) return;
            switch(step)
            {
                case ChapterStep.Water: case ChapterStep.Wood: merit+=100; break;
                case ChapterStep.Meal:
                    if(choice==0) friendship++;
                    if(choice==1) rivalry++;
                    break;
                case ChapterStep.Jade: merit+=300; break;
                case ChapterStep.Secret:
                    jadeChoice=choice;
                    if(choice==0) trust++;
                    if(choice==1) friendship++;
                    break;
                case ChapterStep.Outer: merit+=200; break;
                case ChapterStep.Duel: merit+=250; break;
                case ChapterStep.Greet: rivalry+=choice==0 ? -1 : 1; break;
                case ChapterStep.Study: merit+=250; break;
                case ChapterStep.Report:
                    lastReport=choice;
                    if(choice==0) trust+=2; else { trust--;friendship++; }
                    break;
            }
            step++;
            SaveGame.Player.FollowStory(step,true);
            SaveGame.Save();
        }

        internal sealed class Page
        {
            public readonly string Title, Place, Speaker, Words;
            public readonly Vector2 At;
            public readonly string[] Actions;
            public Page(string title,string place,float x,float y,string speaker,string words,params string[] actions)
            {
                Title=title; Place=place; At=new(x,y); Speaker=speaker; Words=words; Actions=actions;
            }
        }

        public Page Read()
        {
            string friend=friendship>0 ? "Thuốc của Lâm An hồi 22 máu trước trận. " : "";
            string rival=rivalry>0 ? "Triệu Vũ quay lưng bỏ đi." : "Triệu Vũ lặng lẽ chỉ cho ngươi chỗ đặt chân khi bước vào trận.";
            string report=lastReport==0 ? (trust>=3 ? "Trưởng lão giao bản dập cùng sổ ra vào tháp. Tên người trực đêm ấy bị xóa." : "Trưởng lão giao ngươi bản dập và cho phép tra sổ người ra vào tháp.") :
                "Ngươi giấu chuyện vết cạy. Lâm An hẹn cùng ngươi lần theo dấu người đã mở tháp.";
            return step switch
            {
                ChapterStep.Home=>new("Đêm trước vụ gặt","Thanh Vân Thôn  /  Hồi ức",0,-57,"Trưởng thôn",
                    "Ta cứ tưởng chúng xuống ăn lúa. Nhìn kỹ đi, con nào cũng chạy về phía mặt trời mọc. Có thứ gì trong rừng khiến cả đàn sợ hơn cả lửa.\n\nPhía sau hàng rào gãy có tiếng gọi yếu ớt.",
                    "Bắt đầu hành trình"),
                ChapterStep.Rescue=>new("Bàn tay dưới đống rơm","Đường làng  /  Hồi ức",-6,-53,"Đứa trẻ",
                    "Cháu ôm chặt túi thóc giống như cha dặn. Đến khi ngẩng lên thì cha đã bị xà nhà đè mất rồi…\n\nBạn cùng dân làng nâng thanh xà, băng vết thương và dựng lại hàng rào. Trên đường núi, một đoàn áo xanh vừa tới.",
                    "Giúp người bị nạn"),
                ChapterStep.Test=>new("Một đốm sáng","Cổng Tạp Dịch",4,-53,"Chấp sự tuyển sinh",
                    "Đặt tay lên đây. Đừng rụt lại. Đốm sáng nhỏ thế này cũng là linh căn.\n\nÁo vải, một quyển dẫn khí, một đôi thùng nước. Việc trong tông phải làm cho đủ. Giờ còn lại, ngươi muốn tu đến đâu thì tự mình tu.",
                    "Nhận áo tạp dịch"),
                ChapterStep.Water=>new("Hai thùng nước","Giếng phía đông",8,-48,"Lâm An",
                    "Gánh nghiêng thế kia thì về tới bếp chỉ còn nửa thùng. Để ta chỉ cho. Đi đều, đừng đuổi theo nhịp nước.\n\nGánh đủ nước cho nhà bếp để nhận 100 cống hiến.",
                    "Gánh nước về bếp"),
                ChapterStep.Wood=>new("Một bó củi khô","Bếp phía tây",-13,-47,"Lâm An",
                    "Đêm nay trời trở gió. Chẻ nhỏ chỗ củi này cho lò thuốc ở nhà dưới nhé. Ta sẽ giữ cơm cho ngươi.\n\nHoàn thành việc trong ngày để nhận 100 cống hiến.",
                    "Chẻ củi cho lò thuốc"),
                ChapterStep.Meal=>new("Nửa bát cơm","Khu Tạp Dịch",-3,-55,"Triệu Vũ",
                    "Hai kẻ chung một bát cơm, sau này định chung cả một viên Trúc Cơ Đan sao?\n\nLâm An đứng dậy, giấu gói thuốc cần đưa lên cổng vào trong tay áo.",
                    "Bênh Lâm An và giúp chuyển thuốc","Đáp trả Triệu Vũ","Im lặng đi qua"),
                ChapterStep.Breath=>new("Nhịp nước trong đêm","Phòng chung  /  Ban đêm",-6,-46,"Lời ghi trong sách",
                    "Đợi nước trong bát lặng rồi mới dẫn khí.\n\nDưới ánh đèn, bạn nhận ra ba vết cháy ở đáy bát. Bên lề sách có một dòng chữ nhỏ. “Sét đánh ba lần. Đỡ được hai đạo, kinh mạch sẽ khai thông.”\n\nĐạt Luyện Khí tầng 1 rồi tiếp tục khổ luyện đến tầng 5.",
                    "Khổ luyện đến tầng 5"),
                ChapterStep.Jade=>new("Nét khắc thứ sáu","Lối trúc Hậu Sơn",-38,40,"Lâm An",
                    "Đừng nhổ cả rễ. Khoan… có miếng ngọc kẹt bên dưới. Năm nét nguyên vẹn, còn nét này bị cắt ngang.\n\nÁnh sáng từ ngón tay bạn nối liền nét đứt. Rừng trúc bỗng im bặt. Chuyến hái thuốc được ghi thêm 300 cống hiến.",
                    "Thu linh thảo và nhặt ngọc"),
                ChapterStep.Secret=>new("Gửi ngọc cho ai?","Khu Học Tập",9,-21,"Quản sự",
                    "Có người nghe tiếng thú chạy suốt đêm. Ai ở Hậu Sơn hôm qua, hãy kể lại những gì mình đã thấy.\n\nSau nhiều tháng chuyên cần, bạn đã ở sát ngưỡng Luyện Khí tầng chín.",
                    "Giao ngọc và giữ bản dập","Cho Lâm An xem","Giữ kín, hỏi riêng thủ thư"),
                ChapterStep.Outer=>new("Khảo hạch Ngoại Môn","Sân Luyện Võ Ngoại Môn",-10,-24,"Giáo tập",
                    (jadeChoice==2 ? "Thủ thư khẽ dặn: “Đó là chữ trên khóa phong ấn. Đừng để ngọc chạm vào bia.” " :
                    jadeChoice==0 ? "Quản sự cất ngọc vào hộp và giao bạn bản dập. " : "Lâm An chép lại sáu nét, giấu trong túi áo. ")+
                    "Luyện Khí tầng 9, đủ 500 cống hiến. Hãy đánh bại ta để nhận thẻ đệ tử Ngoại Môn.",
                    "Vào khảo hạch"),
                ChapterStep.Duel=>new("Người từng xách nước","Đại bỉ Ngoại Môn",-7,-27,"Triệu Vũ",
                    "Lần trước gặp ngươi ở đây, ta còn phải tránh nước văng từ đôi thùng ấy. Hôm nay, để xem ta phải tránh thứ gì.\n\n"+friend+"Đánh bại Triệu Vũ trong kỳ đại bỉ.",
                    "Bước lên võ đài"),
                ChapterStep.Greet=>new("Sau tiếng trống","Đại bỉ Ngoại Môn",-7,-27,"Triệu Vũ",
                    "Ngươi đã thắng. Còn đứng đó làm gì?\n\nHắn chật vật đứng lên, tay áo rách một đường dài. Cả sân đợi xem bạn sẽ làm gì.",
                    "Chắp tay chào đối thủ","Rời sân không ngoảnh lại"),
                ChapterStep.Study=>new("Qua mùa mưa","Khu Học Tập",12,-24,"Giáo tập",
                    rival+"\n\nMưa dầm suốt tháng. Tiếng sấm đã vọng vào tận lớp học. Hãy vượt lôi kiếp Trúc Cơ, luyện đến hậu kỳ rồi nộp sổ tu tập để nhận 250 cống hiến cuối cùng.",
                    "Nộp sổ tu tập"),
                ChapterStep.Inner=>new("Cánh cửa thứ hai","Sân Luyện Võ Nội Môn",0,1,"Giáo đầu",
                    "Trúc Cơ hậu kỳ. Một nghìn hai trăm cống hiến. Đủ cả. Bây giờ cho ta xem ngươi còn bình tĩnh được bao lâu khi người trước mặt không chịu nhường một bước.",
                    "Thí luyện Nội Môn"),
                ChapterStep.Elder=>new("Tên trên bảng vàng","Sân Triệu Tập",0,23,"Trưởng Lão Truyền Công",
                    "Từ hôm nay, tên ngươi ghi vào sổ Nội Môn. Mảnh ngọc ấy từng nằm trên bia phong ấn ở Vạn Thú Sâm Lâm. Nếu nó bị ai gỡ xuống, cả Thanh Vân Thôn sẽ còn gặp nạn.",
                    "Nhận lệnh điều tra"),
                ChapterStep.Vow=>new("Chọn một người thầy","Đài Bái Sư",-6,24,"Trưởng Lão Truyền Công",
                    "Năm phong đang đợi ngươi. Nếu đã có thư mời riêng, ngươi cũng có thể trình thư tại đây. Hãy chọn một sư phụ chính và luyện một chiêu trước khi hạ sơn.",
                    "Mở sổ bái sư"),
                ChapterStep.Lesson=>new("Buổi học đầu tiên","Sân luyện của sư môn",0,0,"Sư phụ",
                    "Ta không cần ngươi thuộc hết cả quyển. Hãy chọn một chiêu, thi triển nó rồi trở về. Đến lúc nguy cấp, đó sẽ là điều ngươi còn nhớ.",
                    "Vào sân luyện"),
                ChapterStep.Depart=>new("Hạ sơn","Cổng Tạp Dịch",2,-55,"Lâm An",
                    friend+"Ngươi có nhớ mấy con thú bỏ chạy hôm ấy không? Nếu gặp chúng trong rừng, hãy nhìn xem chúng sợ thứ gì. Đừng chỉ nhìn nanh vuốt của chúng.",
                    "Đi Vạn Thú Sâm Lâm"),
                ChapterStep.Tiger=>new("Mắt hổ dưới bia đá","Vạn Thú Sâm Lâm  /  Lối vào di tích",-41,40,"Dấu vết",
                    "Bên đàn thú đã chết, một con Linh Hổ dị biến chắn lối. Mỗi lần bia đá lóe sáng, nó lại lao về phía có người.\n\nDùng chiêu sư môn hoặc công pháp cơ bản. Nhấn Shift để né khi vòng đỏ xuất hiện.",
                    "Đối đầu Linh Hổ"),
                ChapterStep.Stone=>new("Vết cạy còn mới","Di tích trong rừng",-41,40,"Bia phong ấn",
                    "Lớp bùn dưới móng hổ đã khô. Đất dưới chân bia vẫn còn ẩm. Có kẻ đã quay lại đây sau khi đàn thú chết.\n\nTrong khe đá là một vết cạy thẳng, vừa đúng chỗ đặt miếng ngọc. Bạn dùng giấy dập lại dấu vết.",
                    "Mang bản dập về tông"),
                ChapterStep.Report=>new("Điều chưa nói","Bậc thềm Thánh Điện",1,44,"Trưởng Lão Truyền Công",
                    "Đá nứt vì thú dữ hay có người đã động vào phong ấn? Hãy nghĩ kỹ trước khi trả lời. Lời ngươi nói hôm nay sẽ được chép nguyên văn vào sổ của tông môn.",
                    "Báo cáo cả vết cạy","Giữ lại chuyện vết cạy"),
                ChapterStep.Tower=>new("Tiếng chuông thứ chín","Tháp Truyền Thừa  /  Ban đêm",44,34,"Dư âm",
                    report+"\n\nTiếng chuông vượt qua mặt hồ. Trên cánh cửa tháp chín tầng, dưới một lớp bụi, bạn thấy lại sáu nét khắc. Cả hai dấu đều khuyết đúng một nét.",
                    "Đặt bản dập lên cửa tháp"),
                _=>new("Người ở trong núi","Kết thúc bản demo",44,34,"Phàm Nhân Vấn Đạo",
                    "Vết khuyết trùng khít. Từ phía bên kia cửa, ai đó rút tay khỏi chốt gỗ.\n\nBạn đã biết dấu ấy xuất hiện ở đâu. Còn người phá phong ấn, có lẽ đang ở gần hơn bạn tưởng.\n\n"+report,
                    "Tiếp tục tu luyện")
            };
        }
    }
}

