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
3. Chép `TongMon.json`, `TongMon_Height.bytes`, `TongMon_Shade.bytes`, `TongMon_Cover.bytes` và `TongMon_Map.jpg` vào `Assets/Art/TongMon/`, rồi chép các ảnh `A_`, `B_`, `D_`, `O_`, `L_`, `M_` vào `Assets/Art/TongMon/Tiles/`. Không chép `_walk.png`.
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
  - Sổ **J** có nút **Nhiệm vụ phụ** ở đầu trang: danh sách việc đang làm, có thể nhận, đã xong, kèm mục tiêu, phần thưởng và nút **Tới chỗ…** (dịch chuyển tới như nhiệm vụ chính).
  - Nhận, sang bước mới hay xong việc đều có dòng báo giữa trên màn hình.
- **Ba nhiệm vụ mẫu:**

  | Asset | Người giao | Điều kiện | Mục tiêu | Thưởng |
  |---|---|---|---|---|
  | `Q01_AmTraGacCong` | Lão Bán Trà | Không có | Gặp Đệ Tử Gác Cổng, rồi về báo lão | 30 cống hiến, 10 tu vi |
  | `Q02_TiengDongRungTruc` | Quản Sự Phòng Xá | Đệ tử tạp dịch | Tới rừng trúc Hậu Sơn, rồi về báo | 60 cống hiến, 20 tu vi |
  | `Q03_HenOSanLuyenVo` | Sư Huynh Ngoại Môn | Xong Q01, Luyện Khí 1 | Đạt Luyện Khí 5, thắng Giáo tập ở khảo hạch Ngoại Môn, quay lại gặp | 100 cống hiến, 40 tu vi, 1 Khinh Thân Đan |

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

  - Mã đối thủ hiện có (trận cốt truyện): `giao_tap_ngoai_mon`, `trieu_vu`, `giao_dau_noi_mon`, `linh_ho_di_bien`.
  - **Phần thưởng:** cống hiến, tu vi (`PlayerState.cultivationXP`) và vật phẩm. Hiện chỉ trao được `khinh_than_dan`; mã khác chờ hệ thống vật phẩm (game ghi cảnh báo trong Console).
- **Code** nằm trong `Assets/Scripts/Quests`:
  - `QuestDefinition`: dữ liệu một nhiệm vụ.
  - `QuestBook`: đọc mọi nhiệm vụ trong `Resources/NhiemVu`, cho NPC giao việc, đẩy mục tiêu theo `GameEvents` và trao thưởng. Chạy ở mọi scene, nên thắng ở Sân thử chiêu cũng được tính.
  - `QuestTracker`: tự dựng trong tông môn, báo chỗ đứng cho mục tiêu `Reach`.
  - Tiến độ lưu trong `SaveGame.Current.quests` (`QuestLog`). Giao diện ở `GameHud.Quests.cs` và `SectPeaks.Quests.cs`.
- **Cốt truyện chính** vẫn là chuỗi `ChapterStep` trong `SectStory.cs`, chưa chuyển sang dữ liệu.

### Tu luyện và đột phá

- Mở `ThanhHuyenTong`, bấm **C** để nhập định. Khi đủ tu vi, bấm **Space** để vận khí. Gặp thiên kiếp thì đợi vạch trắng vào vùng xanh và nhấn **Space** một lần cho mỗi đạo sét. Xem [hướng dẫn tu luyện](HUONG_DAN_COT_TRUYEN.md#tu-luyện-và-thiên-kiếp).
- `PlayerState.cultivationXP` là tổng tu vi thu được từ tu luyện và nhiệm vụ. `cultivationSpent` chỉ tăng khi đột phá thành công. `FreeXP` là phần còn dùng được. Tệp lưu cũ có toàn bộ tu vi khả dụng.
- `Assets/Scripts/Core/Cultivation.cs` quy định các mốc và nhịp lôi kiếp. Menu **Tools → Phàm Nhân Vấn Đạo → Tự kiểm tra tu luyện** mô phỏng toàn bộ 31 lần đột phá trên nhân vật riêng.

### Lưu game

- **Tệp lưu:** toàn bộ tiến độ nằm trong một tệp `save0.json`:
  - Trên Windows, tệp ở `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Phàm Nhân Vấn Đạo\`.
  - Gồm người chơi (`PlayerState`: máu, linh lực, cảnh giới, tầng, tu vi, thân phận, túi đồ), cốt truyện, sư môn và nhiệm vụ phụ.
  - Game tự lưu mỗi khi tiến độ đổi.
- **Bản sao lưu:** mỗi lần ghi, bản trước được giữ ở `save0.json.bak`. Nếu tệp chính hỏng, game dùng bản sao lưu và đổi tên tệp hỏng thành `save0.json.hong`.
- **Tiến độ cũ:** lần đầu chạy bản này, tiến độ cũ lưu trong PlayerPrefs được chuyển sang tệp.
- **Menu Tools → Phàm Nhân Vấn Đạo → Lưu game:**
  - **Mở thư mục lưu.**
  - **Xoá bản lưu (chơi lại từ đầu).**
  - **Tự kiểm tra lưu game:** chạy thử ghi, đọc (cả tiến độ nhiệm vụ), tệp hỏng và chuyển tiến độ cũ trong một thư mục tạm.
- **Code:** nằm trong `Assets/Scripts/Core`.
  - `SaveGame.Current` là bản đang chơi. Sửa dữ liệu xong thì gọi `SaveGame.Save()`.
  - Dữ liệu mới cần lưu thì thêm trường vào `SaveData` hoặc `PlayerState`. Không dùng PlayerPrefs riêng.
  - Sự kiện chung nằm trong `GameEvents`: `RealmChanged` khi cảnh giới tăng, `EnemyDefeated` khi thắng một trận, `QuestStarted`, `QuestAdvanced` và `QuestCompleted` cho nhiệm vụ phụ.

### Giao diện trong game

- **Góc trên trái:** thẻ **Nhiệm vụ** (J) đang làm, thẻ **Sổ bái sư** (P), thẻ **Túi trữ vật** (Tab) và nút quyển sách **Hướng dẫn** (H). Bấm thẻ hoặc phím ghi ở góc thẻ để mở.
- **Bảng hướng dẫn:** liệt kê mọi phím (đi lại, khinh công, nhảy, ngự kiếm, đâm kiếm, tương tác, bản đồ, ngày đêm, phóng to). Mở bằng **H** hoặc nút quyển sách, đóng bằng **H**, **Esc** hay nút ×. Bảng không khoá nhân vật và tự đóng khi mở túi đồ, sổ, bản đồ hay hội thoại.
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
  - Ở tông môn khí huyết tự hồi 1 điểm mỗi giây.
  - Luyện chiêu tự do vẫn như sân tập: đầy 100, R làm mới.
- **Menu Tools → Phàm Nhân Vấn Đạo → Đưa Thanh Huyền Tông lên đầu bản build:** bản build mở vào tông môn thay vì `Prototype`.
- **Code:** nằm trong `Assets/Scripts/UI`.
  - `GameHud` (thanh trạng thái, bảng hướng dẫn, khung nhiệm vụ phụ, dấu trên đầu NPC) tự dựng mỗi khi scene tông môn nạp xong, không cần đặt vào scene hay chạy lại menu dựng scene.
  - `HudCard` là thẻ bấm được dùng cho các nút góc trên trái (do `SectPeaks` tạo). `UiKit` chứa màu và các hình bo góc, vòng tròn vẽ bằng code.

Kiến trúc thành trì cũ (mô hình FBX, `FortressProjection`, `SectFortressSetup`, `fortress.py`) được chuyển sang `Logs/LuuTru_ThanhTriCu_20261209`.

Thư mục `Tools/Blender/References` còn giữ ảnh **Leafy Grass** của Charlotte Baglioni (CC0, [Poly Haven](https://polyhaven.com/a/leafy_grass)) và hai model **Chinese Teahouse**, **Stilt House** của Vinish.dev ([nguồn](https://vinish.dev/free-3d-models/chinese-buildings), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)). Map hiện tại không dùng các tệp này.

## Phạm vi

- **Giai đoạn A** — Project dùng chung, scene thử, mẫu dữ liệu và tiêu chí bàn giao trong [kế hoạch khởi động](PLANNING.md).
- **Giai đoạn B** — WASD, camera, va chạm, phím E để tương tác NPC và cổng sang tông môn. Hành trình thử bắt đầu ở Thanh Vân Thôn.
- **Lát cắt đầu tiên** — Một nhiệm vụ tạp dịch, nhận thưởng, tu luyện, đột phá, một trận chiến và lưu/tải. Demo đầy đủ sẽ mở rộng đến lần lịch luyện đầu tiên theo GDD.

## Làm việc với Git

Giữ `main` cho bản ổn định, tích hợp vào `develop`, tách `feature/<ma-viec>-<ten>` khi làm từng việc. Commit cả `.meta` cùng asset. Cả nhóm thống nhất người chỉnh sửa từng scene hoặc prefab để tránh xung đột. Khi review, mở thử project và kiểm tra Console trước khi hợp nhất.
