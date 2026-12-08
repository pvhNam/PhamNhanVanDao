# Phàm Nhân Vấn Đạo

Game nhập vai tu tiên 2D góc nhìn từ trên xuống, chơi đơn offline trên Windows. Đây là project chuẩn bị cho prototype.

## Mở project

1. Trong Unity Hub, chọn **Add → Add project from disk** rồi chọn thư mục `PhamNhanVanDao` chứa `Assets`, `Packages` và `ProjectSettings`.
2. Mở bằng phiên bản ghi trong `ProjectSettings/ProjectVersion.txt`. Bản dựng thử dùng Unity **6000.5.4f1** có sẵn trên máy. Nhóm cần thống nhất bản LTS và kiểm tra việc chuyển phiên bản trên một bản sao trước khi dùng chung.
3. Chờ Unity nhập package. Mở `Assets/Scenes/Prototype.unity`, bấm **Play** rồi nhấp vào tab **Game**. Dùng **WASD** hoặc phím mũi tên để đi quanh sân và thử va chạm với nhà, bồn tre và viền sân.

Nhân vật mẫu dùng bộ sprite 16×16 **Ninji** của **Yura Zyuzyukin (One To Zero)**, phát hành theo [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). [Nguồn OpenGameArt](https://opengameart.org/content/16x16-sprite-ninji)

## Bản đồ Thanh Huyền Tông

Mở `Assets/Scenes/ThanhHuyenTong.unity` và bấm **Play**. Camera nhìn từ phía đông nam, nghiêng khoảng 31° để thấy mái, mặt tiền và bậc thang. Nhân vật xuất hiện ở phía nam thành trì. Dùng **WASD** hoặc phím mũi tên để đi qua ba vòng Tạp Dịch, Ngoại Môn và Nội Môn. Đường chính dẫn tới Sân Triệu Tập và bậc thang lên hiên Sảnh Chính.

Minimap ở góc trên bên phải hiển thị tên khu và vị trí của bạn. Bấm **M** để mở và đóng bản đồ lớn. Bấm **N** để chuyển nhanh giữa ngày và đêm.

Vòng Ngoại Môn có khu nhà ở, khu học tập, sân luyện võ, nhà Luyện Đan, Vạn Khí Các và nhà Trưởng Lão Ngoại Môn. Vòng Nội Môn có Sân Triệu Tập, khu ở Nội Môn, khu Trưởng Lão, sân nhà Chân Truyền và Tháp Cửu Tầng cạnh hồ.

Cư xá Ngoại Môn nằm ở cánh tây bắc với nhà tập thể, nhà sinh hoạt và hành lang mái lam. Viện Nội Môn nằm ở cánh đông nam với cổng riêng, nhà mái kép, hành lang mái ngọc và vườn sen. Tường Nội Môn và Sân Triệu Tập nằm giữa hai cụm.

Khi bấm **Play**, scene nạp các mesh từ `Assets/Resources/Fortress/ThanhTriBaVong.fbx` và bóng ngày xuất từ các mesh Blender. Texture `AncientStone.png` dùng cho đường lát đá, tường gạch, viền hồi văn và hoa sen trên Sân Triệu Tập. Minimap và bản đồ lớn lấy ảnh tổng quan từ mô hình Blender. Va chạm 2D của tường, cổng và bậc thang nằm dưới đối tượng **Thành trì • va chạm và bậc thang** trong Hierarchy.

Mở `Tools/Blender/ThanhTriBaVong.blend` để chỉnh các khối 3D. Thành trì dùng lại Chính Điện, cổng, nhà đệ tử, thư các, võ đường, Vạn Khí Các, lò đan, thạch sư và cây tùng trong bộ Blender của Khánh. Mô hình tháp của Khánh được dựng lại với sáu mặt và chín tầng. Sân Triệu Tập, bậc thang rộng và bố cục ba vòng được dựng riêng cho map này.

Chi tiết của mặt cỏ dùng ảnh quét **Leafy Grass** của Charlotte Baglioni, giấy phép CC0. [Nguồn Leafy Grass trên Poly Haven](https://polyhaven.com/a/leafy_grass)

**Chinese Teahouse** và **Stilt House** của Vinish.dev được dùng ở Ngoại Môn và Nội Môn theo giấy phép CC BY 4.0. Hai model đã được chỉnh tỷ lệ và đặt vào sân. Tệp GLB gốc nằm trong `Tools/Blender/References`, còn Unity dùng các mesh trong FBX và bộ texture màu đã gộp. [Nguồn model của Vinish.dev](https://vinish.dev/free-3d-models/chinese-buildings) · [Giấy phép CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)

Script `Tools/Blender/fortress.py` tái tạo bố cục từ va chạm Unity, ráp bộ mô hình trong `sect_assets.py` và `cuu_tang_thap.py`, rồi xuất FBX, ảnh tổng quan và mặt nạ bóng. Khi xuất thủ công, giữ các điểm mốc **Axis Origin**, **Axis East**, **Axis North**, **Axis Up** và lớp màu **SectColor** để Unity căn mô hình và đọc màu.

## Phạm vi

- **Giai đoạn A** — Project dùng chung, scene thử, mẫu dữ liệu và tiêu chí bàn giao trong [kế hoạch khởi động](PLANNING.md).
- **Giai đoạn B** — WASD, camera, va chạm, phím E để tương tác NPC và cổng sang tông môn. Hành trình thử bắt đầu ở Thanh Vân Thôn.
- **Lát cắt đầu tiên** — Một nhiệm vụ tạp dịch, nhận thưởng, tu luyện, đột phá, một trận chiến và lưu/tải. Demo đầy đủ sẽ mở rộng đến lần lịch luyện đầu tiên theo GDD.

## Làm việc với Git

Giữ `main` cho bản ổn định, tích hợp vào `develop`, tách `feature/<ma-viec>-<ten>` khi làm từng việc. Commit cả `.meta` cùng asset. Cả nhóm thống nhất người chỉnh sửa từng scene hoặc prefab để tránh xung đột. Khi review, mở thử project và kiểm tra Console trước khi hợp nhất.
