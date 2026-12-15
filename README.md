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

Trong tông môn có 15 NPC. Mỗi khu có một người trông coi: Chấp Sự Tạp Dịch cạnh truyền tống trận ở cổng, Lão Bán Trà, Đệ Tử Gác Cổng Ngoại Môn, Quản Sự Phòng Xá, Sư Huynh ở Sân Luyện Võ Ngoại Môn, Giáo Tập Khu Học Tập, Giáo Đầu Nội Môn, Chấp Sự Đình Khí Cụ, Thủ Các Tàng Thư, Đồng Tử Khu Trưởng Lão, Đệ Tử Chấp Pháp ở Sân Triệu Tập, Đan Sư Luyện Đan, Trưởng Lão Truyền Công trước Sảnh Chính Thánh Điện, Chân Truyền Đệ Tử và Trưởng Lão Thủ Tháp trên hai đồi. Lại gần thì NPC quay mặt về phía bạn và hiện lời nhắc **[E] Trò chuyện**. Bấm **E** để nói chuyện, **E / Space / Enter** hoặc chuột trái để sang câu sau, **Esc** để thôi.

### Cách map được làm

Cả tông môn là một cảnh Blender dựng bằng script: `Tools/Blender/tong_mon.py` (ráp cảnh và xuất cho Unity), `tong_mon_layout.py` (bố cục: độ cao các tầng, tường, bậc, suối, hồ, nhà, cây, truyền tống trận) và `tong_mon_parts.py` (địa hình, vách đá, cỏ, nước, cầu, nhà tranh, tháp). Nhà cửa và đồ vật lấy từ bộ `sect_assets.py`. Camera Blender trực giao, nhìn về bắc, chúc 30°.

Cảnh được render thành 20 ô nền trong `Assets/Art/TongMon/Tiles`. Mỗi ô có sáu ảnh: màu (`A_`), độ sâu 16 bit (`D_`), số hiệu vật che 16 bit (`O_`), cảnh khi bỏ hẳn nhà, cây, tường (`B_`), ánh đèn ban đêm (`L_`) và mặt nạ chuyển động (`M_`, nửa độ phân giải: đỏ là mặt nước, xanh lá là thác và bọt chân thác, xanh dương là lá cây, cỏ, lúa). Shader `TongMonBackdrop.shader` ghi độ sâu thật của từng điểm ảnh, nên nhà, tường và cây đứng trước nhân vật sẽ che nhân vật đúng chỗ. Khi một vật nằm trước và đè lên hình nhân vật, cả vật đó mờ đi (đứng cạnh thì không). Mỗi ngôi nhà, cây, đèn là một vật; tường, rào và lan can dài thì chia thành từng đoạn 8 m. `TongMonBackdrop.cs` tìm vật che bằng bản đồ che `TongMon_Cover.bytes`. Ban đêm, nền tối theo ánh sáng chung và hiện lớp đèn. Mỗi ngọn đèn có thêm đèn 2D để soi nhân vật, và đèn có bloom.

Cảnh tĩnh được làm cho sống động theo lớp `M_`: lá cây, cỏ, lúa đung đưa theo từng đợt gió; mặt hồ, suối gợn sóng và lấp lánh; nước thác chảy thành vệt xuống, bọt chân thác sôi. Độ mạnh chỉnh trong `TongMonBackdrop` (mục "Chuyển động"). `SectAmbience` thêm vòng sóng loang ra từ chỗ cá chép bơi và chỗ thác đổ, cùng hơi nước bốc lên ở chân thác.

Nhân vật đi trên mặt bằng thật (mét, x hướng đông, y hướng bắc). `TongMonView.cs` đặt hình nhân vật lên màn hình ở độ cao mặt đất dưới chân, lấy từ `TongMon_Height.bytes`, nên lên bậc thang hay qua cầu thì nhân vật cao lên theo. Nhân vật cũng tối đi khi đứng trong bóng nhà, bóng cây (`TongMon_Shade.bytes`). Mọi khối đá (đá rải, đá cuội bờ hồ, bờ suối) đều chặn đường đúng theo hình khối đá, nên phải đi vòng; riêng đá dưới gầm hay sát chân cầu, bậc thang thì không chặn để lối lên cầu luôn thông. Đá rải lớn che nhân vật thì mờ đi như nhà, cây. Va chạm là các viền đi được do Blender tính sẵn, nằm dưới **Thanh Huyền Tông • va chạm** trong Hierarchy. Bản đồ phím M là ảnh nhìn thẳng từ trên xuống (`TongMon_Map.jpg`).

### Dựng lại sau khi sửa cảnh

1. Sửa bố cục trong `tong_mon_layout.py` hoặc chi tiết trong `tong_mon_parts.py`. Xem nhanh bằng lệnh:

   `blender -b --factory-startup -P Tools/Blender/tong_mon.py -- preview preview.png 6 16`

2. Xuất dữ liệu (độ cao, va chạm, bản đồ, truyền tống trận, đèn) và ảnh nền. Lệnh `tiles` chạy khoảng một giờ trên RTX 3050:

   `blender -b --factory-startup -P Tools/Blender/tong_mon.py -- data <thư mục>`

   `blender -b --factory-startup -P Tools/Blender/tong_mon.py -- tiles <thư mục> 32 A,D,O,B,L,M`

   `blender -b --factory-startup -P Tools/Blender/tong_mon.py -- cover <thư mục> <thư mục>`

   Lệnh `data` báo đường đi từ chỗ xuất hiện tới từng truyền tống trận. Nó cũng ghi `_walk.png` (đỏ là chỗ bị chặn) để kiểm tra.
3. Chép `TongMon.json`, `TongMon_Height.bytes`, `TongMon_Shade.bytes`, `TongMon_Cover.bytes` và `TongMon_Map.jpg` vào `Assets/Art/TongMon/`, rồi chép các ảnh `A_`, `B_`, `D_`, `O_`, `L_`, `M_` vào `Assets/Art/TongMon/Tiles/`. Không chép `_walk.png`.
4. Trong Unity, chọn **Tools → Phàm Nhân Vấn Đạo → Dựng Thanh Huyền Tông 3D**.

### NPC và hội thoại

- Script nằm trong `Assets/Scripts/Interaction`. `Interactable` là lớp chung cho mọi thứ bấm E được (sau này thêm cổng, ruộng linh thảo, bảng nhiệm vụ). `PlayerInteractor` gắn trên nhân vật, chọn thứ gần nhất trong tầm. `DialogueBox` nằm trên Canvas, vẽ hộp thoại và lời nhắc. `Npc` là người đứng trong cảnh.
- Lời thoại là asset `DialogueData` trong `Assets/Data/HoiThoai`. Sửa lời ngay trong Inspector. Chạy lại menu không ghi đè lời đã sửa.
- Nhiệm vụ sau này nghe sự kiện `Npc.Talked` (mã NPC ở `Npc.Id`) và có thể đổi `Npc.Dialogue`.
- Chỗ đứng và lời mặc định của NPC nằm trong `Assets/Scripts/Editor/NpcSetup.cs`. Sau khi sửa, chọn **Tools → Phàm Nhân Vấn Đạo → Đặt lại NPC Thanh Huyền Tông**. Menu **Dựng Thanh Huyền Tông 3D** cũng đặt NPC.
- Hình NPC render bằng cùng script với nhân vật chính, chỉ đổi bảng màu, rồi chép `<tên>_Color.png` và `<tên>_Normal.png` vào `Assets/Art/Sect3D/NPC`:

  `blender -b --factory-startup -P Tools/Blender/nhan_vat_ninji.py -- <thư mục> final --palette=chap_su --idle --name=ChapSu`

### Lưu game

- **Tệp lưu:** toàn bộ tiến độ nằm trong một tệp `save0.json`:
  - Trên Windows, tệp ở `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Phàm Nhân Vấn Đạo\`.
  - Gồm người chơi (`PlayerState`: máu, linh lực, cảnh giới, tầng, tu vi, thân phận, túi đồ), cốt truyện và sư môn.
  - Game tự lưu mỗi khi tiến độ đổi.
- **Bản sao lưu:** mỗi lần ghi, bản trước được giữ ở `save0.json.bak`. Nếu tệp chính hỏng, game dùng bản sao lưu và đổi tên tệp hỏng thành `save0.json.hong`.
- **Tiến độ cũ:** lần đầu chạy bản này, tiến độ cũ lưu trong PlayerPrefs được chuyển sang tệp.
- **Menu Tools → Phàm Nhân Vấn Đạo → Lưu game:**
  - **Mở thư mục lưu.**
  - **Xoá bản lưu (chơi lại từ đầu).**
  - **Tự kiểm tra lưu game:** chạy thử ghi, đọc, tệp hỏng và chuyển tiến độ cũ trong một thư mục tạm.
- **Code:** nằm trong `Assets/Scripts/Core`.
  - `SaveGame.Current` là bản đang chơi. Sửa dữ liệu xong thì gọi `SaveGame.Save()`.
  - Dữ liệu mới cần lưu thì thêm trường vào `SaveData` hoặc `PlayerState`. Không dùng PlayerPrefs riêng.
  - Sự kiện chung nằm trong `GameEvents`: `RealmChanged` khi cảnh giới tăng, `EnemyDefeated` khi thắng một trận.

Kiến trúc thành trì cũ (mô hình FBX, `FortressProjection`, `SectFortressSetup`, `fortress.py`) được chuyển sang `Logs/LuuTru_ThanhTriCu_20261209`.

Thư mục `Tools/Blender/References` còn giữ ảnh **Leafy Grass** của Charlotte Baglioni (CC0, [Poly Haven](https://polyhaven.com/a/leafy_grass)) và hai model **Chinese Teahouse**, **Stilt House** của Vinish.dev ([nguồn](https://vinish.dev/free-3d-models/chinese-buildings), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)). Map hiện tại không dùng các tệp này.

## Phạm vi

- **Giai đoạn A** — Project dùng chung, scene thử, mẫu dữ liệu và tiêu chí bàn giao trong [kế hoạch khởi động](PLANNING.md).
- **Giai đoạn B** — WASD, camera, va chạm, phím E để tương tác NPC và cổng sang tông môn. Hành trình thử bắt đầu ở Thanh Vân Thôn.
- **Lát cắt đầu tiên** — Một nhiệm vụ tạp dịch, nhận thưởng, tu luyện, đột phá, một trận chiến và lưu/tải. Demo đầy đủ sẽ mở rộng đến lần lịch luyện đầu tiên theo GDD.

## Làm việc với Git

Giữ `main` cho bản ổn định, tích hợp vào `develop`, tách `feature/<ma-viec>-<ten>` khi làm từng việc. Commit cả `.meta` cùng asset. Cả nhóm thống nhất người chỉnh sửa từng scene hoặc prefab để tránh xung đột. Khi review, mở thử project và kiểm tra Console trước khi hợp nhất.
