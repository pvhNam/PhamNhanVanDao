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
    - `objectives` gồm `Talk`, `Reach`, `Defeat`, `Realm`.
    - `rewards` tách thành `merit`, `cultivation`, `items`.
    - Tiến độ lưu trong `SaveGame` (`QuestLog`). Có ba nhiệm vụ mẫu trong `Assets/Data/Resources/NhiemVu`.
- **Chưa làm:**
  - `ItemDefinition`: vật phẩm còn viết thẳng trong `SectPeaks.Inventory.cs`. Phần thưởng vật phẩm của nhiệm vụ mới trao được Khinh Thân Đan.
  - Cốt truyện chính vẫn là chuỗi `ChapterStep` trong `SectStory.cs`, chưa chuyển sang `QuestDefinition`.
  - Mục tiêu nhặt vật phẩm (`Collect`), chờ `ItemCollected`.
  - `WorldState`.
  - Sự kiện `ItemCollected`.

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
