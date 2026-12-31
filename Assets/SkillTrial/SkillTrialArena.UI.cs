using System.Linq;
using PhamNhanVanDao.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PhamNhanVanDao.SkillTrial
{
    public sealed partial class SkillTrialArena : MonoBehaviour
    {
        private static readonly Color Background = new(0.048f, 0.10f, 0.12f);
        private static readonly Color Panel = new(0.084f, 0.17f, 0.19f);
        private static readonly Color Row = new(0.114f, 0.22f, 0.235f);
        private static readonly Color Line = new(0.19f, 0.36f, 0.36f);
        private static readonly Color TextMain = new(0.92f, 0.96f, 0.93f);
        private static readonly Color Muted = new(0.67f, 0.82f, 0.81f);
        private static readonly Color Gold = new(1f, 0.82f, 0.51f);
        private static readonly Color Red = new(1.0f, 0.42f, 0.36f);
        private static readonly Color Green = new(0.43f, 1f, 0.70f);
        private static readonly Color Blue = new(0.43f, 0.83f, 1f);
        private static readonly Color[] SchoolColors =
        {
            new(0.46f, 1f, 0.75f), new(0.43f, 0.78f, 1f), new(0.57f, 0.98f, 0.60f),
            new(0.59f, 0.64f, 1f), new(1f, 0.59f, 0.32f), new(1f, 0.78f, 0.41f),
            new(0.80f, 0.62f, 1f), new(1f, 0.64f, 0.48f), new(1f, 0.83f, 0.51f),
        };
        private static readonly string[] SchoolNames =
        {
            "Cơ bản", "Kiếm", "Đan", "Trận", "Khí", "Ngự Thú", "Vô Ảnh", "Huyền Văn", "Thủ Sơn",
        };
        private static readonly string[] SchoolKeys =
        {
            "common", "sword", "alchemy", "formation", "forge", "beast", "shadow", "rune", "guard",
        };

        private RectTransform arena, list;
        private CanvasGroup statOverlay;
        private Font font;
        private ScrollRect scroller;
        private Text schoolText, nameText, metaText, descText, castText, statusText, stateText, freeText, countText;
        private Image healthBar, qiBar, targetBar;
        private Text healthText, qiText, targetText;
        private readonly Image[] schoolButtons = new Image[9];
        private RawImage aimView;
        private PixelStage stage;
        private Vector2 look = Vector2.right;
        private readonly Text[] flankLabels = new Text[Stances.Length-1];
        private Text dummyLabel, allyLabel, artCaption, artName, chainText;
        private TrialVisuals visuals;
        private bool freeCast;
        private int schoolIndex, skillIndex;
        private TrialSkill[] visibleSkills;
        private TrialSkill Current => visibleSkills[skillIndex];
        private Color Tint => SchoolColors[schoolIndex];

        private void BuildLayout()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var cameraObject = new GameObject("Camera sân thử", typeof(Camera));
            cameraObject.transform.SetParent(transform, false);
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Background;
            camera.cullingMask = 0;

            var node = new GameObject("Sân thử chiêu thức", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            node.transform.SetParent(transform, false);
            node.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = node.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referenceResolution = new Vector2(1440f, 810f);

            var events = new GameObject("Điều khiển UI", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var root = Rect("Khung", node.transform);
            root.sizeDelta = new Vector2(1440f, 810f);
            Box("Nền", root, 0, 0, 1440, 810, Background);
            Label("Tiêu đề", root, 30, 14, 638, 51, PeakTraining.Battle ? "Thử thách   /   "+mission.Opponent : practiceSchool>0 ? "Luyện tập   /   "+SchoolNames[practiceSchool]+" phong" : "Sân thử chiêu thức", 34, TextMain, FontStyle.Bold);
            Label("Tên tông môn", root, 32, 64, 730, 24, "PHÀM NHÂN VẤN ĐẠO   /   THANH HUYỀN TÔNG", 15, Muted);
            countText = Label("Số chiêu", root, 921, 24, 224, 40, $"{catalog.skills.Length} chiêu · 9 nhóm", 18, Muted,
                align: TextAnchor.MiddleRight);
            freeText = Button("Chế độ luyện", root, 1172, 25, 230, 38, "", Row, ToggleFree);

            if (practiceSchool>=0)
                Button("Rời sân",root,710,25,199,38,"Esc · Về tông môn",Row,PeakTraining.Return);

            Box("Danh mục", root, 30, 104, 348, 570, Panel);
            Label("Nhãn phong", root, 45, 113, 310, 26, "Chọn phong", 19, TextMain, FontStyle.Bold);
            for (int i = 0; i < SchoolNames.Length; ++i)
            {
                int key = i;
                Text text = Button("Phong " + SchoolNames[i], root, 45 + (i % 3) * 106, 146 + (i / 3) * 34,
                    101, 31, SchoolNames[i], Row, () => SelectSchool(key));
                schoolButtons[i] = text.transform.parent.GetComponent<Image>();
                if(practiceSchool>=0 && i!=practiceSchool && !(PeakTraining.Battle && i==0))
                {
                    schoolButtons[i].GetComponent<Button>().interactable=false;
                    text.color=new Color(.42f,.54f,.54f);
                }
            }
            Box("Gạch phân mục", root, 45, 254, 313, 1, Line);
            schoolText = Label("Phong hiện tại", root, 45, 262, 313, 27, "", 18, Gold, FontStyle.Bold);

            var viewport = At("Danh sách cuộn", root, 45, 293, 303, 364);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            scroller = viewport.gameObject.AddComponent<ScrollRect>();
            scroller.viewport = viewport;
            scroller.horizontal = false;
            scroller.scrollSensitivity = 38;
            scroller.movementType = ScrollRect.MovementType.Clamped;
            list = At("Các chiêu", viewport, 0, 0, 303, 364);
            scroller.content = list;
            var track = Box("Thanh cuộn", root, 352, 293, 8, 364, Background);
            track.raycastTarget = true;
            var area = Rect("Vùng kéo", track.transform);
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(1, 0);
            area.offsetMax = new Vector2(-1, 0);
            var handle = Rect("Nút kéo", area);
            handle.sizeDelta = Vector2.zero;
            var thumb = handle.gameObject.AddComponent<Image>();
            thumb.color = Line;
            var scrollbar = track.gameObject.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.targetGraphic = thumb;
            scrollbar.handleRect = handle;
            scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
            scroller.verticalScrollbar = scrollbar;

            Box("Viền sân", root, 398, 104, 1012, 572, Line);
            stageFrame = At("Sân luyện", root, 400, 106, 1008, 568);
            stageFrame.gameObject.AddComponent<RectMask2D>();
            arena = Rect("Võ đài", stageFrame);
            arena.sizeDelta = stageFrame.sizeDelta;
            visuals = new TrialVisuals(arena, font);
            var backdrop = At("Võ đài trực tiếp", arena, 0, 0, 1008, 568).gameObject.AddComponent<RawImage>();
            bool inner = PeakTraining.Mission == ChapterStep.Inner ||
                         (!PeakTraining.Battle && PeakTraining.School == "sword");
            backdrop.texture = visuals.Texture(inner ? "PixelFX/InnerCourt" : "PixelFX/Court");
            CreateLens(backdrop, cameraObject);
            backdrop.color = Color.white;
            backdrop.raycastTarget = false;

            aimView = Actor("Tâm ngắm", "PixelFX/Reticle", 52, 32);
            aimView.color = new Color(1f, .86f, .51f, .74f);
            BuildPixelCues();
            stage = new PixelStage(arena, visuals, equipment, state.Mountain);
            palmCue=Actor("Trấn Sơn Chưởng","PixelFX/"+MountainArt.Palm,1,1);
            palmCue.rectTransform.pivot=new Vector2(.5f,1-MountainArt.Seal/(float)MountainArt.CellSize);
            palmCue.enabled=false;
            visuals.FirstActor=stage.FirstActor;
            dummyLabel = ArenaLabel("Máu mục tiêu");
            allyLabel = ArenaLabel("Máu đồng môn");
            for(int i=0;i<flankLabels.Length;i++)
                flankLabels[i]=ArenaLabel("Máu đối thủ "+(i+2));

            artCaption = Label("Phong thi triển", stageFrame, 557, 23, 423, 23, "", 16, Gold, align: TextAnchor.MiddleRight);
            artName = Label("Chiêu vừa dùng", stageFrame, 535, 47, 445, 36, "", 25, TextMain, FontStyle.Bold, TextAnchor.MiddleRight);
            chainText = Label("Liên kích",stageFrame,24,431,366,63,"",19,TextMain,FontStyle.Bold,TextAnchor.MiddleLeft);
            foreach(var caption in new[]{ artCaption,artName,chainText })
            {
                var shadow = caption.gameObject.AddComponent<Outline>();
                shadow.effectColor = new Color(.009f,.029f,.041f,.93f);
                shadow.effectDistance = new Vector2(1.5f,-1.5f);
            }
            var stats = At("Chỉ số võ đài",root,419,123,293,101);
            statOverlay = stats.gameObject.AddComponent<CanvasGroup>();
            Box("Chỉ số", stats, 0, 0, 293, 101, new Color(.029f,.081f,.103f,.92f));
            (healthBar, healthText) = Bar(stats, 12, 7, 264, "Máu", Red);
            (qiBar, qiText) = Bar(stats, 12, 37, 264, "Linh lực", Blue);
            (targetBar, targetText) = Bar(stats, 12, 67, 264, "Mục tiêu", Gold);

            Box("Thông tin chiêu", root, 30, 688, 1380, 105, Panel);
            nameText = Label("Tên chiêu", root, 46, 696, 691, 32, "", 26, TextMain, FontStyle.Bold);
            metaText = Label("Công pháp", root, 48, 731, 687, 23, "", 15, Gold);
            descText = Label("Mô tả chiêu", root, 48, 752, 683, 35, "", 16, Muted);
            descText.verticalOverflow = VerticalWrapMode.Truncate;

            statusText = Label("Kết quả", root, 756, 692, 630, 26, "", 17, TextMain);
            stateText = Label("Trạng thái", root, 756, 716, 633, 24, "", 15, Muted);
            castText = Button("Thi triển", root, 756, 746, 216, 36, "SPACE · Thi triển", new Color(.17f,.38f,.35f),
                () => TryCast());
            Button("Mục tiêu phản công", root, 980, 746, 172, 36, "F · Phản công", Row, EnemyAttack);
            Button("Làm mới", root, 1161, 746, 226, 36, "R · Làm mới", Row, ResetTrial);
            Label("Điều khiển", root, 740, 69, 663, 22,
                "WASD di chuyển   ·   Chuột ngắm   ·   K đánh thường   ·   Shift né   ·   G bật hộ thể địch", 15, Muted, align: TextAnchor.MiddleRight);
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        private static RectTransform At(string name, Transform parent, float x, float y, float w, float h)
        {
            var rt = Rect(name, parent);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        private static Image Box(string name, Transform parent, float x, float y, float w, float h, Color c)
        {
            var box = At(name, parent, x, y, w, h).gameObject.AddComponent<Image>();
            box.color = c;
            box.raycastTarget = false;
            return box;
        }

        private Text Label(string name, Transform parent, float x, float y, float w, float h, string value,
            int size, Color color, FontStyle style = FontStyle.Normal, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var label = At(name, parent, x, y, w, h).gameObject.AddComponent<Text>();
            label.font = font;
            label.text = value;
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.fontStyle = style;
            label.raycastTarget = false;
            return label;
        }

        private Text Button(string name, Transform parent, float x, float y, float w, float h, string value,
            Color color, UnityEngine.Events.UnityAction callback)
        {
            var image = Box(name, parent, x, y, w, h, color);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(.88f, 1f, .95f);
            colors.pressedColor = new Color(.67f, .82f, .78f);
            colors.selectedColor = colors.normalColor;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(callback);
            return Label("Nhãn nút", image.transform, 8, 0, w - 16, h, value, 15, TextMain, FontStyle.Bold,
                TextAnchor.MiddleCenter);
        }

        private (Image, Text) Bar(Transform root, float x, float y, float width, string name, Color tint)
        {
            Label(name, root, x, y, 81, 25, name, 15, Muted);
            Box(name + " nền", root, x + 78, y + 8, 126, 9, Row);
            Image fill = Box(name + " vạch", root, x + 78, y + 8, 126, 9, tint);
            return (fill, Label(name + " số", root, x + 207, y, width - 205, 25, "", 13, TextMain,
                align: TextAnchor.MiddleRight));
        }

        private RawImage Actor(string name, string textureKey, float w, float h)
        {
            var raw = Rect(name, arena).gameObject.AddComponent<RawImage>();
            raw.rectTransform.sizeDelta = new Vector2(w, h);
            raw.texture = visuals.Texture(textureKey);
            raw.raycastTarget = false;
            return raw;
        }

        private void UpdateFormation(bool showActors)
        {
            TrialSkill skill=activeMyriad ?? crimsonSkill ?? scrollSkill ?? Current;
            bool scroll=skill.id is HeavenScroll.Id or HeavenScroll.Opener;
            bool show=showActors && (skill.id==TrialRelics.Myriad || skill.Crimson || scroll) && !PeakTraining.Battle;
            for(int i=0;i<flankLabels.Length;i++)
            {
                flankLabels[i].enabled=show;
                stage.Flank(i,show,formation[i+1],player,flankFlash[i]-Now,flankHealth[i]<=0);
            }
            if(!show) return;
            if(scroll)
            {
                var point=scrollSkill!=null ? scrollCenter : zone?.Skill.id==HeavenScroll.Opener ? zone.Point :
                    Clamp(player+Vector2.ClampMagnitude(SealAim(skill)-player,Metres(skill.range)));
                aimView.rectTransform.anchoredPosition=point;
                for(int i=0;i<formation.Length;i++)
                {
                    Text label=i==0 ? dummyLabel : flankLabels[i-1];
                    label.rectTransform.anchoredPosition=ScrollFoot(i)+Vector2.down*32;
                    label.color=Vector2.Distance(point,formation[i])<=Metres(skill.radius)?Gold:TextMain;
                    label.text=EnemyHealth(i)<=0 ? "Đã hạ" : stage.Seals[i].Held ?
                        $"Khóa không · {EnemyHealth(i):0.#}" : $"Địch {i+1} · {EnemyHealth(i):0.#}";
                }
                return;
            }
            int priority=skill.Crimson ? (crimsonSkill!=null ? crimsonSlot : CrimsonTarget(skill)) :
                activeMyriad!=null && nextLaunch>TrialRelics.Last ? bladeTargets[TrialRelics.Last] : PriorityEnemy(skill);
            aimView.enabled=priority>=0;
            if(priority>=0) aimView.rectTransform.anchoredPosition=formation[priority];
            for(int i=0;i<formation.Length;i++)
            {
                Text label=i==0 ? dummyLabel : flankLabels[i-1];
                label.rectTransform.anchoredPosition=formation[i]+Vector2.up*(stage.Relics.SideCast ? 171 : -32);
                bool inRange=InReach(i,skill);
                label.color=i==priority ? Gold : inRange ? TextMain : new Color(.68f,.72f,.75f);
                label.text=EnemyHealth(i)<=0 ? "Đã hạ" : !inRange ? "Ngoài tầm" :
                    i==0 && targetGuard>0 ? $"Hộ thể · {targetGuard:0.#}" : $"Địch {i+1} · {EnemyHealth(i):0.#}";
                if(skill.Crimson && EnemyHealth(i)>0 && brokenUntil[i]>Now) label.text+=" · Phá giáp";
            }
        }

        private Text ArenaLabel(string name)
        {
            var text = Rect(name, arena).gameObject.AddComponent<Text>();
            text.rectTransform.sizeDelta = new Vector2(150, 27);
            text.font = font;
            text.fontSize = 15;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = TextMain;
            text.raycastTarget = false;
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = Background;
            outline.effectDistance = new Vector2(1.6f, -1.6f);
            return text;
        }

        private void SelectSchool(int index, string initial = null)
        {
            if(practiceSchool>=0 && index!=practiceSchool && !(PeakTraining.Battle && index==0)) return;
            schoolIndex = Mathf.Clamp(index, 0, SchoolKeys.Length - 1);
            visibleSkills = catalog.skills.Where(s => s.group == SchoolKeys[schoolIndex]).ToArray();
            if (visibleSkills.Length == 0)
                return;
            skillIndex = initial == null ? 0 : Mathf.Max(0, System.Array.FindIndex(visibleSkills, s => s.id == initial));
            foreach (Transform child in list)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            list.sizeDelta = new Vector2(303f, Mathf.Max(364f, visibleSkills.Length * 42f));
            for (int i = 0; i < visibleSkills.Length; i++)
            {
                int key = i;
                var skill = visibleSkills[i];
                var row = Button(skill.id, list, 0, 42f * i, 303, 38, skill.id + "  " + skill.name, Row, () => Pick(key));
                if (ArtProfile(skill.id).Style != ArtForm.None)
                {
                    row.color = Gold;
                    Box("Đại chiêu", row.transform.parent, 0, 5, 3, 28, Gold);
                }
            }
            schoolText.text = visibleSkills[0].school + "   ·   " + visibleSkills.Length + " chiêu";
            scroller.verticalNormalizedPosition = 1;
            Pick(skillIndex);
        }

        private void UpdatePracticeCount()
        {
            if (practiceSchool>0)
                countText.text=$"Đã luyện {visibleSkills.Count(s=>practice.practised.Contains(s.id))} / {visibleSkills.Length} chiêu";
        }

        private void Pick(int position)
        {
            skillIndex = (position + visibleSkills.Length) % visibleSkills.Length;
            nameText.text = ArtProfile(Current.id).Style == ArtForm.None ? Current.name : "Đại chiêu  ·  " + Current.name;
            nameText.color = Tint;
            metaText.text = Current.manual + "   ·   " + Current.realm + "   ·   " + Current.target;
            descText.text = Current.description;
            countText.text = Current.id + "   /   " + catalog.skills.Length + " chiêu";
            UpdatePracticeCount();
            for (int i = 0; i < schoolButtons.Length; ++i)
                schoolButtons[i].color = i == schoolIndex ? new Color(.22f,.42f,.39f) : Row;
            foreach (Transform child in list)
            {
                if (child.gameObject.activeSelf)
                    child.GetComponent<Image>().color = child.name == Current.id ? new Color(.22f,.41f,.38f) : Row;
            }
            float scroll = Mathf.Max(0, list.sizeDelta.y - scroller.viewport.rect.height);
            if (scroll > 0)
            {
                float top = list.anchoredPosition.y;
                float rowTop = skillIndex * 42f;
                if (rowTop < top || rowTop + 42 > top + 364)
                    list.anchoredPosition = new Vector2(0, Mathf.Clamp(rowTop - 140, 0, scroll));
            }
        }

        private void ToggleFree()
        {
            // trận nhiệm vụ dùng linh lực thật: luôn tốn linh lực và có hồi chiêu, không bật thử liên tục được
            freeCast = !carried && !freeCast;
            freeText.text = carried ? "TRẬN THẬT · Tốn linh lực" : freeCast ? "THỬ LIÊN TỤC · Bật" : "THỬ LIÊN TỤC · Tắt";
        }

        private static void Value(Image image, Text label, float v, float limit)
        {
            var rt = image.rectTransform;
            rt.sizeDelta = new Vector2(126f * Mathf.Clamp01(v / limit), rt.sizeDelta.y);
            label.text = $"{Mathf.CeilToInt(v)}/{limit:0}";
        }
    }
}

