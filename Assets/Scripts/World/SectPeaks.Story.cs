using System;
using PhamNhanVanDao.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using PhamNhanVanDao.UI;
using UnityEngine.UI;

namespace PhamNhanVanDao.World
{
    public sealed partial class SectPeaks
    {
        private SectStory story;
        private HudCard journal;
        private bool reading;
        private PeakStandard waypoint;

        private string Chapter => story.step<ChapterStep.Jade ? "I    /    Phàm nhân cầu đạo" :
            story.step<ChapterStep.Elder ? "II    /    Ngoại môn tranh phong" : "III    /    Hạ sơn vấn đạo";
        private bool IsNightTask => story.step is ChapterStep.Breath or ChapterStep.Tower;
        private Peak Master => Array.Find(Peak.All,p=>p.Group==progress.school);
        private Vector2 Destination => story.step==ChapterStep.Lesson && Master!=null ? Master.Position : story.Read().At;

        private void RefreshStory()
        {
            if(waypoint)
            {
                waypoint.gameObject.SetActive(false);
                Destroy(waypoint.gameObject);
                waypoint=null;
            }
            if(story.Ended) journal.Set("HỒI KÝ","Đã hoàn thành");
            else journal.Set("NHIỆM VỤ",story.Read().Title);
            if(story.Started && !story.Ended && story.step!=ChapterStep.Lesson && story.step!=ChapterStep.Vow)
            {
                if(quest && quest.Position==Destination)
                {
                    quest.gameObject.SetActive(false);
                    Destroy(quest.gameObject);
                    quest=null;
                }
                waypoint=Place(-3,Destination);
                book.SetAsLastSibling();
            }
        }

        private void OpenJournal()
        {
            if(!LabelsVisible || !player.enabled) return;
            player.enabled=false;
            map.enabled=false;
            reading=true;
            frame=Time.frameCount;
            book.gameObject.SetActive(true);
            DrawJournal();
        }

        private void DrawJournal()
        {
            foreach(Transform child in book) {child.gameObject.SetActive(false);Destroy(child.gameObject);}
            var page=story.Read();
            var panel=Box(book,0,0,996,603,Ink);
            panel.anchorMin=panel.anchorMax=panel.pivot=new(.5f,.5f);
            panel.anchoredPosition=Vector2.zero;
            Box(panel,0,0,996,3,Gold);
            Label(panel,35,21,590,32,"PHÀM NHÂN VẤN ĐẠO     /     "+(sideTab ? "NHIỆM VỤ PHỤ" : Chapter.ToUpperInvariant()),16,Gold,true);
            Button(panel,636,20,186,37,sideTab ? "Chính tuyến" : SideTabCaption,sideTab ? Row : Jade,()=>{sideTab=!sideTab;DrawJournal();});
            Button(panel,834,20,130,37,"Esc   Đóng",Row,Close);
            if(sideTab){DrawSideQuests(panel);return;}
            Label(panel,33,65,914,55,page.Title,34,Paper,true);
            Label(panel,36,120,915,30,page.Place,18,Muted);
            Box(panel,35,163,925,1,Row);
            var card=Box(panel,35,184,606,277,Panel);
            Box(card,0,0,4,277,Jade);
            Label(card,24,13,550,38,story.step==ChapterStep.Lesson && Master!=null ? Master.Mentor : page.Speaker,21,Gold,true);
            Label(card,24,62,556,201,page.Words,20,Paper).alignment=TextAnchor.UpperLeft;
            Label(panel,675,184,286,36,"HÀNH TRÌNH",16,Gold,true);
            string path=GameHud.RealmText(SaveGame.Player.realm,SaveGame.Player.stage);
            if(!string.IsNullOrEmpty(story.pupil) && Master!=null) path+="   ·   "+Master.Name;
            Label(panel,675,221,290,53,path,19,Paper,true);
            Label(panel,675,276,287,32,$"{story.merit} cống hiến",18,Muted);
            Label(panel,675,317,286,114,$"Lâm An     {story.friendship:+0;-0;0} thân tình\nTriệu Vũ     {story.rivalry:+0;-0;0} hiềm khích\nTông môn     {story.trust:+0;-0;0} tín nhiệm",17,Muted);
            float ratio=(float)story.step/(int)ChapterStep.End;
            Box(panel,675,447,279,5,Row);
            if(ratio>0) Box(panel,675,447,279*ratio,5,Gold);
            bool here=!story.Started || story.Ended || Near(Destination);
            string goal=story.CultivationGoal(SaveGame.Player);
            if(!here)
                Button(panel,35,486,925,52,"Tới địa điểm nhiệm vụ",Jade,()=>Travel(Destination));
            else if(IsNightTask && sky && !sky.IsNight)
                Button(panel,35,486,925,52,"Đợi đến đêm",Jade,()=>{sky.SetNight(true); DrawJournal();});
            else if(goal!=null)
                Button(panel,35,486,925,52,"Nhập định   ·   Tu luyện đến "+goal,Jade,()=>{
                    Close();
                    GameHud.Instance.BeginCultivation();
                });
            else
            {
                float w=(925-12*(page.Actions.Length-1))/page.Actions.Length;
                for(int i=0;i<page.Actions.Length;i++)
                {
                    int choice=i;
                    Button(panel,35+i*(w+12),486,w,52,page.Actions[i],i==0 ? Jade : Row,()=>Choose(choice));
                }
            }
            string hint=!here ? "Đến nơi, nhấn E bên cờ hoặc J để tiếp tục." :
                goal!=null ? "Đủ tu vi, nhấn Space để đột phá. Nhấn C để xuất định rồi mở lại nhật ký." :
                story.Combat ? "Đánh bại đối thủ rồi nhấn Esc để về. Nhấn R nếu muốn thử lại." :
                story.step==ChapterStep.Home ? "Khi bắt đầu cốt truyện, lễ bái sư sẽ mở sau khảo hạch Nội Môn." :
                "Tự lưu sau mỗi chặng     /     J   Nhật ký     /     P   Sổ bái sư";
            Label(panel,35,550,922,33,hint,16,Muted);
        }

        private void Choose(int choice)
        {
            if(!reading) return;
            if(story.Ended){Close();return;}
            if(story.Started && !Near(Destination)) return;
            if(IsNightTask && sky && !sky.IsNight){DrawJournal();return;}
            if(story.step==ChapterStep.Vow)
            {
                reading=false;
                Draw();
                return;
            }
            if(story.step==ChapterStep.Lesson || story.Combat)
            {
                string group=story.step<ChapterStep.Vow ? "common" : progress.school;
                PeakTraining.Enter(group,player.transform.position,sky ? sky.Hour : 8,story.step);
                return;
            }
            if(story.step==ChapterStep.Meal && choice==0 && progress.guard==0)
                progress.Advance(Array.Find(Peak.All,p=>p.Group=="guard"));
            story.Next(choice);
            RefreshStory();
            Refresh();
            DrawJournal();
        }
    }
}

