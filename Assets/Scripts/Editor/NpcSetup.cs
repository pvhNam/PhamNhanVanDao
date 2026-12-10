using System;
using System.IO;
using System.Linq;
using PhamNhanVanDao.Interaction;
using PhamNhanVanDao.Player;
using PhamNhanVanDao.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PhamNhanVanDao.EditorTools
{
    /// <summary>
    /// Người trong Thanh Huyền Tông: đặt các <see cref="Npc"/> vào scene, gắn <see cref="PlayerInteractor"/> (phím E) lên
    /// nhân vật chính và <see cref="DialogueBox"/> lên Canvas giao diện. Hình NPC là sprite render từ Blender
    /// (Tools/Blender/nhan_vat_ninji.py --palette=... --idle) trong Assets/Art/Sect3D/NPC; lời thoại là asset trong
    /// Assets/Data/HoiThoai — chỉ tạo khi chưa có, nên sửa lời trong Inspector rồi đặt lại NPC không bị mất.
    /// Menu "Dựng Thanh Huyền Tông 3D" cũng gọi phần này.
    /// </summary>
    public static class NpcSetup
    {
        internal const string RootName = "Thanh Huyền Tông • NPC";
        private const string ScenePath = "Assets/Scenes/ThanhHuyenTong.unity";
        private const string SpriteFolder = "Assets/Art/Sect3D/NPC/";
        private const string DialogueFolder = "Assets/Data/HoiThoai";
        private const string LitPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";

        private sealed class Person
        {
            public string id, name, sheet, dialogue;
            public float x, y;
            public Npc.Facing facing;
            public string[] lines;
        }

        // toạ độ mặt bằng (x đông, y bắc) như Tools/Blender/tong_mon_layout.py; chỗ đứng phải trống, không chắn đường chính
        private static readonly Person[] People =
        {
            new Person
            {
                id = "chap_su_tap_dich", name = "Chấp Sự Tạp Dịch", sheet = "ChapSu", dialogue = "ChapSuTapDich",
                x = 6.5f, y = -53f, facing = Npc.Facing.Left,
                lines = new[]
                {
                    "Lại thêm một kẻ mới lên núi à? Ta là chấp sự trông coi Khu Tạp Dịch Lao Động.",
                    "Ở Thanh Huyền Tông, đệ tử tạp dịch phải làm việc trước rồi mới nói tới chuyện tu luyện: gánh nước, bổ củi, chăm ruộng linh thảo.",
                    "Chăm chỉ tích đủ công lao thì sẽ có ngày được thi vào Ngoại Môn.",
                    "Vòng sáng bên cạnh là truyền tống trận. Bấm M mở bản đồ, chọn trận nào thì tới trận ấy.",
                    "Cần đi gấp thì giữ Shift mà dùng khinh công. Đi đi, đừng để ta bắt gặp ngươi lười biếng.",
                },
            },
            new Person
            {
                id = "su_huynh_ngoai_mon", name = "Sư Huynh Ngoại Môn", sheet = "SuHuynh", dialogue = "SuHuynhNgoaiMon",
                x = -11f, y = -26f, facing = Npc.Facing.Right,
                lines = new[]
                {
                    "Sư đệ mới tới đấy à? Đây là Sân Luyện Võ Ngoại Môn, sáng nào đệ tử cũng ra đây luyện quyền.",
                    "Muốn đột phá Luyện Khí thì thân thể phải vững trước đã. Rảnh thì ra đây đánh mộc nhân với ta.",
                    "Khu Học Tập ở bên kia đường lớn, phía đông. Công pháp nhập môn để cả ở đó, đọc cho kỹ rồi hẵng vận khí, kẻo tẩu hoả nhập ma.",
                },
            },
            new Person
            {
                id = "truong_lao_truyen_cong", name = "Trưởng Lão Truyền Công", sheet = "TruongLao", dialogue = "TruongLaoTruyenCong",
                x = 3f, y = 46.5f, facing = Npc.Facing.Down,
                lines = new[]
                {
                    "Trước Sảnh Chính Thánh Điện, chớ có ồn ào.",
                    "Lão phu là trưởng lão truyền công của Thanh Huyền Tông. Đường tu tiên dài vô tận, phàm nhân muốn vấn đạo thì phải bước từng bậc một.",
                    "Leo được tới đây, xem ra ngươi cũng có chút căn cơ. Khi nào đạt Luyện Khí tầng ba hãy quay lại gặp lão phu.",
                },
            },

            // ---- người trông coi các khu (chỗ đứng đã thử: trống, không bị nhà, tường đứng trước che)
            new Person
            {
                id = "lao_ban_tra", name = "Lão Bán Trà", sheet = "LaoTra", dialogue = "LaoBanTra",
                x = -15f, y = -46.5f, facing = Npc.Facing.Right,
                lines = new[]
                {
                    "Ngồi xuống uống chén trà đã, cậu nhóc. Trà hái trên sườn núi sau Thánh Điện đấy.",
                    "Lão bán trà ở đây đã bốn mươi năm, nhìn không biết bao nhiêu đứa trẻ lên núi rồi thành tiên nhân.",
                    "Cũng có đứa chẳng bao giờ xuống nữa… Thôi, uống trà, uống trà.",
                },
            },
            new Person
            {
                id = "gac_cong_ngoai_mon", name = "Đệ Tử Gác Cổng", sheet = "GacCong", dialogue = "GacCongNgoaiMon",
                x = 5.2f, y = -25.5f, facing = Npc.Facing.Left,
                lines = new[]
                {
                    "Dừng bước! À, đệ tử tạp dịch à. Cổng phía sau ngươi là cổng Ngoại Môn.",
                    "Tạp dịch chỉ được lên đây khi có việc. Xong việc thì về, đừng la cà.",
                    "Muốn đi lại tự do trong Ngoại Môn thì cố mà thi cho đỗ.",
                },
            },
            new Person
            {
                id = "quan_su_phong_xa", name = "Quản Sự Phòng Xá", sheet = "QuanSu", dialogue = "QuanSuPhongXa",
                x = -46.5f, y = -23f, facing = Npc.Facing.Down,
                lines = new[]
                {
                    "Ta lo phòng ốc cho đệ tử Ngoại Môn. Mỗi gian bốn người, phải giữ cho sạch sẽ.",
                    "Giờ Hợi tắt đèn. Ai còn lang thang ngoài sân thì sáng mai đi gánh nước thay người khác.",
                    "Khi nào được vào Ngoại Môn, đến tìm ta để nhận chỗ ở.",
                },
            },
            new Person
            {
                id = "giao_tap_hoc_tap", name = "Giáo Tập Khu Học Tập", sheet = "GiaoTap", dialogue = "GiaoTapHocTap",
                x = 13.5f, y = -19.5f, facing = Npc.Facing.Down,
                lines = new[]
                {
                    "Khu Học Tập dạy chữ, dạy y lý và công pháp nhập môn cho đệ tử Ngoại Môn.",
                    "Tu tiên mà không biết chữ thì đọc công pháp thế nào? Ngày mai nhớ đến lớp cho sớm.",
                    "Thủy tạ giữa hồ là chỗ các sư huynh ngồi tĩnh tọa. Đừng làm ồn ở đó.",
                },
            },
            new Person
            {
                id = "giao_dau_noi_mon", name = "Giáo Đầu Nội Môn", sheet = "GiaoDau", dialogue = "GiaoDauNoiMon",
                x = -8f, y = 1.5f, facing = Npc.Facing.Left,
                lines = new[]
                {
                    "Đệ tử Nội Môn ngày nào cũng phải qua Sân Luyện Võ này, không có ngoại lệ.",
                    "Mộc nhân ở đây đã khắc trận pháp, đánh mạnh tới đâu cũng không gãy. Cứ dồn hết sức mà luyện.",
                    "Khi nào ngươi đỡ được ba chiêu của ta, ta sẽ dạy ngươi bộ quyền pháp tiếp theo.",
                },
            },
            new Person
            {
                id = "chap_su_khi_cu", name = "Chấp Sự Đình Khí Cụ", sheet = "KhiCu", dialogue = "ChapSuKhiCu",
                x = 17f, y = 0f, facing = Npc.Facing.Down,
                lines = new[]
                {
                    "Đình Khí Cụ lo việc luyện và sửa pháp khí cho cả tông môn.",
                    "Kiếm gãy, giáp nứt, lò đan rò khí… cứ mang tới đây. Có điều phải trả đủ công lao tông môn.",
                    "Chưa tới Luyện Khí thì chưa cầm nổi pháp khí đâu. Tu luyện thêm rồi hẵng quay lại.",
                },
            },
            new Person
            {
                id = "thu_cac_tang_thu", name = "Thủ Các Tàng Thư", sheet = "ThuCac", dialogue = "ThuCacTangThu",
                x = 31.5f, y = -1.5f, facing = Npc.Facing.Left,
                lines = new[]
                {
                    "Ngọn tháp sau lưng lão là Tàng Thư Các, nơi cất giữ công pháp và điển tịch của Thanh Huyền Tông.",
                    "Mỗi tầng chỉ mở cho đệ tử đủ cảnh giới. Tầng một dành cho Luyện Khí, càng lên cao càng khó vào.",
                    "Sách không chạy mất được đâu. Kẻ nóng vội mới hay tẩu hỏa nhập ma.",
                },
            },
            new Person
            {
                id = "dong_tu_truong_lao", name = "Đồng Tử Khu Trưởng Lão", sheet = "DongTu", dialogue = "DongTuTruongLao",
                x = 45.5f, y = 16f, facing = Npc.Facing.Down,
                lines = new[]
                {
                    "Đây là Khu Trưởng Lão. Các vị trưởng lão đang bế quan, xin đi nhẹ nói khẽ.",
                    "Cá chép linh trong hồ là của Đại Trưởng Lão nuôi. Ngươi mà dám câu trộm thì ta cũng không cứu nổi đâu.",
                },
            },
            new Person
            {
                id = "chap_phap_de_tu", name = "Đệ Tử Chấp Pháp", sheet = "ChapPhap", dialogue = "ChapPhapDeTu",
                x = 5f, y = 19.5f, facing = Npc.Facing.Down,
                lines = new[]
                {
                    "Chấp Pháp Đường trông coi môn quy của Thanh Huyền Tông.",
                    "Không được tư đấu, không được trộm cắp, không được tự ý xuống núi. Phạm một điều là bị phế tu vi, đuổi khỏi tông môn.",
                    "Sân Triệu Tập là nơi tông môn họp đệ tử. Chuông trên gác phía đông vang lên thì mọi người phải có mặt.",
                },
            },
            new Person
            {
                id = "dan_su_luyen_dan", name = "Đan Sư Luyện Đan", sheet = "DanSu", dialogue = "DanSuLuyenDan",
                x = -14f, y = 29f, facing = Npc.Facing.Left,
                lines = new[]
                {
                    "Lửa trong đỉnh này chưa tắt lần nào suốt ba trăm năm.",
                    "Luyện đan cần ba thứ: dược liệu tốt, hỏa hầu chuẩn và tâm phải tĩnh. Thiếu một thứ là cả lò thành tro.",
                    "Ruộng linh thảo dưới Khu Tạp Dịch cung cấp dược liệu cho ta. Chăm ruộng cho tốt, sau này ngươi sẽ được chia đan dược.",
                },
            },
            new Person
            {
                id = "chan_truyen_de_tu", name = "Chân Truyền Đệ Tử", sheet = "ChanTruyen", dialogue = "ChanTruyenDeTu",
                x = -47f, y = 33.5f, facing = Npc.Facing.Down,
                lines = new[]
                {
                    "Ngươi lên được tới Khu Chân Truyền rồi à? Nơi này chỉ dành cho đệ tử được trưởng lão thu làm truyền nhân.",
                    "Đừng nhìn ta như vậy. Ta cũng từng là tạp dịch gánh nước dưới chân núi.",
                    "Đường tu tiên không hỏi xuất thân, chỉ hỏi ngươi có đi tiếp được hay không.",
                },
            },
            new Person
            {
                id = "truong_lao_thu_thap", name = "Trưởng Lão Thủ Tháp", sheet = "ThuThap", dialogue = "TruongLaoThuThap",
                x = 40.5f, y = 41f, facing = Npc.Facing.Down,
                lines = new[]
                {
                    "Tháp Truyền Thừa giữ di vật và truyền thừa của các đời tổ sư.",
                    "Ngọn tháp tự chọn người. Kẻ không đủ duyên có đứng trước cửa cả đời cũng không thấy lối vào.",
                    "Về tu luyện đi. Khi thời cơ đến, tháp sẽ tự gọi ngươi.",
                },
            },
        };

        [MenuItem("Tools/Phàm Nhân Vấn Đạo/Đặt lại NPC Thanh Huyền Tông")]
        public static void Rebuild()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Hãy dừng Play trước khi đặt lại NPC.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var player = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PlayerController>(true)).Single();
            var map = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SectMapDisplay>(true)).Single();
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == RootName)
                    Object.DestroyImmediate(root);
            Build(player, map.GetComponentInParent<Canvas>(true), AssetDatabase.LoadAssetAtPath<Material>(LitPath));
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Không lưu được scene Thanh Huyền Tông.");
            AssetDatabase.SaveAssets();
            Debug.Log($"Thanh Huyền Tông: đã đặt {People.Length} NPC. Lời thoại sửa trong {DialogueFolder}.");
        }

        /// <summary>Đặt NPC (gốc mới <see cref="RootName"/>), phím E cho nhân vật và hộp thoại trên Canvas.</summary>
        internal static void Build(PlayerController player, Canvas canvas, Material lit)
        {
            if (canvas == null)
                throw new InvalidOperationException("Không tìm thấy Canvas giao diện để đặt hộp thoại.");
            SetUpInteraction(player, canvas.rootCanvas);

            // hình NPC vẽ giống hệt hình nhân vật chính (vật liệu có ánh đèn 2D, cùng lớp và thứ tự vẽ)
            var heroAnimation = player.GetComponentInChildren<PlayerSpriteAnimation>(true);
            SpriteRenderer hero = heroAnimation != null ? heroAnimation.GetComponent<SpriteRenderer>() : null;
            Material material = hero != null && hero.sharedMaterial != null ? hero.sharedMaterial : lit;

            Collider2D own = player.GetComponent<Collider2D>();
            Physics2D.SyncTransforms();
            var root = new GameObject(RootName).transform;
            foreach (Person p in People)
            {
                var at = new Vector2(p.x, p.y);
                Collider2D hit = Physics2D.OverlapCircle(at, 0.45f);
                if (hit != null && hit != own)
                    throw new InvalidOperationException($"Chỗ đứng của {p.name} ({p.x}, {p.y}) đè lên va chạm {hit.name}: sửa toạ độ trong NpcSetup.cs.");

                Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(SpriteFolder + p.sheet + "_Color.png").OfType<Sprite>().ToArray();
                Sprite Pick(string name) => sprites.FirstOrDefault(s => s.name == name) ??
                    throw new FileNotFoundException($"Thiếu hình {name} trong {SpriteFolder}{p.sheet}_Color.png: chuột phải thư mục NPC → Reimport.");

                var person = new GameObject(p.name);
                person.transform.SetParent(root, false);
                person.transform.position = at;
                // chân NPC chặn đường như một người đứng (va chạm tĩnh, cỡ chân nhân vật chính)
                person.AddComponent<BoxCollider2D>().size = new Vector2(0.5f, 0.32f);

                var image = new GameObject("Hình").AddComponent<SpriteRenderer>();
                image.transform.SetParent(person.transform, false);
                image.sharedMaterial = material;
                image.spriteSortPoint = SpriteSortPoint.Pivot;
                if (hero != null)
                {
                    image.sortingLayerID = hero.sortingLayerID;
                    image.sortingOrder = hero.sortingOrder;
                }

                person.AddComponent<Npc>().Configure(p.id, p.name, LoadOrCreateDialogue(p), image,
                    Pick("down_idle"), Pick("up_idle"), Pick("left_idle"), Pick("right_idle"), p.facing);
            }
        }

        private static void SetUpInteraction(PlayerController player, Canvas canvas)
        {
            if (!player.TryGetComponent(out PlayerInteractor interactor))
                interactor = player.gameObject.AddComponent<PlayerInteractor>();
            var actions = new SerializedObject(player).FindProperty("inputActions").objectReferenceValue as InputActionAsset;
            interactor.Configure(actions);
            EditorUtility.SetDirty(interactor);

            DialogueBox box = canvas.GetComponentInChildren<DialogueBox>(true);
            if (box == null)
            {
                var go = new GameObject("Hội thoại", typeof(RectTransform)) { layer = canvas.gameObject.layer };
                var rect = (RectTransform)go.transform;
                rect.SetParent(canvas.transform, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                box = go.AddComponent<DialogueBox>();
            }
            // vẽ trên bản đồ nhỏ, đồng hồ
            box.transform.SetAsLastSibling();
        }

        private static DialogueData LoadOrCreateDialogue(Person p)
        {
            string path = DialogueFolder + "/" + p.dialogue + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<DialogueData>(path);
            if (existing != null)
                return existing;
            if (!AssetDatabase.IsValidFolder("Assets/Data"))
                AssetDatabase.CreateFolder("Assets", "Data");
            if (!AssetDatabase.IsValidFolder(DialogueFolder))
                AssetDatabase.CreateFolder("Assets/Data", "HoiThoai");

            var data = ScriptableObject.CreateInstance<DialogueData>();
            AssetDatabase.CreateAsset(data, path);
            var serialized = new SerializedObject(data);
            SerializedProperty lines = serialized.FindProperty("lines");
            lines.arraySize = p.lines.Length;
            for (int i = 0; i < p.lines.Length; i++)
            {
                SerializedProperty line = lines.GetArrayElementAtIndex(i);
                line.FindPropertyRelative("speaker").stringValue = string.Empty;
                line.FindPropertyRelative("text").stringValue = p.lines[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            return data;
        }
    }
}
