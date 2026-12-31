# Phàm Nhân Vấn Đạo

Game nhập vai tu tiên 2D góc nhìn từ trên xuống, chơi đơn offline trên Windows. Đây là project chuẩn bị cho prototype.

## Mở project

1. Trong Unity Hub, chọn **Add → Add project from disk** rồi chọn thư mục `PhamNhanVanDao` chứa `Assets`, `Packages` và `ProjectSettings`.
2. Mở bằng phiên bản ghi trong `ProjectSettings/ProjectVersion.txt`. Bản dựng thử dùng Unity **6000.5.4f1** có sẵn trên máy. Nhóm cần thống nhất bản LTS và kiểm tra việc chuyển phiên bản trên một bản sao trước khi dùng chung.
3. Chờ Unity nhập package. Mở `Assets/Scenes/Prototype.unity`, bấm **Play** rồi nhấp vào tab **Game**. Dùng **WASD** hoặc phím mũi tên để đi quanh sân và thử va chạm với nhà, bồn tre và viền sân.

Nhân vật mẫu dùng bộ sprite 16×16 **Ninji** của **Yura Zyuzyukin (One To Zero)**, phát hành theo [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). [Nguồn OpenGameArt](https://opengameart.org/content/16x16-sprite-ninji)

## Bản đồ Thanh Huyền Tông

Mở `Assets/Scenes/ThanhHuyenTong.unity` và bấm **Play**. Tông môn dựng theo tầng núi: dưới cùng là cổng và khu Tạp Dịch lao động (nhà tranh, ruộng, cối nước, chuồng trại), rồi tới vòng tường Ngoại Môn (hai khu ở, sân luyện võ, khu học tập với tháp nước giữa hồ), tầng Nội Môn (khu ở, sân luyện võ, Đình Khí Cụ có guồng nước, Tàng Thư Các, khu Trưởng Lão) và trên cùng là Sân Triệu Tập, Nhà Luyện Đan, Sảnh Chính Thánh Điện. Hai đồi bên là Khu Chân Truyền (tây) và Tháp Truyền Thừa (đông), nối với Sân Triệu Tập bằng cầu bậc. Thác, suối, cầu vòm và núi rừng bao quanh.

Dùng **WASD** hoặc phím mũi tên để đi, giữ **Shift** để chạy khinh công. Nhấn **Space** hai lần để nhảy qua tường. Bấm **F** để ngự kiếm, dùng phím di chuyển để bay qua nhà, cây, hồ và tường trong phạm vi bản đồ. Bấm **F** lần nữa để hạ xuống. Nếu đang ở trên vật cản khi hạ xuống hoặc hết linh lực, nhân vật sẽ tự lướt tới chỗ trống gần nhất.

Lăn chuột hoặc bấm **+ / −** để kéo camera gần hay xa. Minimap ở góc trên bên phải hiện tên khu và vị trí của bạn. Bấm **M** để mở bản đồ lớn, rồi bấm vào một truyền tống trận hoặc phím số 1–6 để dịch chuyển. Bấm **N** để chuyển nhanh giữa ngày và đêm.

Trong tông môn có 15 NPC. Mỗi khu có một người trông coi: Chấp Sự Tạp Dịch cạnh truyền tống trận ở cổng, Lão Bán Trà, Đệ Tử Gác Cổng Ngoại Môn, Quản Sự Phòng Xá, Sư Huynh ở Sân Luyện Võ Ngoại Môn, Giáo Tập Khu Học Tập, Giáo Đầu Nội Môn, Chấp Sự Đình Khí Cụ, Thủ Các Tàng Thư, Đồng Tử Khu Trưởng Lão, Đệ Tử Chấp Pháp ở Sân Triệu Tập, Đan Sư Luyện Đan, Trưởng Lão Truyền Công trước Sảnh Chính Thánh Điện, Chân Truyền Đệ Tử và Trưởng Lão Thủ Tháp trên hai đồi. Lại gần thì NPC quay mặt về phía bạn và hiện lời nhắc **[E] Trò chuyện**. Bấm **E** để nói chuyện, **E / Space / Enter** hoặc chuột trái để sang câu sau, **Esc** để thôi.

### Cách map được làm

Cả tông môn là một cảnh Blender dựng bằng script: `Tools/Blender/tong_mon.py` (ráp cảnh và xuất cho Unity), `tong_mon_layout.py` (bố cục: độ cao các tầng, tường, bậc, suối, hồ, nhà, cây, truyền tống trận) và `tong_mon_parts.py` (địa hình, vách đá, cỏ, nước, cầu, nhà tranh, tháp). Nhà cửa và đồ vật lấy từ bộ `sect_assets.py`. Camera Blender trực giao, nhìn về bắc, chúc 30°.

Cảnh được render thành 20 ô nền trong `Assets/Art/TongMon/Tiles`. Mỗi ô có sáu ảnh: màu (`A_`), độ sâu 16 bit (`D_`), số hiệu vật che 16 bit (`O_`), cảnh khi bỏ hẳn nhà, cây, tường (`B_`), ánh đèn ban đêm (`L_`) và mặt nạ chuyển động (`M_`, nửa độ phân giải: đỏ là mặt nước, xanh lá là thác và bọt chân thác, xanh dương là lá cây, cỏ, lúa). Shader `TongMonBackdrop.shader` ghi độ sâu thật của từng điểm ảnh, nên nhà, tường và cây đứng trước nhân vật sẽ che nhân vật đúng chỗ. Khi một vật nằm trước và đè lên hình nhân vật, cả vật đó mờ đi (đứng cạnh thì không). Mỗi ngôi nhà, cây, đèn là một vật; tường, rào và lan can dài thì chia thành từng đoạn 8 m. `TongMonBackdrop.cs` tìm vật che bằng bản đồ che `TongMon_Cover.bytes`. Ban đêm, nền tối theo ánh sáng chung và hiện lớp đèn. Mỗi ngọn đèn có thêm đèn 2D để soi nhân vật, và đèn có bloom.

Ảnh nền render chân thật, rồi chỉnh màu cho tươi sáng: vùng tối được nâng lên, cỏ lá xanh tươi, nước trong hơn, rõ nét thêm chút (`Tools/Blender/phong_cach.py`, chạy sau khi render, không làm mờ hay đổi nét vẽ).

Cảnh tĩnh được làm cho sống động theo lớp `M_`: lá cây, cỏ, lúa đung đưa theo từng đợt gió; mặt hồ, suối gợn sóng và lấp lánh; nước thác chảy thành vệt xuống, bọt chân thác sôi. Độ mạnh chỉnh trong `TongMonBackdrop` (mục "Chuyển động"). `SectAmbience` thêm vòng sóng loang ra từ chỗ cá chép bơi và chỗ thác đổ, cùng hơi nước bốc lên ở chân thác.

Nhân vật đi trên mặt bằng thật (mét, x hướng đông, y hướng bắc). `TongMonView.cs` đặt hình nhân vật lên màn hình ở độ cao mặt đất dưới chân, lấy từ `TongMon_Height.bytes`, nên lên bậc thang hay qua cầu thì nhân vật cao lên theo. Bậc trước các nhà cũng đi lên được: tới chiếu nghỉ trước cửa, vào trong võ đường và ba gian giữa Vạn Khí Các, lên hai tầng thềm Chính Điện; mép bệ, má bậc, cột và lan can vẫn chặn. Nhân vật cũng tối đi khi đứng trong bóng nhà, bóng cây (`TongMon_Shade.bytes`). Mọi khối đá (đá rải, đá cuội bờ hồ, bờ suối) đều chặn đường đúng theo hình khối đá, nên phải đi vòng; riêng đá dưới gầm hay sát chân cầu, bậc thang thì không chặn để lối lên cầu luôn thông. Đá rải lớn che nhân vật thì mờ đi như nhà, cây. Va chạm là các viền đi được do Blender tính sẵn, nằm dưới **Thanh Huyền Tông • va chạm** trong Hierarchy. Bản đồ phím M là ảnh nhìn thẳng từ trên xuống (`TongMon_Map.jpg`).

### Dựng lại sau khi sửa cảnh

1. Sửa bố cục trong `tong_mon_layout.py` hoặc chi tiết trong `tong_mon_parts.py`. Xem nhanh bằng lệnh:

   `blender -b --factory-startup -P Tools/Blender/tong_mon.py -- preview preview.png 6 16`

2. Xuất dữ liệu (độ cao, va chạm, bản đồ, truyền tống trận, đèn) và ảnh nền. Lệnh `tiles` chạy khoảng một giờ trên RTX 3050:

   `blender -b --factory-startup -P Tools/Blender/tong_mon.py -- data <thư mục>`

   `blender -b --factory-startup -P Tools/Blender/tong_mon.py -- tiles <thư mục> 32 A,D,O,B,L,M`

   `blender -b --factory-startup -P Tools/Blender/tong_mon.py -- cover <thư mục> <thư mục>`

   Thêm hoặc bớt vật che (nhà, cây, cầu, đồ vật) thì render lại lớp `O` cho mọi ô (`tiles <thư mục> 1 O`, khoảng 2 phút) trước khi chạy `cover`, vì số hiệu vật đánh theo thứ tự dựng.

   Lệnh `data` báo đường đi từ chỗ xuất hiện tới từng truyền tống trận. Nó cũng ghi `_walk.png` (đỏ là chỗ bị chặn) để kiểm tra.

   Chỉnh màu tươi sáng: chép ô vừa render vào `Logs/TongMon_Goc/Tiles` (chỗ giữ ô gốc), rồi chạy (khoảng 10 phút cả tông môn; `--only=0_1,1_3` chỉ chỉnh các ô đổi):

   `blender -b --factory-startup -P Tools/Blender/phong_cach.py -- ve Logs/TongMon_Goc/Tiles <thư mục hậu kỳ>`
3. Chép `TongMon.json`, `TongMon_Height.bytes`, `TongMon_Shade.bytes`, `TongMon_Walls.bytes`, `TongMon_Cover.bytes` và `TongMon_Map.jpg` vào `Assets/Art/TongMon/`, rồi chép ảnh `A_`, `B_` từ thư mục hậu kỳ và `D_`, `O_`, `L_`, `M_` từ ô gốc vào `Assets/Art/TongMon/Tiles/`. Không chép `_walk.png`.
4. Trong Unity, chọn **Tools → Phàm Nhân Vấn Đạo → Dựng Thanh Huyền Tông 3D**.

### NPC và hội thoại

- Script nằm trong `Assets/Scripts/Interaction`. `Interactable` là lớp chung cho mọi thứ bấm E được (sau này thêm cổng, ruộng linh thảo, bảng nhiệm vụ). `PlayerInteractor` gắn trên nhân vật, chọn thứ gần nhất trong tầm. `DialogueBox` nằm trên Canvas, vẽ hộp thoại và lời nhắc. `Npc` là người đứng trong cảnh.
- Lời thoại là asset `DialogueData` trong `Assets/Data/HoiThoai`. Sửa lời ngay trong Inspector. Chạy lại menu không ghi đè lời đã sửa.
- Nhiệm vụ phụ thay lời NPC qua `Npc.Script` và chữ trên lời nhắc qua `Npc.VerbFor` (xem mục **Nhiệm vụ phụ** bên dưới). `Npc.Talked` báo đã nói chuyện xong với ai (mã NPC ở `Npc.Id`).
- Chỗ đứng và lời mặc định của NPC nằm trong `Assets/Scripts/Editor/NpcSetup.cs`. Sau khi sửa, chọn **Tools → Phàm Nhân Vấn Đạo → Đặt lại NPC Thanh Huyền Tông**. Menu **Dựng Thanh Huyền Tông 3D** cũng đặt NPC.
- Hình NPC render bằng cùng script với nhân vật chính, chỉ đổi bảng màu, rồi chép `<tên>_Color.png` và `<tên>_Normal.png` vào `Assets/Art/Sect3D/NPC`:

  `blender -b --factory-startup -P Tools/Blender/nhan_vat_ninji.py -- <thư mục> final --palette=chap_su --idle --name=ChapSu`

### Nhiệm vụ phụ

- **Cách chơi:**
  - Người có dấu **!** vàng trên đầu đang có việc nhờ: nói chuyện (**E**) là nhận.
  - Dấu **?** xanh là người bạn cần gặp cho nhiệm vụ đang làm.
  - Khung **Nhiệm vụ phụ** dưới các thẻ góc trên trái hiện mục tiêu đang làm của tối đa ba nhiệm vụ.
  - Sổ **J** có nút **Nhiệm vụ phụ** ở đầu trang: danh sách việc đang làm, có thể nhận, đã xong, kèm mục tiêu, phần thưởng và nút **Tới chỗ…** (dịch chuyển tới như nhiệm vụ chính). Mục tiêu thu thập thì nút đưa tới điểm hái gần nhất còn hái được.
  - Nhận, sang bước mới hay xong việc đều có dòng báo giữa trên màn hình.
- **Bốn nhiệm vụ mẫu:**

  | Asset | Người giao | Điều kiện | Mục tiêu | Thưởng |
  |---|---|---|---|---|
  | `Q01_AmTraGacCong` | Lão Bán Trà | Không có | Gặp Đệ Tử Gác Cổng, rồi về báo lão | 30 cống hiến, 10 tu vi, 5 Linh Thạch Hạ Phẩm |
  | `Q02_TiengDongRungTruc` | Quản Sự Phòng Xá | Đệ tử tạp dịch | Tới rừng trúc Hậu Sơn, rồi về báo | 60 cống hiến, 20 tu vi, 2 Hồi Khí Đan |
  | `Q03_HenOSanLuyenVo` | Sư Huynh Ngoại Môn | Xong Q01, Luyện Khí 1 | Đạt Luyện Khí 5, thắng Giáo tập ở khảo hạch Ngoại Môn, quay lại gặp | 100 cống hiến, 40 tu vi, 1 Khinh Thân Đan |
  | `Q04_LinhThaoChoLoDan` | Đan Sư Luyện Đan | Đệ tử tạp dịch | Hái 5 Linh Thảo (nộp khi xong), mang về Nhà Luyện Đan | 40 cống hiến, 15 tu vi, 2 Hồi Khí Đan |

- **Thêm nhiệm vụ:**
  - Chuột phải trong `Assets/Data/Resources/NhiemVu` → **Create → Phàm Nhân Vấn Đạo → Nhiệm vụ**, rồi điền trong Inspector.
  - Tên asset quyết định thứ tự trong sổ (`Q04_…`).
  - **Mã (`id`)** ghi vào tệp lưu: đã phát hành thì không đổi mã, không chèn hay xoá mục tiêu giữa chừng.
  - **Người giao (`giver`)** và mục tiêu **Talk** dùng mã NPC trong `NpcSetup.cs`, ví dụ `lao_ban_tra`.
  - **Điều kiện nhận:** các nhiệm vụ phải xong trước (`after`), cảnh giới và tầng tối thiểu, thân phận tối thiểu.
  - **Mục tiêu** làm lần lượt:

    | Loại | Xong khi | Trường dùng |
    |---|---|---|
    | `Talk` | Nói chuyện xong với NPC. NPC nói `lines` của mục tiêu thay lời thường. | `target` = mã NPC, `lines` |
    | `Reach` | Đi vào vùng tròn quanh một điểm (toạ độ mặt bằng như chỗ đứng NPC). | `target` = tên chỗ, `point`, `radius` |
    | `Defeat` | Thắng đối thủ (sự kiện `EnemyDefeated`). Với `count` 1, trận đã thắng từ trước cũng tính. | `target` = mã đối thủ, `count` |
    | `Realm` | Đạt cảnh giới và tầng. Đã đạt sẵn thì qua luôn. | `realm`, `stage` |
    | `Collect` | Trong túi có đủ `count` món. Đã có sẵn từ trước cũng tính. Bật `consume` thì số đồ này bị lấy đi khi xong nhiệm vụ (nộp đồ). | `target` = mã vật phẩm, `count`, `consume` |

  - Mã đối thủ hiện có (trận cốt truyện): `giao_tap_ngoai_mon`, `trieu_vu`, `giao_dau_noi_mon`, `linh_ho_di_bien`.
  - **Phần thưởng:** cống hiến, tu vi (`PlayerState.cultivationXP`) và vật phẩm (mã trong `Assets/Data/Resources/VatPham`, xem mục Vật phẩm). Mã không có trong danh mục thì bỏ qua và ghi cảnh báo trong Console.
- **Code** nằm trong `Assets/Scripts/Quests`:
  - `QuestDefinition`: dữ liệu một nhiệm vụ.
  - `QuestBook`: đọc mọi nhiệm vụ trong `Resources/NhiemVu`, cho NPC giao việc, đẩy mục tiêu theo `GameEvents` và trao thưởng. Chạy ở mọi scene, nên thắng ở Sân thử chiêu cũng được tính.
  - `QuestTracker`: tự dựng trong tông môn, báo chỗ đứng cho mục tiêu `Reach`.
  - Tiến độ lưu trong `SaveGame.Current.quests` (`QuestLog`). Giao diện ở `GameHud.Quests.cs` và `SectPeaks.Quests.cs`.
- **Cốt truyện chính** vẫn là chuỗi `ChapterStep` trong `SectStory.cs`, chưa chuyển sang dữ liệu.

### Vật phẩm

- **Trong game:** túi **Tab**, ngăn **Vật phẩm** có ngọc bội, Phù Quy Sơn và mọi vật phẩm đang có (đan dược, nguyên liệu, linh phù). Vật nhiệm vụ nằm ở ngăn **Kỷ vật**. Chọn một món để xem mô tả và số lượng; đan dược có nút **Dùng một viên**. Túi có hơn 9 món thì ô cuối là nút sang trang.
- **Vật phẩm mẫu** (`Assets/Data/Resources/VatPham`):

  | Asset | Mã | Loại | Công dụng | Có từ |
  |---|---|---|---|---|
  | `VP01_KhinhThanDan` | `khinh_than_dan` | Đan dược | Tăng tốc 25% trong 60 giây | 3 viên lúc bắt đầu, thưởng Q03 |
  | `VP02_HoiKhiDan` | `hoi_khi_dan` | Đan dược | Hồi 40 linh lực | Thưởng Q02 |
  | `VP03_LinhThao` | `linh_thao` | Nguyên liệu | Không | Hái ở bụi linh thảo, nộp cho Q04 |
  | `VP04_LinhThach` | `linh_thach` | Nguyên liệu | Không | Đào ở mạch linh thạch, thưởng Q01 |

- **Thêm vật phẩm:**
  - Chuột phải trong `Assets/Data/Resources/VatPham` → **Create → Phàm Nhân Vấn Đạo → Vật phẩm**, rồi điền trong Inspector. Tên asset quyết định thứ tự trong túi (`VP05_…`).
  - **Mã (`id`)** ghi vào tệp lưu và dùng trong nhiệm vụ: đã phát hành thì không đổi.
  - **Loại (`kind`):** `Material` (nguyên liệu), `Pill` (đan dược), `Talisman` (linh phù), `Quest` (vật nhiệm vụ, nằm ở ngăn Kỷ vật).
  - **`maxStack`:** mang tối đa bao nhiêu món cùng loại. Nhận quá thì phần dư bị bỏ.
  - **Hình:** kéo ảnh vào `icon`. Chưa có ảnh thì đặt `iconKey` để dùng hình vẽ sẵn: `pill`, `herb`, `stone`, `jade`, `paper`.
  - **Công dụng (`use`):** `None`, `Swift` (tăng tốc trong `seconds` giây), `Heal` (hồi `power` khí huyết), `Qi` (hồi `power` linh lực).
- **Code** nằm trong `Assets/Scripts/Items`:
  - `ItemDefinition`: dữ liệu một vật phẩm.
  - `ItemBook`: đọc danh mục trong `Resources/VatPham` và là cửa vào túi đồ. Hệ thống khác (điểm hái, quái rơi đồ…) gọi `ItemBook.Give("linh_thao", 3)`: thêm vào túi, ghi bản lưu, rồi phát `GameEvents.ItemCollected`.
  - Số lượng đang có nằm trong `SaveGame.Player.inventory` (`Inventory` trong `Assets/Scripts/Core`).
- **Nhận đồ:** mỗi lần túi có thêm đồ (hái, đào, phần thưởng nhiệm vụ), mép phải màn hình hiện một dòng "hình, tên ×số" trong vài giây (`GameHud.Items.cs`). Nhận tiếp cùng món thì cộng dồn vào dòng đó.

### Điểm hái

- **Cách chơi:**
  - Bụi linh thảo (lá xanh ngọc, nụ sáng) mọc trên các bãi cỏ; mạch linh thạch (tảng đá có chùm tinh thể) nằm ở chân vách đá giữa các tầng. Chỗ nào còn hái được thì có quầng sáng và đốm sáng bay lên, ban đêm rõ hơn.
  - Đứng cạnh rồi **giữ E**: lời nhắc có thanh tiến độ, đầy thì nhận đồ. Buông phím hay đi ra xa là bỏ dở.
  - Hái xong, bụi linh thảo biến mất, mạch linh thạch chỉ còn tảng đá. Điểm hái mọc lại sau một khoảng giờ thật (tắt game vẫn tính).
  - Túi đã mang tối đa món đó thì lời nhắc ghi **Túi đã đầy**, không hái được.
- **Điểm hái mẫu** (`Assets/Data/Resources/DiemHai`):

  | Asset | Nhận | Giữ E | Mọc lại | Số chỗ |
  |---|---|---|---|---|
  | `DH01_BuiLinhThao` | 1–2 Linh Thảo | 0,8 giây | 5 phút | 7 (bãi cỏ Khu Chân Truyền, bờ suối, gốc cây Nội Môn, cạnh ruộng thuốc, Tháp Truyền Thừa, đông nam) |
  | `DH02_MachLinhThach` | 2–4 Linh Thạch Hạ Phẩm | 1,5 giây | 10 phút | 6 (chân vách các tầng, hai bên đông tây) |

- **Điểm hái ngoài thế giới mở** (34 chỗ, cùng thư mục):

  | Asset | Vùng | Nhận | Giữ E | Mọc lại | Số chỗ |
  |---|---|---|---|---|---|
  | `DH03_LinhThaoThanThao` | Thần Thảo Cốc | 1–2 Linh Thảo | 0,8 giây | 5 phút | 8 |
  | `DH04_LinhThachKhoangDong` | Linh Thạch Khoáng Động | 3–5 Linh Thạch Hạ Phẩm | 1,5 giây | 10 phút | 6 |
  | `DH05_GocLinhMoc` | Vạn Yêu Lâm | 1–2 Linh Mộc | 1,8 giây | 15 phút | 4 |
  | `DH06_CumLinhChi` | Bách Dược Sơn | 1–2 Linh Chi | 1 giây | 10 phút | 4 |
  | `DH07_MachHuyenTinh` | Huyền Tinh Sơn Mạch | 1–2 Huyền Tinh | 1,8 giây | 20 phút | 4 |
  | `DH08_TuyetLien` | Huyền Tinh Sơn Mạch | 1 Tuyết Liên | 1,5 giây | 30 phút | 2 |
  | `DH09_HaiCotThuCo` | Huyết Thú Nguyên | 1–3 Thú Cốt | 1,2 giây | 10 phút | 3 |
  | `DH10_MachHoaTinh` | Yêu Vương Điện | 1–2 Hoả Tinh | 1,8 giây | 20 phút | 3 |

- **Thêm hoặc dời chỗ hái:**
  - Mở asset trong Inspector, thêm dòng vào `spots`. Dòng mới để trống `id` thì tự được đặt mã kế tiếp (`bui_linh_thao_08`…).
  - **Mã chỗ** ghi vào tệp lưu (giờ mọc lại): đã phát hành thì không đổi mã. Dời chỗ thì chỉ sửa `point`.
  - `point` là toạ độ mặt bằng như chỗ đứng NPC. Chỗ đặt phải nằm trên vùng xám của `_walk.png`, còn trống ít nhất 1,75 m quanh gốc (nút **Tới chỗ** đưa người chơi tới 1 m phía nam), và không bị nhà, cây, tường phía trước che (soát bằng lớp `O_`, `D_` như chỗ đứng NPC).
  - Loại điểm hái mới: chuột phải → **Create → Phàm Nhân Vấn Đạo → Điểm hái**. Hình linh thảo, linh thạch (`LinhThao`, `LinhThach`, `LinhThachCan`) render bằng `Tools/Blender/diem_hai.py --tong-mon`, đổi sang tranh pixel bằng `Tools/Blender/pixel.py sect3d`, rồi chép `<tên>.json`, `<tên>_Color.png` vào `Assets/Art/Sect3D/<tên>`; ảnh `_Color` nhập là Sprite, 128 điểm ảnh mỗi đơn vị, tâm xoay lấy từ `pivot` của `Color` trong tệp json. Hình ngoài thế giới mở render bằng `Tools/Blender/diem_hai.py`, đổi sang tranh pixel bằng `Tools/Blender/pixel.py`, rồi chép vào `Assets/Art/DiemHai`. Mỗi asset thuộc một scene (`scene`: `ThanhHuyenTong` hoặc `Vung_<mã vùng>`), nên cùng một loại ở hai nơi là hai asset.
  - `block` > 0 thì điểm hái chặn đường trong bán kính đó (mạch linh thạch 0,35).
- **Code** nằm trong `Assets/Scripts/Items`:
  - `GatherDefinition`: dữ liệu một loại điểm hái và các chỗ đặt.
  - `GatherSpawner`: khi scene nạp xong, dựng điểm hái cho mọi chỗ thuộc scene đó. Không cần chạy lại menu dựng scene.
  - `GatherNode`: một điểm hái trong cảnh, giữ E thì gọi `ItemBook.Give`. Giờ mọc lại lưu trong `SaveGame.Current.world` (`WorldState`).
  - Giữ E là tính năng chung của `Interactable` (`HoldSeconds`), dùng được cho thứ khác cần giữ phím.

### Quái ngoài thế giới

- **Đang có ở Thần Thảo Cốc:**
  - Linh Thố (Luyện Khí tầng 1): bốn con ở bãi cỏ phía nam ruộng thuốc, quanh toạ độ (−49, −153), và ba con phía đông bãi, quanh (−30, −150).
  - Độc Phong (Luyện Khí tầng 2): một bầy năm con quanh mấy tổ ong phía nam nhà dược nông, quanh (80, −156).
- **Đang có ở Vạn Yêu Lâm:**
  - Thanh Lang (Luyện Khí tầng 3): một bầy bốn con ở bãi trống phía bắc Phế Tích Cổ, quanh toạ độ (−134, 36).
  - Độc Chu (Luyện Khí tầng 4): một ổ bốn con quanh (−192, 33) và một ổ hai con cạnh lối rừng, quanh (−185, 8).
  - Thụ Yêu (**tinh anh**, Luyện Khí tầng 5): một con ở bãi trống ngay trước cây tím khổng lồ, quanh (−156, −18).
- **Linh Thố:**
  - Hiền, không bao giờ đánh lại. Lại gần khoảng 5,5 m (sau lưng thì gần hơn) hoặc đánh nó thì nó chồm lên ngó một nhịp rồi bỏ chạy, con nào ở gần cũng chạy theo.
  - Chạy nhanh hơn người đi bộ nhưng cứ ba giây lại phải chậm lại thở, nên đi bộ khéo chặn đầu cũng bắt được; khinh công thì đuổi kịp dễ. Bị đuổi chừng 9 giây mà chưa bắt được thì nó chui xuống hang, khoảng 40 giây sau mới ra lại ở ổ.
  - Hạ được thì có thể rơi 1–2 Lông Thỏ (70%), Linh Thảo (50%). Sống lại sau 4 phút.
- **Độc Phong:**
  - Lại gần tổ khoảng 6,5 m hoặc đánh một con là cả bầy xông ra, bay giật cục quanh người. Hai con có thể lao vào gần như cùng lúc: con ong bốc lên cao, chìa ngòi, vòng đỏ hiện dưới đất rồi nó bổ xuống. Đổi hướng hoặc nhảy lên là né được.
  - Mỗi vết chích nhẹ (3 khí huyết) nhưng **trúng độc**: mất thêm 1 khí huyết mỗi giây trong 3 giây. Mỗi con chỉ chịu được một hai đòn.
  - Chạy xa tổ hơn 17 m thì bầy bỏ đuổi. Đi trên đường mòn phía bắc thì không động tới bầy.
  - Hạ được thì có thể rơi Nọc Ong (50%), Mật Linh Hoa (25%). Sống lại sau 3 phút.
- **Thụ Yêu:**
  - Đứng im, nhắm mắt, trông như một cây tím nhỏ trong rừng; lâu lâu hé mắt một thoáng. Lại gần khoảng 4 m hoặc đánh nó thì nó hiện nguyên hình. Đánh trước được.
  - **Giáng hai tay:** người chơi ở gần thì nó giơ tay một giây rồi nện xuống, vòng đỏ to ngay trước mặt nó. Lùi ra xa nó là né được. Nện xong nó đứng khựng hơn một giây: lúc phản đòn.
  - **Gọi rễ:** người chơi ở xa (tới 11 m) hoặc nép sau tảng đá thì nó cắm tay xuống đất, rễ đâm lên từng chỗ một theo chân người chơi, mỗi chỗ có vòng đỏ báo trước. Đứng yên hay chạy thẳng đều trúng, đổi hướng hoặc nhảy lên thì né được. Còn dưới nửa máu thì gọi thêm hai chỗ.
  - Đòn nhẹ không làm nó khựng. Đòn nặng (đòn thứ ba của chuỗi, chiêu nặng) làm nó khựng, 5 giây một lần; khựng đúng lúc đang gọi rễ thì những chỗ chưa đâm lên thôi luôn.
  - Đi chậm hơn người chơi nhiều. Chạy xa ổ hơn 16 m thì nó về chỗ cũ, đứng giả làm cây lại, đầy máu.
  - Hạ được thì chắc chắn rơi 2–3 Linh Mộc, có thể rơi Lõi Thụ Yêu (50%), Yêu Đan Trung Phẩm (35%). Sống lại sau 15 phút.
- **Độc Chu:**
  - Nấp trong tán cây. Dấu hiệu là một bóng mờ dưới đất và sợi tơ lấp loáng. Lại gần khoảng 4,5 m thì nó thả tơ rơi xuống, cả ổ xuống theo. Lúc còn nấp thì không đánh được nó.
  - Con đứng gần lao vào cắn, con đứng xa phun nọc. Cả hai đều có vòng đỏ báo trước; vòng của nọc còn đó tới lúc nọc rơi xuống. Bị thương là **trúng độc**: mất thêm 2 khí huyết mỗi giây trong 4 giây, thanh khí huyết chuyển xanh và ghi số giây còn lại. Hộ thể đỡ hết cú đánh thì không trúng độc.
  - Chạy xa ổ hơn 18 m thì nó bỏ đuổi, về ổ leo tơ lên nấp lại, đầy máu.
  - Hạ được thì có thể rơi 1–2 Tơ Độc (60%), Túi Độc (30%), Yêu Đan Hạ Phẩm (12%). Sống lại sau 3 phút.
- **Cách đánh của bầy Thanh Lang:**
  - Lang thang quanh ổ. Một con thấy người chơi (khoảng 8,5 m, sau lưng thì gần hơn) hoặc bị đánh là cả bầy vào cuộc.
  - Chạy vòng ra sau lưng và hai bên, từng con một lao vào cắn. Trước khi cắn, con sói thu mình và một **vòng đỏ** hiện dưới đất: đổi hướng, dùng khinh công ra khỏi vòng hoặc nhảy lên là né được. Đứng yên hay cứ đi thẳng thì trúng.
  - Chạy xa bãi hơn 24 m thì bầy bỏ đuổi, về ổ và hồi đầy máu. Khinh công chạy nhanh hơn sói, đi bộ thì không.
- **Đánh lại:** đòn đánh thường (chuột trái hoặc **K**), mọi loại vũ khí. Đòn thứ ba của chuỗi luôn làm sói khựng lại, mất lượt cắn.
- **Chiêu thức (phím 1–5):** mọi chiêu có sát thương đều trúng quái.
  - Chiêu nhắm vào con gần nhất theo hướng đang bấm và bám theo nó tới lúc chạm. Các chiêu Huyết Ảnh và Bế Môn Hoán Thế khoá sói đứng trong trận tới nhịp cuối.
  - Trói chân làm sói chậm 30%, suy yếu làm cú cắn nhẹ đi 15%, ghi dấu làm sói chịu thêm 18%. Tên hiệu ứng hiện cạnh tên sói.
  - Ẩn thân thì bầy không thấy, ra tay là lộ. Đang triệu Pháp Tướng Trấn Sơn thì không mất khí huyết.
  - Sổ chiêu thức có nút **Luyện thử · Miễn phí** (đang bật sẵn) và **Dùng khí và hồi chiêu**. Nút này áp dụng cả khi đánh quái.
- **Hạ được một con Thanh Lang:** có thể rơi Da Sói (60%), 1–2 Nanh Sói (35%), Yêu Đan Hạ Phẩm (12%). Con đó sống lại sau 3 phút theo giờ thật, khi người chơi không đứng gần ổ.
- **Hết khí huyết:** nhân vật ngất, được đưa về truyền tống trận đã kích hoạt hoặc trận môn gần nhất, còn 40% khí huyết. Không mất đồ.
- **Sửa số:** asset `Q01_ThanhLang`, `Q02_DocChu`, `Q03_ThuYeu` trong `Assets/Data/Resources/Quai` (máu, sát thương, tốc độ, tầm nhìn, thời gian báo trước, tỉ lệ rơi, ổ của từng con).
- **Code** nằm trong `Assets/Scripts/Enemies`, phần nhân vật bị đánh là `Assets/Scripts/Player/HeroHealth.cs`. Chỗ nối với đòn đánh và chiêu thức là `Assets/Scripts/World/SectCombat.Foes.cs`, gọi `Enemy.TakeHit(HitInfo)`.
- **Nhiệm vụ đếm quái:** mục tiêu `Defeat` với `target` là mã loài (`thanh_lang`, `doc_chu`, `thu_yeu`).

### Tu luyện và đột phá

- Mở `ThanhHuyenTong`, bấm **C** để nhập định. Khi đủ tu vi, bấm **Space** để vận khí. Gặp thiên kiếp thì đợi vạch trắng vào vùng xanh và nhấn **Space** một lần cho mỗi đạo sét. Xem [hướng dẫn tu luyện](HUONG_DAN_COT_TRUYEN.md#tu-luyện-và-thiên-kiếp).
- `PlayerState.cultivationXP` là tổng tu vi thu được từ tu luyện và nhiệm vụ. `cultivationSpent` chỉ tăng khi đột phá thành công. `FreeXP` là phần còn dùng được. Tệp lưu cũ có toàn bộ tu vi khả dụng.
- `Assets/Scripts/Core/Cultivation.cs` quy định các mốc và nhịp lôi kiếp. Menu **Tools → Phàm Nhân Vấn Đạo → Tự kiểm tra tu luyện** mô phỏng toàn bộ 31 lần đột phá trên nhân vật riêng.

### Lưu game

- **Tệp lưu:** toàn bộ tiến độ nằm trong một tệp `save0.json`:
  - Trên Windows, tệp ở `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Phàm Nhân Vấn Đạo\`.
  - Gồm người chơi (`PlayerState`: máu, linh lực, cảnh giới, tầng, tu vi, thân phận, trang bị, túi vật phẩm), cốt truyện, sư môn, nhiệm vụ phụ và trạng thái thế giới (`WorldState`: giờ mọc lại của điểm hái).
  - Game tự lưu mỗi khi tiến độ đổi.
- **Bản sao lưu:** mỗi lần ghi, bản trước được giữ ở `save0.json.bak`. Nếu tệp chính hỏng, game dùng bản sao lưu và đổi tên tệp hỏng thành `save0.json.hong`.
- **Tiến độ cũ:**
  - Lần đầu chạy bản này, tiến độ cũ lưu trong PlayerPrefs được chuyển sang tệp.
  - Tệp lưu phiên bản 1 (Khinh Thân Đan chỉ là một con số trong túi đồ) tự chuyển sang túi vật phẩm khi đọc.
- **Menu Tools → Phàm Nhân Vấn Đạo → Lưu game:**
  - **Mở thư mục lưu.**
  - **Xoá bản lưu (chơi lại từ đầu).**
  - **Tự kiểm tra lưu game:** chạy thử ghi, đọc (cả tiến độ nhiệm vụ, túi vật phẩm và giờ mọc lại điểm hái), tệp hỏng, chuyển tiến độ cũ và chuyển tệp phiên bản 1 trong một thư mục tạm.
- **Code:** nằm trong `Assets/Scripts/Core`.
  - `SaveGame.Current` là bản đang chơi. Sửa dữ liệu xong thì gọi `SaveGame.Save()`.
  - Dữ liệu mới cần lưu thì thêm trường vào `SaveData`, `PlayerState` (riêng của người chơi) hoặc `WorldState` (của thế giới, sau này máy chủ giữ). Không dùng PlayerPrefs riêng.
  - Sự kiện chung nằm trong `GameEvents`: `RealmChanged` khi cảnh giới tăng, `EnemyDefeated` khi thắng một trận, `ItemCollected` khi nhận vật phẩm, `QuestStarted`, `QuestAdvanced` và `QuestCompleted` cho nhiệm vụ phụ.

### Giao diện trong game

- **Góc trên trái:** thẻ **Nhiệm vụ** (J) đang làm, thẻ **Sổ bái sư** (P), thẻ **Túi trữ vật** (Tab) và nút quyển sách **Hướng dẫn** (H). Bấm thẻ hoặc phím ghi ở góc thẻ để mở.
- **Bảng hướng dẫn:** liệt kê mọi phím (đi lại, khinh công, nhảy, ngự kiếm, đâm kiếm, tương tác, giữ E để hái, bản đồ, ngày đêm, phóng to). Mở bằng **H** hoặc nút quyển sách, đóng bằng **H**, **Esc** hay nút ×. Bảng không khoá nhân vật và tự đóng khi mở túi đồ, sổ, bản đồ hay hội thoại.
  - Icon quyển sách được vẽ bằng code. Muốn dùng ảnh riêng thì đặt `HuongDan.png` (nét trắng hoặc sáng, nền trong suốt) vào một thư mục `Resources`, ví dụ `Assets/Art/UI/Resources/HuongDan.png`. Chỉ dùng ảnh có quyền sử dụng (tự vẽ, CC0 hoặc đã mua giấy phép).
- **Thanh trạng thái** ở góc dưới trái: chân dung, cảnh giới, thân phận, khí huyết và linh lực. Thanh ẩn khi mở túi đồ, bản đồ, hội thoại. Khi đột phá, giữa trên màn hình hiện dòng **Đột phá**. Nhiều dòng báo cùng lúc thì lần lượt hiện.
- **Linh lực** bắt đầu với giới hạn 100 và tăng theo cảnh giới trong `PlayerState.QiLimit`.
  - Ngự kiếm (**F**): cất cánh tốn 1, rồi cứ 2 giây trên không tốn thêm 1. Hết linh lực thì kiếm tự hạ xuống.
  - Khinh công (**Shift**): tốn 1 mỗi lần giữ Shift mà chạy.
  - Trong Sân thử chiêu, mỗi lần né (**Shift**) tốn 1 linh lực. Chiêu thức trừ theo bảng chiêu như cũ.
  - Nghỉ tay 1.5 giây thì tự hồi 3 điểm mỗi giây, trừ lúc đang ngự kiếm. Thiếu linh lực thì thanh nháy đỏ.
  - Các con số nằm trong `PlayerState`, `HeroActions` và `PlayerController`.
- **Trận nhiệm vụ** (Ngoại Môn, đấu với đồng môn, Nội Môn, Linh Hổ) dùng khí huyết và linh lực thật:
  - Vào sân mang theo số hiện có. Chiêu luôn tốn linh lực và có hồi chiêu (không bật "thử liên tục" được).
  - **R** đánh lại từ số lúc vào sân. Rời sân thì kết quả ghi về nhân vật; thua thì còn 1 khí huyết.
  - Khí huyết tự hồi 1 điểm mỗi giây. Bị quái cắn thì phải yên 5 giây mới bắt đầu hồi.
  - Luyện chiêu tự do vẫn như sân tập: đầy 100, R làm mới.
- **Menu Tools → Phàm Nhân Vấn Đạo → Sắp thứ tự scene bản build:** bản build mở vào màn chọn chế độ `ChonCheDo` (Offline / LAN), tông môn ngay sau, thay vì `Prototype`.
- **Code:** nằm trong `Assets/Scripts/UI`.
  - `GameHud` (thanh trạng thái, bảng hướng dẫn, khung nhiệm vụ phụ, dấu trên đầu NPC) tự dựng mỗi khi scene tông môn nạp xong, không cần đặt vào scene hay chạy lại menu dựng scene.
  - `HudCard` là thẻ bấm được dùng cho các nút góc trên trái (do `SectPeaks` tạo). `UiKit` chứa màu và các hình bo góc, vòng tròn vẽ bằng code.

Kiến trúc thành trì cũ (mô hình FBX, `FortressProjection`, `SectFortressSetup`, `fortress.py`) được chuyển sang `Logs/LuuTru_ThanhTriCu_20261209`.

Thư mục `Tools/Blender/References` còn giữ ảnh **Leafy Grass** của Charlotte Baglioni (CC0, [Poly Haven](https://polyhaven.com/a/leafy_grass)) và hai model **Chinese Teahouse**, **Stilt House** của Vinish.dev ([nguồn](https://vinish.dev/free-3d-models/chinese-buildings), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)). Map hiện tại không dùng các tệp này.

Texture ảnh chụp của thế giới mở (đất, cỏ, đá, tuyết, cát, gỗ, vỏ cây, rơm, vải) lấy từ [Poly Haven](https://polyhaven.com), giấy phép CC0. Danh sách mã texture nằm trong `Tools/Blender/tai_texture.py`.

## Thế giới mở (đang thử)

Kế hoạch đầy đủ ở [KE_HOACH_THE_GIOI.md](KE_HOACH_THE_GIOI.md). Quy hoạch tám vùng quanh tông môn đã duyệt ngày 16/12/2026. Cảnh của cả tám vùng đã dựng:

| Vùng | Hướng | Cảnh |
|---|---|---|
| **Tiên Phong Doanh** | tây nam | Doanh trại gỗ, chỗ xuất phát. |
| **Vạn Yêu Lâm** | tây | Rừng cổ thụ, đền cổ, phế tích, Rừng Sương Mù. |
| **Thần Thảo Cốc** | nam | Đồng hoa, ruộng linh mễ, vườn anh đào, nhà tranh, tổ ong. |
| **Bách Dược Sơn** | đông nam | Dược Các trên đồi, ruộng thuốc bậc thang, hồ sen, thác, rừng nấm khổng lồ. |
| **Linh Thạch Khoáng Động** | tây bắc | Mỏ lộ thiên, đường ray, xe goòng, cửa hầm, tinh thạch xanh. |
| **Huyền Tinh Sơn Mạch** | bắc | Núi tuyết, đình ngắm tuyết, cờ phướn, tinh thể tím. Tới giai đoạn 5 chỉ đi được dải núi tuyết phía bắc: lối đá từ trận môn Bắc lên sân lát quanh truyền tống trận, bãi Băng Linh có tinh thể băng, Băng Tinh Các phía tây, trạm nghỉ của tu sĩ phía đông. |
| **Huyết Thú Nguyên** | đông | Cao nguyên đất đỏ, Sa Nguyên, hẻm núi, xương thú khổng lồ, trạm thợ săn. |
| **Yêu Vương Điện** | đông bắc | Thành quỷ đá đen, điện ba tầng, núi lửa, vực dung nham, cầu có kết giới Trúc Cơ. |

Vùng mới đã có điểm hái và năm loài quái đầu tiên (Linh Thố, Độc Phong ở Thần Thảo Cốc; Thanh Lang, Độc Chu, Thụ Yêu ở Vạn Yêu Lâm), chưa có NPC, nhiệm vụ. Tông môn nối với thế giới qua Hộ Sơn Đại Trận (bên dưới).

- **Chơi thử:**
  1. Bấm Play ở `Assets/Scenes/ThanhHuyenTong.unity` hay `TheGioi.unity` đều bắt đầu ở tông môn, cạnh Cổng Tạp Dịch (đang mở scene thế giới thì tự chuyển về tông môn). Đi ra một cổng của tông môn: màn hình đen trong khi các vùng quanh chỗ tới được nạp, rồi hiện ngay, nhân vật đã đứng trên đường ngoài trận môn (lên núi cao như Huyền Tinh cũng không trượt, không bị nền che). Bản build thử có `TheGioi` đứng đầu (bước 8) thì bắt đầu trên truyền tống trận giữa doanh trại Tiên Phong Doanh.
  2. Ở Tiên Phong Doanh, đi ra cổng bắc doanh trại lên Vạn Yêu Lâm, hoặc ra cổng nam rồi rẽ đông qua cầu gỗ sang Thần Thảo Cốc. Bước sang vùng khác thì giữa trên màn hình hiện tên vùng.
  3. Phím **F3** bật bảng đo: vùng nào đã nạp, cách lõi và cách ô nền bao xa, thời gian nạp, khung hình dài nhất lúc nạp và bộ nhớ ảnh. Console cũng ghi một dòng `[Thế giới]` mỗi lần nạp, dỡ.
  4. Hàng cột đá nối dây bùa là **kết giới** của tông môn (Hộ Sơn Đại Trận): đứng ở bên kia thì camera thấy chỗ của tông môn (scene thế giới không có nền tông môn), nên không đi qua được.
  5. Mỗi đường đi vào kết giới có một **trận môn** (quầng sáng và màn sáng trên đường). Đi thẳng vào trận môn thì màn hình đen ngay, nạp xong thì hiện ngay với nhân vật đã đứng ở cổng của Thanh Huyền Tông (không mờ dần); đi dọc mép thì không sao. Mỗi nơi đến có một con đường riêng ngoài tường tông môn, đi đường nào thì về đúng đường đó:

     | Đường ngoài tông môn | Tới |
     |---|---|
     | Cổng tây | Vạn Yêu Lâm |
     | Cổng Tạp Dịch, đi thẳng | Thần Thảo Cốc · Đồng Linh Thảo |
     | Cổng Tạp Dịch, nhánh rẽ phải | Thần Thảo Cốc · bờ đông, bên phải cầu gỗ |
     | Cổng đông, ngả bắc (lên) | Huyết Thú Nguyên · cầu đá, kết giới Trúc Cơ (truyền tống trận thứ hai) |
     | Cổng đông, ngả giữa (thẳng) | Huyết Thú Nguyên · Sa Nguyên Huyết Thú |
     | Cổng đông, ngả nam (xuống) | Bách Dược Sơn · cầu gỗ Suối Dược |
     | Cổng hậu sơn (sau Sân Triệu Tập) | Huyền Tinh Sơn Mạch |

     Đầu mỗi đường có màn sáng và biển ghi nơi đến. Đứng ở ngã rẽ mà đầu đường nằm ngoài khung hình thì biển nằm ở mép màn hình, mũi nhọn chỉ về phía đó. Bản đồ M có vòng vàng ở mỗi cổng, trận môn, ghi nơi nó dẫn tới.
  6. **Bản đồ:** bản đồ góc trên phải hiện một khung quanh nhân vật và tên vùng đang đứng. Bấm **M** mở bản đồ cả thế giới (tông môn ở giữa). Chỗ chưa đi qua bị sương mờ phủ; đi tới đâu sương tan tới đó, lưu vào tệp lưu. Tên vùng luôn hiện, địa danh hiện khi đã tới gần.
  7. **Truyền tống trận:** mỗi vùng có một trận (Huyết Thú Nguyên có hai). Trận chưa kích hoạt có vòng mờ; đứng lên trận một lần thì trận sáng lên, giữa trên màn hình báo **Kích hoạt truyền tống trận**. Trên bản đồ M, trận đã kích hoạt có số: bấm vào vòng sáng hoặc phím số để dịch chuyển (màn đen ngay, hiện ngay ở trận). Trận đã thấy mà chưa kích hoạt hiện vòng xám.
  8. Số đo trong Play mode chỉ để tham khảo: hãy đo lại trong bản build (**File → Build Profiles**, thêm `TheGioi` lên đầu danh sách scene khi build thử).
- **Dựng lại các vùng** (lệnh `all` render mọi ô; 100 ô ở 128 mẫu mất khoảng 16 giờ trên RTX 3050, chừng 9–10 phút mỗi ô đủ sáu lớp):

  `blender -b --factory-startup -P Tools/Blender/the_gioi.py -- all <thư mục> 128`

  - Trước lần render đầu, tải texture ảnh chụp (16 bộ, khoảng 35 MB, CC0 của [Poly Haven](https://polyhaven.com), không commit): `"C:/Program Files/Blender Foundation/Blender 5.3/5.3/python/bin/python.exe" Tools/Blender/tai_texture.py`. Thiếu texture thì `the_gioi.py` dừng và nhắc chạy lệnh này.

  - Lệnh in kết quả kiểm tra đường đi (`tới …: được`) và ghi `_walk.png`: xám tới được, đỏ chặn, xanh đi được mà không tới được, cam là dải kết giới.
  - Lệnh trên ra ảnh chân thật, dùng để soát đường đi và chỗ nhân vật bị che. Game dùng **ô nền pixel** vẽ từ cùng cảnh đó (24 điểm mỗi mét, khoảng một tiếng cả thế giới):
    1. `node Tools/WorldNature.mjs <thư mục cây>`
    2. `blender -b --factory-startup -P Tools/Blender/the_gioi_lop.py -- <thư mục lớp thô>` (khoảng 50 phút, 11 GB; dừng giữa chừng thì thêm `--tiep`)
    3. `"C:/Program Files/Blender Foundation/Blender 5.3/5.3/python/bin/python.exe" Tools/Blender/pixel_canh.py <thư mục lớp thô> <thư mục cây> <thư mục ra> --luong=6` (khoảng 10 phút), rồi `… pixel_canh.py che <thư mục ra> Assets/Art/TheGioi`
  - Chép từ thư mục của `the_gioi.py`: `TheGioi.json`, `<vùng>_Height.bytes`, `<vùng>_Shade.bytes`; từ thư mục của `pixel_canh.py`: `<vùng>.json`, `<vùng>_Cover.bytes` và `Tiles/*.png`, vào `Assets/Art/TheGioi/`. Rồi chọn **Tools → Phàm Nhân Vấn Đạo → Dựng thế giới mở (các vùng)**.
  - Menu dựng `TheGioi.unity` (chép nhân vật, camera, ngày đêm từ tông môn), một scene cho mỗi vùng trong `Assets/Scenes/TheGioi/`, xoá scene vùng cũ không còn dùng, và thêm các scene vào Build Settings (`ChonCheDo` vẫn đứng đầu, tông môn ngay sau).
  - Trước khi render ô, chạy `data <thư mục>` (khoảng 1 phút, soát đường đi) và `preview <thư mục>` (khoảng 2 phút, ảnh góc nhìn trong game của mỗi vùng ở 1/8 độ phân giải).
  - Dừng giữa chừng được: ô đã render giữ nguyên, chạy lại cùng lệnh thêm `--tiep` thì chỉ render ô, lớp còn thiếu (cảnh không được sửa gì trong lúc đó).
  - `tiles <vùng> <thư mục> 32 A,D,O,B,L,M --only=-1_-3` render lại vài ô (nhiều vùng một lần: `tien_phong_doanh,van_yeu`, cảnh chỉ dựng một lần), `cover <vùng> <thư mục vùng>` ghép lại bản đồ che.
  - Bản đồ M là tranh pixel `Assets/Art/TheGioi/TheGioi_Map.png`. Vẽ lại khi đổi cảnh, phần tông môn ở giữa lấy từ `SectPlan.png`:
    1. `blender -b --factory-startup -P Tools/Blender/the_gioi_lop.py -- <thư mục lớp> --ban-do` (khoảng 2 phút)
    2. `"C:/Program Files/Blender Foundation/Blender 5.3/5.3/python/bin/python.exe" Tools/Blender/ban_do_pixel.py <thư mục lớp> Assets/Art/TheGioi/TheGioi_Map.png` (khoảng 10 giây)
- **Cách chia vùng:**
  - Cả thế giới dùng chung một lưới ô nền 32×32, cùng gốc với ô của tông môn. Bảng vùng ở `Tools/Blender/the_gioi_layout.py`: mã vùng, số vùng (1–15), tệp bố cục. Ranh giới vùng (đa giác mặt bằng) lấy trong `quy_hoach.py`.
  - Ô nền không khai báo tay: ô nào camera thấy được từ chỗ đi tới được thì phải có, và thuộc vùng có nhiều mặt đất trong ô nhất. Thêm, bớt công trình có thể làm đổi danh sách ô (xem dòng `ô nền` trong log).
  - Mọi vùng dựng chung một cảnh Blender, nên mép vùng khớp nhau từng điểm ảnh.
  - Số hiệu vật che của mỗi vùng nằm trong dải riêng: số vùng × 4096 + số thứ tự. Thêm, bớt vật ở vùng này không làm lệch số hiệu vùng khác.
  - Camera không bao giờ được thấy ô của tông môn (scene thế giới không có nền tông môn): chỗ nào đứng đó mà thấy thì không cho đi, mép chỗ đi được ở đó dựng kết giới.
- **Quy hoạch tám vùng:**
  - `Tools/Blender/quy_hoach.py`: tông môn ở giữa, tám vùng bao quanh, bốn cửa ra (nam, tây, đông, hậu sơn). Tệp gồm ranh giới vùng, địa hình, sông, đường, cầu, công trình, bãi quái, điểm hái, truyền tống trận. Cảnh thật của từng vùng dùng lại địa hình và các danh sách này.
  - Ảnh nhìn từ trên xuống (toàn cảnh và từng vùng, khoảng 2 phút): `blender -b --factory-startup -P Tools/Blender/ban_do.py -- all <thư mục>`.
- **Code:**
  - `WorldStreamer` (`Assets/Scripts/World`): nạp scene vùng khi nhân vật cách lõi vùng dưới 50 m hoặc khi trên màn hình cách một ô nền của vùng dưới 40, dỡ khi xa quá cả 80 m và 56; hiện tên vùng, bảng đo F3.
  - `WorldGround`: độ cao, nắng hỏi đúng vùng chứa điểm đó. `TongMonView` và mọi thứ đứng vào cảnh (NPC, điểm hái, truyền tống trận) đều đi qua đây, nên chạy được cả ở tông môn lẫn thế giới.
  - `WorldLook`: phần dùng chung của mọi nền đang nạp (biến shader toàn cục, bảng mờ vật che chung).
  - `TongMonBackdrop` dùng cho cả tông môn lẫn từng vùng; mỗi vùng thêm lõi mặt bằng (`core`, đa giác, xem `PlanPolygon`).
  - Menu dựng ở `Assets/Scripts/Editor/TheGioiSetup.cs`.

## Phạm vi

- **Giai đoạn A** — Project dùng chung, scene thử, mẫu dữ liệu và tiêu chí bàn giao trong [kế hoạch khởi động](PLANNING.md).
- **Giai đoạn B** — WASD, camera, va chạm, phím E để tương tác NPC và cổng sang tông môn. Hành trình thử bắt đầu ở Thanh Vân Thôn.
- **Lát cắt đầu tiên** — Một nhiệm vụ tạp dịch, nhận thưởng, tu luyện, đột phá, một trận chiến và lưu/tải. Demo đầy đủ sẽ mở rộng đến lần lịch luyện đầu tiên theo GDD.

## Làm việc với Git

Giữ `main` cho bản ổn định, tích hợp vào `develop`, tách `feature/<ma-viec>-<ten>` khi làm từng việc. Commit cả `.meta` cùng asset. Cả nhóm thống nhất người chỉnh sửa từng scene hoặc prefab để tránh xung đột. Khi review, mở thử project và kiểm tra Console trước khi hợp nhất.
