using UnityEngine;

namespace PhamNhanVanDao.World
{
    internal sealed class Treasure
    {
        public readonly string Name, Kind, Grade, Lore;
        public readonly Color Tint;
        public readonly int Style;
        public Rect UV { get; }
        public Texture2D Texture => TreasureCatalog.LoadSheet(sheet);
        private readonly int sheet;

        internal Treasure(int sheet, int cell, string name, string kind, string grade, string lore,
            int tint, int style = 0)
        {
            this.sheet = sheet;
            UV = TreasureCatalog.Region(sheet, cell);
            Name = name;
            Kind = kind;
            Grade = grade;
            Lore = lore;
            Style = style;
            Tint = new Color32((byte)(tint >> 16), (byte)(tint >> 8), (byte)tint, 255);
        }
    }

    // Indices are save IDs. Keep the original six sheets unmodified. Only sample each icon's inner square.
    internal static class TreasureCatalog
    {
        private const int Staff = 6, Bowl = 7, Twin = 8, EmberPair = 9, Scroll = 10;
        private static readonly string[] Sheets =
            { "WeaponsI", "WeaponsII", "WeaponsIII", "RelicsI", "RelicsII", "Diagrams" };
        private static readonly Texture2D[] Cache = new Texture2D[9];

        internal static Texture2D LoadSheet(int sheet)
        {
            if(sheet==Scroll) return ScrollWeapon.Atlas;
            if(sheet==EmberPair) return TwinEmber.Pair;
            if (!Cache[sheet])
                Cache[sheet] = sheet < Sheets.Length
                    ? Resources.Load<Texture2D>("SkillTrial/Treasury/" + Sheets[sheet])
                    : DrawGlyph(sheet);
            return Cache[sheet];
        }

        internal static Rect Region(int sheet, int cell)
        {
            if(sheet==Scroll) return ScrollWeapon.UV(cell);
            if (sheet >= Sheets.Length) return new Rect(0, 0, 1, 1);
            // Pixel coordinates of icon centres, from the upper-left of each original sheet.
            (float w, float h, int x, int y) = sheet switch
            {
                0 => (757, 485, 95, 53),
                1 => (761, 462, 100, 53),
                2 => (756, 510, 97, 58),
                3 => (757, 475, 92, 57),
                4 => (755, 460, 88, 55),
                _ => (562, 361, 98, 68)
            };
            int columns = sheet == 5 ? 3 : 4;
            int col = cell % columns, row = cell / columns;
            x += sheet == 5 ? 192 * col + col / 2 : (375 * col + 1) / 2;
            y += (sheet == 2 ? 173 : 153) * row;
            if (sheet == 4 && row == 2) y--;
            return new Rect((x - 28f) / w, 1f - (y + 28f) / h, 56f / w, 56f / h);
        }

        private const string Common = "Phàm phẩm", CommonHigh = "Phàm phẩm thượng",
            Low = "Linh phẩm hạ", Medium = "Linh phẩm trung", High = "Linh phẩm thượng",
            Earth = "Địa phẩm hạ", Sky = "Thiên phẩm hạ";

        private static Treasure Weapon(int id, string name, string grade, int style, int tint, string lore)
        {
            int sheet = id==TwinEmber.Id-1 ? EmberPair : id == 17 ? Staff : id == 18 ? Bowl : id / 12;
            return new Treasure(sheet, id % 12, name, "Vũ khí", grade, lore, tint, style);
        }

        public static readonly Treasure[] Weapons =
        {
            Weapon(0, "Trúc Kiếm", CommonHigh, 0, 0xA4E969, "Mỗi đốt trúc giữ lại một mùa mưa của rừng Thanh Huyền."),
            Weapon(1, "Trúc Côn", CommonHigh, 0, 0x83DA66, "Chiếc chuông nhỏ buộc vào thân trúc chỉ reo khi có yêu khí."),
            Weapon(2, "Thiết Kiếm", CommonHigh, 0, 0xDDEEFF, "Trên chuôi vẫn còn dấu triện đầu tiên của lò rèn Ngoại Môn."),
            Weapon(3, "Thiết Đao", CommonHigh, 0, 0xC9DAEF, "Sống đao mang vệt bạc của dòng suối nơi người thợ từng thề giữ núi."),
            Weapon(4, "Thiết Thương", CommonHigh, 0, 0xFAD086, "Tua đỏ đã bạc màu sau trăm năm trấn giữ cửa ải phía bắc."),
            Weapon(5, "Trúc Tiêu", Low, 0, 0xFBDC90, "Mỗi đêm trăng tròn, tiếng tiêu lại vọng về từ một ngọn núi khác."),
            Weapon(6, "Xích Viêm Song Kích", Low, 0, 0xFF8C45, "Hai đốm lửa trên song kích chưa từng tắt cùng một lúc."),
            Weapon(7, "Nhuyễn Tiên", Low, 2, 0xFFA2BD, "Dải lụa hồng từng là đuôi mây quấn quanh đỉnh Tử Hà."),
            Weapon(8, "Thiết Cốt Nha Nỏ", Low, 0, 0xEAC192, "Hình quạ đồng trên thân nỏ mở mắt khi sương núi vừa tan."),
            Weapon(9, "Thanh Huyền Kiếm", Low, 1, 0x82E7FF, "Vân kiếm hiện rõ dưới ánh trăng soi trên sân bái sư."),
            Weapon(10, "Phong Vân Linh Phiến", Low, 1, 0xA0EEFF, "Trong tranh quạt có một chiếc thuyền luôn đi ngược dòng."),
            Weapon(11, "Lục Độc Châm", Low, 3, 0xBDA0FF, "Sáu đường sáng tím vẽ lại chòm sao đã mất trên trời nam."),

            Weapon(12, "Linh Cung", CommonHigh, 0, 0xFFB360, "Mỗi khi tân nguyệt mọc, vành cung lại sáng thêm một nét."),
            Weapon(13, "Phi Đao Trúc Cơ", Low, 1, 0x75D6FF, "Ba cánh chim lam khắc trên ngọc bỗng tách ra khi gặp linh khí."),
            Weapon(14, "Ngọc Lưu Tiêu", Low, 1, 0x75F5EB, "Tiếng ngọc ngân giữa trưa có thể gọi một giấc mưa về sân đá."),
            Weapon(15, "Huyết Ma Liêm", Medium, 3, 0xFF5D79, "Dáng trăng khuyết đỏ sẫm gợi đêm phong ấn Huyết Ma."),
            Weapon(16, "Bạch Lôi Tiên", Medium, 1, 0xD5EEFF, "Sợi dây bạc lưu tiếng sấm đầu mùa trên đỉnh Lôi Vân."),
            Weapon(17, "Thanh Xà Trượng", High, 0, 0x73F0A1, "Linh xà trên đầu trượng ôm một giọt sương xanh suốt bốn mùa."),
            Weapon(18, "Tử Kim Bát", High, 2, 0xECC06B, "Lòng bát giữ bóng một đóa sen tím dù nước đã cạn từ lâu."),
            Weapon(19, "Xích Kim Phủ", High, 0, 0xFFA156, "Trong lớp kim quang còn phảng phất sắc lửa của Địa Tâm."),
            Weapon(20, "Lục Tinh Kiếm", High, 0, 0x8AF077, "Một mảnh sao rơi xuống rừng trúc hóa thành ánh kiếm màu lục."),
            Weapon(21, "Huyết Ma Phủ", High, 3, 0xEFA57C, "Ấn ma trên linh phủ đổi màu theo nhịp thở của người giữ nó."),
            Weapon(22, "Mã Trì Mác", High, 0, 0xF6DDA6, "Hồn ngựa trên thảo nguyên vẫn theo bóng chủ cũ về mỗi hoàng hôn."),
            Weapon(23, "Tử Vân Phiên", High, 2, 0xCC92FF, "Cờ tím vẫn tung bay trong hang đá không có gió."),

            Weapon(24, "Man Tượng Quyền Sáo", High, 0, 0xFFBF87, "Hình voi cổ trên giáp tay hiện rõ mỗi khi đất dưới chân rung chuyển."),
            Weapon(25, "Mị Hương Linh", High, 2, 0xFFCA78, "Tiếng chuông thoảng hương lan, dễ khiến khách đường xa nhớ lại quê nhà."),
            Weapon(26, "Huyền Thiết Trọng Kiếm", High, 3, 0xC4CADA, "Vệt đen dọc lưỡi là bóng đỉnh núi từng chôn thanh kiếm này."),
            Weapon(27, "Băng Linh Kiếm", Medium, 1, 0x68DFFF, "Dù bên lò đan, đầu kiếm vẫn đọng một hạt tuyết trong veo."),
            Weapon(28, "Hỏa Linh Kiếm", Medium, 0, 0xFF8844, "Màu lửa trên thanh kiếm rực nhất vào lúc mặt trời vừa mọc."),
            Weapon(29, "Huyết Kiếm", Medium, 3, 0xFF5E77, "Ánh đỏ trên thân kiếm là lời thề chưa trọn của một vị kiếm tiên."),
            Weapon(30, "Hắc Vũ Ma Phiến", High, 3, 0xBBA1E7, "Mười ba chiếc lông đen cất giấu bóng đêm của một khu rừng cổ."),
            Weapon(31, "Thanh Tiêu Ngọc Cầm", High, 1, 0x72ECCA, "Dây cuối cùng của ngọc cầm chỉ ngân khi người tri âm ở gần."),
            Weapon(32, "Phá Sơn Chùy", High, 0, 0xF79D61, "Hoa văn trên mặt chùy là bản đồ dãy núi trước ngày trời đất phân đôi."),
            Weapon(33, "Huyết Liên Trâm", High, 2, 0xFF759C, "Đài sen nhỏ hé thêm một cánh mỗi khi chủ nhân vượt qua tâm ma."),
            Weapon(34, "Tùng Vân Đại Đao", High, 0, 0xFFCB80, "Trong gương đao luôn có bóng một cội tùng đứng trên biển mây."),
            Weapon(35, "Đào Hoa Châm", High, 2, 0xFF8AAE, "Hương đào của ba mùa xuân còn vương trong hộp gấm."),
            new Treasure(Twin, 0, "Song Tiễn", "Vũ khí", High, "Hai linh tiễn cùng sinh từ một mạch ngọc. Mỗi tay dẫn một luồng sáng, hai luồng giao nhau tại đích.", 0x6AF3FF, 1),
            new Treasure(Scroll, 0, "Bát Môn Thiên Thư", "Vũ khí", Sky,
                "Thiên thư của Trận phong. Nét bút hóa thành mũi nhọn, phù ấn và vệt mực vàng. Khi khép Bát Môn, trang sách dựng thành bình phong.", 0x5DF4ED, 2)
        };

        private static Treasure Relic(int id, string name, string kind, string grade, int tint, string lore)
            => new Treasure(3 + id / 12, id % 12, name, kind, grade, lore, tint);

        public static readonly Treasure[] Relics =
        {
            Relic(0, "Nón Lá", "Pháp bảo", Common, 0xF8D399, "Chiếc nón của người đưa đò từng chở môn sinh đầu tiên qua sông."),
            Relic(1, "Trúc Diệp Bội", "Pháp bội", Common, 0xC8E99B, "Lá trúc dưới lớp hổ phách vẫn xanh như ngày vừa hái."),
            Relic(2, "Dược Y Bội", "Pháp bội", CommonHigh, 0xFBA25A, "Hồ lô nhỏ mang hương thuốc của vị y sư từng đi khắp mười châu."),
            Relic(3, "Hư Ảnh Phi Hành", "Hư ảnh", Sky, 0xACE7FF, "Đôi cánh sáng hiện lên giữa màn sương như bóng chim bên kia núi."),
            Relic(4, "Vạn Xích Nhất Tuyến", "Hư ảnh", "Thiên phẩm trung", 0xFFE4A1, "Một sợi nắng nối hai đầu trời từng dẫn đường cho đoàn tu sĩ lạc trong mây."),
            Relic(5, "Mũ Bạch Vân", "Pháp bảo", CommonHigh, 0xBCD9FF, "Đám mây trắng thêu trên mũ đổi hình theo gió."),
            Relic(6, "Mũ Tiêu Dao", "Pháp bảo", CommonHigh, 0x81B0FF, "Vành mũ còn lưu những câu thơ của một đạo nhân lang bạt."),
            Relic(7, "Mũ Tử Liên", "Pháp bảo", CommonHigh, 0xD699FF, "Đóa sen tím trên trán nở rộ mỗi đêm trăng sáng."),
            Relic(8, "Mũ Nguyệt Bạch", "Pháp bảo", CommonHigh, 0xCCD8FF, "Dưới ánh trăng, sợi bạc trên mũ kết thành hình trăng lưỡi liềm."),
            Relic(9, "Giáp Mộc Tâm", "Giáp", CommonHigh, 0x91DE69, "Mầm cây giữa ngực giáp vẫn đâm chồi vào tiết lập xuân."),
            Relic(10, "Giày Vân Bộ", "Hành ngoa", CommonHigh, 0x85B8FF, "Đường mây thêu dưới gót không nhuốm bụi đường."),
            Relic(11, "Tụ Linh Ngọc Bội", "Pháp bội", CommonHigh, 0x76F0DD, "Trong ngọc có một vòng linh khí lưu chuyển tựa nước suối."),

            Relic(12, "Hắc Thổ Linh Mã", "Phi hành", CommonHigh, 0xF79D5E, "Bóng linh mã in trong ngọc vẫn nhớ con đường cổ xuyên qua hoang mạc."),
            Relic(13, "Tụ Thần Linh Giới", "Linh giới", Low, 0x89CAFF, "Nhìn sâu vào mắt nhẫn sẽ thấy bầu trời yên tĩnh trước rạng đông."),
            Relic(14, "Xuyên Sơn Thiết Giáp", "Giáp", Low, 0x9CCFFF, "Từng phiến giáp mang dấu vảy của linh thú ngủ sâu trong núi."),
            Relic(15, "Lăng Tâm Linh Giới", "Linh giới", Medium, 0xC69BFF, "Mặt nhẫn tím phản chiếu điều mà chủ nhân chưa dám nói thành lời."),
            Relic(16, "Giày Lăng Phong", "Hành ngoa", Earth, 0x8DF383, "Hai cánh gió nhỏ ẩn trong đường thêu xanh lục trên cổ giày."),
            Relic(17, "Thú Tượng Giáp", "Giáp", Earth, 0xF7DEAB, "Thú văn bên vai là dấu ấn của bầy voi canh giữ cổng trời."),
            Relic(18, "Xà Lân Giáp", "Giáp", Common, 0xF48550, "Vảy xà đỏ phản chiếu ánh chiều trên bờ hồ Linh Xà."),
            Relic(19, "Thạch Phiến Giáp", "Giáp", Common, 0xBDC3D2, "Trăm mảnh đá xám vẫn ngân tiếng chuông của cổ tự."),
            Relic(20, "Trạch Thảo Giáp", "Giáp", Common, 0x94D47B, "Sợi cỏ bện trên vai còn giữ hơi sương đầm lầy phương nam."),
            Relic(21, "Huyết Xích Giáp", "Giáp", Common, 0xFFA090, "Ấn son giữa giáp ghi tên những người từng giữ thành trong đêm dài."),
            Relic(22, "Xà Nhãn Bội", "Pháp bội", Common, 0xFFB15B, "Đồng tử hổ phách trong mặt bội dõi theo ánh sáng gần nhất."),
            Relic(23, "Thạch Tâm Bội", "Pháp bội", Common, 0xAFCCEA, "Khi đặt tay lên mặt đá, đôi lúc có thể nghe nhịp đập của lòng núi."),

            Relic(24, "Liệt Hỏa Trận Bàn", "Trận bàn", "Linh phẩm", 0xFF844A, "Bốn cửa trận cùng sáng như đêm hội đèn tại Hỏa Vân Thành."),
            Relic(25, "Tụ Linh Trận Bàn", "Trận bàn", "Linh phẩm", 0x7CEBA2, "Từng vòng lục quang hội về tâm trận như suối đổ vào hồ."),
            Relic(26, "Loạn Lôi Hỏa Trận Bàn", "Trận bàn", "Địa phẩm", 0xFC92E8, "Hai dòng lôi hỏa đuổi nhau trên mặt bàn đồng không ngừng nghỉ."),
            Relic(27, "Đạo Gia Bát Quái Trận Bàn", "Trận bàn", Sky, 0xFFDD80, "Tám quẻ chạm trên gỗ đào đổi vị trí khi âm dương giao hòa."),
            Relic(28, "Ma Đạo Cửu U Trận Bàn", "Trận bàn", Sky, 0xA682FF, "Chín lớp xoáy tím sẫm mở ra một vực sâu tưởng chừng không đáy.")
        };

        // The staff and bowl slots on the second reference sheet are empty.
        // Original 56-pixel glyphs keep the same frame and scale as the other icons.
        private static Texture2D DrawGlyph(int sheet)
        {
            const int size = 56;
            const int ink = 0x160E29, gold = 0xF1A62A, lemon = 0xFFF893;
            const int dark = 0x085055, jade = 0x1BC482, mint = 0xBDFFF2;
            var pixels = new Color32[size * size];
            void Dot(int x, int y, int radius, int color)
            {
                var tint = new Color32((byte)(color >> 16), (byte)(color >> 8), (byte)color, 255);
                for (int j = -radius; j <= radius; ++j)
                    for (int i = -radius; i <= radius; ++i)
                        if (i * i + j * j <= radius * radius)
                            pixels[(y + j) * size + x + i] = tint;
            }

            if (sheet == Twin)
            {
                foreach (int sign in new[]{-1,1})
                    for (int j=0; j<42; j++)
                    {
                        int x=28+sign*(j-21)*2/3, y=7+j;
                        int span=j>31 ? (42-j)/2 : j<8 ? 3 : 1;
                        for(int i=-span-1;i<=span+1;i++)
                            Dot(x+i,y,0,Mathf.Abs(i)>span?ink:i==0?0xF5FFF7:j<8?gold:0x26CCEA);
                    }
            }
            else if (sheet == Staff)
            {
                for (int i = 7; i <= 39; ++i) Dot(i, i, 2, ink);
                for (int i = 7; i <= 39; ++i)
                {
                    Dot(i, i, 1, i % 8 <= 1 ? gold : dark);
                    Dot(i, i + 1, 0, i % 8 <= 1 ? lemon : jade);
                }
                Dot(7, 7, 2, gold);
                Dot(6, 8, 1, lemon);
                Dot(40, 40, 7, ink);
                Dot(40, 40, 6, gold);
                Dot(40, 40, 5, dark);
                Dot(40, 40, 4, jade);
                Dot(39, 42, 2, mint);
                for (int pass = 0; pass < 3; pass++)
                {
                    for (int i = 0; i < 32; i++)
                    {
                        float angle = (i - 18) * .145f;
                        int x = 40 + Mathf.RoundToInt(9 * Mathf.Cos(angle));
                        int y = 40 + Mathf.RoundToInt(9 * Mathf.Sin(angle));
                        Dot(x, y + pass / 2, 3 - pass, pass == 0 ? ink : pass == 1 ? dark : jade);
                    }
                }
                Dot(32, 45, 4, ink);
                Dot(32, 45, 3, jade);
                Dot(31, 46, 1, lemon);
                Dot(33, 39, 1, gold);
            }
            else
            {
                void Oval(int y, int width, int height, int color, bool lowerHalf = false)
                {
                    for (int j = -height; j <= (lowerHalf ? 0 : height); ++j)
                    {
                        int span = Mathf.RoundToInt(width * Mathf.Sqrt(1 - (float)(j*j)/(height*height)));
                        for (int x = -span; x <= span; ++x) Dot(28 + x, y + j, 0, color);
                    }
                }
                Oval(15, 11, 4, ink);
                Oval(15, 10, 3, gold);
                Oval(33, 22, 19, ink, true);
                Oval(33, 21, 17, 0x8541EC, true);
                Oval(34, 20, 15, 0x440B93, true);
                for (int i = -2; i <= 2; ++i)
                {
                    int y = 20 + i * i;
                    Dot(28 + i * 7, y, 3, gold);
                    Dot(28 + i * 7, y, 2, lemon);
                    Dot(28 + i * 7, y, 1, 0xCB4C1A);
                }
                Oval(34, 23, 10, ink);
                Oval(34, 22, 9, gold);
                Oval(35, 21, 8, lemon);
                Oval(35, 19, 7, 0xBB530F);
                Oval(34, 17, 6, gold);
                Oval(32, 14, 4, lemon);
                Dot(17, 37, 2, 0xFFFDE8);
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = sheet == Staff ? "Thanh Xà Trượng" : sheet==Twin ? "Song Tiễn" : "Tử Kim Bát",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
