using System;
using System.Linq;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.Interaction;
using PhamNhanVanDao.Player;
using PhamNhanVanDao.SkillTrial;
using PhamNhanVanDao.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PhamNhanVanDao.World
{
    public sealed partial class SectPeaks : MonoBehaviour
    {
        internal static readonly Color Gold=new Color32(252,211,135,255);
        internal static readonly Color Ink=new Color32(13,30,36,255);
        private static readonly Color Jade=new Color32(31,100,93,255), Paper=new Color32(245,239,217,255),
            Panel=new Color32(20,44,49,255), Row=new Color32(31,62,66,255), Muted=new Color32(178,210,200,255);
        private static readonly string[] Signs={"Sơn","Vân","Hỏa","Thủy","Mộc","Nguyệt"};
        private static readonly int[] Sequence={1,0,3,4,2,5};
        private const string Inscription="Vân · Sơn · Thủy · Mộc · Hỏa · Nguyệt";
        private readonly PeakStandard[] flags=new PeakStandard[9];
        private PeakStandard quest;
        private Material unlit;
        private PeakProgress progress;
        private TrialCatalog catalog;
        private PlayerController player;
        private SectMapDisplay map;
        private DayNightCycle sky;
        private RectTransform hud, book, detail;
        private Text challenge;
        private HudCard shortcut;
        private Font font;
        private int selected, taskIndex=-1, strokes, blocks;
        private bool confirming, puzzle, ward;
        private float wardStart;
        private int frame;
        private Peak Current => Peak.All[selected];
        internal PlayerInteractor Interactor { get; private set; }
        internal bool LabelsVisible => map.Minimap.activeInHierarchy && !book.gameObject.activeSelf && !DialogueBox.IsOpen;
        internal string TaskTitle => taskIndex<0 ? "Cơ duyên" :
            Peak.All[taskIndex].Tasks[progress.Step(Peak.All[taskIndex].Group)].Title;
        internal string VisibleName(int i) => progress.Invited(Peak.All[i]) ? Peak.All[i].Name : "Mật lệnh " + (i-4);

        internal void Setup(PlayerController hero,SectMapDisplay display)
        {
            player=hero;
            map=display;
            Interactor=hero.GetComponent<PlayerInteractor>();
            sky=FindAnyObjectByType<DayNightCycle>();
            story=SaveGame.Current.story;
            progress=SaveGame.Current.peaks;
            if (!Peak.All.Any(p=>p.Group==progress.school)) progress.school="";
            // SectArts đọc Resources. Chỉ truy cập trong Setup do SectMapDisplay.Start gọi,
            // tránh khởi tạo dữ liệu chiêu thức lúc Unity đang khôi phục MonoBehaviour.
            catalog=SectArts.Catalog;
            skillGroup=Mathf.Max(0,Array.FindIndex(SectArts.Schools,g=>g[0].group=="sword"));
            selected=Mathf.Max(0,Array.FindIndex(Peak.All,p=>p.Group==progress.school));
            if (PeakTraining.Returning)
            {
                player.TeleportTo(PeakTraining.Feet);
                if(sky) sky.SetHour(PeakTraining.Hour);
                PeakTraining.Arrive();
            }
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hud=(RectTransform)new GameObject("Thanh Huyền • Bát phong",typeof(RectTransform),typeof(Canvas),
                typeof(CanvasScaler),typeof(GraphicRaycaster)).transform;
            hud.SetParent(transform,false);
            var canvas=hud.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=45;
            canvas.pixelPerfect=true;
            var scaler=hud.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1440,810);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            if (!FindAnyObjectByType<EventSystem>())
            {
                var events=new GameObject("Điều khiển sổ phong",typeof(EventSystem),typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform,false);
                events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            // các thẻ ở góc trên trái: nhiệm vụ trên cùng, dưới là sổ bái sư, túi đồ và nút hướng dẫn
            journal=HudCard.Create(hud,20,20,368,62,"J",font,OpenJournal,accent:true);
            shortcut=HudCard.Create(hud,20,90,154,58,"P",font,()=>Open(-1));
            AddBagShortcut();
            unlit=new Material(Shader.Find("Sprites/Default"));
            for(int i=0;i<flags.Length;i++)
                flags[i]=Place(i-1,i==0 ? Peak.Ceremony : Peak.All[i-1].Position);
            book=Box(hud,0,0,0,0,new Color(.01f,.035f,.045f,.78f));
            book.anchorMin=Vector2.zero;book.anchorMax=Vector2.one;book.offsetMin=book.offsetMax=Vector2.zero;
            book.gameObject.SetActive(false);
            SetupGarden();
            Refresh();
            RefreshStory();
        }

        private PeakStandard Place(int i,Vector2 point)
        {
            var flag=new GameObject(i<0 ? "Đài Bái Sư" : Peak.All[i].Name).AddComponent<PeakStandard>();
            flag.transform.SetParent(transform,false);
            flag.transform.position=point;
            var label=Label(hud,0,0,235,31,"",18,i<0 ? Gold : Peak.All[i].Color,true);
            label.rectTransform.anchorMin=label.rectTransform.anchorMax=label.rectTransform.pivot=new(.5f,.5f);
            label.alignment=TextAnchor.MiddleCenter;
            label.gameObject.AddComponent<Outline>().effectColor=Color.black;
            flag.Setup(this,i,label,unlit);
            PlaceGuide(flag,i,point);
            return flag;
        }

        private void PlaceGuide(PeakStandard standard,int slot,Vector2 point)
        {
            string role = slot switch
            {
                -3 => story.step switch
                {
                    ChapterStep.Rescue => "lao_ban_tra",
                    ChapterStep.Test or ChapterStep.Secret => "chap_su_tap_dich",
                    ChapterStep.Elder or ChapterStep.Report => "truong_lao_truyen_cong",
                    ChapterStep.Water or ChapterStep.Wood or ChapterStep.Jade or ChapterStep.Depart => "su_huynh_ngoai_mon",
                    ChapterStep.Duel or ChapterStep.Meal or ChapterStep.Greet => "chan_truyen_de_tu",
                    ChapterStep.Study or ChapterStep.Outer => "giao_tap_hoc_tap",
                    ChapterStep.Inner => "giao_dau_noi_mon",
                    _ => null
                },
                -2 => taskIndex==5 ? "gac_cong_ngoai_mon" : taskIndex==7 ? "su_huynh_ngoai_mon" : "thu_cac_tang_thu",
                -1 => "truong_lao_truyen_cong",
                0 => "giao_dau_noi_mon", 1 => "dan_su_luyen_dan", 2 => "truong_lao_thu_thap",
                3 => "chap_su_khi_cu", 4 => "dong_tu_truong_lao", 5 => "chan_truyen_de_tu",
                6 => "thu_cac_tang_thu", 7 => "chap_phap_de_tu", _ => null
            };
            if(role==null) return;
            var source=Interactable.All.OfType<Npc>().FirstOrDefault(n=>n.Id==role);
            if (!source || !source.Portrait || !source.Image) return;
            var image=new GameObject(slot>=0 ? Peak.All[slot].Mentor : "Người dẫn đường").AddComponent<SpriteRenderer>();
            image.transform.SetParent(standard.transform,false);
            image.sprite=source.Portrait;
            image.spriteSortPoint=SpriteSortPoint.Pivot;
            image.sharedMaterial=source.Image.sharedMaterial;
            image.sortingLayerID=source.Image.sortingLayerID;
            image.sortingOrder=source.Image.sortingOrder;
            if(slot>=0) image.color=Color.Lerp(Color.white,Peak.All[slot].Color,.28f);
            source.PlaceImage(image.transform,TongMonView.GroundPoint(point+new Vector2(.8f,-.24f)),true);
        }

        private void Refresh()
        {
            foreach(var flag in flags) flag.Refresh();
            if(quest)
            {
                quest.gameObject.SetActive(false);
                Destroy(quest.gameObject);
                quest=null;
            }
            if(taskIndex>=0)
            {
                Peak path=Peak.All[taskIndex];
                Vector2 point=path.Tasks[progress.Step(path.Group)].Position;
                if (!flags.Any(f=>f.Position==point) && (!waypoint || waypoint.Position!=point))
                    quest=Place(-2,point);
                book.SetAsLastSibling();
            }
            shortcut.Set("SỔ BÁI SƯ",string.IsNullOrEmpty(progress.school) ? "Chưa nhập phong" : Peak.All.First(p=>p.Group==progress.school).Name);
        }

        private void OnDestroy()
        {
            foreach(var preview in previews) if(preview) Destroy(preview);
            if(cutout) Destroy(cutout);
            if (unlit) Destroy(unlit);
        }

        private void Update()
        {
            if (!book) return;
            var keys=Keyboard.current;
            bool opened=book.gameObject.activeSelf;
            bool controls=LabelsVisible && player.enabled && !Combat.ScrollCinematic;
            ShowShortcuts(controls);
            UpdateGarden(controls);
            UpdateSkillBar(controls);
            if (!opened)
            {
                if(keys!=null && keys.tabKey.wasPressedThisFrame) OpenBag();
                else if(keys!=null && keys.vKey.wasPressedThisFrame) OpenFlames();
                else if(keys!=null && keys.bKey.wasPressedThisFrame) OpenTechniques();
                else if(keys!=null && keys.jKey.wasPressedThisFrame) OpenJournal();
                else if(keys!=null && keys.pKey.wasPressedThisFrame && LabelsVisible && player.enabled) Open(-1);
                return;
            }
            if (frame==Time.frameCount) return;
            if (keys!=null && (keys.escapeKey.wasPressedThisFrame || (inBag && keys.tabKey.wasPressedThisFrame) || (inBag && keys.bKey.wasPressedThisFrame) || keys.pKey.wasPressedThisFrame || keys.jKey.wasPressedThisFrame)) { Close(); return; }
            if(inBag)
            {
                if(viewingFlames){ ReadFlames(keys); return; }
                if(keys?.vKey.wasPressedThisFrame==true){ DrawFlames(); return; }
                if(keys?.leftArrowKey.wasPressedThisFrame==true) Browse(-1);
                else if(keys?.rightArrowKey.wasPressedThisFrame==true) Browse(1);
                else if(bagPage==BagPage.Techniques) ReadSkillKeys(keys);
                return;
            }
            if(ward)
            {
                float phase=Mathf.Repeat(Time.unscaledTime-wardStart,1.6f);
                challenge.text=$"Đợt {blocks+1} / 3     "+(phase>=.83f ? "ĐỠ NGAY" : "Chờ linh thú tới…");
                challenge.color=phase>=.83f ? Gold : Muted;
                if(keys!=null && keys.spaceKey.wasPressedThisFrame) Block();
            }
        }

        internal void Open(int index)
        {
            if (book.gameObject.activeSelf || !player.enabled || DialogueBox.IsOpen || !map.Minimap.activeInHierarchy) return;
            if(index==-3){ OpenJournal(); return; }
            if(taskIndex>=0 && (index==-2 || index>=0 && Near(Peak.All[taskIndex].Tasks[progress.Step(Peak.All[taskIndex].Group)].Position)))
                selected=taskIndex;
            else if(index>=0) selected=index;
            player.enabled=false;
            map.enabled=false;
            frame=Time.frameCount;
            book.gameObject.SetActive(true);
            Draw();
        }

        private void Close()
        {
            viewingFlames=false;
            inBag=reading=ward=puzzle=confirming=false;
            book.gameObject.SetActive(false);
            map.enabled=true;
            player.enabled=true;
            Refresh();
        }

        private bool Near(Vector2 point) => Vector2.Distance(player.transform.position,point)<=1.65f;

        private void Travel(Vector2 point)
        {
            Close();
            player.TeleportTo(point+Vector2.down);
        }

        private void Draw()
        {
            foreach(Transform child in book) {child.gameObject.SetActive(false); Destroy(child.gameObject);}
            var panel=Box(book,0,0,990,624,Ink);
            panel.anchorMin=panel.anchorMax=panel.pivot=new(.5f,.5f);
            panel.anchoredPosition=Vector2.zero;
            Box(panel,0,0,990,3,Gold);
            Label(panel,34,18,600,52,"Đại lễ bái sư",32,Paper,true);
            Button(panel,826,26,130,38,"Esc   Đóng",Row,Close);
            Label(panel,35,75,890,26,"THANH HUYỀN TÔNG     /     "+(progress.school=="" || progress.school==null ? "CHƯA CHỌN SƯ PHỤ" :
                "ĐỆ TỬ "+Peak.All.First(x=>x.Group==progress.school).Name.ToUpperInvariant()),15,Gold,true);
            for(int i=0;i<Peak.All.Length;i++)
            {
                int slot=i;
                Peak p=Peak.All[i];
                int y=123+54*i+(i>=5 ? 20 : 0);
                if(i==5) Box(panel,32,y-14,300,1,Row);
                string suffix=p.Group==progress.school ? "   ·   Đã bái sư" : i>=5 && progress.Invited(p) ? "   ·   Có thư" : "";
                Button(panel,32,y,300,47,VisibleName(i)+suffix,i==selected ? Jade : Row,()=>{
                    selected=slot;
                    confirming=puzzle=ward=false;
                    Draw();
                });
                Box(panel,32,y,4,47,p.Color);
            }
            detail=Box(panel,355,123,602,445,Panel);
            Peak peak=Current;
            bool ready=progress.Invited(peak);
            Label(detail,26,17,550,52,VisibleName(selected),29,peak.Color,true);
            Label(detail,27,74,550,28,ready ? peak.Mentor+"    /    "+peak.Place :
                $"Cơ duyên    /    {progress.Step(peak.Group)} trên {peak.Tasks.Length} chặng",18,Gold);
            Box(detail,27,117,548,1,Row);
            if(!ready) DrawTask();
            else if(confirming) Confirm();
            else DrawPeak();
            Label(panel,33,579,920,28,"P   Sổ bái sư        E   Tương tác tại cờ        M   Bản đồ        N   Chuyển ngày đêm",16,Muted);
        }

        private void DrawPeak()
        {
            var p=Current;
            var skills=catalog.skills.Where(s=>s.group==p.Group).ToArray();
            int known=skills.Count(s=>progress.practised.Contains(s.id));
            Label(detail,27,128,544,85,p.Lesson,19,Paper);
            Label(detail,27,223,540,33,$"Đã luyện {known}/{skills.Length} chiêu",19,p.Color,true);
            Box(detail,27,265,545,6,Row);
            if(known>0) Box(detail,27,265,545f*known/skills.Length,6,p.Color);
            if(!story.CanJoin)
            {
                Label(detail,27,283,545,71,"Lễ bái sư mở sau thí luyện Nội Môn. Bạn vẫn có thể tìm thư mời của ba phong ẩn.",17,Muted);
                Button(detail,27,367,545,51,"Xem nhiệm vụ",Jade,()=>{reading=true; DrawJournal();});
                return;
            }
            bool member=progress.school==p.Group && story.step!=ChapterStep.Vow;
            bool here=Near(p.Position);
            string note=member ? (here ? "Đã tới sân của phong. Nhấn Esc trong sân luyện để trở về." : "Tới cờ của phong rồi nhấn E để vào sân luyện.") :
                Near(Peak.Ceremony) ? "Đang ở Đài Bái Sư. Mỗi lần chỉ theo một sư phụ chính." :
                "Bái sư tại Sân Triệu Tập trong Nội Môn. Tới cờ vàng rồi nhấn E.";
            Label(detail,27,283,545,71,note,17,Muted);
            if(member)
            {
                Button(detail,27,367,545,51,here ? "Vào sân luyện" : "Tới "+p.Name,Jade,()=>{
                    if(!Near(p.Position)) { Travel(p.Position); return; }
                    PeakTraining.Enter(p.Group,player.transform.position,sky ? sky.Hour : 8,
                        story.step==ChapterStep.Lesson ? ChapterStep.Lesson : ChapterStep.Home);
                });
                return;
            }
            Button(detail,27,367,258,51,"Thăm "+p.Name,Row,()=>Travel(p.Position));
            Button(detail,298,367,274,51,Near(Peak.Ceremony) ? "Xin bái sư" : "Tới Đài Bái Sư",Jade,()=>{
                if(!Near(Peak.Ceremony)) Travel(Peak.Ceremony);
                else { confirming=true; Draw(); }
            });
        }

        private void Confirm()
        {
            string msg=(string.IsNullOrEmpty(progress.school) || progress.school==Current.Group) ? "Ghi tên vào môn hạ "+Current.Mentor+"?" :
                "Rời phong hiện tại để theo "+Current.Mentor+"? Sổ vẫn lưu các chiêu bạn đã luyện.";
            Label(detail,27,140,540,112,msg,23,Paper,true);
            Label(detail,27,264,540,72,"Sau khi nhập phong, bạn sẽ được đưa tới cờ của phong. Nhấn E để bắt đầu luyện tập.",18,Muted);
            Button(detail,27,367,205,51,"Quay lại",Row,()=>{ confirming=false;Draw(); });
            Button(detail,245,367,328,51,"Gia nhập "+Current.Name,Jade,()=>{
                if(story.CanJoin && Near(Peak.Ceremony) && progress.Join(Current))
                {
                    taskIndex=-1;
                    if(story.step==ChapterStep.Vow)
                    {
                        story.pupil=Current.Group;
                        story.Next();
                    }
                    RefreshStory();
                    Travel(Current.Position);
                }
            });
        }

        private void DrawTask()
        {
            var peak=Current;
            int step=progress.Step(peak.Group);
            var task=peak.Tasks[step];
            Label(detail,27,130,535,45,task.Title,24,Paper,true);
            if(puzzle)
            {
                Label(detail,27,187,545,65,Inscription+"\nĐã ghép "+strokes+" / 6 nét. Sai thứ tự sẽ bắt đầu lại.",17,Gold);
                for(int i=0;i<6;i++)
                {
                    int key=i;
                    Button(detail,27+184*(i%3),270+65*(i/3),173,52,Signs[i],Jade,()=>{
                        strokes=Sequence[strokes]==key ? strokes+1 : 0;
                        if(strokes==6) CompleteTask(); else Draw();
                    });
                }
                return;
            }
            if(ward)
            {
                Label(detail,27,192,535,61,"Bấm Space hoặc nút bên dưới khi chữ vàng xuất hiện. Bấm sớm sẽ phải giữ lại từ đợt đầu.",18,Paper);
                challenge=Label(detail,27,273,530,64,"Chuẩn bị",25,Gold,true);
                Button(detail,27,367,545,51,"Space   ·   Đỡ đòn",Jade,Block);
                return;
            }
            Label(detail,27,180,545,103,task.Detail,19,Paper);
            bool here=Near(task.Position);
            bool night=peak.Group=="shadow" && step==0 && (!sky || !sky.IsNight);
            string hint=here ? night ? "Đóng sổ rồi nhấn N để chuyển sang đêm." : "Đã tới nơi. Có thể thực hiện ngay." :
                "Tới địa điểm rồi nhấn E ở cờ hoặc mở lại sổ bằng P.";
            if(peak.Group=="rune" && step==1 && here) hint=Inscription;
            Label(detail,27,289,545,62,hint,17,Muted);
            if(here && night)
            {
                if(sky) Button(detail,27,367,545,51,"Chờ tới ca đêm",Jade,()=>{sky.SetNight(true);Draw();});
                return;
            }
            Button(detail,27,367,545,51,here ? task.Action : "Tới địa điểm",Jade,()=>{
                if(!Near(task.Position))
                {
                    taskIndex=selected;
                    Travel(task.Position);
                    return;
                }
                if(peak.Group=="shadow" && step==0 && (!sky || !sky.IsNight)) { Draw();return; }
                if(peak.Group=="rune" && step==2) { puzzle=true; strokes=0; Draw(); }
                else if(peak.Group=="guard" && step==1)
                {
                    ward=true; blocks=0; wardStart=Time.unscaledTime; Draw();
                }
                else CompleteTask();
            });
        }

        private void Block()
        {
            if(!ward) return;
            bool success=Mathf.Repeat(Time.unscaledTime-wardStart,1.6f)>=.83f;
            blocks=success ? blocks+1 : 0;
            wardStart=Time.unscaledTime;
            if(blocks>=3) CompleteTask();
        }

        private void CompleteTask()
        {
            progress.Advance(Current);
            puzzle=ward=false;
            taskIndex=progress.Invited(Current) ? -1 : selected;
            Refresh();
            Draw();
        }

        private static RectTransform Rect(Transform parent,float x,float y,float width,float height)
        {
            var rect=(RectTransform)new GameObject("Sổ phong",typeof(RectTransform)).transform;
            rect.SetParent(parent,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
            rect.anchoredPosition=new Vector2(x,-y);
            rect.sizeDelta=new Vector2(width,height);
            return rect;
        }

        private static RectTransform Box(Transform parent,float x,float y,float w,float h,Color c)
        {
            var r=Rect(parent,x,y,w,h);
            var image=r.gameObject.AddComponent<Image>();
            image.color=c;
            return r;
        }

        private Text Label(Transform parent,float x,float y,float w,float h,string value,int size,Color c,bool bold=false)
        {
            var t=Rect(parent,x,y,w,h).gameObject.AddComponent<CrispLabel>();
            t.font=font;t.text=value;t.color=c;t.fontSize=size;
            t.fontStyle=bold ? FontStyle.Bold : FontStyle.Normal;
            t.alignment=TextAnchor.MiddleLeft;
            t.raycastTarget=false;
            return t;
        }

        private Text Button(Transform parent,float x,float y,float w,float h,string caption,Color color,Action action)
        {
            var rect=Box(parent,x,y,w,h,color);
            var btn=rect.gameObject.AddComponent<Button>();
            btn.targetGraphic=rect.GetComponent<Image>();
            btn.navigation=new Navigation { mode=Navigation.Mode.None };
            btn.onClick.AddListener(()=>action());
            var text=Label(rect,0,0,w,h,caption,18,Paper,true);
            text.alignment=TextAnchor.MiddleCenter;
            return text;
        }
    }
}

