# Cửu Hỏa Kim Liên

`SpectralizedLotus.png` là bản PNG gốc của [Spectralized Lotus Flower No Background](https://openclipart.org/detail/253408/spectralized-lotus-flower-no-background) do [GDJ](https://openclipart.org/artist/GDJ) đăng trên Openclipart. Tác phẩm được cung cấp theo [CC0](https://openclipart.org/share).

- [PNG nguồn](https://openclipart.org/image/240px/253408) có kích thước 784 × 448.
- SHA-256 của tệp gốc là `ed3b51cff15ff3dfcd907721550f8f371577e53f2c3cfe03daecc6a9ce0122af`.

Bản game dùng nét viền của mẫu gốc cùng chín lớp màu, gân vàng và hoạt ảnh lửa. Unity và bản xem thử đọc cùng một bộ khung hình. Người chơi cần thu thập chín dị hỏa khác nhau để mở chiêu. Nếu có nhiều hơn chín loại, game chọn chín loại mạnh nhất lúc bắt đầu niệm chiêu.

Khi thi triển, nhân vật ngồi xếp bằng và bay lên cùng đài sen. Chín dị hỏa bay quanh người lúc kết ấn, tụ thành hỏa liên rồi lao về phía mục tiêu. Khi đài hạ xuống, nhân vật duỗi chân đứng dậy. Chuỗi 196 khung hình lấy hình dáng từ `Hero_Locomotion.png` của dự án. Độ cao hiển thị không làm thay đổi vị trí trên mặt đất hay thời điểm gây sát thương.

Cần đầy linh lực để thi triển. Kim Liên rút cạn thanh linh lực ngay khi bắt đầu, kể cả trong chế độ luyện thử trên bản đồ. Sau đó người chơi dùng phím C để tu luyện hoặc dùng đan hồi khí. Xem hoạt ảnh trong sổ dị hỏa bằng phím V không tốn linh lực.

Trong lúc thi triển, Kim Liên hóa giải công pháp khác của đối thủ cùng đại cảnh giới. Đòn đánh thường vẫn có thể gây sát thương. Khi lần đầu gây sát thương cho đối thủ cao hơn ít nhất một đại cảnh giới, người dùng mất nửa máu hiện tại. Phản phệ chỉ xảy ra một lần trong cả chiêu, kể cả khi lửa trên mặt đất đánh trúng nhiều mục tiêu.

Khi Kim Liên nổ, chín dị hỏa văng ra và rơi rải rác quanh điểm trúng đòn. Mỗi loại dùng chuỗi 120 khung hình riêng. Mã lần tung chiêu và bộ chín loại lửa quyết định cách rải trong số 128 bố cục. Mỗi ngọn giữ vị trí sau khi rơi, kể cả khi nhân vật đã tung chiêu khác.

Lửa tiếp tục cháy thêm 5 giây sau khi kết thúc chiêu. Cứ 0,5 giây, mỗi mục tiêu cách tâm vụ nổ tối đa 3,65 đơn vị nhận một lần sát thương. Các ngọn gần nhau không nhân sát thương. Mục tiêu rời khỏi vùng cháy sẽ tránh được các nhịp tiếp theo. Hủy chiêu hoặc bị triệt tiêu giữa đường sẽ không tạo vùng lửa.

## Dựng lại hiệu ứng

Unity đã có sẵn dữ liệu trong `Assets/SkillTrial/Resources/SkillTrial/PixelFX/DiHoaLotus*`. Chỉ khi thay đổi hình ảnh hoặc chuyển động mới cần Node.js có hỗ trợ `zlib.crc32` (đã thử với 26.8.2) và `@napi-rs/canvas` (đã thử với 0.1.100). Chạy lần lượt từ thư mục gốc dự án.

```sh
node Tools/DiHoaLotus.mjs
node Tools/CheckDiHoa.mjs
node Tools/DiHoaPreview.mjs
```
