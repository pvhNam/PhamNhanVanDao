using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using PhamNhanVanDao.Items;
using PhamNhanVanDao.UI;
using UnityEngine.UI;

namespace PhamNhanVanDao.World
{
    public sealed partial class SectPeaks
    {
        private HudCard bagButton;
        private RectTransform guideButton;
        private bool inBag;
        private enum BagPage { Swords, Robes, Supplies, Keepsakes }
        private static readonly string[] BagTabs = {"Linh kiếm", "Trang phục", "Vật phẩm", "Kỷ vật"};
        private readonly Material[] previews = new Material[5];
        private Sprite portrait;

        private readonly struct Entry
        {
            public readonly string icon, title, group, description;
            public readonly int count;
            // vật phẩm trong túi (ItemDefinition); null với kiếm, áo, ngọc bội, phù và kỷ vật theo cốt truyện
            public readonly ItemDefinition item;
            public Entry(string art,string name,string category,string detail,int quantity=1)
            {
                icon=art; title=name; group=category; description=detail; count=quantity; item=null;
            }
            public Entry(ItemDefinition owned,int quantity)
            {
                icon=owned.iconKey; title=owned.title; group=ItemBook.KindText(owned.kind);
                description=owned.description; count=quantity; item=owned;
            }
        }

        // ô cuối của mỗi trang thành nút sang trang khi túi có hơn 9 món
        private const int BagSlots=9;

        private void AddBagShortcut()
        {
            portrait=player.GetComponentInChildren<Player.PlayerSpriteAnimation>(true).Portrait;
            bagButton=HudCard.Create(hud,182,90,154,58,"Tab",font,OpenBag);
            // phím hành động (nhảy, bay, đâm kiếm…) nằm trong bảng hướng dẫn, mở bằng nút này hoặc phím H
            guideButton=HudCard.Icon(hud,344,97,44,UiKit.GuideIcon(),"H",font,GameHud.ToggleGuide);
        }

        private void ShowShortcuts(bool show)
        {
            journal.Show(show);
            shortcut.Show(show);
            bagButton.Show(show);
            if(guideButton.gameObject.activeSelf!=show) guideButton.gameObject.SetActive(show);
            if(!show) return;
            float boost=player.Actions.Bag.Boost;
            if(boost>0) bagButton.Set("TÚI TRỮ VẬT",$"Tăng tốc {Mathf.CeilToInt(boost)}s",Gold);
            else bagButton.Set("TÚI TRỮ VẬT","Trang bị, vật phẩm",Muted);
        }

        private void OpenBag()
        {
            if(!LabelsVisible || !player.enabled) return;
            player.enabled=false;
            map.enabled=false;
            inBag=true;
            frame=Time.frameCount;
            book.gameObject.SetActive(true);
            DrawBag(BagPage.Swords,player.Actions.Bag.sword);
        }

        private List<Entry> Belongings(BagPage page)
        {
            var bag=player.Actions.Bag;
            if(page==BagPage.Swords) return new List<Entry>
            {
                new("KimVan","Kim Vân","Linh kiếm","Sắc vàng tựa nắng xuyên mây. Khi ngự kiếm, một dải sáng vàng theo sau bước chân."),
                new("BangTam","Băng Tâm","Linh kiếm","Thân kiếm trong như băng trên đỉnh núi. Khi ngự kiếm và xuất chiêu, kiếm khí tỏa ánh lam."),
                new("TuTinh","Tử Tinh","Linh kiếm","Ánh tím kết từ thạch anh dưới đáy động. Trên đường bay còn vương một vệt sáng màu hoa tử đằng."),
                new("HacLong","Hắc Long","Linh kiếm","Lưỡi kiếm đen như mực, giữa sống kiếm ẩn một đường vảy rồng ánh chàm.")
            };
            if(page==BagPage.Robes) return new List<Entry>
            {
                new("robe","Thanh Vân","Đạo bào","Áo xanh viền chỉ vàng của đệ tử Thanh Huyền Tông. Đây là bộ đồ bạn mặc khi lên núi."),
                new("robe","Hồng Liên","Đạo bào","Màu đỏ của cánh sen bên lò đan. Cổ áo và hai tay áo vẫn giữ đường chỉ vàng."),
                new("robe","Trúc Ảnh","Đạo bào","Áo xanh ngọc nhuộm bằng lá trúc non, thường thấy ở những đệ tử trông coi vườn thuốc."),
                new("robe","Tử Hà","Đạo bào","Màu tím của mây chiều phủ trên mái Tháp Truyền Thừa."),
                new("robe","Bạch Tuyết","Đạo bào","Lụa trắng ánh bạc, nổi bật giữa sân đá khi tông môn lên đèn.")
            };
            var items=new List<Entry>();
            if(page==BagPage.Supplies)
            {
                items.Add(new("leap","Bội Vân Bộ","Ngọc bội","Tăng độ cao khi nhảy bằng Space. Bạn chỉ có thể đeo một ngọc bội cùng lúc."));
                items.Add(new("flight","Bội Phi Phong","Ngọc bội","Tăng 20% tốc độ ngự kiếm. Có thể dùng cùng Khinh Thân Đan."));
                items.Add(new("swift","Bội Xích Ảnh","Ngọc bội","Tăng 15% tốc độ đi và chạy trên mặt đất. Không ảnh hưởng đến tốc độ bay."));
                items.Add(new("paper","Phù Quy Sơn","Linh phù","Trở về cổng Tạp Dịch. Linh phù này có thể dùng nhiều lần."));
                foreach(var (owned,count) in ItemBook.Owned(x=>x.kind!=ItemKind.Quest)) items.Add(new(owned,count));
                return items;
            }
            foreach(var (owned,count) in ItemBook.Owned(x=>x.kind==ItemKind.Quest)) items.Add(new(owned,count));
            if(story.step>=ChapterStep.Secret)
            {
                bool copy=story.step>ChapterStep.Secret && story.jadeChoice==0;
                items.Add(copy ? new("paper","Bản dập ngọc","Vật nhiệm vụ","Quản sự giữ ngọc. Sáu nét khắc còn in trên tờ giấy này.") :
                    new("jade","Mảnh ngọc","Vật nhiệm vụ","Dưới rễ linh thảo có một mảnh ngọc. Nét khắc cuối cùng trên ngọc bị đứt đoạn."));
            }
            if(story.step>=ChapterStep.Report)
                items.Add(new("paper","Dấu vết trên bia","Vật nhiệm vụ","Bản dập vết cạy trên bia phong ấn ở Vạn Thú Sâm Lâm."));
            if(Master!=null)
                items.Add(new("paper","Lệnh bài","Tín vật",Master.Name+"   ·   "+Master.Mentor+"\n"+Master.Lesson));
            if(progress.practised.Count>0)
            {
                var names=catalog.skills.Where(x=>progress.practised.Contains(x.id)).Select(x=>x.name).ToList();
                if(names.Count>0) items.Add(new("paper","Bút ký tu luyện","Công pháp",
                    $"Đã luyện {names.Count} chiêu.\n"+string.Join("  ·  ",names.Take(3)),names.Count));
            }
            return items;
        }

        private void Icon(Transform parent,Entry item,int index,float x,float y,float w)
        {
            if(item.item!=null && item.item.icon)
            {
                var picture=Rect(parent,x,y,w,w).gameObject.AddComponent<Image>();
                picture.sprite=item.item.icon;
                picture.preserveAspect=true;
                picture.raycastTarget=false;
                return;
            }
            if(item.icon!="robe")
            {
                Rect(parent,x,y,w,w).gameObject.AddComponent<BagIcon>().Show(item.icon);
                return;
            }
            if(!previews[index])
            {
                var mat=new Material(Resources.Load<Shader>("SkillTrial/AirborneHero"));
                mat.SetFloat("_Robe",index);
                mat.SetFloat("_Preview",1);
                previews[index]=mat;
            }
            var preview=Rect(parent,x,y,w,w).gameObject.AddComponent<RawImage>();
            var area=portrait.rect;
            var tex=portrait.texture;
            float size=area.height*.89f;
            preview.texture=tex;
            preview.uvRect=new UnityEngine.Rect((area.x+portrait.pivot.x-size*.5f)/tex.width,
                (area.y+area.height*.075f)/tex.height,size/tex.width,size/tex.height);
            preview.material=previews[index];
            preview.raycastTarget=false;
        }

        private void DrawBag(BagPage page,int index)
        {
            foreach(Transform child in book) {child.gameObject.SetActive(false);Destroy(child.gameObject);}
            var bag=player.Actions.Bag;
            var items=Belongings(page);
            index=Mathf.Clamp(index,0,items.Count-1);
            var item=items.Count==0 ? default : items[index];
            var panel=Box(book,0,0,990,636,Ink);
            panel.anchorMin=panel.anchorMax=panel.pivot=new(.5f,.5f);
            panel.anchoredPosition=Vector2.zero;
            Box(panel,0,0,990,3,Gold);
            Label(panel,34,16,440,54,"Túi trữ vật",32,Paper,true);
            Label(panel,36,70,775,26,$"{story.Rank}     /     {Master?.Name ?? "Chưa nhập phong"}     /     {story.merit} cống hiến",17,Gold,true);
            Button(panel,800,29,156,40,"Tab   Đóng",Row,Close);
            for(int i=0;i<BagTabs.Length;i++)
            {
                var tab=(BagPage)i;
                Button(panel,34+232*i,112,224,43,BagTabs[i],page==tab ? Jade : Row,
                    ()=>DrawBag(tab,tab==BagPage.Swords ? bag.sword : tab==BagPage.Robes ? bag.robe : 0));
                if(tab==page) Box(panel,34+232*i,153,224,2,Gold);
            }
            int equipped=page switch
            {
                BagPage.Swords=>bag.sword,
                BagPage.Robes=>bag.robe,
                BagPage.Supplies=>bag.charm-1,
                _=>-1
            };
            bool paged=items.Count>BagSlots;
            int perPage=paged ? BagSlots-1 : BagSlots;
            int first=index/perPage*perPage;
            for(int i=0;i<BagSlots;i++)
            {
                int slot=first+i, x=34+171*(i%3), y=173+134*(i/3);
                if(paged && i==BagSlots-1)
                {
                    int next=first+perPage<items.Count ? first+perPage : 0;
                    int pages=(items.Count+perPage-1)/perPage;
                    Button(panel,x,y,161,124,$"Trang {first/perPage+1}/{pages}   ›",Row,()=>DrawBag(page,next));
                    continue;
                }
                if(slot>=items.Count)
                {
                    var empty=Box(panel,x,y,161,124,Panel);
                    Label(empty,0,0,161,124,"·",32,Row,true).alignment=TextAnchor.MiddleCenter;
                    continue;
                }
                Entry it=items[slot];
                var cell=Button(panel,x,y,161,124,"",slot==index ? Jade : Row,()=>DrawBag(page,slot)).transform.parent;
                if(slot==index) Box(cell,0,0,161,3,Gold);
                Icon(cell,it,slot,41,8,79);
                Label(cell,0,84,161,32,it.title,16,Paper,true).alignment=TextAnchor.MiddleCenter;
                if(slot==equipped) Label(cell,8,6,57,22,"Đã chọn",14,Gold,true);
                if(it.count>1) Label(cell,100,6,59,22,"×"+it.count,15,Gold,true).alignment=TextAnchor.UpperRight;
            }
            Label(panel,34,580,920,35,"Space   Nhảy       F   Ngự kiếm / Hạ xuống       K   Đâm theo hướng nhìn       Chuột trái   Đâm về con trỏ",16,Muted);
            var detailBox=Box(panel,561,173,395,392,Panel);
            if(items.Count==0)
            {
                Label(detailBox,28,104,339,44,"Chưa có kỷ vật",23,Gold,true);
                Label(detailBox,28,160,339,126,"Bạn sẽ nhận kỷ vật khi tìm thấy mảnh ngọc, bái sư hoặc luyện chiêu. Nhấn J sau khi đóng túi để xem hành trình.",18,Muted);
                return;
            }
            Icon(detailBox,item,index,137,12,120);
            Label(detailBox,10,132,375,35,item.title,24,Paper,true).alignment=TextAnchor.MiddleCenter;
            Label(detailBox,10,168,375,25,item.group.ToUpperInvariant(),14,Gold,true).alignment=TextAnchor.MiddleCenter;
            var info=Label(detailBox,25,207,345,106,item.description,17,Muted);
            info.alignment=TextAnchor.UpperLeft;
            info.resizeTextForBestFit=true;
            info.resizeTextMinSize=13; info.resizeTextMaxSize=17;
            void Action(string caption,System.Action apply)
            {
                Button(detailBox,24,323,347,46,caption,Jade,()=>{apply(); DrawBag(page,index);});
            }
            string reason="Đã lưu trong túi";
            bool usable=item.item!=null && ItemBook.CanUse(item.item,out reason);
            if(page==BagPage.Swords && index!=equipped)
                Action("Trang bị",()=>bag.EquipSword(index));
            else if(page==BagPage.Robes && index!=equipped)
                Action("Mặc trang phục",()=>bag.Wear(index));
            else if(page==BagPage.Supplies && index<3)
                Action(index==equipped ? "Tháo ngọc bội" : "Đeo ngọc bội",()=>bag.ChangeCharm(index+1));
            else if(page==BagPage.Supplies && item.item==null && item.icon=="paper")
                Button(detailBox,24,323,347,46,"Về cổng Tạp Dịch",Jade,()=>{ Close(); player.TeleportTo(new Vector2(0,-57)); });
            else if(usable)
            {
                var owned=item.item;
                Action(owned.kind==ItemKind.Pill ? "Dùng một viên" : "Dùng",()=>ItemBook.Use(owned));
            }
            else
            {
                string state=index==equipped ? "Đang trang bị" : reason;
                Label(detailBox,24,323,347,46,state,18,Gold,true).alignment=TextAnchor.MiddleCenter;
            }
        }
    }
}
