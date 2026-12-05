# Phàm Nhân Vấn Đạo

Game nhập vai tu tiên 2D góc nhìn từ trên xuống, chơi đơn offline trên Windows. Đây là project chuẩn bị cho prototype.

## Mở project

1. Trong Unity Hub, chọn **Add → Add project from disk** rồi chọn thư mục `PhamNhanVanDao` chứa `Assets`, `Packages` và `ProjectSettings`.
2. Mở bằng phiên bản ghi trong `ProjectSettings/ProjectVersion.txt`. Bản dựng thử dùng Unity **6000.5.4f1** có sẵn trên máy. Nhóm cần thống nhất bản LTS và kiểm tra việc chuyển phiên bản trên một bản sao trước khi dùng chung.
3. Chờ Unity nhập package. Mở `Assets/Scenes/Prototype.unity`, bấm **Play** rồi nhấp vào tab **Game**. Dùng **WASD** hoặc phím mũi tên để đi quanh sân và thử va chạm với nhà, bồn tre và viền sân.

Nhân vật mẫu dùng bộ sprite 16×16 **Ninji** của **Yura Zyuzyukin (One To Zero)**, phát hành theo [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). [Nguồn OpenGameArt](https://opengameart.org/content/16x16-sprite-ninji)

## Bản đồ Thanh Huyền Tông

Mở `Assets/Scenes/ThanhHuyenTong.unity` và bấm **Play**. Bản đồ ngoài trời rộng **126 × 96 ô**. Bạn xuất hiện ở cổng phía nam. Đi thẳng lên chính điện, rẽ trái sang sân luyện võ hoặc rẽ phải sang tàng kinh các. Camera theo nhân vật khi di chuyển.

Minimap ở góc trên bên phải đánh dấu vị trí của bạn. Bấm **M** để xem toàn bộ tông môn và bấm **M** lần nữa để tiếp tục di chuyển.

Từ sân chính điện, đi theo lối đá bên phải để đến Tháp Cửu Tầng. Chính điện, tàng kinh các, võ đường, nhà phụ và tháp dùng các sprite kiến trúc tạo riêng cho Thanh Huyền Tông.

Vườn linh dược nằm phía tây. Ba cầu gỗ bắc qua suối phía đông dẫn đến phố trà và hồ linh tuyền. Phía bắc có vườn hoa và đài phun nước.

Bản đồ lớn (phím **M**) đánh dấu sáu khu. Cổng Tông Môn ở phía nam, Ngoại Môn ở sân võ phía tây, Nội Môn quanh chính điện, Khu Nhà Ở ở tây bắc, Vạn Khí Các ở đông bắc và Phòng Luyện Đan ở bên trái chính điện. Mỗi khu có biển tên ở lối vào. Có thể đi từ sân đá vào Phòng Luyện Đan để xem lò đan và các kệ dược liệu. Tiêu đề minimap đổi theo khu đang đứng.

Bố cục Thanh Huyền Tông được ghép trong Unity từ bộ gạch **Ninja Adventure** của **Pixel-boy / Sparklin Labs**, theo giấy phép [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). [Nguồn bộ gạch](https://github.com/sparklinlabs/superpowers-asset-packs/tree/master/ninja-adventure/background-elements)

## Phạm vi

- **Giai đoạn A** — Project dùng chung, scene thử, mẫu dữ liệu và tiêu chí bàn giao trong [kế hoạch khởi động](PLANNING.md).
- **Giai đoạn B** — WASD, camera, va chạm, phím E để tương tác NPC và cổng sang tông môn. Hành trình thử bắt đầu ở Thanh Vân Thôn.
- **Lát cắt đầu tiên** — Một nhiệm vụ tạp dịch, nhận thưởng, tu luyện, đột phá, một trận chiến và lưu/tải. Demo đầy đủ sẽ mở rộng đến lần lịch luyện đầu tiên theo GDD.

## Làm việc với Git

Giữ `main` cho bản ổn định, tích hợp vào `develop`, tách `feature/<ma-viec>-<ten>` khi làm từng việc. Commit cả `.meta` cùng asset. Cả nhóm thống nhất người chỉnh sửa từng scene hoặc prefab để tránh xung đột. Khi review, mở thử project và kiểm tra Console trước khi hợp nhất.
