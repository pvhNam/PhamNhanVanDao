# CLAUDE.md

Hướng dẫn cho Claude Code (và người mới vào nhóm) khi làm việc trong repo này.

- Cách mở project, cách chơi và lệnh dựng map đầy đủ: [README.md](README.md).
- Hợp đồng dữ liệu dự kiến (`PlayerState`, `ItemDefinition`, `QuestDefinition`…) và việc theo vai trò: [PLANNING.md](PLANNING.md).

## Dự án

Phàm Nhân Vấn Đạo là game nhập vai tu tiên 2D góc nhìn từ trên xuống trên Windows.

- **Định hướng:**
  - Trước hết làm xong và chơi thử phần lõi chơi đơn: nhiệm vụ, nhận vật phẩm, tương tác.
  - Sau đó chuyển sang thế giới online: nhiều người vào cùng lúc và nhìn thấy nhau, dùng **Netcode for GameObjects** (gói chính chủ của Unity, cài khi tới bước đó và hỏi người dùng trước).
  - Vì vậy code mới tránh những thứ chỉ đúng khi chơi đơn: không dừng `Time.timeScale`, không làm menu "chơi mới" hay tạm dừng cả thế giới.

- **Công nghệ:**
  - Unity **6000.5.4f1**, URP 2D, Input System, Physics2D.
  - Không dùng package bên thứ ba.
- **Scene:**
  - `Assets/Scenes/ThanhHuyenTong.unity` là tông môn, scene chính.
  - `TheGioi.unity` là scene gốc của thế giới mở (đã dựng cảnh cả tám vùng, có điểm hái, bầy Thanh Lang, hai ổ Độc Chu và tinh anh Thụ Yêu ở Vạn Yêu Lâm, Linh Thố và bầy Độc Phong ở Thần Thảo Cốc, chưa có NPC, nhiệm vụ ở vùng mới). Mỗi vùng là một scene trong `Assets/Scenes/TheGioi/`, nạp thêm khi tới gần.
  - `Prototype.unity` là sân thử ban đầu.
- **Bản đồ tông môn:**
  - Render sẵn bằng Blender 5.3 (`C:/Program Files/Blender Foundation/Blender 5.3/blender.exe`).
  - Unity chỉ ghép ảnh nền theo ô. Nhân vật đi trên dữ liệu độ cao và va chạm xuất kèm.
  - Vì vậy, **mọi thay đổi về cảnh đều bắt đầu từ script Blender**, không sửa trong Unity.

## Quy tắc bắt buộc

- **Ngôn ngữ:** trả lời người dùng bằng tiếng Việt.
- **Unity do người dùng tự chạy:**
  - Không đóng Unity, không chạy Unity ở chế độ batchmode.
  - Khi cần chạy menu editor, đưa các bước menu để người dùng tự làm.
- **Blender:**
  - Được chạy headless (`-b --factory-startup`).
  - Không lưu `.blend` vào repo.
- **Cài đặt và tải về:** không tự cài package Unity hay pip, không tải gì về khi chưa hỏi.
- **Git:** chỉ commit hay push khi người dùng bảo.
- **`Logs/Editor.log` chứa mã truy cập:**
  - Chỉ lọc dòng lỗi, ví dụ `grep -n "error CS\|Exception" Logs/Editor.log`.
  - Không in nguyên tệp hay đoạn lớn.
- **Không commit:**
  - `Assembly-CSharp*.csproj` và `*.sln`: Unity tự sinh, vẫn đang được theo dõi dù có trong `.gitignore`.
  - `ProjectSettings/ShaderGraphSettings.asset`: Unity tự ghi lại.
  - `Assets/Settings/Renderer2D.asset` khi tệp này chỉ đổi kiểu xuống dòng.
- **Xuống dòng:** bản làm việc dùng CRLF (`core.autocrlf=true`). Khi sửa tệp bằng script, giữ nguyên CRLF.

## Bản đồ thư mục

| Đường dẫn | Nội dung |
|---|---|
| `Assets/Scripts/Core` | Lưu game chung (`SaveGame`, `SaveData`), trạng thái người chơi (`PlayerState`), túi vật phẩm (`Inventory`), tiến độ nhiệm vụ (`QuestLog`), trạng thái thế giới (`WorldState`, giờ mọc lại điểm hái) và sự kiện chung (`GameEvents`). Namespace `PhamNhanVanDao.Core`. |
| `Assets/Scripts/Player` | Điều khiển nhân vật (`PlayerController`), hoạt ảnh sprite, vệt khinh công, nhân vật bị đánh và ngất (`HeroHealth`). Namespace `PhamNhanVanDao.Player`. |
| `Assets/Scripts/World` | Nền tông môn (`TongMonBackdrop` cùng shader `Assets/Art/TongMon/TongMonBackdrop.shader`, `TongMonView`, `TongMonNight`). Thế giới mở: `WorldStreamer` (nạp, dỡ vùng), `WorldGround` (độ cao hỏi đúng vùng), `WorldLook` (phần chung của các nền đang nạp, bảng mờ vật che), `WorldMap` (bản đồ M của thế giới: sương mờ chỗ chưa đi, trận đã kích hoạt). Ngoài ra: làm mờ vật che, ngày đêm, minimap và bản đồ lớn, truyền tống trận, cổng chuyển cảnh (`CongChuyenCanh`), biển chỉ đường (`BienChiDuong`), cảnh động (`SectAmbience`). Namespace `PhamNhanVanDao.World`. |
| `Assets/Scripts/UI` | Giao diện trong game: `GameHud` (thanh trạng thái, bảng hướng dẫn phím H, khung nhiệm vụ phụ, dấu ! ? trên đầu NPC; tự dựng khi scene tông môn nạp xong), `HudCard` (thẻ nút góc trên trái), `UiKit` (màu, hình bo góc vẽ bằng code). Namespace `PhamNhanVanDao.UI`. |
| `Assets/Scripts/Interaction` | Phím E: `Interactable`, `PlayerInteractor`, `Npc`, `DialogueBox`, `DialogueData`. Namespace `PhamNhanVanDao.Interaction`. |
| `Assets/Scripts/Items` | Vật phẩm: `ItemDefinition` (dữ liệu), `ItemBook` (danh mục, nhận, dùng, nộp vật phẩm). Điểm hái: `GatherDefinition` (dữ liệu), `GatherSpawner` (dựng khi scene nạp), `GatherNode` (giữ E để hái). Namespace `PhamNhanVanDao.Items`. |
| `Assets/Scripts/Enemies` | Quái ngoài thế giới: `EnemyDefinition` (dữ liệu một loài và các bầy), `EnemySpawner` (dựng khi scene vùng nạp), `EnemyPack` (cả bầy: báo động, chia chỗ vây, lượt cắn), `Enemy` (một con: hành vi, nhận đòn, rơi đồ) cùng `Enemy.Look.cs` (hình), `Enemy.Perch.cs` (nấp trên cây, thả tơ), `Enemy.Venom.cs` (phun nọc), `Enemy.Roots.cs` (tinh anh: giả làm cây, gọi rễ), `Enemy.Flee.cs` (loài hiền: bỏ chạy, chui hang), `Enemy.Flight.cs` (loài bay: lượn, bổ xuống chích), `EnemySheet` (đọc tấm sprite), `HitInfo` (một cú đánh). Chỗ nối với chiêu thức là `Assets/Scripts/World/SectCombat.Foes.cs`. Namespace `PhamNhanVanDao.Enemies`. |
| `Assets/Scripts/Quests` | Nhiệm vụ phụ: `QuestDefinition` (dữ liệu), `QuestBook` (giao việc, đẩy mục tiêu, trao thưởng), `QuestTracker` (mục tiêu tới nơi). Namespace `PhamNhanVanDao.Quests`. |
| `Assets/Scripts/Editor` | Menu dựng scene: `TongMonSetup` (Dựng Thanh Huyền Tông 3D), `NpcSetup` (Đặt lại NPC), `TongMonImport` (kiểu nhập ảnh ô). Ngoài ra `SaveGameMenu` (Lưu game), `BuildOrderMenu` (Sắp thứ tự scene bản build: `ChonCheDo` đứng đầu, Thanh Huyền Tông ngay sau) và `TheGioiSetup` (Dựng thế giới mở). Namespace `PhamNhanVanDao.EditorTools`. |
| `Assets/Art/TongMon` | **Tệp sinh ra** từ `tong_mon.py`, không sửa tay: `TongMon.json`, các tệp `*.bytes`, `TongMon_Map.jpg` và `Tiles/<lớp>_<hàng>_<cột>`. Ảnh màu `A_`, `B_` đã qua `phong_cach.py`; ô gốc vừa render giữ ở `Logs/TongMon_Goc/Tiles`. |
| `Assets/Art/TheGioi` | **Tệp sinh ra**, không sửa tay: `TheGioi.json` và mỗi vùng một thư mục `<mã vùng>/` (json, `*.bytes` từ `the_gioi.py`; ảnh ô trong `Tiles/` và `<vùng>_Cover.bytes` từ `pixel_canh.py`). Ô nền là tranh pixel từ 24/12/2026: 768 x 768, 24 điểm mỗi mét. Ảnh chân thật cũ giữ ở `Logs/LuuTru_TheGioiChanThat_20261224` trên máy người làm. Riêng `TheGioiPixel.shader`, `TheGioiPixel.hlsl` viết tay: shader nền của các vùng (tông môn dùng `TongMonBackdrop.shader`). |
| `Assets/Art/Sect3D` | Sprite render từ Blender. `NPC/` render từ `nhan_vat_ninji.py`. `Ninji3D/` là nhân vật chính. Các vật lẻ render từ `sect_assets.py`. |
| `Assets/Art/DiemHai` | Hình điểm hái ngoài thế giới mở (`<Tên>.png` lúc hái được, `<Tên>_Can.png` lúc đã hái), **sinh ra** từ `diem_hai.py` rồi `pixel.py`, không sửa tay. |
| `Assets/Art/Quai` | Sprite quái (`<Tên>.png` là tấm ảnh mọi động tác, tám hướng; `<Tên>.json` là chỗ và tâm xoay từng khung), **sinh ra** từ `quai_dong.py --pixel` rồi `pixel.py`, không sửa tay. |
| `Assets/Art/VatPham` | Biểu tượng vật phẩm 256 x 256 nền trong (`<mã vật phẩm>.png`, 64 x 64 điểm vẽ), **sinh ra** từ `pixel.py`, không sửa tay. |
| `Assets/Data/HoiThoai` | Lời thoại NPC (asset `DialogueData`), sửa trong Inspector. |
| `Assets/Data/Resources/NhiemVu` | Nhiệm vụ phụ (asset `QuestDefinition`), sửa trong Inspector. Tên asset quyết định thứ tự. |
| `Assets/Data/Resources/VatPham` | Vật phẩm (asset `ItemDefinition`), sửa trong Inspector. Tên asset quyết định thứ tự trong túi. |
| `Assets/Data/Resources/DiemHai` | Điểm hái (asset `GatherDefinition`): mỗi asset một loại trong một scene (tông môn hoặc `Vung_<mã>`), kèm danh sách chỗ đặt. Sửa trong Inspector. |
| `Assets/Data/Resources/Quai` | Quái (asset `EnemyDefinition`): chỉ số, cách đánh, đồ rơi, hình, các bầy và ổ của từng con. Sửa trong Inspector. |
| `Tools/Blender` | Xem bảng script Blender ngay dưới. |
| `Logs/` (bị ignore) | Log Unity và các bản lưu trữ cũ `LuuTru_*` (thành trì cũ, bản đồ sprite cũ). |

Script trong `Tools/Blender`:

| Script | Vai trò |
|---|---|
| `tong_mon.py` | Ráp cảnh tông môn và xuất cho Unity. |
| `tong_mon_layout.py` | Bố cục tông môn. |
| `tong_mon_parts.py` | Các bộ phận của cảnh. |
| `tam_quan.py` | Cổng Tam Quan ở Cổng Tạp Dịch (Hoài Nam). |
| `tong_mon_walls.py` | Lưới tường cho nhảy đôi và ngự kiếm vượt tường (`WallCrossing`): `data` xuất kèm `TongMon_Walls.bytes`, phải khớp lưới dữ liệu đi lại (menu dựng tông môn báo lỗi nếu lệch). Thế giới mở chưa có lưới tường: ở đó nhảy, bay như thường. |
| `sect_kit.py`, `sect_assets.py` | Bộ kit chung, nhà cửa và đồ vật. |
| `nhan_vat_ninji.py` | Nhân vật chính và NPC. |
| `cuu_tang_thap.py` | Cửu Tầng Tháp. |
| `the_gioi.py` | Thế giới mở: dựng cảnh các vùng và xuất cho Unity theo từng vùng (`data`, `preview`, `tiles`, `cover`, `all`), ảnh chân thật nhìn từ trên xuống để xem (`map`, game không dùng). Dùng lại hàm render của `tong_mon.py`. |
| `the_gioi_layout.py` | Bảng vùng: mã, số vùng, tệp bố cục; lưới ô chung, khung nhìn xa nhất của camera. |
| `the_gioi_soat.py` | Soát đi lại trên ảnh đã render (`the_gioi.py -- soat <thư mục>`): chỗ nhân vật bị che, cột va chạm ẩn, đường bị chặn, khe hẹp hơn chân, chỗ bị tách. Ghi `_soat/bao_cao.md` và ảnh soi từng cụm. |
| `the_gioi_dat.py` | Đất của thế giới: địa hình, sông, cây cỏ đá theo `quy_hoach.py`, đi lại, chia ô nền theo tầm nhìn, kết giới. |
| `kit_the_gioi.py` | Kit vật của thế giới: lều, tháp canh, tường cọc, cổng trại, lửa trại, linh thạch trụ, bia, cột kết giới, phế tích, nền đá có bậc, cầu gỗ, tường đá kè bờ nước. Đồ trong trại (giá binh khí, bia tập bắn, xe kéo, giếng, đuốc, bàn ăn, rơm, giá phơi, bảng cáo thị), đường và sân lát đá, sân cát. Dương xỉ, nấm (có loại phát sáng), rêu, đá vỡ, cổng đá đổ, dây leo. |
| `kit_vung.py` | Kit riêng của sáu vùng sau: nấm khổng lồ, cây khô, khóm hoa, bù nhìn, luống thuốc, lò đan; đường ray, xe goòng, cửa hầm mỏ, tinh thể; đình nghỉ, cờ phướn; xương thú, đá đỏ; tường thành, tháp, điện, tượng của thành quỷ, kết giới Trúc Cơ, dung nham. |
| `vung_*.py` | Bố cục từng vùng (hàm `build(D)`, danh sách `PLACES` chỗ phải tới được): `vung_tien_phong`, `vung_van_yeu`, `vung_than_thao`, `vung_bach_duoc`, `vung_linh_thach`, `vung_huyen_tinh`, `vung_huyet_thu`, `vung_yeu_vuong`. |
| `the_gioi_anh.py` | Texture ảnh chụp CC0 cho chất liệu của thế giới: mặt đất (cỏ, đất, đá, tuyết, cát, tro, đất đỏ) và vật (gỗ, đá, vỏ cây, rơm, vải) chọn theo tên chất liệu. Chỉ áp vào cảnh thế giới, không đụng chất liệu dùng chung với tông môn. |
| `tai_texture.py` | Tải texture CC0 từ Poly Haven vào `Tools/Blender/texture/` (bị ignore, khoảng 35 MB). Chạy một lần trước khi render thế giới. |
| `quy_hoach.py` | Quy hoạch tám vùng (duyệt 16/12/2026): ranh giới, địa hình, sông, đường, công trình, bãi quái, điểm hái. Chỉ có dữ liệu và numpy. |
| `phong_cach.py` | Hậu kỳ màu "tươi sáng mà vẫn thật" (chọn 22/12/2026): chỉnh màu `A_`, `B_` từ ô gốc vừa render (nâng vùng tối, cỏ lá xanh tươi, nước trong, rõ nét thêm chút), không làm mờ hay đổi nét vẽ. `D_`, `O_`, `L_`, `M_` không đổi. Ảnh bản đồ M đổi màu ngay lúc `tong_mon.py data`, `the_gioi.py map` xuất (`map_style`). |
| `ban_do.py` | Render ảnh quy hoạch nhìn từ trên xuống (toàn cảnh và từng vùng) từ `quy_hoach.py`, in ước tính số ô nền. |
| `quai_kit.py`, `quai_vat.py` | Bộ dựng model mẫu (khối mềm, vảy, lông, tinh thể, chất liệu) và script render từng con, từng món đủ hướng. `--bo=vat_pham` để render vật phẩm. |
| `quai_loai.py`, `quai_ban_ve.py` | Model mẫu các loài quái ngoài tông môn và script ghép bản vẽ (ra `Logs/Quai_Mau`). Mẫu để dựng model, chưa phải model dùng trong game. |
| `quai_dong.py` | Làm quái cử động: gắn xương vào model của `quai_loai.py`, dựng động tác (đứng, đi, chạy, cắn, trúng đòn, chết), render tám hướng và xếp thành một tấm sprite cho game. Hiện có Thanh Lang, Độc Chu (xương, động tác ở `quai_nhen.py`) Thụ Yêu (ở `quai_cay.py`), Linh Thố (ở `quai_tho.py`) và Độc Phong (ở `quai_ong.py`). Bản pixel khoảng 20 giây mỗi dáng, render không khử nhiễu (một điểm vẽ gộp 16 điểm render; khử nhiễu từng chiếm bốn phần năm thời gian). Động tác chỉ cần một hướng thì khai báo ở `mot`; dáng có `quay_lung` thì ba hướng quay lưng dùng dáng riêng đó. Xem thử nhanh: `-- <thư mục> --dong=chay,can --huong=2,1 --nhap`. |
| `quai_nhen.py` | Bộ xương và động tác của Độc Chu, `quai_dong.py` gọi: tám chân ba khớp đặt bằng IK, thêm hai động tác `phun` và `roi` (treo tơ, chạm đất). |
| `quai_cay.py` | Bộ xương và động tác của Thụ Yêu, `quai_dong.py` gọi: thân hai khúc, tay ba khớp, chín rễ bò, tán lá rung bốn chùm; `can` là giáng hai tay, `phun` là cắm tay gọi rễ, `cay` và `thuc` là giả làm cây và hiện nguyên hình, `re` là chùm rễ nhọn đâm lên. |
| `quai_tho.py` | Bộ xương và động tác của Linh Thố, `quai_dong.py` gọi: thân hai khúc, hai tai, mầm linh thảo, bốn chân co giãn; `di`, `chay` là một cú nhảy tám khung, thêm `an` (gặm cỏ) và `ngong` (chồm lên ngó). |
| `quai_ong.py` | Bộ xương và động tác của Độc Phong, `quai_dong.py` gọi: bụng ba khúc mang ngòi, bốn cánh, sáu chân. `dung`, `chay` là vòng vỗ cánh; `can`, `trung` mỗi dáng hai khung liền nhau (cánh giơ, cánh hạ), game lật qua lật lại. |
| `pixel.py` | Đổi ảnh render của quái, vật phẩm, điểm hái sang tranh pixel. Game dùng bản pixel từ 23/12/2026 (cảnh tám vùng ngoài tông môn cũng là pixel từ 24/12/2026, xem `pixel_canh.py`). Hình chân thật cũ giữ ở `Logs/LuuTru_HinhThat_20261223` trên máy người làm, không có trong git. Lấy ảnh render có sẵn, thêm nét trong theo độ sâu: `quai_vat.py -- <thư mục render> net [--bo=vat_pham] --px=<cỡ cũ>` rồi `pixel.py vat_pham`/`quai`. Sói cử động: `quai_dong.py -- <thư mục> --pixel` (khoảng 10 phút) rồi `pixel.py quai_dong`. Hình ra giữ cỡ ảnh, tâm xoay cũ nên chép đè được, giữ nguyên `.meta`. Chạy bằng python của Blender (`<Blender>/5.3/python/bin/python.exe`). |
| `the_gioi_lop.py` | Bước 2 của cảnh pixel: dựng lại cảnh thế giới y như `the_gioi.py` rồi xuất lớp thô mỗi ô (màu, nắng, hướng mặt, độ sâu, chất liệu, vật, số hiệu, loại đất) và `canh.json` (danh sách cây đá, đèn, nhà). `-- <thư mục lớp thô> [--only=<ô>] [--tiep]`, khoảng 12 giây mỗi ô mỗi lớp A/B, cả thế giới khoảng 50 phút, 11 GB. |
| `pixel_canh.py` | Bước 3 của cảnh pixel: vẽ ô `A_ B_ D_ O_ L_ M_` từ lớp thô và bộ cây đá vẽ sẵn (`Tools/WorldNature.mjs`), khoảng 10 phút cả thế giới; `che` ghép bản đồ che. Chạy bằng python của Blender. |
| `ban_do_pixel.py` | Vẽ bản đồ M của thế giới (`TheGioi_Map.png`) thành tranh pixel cùng kiểu với `SectPlan.png` của tông môn, từ lớp thô `the_gioi_lop.py -- <thư mục lớp> --ban-do` (2 phút). Vẽ khoảng 10 giây, chạy bằng python của Blender. |
| `vat_pham.py`, `vat_pham_ban_ve.py` | Model mẫu 48 vật phẩm và script ghép bản vẽ kèm biểu tượng túi đồ (ra `Logs/VatPham_Mau`). |
| `diem_hai.py` | Hình điểm hái của thế giới mở (gốc linh mộc, cụm linh chi, tuyết liên, huyền tinh, hài cốt thú, hoả tinh), mỗi loại hai hình: hái được, đã hái. `--tong-mon`: render linh thảo, linh thạch của tông môn cho bản pixel. Dùng lại model của `vat_pham.py`, cả bộ khoảng 1 phút. |

## Thanh Huyền Tông: luồng dựng lại

Lệnh chung:

```
"/c/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b --factory-startup --python Tools/Blender/tong_mon.py -- <mode> ...
```

Các bước:

1. **Sửa cảnh:** sửa bố cục trong `tong_mon_layout.py`, chi tiết trong `tong_mon_parts.py`.
2. **`data <dir>`** (khoảng 1 phút):
   - Xuất json, độ cao, độ rọi, bản đồ và `_walk.png`.
   - Sau mỗi lần đổi bố cục, xem hai dòng log:
     - `tới <tên trận>: được`: cả 6 trận phải đi tới được.
     - `vùng đi tới được N%`: hiện là 98.4%.
3. **`tiles <dir> 32 A,D,O,B,L,M --only=0_1,1_3`:**
   - Cả map mất khoảng 1 giờ trên RTX 3050, nên chỉ render lại các ô bị đổi bằng `--only`.
   - **Luôn ghi đủ danh sách lớp.** Nếu bỏ trống, mặc định chỉ có `A,D,B,L` (thiếu O và M).
   - **Thêm hoặc bớt vật che** (nhà, cây, cầu, đồ vật): render lại lớp O cho **mọi** ô bằng `tiles <dir> 1 O` (khoảng 2 phút, lớp O luôn 1 mẫu). Lý do ở mục "Số hiệu vật che" bên dưới.
4. **`cover <thư mục ô> <out>`:**
   - Cần `O_` và `D_` của **tất cả** các ô.
   - Khi chỉ render vài ô: gom `O_`/`D_` cũ trong `Assets/Art/TongMon/Tiles` cùng các ô mới vào một thư mục, rồi chạy lệnh trên thư mục đó.
5. **Hậu kỳ màu** (`phong_cach.py`, khoảng 5 giây mỗi ô):
   - Chép ô vừa render (đủ sáu lớp) vào `Logs/TongMon_Goc/Tiles`, chỗ giữ ô gốc.
   - `phong_cach.py -- ve Logs/TongMon_Goc/Tiles <thư mục ra> --only=0_1,1_3`: chỉ cần ô đổi (phần làm rõ nét lấy 8 px mép từ ô bên cạnh, nên chỗ nối không lộ).
   - **Luôn chạy trên ô gốc.** Ô trong `Assets` đã hậu kỳ, chạy lại trên chúng thì màu bị đẩy hai lần.
   - Độ mạnh `--muc` (mặc định 1) phải giống nhau cho mọi ô của tông môn và thế giới; đổi độ mạnh là phải hậu kỳ lại cả bộ.
6. **Chép vào project** theo danh sách trong README: `A_`, `B_` từ thư mục ra của bước 5, các lớp khác từ ô gốc. Không chép `_walk.png`.
7. **Dựng scene:** nhờ người dùng chạy **Tools → Phàm Nhân Vấn Đạo → Dựng Thanh Huyền Tông 3D**.

Các mode khác:

| Mode | Dùng để |
|---|---|
| `preview` | Xem nhanh cả map. |
| `view`, `views` | Render một vùng. |
| `list <tệp>` | Liệt kê mọi vật đặt theo mẫu kèm toạ độ. So danh sách của hai lần chạy để chắc sửa bố cục chỉ đổi cục bộ, trước khi render lại. |

### Những chỗ dễ sai

- **Phép chiếu:**
  - Camera trực giao, chúc 30°: u = x, v = 0.5·y + 0.866·z, độ sâu d = 0.866·y − 0.5·z.
  - Mỗi ô 32×32 đơn vị, 64 px mỗi đơn vị (ô pixel của thế giới: 24 px mỗi đơn vị).
  - Tên ô là `hàng_cột`, với hàng = ⌊(v+40)/32⌋, cột = ⌊(u+80)/32⌋.
- **Tường che vật phía sau:** tường phía nam vẽ đè lên vật đứng sát phía bắc nó. Đặt vật và NPC cách tường đủ xa (ví dụ mộc nhân Ngoại Môn ở y −29.5).
- **Các lớp ảnh ô:**

  | Lớp | Nội dung |
  |---|---|
  | `A` | Màu. |
  | `D` | Độ sâu, 16 bit. |
  | `O` | Số hiệu vật che, 16 bit. |
  | `B` | Cảnh khi vật che ẩn đi. |
  | `L` | Đèn đêm, nửa độ phân giải. |
  | `M` | Mặt nạ chuyển động cho shader nền, nửa độ phân giải. Kênh R: nước. G: thác và bọt. B: lá, cỏ, lúa. |

- **Màu trong `_walk.png`:**
  - Xám: tới được.
  - Đỏ: bị chặn.
  - Xanh: đi được nhưng không tới được.
  - Tím (chỉ ở thế giới): tới được nhưng ảnh nền che thân nhân vật (hiện bóng xuyên).
  - Một khe hẹp hơn thân nhân vật vẫn tính là "tới được". Kiểm tra cổng và lối đi bằng ảnh, không chỉ dựa vào phần trăm.
- **Số hiệu vật che (lớp O):**
  - Đánh theo thứ tự dựng (`next_id`). Thêm hoặc bớt một vật che thì số hiệu của mọi vật dựng sau nó đều lệch.
  - Nếu chỉ render lại vài ô bằng `--only`, số hiệu giữa các ô không còn khớp: hai vật ở hai nơi dùng chung một số hiệu và mờ cùng nhau, vật nằm vắt hai ô chỉ mờ một nửa. Từng xảy ra: cầu vòm đông bắc trùng số hiệu với Sảnh Chính.
  - Kiểm tra: render lại lớp O vài ô vào thư mục tạm rồi so với ô trong project. Phải giống hệt.
  - Code pixel của tông môn (`TongMonBackdrop.shader`, `TongMonCrossings.hlsl`, các bảng trong `TongMonBackdrop.*.cs`, `ThamThucVat.bytes`) ghi cứng số hiệu 1–498: cầu vòm 6, 7, 8, guồng nước 103, 104, nhà cửa, bậc cửa, cây. Vật che mới của tông môn không được chen vào dãy này: dựng sau cùng, hoặc cho số riêng bằng `place(..., oid=cell_id(x, y))` như cổng tây, cổng đông. Hai cổng đó từng chen vào làm mọi số sau lệch 2: cầu, guồng nước, bậc cửa bị cỏ, nước vẽ đè, chỉ còn vài nét viền.
- **Bệ nhà và bậc** (khai báo trong `sect_kit.py`, chỉ đổi dữ liệu đi lại, không đổi ảnh nền):
  - `walk_floor(..., open=False)`: phần bệ đặc. Nâng lưới độ cao và chặn đi lại.
  - `walk_stairs(...)`: bậc đi lên được. Độ cao đi theo mũi bậc để chân không lún.
  - `walk_floor(...)` (mở): chiếu nghỉ trước cửa, sàn trong nhà mở mặt trước. Mép cao hơn ô bên ngoài tự chặn một ô.
  - `podium(..., stairs=..., landing=y)` tự khai báo bệ đặc, bậc, má bậc và chiếu nghỉ. Khai báo phần đặc trước, phần mở và bậc sau.
  - Cột, lan can, bàn ghế trên thềm thì chặn bằng `block_rect`. Không nới `footprint_rect`: nó còn là chỗ cỏ và vật rải tránh, nới ra làm đổi cảnh và phải render lại ảnh nền.
  - Vách tầng tính theo độ cao trước khi có bệ, nên bệ không sinh dải chặn quanh nhà.
- **Đá:** đá chặn đường theo đúng khối. Trừ đá nằm trong 0.75 m quanh mặt cầu hoặc bậc, để không chặn cầu.
- **Cỏ:**
  - Cỏ rải bằng RNG riêng cho từng ô lưới (`cell_rnd`), nên sửa chỗ nào thì cỏ chỉ đổi quanh chỗ đó.
  - Riêng `build_scatter` (vật rải ở mép vách) dùng chung `random.Random(77)`. Thêm hoặc bớt vật gần mép tầng có thể xê dịch vật rải khắp map, nên so bằng `list` trước khi render.
  - Vật mới sát mép tầng thì dựng sau `build_scatter` (như cổng hậu sơn, `build_back_gate`). Bỏ cây rừng ở một chỗ thì bỏ sau khi đã rút đủ số ngẫu nhiên của cây đó (như lối rừng `BACK_PATH`), để rừng chỗ khác giữ nguyên.
- **Cổng ra thế giới:** cổng tây, cổng đông (tường ngoài, y −45), Cổng Tạp Dịch và cổng hậu sơn (chân núi sau Sân Triệu Tập, x 20). Vùng dữ liệu đi lại phủ tới y 74 để tới được cổng hậu sơn. Bậc đá sau cổng hậu sơn chỉ để nhìn, không ghi vào `RAMPS`.
- **Suối:** suối chạy ngang sân lát cùng tầng được nâng 0.04, có lòng đá `PondKerb`.

## Code Unity

- **Scene do menu dựng:**
  - `ThanhHuyenTong.unity` được menu dựng lại toàn bộ.
  - Muốn đổi thứ do menu tạo (nền, va chạm, trận, thác, NPC…), sửa `TongMonSetup.cs` hoặc `NpcSetup.cs`, không sửa tay trong scene.
  - Lời thoại đã sửa trong Inspector không bị ghi đè.
  - `TheGioi.unity` và các scene vùng do menu **Dựng thế giới mở (các vùng)** (`TheGioiSetup.cs`) dựng lại toàn bộ. Scene gốc được chép lại từ tông môn mỗi lần dựng.
- **Thế giới mở:**
  - Một lưới ô nền chung cho cả thế giới, cùng gốc với ô của tông môn (tên ô `hàng_cột`, hàng và cột có thể âm). Mỗi ô thuộc đúng một vùng. Danh sách ô do `the_gioi.py` tính theo tầm nhìn, không khai báo tay.
  - Mã vùng là tên thư mục và tên scene (`Vung_<mã>`): đã phát hành thì không đổi. Số vùng (1–15) quyết định dải số hiệu vật che (số vùng × 4096 + thứ tự): không đổi số của vùng đã render.
  - Cả thế giới dùng chung một bảng mờ vật che, nên số hiệu của hai vùng không được trùng.
  - Lõi mặt bằng của vùng là đa giác ranh giới vùng trong `quy_hoach.py`. Lưới độ cao xuất rộng hơn lõi 2 m mỗi bên để hai vùng trả lời giống nhau ở ranh giới.
  - Scene thế giới không có nền tông môn, nên camera không được thấy ô nào của tông môn: `the_gioi_dat.py` chặn đi lại ở chỗ thấy được và dựng kết giới ở mép. Mép nam thế giới không được có núi cao (camera nhìn từ phía nam, vách cao che mất đất phía sau).
  - Dốc đổ về phía bắc (xa camera) gắt hơn tia nhìn 30° (độ dốc 0,58) thì bị sườn phía nam che: đường, bậc đi xuống phía bắc phải thoải hơn thế, hoặc chạy chéo sườn (đèo Bách Dược → Huyết Thú là ví dụ).
  - Chỗ phải tới được (`PLACES`), trận, bia: soát bằng dòng `tới …: được` của `data` rồi xem `_walk.png` (cam là dải camera thấy ô nền tông môn). Huyền Tinh, phần phía bắc Thần Thảo Cốc và phía đông Linh Thạch nằm trong dải đó, chỉ dựng để nhìn.
  - Cầu đi được: `walk_bridge` trong `the_gioi_dat.py` (gỗ phẳng hoặc vòm đá, ghi vào `RAMPS`; `pier=True` là cầu ván chìa ra nước). Mặt cầu gỗ ngang đầu cao hơn, nên đặt đầu cầu trên bờ khô cao hơn mặt nước, không thì cầu chìm. Bậc trên đường dốc do `road_stairs` tự đặt, trừ đoạn đã có bậc hay cầu.
  - Đường cắt qua bờ ruộng bậc thang mà đổ về bắc thì không để `road_stairs` đặt bậc (bậc nhô lên che nhân vật): vòng đường theo đất bằng, rồi san mặt đường bằng `quy_hoach.GRADES` (`grade_bed`: mặt đường theo đất làm mịn, bờ xén, đắp hẹp). Đường hồ lên Dược Các qua nhà dược nông là ví dụ.
  - Hộ Sơn Đại Trận (`CongChuyenCanh.cs`): dải camera thấy ô nền tông môn là kết giới của tông môn (cột trấn giới ở mép). Mỗi đường, cầu đi vào kết giới có một trận môn (quầng sáng, màn sáng dựng lúc chạy): bước vào khung, đang bấm hướng đi về phía kết giới (lệch dưới 60°), thì màn đen ngay, sang một cổng của tông môn, nạp xong thì hiện ngay với nhân vật đứng sẵn ở chỗ tới (không mờ dần; vật che và độ tối của nhân vật cũng đặt ngay theo chỗ mới, `WorldLook.SnapFades`). Đi dọc mép khung thì không sao. Cổng của tông môn và trận môn ghép một đối một, mỗi cặp một con đường riêng ngoài tường: cổng tây ↔ Tây (Vạn Yêu Lâm); Cổng Tạp Dịch đi thẳng ↔ Nam (trạm Thần Thảo Cốc), nhánh phải ↔ đường Thần Thảo (bờ đông); cổng đông ngả bắc ↔ Đông Bắc (bến sông cạnh truyền tống trận `huyet_thu_2`), ngả giữa ↔ Đông (cầu đá Huyết Thú), ngả nam ↔ cầu gỗ Bách Dược; cổng hậu sơn ↔ Bắc (dải tuyết Huyền Tinh). Không cho hai trận môn vào chung một cổng: người chơi không biết ra đâu.
  - Biển ghi nơi đến ở đầu mỗi đường: `BienChiDuong.cs`, tự dựng lúc chạy, chữ lấy từ `CongChuyenCanh.SectGates` (`region`, `place`, và `side` cho biển phía thế giới). Thêm một nơi đến: thêm mục vào `SectGates` và `quy_hoach.PORTALS` (trỏ vào nhau), thêm dòng `path` vào `Tools/SectPaving.mjs` (đường của tông môn vẽ bằng ảnh `SectRoutes.png`, không phải render lại ô nền), chạy `node Tools/SectPaving.mjs` (sinh cả `SectPlan.png`), rồi `ban_do_pixel.py`, `the_gioi.py data`, menu Dựng thế giới mở.
  - Trận môn của thế giới khai báo ở `quy_hoach.PORTALS` (khung phủ mép chỗ đi được; chỗ tới nằm ngoài khung, về phía người chơi đi tới: hướng từ chỗ tới về giữa khung là hướng bước vào, đường chạy chéo qua khung thì khai báo `into`; `data` in dòng `cổng …`). Chỗ tới đặt trên đường, cách khung chừng 3 m (người chơi chọn 24/12/2026: thấy ngay trận môn vừa ra, đi nhầm thì quay lại ngay; trước đó cách 7–21 m). Dời chỗ tới thì vẽ lại các ô pixel quanh chỗ cũ và chỗ mới (`pixel_canh.cho_giu` không để cây che chỗ này). Độ cao chỗ tới chỉ biết khi nền vùng đó đã nạp: `WorldStreamer.Begin` nạp thêm theo chỗ trên màn hình tới khi đủ, `TongMonView` đặt ngay (không trượt) khi độ cao dưới chân đổi quá 1,5 m trong một khung. Bấm Play trong editor ở `TheGioi.unity` thì tự chuyển về tông môn (game luôn bắt đầu cạnh Cổng Tạp Dịch); bản build có `TheGioi` đứng đầu thì không. `clear=True` thì không đặt cột trấn giới trong khung, đổi cờ này phải render lại ô ở đó. Menu Dựng thế giới mở đặt chúng vào TheGioi.unity. Cổng của tông môn khai báo trong `CongChuyenCanh.SectGates` (khung chỉ phủ đầu đường ở mép bản đồ, hướng bước vào khai báo kèm), dựng lúc chạy.
  - **Ô nền pixel của thế giới** (từ 24/12/2026, khớp với tông môn pixel của Hoài Nam trên `main`). Chạy lần lượt:
    1. `node Tools/WorldNature.mjs <thư mục cây>` (6 giây): dải hình cây, bụi, đá, hoa, nấm.
    2. `blender -b --factory-startup -P Tools/Blender/the_gioi_lop.py -- <thư mục lớp thô>`: để ở ổ còn nhiều chỗ, trong `Logs/`.
    3. `pixel_canh.py <thư mục lớp thô> <thư mục cây> <thư mục ra> --luong=6`, rồi `pixel_canh.py che <thư mục ra> Assets/Art/TheGioi`.
    4. Chép `Tiles/*.png`, `<vùng>.json`, `<vùng>_Cover.bytes` đè vào `Assets/Art/TheGioi/<vùng>/` (giữ `.meta`), rồi menu **Dựng thế giới mở**.
  - Nền cỏ, vách núi, mặt tiền nhà tranh lấy từ hình của tông môn: `SectTerrain.png` và `Assets/Art/ThanhHuyenTong/` (`VachNuiPixel.png`, `ThanNhaPixel.png`). Nhánh chưa có bản mới của `main` thì chỉ đường bằng `--nen=`, `--thht=`.
  - Lối mòn thêm sau (`quy_hoach.TRAILS`) chỉ là màu đất do `pixel_canh.py`, `ban_do_pixel.py` vẽ lên lớp thô có sẵn: chỉ cần vẽ lại (bước 3, `--only=`) các ô có lối đi qua, không đổi độ cao, va chạm, số hiệu. Dùng nó thay cho `ROADS` khi thêm một lối nhỏ.
  - Chỉ đổi vài ô thì `--only=` ở bước 2, 3. Đừng xoá `chat.json` trong thư mục lớp thô khi vẽ lại vài ô: nó giữ màu trung bình của từng chất liệu, đo lại là màu cả thế giới xê dịch.
  - Số hiệu vật che, độ cao, va chạm vẫn do `the_gioi.py` quyết định; `data`, `soat` đọc ảnh chân thật trong `Logs/TheGioi_Render`, không đọc ô pixel. Đổi cảnh thì chạy `data` để có `*.bytes`, json mới, rồi các bước trên.
  - Lớp `M_` của thế giới khác tông môn: kênh R là mã chuyển động nhân 28 (bảng `MA` trong `pixel_canh.py`: nước, bờ, thác, bọt, dung nham, lửa, màn kết giới), G độ sáng của nước, B hướng chảy (trên nước) hoặc độ lay (trên tán lá). Ảnh phải nhập không nén, không mipmap (`TongMonImport.IsPixelTile`). `TheGioiPixel.hlsl` vẽ lại nước, thác theo mã đó, 12 hình mỗi giây.
  - Bản đồ M của thế giới (`WorldMap.cs` cạnh `SectMapDisplay`, menu Dựng thế giới mở giữ giao diện bản đồ của tông môn): ảnh `TheGioi_Map.png` (1120 x 945, 2,5 điểm mỗi mét, khung là mục `map` của TheGioi.json) do `ban_do_pixel.py` vẽ: đất, nước, đường tô lại từ lớp thô nhìn từ trên xuống; nhà, cây, đá là biểu tượng vẽ bằng code đặt theo `canh.json`; phần tông môn thu nhỏ từ `SectPlan.png` của Hoài Nam. Đổi cảnh, hay `SectPlan.png` đổi, thì chạy lại `the_gioi_lop.py … --ban-do` (chỉ khi cảnh đổi) rồi `ban_do_pixel.py`, chép đè `TheGioi_Map.png` (giữ `.meta`). Vật mẫu mới chưa có biểu tượng thì script in tên ra: thêm vào `ve_vat` hoặc `BO_QUA`. `TheGioiSetup.SetUpMap` tính cỡ khung theo cỡ ảnh để ở 1080p một điểm vẽ bằng đúng một điểm màn hình trên cả hai bản đồ; cửa sổ nhỏ hơn thì `WorldMap.FitPixels` đổi sang trộn điểm lân cận cho khỏi mất nét mảnh. Sương mờ phủ chỗ chưa đi, lưới khoảng 4 m theo khung đó, lưu ở `PlayerState.worldSeen` (đổi khung thì sương đã tan bị bỏ, người chơi đi lại từ đầu). Mép sương vẽ theo điểm, 5 điểm mỗi ô lưới (`WorldMap.Paint`), chỉ là cách vẽ, không đổi dữ liệu lưu. Bản đồ góc ngoài thế giới chỉ hiện khung khoảng 111 m quanh nhân vật.
  - Truyền tống trận của thế giới: mục `teleports` của TheGioi.json (theo `D.TELEPORTS`, mã là mã vùng, trận thứ hai trong vùng thêm `_2`). Mã ghi vào `PlayerState.worldArrays` khi người chơi đứng lên trận lần đầu (kích hoạt): không đổi thứ tự dựng trận trong một vùng. Menu đặt `TruyenTongTran` (có mã) vào scene vùng; bản đồ M dịch chuyển bằng `CongChuyenCanh.Jump` (màn đen, nạp vùng quanh chỗ tới, hiện ngay).
  - Mặt nước là mặt phẳng ở mức nước (đĩa hồ rộng tới r + 7 m, dải sông). Chỗ đất bờ thấp hơn mức nước thì nước nổi lơ lửng, thấy rõ mép và một dải bóng đen bên dưới, nhất là bờ quay về phía nam (camera). Cách sửa: thêm `wall` cho hồ (`quy_hoach.LAKES`, mép nước tự lùi về tường đá, xem `lake_rim`) hoặc cho suối (`quy_hoach.RIVERS`, kè đá một bờ trên một đoạn).
  - Suối trên sườn dốc làm thành suối đá (`brook` trong `quy_hoach.RIVERS`, hiện có Suối thác Bách Dược), không làm dải nước trải lên dốc (nhìn như dải nhựa trắng). `brook_course` chia suối thành các vũng mặt nước phẳng nối nhau bằng thác ngắn theo địa hình; `brook_bed` xén đầu vũng, đắp bờ cuối vũng cho mặt nước luôn thấp hơn gờ bờ 0,2 m; `brook_water` trong `the_gioi_dat.py` dựng nước, thác, bọt, đá. Suối cắt qua đường thì thêm cầu vào `quy_hoach.BRIDGES` và dựng bằng `walk_bridge`. Đổi điểm uốn hay `seed` của suối thì vũng, đá, bọt dọc suối đổi hết.
  - Bớt hay thêm một vật che trong một vùng (kể cả cây tự mọc bị dọn vì có công trình mới) thì số hiệu vật che của vùng đó lệch từ chỗ đó trở đi, cả ở ô của vùng bên cạnh. Khi đó render lại lớp O của mọi ô có số hiệu của vùng đó (số hiệu chia 4096 ra số vùng; đọc ảnh `O_` cũ để biết, thường chỉ mươi ô) và dựng lại bản đồ che của các vùng giữ những ô ấy: chuyển các ô `O_` và `<vùng>_Cover.bytes` đó đi rồi chạy `all <thư mục> 128 --tiep`. So danh sách vật trước và sau khi sửa (số hiệu, toạ độ) để biết ô nào phải render lại đủ sáu lớp.
  - Ảnh D_ của thế giới ghi độ sâu trong −256..256 (`depthHalf` trong json vùng), tông môn −128..128.
  - Bản đồ nắng (`*_Shade.bytes`, nhân vật tối đi trong bóng nhà, cây): cây cỏ thấp không đổ bóng (thảm cỏ "Cỏ …" ở tông môn, vật `soft` ở thế giới). Ngọn cỏ từng làm nhân vật đi trên bãi cỏ tối lấm tấm, và `data` (không dựng thảm cỏ) với `all` ra hai bản khác nhau.
  - Nhân vật bị ảnh nền che:
    - Cây cỏ thấp (tên mẫu mở đầu bằng một mục của `SOFT` trong `the_gioi_dat.py`: cỏ, búi cỏ, dương xỉ, nấm, bụi khô, khóm hoa, rêu) không vẽ vào lớp D_ và O_, nên nhân vật luôn vẽ đè lên cỏ. Thêm loại cây cỏ thấp mới thì thêm tên vào `SOFT`, rồi render lại D_ và O_.
    - Chỗ còn bị ảnh nền che (đứng sau bờ dốc, tảng đá, bậc đá): phần thân bị che hiện thành bóng xuyên mờ (`HinhXuyen.cs`, shader `Assets/Art/Resources/HinhXuyen.shader`, vẽ ở chỗ nền gần camera hơn). Không chặn những chỗ này: chặn thì người chơi bị cản mà không thấy vật gì.
    - `data` soát bằng ảnh D_, O_ đã render trong thư mục ra (`covered_cells` trong `the_gioi.py`) và tô tím những ô đó trong `_walk.png`, chỉ để xem. Chạy `data` sau khi đã có ảnh ô; `all` tự xuất lại dữ liệu đi lại ở cuối.
    - Vật thấp nhân vật đứng lên hoặc đi sát (bậc đá trên đường, đài truyền tống trận, luống thuốc, rào): dựng với `occlude=D.GHOST`. Chúng có số hiệu như vật che nên trong Unity thôi ghi độ sâu khi đè lên nhân vật, nhưng vẫn có trong lớp B nên nhìn không thấy mờ. Đổi vật sang hay khỏi `GHOST` làm lệch số hiệu: render lại lớp O của mọi ô.
- **Va chạm của thế giới** (`body_walk` trong `the_gioi.py`, `clean_walk` trong `the_gioi_dat.py`), chỉ tính lúc xuất, không đổi cảnh:
  - Ô chỉ bị chặn vì luật "bị đất che" được mở lại nếu ảnh đã render cho thấy nhân vật vẫn hiện, hoặc nếu ô nằm trên đường, sân, bậc. Trừ chỗ camera thấy ô nền chưa render.
  - Cụm chặn nhỏ không thấy được (dốc, bị đất che; tới 1 m²) nằm lọt giữa chỗ đi được thì lấp: mỗi cụm từng thành một cột va chạm vô hình.
  - Chỉ giữ chỗ chân nhân vật (hộp 0,42 x 0,3 m, cần 2 x 2 ô lưới) lọt tới. Đổi cỡ hộp chân trong `TongMonSetup.cs` thì sửa theo.
  - Sau mỗi lần đổi cảnh hay luật đi lại, chạy `soat` rồi xem `_soat/bao_cao.md`: "cột ẩn" và "khe hẹp" phải bằng 0, "đường chặn" chỉ còn mép bệ, má bậc thấy được.
  - Va chạm của một vùng chỉ gồm phần biên nằm trong lõi của nó, nên ranh giới hai vùng không có tường giả. Vùng chưa nạp thì không có va chạm: ngưỡng nạp phải đủ xa để nhân vật không bao giờ tới vùng chưa nạp.
  - Code muốn biết độ cao, nắng thì gọi `TongMonView.HeightAt`/`SunAt` hoặc `WorldGround`, không giữ tham chiếu tới một `TongMonBackdrop` cụ thể.
  - Ảnh ô nền nhập sai kiểu (D_, O_ không phải R16) thì mặt đất che mất nhân vật và vật che không mờ. Lỗi này từng xảy ra khi ảnh được chép vào cùng lúc với lúc sửa `TongMonImport.cs`. Menu dựng thế giới tự phát hiện và nhập lại; ở tông môn thì chuột phải thư mục ảnh → Reimport.
- **Lưu game:**
  - Mọi tiến độ đi qua `SaveGame.Current`, ghi bằng `SaveGame.Save()`. Không dùng PlayerPrefs riêng.
  - Thêm dữ liệu thì thêm trường có giá trị mặc định vào `SaveData`, `PlayerState` (riêng người chơi) hoặc `WorldState` (của thế giới, sau này máy chủ giữ), và sửa giá trị hỏng trong `Validate()`.
  - Đổi cấu trúc dữ liệu cũ thì tăng `SaveGame.Version` và viết bước chuyển đổi.
  - Enum được lưu thành số (`Realm`, `SectRank`, `ChapterStep`; trong asset: `ObjectiveKind`, `ItemKind`, `ItemUse`): chỉ thêm vào cuối.
  - Tệp lưu hiện là phiên bản 2 (Khinh Thân Đan chuyển từ `bag.pills` sang `PlayerState.inventory`, xem `SaveGame.FromVersion1`).
- **Code chạy cả ở tông môn lẫn thế giới mở:** ngoài thế giới không có nền tông môn trong scene (`TongMonView.Backdrop` là null). Muốn độ sâu đứng trước mọi thứ (người bay cao, chiêu thức) thì dùng `TongMonView.Active.ForegroundDepth`, không gọi thẳng `Backdrop`. Sân Nội Môn vẽ lúc chạy (`TongMonBackdrop.Court.cs`) và lưới tường chỉ dựng ở tông môn.
- **Không nạp lại domain khi Play:** project bật Enter Play Mode Options. Biến `static` giữ giá trị qua các lần Play, nên phải xoá trong hàm có `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` (xem `SaveGame.Unload`, `GameEvents`).
- **Code editor dùng lớp internal của game:** nhờ `InternalsVisibleTo("Assembly-CSharp-Editor")` trong `Assets/Scripts/Core/AssemblyInfo.cs`.
- **Nhiệm vụ phụ:**
  - `QuestDefinition.id` và thứ tự mục tiêu được ghi vào tệp lưu: không đổi mã, không chèn hay xoá mục tiêu của nhiệm vụ đã phát hành. Cần đổi lớn thì tạo nhiệm vụ mới.
  - Mã NPC (`giver`, mục tiêu `Talk`) lấy trong `NpcSetup.cs`. Mã đối thủ lấy từ `SectStory.OpponentId`.
  - Toạ độ mục tiêu `Reach` phải nằm trên vùng xám của `_walk.png`, vì nút "Tới chỗ" trong sổ J dịch chuyển thẳng tới đó.
  - Cốt truyện chính (`SectStory.cs`, code của Hoài Nam) chưa chuyển sang dữ liệu. Bàn với Hoài Nam trước khi chuyển.
- **Vật phẩm:**
  - `ItemDefinition.id` ghi vào tệp lưu và nhiệm vụ: không đổi mã đã phát hành.
  - Đổi hình một món: sửa model trong `vat_pham.py`, render (`quai_vat.py -- <thư mục> final --bo=vat_pham --only=<mã> --px=660 --mau=56`; quên `--only` là render lại cả bộ, khoảng 20 phút), render thêm lớp nét (`quai_vat.py -- <thư mục> net --bo=vat_pham --only=<mã> --px=660`), chạy `pixel.py vat_pham <thư mục> <thư mục ra> --only=<mã>`, rồi chép `<mã>.png` ở thư mục ra đè vào `Assets/Art/VatPham` (giữ `.meta`). `vat_pham_ban_ve.py` chỉ còn dùng để ghép bản vẽ.
  - Ngoài điểm hái chỉ có linh mộc, linh chi, huyền tinh, tuyết liên, thú cốt, hoả tinh. Da sói, nanh sói rơi từ Thanh Lang; tơ độc, túi độc rơi từ Độc Chu; cả hai rơi yêu đan hạ phẩm. Thụ Yêu rơi linh mộc, lõi thụ yêu, yêu đan trung phẩm. Linh Thố rơi lông thỏ, linh thảo; Độc Phong rơi nọc ong, mật linh hoa. Các món khác từ `VP05_` trở đi mới có dữ liệu và biểu tượng, chưa có chỗ rơi ra. Xem thử trong túi: bấm Play rồi chọn **Tools → Phàm Nhân Vấn Đạo → Lưu game → Thêm đủ mọi vật phẩm vào túi (để thử)**.
  - Khí huyết, linh lực tối đa tăng theo cảnh giới: dùng `PlayerState.HpLimit`, `QiLimit`, không dùng `MaxHp`, `MaxQi` (mức gốc).
  - Cho người chơi đồ thì gọi `ItemBook.Give(mã, số)`, không sửa thẳng `inventory`: `Give` ghi bản lưu rồi phát `ItemCollected`, nhiệm vụ `Collect` nghe sự kiện này.
  - Kiếm, đạo bào, ngọc bội (`HeroBag`) và kỷ vật theo cốt truyện vẫn viết trong `SectPeaks.Inventory.cs`, chưa chuyển sang `ItemDefinition`.
  - Chiêu thức chiến đấu do bạn khác trong nhóm (TV2) làm. Phía thế giới chỉ chừa chỗ gắn (xem `KE_HOACH_THE_GIOI.md`, mục 5.5).
- **Điểm hái:**
  - Không do menu dựng scene tạo: `GatherSpawner` dựng lúc chạy, theo asset trong `Resources/DiemHai`. Thêm, dời chỗ hái chỉ cần sửa asset.
  - Mã chỗ (`spots[].id`) ghi vào tệp lưu: không đổi mã đã phát hành.
  - Chỗ đặt phải nằm trên vùng xám của `_walk.png`, còn trống ít nhất 1,75 m (nút "Tới chỗ" đưa người chơi tới 1 m phía nam), và không bị vật phía trước che (soát bằng `TongMon_Cover.bytes` hoặc lớp `O_`/`D_`, như chỗ đứng NPC).
  - Hình render bằng `diem_hai.py`: sáu loại của thế giới mở (đã qua `phong_cach.fresh`), và linh thảo, linh thạch dùng model của `sect_assets.py` (`LinhThao`, `LinhThach`, `LinhThachCan`), không ghép vào ảnh nền: đổi hình không phải render lại ô. Đổi hình của `diem_hai.py` thì chạy `pixel.py diem_hai <thư mục render> <thư mục ra>` rồi chép `<Tên>.png` đè vào `Assets/Art/DiemHai` (giữ `.meta`; không chạy `pixel.py` trên ảnh trong `Assets`, đã là pixel), rồi sửa tâm xoay theo `pivot` trong `diem_hai.json`. Linh thảo, linh thạch: `diem_hai.py -- <thư mục render> --tong-mon`, `pixel.py sect3d <thư mục render> <thư mục ra>`, chép `<tên>_Color.png`, `<tên>.json` đè vào `Assets/Art/Sect3D/<tên>`, sửa `spritePivot` trong `.meta` theo số in ra. Ba ảnh `_Normal.png` của chúng không còn dùng (ảnh pháp tuyến làm hình pixel bị hắt sáng mịn).
  - Điểm hái của thế giới (`DH03_` trở đi) đặt quanh các điểm `quy_hoach.GATHER`, dời tới chỗ gần nhất đạt yêu cầu trên. Chỗ thật nằm trong asset, `GATHER` chỉ còn dùng cho ảnh quy hoạch. Vùng nạp thì điểm hái của vùng được dựng, vùng dỡ thì mất theo.
- **Quái:**
  - Không do menu dựng scene tạo: `EnemySpawner` dựng lúc chạy, theo asset trong `Resources/Quai`. Thêm bầy, dời ổ, đổi chỉ số chỉ cần sửa asset.
  - Mã loài (`id`) dùng trong mục tiêu `Defeat`; mã bầy cùng số thứ tự ổ (`thanh_lang_van_yeu#1`) ghi vào bản lưu (giờ sống lại). Không đổi mã đã phát hành, ổ mới chỉ thêm vào cuối danh sách.
  - Đòn đánh thường và chiêu thức trúng quái qua `SectCombat.Foes.cs`: mỗi con quái trong vòng 14 m chiếm một ô ở cuối `SectCombat.Posts` (12 ô), như một cái bia biết đi. Mã nào duyệt `Posts` hay `SkillTargets()` thì tự trúng quái; chỗ nào chỉ dành cho bia thì bỏ qua ô có `post.Foe`. Bia có `Girth` bằng 0 nên luật của bia không đổi.
  - Quái chạy trong lúc ra chiêu, nên chỗ đánh đi theo con bị nhắm tới khi chiêu chạm (`Lock`, `Chase`). Chiêu đánh nhiều nhịp vào một chỗ (các chiêu có `contacts` trong `catalog.json`) thì khoá quái đứng trong trận tới nhịp cuối (`Bound`).
  - Lực đẩy, thời gian khựng của từng chiêu lấy theo `SkillMotion`. Trói chân: chậm 30%; suy yếu: cắn nhẹ đi 15%; ghi dấu: chịu thêm 18% (`SectCombat.Damage`).
  - Bẫy, độc hay thứ khác ngoài `SectCombat` muốn đánh quái: tìm bằng `Enemy.Within(tâm, bán kính, danh sách)` rồi gọi `TakeHit(new HitInfo(...))`. Bên ra đòn tính sẵn sát thương. Quái không có collider (không chặn đường, không cản đòn), nên không tìm bằng `Physics2D`.
  - Mọi sát thương vào nhân vật đi qua `HeroHealth.Of(player).Hurt(số, tên kẻ đánh)`, không trừ thẳng `PlayerState.hp`. Hết khí huyết thì ngất, về truyền tống trận đã kích hoạt hoặc trận môn gần nhất, còn 40% khí huyết, không mất đồ.
  - Độc: gọi `HeroHealth.Poison(mỗi giây, số giây, tên)`, trừ dần, bỏ qua hộ thể và giảm đòn, trúng lần nữa thì tính lại thời gian chứ không cộng dồn. Mở túi đồ thì độc ngừng chạy, không tự hết. Khai báo ở `poisonPerSecond`, `poisonSeconds`; cú đánh bị hộ thể đỡ hết thì không gây độc.
  - Quái nấp trên cây (`ambush` > 0): `Enemy.Alive` vẫn đúng lúc đang nấp, nhưng `Enemy.Exposed` thì không. Mã nhắm hay đánh quái phải hỏi `Exposed`. Ổ của chúng phải có tán cây phía trên và chỗ trống bên dưới.
  - Phun nọc (`spitRange.y` > 0): vòng đỏ khoá chỗ lúc 60% thời gian thu mình, còn đó tới khi nọc rơi. Trong bầy, con số lẻ đứng xa để phun (`EnemyPack.SlotFor`).
  - Tinh anh (`steady` > 0, hiện có Thụ Yêu): chỉ đòn nặng mới làm khựng và `steady` giây mới khựng một lần, không bị hất lên hay khoá bởi trận của chiêu, đánh tại chỗ, đi thẳng tới chứ không vòng ra sau lưng. Thân cao che người chơi đứng phía sau thì mờ đi (`Veil`).
  - Giả làm cây (`disguise` > 0): đứng im quay mặt về nam, chưa hiện thanh máu, nhưng `Exposed` vẫn đúng nên đánh trước được. Bỏ đuổi thì về ổ đứng giả lại.
  - Gọi rễ (`rootRange.y` > 0): mỗi chỗ rễ có vòng đỏ riêng, khoá chỗ ngay lúc hiện và đón đầu người đang chạy thẳng. Bị khựng hay chết thì chỗ chưa đâm lên thôi luôn (`Uproot`).
  - Loài hiền (`flee` > 0, hiện có Linh Thố): không bao giờ đánh lại, bầy không báo động (`EnemyPack.Alerted` luôn sai): con bị động và các con trong 6 m quanh nó tự bỏ chạy. Bị đuổi `fleeSeconds` giây thì chui hang (`Mood.Hide`: `Alive` đúng, `Exposed` sai), sau `hideSeconds` giây hiện lại ở ổ khi không có người chơi gần; không ghi bản lưu. Trúng đòn thì chui chậm hơn. Lúc nhảy thong thả, tốc độ đi theo nhịp hình (`Hop`), nên `walkSpeed` là mức gốc, đi thật chậm hơn chừng 40%.
  - Loài bay (`hover` > 0, hiện có Độc Phong): độ cao chỉ là hình vẽ (`Altitude`), vẫn bị vật cản chặn và vẫn đánh trúng được như quái dưới đất. `biters` là số con trong bầy được lao vào cùng lúc (loài khác để 1).
  - Quái chạy riêng trên từng máy. Khi có chế độ online ngoài thế giới thì máy chủ phải giữ phần này.
  - Hình vẽ trên mặt phẳng nghiêng qua tâm giữa bốn chân. Con thú dài quay về phía camera có chân thấp hơn tâm nên bị mặt đất cắt; `Enemy.Look.cs` kéo cả hình lại gần camera theo phần nằm dưới tâm (`EnemySheet.Cell.Below`).
  - Quái mới: dựng model trong `quai_loai.py`, thêm bộ xương và động tác vào `quai_dong.py`, render bằng `--pixel`, chạy `pixel.py quai_dong` (màu riêng của mắt, nanh khai báo ở `MAT`; màng cánh trong suốt ở `TRONG`; hình vẽ tay xếp chung tấm như giọt nọc, vũng nọc, bụi đất ở `THEM`), chép `<Tên>.png` và `<Tên>.json` vào `Assets/Art/Quai`. Ảnh nhập kiểu Default, Max Size 4096 (Thụ Yêu to nên tấm ảnh cao 7024, để 8192), không ép về luỹ thừa của 2, không mipmap (mipmap làm nhoè điểm pixel). Ghi `walkStride`, `runStride` theo động tác để chân không trượt.
  - Ổ phải nằm trên vùng xám của `_walk.png`, còn trống 1 m quanh, không bị cây che, cách nhau hơn 3 m.
- **Chỗ đứng NPC:** khai báo trong `NpcSetup.cs`. Trước khi chọn chỗ, kiểm tra NPC có bị vật che không bằng lớp `O_` và `D_`.
- **Chú thích:** lớp có `/// <summary>`. Chú thích mới viết tiếng Việt (một số tệp cũ viết tiếng Anh).
- **Kiểm tra biên dịch khi chưa muốn chuyển sang Unity:**
  1. Chép `Library/Bee/artifacts/*.dag/Assembly-CSharp.rsp` (hoặc `Assembly-CSharp-Editor.rsp`) ra thư mục tạm.
  2. Đổi `-out:` và `-refout:` sang thư mục tạm, để không ghi đè DLL của Unity. Giữ đúng tên `Assembly-CSharp.dll` và `Assembly-CSharp-Editor.dll`, vì `InternalsVisibleTo` khớp theo tên.
  3. Thêm đường dẫn `.cs` mới nếu có. Khi biên dịch phần editor, đổi dòng `-r:` trỏ tới `Assembly-CSharp.ref.dll` sang DLL vừa biên dịch ở bước trước.
  4. Chạy:

     ```
     "/c/Program Files/Unity/Hub/Editor/6000.5.4f1/Editor/Data/DotNetSdk/dotnet.exe" "/c/Program Files/Unity/Hub/Editor/6000.5.4f1/Editor/Data/DotNetSdk/sdk/8.0.318/Roslyn/bincore/csc.dll" @<tệp.rsp>
     ```

  Shader chỉ kiểm tra được trong Unity: nhờ người dùng báo lỗi trong Console.

## Git

- **Remote:** GitHub `pvhNam/PhamNhanVanDao`.
- **Cách làm thực tế:** tách nhánh `ADD/<TenViec>` từ `main`, rồi mở PR vào `main`. README còn ghi luồng `develop` và `feature/…`, nhưng nhóm chưa dùng.
- **Lời commit:** dạng `[add]: ...` hoặc `[fix]: ...`, tiếng Việt không dấu, viết thường.
- **Tệp đi kèm:** commit `.meta` cùng asset.
- **Ảnh nền:** cả bộ khoảng 100 MB, ô lớn nhất khoảng 5 MB. Chỉ commit những ô thực sự đổi.
- **Mở PR:** máy chưa cài `gh`, nên mở PR qua đường link mà `git push` in ra.
