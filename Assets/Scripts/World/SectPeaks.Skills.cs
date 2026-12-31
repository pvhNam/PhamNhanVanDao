using System;
using PhamNhanVanDao.SkillTrial;
using PhamNhanVanDao.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PhamNhanVanDao.World
{
    public sealed partial class SectPeaks
    {
        private int skillGroup;
        private int skillIndex;
        private RectTransform skillBar;
        private readonly Text[] hotLabels = new Text[5];
        private readonly Text[] hotKeys = new Text[5];
        private Text combatInfo;
        private string lastInfo="";
        private SectCombat Combat => player.Actions.Combat;
        private TrialSkill[] GroupSkills => SectArts.Schools[skillGroup];
        private TrialSkill Highlight => GroupSkills[skillIndex];

        private void OpenTechniques()
        {
            if(BeginBag()) DrawTechniques();
        }

        private void ChangeSkillGroup(int step)
        {
            int count=SectArts.Schools.Length;
            skillGroup=(skillGroup+step+count)%count;
            skillIndex=0;
            DrawTechniques();
        }

        private void ReadSkillKeys(Keyboard keys)
        {
            if(keys==null) return;
            for(int i=0;i<5;i++)
                if(keys[(Key)((int)Key.Digit1+i)].wasPressedThisFrame){ Assign(i); return; }
            if(keys.enterKey.wasPressedThisFrame) CastNow();
        }

        private void Assign(int slot)
        {
            Combat.Bind(slot,Highlight);
            DrawTechniques();
        }

        private void CastNow()
        {
            var art=Highlight;
            Close();
            Combat.Request(art);
        }

        private static string MountainHint(SectCombat c)
        {
            int slot=Array.IndexOf(c.Slots,c.Mountain.Art);
            string key=slot<0 ? "B → Enter" : (slot+1).ToString();
            string action=c.Mountain.Used ? "Đã dùng Thiên Thủ" : key+" Thiên Thủ";
            return $"Miễn nhiễm {Mathf.CeilToInt(c.Mountain.Remaining)} s   ·   K đánh chưởng   ·   {action}";
        }

        private void EquipCrimson()
        {
            skillGroup=Array.FindIndex(SectArts.Schools,g=>g[0].group=="sword");
            skillIndex=Array.FindIndex(GroupSkills,s=>s.Crimson);
            for(int i=0;i<5;i++) Combat.Bind(i,SectArts.ById["HA01-"+(i+1)]);
            DrawTechniques();
        }

        private void DrawTechniques()
        {
            CleanupPanel();
            bagPage=BagPage.Techniques;
            var panel=Frame(book,0,0,1390,758,Brass,Night).parent as RectTransform;
            panel.anchorMin=panel.anchorMax=panel.pivot=new Vector2(.5f,.5f);
            panel.anchoredPosition=Vector2.zero;
            var current=Highlight;
            var color=SectArts.Tint(current.group);
            Label(panel,32,15,258,52,"Chiêu thức  /  "+SectArts.Catalog.skills.Length,26,Paper,true);
            Button(panel,295,21,292,46,"Huyết Ảnh  ·  Gán 1 – 5",new Color32(130,32,52,255),EquipCrimson);
            Button(panel,604,21,268,46,Combat.FreePractice?"Luyện thử  ·  Miễn phí":"Dùng khí và hồi chiêu",
                Combat.FreePractice?Jade:Row,()=>{Combat.FreePractice=!Combat.FreePractice;Combat.ResetPractice();DrawTechniques();});
            Button(panel,888,21,137,46,"V   Dị hỏa",Jade,DrawFlames);
            Button(panel,1034,21,137,46,"Túi trữ vật",Panel,OpenWeapons);
            Button(panel,1190,21,169,46,"B    Đóng",Row,Close);
            Box(panel,28,84,1334,1,Border);
            Label(panel,32,94,226,39,"TU LUYỆN",17,Brass,true);
            for(int i=0;i<SectArts.Schools.Length;i++)
            {
                int group=i;
                var list=SectArts.Schools[i];
                var b=Button(panel,30,140+i*51,229,45,"    "+list[0].school,group==skillGroup?Jade:Panel,()=>{
                    skillGroup=group;skillIndex=0;DrawTechniques();
                });
                b.alignment=TextAnchor.MiddleLeft;
                b.color=SectArts.Tint(list[0].group);
                Center(panel,211,140+i*51,45,45,list.Length.ToString(),16,Paper,true);
                if(group==skillGroup) Box(panel,30,140+i*51,4,45,color);
            }
            var entries=GroupSkills;
            int start=skillIndex/10*10;
            Label(panel,282,94,406,39,current.school.ToUpperInvariant()+"   /   "+entries.Length,17,color,true);
            if(entries.Length>10)
                Button(panel,702,96,133,35,start>0?"‹  Trang trước":"Trang sau  ›",Row,()=>{skillIndex=start==0?10:0;DrawTechniques();});
            for(int i=0;i<Mathf.Min(10,entries.Length-start);i++)
            {
                int index=start+i, x=281+i%2*283, y=140+i/2*92;
                var art=entries[index];
                bool active=index==skillIndex;
                var card=Frame(panel,x,y,273,85,active?color:Border,Night);
                var face=Button(card,0,0,271,83,"",active?Jade:Panel,()=>{skillIndex=index;DrawTechniques();}).transform.parent;
                var title=Label(face,12,6,247,43,art.name,20,Paper,true);
                title.resizeTextForBestFit=true;title.resizeTextMinSize=16;title.resizeTextMaxSize=20;
                int slot=Array.IndexOf(Combat.Slots,art);
                Label(face,12,48,243,27,slot>=0 ? "Phím "+(slot+1)+"    ·    "+art.realm : art.realm,16,slot>=0?Brass:Fog);
            }
            var detailBox=Frame(panel,863,99,496,491,Border,new Color32(19,36,39,255));
            Label(detailBox,22,13,450,30,current.manual,18,color,true);
            var name=Label(detailBox,20,48,456,57,current.name,31,Paper,true);
            name.resizeTextForBestFit=true; name.resizeTextMinSize=21; name.resizeTextMaxSize=31;
            Box(detailBox,22,115,450,1,Border);
            var copy=Label(detailBox,22,134,451,147,current.description,20,Paper);
            copy.alignment=TextAnchor.UpperLeft;
            copy.resizeTextForBestFit=true;copy.resizeTextMinSize=16;copy.resizeTextMaxSize=20;
            Label(detailBox,22,287,450,38,$"Tầm {current.range:0.#} m    ·    {Combat.Cost(current):0.#} khí    ·    Hồi {current.cd} giây",19,Brass,true);
            Label(detailBox,22,324,448,76,Combat.FreePractice ?
                "Luyện thử trên người rơm. Không tốn linh lực, không tính tiến độ bái sư." :
                "Tiêu linh lực và tính hồi chiêu. Các chiêu hỗ trợ áp dụng lên bản thân.",18,Fog);
            Button(detailBox,21,412,450,56,"Enter    Thi triển ngay",Jade,CastNow).fontSize=21;
            Box(panel,30,605,1330,1,Border);
            Label(panel,30,609,1320,36,"Chọn chiêu rồi nhấn 1 – 5 để gán phím.     T đặt bia    ·    Shift + T bia bền    ·    Alt + T bia bay 5.000 máu",17,Fog);
            for(int i=0;i<5;i++)
            {
                int slot=i;
                var art=Combat.Slots[i];
                var b=Button(panel,30+i*268,650,257,77,"",art==current?Jade:Row,()=>Assign(slot));
                Label(b.transform.parent,12,7,35,60,(i+1).ToString(),23,Brass,true);
                Center(b.transform.parent,44,4,202,68,art.name,18,Paper,true);
            }
            book.SetAsLastSibling();
        }

        private void OpenWeapons() => DrawBag(BagPage.Swords,Equipped(BagPage.Swords));

        private void UpdateSkillBar(bool visible)
        {
            if(!skillBar)
            {
                skillBar=Box(hud,0,0,668,64,new Color32(7,19,21,234));
                skillBar.anchorMin=skillBar.anchorMax=skillBar.pivot=new Vector2(.5f,0);
                skillBar.anchoredPosition=new Vector2(0,19);
                Button(skillBar,5,5,65,54,"B\nChiêu",Jade,OpenTechniques).fontSize=16;
                for(int i=0;i<5;i++)
                {
                    int slot=i;
                    var b=Button(skillBar,74+i*118,5,114,54,"",Row,()=>Combat.Request(Combat.Slots[slot]));
                    hotKeys[i]=Center(b.transform.parent,0,0,25,54,(i+1).ToString(),17,Brass,true);
                    hotLabels[i]=Center(b.transform.parent,23,1,89,52,"",16,Paper,true);
                }
                var tip=Box(skillBar,66,-47,536,38,new Color32(8,23,26,236));
                tip.GetComponent<Image>().raycastTarget=false;
                combatInfo=Center(tip,5,0,526,38,"",18,Paper,true);
                book.SetAsLastSibling();
            }
            if(skillBar.gameObject.activeSelf!=visible) skillBar.gameObject.SetActive(visible);
            if(!visible) return;
            for(int i=0;i<5;i++)
            {
                var s=Combat.Slots[i];
                float left=Combat.Cooldown(s);
                if(s.id==MountainArt.Id && Combat.Manifesting)
                {
                    hotLabels[i].text=Combat.Mountain.Used?"Đã dùng":"Thiên Thủ";
                    hotLabels[i].color=Combat.Mountain.Used?Muted:Brass;
                    hotKeys[i].color=Mint;
                    continue;
                }
                if(s.IsLotus && !SectCombat.LotusCharged && Combat.Skill!=s)
                {
                    hotLabels[i].text="Kim Liên\n"+SectCombat.QiPercent+"% khí";
                    hotLabels[i].color=Muted;
                    hotKeys[i].color=Brass;
                    continue;
                }
                hotLabels[i].text=left>0 ? Mathf.CeilToInt(left)+" s" : s.name;
                hotLabels[i].color=left>0?Muted:Combat.Skill==s?Color.white:s.IsFlame?s.FlameTint:SectArts.Tint(s.group);
                hotKeys[i].color=Combat.Skill==s?Mint:Brass;
            }
            var c=Combat;
            string info=c.Manifesting ? MountainHint(c) :
                c.Myriad ? $"{c.Skill.name}    {c.Landed} / {TrialRelics.Count}" :
                c.MessageUntil>Time.time ? c.Message :
                c.GuardTime>Time.time ? "Hộ thể   +"+c.Barrier :
                c.EmpowerTime>Time.time ? "Cường hóa   +12% sát thương" :
                c.HiddenTime>Time.time ? "Ẩn thân" :
                c.MarkId!=null ? "Đã lưu mốc" :
                c.Field!=null ? c.Field.name : "";
            if(lastInfo!=info){ combatInfo.text=info; lastInfo=info; }
            bool showInfo=info!="" && !GameHud.GuideOpen;
            if(combatInfo.transform.parent.gameObject.activeSelf!=showInfo)
                combatInfo.transform.parent.gameObject.SetActive(showInfo);
        }
    }
}
