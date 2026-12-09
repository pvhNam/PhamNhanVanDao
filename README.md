# Phàm Nhân Vấn Đạo

Game nhập vai tu tiên 2D góc nhìn từ trên xuống, chơi đơn offline trên Windows. Đây là project chuẩn bị cho prototype.

## Mở project

1. Trong Unity Hub, chọn **Add → Add project from disk** rồi chọn thư mục `PhamNhanVanDao` chứa `Assets`, `Packages` và `ProjectSettings`.
2. Mở bằng phiên bản ghi trong `ProjectSettings/ProjectVersion.txt`. Bản dựng thử dùng Unity **6000.5.4f1** có sẵn trên máy. Nhóm cần thống nhất bản LTS và kiểm tra việc chuyển phiên bản trên một bản sao trước khi dùng chung.
3. Chờ Unity nhập package. Mở `Assets/Scenes/Prototype.unity`, bấm **Play** rồi nhấp vào tab **Game**. Dùng **WASD** hoặc phím mũi tên để đi quanh sân và thử va chạm với nhà, bồn tre và viền sân.

Nhân vật mẫu dùng bộ sprite 16×16 **Ninji** của **Yura Zyuzyukin (One To Zero)**, phát hành theo [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). [Nguồn OpenGameArt](https://opengameart.org/content/16x16-sprite-ninji)

## Bản đồ Thanh Huyền Tông

Mở `Assets/Scenes/ThanhHuyenTong.unity` và bấm **Play**. Tông môn dựng theo tầng núi: dưới cùng là cổng và khu Tạp Dịch lao động (nhà tranh, ruộng, cối nước, chuồng trại), rồi tới vòng tường Ngoại Môn (hai khu ở, sân luyện võ, khu học tập với tháp nước giữa hồ), tầng Nội Môn (khu ở, sân luyện võ, Đình Khí Cụ có guồng nước, Tàng Thư Các, khu Trưởng Lão) và trên cùng là Sân Triệu Tập, Nhà Luyện Đan, Sảnh Chính Thánh Điện. Hai đồi bên là Khu Chân Truyền (tây) và Tháp Truyền Thừa (đông), nối với Sân Triệu Tập bằng cầu bậc. Thác, suối, cầu vòm và núi rừng bao quanh.

Dùng **WASD** hoặc phím mũi tên để đi, giữ **Shift** để chạy khinh công. Lăn chuột hoặc bấm **+ / −** để kéo camera gần hay xa. Minimap ở góc trên bên phải hiện tên khu và vị trí của bạn. Bấm **M** để mở bản đồ lớn, rồi bấm vào một truyền tống trận hoặc phím số 1–6 để dịch chuyển. Bấm **N** để chuyển nhanh giữa ngày và đêm.

### Cách map được làm

Cả tông môn là một cảnh Blender dựng bằng script: `Tools/Blender/tong_mon.py` (ráp cảnh và xuất cho Unity), `tong_mon_layout.py` (bố cục: độ cao các tầng, tường, bậc, suối, hồ, nhà, cây, truyền tống trận) và `tong_mon_parts.py` (địa hình, vách đá, cỏ, nước, cầu, nhà tranh, tháp). Nhà cửa và đồ vật lấy từ bộ `sect_assets.py`. Camera Blender trực giao, nhìn về bắc, chúc 30°.

Cảnh được render thành 20 ô nền trong `Assets/Art/TongMon/Tiles`. Mỗi ô có bốn ảnh: màu (`A_`), độ sâu 16 bit (`D_`), cảnh khi bỏ nhà và cây nhưng giữ bóng (`B_`) và ánh đèn ban đêm (`L_`). Shader `TongMonBackdrop.shader` ghi độ sâu thật của từng điểm ảnh, nên nhà, tường và cây đứng trước nhân vật sẽ che nhân vật đúng chỗ. Quanh nhân vật, vật che mờ đi để thấy người phía sau. Ban đêm, nền tối theo ánh sáng chung và hiện lớp đèn. Mỗi ngọn đèn có thêm đèn 2D để soi nhân vật, và đèn có bloom.

Nhân vật đi trên mặt bằng thật (mét, x hướng đông, y hướng bắc). `TongMonView.cs` đặt hình nhân vật lên màn hình ở độ cao mặt đất dưới chân, lấy từ `TongMon_Height.bytes`, nên lên bậc thang hay qua cầu thì nhân vật cao lên theo. Nhân vật cũng tối đi khi đứng trong bóng nhà, bóng cây (`TongMon_Shade.bytes`). Va chạm là các viền đi được do Blender tính sẵn, nằm dưới **Thanh Huyền Tông • va chạm** trong Hierarchy. Bản đồ phím M là ảnh nhìn thẳng từ trên xuống (`TongMon_Map.jpg`).

### Dựng lại sau khi sửa cảnh

1. Sửa bố cục trong `tong_mon_layout.py` hoặc chi tiết trong `tong_mon_parts.py`. Xem nhanh bằng lệnh:

   `blender -b --factory-startup -P Tools/Blender/tong_mon.py -- preview preview.png 6 16`

2. Xuất dữ liệu (độ cao, va chạm, bản đồ, truyền tống trận, đèn) và ảnh nền. Lệnh `tiles` chạy khoảng một giờ trên RTX 3050:

   `blender -b --factory-startup -P Tools/Blender/tong_mon.py -- data <thư mục>`

   `blender -b --factory-startup -P Tools/Blender/tong_mon.py -- tiles <thư mục> 32`

   Lệnh `data` báo đường đi từ chỗ xuất hiện tới từng truyền tống trận. Nó cũng ghi `_walk.png` (đỏ là chỗ bị chặn) để kiểm tra.
3. Chép `TongMon.json`, `TongMon_Height.bytes`, `TongMon_Shade.bytes` và `TongMon_Map.jpg` vào `Assets/Art/TongMon/`, rồi chép các ảnh `A_`, `B_`, `D_`, `L_` vào `Assets/Art/TongMon/Tiles/`. Không chép `_walk.png`.
4. Trong Unity, chọn **Tools → Phàm Nhân Vấn Đạo → Dựng Thanh Huyền Tông 3D**.

Kiến trúc thành trì cũ (mô hình FBX, `FortressProjection`, `SectFortressSetup`, `fortress.py`) được chuyển sang `Logs/LuuTru_ThanhTriCu_20261209`.

Thư mục `Tools/Blender/References` còn giữ ảnh **Leafy Grass** của Charlotte Baglioni (CC0, [Poly Haven](https://polyhaven.com/a/leafy_grass)) và hai model **Chinese Teahouse**, **Stilt House** của Vinish.dev ([nguồn](https://vinish.dev/free-3d-models/chinese-buildings), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)). Map hiện tại không dùng các tệp này.

## Phạm vi

- **Giai đoạn A** — Project dùng chung, scene thử, mẫu dữ liệu và tiêu chí bàn giao trong [kế hoạch khởi động](PLANNING.md).
- **Giai đoạn B** — WASD, camera, va chạm, phím E để tương tác NPC và cổng sang tông môn. Hành trình thử bắt đầu ở Thanh Vân Thôn.
- **Lát cắt đầu tiên** — Một nhiệm vụ tạp dịch, nhận thưởng, tu luyện, đột phá, một trận chiến và lưu/tải. Demo đầy đủ sẽ mở rộng đến lần lịch luyện đầu tiên theo GDD.

## Làm việc với Git

Giữ `main` cho bản ổn định, tích hợp vào `develop`, tách `feature/<ma-viec>-<ten>` khi làm từng việc. Commit cả `.meta` cùng asset. Cả nhóm thống nhất người chỉnh sửa từng scene hoặc prefab để tránh xung đột. Khi review, mở thử project và kiểm tra Console trước khi hợp nhất.
