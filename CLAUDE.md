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
| `Assets/Scripts/Core` | Lưu game chung (`SaveGame`, `SaveData`), trạng thái người chơi (`PlayerState`), tiến độ nhiệm vụ (`QuestLog`) và sự kiện chung (`GameEvents`). Namespace `PhamNhanVanDao.Core`. |
| `Assets/Scripts/Player` | Điều khiển nhân vật (`PlayerController`), hoạt ảnh sprite, vệt khinh công. Namespace `PhamNhanVanDao.Player`. |
| `Assets/Scripts/World` | Nền tông môn (`TongMonBackdrop` cùng shader `Assets/Art/TongMon/TongMonBackdrop.shader`, `TongMonView`, `TongMonNight`). Ngoài ra: làm mờ vật che, ngày đêm, minimap và bản đồ lớn, truyền tống trận, cảnh động (`SectAmbience`). Namespace `PhamNhanVanDao.World`. |
| `Assets/Scripts/UI` | Giao diện trong game: `GameHud` (thanh trạng thái, bảng hướng dẫn phím H, khung nhiệm vụ phụ, dấu ! ? trên đầu NPC; tự dựng khi scene tông môn nạp xong), `HudCard` (thẻ nút góc trên trái), `UiKit` (màu, hình bo góc vẽ bằng code). Namespace `PhamNhanVanDao.UI`. |
| `Assets/Scripts/Interaction` | Phím E: `Interactable`, `PlayerInteractor`, `Npc`, `DialogueBox`, `DialogueData`. Namespace `PhamNhanVanDao.Interaction`. |
| `Assets/Scripts/Quests` | Nhiệm vụ phụ: `QuestDefinition` (dữ liệu), `QuestBook` (giao việc, đẩy mục tiêu, trao thưởng), `QuestTracker` (mục tiêu tới nơi). Namespace `PhamNhanVanDao.Quests`. |
| `Assets/Scripts/Editor` | Menu dựng scene: `TongMonSetup` (Dựng Thanh Huyền Tông 3D), `NpcSetup` (Đặt lại NPC), `TongMonImport` (kiểu nhập ảnh ô). Ngoài ra `SaveGameMenu` (Lưu game) và `BuildOrderMenu` (đưa Thanh Huyền Tông lên đầu bản build). Namespace `PhamNhanVanDao.EditorTools`. |
| `Assets/Art/TongMon` | **Tệp sinh ra** từ `tong_mon.py`, không sửa tay: `TongMon.json`, các tệp `*.bytes`, `TongMon_Map.jpg` và `Tiles/<lớp>_<hàng>_<cột>`. |
| `Assets/Art/Sect3D` | Sprite render từ Blender. `NPC/` render từ `nhan_vat_ninji.py`. `Ninji3D/` là nhân vật chính. Các vật lẻ render từ `sect_assets.py`. |
| `Assets/Data/HoiThoai` | Lời thoại NPC (asset `DialogueData`), sửa trong Inspector. |
| `Assets/Data/Resources/NhiemVu` | Nhiệm vụ phụ (asset `QuestDefinition`), sửa trong Inspector. Tên asset quyết định thứ tự. |
| `Tools/Blender` | Xem bảng script Blender ngay dưới. |
| `Logs/` (bị ignore) | Log Unity và các bản lưu trữ cũ `LuuTru_*` (thành trì cũ, bản đồ sprite cũ). |

Script trong `Tools/Blender`:

| Script | Vai trò |
|---|---|
| `tong_mon.py` | Ráp cảnh tông môn và xuất cho Unity. |
| `tong_mon_layout.py` | Bố cục tông môn. |
| `tong_mon_parts.py` | Các bộ phận của cảnh. |
| `sect_kit.py`, `sect_assets.py` | Bộ kit chung, nhà cửa và đồ vật. |
| `nhan_vat_ninji.py` | Nhân vật chính và NPC. |
| `cuu_tang_thap.py` | Cửu Tầng Tháp. |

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
     - `vùng đi tới được N%`: hiện là 98.6%.
3. **`tiles <dir> 32 A,D,O,B,L,M --only=0_1,1_3`:**
   - Cả map mất khoảng 1 giờ trên RTX 3050, nên chỉ render lại các ô bị đổi bằng `--only`.
   - **Luôn ghi đủ danh sách lớp.** Nếu bỏ trống, mặc định chỉ có `A,D,B,L` (thiếu O và M).
   - **Thêm hoặc bớt vật che** (nhà, cây, cầu, đồ vật): render lại lớp O cho **mọi** ô bằng `tiles <dir> 1 O` (khoảng 2 phút, lớp O luôn 1 mẫu). Lý do ở mục "Số hiệu vật che" bên dưới.
4. **`cover <thư mục ô> <out>`:**
   - Cần `O_` và `D_` của **tất cả** các ô.
   - Khi chỉ render vài ô: gom `O_`/`D_` cũ trong `Assets/Art/TongMon/Tiles` cùng các ô mới vào một thư mục, rồi chạy lệnh trên thư mục đó.
5. **Chép vào project** theo danh sách trong README. Không chép `_walk.png`.
6. **Dựng scene:** nhờ người dùng chạy **Tools → Phàm Nhân Vấn Đạo → Dựng Thanh Huyền Tông 3D**.

Các mode khác:

| Mode | Dùng để |
|---|---|
| `preview` | Xem nhanh cả map. |
| `view`, `views` | Render một vùng. |
| `list <tệp>` | Liệt kê mọi vật đặt theo mẫu kèm toạ độ. So danh sách của hai lần chạy để chắc sửa bố cục chỉ đổi cục bộ, trước khi render lại. |

### Những chỗ dễ sai

- **Phép chiếu:**
  - Camera trực giao, chúc 30°: u = x, v = 0.5·y + 0.866·z, độ sâu d = 0.866·y − 0.5·z.
  - Mỗi ô 32×32 đơn vị, 64 px mỗi đơn vị.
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
  - Một khe hẹp hơn thân nhân vật vẫn tính là "tới được". Kiểm tra cổng và lối đi bằng ảnh, không chỉ dựa vào phần trăm.
- **Số hiệu vật che (lớp O):**
  - Đánh theo thứ tự dựng (`next_id`). Thêm hoặc bớt một vật che thì số hiệu của mọi vật dựng sau nó đều lệch.
  - Nếu chỉ render lại vài ô bằng `--only`, số hiệu giữa các ô không còn khớp: hai vật ở hai nơi dùng chung một số hiệu và mờ cùng nhau, vật nằm vắt hai ô chỉ mờ một nửa. Từng xảy ra: cầu vòm đông bắc trùng số hiệu với Sảnh Chính.
  - Kiểm tra: render lại lớp O vài ô vào thư mục tạm rồi so với ô trong project. Phải giống hệt.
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
- **Suối:** suối chạy ngang sân lát cùng tầng được nâng 0.04, có lòng đá `PondKerb`.

## Code Unity

- **Scene do menu dựng:**
  - `ThanhHuyenTong.unity` được menu dựng lại toàn bộ.
  - Muốn đổi thứ do menu tạo (nền, va chạm, trận, thác, NPC…), sửa `TongMonSetup.cs` hoặc `NpcSetup.cs`, không sửa tay trong scene.
  - Lời thoại đã sửa trong Inspector không bị ghi đè.
- **Lưu game:**
  - Mọi tiến độ đi qua `SaveGame.Current`, ghi bằng `SaveGame.Save()`. Không dùng PlayerPrefs riêng.
  - Thêm dữ liệu thì thêm trường có giá trị mặc định vào `SaveData` hoặc `PlayerState`, và sửa giá trị hỏng trong `Validate()`.
  - Đổi cấu trúc dữ liệu cũ thì tăng `SaveGame.Version` và viết bước chuyển đổi.
  - Enum được lưu thành số (`Realm`, `SectRank`, `ChapterStep`): chỉ thêm vào cuối.
- **Không nạp lại domain khi Play:** project bật Enter Play Mode Options. Biến `static` giữ giá trị qua các lần Play, nên phải xoá trong hàm có `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` (xem `SaveGame.Unload`, `GameEvents`).
- **Code editor dùng lớp internal của game:** nhờ `InternalsVisibleTo("Assembly-CSharp-Editor")` trong `Assets/Scripts/Core/AssemblyInfo.cs`.
- **Nhiệm vụ phụ:**
  - `QuestDefinition.id` và thứ tự mục tiêu được ghi vào tệp lưu: không đổi mã, không chèn hay xoá mục tiêu của nhiệm vụ đã phát hành. Cần đổi lớn thì tạo nhiệm vụ mới.
  - Mã NPC (`giver`, mục tiêu `Talk`) lấy trong `NpcSetup.cs`. Mã đối thủ lấy từ `SectStory.OpponentId`.
  - Toạ độ mục tiêu `Reach` phải nằm trên vùng xám của `_walk.png`, vì nút "Tới chỗ" trong sổ J dịch chuyển thẳng tới đó.
  - Cốt truyện chính (`SectStory.cs`, code của Hoài Nam) chưa chuyển sang dữ liệu. Bàn với Hoài Nam trước khi chuyển.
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
