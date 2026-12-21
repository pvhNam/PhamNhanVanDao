using System.Linq;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.Quests;
using UnityEngine;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Trang nhiệm vụ phụ trong sổ J: bên trái danh sách (đang làm, có thể nhận, đã xong), bên phải chi tiết nhiệm vụ
    /// đang chọn với mục tiêu, phần thưởng và nút tới nơi. Dữ liệu đọc từ <see cref="QuestBook"/>.
    /// </summary>
    public sealed partial class SectPeaks
    {
        private bool sideTab;
        private string sideSelected;

        private string SideTabCaption
        {
            get
            {
                int active = QuestBook.Active.Count();
                return active > 0 ? $"Nhiệm vụ phụ  ({active})" : "Nhiệm vụ phụ";
            }
        }

        private void DrawSideQuests(RectTransform panel)
        {
            var list = QuestBook.Listed();
            Label(panel,35,550,922,33,"Gặp người có dấu ! để nhận việc, dấu ? để trả nhiệm vụ.     "+
                $"Tu vi còn lại  {SaveGame.Player.FreeXP}     ·     Tổng tích lũy  {SaveGame.Player.cultivationXP}",16,Muted);
            if(list.Count==0)
            {
                Label(panel,35,90,925,60,"Chưa có nhiệm vụ phụ nào. Đi dạo quanh tông môn, ai cần giúp sẽ có dấu ! trên đầu.",20,Paper);
                return;
            }
            var quest=list.FirstOrDefault(q=>q.Id==sideSelected) ?? list[0];
            sideSelected=quest.Id;

            for(int i=0;i<list.Count && i<8;i++)
            {
                var item=list[i];
                var stage=QuestBook.StageOf(item);
                string tag=stage switch { QuestStage.Active=>"Đang làm", QuestStage.Available=>"Có thể nhận", _=>"Đã xong" };
                var row=Button(panel,35,75+i*56,300,48,"",item==quest ? Jade : Row,()=>{sideSelected=item.Id;DrawJournal();});
                var box=row.rectTransform.parent;
                Label(box,14,4,272,24,item.Title,17,stage==QuestStage.Done ? Muted : Paper,true);
                Label(box,14,25,272,19,tag,13,stage==QuestStage.Active ? Gold : Muted);
            }

            var card=Box(panel,352,75,608,400,Panel);
            Box(card,0,0,4,400,Jade);
            var current=QuestBook.StageOf(quest);
            Label(card,24,12,560,34,quest.Title,26,Paper,true);
            string giver=QuestBook.NpcName(quest.giver);
            Label(card,24,48,560,24,current switch
            {
                QuestStage.Active=>"Đang làm     ·     "+giver+" giao",
                QuestStage.Available=>"Có thể nhận     ·     tìm "+giver,
                _=>"Đã hoàn thành     ·     "+giver+" giao"
            },16,Muted);
            var summary=Label(card,24,80,560,78,quest.summary,17,Paper);
            summary.alignment=TextAnchor.UpperLeft;

            Label(card,24,166,560,24,"MỤC TIÊU",15,Gold,true);
            float y=194;
            var record=QuestBook.RecordOf(quest);
            if(current==QuestStage.Available)
                Label(card,24,y,560,26,"Nói chuyện với "+giver+" để nhận việc.",17,Paper);
            else
            {
                int reached=record!=null ? Mathf.Min(record.objective,quest.objectives.Length) : 0;
                for(int i=0;i<=reached && i<quest.objectives.Length && y<320;i++)
                {
                    var objective=quest.objectives[i];
                    bool done=i<reached;
                    string text=QuestBook.ObjectiveText(objective);
                    if(!done && objective.Needed>1) text+=$"  ({record.count}/{objective.Needed})";
                    Label(card,24,y,560,26,(done ? "√  " : "»  ")+text,17,done ? Muted : Paper);
                    y+=30;
                }
            }

            Label(card,24,324,560,24,"PHẦN THƯỞNG",15,Gold,true);
            Label(card,24,352,560,30,QuestBook.RewardText(quest),17,Paper);

            // nút tới nơi: chỗ người giao (chưa nhận) hoặc chỗ của mục tiêu đang làm
            Vector2 spot=default;
            string where=null;
            if(current==QuestStage.Available && QuestBook.TryFront(quest.giver,out spot)) where=giver;
            else if(current==QuestStage.Active && QuestBook.TryCurrent(quest,out var now,out _) && QuestBook.TryLocate(now,out spot))
                where=now.kind==ObjectiveKind.Talk ? QuestBook.NpcName(now.target) : now.target;
            if(where!=null && !Near(spot))
                Button(panel,35,486,925,52,"Tới chỗ "+where,Jade,()=>{Close();player.TeleportTo(spot);});
            else if(current==QuestStage.Active)
                Label(panel,35,486,925,52,where!=null ? "Bạn đang ở đúng chỗ." : "Mục tiêu này không cần tới nơi nào: làm xong sẽ tự ghi vào sổ.",17,Muted)
                    .alignment=TextAnchor.MiddleCenter;
        }
    }
}
