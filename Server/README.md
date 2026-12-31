# Máy chủ nội bộ Phàm Nhân Vấn Đạo

## Chơi từ repo riêng tư

Kết nối cùng mạng Radmin VPN với chủ máy, pull project rồi mở bằng Unity 6000.5.4f1. Mở `Assets/Scenes/ChonCheDo.unity`, nhấn Play và chọn **Đăng ký** hoặc **Đăng nhập**. Chỉ chủ máy cần chạy server. Chọn **Chơi Offline** để dùng tiến độ trên máy mà không cần VPN.

Unity Editor và bản Windows build mới đọc `Assets/StreamingAssets/server.json` đi kèm project. File này chỉ chứa IP, cổng và dấu vân tay SHA-256 của chứng chỉ. Khi đổi IP hoặc chứng chỉ, chủ máy chép `Builds/Server/server.json` vào `Assets/StreamingAssets/server.json`, cập nhật repo rồi báo nhóm pull lại. Không đưa thư mục Data vào Git.

## Chạy trên Windows

1. Mở Radmin VPN và tham gia mạng riêng của nhóm. Máy chủ dùng địa chỉ IPv4 trên đúng card `Radmin VPN`, TCP 7777. Không mở cổng trên router.
2. Chạy `Builds\Server\PhamNhanServer.exe` một lần. Khi khởi động lại Windows, mở Radmin rồi chạy lại file này. Trong lần triển khai đầu, server đã được mở ở nền. Có thể dừng tiến trình PhamNhanServer trong Task Manager sau khi mọi người đã đăng xuất.
3. Với người chơi không dùng Unity, chia sẻ `Builds\PhamNhanVanDao-Radmin-v3.8.2.zip` cho nhóm. Giải nén vào thư mục riêng. Dùng server từ v3.8.1 và client v3.8.2 để thấy hoạt ảnh của nhau và đồng bộ từng nhịp sát thương khi đánh người chơi hoặc mộc nhân. Khi đổi cấu hình, cập nhật `PhamNhanVanDao_Data\StreamingAssets\server.json` trong bản Windows mới.
4. Mở `PhamNhanVanDao.exe`. Chọn **Chơi Offline** để dùng bản lưu trên máy, hoặc **Đăng ký** để tạo nhân vật Online và vào thẳng Thanh Huyền Tông. Các lần sau chọn **Đăng nhập**. Tên dùng 3–20 chữ cái không dấu, số hoặc dấu gạch dưới. Mật khẩu riêng cho game, dài 8–72 ký tự. Nhấn **F10** ở tông môn để đăng xuất.

Máy chủ phải thức và duy trì kết nối VPN. Tắt game trên máy chủ vẫn cho phép bạn bè chơi tiếp. Mọi thành viên mạng Radmin kết nối được với cổng game đều có thể đăng ký. Chỉ dùng trong nhóm tin cậy.

## Dữ liệu và phạm vi chơi chung

- `Builds\Server\Data\players.db` lưu tài khoản và tiến độ bằng SQLite. `server.pfx` chứa khóa riêng. Giữ kín và sao lưu cả thư mục Data khi đã dừng server. Tránh xóa Builds khi dọn project.
- Khi Online, game gửi tiến độ lúc có sự kiện lưu, mỗi 20 giây và khi đăng xuất. Khi mất kết nối, phần chưa ghi có thể mất. Bản Offline vẫn dùng `save0.json` tại `Application.persistentDataPath`. Hai chế độ không nhập dữ liệu của nhau.
- Trong tông môn, mọi người thấy tên, tư thế, trang phục, vũ khí, bước chạy, ngự kiếm và hiệu ứng chiêu thức của nhau. Khi người khác tung tuyệt chiêu, mỗi máy vẫn giữ góc nhìn của mình.
- Mộc nhân ở Ngoại Môn và Nội Môn dùng chung máu. Phím T đặt hoặc thu một mộc nhân di động dùng chung cho cả bản đồ. Shift + T đặt bia bền 5.000 HP. Hai sân có thêm 10 cọc tập. Đứng gần bia rồi dùng K hoặc chuột trái. Server tính sát thương theo trang bị, cộng dồn đòn của mọi người và hồi bia sau 2 giây khi gục hoặc 6 giây không bị đánh. Bia trở về mặc định khi khởi động lại server.
- Khi cùng đứng trên nền sân luyện võ Ngoại Môn hoặc Nội Môn, mọi người có thể đánh nhau bằng K, chuột trái hoặc chiêu tấn công đã gán vào phím 1–5. Khi dùng chiêu, đối thủ trong hướng ngắm được ưu tiên hơn hình nhân. Thanh PvP hiện khi vào sân. Server xét tầm, hướng, chênh lệch độ cao và trang bị. Mỗi nhát có thể trúng nhiều người. Ra khỏi sân là an toàn, đứng ngoài sân ít nhất 6 giây kể từ đòn trúng cuối sẽ hồi đầy máu.
- Trong PvP, máy chủ tính tổng sát thương kỹ năng sau trang bị và hiệu ứng, rồi quy đổi theo công thức `70 × tổng / (240 + tổng)`. Mỗi lần dùng chiêu gây tối đa 70 HP cho từng đối thủ. Máy chủ chia sát thương theo các nhịp trúng đích và cộng dồn phần lẻ riêng cho từng người. Khi chưa tính trang bị và hiệu ứng, Trúc Lâm Trảm gây 23 HP và Vạn Kiếm Quy Tông gây 61 HP nếu trúng đủ 350 kiếm.
- Đòn đánh thường và sát thương lên mộc nhân giữ nguyên. Kỹ năng hỗ trợ không gây sát thương PvP.
- Máu PvP riêng 100 HP. Khi gục, người chơi hồi sinh tại chỗ sau 3 giây, được bảo hộ thêm 2 giây hoặc tới khi ra đòn. Đấu tập không trừ máu cốt truyện hay làm mất đồ.
- Client vẫn gửi vị trí, trang bị và tiến độ nhân vật. Sân thử chiêu, NPC và nhiệm vụ vẫn xử lý riêng trên từng máy. Chỉ dùng trong nhóm tin cậy vì người chơi có thể sửa dữ liệu trên máy mình.

## Build lại

Tại thư mục gốc, dùng .NET SDK 10 trở lên và runtime .NET 10 trên máy chủ. Server biên dịch chung `Assets/Scripts/Core/WorldProtocol.cs`, `Assets/Scripts/World/TreasureStats.cs`, `Assets/Scripts/World/SectArts.cs` và `Assets/SkillTrial/SkillDamage.cs` với game. Danh mục `Assets/SkillTrial/Resources/SkillTrial/catalog.json` được nhúng vào server khi build. Dừng server trước khi publish lại. Giữ nguyên Data.

```powershell
dotnet publish Server/PhamNhanServer.csproj -c Release -o Builds/Server
```

Khi build Windows vào Builds/Client-v2, giữ ChonCheDo ở vị trí đầu tiên, kèm ThanhHuyenTong, SanThuChieuThuc và Prototype. Unity tự đóng gói StreamingAssets. Mở trực tiếp ThanhHuyenTong trong Editor vẫn chạy Offline.

Quy tắc Windows Firewall có tên `PhamNhanVanDao-Radmin-7777`, giới hạn theo file exe, địa chỉ, card mạng và cổng. Cập nhật quy tắc nếu di chuyển server hoặc đổi IP. Có thể thu hồi bằng PowerShell với quyền quản trị khi ngừng dùng server.

```powershell
Remove-NetFirewallRule -Name 'PhamNhanVanDao-Radmin-7777'
```
