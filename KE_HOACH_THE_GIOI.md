# Kế hoạch thế giới mở: Khu vực thử thách tu tiên

Bản đề xuất ngày 16/12/2026. Chưa bắt đầu làm. Nhóm cần chốt các mục ở phần [Cần chốt](#7-cần-chốt) trước khi làm giai đoạn 1.

## 1. Mục tiêu

- Mở rộng từ một tông môn thành **một thế giới gồm nhiều vùng nối liền**. Người chơi đi bộ hoặc ngự kiếm từ vùng này sang vùng khác, không có màn hình chờ, giống thế giới mở của Genshin.
- Mỗi vùng có địa hình, cảnh, cơ chế môi trường, tài nguyên, quái và nhiệm vụ riêng.
- Bối cảnh theo ảnh ý tưởng "Bản đồ thế giới – Khu vực thử thách tu tiên": săn quái, thu thập linh thạch và linh thảo.
- Giữ cách làm nền render sẵn từ Blender như Thanh Huyền Tông, để cả game cùng một chất ảnh.

## 2. Nghiên cứu

### Thiết kế thế giới mở

Những điều các game thế giới mở (Genshin là ví dụ rõ nhất) làm, áp dụng được cho mình:

- **Bản sắc vùng:** mỗi vùng có một chủ đề nhìn là nhận ra (màu đất, cây, kiến trúc), một cơ chế môi trường riêng, một đặc sản để thu thập, một bộ quái riêng và một trùm. Genshin quy hoạch đủ bảy vùng ngay từ đầu rồi mới làm dần.
- **Ranh giới tự nhiên:** các vùng ngăn nhau bằng núi, sông, vực, và nối qua vài cửa (cầu, đèo, hẻm núi). Người chơi biết mình vừa sang vùng mới. Với code, cửa nối cũng là chỗ để tải trước vùng kế tiếp.
- **Mốc nhìn từ xa:** núi lửa, đỉnh tuyết, tháp… đứng chỗ nào cũng thấy, kéo người chơi đi tới.
- **Điểm dịch chuyển và bia mở bản đồ:** điểm dịch chuyển mở khi chạm vào. Một mốc riêng (Genshin dùng tượng thần) mở bản đồ của cả vùng.
- **Độ khó tăng dần** theo khoảng cách từ trại an toàn. Vùng cuối khoá bằng cảnh giới.

### Kỹ thuật trong Unity

- Thế giới lớn được chia khúc. Mỗi khúc là một scene, **tải cộng thêm (additive) và bất đồng bộ** theo vị trí người chơi, rồi dỡ khi đi xa. Game 2D Moo Lander làm một thế giới liền mạch theo đúng cách này.
- Rủi ro chính là **giật khung khi tải**. Editor tải nền chậm hơn bản build, nên phải đo trong bản build.
- Ảnh nằm trong thư mục `Resources` **không đi qua đường tải ảnh bất đồng bộ** (Async Upload Pipeline) mà tải đồng bộ. Vì vậy ô nền không để trong `Resources`; để scene tham chiếu ảnh thì được tải bất đồng bộ.
- Dỡ ảnh không giải phóng bộ nhớ ngay. Nên trải việc tải và dỡ ra nhiều khung hình.
- Addressables (gói chính chủ của Unity) cho phép tải riêng từng ô ảnh. Đây là gói mới phải cài, nên chỉ dùng khi cách chia theo vùng không đủ (và hỏi trước khi cài).

## 3. Hiện trạng và giới hạn

Số đo của Thanh Huyền Tông hiện tại:

| Số đo | Giá trị |
|---|---|
| Mặt đất | khoảng 148 × 138 m (lưới đi lại 592 × 552 ô, mỗi ô 0.25 m) |
| Ô nền | 20 ô (4 hàng × 5 cột), mỗi ô 2048 × 2048 px, 6 lớp |
| Dung lượng đĩa | 109 MB |
| Thời gian render cả map | khoảng 1 giờ trên RTX 3050, tức khoảng 3 phút mỗi ô |
| Bộ nhớ đồ hoạ (ước tính) | khoảng 25 MB mỗi ô. Riêng lớp D và O mỗi lớp 8 MB vì là 16 bit không nén. Cả tông môn khoảng 500 MB, hiện nạp hết một lúc. |
| Camera | `orthographicSize` 8, tức nhìn thấy cao 16 m. Ở 1080p là khoảng 1 px ảnh trên 1 px màn hình, nên **không giảm được độ phân giải ảnh nền** mà không mờ. |
| Tốc độ đi bộ | 4.5 m/s, băng qua tông môn mất khoảng 30 giây |

Vì camera chúc 30°, trên mặt đất phẳng một ô nền phủ 32 m theo chiều ngang và 64 m theo chiều dọc. Núi cao tốn thêm hàng ô.

Hệ quả:

- **Không nạp cả thế giới một lúc được.** Một thế giới cỡ 100 ô cần khoảng 2.5 GB bộ nhớ đồ hoạ.
- **Thời gian render và dung lượng git tăng theo số ô.** Mỗi vùng phải gọn, và chỉ render lại những ô bị đổi.
- **Nhiều nền cùng lúc: đã sửa ngày 16/12/2026** (mục 5.3).
  - Trước đây `TongMonView.HeightAt` hỏi thẳng một nền, và mỗi nền tự đặt biến shader toàn cục, tự giữ bảng mờ vật che.
  - Nay độ cao hỏi `WorldGround` (đúng vùng chứa điểm), phần chung nằm trong `WorldLook`. Tông môn vẫn chạy như cũ.
  - Số hiệu vật che của tông môn vẫn đánh theo thứ tự dựng cả map. Vùng mới dùng dải riêng (mục 5.4).
  - Vòng va chạm ngoài cùng trong `walls` vẫn khép kín tông môn. Vùng mới chỉ giữ phần biên nằm trong lõi của mình.
- **Chiến đấu:**
  - Trận thật nằm trong sân thử `SanThuChieuThuc` (`SkillTrialArena`): scene riêng, toạ độ pixel riêng, vào bằng chuyển scene.
  - Ngoài thế giới mới có động tác đâm kiếm (`HeroActions.Attacking`), chưa có mục tiêu nào nhận đòn.
- **Vật phẩm:** đã có từ ngày 16/12/2026 (`ItemDefinition`, `ItemBook.Give`, `ItemCollected`, mục tiêu `Collect`), cùng điểm hái linh thảo, linh thạch trong tông môn. Điểm hái ngoài thế giới (34 chỗ, tám loại) có từ ngày 22/12/2026. Quái rơi đồ có từ ngày 23/12/2026 (Thanh Lang, Độc Chu; ngày 24/12/2026 thêm Thụ Yêu, Linh Thố, Độc Phong).
- **Lớp mặt nạ M** chỉ có ba kênh RGB (nước, thác, lá) và đã dùng hết. Dung nham cần thêm kênh.

## 4. Quy hoạch thế giới

Lấy theo ảnh ý tưởng. Tên vùng giữ như trong ảnh. Tên quái, cơ chế và cỡ vùng là đề xuất để nhóm sửa.

**Bản dựng thô (người dùng duyệt ngày 16/12/2026):**
- Bố cục nằm ở `Tools/Blender/quy_hoach.py`. Lệnh `Tools/Blender/ban_do.py` render ảnh nhìn từ trên xuống: toàn cảnh và từng vùng.
- Tông môn nằm giữa, tám vùng bao quanh, trong x −230..210, y −180..190 (khoảng 440 × 370 m). Mép tây, đông, bắc là núi bao. Mép nam chỉ là đồi thoải bắt đầu ngay ngoài ranh thế giới, vì camera nhìn từ phía nam chếch 30°: một vách cao 20 m ở mép nam che mất khoảng 35 m đất phía sau nó (từng che cả Trạm Tiếp Tế).
  - Bảy vùng giữ hướng như ảnh ý tưởng. Vạn Yêu Lâm (giữa ảnh) dời sang phía tây để nhường chỗ cho tông môn.
  - Người dùng duyệt nội dung từng vùng ngày 16/12/2026 và yêu cầu đặt tông môn ở giữa. Bản đầu (thế giới nằm hết bên phải tông môn) đã bỏ.
- Tông môn có bốn cửa ra:

  | Cửa | Sang vùng | Qua | Hiện trạng |
  |---|---|---|---|
  | Cổng nam (Cổng Tạp Dịch) | Thần Thảo Cốc, rồi cầu gỗ sang Tiên Phong Doanh | Cầu đá qua Sông Vân Vụ | Đã có |
  | Cổng tây | Vạn Yêu Lâm, Tiên Phong Doanh | Cầu gỗ qua Suối Khoáng | Làm thêm |
  | Cổng đông | Huyết Thú Nguyên | Cầu đá qua Sông Vân Vụ | Làm thêm |
  | Đường hậu sơn | Huyền Tinh Sơn Mạch | Bậc đá sau Sảnh Chính | Làm thêm |

  - Ba cửa làm thêm phải sửa `tong_mon_layout.py` (mở tường tầng Tạp Dịch hai bên, mở lối sau Sảnh Chính) và render lại vài ô tông môn.
  - Cổng đông và hậu sơn dẫn thẳng vào vùng cấp cao, nên cần khoá theo cấp bậc (ví dụ Nội Môn mới qua được). Chưa chốt.
- Ước tính 92 ô nền cho tám vùng, chưa kể 20 ô đã có của tông môn. Chỉ tính ô camera thấy được từ chỗ đi được.

| Vùng | Hướng so với tông môn | Ô nền |
|---|---|---|
| Tiên Phong Doanh | Tây nam | 10 |
| Linh Thạch Khoáng Động | Tây bắc | 17 |
| Huyền Tinh Sơn Mạch | Bắc | 13 |
| Yêu Vương Điện | Đông bắc | 11 |
| Vạn Yêu Lâm | Tây | 10 |
| Huyết Thú Nguyên | Đông | 9 |
| Thần Thảo Cốc | Nam | 12 |
| Bách Dược Sơn | Đông nam | 10 |

Linh Thạch vẫn nhỉnh hơn ngưỡng khoảng 16 ô mỗi vùng. Cột "Cỡ" trong bảng dưới là ước tính cũ.

**Hệ quả cho khung tải vùng (đã làm cho lát cắt dọc):**
- Lõi vùng là đa giác mặt bằng (`poly` trong `quy_hoach.py`), không còn là dải x.
- Ô nền không khai báo tay. `the_gioi.py data` tính: ô nào camera thấy được từ một chỗ đi tới được thì phải có, vùng giữ ô là vùng có nhiều mặt đất trong ô nhất. Tiên Phong Doanh 13 ô, Vạn Yêu Lâm 14 ô.
- **Kết giới:** scene thế giới không có nền tông môn, nên camera không bao giờ được thấy ô của tông môn. Chỗ nào đứng đó mà thấy ô tông môn thì không cho đi. Mép chỗ đi được ở đó (và ở mép vùng chưa dựng) dựng vòng cột đá kết giới nối dây bùa, tự đặt theo chỗ đi được. Hiện kết giới chạy dọc x ≈ −104,5 (Vạn Yêu Lâm và phía bắc Tiên Phong Doanh) và ngang y ≈ −115 ở phía đông nam Tiên Phong Doanh. Cổng đông doanh trại vì thế đóng. Cầu gỗ sang tông môn và Thần Thảo Cốc chỉ để nhìn.
- Khi nối liền tông môn với thế giới (giai đoạn 5), tông môn thành một vùng, kết giới phía đông bỏ đi và các ô viền tông môn phải render lại cùng cảnh vùng bên cạnh.

- **Bối cảnh:** đây là vùng đất thử thách mà Thanh Huyền Tông quản. Tiên Phong Doanh là tiền đồn của tông môn.
- **Vị trí tông môn:** tông môn giữ nguyên toạ độ gốc (0, 0) như bây giờ, để không phải dựng lại. Từ 16/12/2026 thế giới bao quanh tông môn (xem bản dựng thô ở trên).

| # | Vùng | Vai trò | Địa hình, cảnh | Cơ chế riêng | Tài nguyên | Quái (đề xuất) | Cảnh giới gợi ý | Cỡ (ô) |
|---|---|---|---|---|---|---|---|---|
| 1 | Tiên Phong Doanh | Trại an toàn, điểm xuất phát | Doanh trại tường gỗ, lều, lửa trại, tháp canh, Trạm Tiếp Tế | Không có quái. Hồi khí huyết. NPC giao việc và bán đồ. Truyền tống trận về tông môn. | — | — | mọi cảnh giới | 6 |
| 2 | Thần Thảo Cốc | Vùng nhập môn | Thung lũng hoa, Đồng Linh Thảo, ruộng, suối, cầu gỗ | Dễ: quái hiền, nhiều điểm hái | Linh thảo thường | Linh Thố (bỏ chạy), Độc Phong (bầy ong) | Luyện Khí 1–3 | 8 |
| 3 | Vạn Yêu Lâm | Rừng săn quái chính | Rừng cổ thụ, Phế Tích Cổ, Rừng Sương Mù | Sương mù che tầm nhìn và bản đồ nhỏ. Quái phục kích. | Linh mộc, nấm | Thanh Lang (theo bầy), Độc Chu (thả từ trên cây), Thụ Yêu (tinh anh) | Luyện Khí 2–5 | 15 |
| 4 | Bách Dược Sơn | Vùng dược liệu | Ruộng bậc thang, nấm khổng lồ, Hồ Linh Dược, thác | Bào tử nấm: đứng trong vùng bào tử thì mất máu | Linh thảo quý, linh chi | Nấm Yêu (nổ bào tử), Dược Xà, Hồ Quy (tinh anh) | Luyện Khí 4–7 | 12 |
| 5 | Linh Thạch Khoáng Động | Vùng khoáng | Núi đá xám, đường ray, Bãi Khai Thác, tinh thạch xanh. Hầm Mỏ Cổ là bí cảnh riêng. | Hầm tối, tinh thạch là nguồn sáng (dùng lớp L đèn đêm) | Linh thạch | Thạch Khôi (chậm, giáp dày), Tinh Thử (cướp đồ rồi chạy), Huyết Bức (hút linh lực) | Luyện Khí 5–8 | 12 |
| 6 | Huyền Tinh Sơn Mạch | Vùng núi cao | Núi tuyết, tinh thể tím, Thác Vân Vụ, Đỉnh Linh Phong | Gió lạnh trên đỉnh hút linh lực. Có vực phải ngự kiếm qua. | Huyền tinh, tuyết liên | Tuyết Viên (ném đá), Phong Ưng (lao từ trên xuống), Băng Linh | Luyện Khí 7–9 | 16 |
| 7 | Huyết Thú Nguyên | Hoang mạc | Hẻm đá đỏ, xương thú khổng lồ, Sa Nguyên | Ban đêm quái mạnh hơn (dùng `DayNightClock`) | Thú cốt, huyết tinh | Sa Hạt (chui dưới cát), Cốt Lang, Huyết Thú (tinh anh, lao húc) | Luyện Khí 8 – Trúc Cơ 1 | 12 |
| 8 | Yêu Vương Điện | Vùng trùm | Núi Lửa Ma Thần, Vực Dung Nham, thành quỷ | Dung nham chặn đường và đốt. Kết giới chỉ mở cho Trúc Cơ. | Hoả tinh | Hoả Yêu, Ma Binh (có khiên), trùm Yêu Vương (nhiều pha) | Trúc Cơ | 12 |

Tổng cộng khoảng 93 ô, gấp gần 5 lần tông môn:

- Đĩa: khoảng 500 MB.
- Render đẹp cả thế giới: khoảng 5 giờ.
- Bộ nhớ đồ hoạ khi đứng ở ranh giới hai vùng lớn: khoảng 31 ô, tức khoảng 800 MB.

Cửa nối giữa các vùng (theo ảnh):

| Từ | Tới | Cửa |
|---|---|---|
| Thanh Huyền Tông | Tiên Phong Doanh | Sơn đạo. Giai đoạn đầu dùng truyền tống trận. |
| Tiên Phong Doanh | Vạn Yêu Lâm | Cầu gỗ phía đông bắc trại |
| Tiên Phong Doanh | Thần Thảo Cốc | Cầu gỗ qua sông phía đông |
| Tiên Phong Doanh | Linh Thạch Khoáng Động | Đường men sông lên núi phía bắc |
| Vạn Yêu Lâm | Huyền Tinh Sơn Mạch | Bậc đá lên núi |
| Vạn Yêu Lâm | Thần Thảo Cốc | Cầu phía nam |
| Vạn Yêu Lâm | Huyết Thú Nguyên | Lội qua sông phía đông |
| Thần Thảo Cốc | Bách Dược Sơn | Cầu gỗ phía đông |
| Bách Dược Sơn | Huyết Thú Nguyên | Đèo phía đông bắc |
| Huyết Thú Nguyên | Yêu Vương Điện | Đường qua Vực Dung Nham, có kết giới |
| Linh Thạch Khoáng Động | Huyền Tinh Sơn Mạch | Sườn núi |

Mỗi vùng có 1–3 truyền tống trận và một **bia trấn vực**. Chạm bia thì mở bản đồ của vùng đó.

## 5. Kiến trúc kỹ thuật

### 5.1 Toạ độ chung

- Cả thế giới dùng một hệ toạ độ. Tông môn ở gốc, các vùng đặt quanh. Toạ độ xa nhất cỡ ±600 m: số thực vẫn đủ chính xác, không cần dời gốc.
- Ô nền đánh số theo một lưới chung cho cả thế giới. Mỗi ô thuộc đúng một vùng.

### 5.2 Scene và tải theo vùng

- **Scene gốc `TheGioi.unity`:** nhân vật, camera, HUD, đồng hồ ngày đêm và `WorldStreamer`. Không chứa cảnh.
- **Mỗi vùng một scene `Vung_<mã>.unity`**, do menu dựng giống `TongMonSetup`: nền, va chạm, độ cao, NPC, trại quái, điểm thu thập, truyền tống trận, cảnh động.
- **`WorldStreamer`:**
  - Tải một vùng khi người chơi tới cách lõi vùng đó 50 m, hoặc khi trên màn hình chỗ đứng cách một ô nền của vùng dưới 40 đơn vị (ô chia theo tầm nhìn nên ô vùng bên cạnh có thể lọt vào khung hình khi lõi vùng đó còn xa). Dỡ khi xa quá cả 80 m và 56 đơn vị. Ngưỡng dỡ lớn hơn ngưỡng nạp để không tải rồi dỡ liên tục ở ranh giới.
  - Dịch chuyển: mờ màn hình, tải vùng đích, đặt người chơi, rồi hiện lại.
- **Thanh Huyền Tông:** giai đoạn đầu giữ nguyên scene cũ, nối bằng truyền tống trận. Giai đoạn sau mới chuyển thành một scene vùng như các vùng khác.
- **Ngân sách:**
  - Mỗi vùng tối đa khoảng 16 ô, tức khoảng 400 MB đồ hoạ (nhỏ hơn tông môn hiện tại).
  - Đo trong bản build. Nếu vẫn nặng, bước tiếp là bật Mipmap Streaming cho các lớp có mipmap (A, B, L), hoặc tải từng ô bằng Addressables (phải hỏi trước khi cài).
- **Tải trước đủ sớm:**
  - Đi bộ 50 m mất khoảng 11 giây. Ngự kiếm nhanh hơn.
  - Phải đo thời gian tải một vùng trong bản build. Nếu không kịp, tăng `asyncUploadTimeSlice` (đang là 2 ms) hoặc nới ngưỡng tải.

### 5.3 Sửa code nền cho nhiều vùng

- **`WorldGround` (mới):** `HeightAt`, `SunAt` và việc chặn đi lại hỏi đúng vùng chứa điểm đó. `TongMonView.HeightAt` chuyển sang gọi nó.
- **`WorldLook` (mới):** một chỗ duy nhất đặt biến shader toàn cục. Nền của từng vùng chỉ giữ vật liệu riêng.
- **Bảng mờ vật che `_TongMonFade`:** dùng số hiệu toàn cục (xem 5.4).
- **Bản đồ M (`SectMapDisplay`):** thành bản đồ thế giới. Vùng chưa khám phá bị che.
- **`TruyenTongTran`:** thành điểm dịch chuyển cho cả thế giới, mở khi chạm, lưu trong `WorldState`.
- **Biển tên vùng:** khi bước sang vùng mới, hiện tên vùng và cảnh giới gợi ý (dùng `GameHud.Announce` đang có).

### 5.4 Pipeline Blender cho vùng

- **Đã làm (16/12/2026):**
  - `the_gioi.py` (lệnh `data`, `preview`, `tiles <vùng>`, `cover <vùng>`, `all`) dùng lại hàm render của `tong_mon.py`, xuất đủ sáu lớp A, D, O, B, L, M.
  - `the_gioi_layout.py`: bảng vùng (mã, số vùng, tệp bố cục), lưới ô chung, khung nhìn xa nhất của camera.
  - `the_gioi_dat.py`: địa hình lấy từ `quy_hoach.py` (độ cao, màu, sông, mật độ cây), cây cỏ đá, mặt nước, đi lại, chia ô theo tầm nhìn, kết giới.
  - `kit_the_gioi.py`: lều, tháp canh, tường cọc, cổng trại, lửa trại, linh thạch trụ, bia, cột kết giới, cột và tường đổ, nền đá có bậc, cầu gỗ.
  - Bố cục từng vùng: `vung_tien_phong.py`, `vung_van_yeu.py`; từ 17/12/2026 thêm `vung_than_thao.py`, `vung_bach_duoc.py`, `vung_linh_thach.py`, `vung_huyen_tinh.py`, `vung_huyet_thu.py`, `vung_yeu_vuong.py`, cùng kit riêng `kit_vung.py`.
  - Texture ảnh chụp CC0: `tai_texture.py` tải 16 bộ texture 1K của Poly Haven vào `Tools/Blender/texture/` (không commit), `the_gioi_anh.py` trộn ảnh vào chất liệu mặt đất và vật (tỉ lệ chi tiết ảnh/trung bình nhân vào màu cũ, hai lần lấy mẫu xoay lệch để không lộ ô lặp, gồ ghề lấy từ độ sáng ảnh).
  - Độ sâu ảnh D_ của thế giới ghi trong −256..256 (tông môn −128..128), vì mỗi vùng sâu hơn tông môn.
  - Mọi vùng dựng chung một cảnh Blender, nên mép vùng tự khớp. Khi thế giới lớn tới mức một cảnh quá nặng, mới cần phần "Mép vùng" bên dưới.
- **Tách script:**
  - Tách phần chung của `tong_mon.py` ra, thêm lệnh `the_gioi.py -- <mode> <vùng>`.
  - Mỗi vùng một tệp bố cục `vung_<mã>.py`, dùng chung `sect_kit.py` và `sect_assets.py`.
  - Thêm bộ kit theo địa hình: đá mỏ và tinh thạch, núi tuyết, rừng cổ và phế tích, ruộng bậc thang và nấm, hẻm đá đỏ và xương, núi lửa và dung nham, doanh trại gỗ.
- **Số hiệu vật che theo vùng:**
  - Số hiệu = mã vùng × 4096 + số thứ tự trong vùng. 16 bit đủ cho 16 vùng.
  - Sửa một vùng không làm lệch số hiệu vùng khác. Đây là cách tránh lỗi kiểu "cầu vòm trùng số hiệu với Sảnh Chính" khi map lớn lên.
- **Mép vùng:**
  - Khi render ô của vùng A, nạp thêm vật của vùng kề trong dải khoảng 20 m quanh biên. Lý do: nhà và cây cao ở phía nam chiếu lên ô phía bắc (v = 0.5·y + 0.866·z).
  - Địa hình hai bên cửa nối dùng cùng độ cao.
- **Mỗi vùng tự xuất:**
  - json, độ cao, va chạm và `_walk.png`.
  - Danh sách điểm: trại quái, điểm thu thập, truyền tống trận, bia trấn vực, cửa nối.
  - Kiểm tra "tới được" cho mọi điểm, như đang làm với 6 trận của tông môn.
- **Shader nền:** thêm một kênh mặt nạ cho dung nham (phát sáng, chảy). Tinh thạch phát sáng ban đêm dùng sẵn lớp L.
- **Render thô trước:** render ít mẫu để đi thử bố cục, xong mới render đẹp.

### 5.5 Quái

> **Đã làm ngày 23/12/2026: Thanh Lang**, một bầy bốn con ở Vạn Yêu Lâm quanh (−134, 36). Khác thiết kế bên dưới ở ba chỗ:
>
> - Ổ của từng con khai báo trong asset `EnemyDefinition` (mục `camps`), không xuất từ Blender.
> - Tìm mục tiêu bằng `Enemy.Within(tâm, bán kính, danh sách)`, không dùng lớp va chạm `Enemy`: quái không có collider nên không chặn đường và không cản đòn.
> - Không dùng đòn tạm: đòn đánh thường và mọi chiêu thức nối thẳng vào quái (`SectCombat.Foes.cs`).
>
> **Độc Chu** (cùng ngày): ổ bốn con quanh (−192, 33) và ổ hai con quanh (−185, 8), nấp trên cây thả tơ xuống, cắn và phun nọc, gây độc theo thời gian (`HeroHealth.Poison`).
>
> **Thụ Yêu** (24/12/2026), tinh anh đầu tiên: một con ở (−156, −18) trước cây tím khổng lồ, giả làm cây, giáng hai tay, gọi rễ đâm lên theo vòng báo, đòn nhẹ không làm khựng, sống lại sau 15 phút.
>
> **Linh Thố, Độc Phong** (24/12/2026), quái của Thần Thảo Cốc: bảy con Linh Thố quanh (−49, −153) và (−30, −150), hiền, bị đuổi thì chạy rồi chui hang; bầy năm con Độc Phong quanh tổ ong (80, −156), bay, hai con chích một lúc, độc nhẹ.
>
> Quái đánh người chơi đi qua `HeroHealth.Hurt`. Sát thương dùng đúng công thức của bia tập (`SectCombat.Damage`). Còn phải thống nhất với TV2: đánh quái có bắt buộc tốn linh lực và hồi chiêu không.

- **`EnemyDefinition`** (ScriptableObject, giống `QuestDefinition`):
  - Mã, tên, vùng, cảnh giới, khí huyết, sát thương, tốc độ.
  - Kiểu hành vi, tầm phát hiện, tầm bỏ đuổi.
  - Bảng rơi đồ, thời gian hồi sinh, bộ sprite.
- **`EnemySpawner`:**
  - Đặt theo điểm trại do Blender xuất.
  - Mỗi con có mã ổn định `<mã trại>#<số>`, để nhiệm vụ đếm được và để sau này máy chủ online đồng bộ được.
- **Trạng thái:**
  1. Đứng yên hoặc lang thang.
  2. Phát hiện người chơi.
  3. Đuổi theo.
  4. Ra đòn, có báo trước (vòng đỏ dưới đất, như sân thử).
  5. Nghỉ sau đòn.
  6. Bị kéo quá xa trại thì bỏ đuổi, quay về và hồi máu.
- **Khi thắng:**
  - Phát `GameEvents.EnemyDefeated(<mã loại>)`. Mục tiêu `Defeat` của nhiệm vụ phụ đã nghe sự kiện này.
  - Đồ rơi phát `ItemCollected`.
- **Ba hạng:**
  - Thường.
  - Tinh anh: có tên, rơi đồ quý.
  - Trùm vùng: nhiều pha, hồi sinh mỗi ngày.
- **Hình quái:**
  - Dựng và render từ Blender giống `nhan_vat_ninji.py`, đủ các động tác đứng, đi, đánh, trúng đòn, chết.
  - Đây là phần tốn công vẽ nhất. Nên dựng 2–3 con cho lát cắt dọc trước.
- **Cách đánh:** đánh ngay ngoài thế giới (đã chốt, xem mục 7). Chiêu thức do bạn trong nhóm (TV2) làm. Phía thế giới làm sẵn quái và chừa chỗ để gắn chiêu vào:
  - **Nhận đòn:** mỗi quái có một hàm chung `TakeHit(HitInfo)`. `HitInfo` gồm sát thương, người đánh, hướng đẩy lùi, thời gian choáng và nhãn hệ (tuỳ chọn).
  - **Tìm mục tiêu:** quái có vùng va chạm trên lớp `Enemy`, để chiêu thức tìm quái trong tầm bằng `Physics2D.OverlapCircle` hay `OverlapBox`.
  - **Đòn tạm:** trong lúc chờ chiêu thật, cú đâm kiếm có sẵn (`HeroActions.Attacking`) gọi `TakeHit` để thử quái. Khi chiêu thật xong, chiêu chỉ cần gọi đúng hàm này, không phải sửa quái.
  - **Quái đánh người chơi:** trừ khí huyết qua một hàm chung, để chiêu phòng thủ (né, khiên, giảm sát thương) chen vào được.
  - **Cần thống nhất với TV2:** tên hàm, các trường của `HitInfo`, ai tính công thức sát thương, tên lớp va chạm.

### 5.6 Thu thập và vật phẩm

- **Làm trước:** `ItemDefinition`, túi đồ đọc từ dữ liệu, sự kiện `ItemCollected` và mục tiêu nhiệm vụ `Collect`. Các mục này đã nằm trong PLANNING.md.
- **`GatherNode`** (mạch linh thạch, bụi linh thảo), đã làm ngày 16/12/2026 cho tông môn:
  - Giữ E 0,8–1,5 giây để nhận vật phẩm.
  - Mọc lại sau 5–10 phút theo giờ thật.
  - Chỗ đặt khai báo trong asset `GatherDefinition`, mỗi loại kèm tên scene. Khi có vùng mới, chỉ cần thêm asset với tên scene của vùng.
  - Thời điểm hái lưu trong `WorldState`.

### 5.7 Lưu game

`WorldState` thêm vào `SaveData`, như PLANNING.md đã dự kiến. Gồm:

- Vùng hiện tại và vị trí.
- Truyền tống trận đã mở.
- Bia đã mở, tức phần bản đồ đã khám phá.
- Giờ hồi của điểm thu thập và trùm.
- Rương đã mở.

Chỉ thêm trường có giá trị mặc định, nên không cần tăng `SaveGame.Version`.

### 5.8 Chuẩn bị cho online

- Không dừng thế giới khi mở bản đồ hay túi đồ (giữ quy tắc hiện tại).
- Quái và điểm thu thập có mã ổn định, trạng thái gói gọn (máu, vị trí, mục tiêu), để sau này máy chủ nắm giữ.
- Tách rõ dữ liệu của từng người chơi (bản đồ đã mở, điểm dịch chuyển) với dữ liệu của thế giới (quái, điểm thu thập).

## 6. Lộ trình

**Tiến độ (17/12/2026):**
- Giai đoạn 1 đã có hệ vật phẩm, `WorldState`, điểm hái và khung tải vùng. Khung tải vùng chạy thử bằng hai vùng xám: hai vùng khớp mép từng điểm ảnh, va chạm không có tường giả ở ranh giới. Hai vùng xám đã bỏ khi có vùng thật.
- Giai đoạn 2 đang làm: cảnh thật của Tiên Phong Doanh và Vạn Yêu Lâm (bố cục, đi lại, kết giới, ô nền), render đẹp ở 128 mẫu: đường và sân lát đá, đồ trong trại, đá cũ có rêu, dây leo, dương xỉ, nấm, cỏ mọc thành búi. Chưa có quái, NPC và nhiệm vụ ở vùng mới.
- Cảnh của sáu vùng còn lại (giai đoạn 4, phần Blender) dựng ngày 17/12/2026, cùng lượt với texture ảnh chụp CC0 (Poly Haven) cho mặt đất và vật của cả tám vùng: Thần Thảo Cốc (đồng hoa, ruộng linh mễ, vườn anh đào, tổ ong), Bách Dược Sơn (Dược Các, ruộng thuốc bậc thang, hồ sen, rừng nấm), Linh Thạch Khoáng Động (mỏ lộ thiên, đường ray, cửa hầm, tinh thạch), Huyền Tinh Sơn Mạch (dải núi tuyết, đình, cờ phướn, tinh thể tím), Huyết Thú Nguyên (đất đỏ, Sa Nguyên, hẻm, xương thú khổng lồ), Yêu Vương Điện (thành quỷ, điện, núi lửa, vực dung nham, cầu kết giới Trúc Cơ). Điểm hái của các vùng có từ ngày 22/12/2026. Quái, nhiệm vụ của các vùng này làm sau.
- Luật camera (không thấy ô nền tông môn) chặn phần lớn Huyền Tinh (chỉ đi được dải núi tuyết y 150–185), phía bắc Thần Thảo Cốc và phía đông Linh Thạch tới giai đoạn 5. Cầu Tiên Phong Doanh → Thần Thảo Cốc dời xuống y −139, đi từ cổng nam doanh trại (cổng đông vẫn đóng).
- 18/12/2026: render xong cả 100 ô ở 128 mẫu (ba buổi, nhờ `--tiep`), đã chép vào `Assets/Art/TheGioi`.
- 19/12/2026: Hồ Linh Dược nằm trên đất thấp hơn mặt nước, nhìn như nổi lơ lửng (mép tròn, dải bóng đen bên dưới). Bờ tây và nam thành hồ đắp có tường đá; đoạn đầu Suối Dược chảy ra từ hồ được kè đá bờ tây. Render lại năm ô quanh hồ và lớp O của mọi ô (một cây mọc trong nước bị dọn làm lệch số hiệu vật che của Bách Dược).
- 19/12/2026: Nhân vật đứng sau bụi cỏ cao bị che nửa người. Cây cỏ thấp (cỏ, búi cỏ, dương xỉ, nấm, bụi khô, khóm hoa, rêu) thôi vẽ vào lớp D_ và O_, nhân vật luôn vẽ đè lên cỏ; render lại D_, O_ của mọi ô. Chỗ còn bị đá, bờ dốc, bậc đá che thì nhân vật hiện bóng xuyên mờ (`HinhXuyen.cs`), không chặn đường; `data` chỉ tô tím những chỗ đó trong `_walk.png` để soát.
- 19/12/2026: Soát cả 8 vùng bằng máy (`the_gioi_soat.py`). Lưới va chạm: lấp các cột chặn vô hình trên sườn dốc, bỏ khe hẹp hơn chân nhân vật, mở lại đường bị luật "bị đất che" chặn. Bậc đá trên đường, đài truyền tống trận, luống thuốc, rào thành `GHOST` (không che nhân vật); render lại lớp O của mọi ô.
- 19/12/2026: Suối thác Bách Dược nhìn như dải nhựa trắng trải thẳng xuống dốc, cỏ mọc xuyên qua, cắt ngang đường không có cầu. Dựng lại thành suối đá (`quy_hoach.brook_course`): mạch nước tròn trên đỉnh đồi, 13 vũng nước nối bằng 12 thác ngắn, bờ đá ẩm, đá giữa dòng, bọt dưới chân thác, cầu gỗ chỗ cắt đường. Bỏ 11 luống thuốc nằm dưới đáy Hồ Linh Dược. Render lại đủ sáu lớp bốn ô quanh suối, lớp O của 15 ô có vật che Bách Dược.
- 20/12/2026: Cầu ván ra Hồ Linh Dược đi được. Bậc đá đường hồ lên Dược Các (cạnh nhà dược nông) đổ về bắc, nhô lên che nhân vật: đường vòng qua đất bằng, mặt đường san mịn (`quy_hoach.GRADES`), bỏ hai bậc. Cầu gỗ Thần Thảo → Bách Dược chìm nửa mặt dưới Suối Dược: đầu đông dời lên bờ khô, mặt cầu cao 1,27 m. Cầu đá cổng đông và cầu gỗ này đi được tới mép dải sát tông môn, ở đó có cổng chuyển cảnh (`CongChuyenCanh.cs`, `quy_hoach.PORTALS`): cầu đá sang Thanh Huyền Tông (dải đất ngoài tường đông, tường không có cổng), cầu gỗ sang đường Thần Thảo Cốc ngoài dải. Tông môn nối thế giới qua cổng này, trước giai đoạn 5.
- 20/12/2026 (chiều): Nối tông môn và thế giới theo phương án A, Hộ Sơn Đại Trận. Tông môn có thêm cổng tây, cổng đông (tường ngoài, y −45, đúng chỗ đường của thế giới đã chừa) và cổng hậu sơn (chân núi sau Sân Triệu Tập, có bậc đá lên rừng). Dải đất quanh tông môn là kết giới; mỗi đường đi vào kết giới có một trận môn (`quy_hoach.PORTALS`, quầng sáng và màn sáng dựng lúc chạy): Tây ↔ cổng tây, Nam ↔ Cổng Tạp Dịch, Đông ↔ cổng đông, Bắc (dải tuyết Huyền Tinh) ↔ cổng hậu sơn; cầu gỗ Bách Dược vào cổng đông, đường Thần Thảo vào cổng nam. Bỏ cú nhảy trong cùng thế giới giữa cầu gỗ và đường Thần Thảo. Chỉ chuyển khi đang bước về phía kết giới, đi dọc mép thì không. Giai đoạn 5 (online) vẫn gộp tông môn thành một vùng của thế giới (phương án C). Tới sát cổng tông môn thì báo cổng dẫn đi đâu; bản đồ M của tông môn có vòng vàng ở bốn cổng. Bản đồ nắng của tông môn và thế giới bỏ bóng ngọn cỏ (nhân vật không còn tối đi khi đi trên bãi cỏ).
- 20/12/2026 (tối): Bản đồ M của thế giới (`WorldMap.cs`, ảnh `TheGioi_Map.jpg` từ `the_gioi.py -- map`): cả thế giới với tông môn ở giữa, sương mờ phủ chỗ chưa đi (đi tới đâu tan tới đó, lưu `PlayerState.worldSeen`), tên vùng, địa danh; bản đồ góc là khung 110 m quanh nhân vật, ghi tên vùng. Truyền tống trận của thế giới: đứng lên một lần thì kích hoạt (`PlayerState.worldArrays`), rồi dịch chuyển tới từ bản đồ M. Qua trận môn, cổng và dịch chuyển: màn đen ngay, hiện ngay, nhân vật đứng sẵn ở chỗ tới. Chỗ tới của bốn trận môn chính dời ra 7–21 m theo đường về phía vùng (trước đó đặt sát màn sáng, ra cổng đông nhìn như vẫn đứng ở cửa tông môn). Vào vùng núi cao (Huyền Tinh) nhân vật không còn trượt từ độ cao 0 lên (bị nền che suốt đoạn đó): đặt ngay khi nền vùng nạp xong. Bấm Play ở scene thế giới thì bắt đầu ở tông môn, cạnh Cổng Tạp Dịch. Huyền Tinh: đất quanh truyền tống trận san phẳng (đài từng lún nửa vào sườn tuyết), sân lát, lối đá từ trận môn Bắc, tinh thể băng ở bãi Băng Linh, Băng Tinh Các trên bệ đá phía tây, trạm nghỉ của tu sĩ phía đông, thêm thông, đá, cờ phướn.
- 22/12/2026: Ảnh nền tươi sáng hơn mà vẫn chân thật: hậu kỳ `Tools/Blender/phong_cach.py` trên ô đã render, không render lại (nâng vùng tối, cỏ lá từ xanh ô liu sang xanh lá tươi, nước trong hơn, chỗ sáng hơi ấm, rõ nét thêm chút); ảnh bản đồ M đổi màu theo. Đã thử kiểu "anime trộn pixel 3D" (làm mờ thành nét cọ, gom khối, viền) nhưng người dùng thấy mất chân thật nên bỏ. Còn để sau: hiệu ứng lúc chạy (bóng mây trôi, màu theo giờ).
- 23/12/2026: Quái đầu tiên của giai đoạn 2, bầy Thanh Lang ở Vạn Yêu Lâm: hình 3D có động tác, vây và lao cắn có vòng đỏ báo trước, rơi đồ, sống lại, tính cho nhiệm vụ (mục 5.5). Chiêu thức đã trúng quái (việc gắn chiêu của giai đoạn 3, làm trước). Giai đoạn 2 còn thiếu loại quái thường thứ hai (Độc Chu), tinh anh (Thụ Yêu), NPC và nhiệm vụ ở Tiên Phong Doanh.
- 23/12/2026 (tối): Thanh Lang, 48 biểu tượng vật phẩm và hình sáu loại điểm hái ngoài thế giới đổi sang tranh pixel (`Tools/Blender/pixel.py`), theo bản tông môn pixel mà nhóm đang cân nhắc. Cảnh tám vùng vẫn là ảnh chân thật nên quái và điểm hái còn lệch kiểu với nền. Hình linh thảo, linh thạch (`Assets/Art/Sect3D`, dùng cả trong tông môn) cũng đã đổi.
- 23/12/2026 (khuya): Độc Chu, loại quái thường thứ hai của Vạn Yêu Lâm, hình pixel ngay từ đầu (mục 5.5). Giai đoạn 2 còn thiếu tinh anh (Thụ Yêu), NPC và nhiệm vụ ở Tiên Phong Doanh.
- 24/12/2026: Thụ Yêu, tinh anh của Vạn Yêu Lâm, hình pixel (mục 5.5). Quái của giai đoạn 2 đã đủ; còn thiếu NPC và nhiệm vụ ở Tiên Phong Doanh.
- 24/12/2026 (chiều): Cảnh tám vùng vẽ lại thành tranh pixel cho khớp tông môn pixel của Hoài Nam trên `main`: 100 ô, 24 điểm mỗi mét (`Tools/WorldNature.mjs`, `the_gioi_lop.py`, `pixel_canh.py`), shader riêng `TheGioiPixel.shader` (nước, thác, lửa, lá động theo từng điểm vẽ). Bố cục, va chạm, độ cao, số hiệu vật che giữ nguyên. Ảnh chân thật cất ở `Logs/LuuTru_TheGioiChanThat_20261224`. Tông môn trên nhánh này vẫn là bản chân thật tới khi gộp `main`.
- 24/12/2026 (tối): Bản đồ M của thế giới cũng thành tranh pixel (`ban_do_pixel.py`, ảnh `TheGioi_Map.png` 1120 x 945), cùng kiểu với bản đồ tông môn của Hoài Nam, phần tông môn lấy thẳng từ `SectPlan.png`. Bản đồ lớn to hơn trước (chiếm gần hết chiều cao màn hình) để ở 1080p một điểm vẽ bằng một điểm màn hình; mép sương mờ vẽ theo điểm, có vân mây. Chỗ đã đi qua trong bản lưu cũ giữ nguyên.
- 24/12/2026 (khuya): Mỗi nơi đến có một con đường riêng ngoài tường tông môn (trước đó hai trận môn cùng vào Cổng Tạp Dịch, hai trận môn cùng vào cổng đông nên không biết ra đâu). Cổng Tạp Dịch: đi thẳng ra Đồng Linh Thảo, nhánh rẽ phải ra bờ đông Thần Thảo Cốc. Cổng đông tách ba ngả: bắc ra cầu đá kết giới Trúc Cơ (trận môn mới `tran_mon_dong_bac` ở bến sông, có lối cát tới truyền tống trận và chân cầu), giữa ra Sa Nguyên Huyết Thú, nam ra cầu gỗ Bách Dược. Cổng và trận môn ghép một đối một, chỉ chuyển ở đầu đường (mép bản đồ chỗ khác không chuyển nữa). Biển ghi nơi đến ở đầu mỗi đường (`BienChiDuong.cs`), màn sáng ở cả phía tông môn.
- 24/12/2026 (khuya): Ra khỏi tông môn thì đứng cách trận môn chừng 3 m (trước là 7–21 m), đi nhầm quay lại ngay. Sửa cầu đá suối Tạp Dịch, cầu vòm đông bắc, hai guồng nước và bậc cửa trong tông môn bị cỏ, nước vẽ đè: số hiệu vật che lệch 2 so với bảng ghi cứng trong shader pixel từ khi thêm cổng tây, cổng đông. Hai cổng này nay dùng số của ô tường, lớp `O_` và `TongMon_Cover.bytes` xuất lại.
- 24/12/2026 (khuya): Quái của Thần Thảo Cốc, hình pixel: Linh Thố (loài hiền đầu tiên, bỏ chạy và chui hang) và bầy Độc Phong (loài bay đầu tiên), mục 5.5. Đây là việc của giai đoạn 4, làm trước vì cốt truyện đang chờ nhóm chốt. NPC, nhiệm vụ ở các vùng vẫn để sau.
- **Còn thiếu:** số đo bộ nhớ và thời gian nạp trong bản build (bảng F3 trong game).

| Giai đoạn | Việc | Xong khi | Vai trò chính |
|---|---|---|---|
| 0. Chốt thiết kế | Sơ đồ thế giới có toạ độ (ô nào thuộc vùng nào, cửa nối ở đâu). Danh sách quái và tài nguyên từng vùng. Các quyết định ở mục 7. | Nhóm duyệt sơ đồ và bảng vùng | TV3 |
| 1. Nền móng | Hệ vật phẩm (`ItemDefinition`, `ItemCollected`, `Collect`, phần thưởng vật phẩm thật). `WorldState`. Khung tải vùng: `TheGioi.unity`, `WorldStreamer`, `WorldGround`, `WorldLook`. Thử bằng hai vùng xám render thô, mỗi vùng vài ô. | Đi qua lại hai vùng thô không có màn hình chờ, độ cao liền mạch, vật che mờ đúng. Đã đo bộ nhớ và thời gian tải trong bản build. | TV1 |
| 2. Lát cắt dọc | Tiên Phong Doanh và Vạn Yêu Lâm. Truyền tống trận nối tông môn. 2 loại quái thường và 1 tinh anh, nhận đòn qua `TakeHit`, tạm đánh bằng cú đâm kiếm. Điểm hái linh thảo. 2–3 nhiệm vụ phụ ở vùng mới. Biển tên vùng. Bản đồ thế giới bản đầu. | Chơi trọn một vòng: nhận việc ở trại, vào rừng đánh quái và hái thảo, về trại trả việc | Cả nhóm |
| 3. Gắn chiêu thức | TV2 gắn chiêu thức vào chỗ `TakeHit` đã chừa sẵn. Bảng rơi đồ, tinh anh, trùm đầu tiên. | Đánh được trùm Vạn Yêu Lâm bằng chiêu thức thật | TV2 (người làm chiêu thức) |
| 4. Mở rộng | Lần lượt: Thần Thảo Cốc, Bách Dược Sơn, Linh Thạch Khoáng Động (kèm Hầm Mỏ Cổ), Huyền Tinh Sơn Mạch, Huyết Thú Nguyên, Yêu Vương Điện. Mỗi vùng gồm bố cục, kit, quái, tài nguyên, nhiệm vụ và render. | Mỗi vùng chơi được trước khi sang vùng kế | Cả nhóm |
| 5. Nối liền và đánh bóng | Sơn đạo nối thẳng tông môn với Tiên Phong Doanh (mở vòng tường tông môn, render lại các ô mép). Bản đồ khám phá. Sau đó chuyển sang Netcode. | Đi bộ từ tông môn ra Yêu Vương Điện không có màn hình chờ | Cả nhóm |

## 7. Cần chốt

1. **Cách đánh quái: đã chốt ngày 16/12/2026.**
   - Đánh ngay ngoài thế giới.
   - TV2 đang làm chiêu thức. Phía thế giới làm sẵn quái và chỗ gắn chiêu (mục 5.5), tới lúc đó TV2 chỉ việc gắn chiêu vào.
   - Còn phải thống nhất với TV2: tên hàm nhận đòn, các trường của `HitInfo`, công thức sát thương.
2. **Tông môn nối với thế giới:** khuyên dùng truyền tống trận trước, sơn đạo sau (giai đoạn 5). Mở vòng tường tông môn ngay thì phải render lại các ô mép.
3. **Cỡ thế giới:** khoảng 93 ô như bảng ở mục 4, hay nhỏ hơn.
4. **Lưu ảnh nền:**
   - Khi thư mục ô nền vượt khoảng 500 MB, cân nhắc Git LFS.
   - LFS đổi cách cả nhóm clone, và GitHub có hạn mức LFS. Cần cả nhóm đồng ý.
5. **Phân việc:**
   - TV1 Core: vật phẩm, lưu game, tải vùng.
   - TV2 Combat: chiêu thức, công thức sát thương. Phần quái (hành vi, nhận đòn, rơi đồ) làm sẵn ở giai đoạn 2 để TV2 gắn chiêu vào.
   - TV3 World & Story: Blender vùng, nhiệm vụ.

## 8. Rủi ro

- **Giật khi tải vùng:** đo sớm ở giai đoạn 1 bằng vùng thô, trước khi render đẹp.
- **Render lâu:** cả thế giới khoảng 5 giờ. Mỗi lần đổi bố cục chỉ render ô bị đổi. Dùng mode `list` để so trước khi render.
- **Repo phình to:** xem mục 7.4.
- **Hình quái tốn công:** mỗi loại quái cần mô hình và nhiều động tác. Làm ít loại cho thật tốt trước, đổi màu hoặc phụ kiện để ra biến thể.

## Nguồn

- GDC 2021, "Genshin Impact: Crafting an Anime Style Open World": https://gdcvault.com/play/1027538/-Genshin-Impact-Crafting-an
- GDC 2024, "Genshin Impact: Creating Time-Limited Open Worlds for Summer Events": https://gdcvault.com/play/1034374/-Genshin-Impact-Creating-Time
- GameSpot, Genshin quy hoạch các vùng từ đầu: https://www.gamespot.com/articles/genshin-impacts-remaining-continents-will-be-added-over-next-four-years/1100-6494337/
- Tải scene cộng thêm (Unity): https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/application/loadleveladditiveasync
- Moo Lander, thế giới 2D liền mạch bằng tải scene bất đồng bộ: https://80.lv/articles/smooth-scene-streaming-with-unity3d
- Giật khung khi `LoadSceneAsync`: https://discussions.unity.com/t/massive-performance-his-when-using-loadsceneasync/671789
- Async Upload Pipeline và ảnh trong `Resources`: https://docs.unity.com/en-us/engine/6000.5/manual/materials-and-shaders/textures/texture-loading/loading-textureand-mesh-data-introduction/data
- Dỡ ảnh không giải phóng bộ nhớ ngay: https://issuetracker.unity3d.com/issues/memory-is-not-deallocated-immediately-after-texture2d-object-was-deleted
- Addressables, tải scene: https://docs.unity3d.com/Packages/com.unity.addressables@2.2/manual/LoadingScenes.html
