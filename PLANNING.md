# Kế hoạch khởi động

## Dữ liệu đề xuất để nhóm duyệt

| Dữ liệu | Trường tối thiểu | Mẫu để tích hợp |
| --- | --- | --- |
| `PlayerState` | `id`, `name`, `hp`, `qi`, `realm`, `stage`, `cultivationXP`, `sectRank`, `mentorId` | `player_01`, `Nam`, HP 100, linh lực 0, Phàm nhân, tầng 0, tu vi 0, chưa nhập môn, chưa có sư phụ |
| `ItemDefinition` | `id`, `name`, `type`, `maxStack`, `modifiers`, `icon` | `herb_01`, Linh thảo, nguyên liệu, chồng tối đa 20 |
| `QuestDefinition` | `id`, `prerequisites`, `objectives`, `rewards` | `Q01`, gặp trưởng thôn, không có nhiệm vụ tiên quyết |
| `WorldState` | `sceneId`, `spawnId` | `thanh_van_thon`, `start` |

Tình trạng đến 15/12/2026:

- **Đã làm:**
  - `PlayerState` (`Assets/Scripts/Core/PlayerState.cs`) có đủ các trường trên, trừ `mentorId`. Sư phụ nằm ở `PeakProgress.school`.
  - Cả người chơi, cốt truyện và sư môn lưu chung một tệp qua `SaveGame`.
  - Sự kiện `EnemyDefeated` và `RealmChanged` nằm trong `GameEvents`.
  - `QuestDefinition` (`Assets/Scripts/Quests`) cho nhiệm vụ phụ:
    - `prerequisites` tách thành `after`, `minRealm`, `minStage`, `minRank`.
    - `objectives` gồm `Talk`, `Reach`, `Defeat`, `Realm`, `Collect`.
    - `rewards` tách thành `merit`, `cultivation`, `items`.
    - Tiến độ lưu trong `SaveGame` (`QuestLog`). Có bốn nhiệm vụ mẫu trong `Assets/Data/Resources/NhiemVu`.
  - `ItemDefinition` (`Assets/Scripts/Items`, ngày 16/12/2026):
    - Có `id`, `title` (tên), `kind` (loại), `maxStack`, `icon`, thêm `description`. `modifiers` thành công dụng `use` (`Swift`, `Heal`, `Qi`) kèm `power`, `seconds`.
    - Túi không chia ô nên `maxStack` là số mang tối đa của mỗi loại.
    - Số lượng lưu trong `PlayerState.inventory`. Có bốn vật phẩm mẫu trong `Assets/Data/Resources/VatPham`.
    - Sự kiện `ItemCollected(itemId, quantity)` và mục tiêu nhiệm vụ `Collect`.
    - Phần thưởng vật phẩm của nhiệm vụ trao được mọi mã trong danh mục.
  - Điểm hái (`GatherDefinition`, `GatherNode`, ngày 16/12/2026): bụi linh thảo và mạch linh thạch trong tông môn, giữ E để hái, mọc lại theo giờ thật. Ngày 22/12/2026 thêm điểm hái ở bảy vùng của thế giới mở.
  - Quái đầu tiên (`EnemyDefinition`, `Enemy`, ngày 23/12/2026): bầy Thanh Lang ở Vạn Yêu Lâm, rơi đồ qua `ItemBook.Give`, thắng thì phát `EnemyDefeated("thanh_lang")`. Nhân vật bị đánh qua `HeroHealth.Hurt`. Đòn thường và chiêu thức trúng quái qua `SectCombat.Foes.cs`. Loài thứ hai là Độc Chu (`doc_chu`): nấp trên cây, phun nọc, gây độc (`HeroHealth.Poison`). Loài thứ ba là Thụ Yêu (`thu_yeu`), tinh anh: giả làm cây, giáng tay, gọi rễ. Ở Thần Thảo Cốc có Linh Thố (`linh_tho`, hiền, bỏ chạy) và Độc Phong (`doc_phong`, bầy ong, gây độc).
  - `WorldState` (`SaveGame.Current.world`), mới có giờ mọc lại của điểm hái và giờ sống lại của quái. Chưa có `sceneId`, `spawnId`: chờ làm khung tải vùng.
- **Chưa làm:**
  - Kiếm, đạo bào, ngọc bội và kỷ vật theo cốt truyện vẫn viết thẳng trong `SectPeaks.Inventory.cs`, chưa chuyển sang `ItemDefinition`.
  - Cốt truyện chính vẫn là chuỗi `ChapterStep` trong `SectStory.cs`, chưa chuyển sang `QuestDefinition`.
  - `WorldState`: vùng và chỗ đứng (`sceneId`, `spawnId`), truyền tống trận đã mở, rương.
  - Các loài quái còn lại (xem `KE_HOACH_THE_GIOI.md`).

Dùng ID ổn định, tách định nghĩa cố định khỏi trạng thái lúc chơi. Các sự kiện tích hợp ban đầu gồm `ItemCollected(itemId, quantity)`, `EnemyDefeated(enemyId)` và `RealmChanged(realm, stage)`. Quest nhận sự kiện để cập nhật mục tiêu. Các dịch vụ kiểm tra điều kiện trước khi sửa trạng thái, sau đó mới phát sự kiện để cập nhật giao diện. Đây là hợp đồng đề xuất để ba vai trò duyệt trước khi triển khai module.

## Việc của prototype

| Mã | Vai trò | Điều kiện hoàn thành |
| --- | --- | --- |
| PROTO-01 | TV1 — Core | Nhân vật mẫu di chuyển WASD và dừng trước vật cản. Thống nhất `PlayerState` với TV2 và TV3. |
| PROTO-02 | TV3 — World & Story | Camera theo nhân vật, một NPC phản hồi khi bấm E trong tầm, một cổng mở scene tông môn tại điểm xuất hiện đã định. |
| SLICE-01 | TV2 — Combat & Systems | Sau khi có điều khiển nền, ghép một đòn đánh và một mục tiêu mẫu vào lát cắt gameplay. Một đòn chỉ trừ HP mục tiêu một lần. |

## Điều kiện hoàn tất giai đoạn A

- [x] Có project Universal 2D, Git cục bộ, scene thử và cấu hình lưu asset dạng text.
- [x] Có phạm vi prototype, dữ liệu đề xuất và việc theo vai trò để nhóm duyệt.
- [ ] Cả nhóm chốt phạm vi demo, dữ liệu dùng chung, phiên bản Unity LTS và người phụ trách từng vai trò.
- [ ] Đưa repo lên kho chung. Cả ba thành viên clone, mở scene thử và kiểm tra Console ở cùng phiên bản Unity.
