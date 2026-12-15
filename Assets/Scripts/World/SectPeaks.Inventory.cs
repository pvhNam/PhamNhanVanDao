using System.Collections.Generic;
using System.Linq;
using PhamNhanVanDao.Player;
using UnityEngine.InputSystem;
using UnityEngine;
using PhamNhanVanDao.UI;
using UnityEngine.UI;

namespace PhamNhanVanDao.World
{
    public sealed partial class SectPeaks
    {
        private HudCard bagButton;
        private RectTransform guideButton;
        private bool inBag;
        private enum BagPage { Swords, Relics, Beasts, Robes, Supplies, Keepsakes }
        private static readonly string[] BagTabs = {"Vũ khí", "Pháp bảo", "Linh thú", "Trang phục", "Vật phẩm", "Kỷ vật"};
        private readonly Material[] previews = new Material[5];
        private Sprite portrait;
        private Material cutout;
        private BagPage bagPage;
        private int bagIndex, itemCount;
        private bool watching;
        private const int PerPage=12;
        private static readonly Color Night=new Color32(12,24,26,255), Border=new Color32(97,87,61,255),
            Brass=new Color32(229,189,112,255), Mint=new Color32(143,233,208,255), Fog=new Color32(183,197,189,255);
        private HeroBag Gear=>player.Actions.Bag;

        private readonly struct Entry
        {
            public readonly string icon, title, group, description;
            public readonly int count;
            public readonly string grade;
            public readonly Treasure data;
            public readonly Color tint;
            public readonly TreasureStats stats;
            public Entry(string art,string name,string category,string detail,int quantity=1,Treasure relic=null,TreasureStats effect=default,Color accent=default)
            {
                icon=art; title=name; group=category; description=detail; count=quantity;
                data=relic; grade=relic?.Grade??category;
                tint=relic?.Tint??(accent==default ? Brass : accent);
                stats=effect;
            }
        }

        private void AddBagShortcut()
        {
            portrait=player.GetComponentInChildren<Player.PlayerSpriteAnimation>(true).Portrait;
            bagButton=Button(hud,25,130,315,46,"Tab    Túi trữ vật",Panel,OpenBag);
            actionKeys=Label(hud,25,183,360,32,"",17,Paper,true);
            actionKeys.gameObject.AddComponent<Outline>().effectColor=Color.black;
        }

        private void ShowShortcuts(bool show)
        {
            journal.Show(show);
            shortcut.Show(show);
            bagButton.Show(show);
            if(guideButton.gameObject.activeSelf!=show) guideButton.gameObject.SetActive(show);
            if(!show) return;
            var hero=player.Actions;
            actionKeys.text=hero.Flying ? "F   Hạ xuống       K   Đâm kiếm" : "Space   Nhảy      F   Bay      K   Đâm kiếm";
            string title=hero.Bag.Boost>0 ? $"Tab    Túi trữ vật   ·   Tăng tốc {Mathf.CeilToInt(hero.Bag.Boost)}s" : "Tab    Túi trữ vật";
            if (bagButton.text!=title) bagButton.text=title;
        }

        private void OpenBag()
        {
            if(!BeginBag()) return;
            DrawBag(BagPage.Swords,Equipped(BagPage.Swords));
        }

        private void OpenDragon()
        {
            if(TongMonView.Active?.Flights==null || !BeginBag()) return;
            Watch(1);
        }

        private bool BeginBag()
        {
            if(!LabelsVisible || !player.enabled) return false;
            player.enabled=false;
            map.enabled=false;
            inBag=true;
            frame=Time.frameCount;
            book.gameObject.SetActive(true);
            return true;
        }

        private List<Entry> Belongings(BagPage page)
        {
            var bag=player.Actions.Bag;
            if(page==BagPage.Beasts) return SacredBeast.All.Select(b=>new Entry("spirit",b.Name,b.Domain,b.Lore,accent:b.Tint)).ToList();
            if(page==BagPage.Relics) return TreasureCatalog.Relics.Select((r,i)=>new Entry("treasure",r.Name,r.Kind,r.Lore,
                relic:r,effect:TreasureStats.Relic(i+1))).ToList();
            if(page==BagPage.Swords) return new List<Entry>
            {
                new("KimVan","Kim Vân","Linh kiếm","Sắc vàng tựa nắng xuyên mây. Khi ngự kiếm, một dải sáng vàng theo sau bước chân."),
                new("BangTam","Băng Tâm","Linh kiếm","Thân kiếm trong như băng trên đỉnh núi. Khi ngự kiếm và xuất chiêu, kiếm khí tỏa ánh lam."),
                new("TuTinh","Tử Tinh","Linh kiếm","Ánh tím kết từ thạch anh dưới đáy động. Trên đường bay còn vương một vệt sáng màu hoa tử đằng."),
                new("HacLong","Hắc Long","Linh kiếm","Lưỡi kiếm đen như mực, giữa sống kiếm ẩn một đường vảy rồng ánh chàm.")
            }.Concat(TreasureCatalog.Weapons.Select((w,i)=>new Entry("treasure",w.Name,w.Kind,w.Lore,
                relic:w,effect:TreasureStats.Weapon(i+1)))).ToList();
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
                if(bag.pills>0) items.Add(new("pill","Khinh Thân Đan","Đan dược",
                    "Tăng 25% tốc độ đi, chạy và bay trong 60 giây điều khiển tự do ở tông môn. Hiệu lực kết thúc khi rời cảnh.",bag.pills));
                items.Add(new("paper","Phù Quy Sơn","Linh phù","Trở về cổng Tạp Dịch. Linh phù này có thể dùng nhiều lần."));
                return items;
            }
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
            if(item.data!=null || item.icon=="spirit")
            {
                var image=Rect(parent,x,y,w,w).gameObject.AddComponent<RawImage>();
                image.raycastTarget=false;
                if(item.data!=null)
                {
                    if(!cutout) cutout=new Material(Resources.Load<Shader>("SkillTrial/TreasureIcon"));
                    image.texture=item.data.Texture; image.uvRect=item.data.UV;
                    image.material=cutout;
                }
                else
                {
                    image.texture=SacredBeast.Atlas; image.uvRect=SacredBeast.Cell(index);
                }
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

        private int Equipped(BagPage tab) => tab switch
        {
            BagPage.Swords=>Gear.weapon==0?Gear.sword:Gear.weapon+3,
            BagPage.Relics=>Gear.relic-1,
            BagPage.Robes=>Gear.robe,
            BagPage.Supplies=>Gear.charm-1,
            _=>-1
        };

        private Text Center(Transform p,float x,float y,float w,float h,string s,int size,Color col,bool bold=false)
        {
            var l=Label(p,x,y,w,h,s,size,col,bold);
            l.alignment=TextAnchor.MiddleCenter;
            l.resizeTextForBestFit=true;l.resizeTextMinSize=12;l.resizeTextMaxSize=size;
            return l;
        }

        private static RectTransform Frame(Transform p,float x,float y,float w,float h,Color edge,Color body)
        {
            var line=Box(p,x,y,w,h,edge);
            return Box(line,1,1,w-2,h-2,body);
        }

        private static void Diamond(Transform p,float x,float y,float size,Color color)
        {
            var t=Box(p,x,y,size,size,color);
            t.pivot=new Vector2(.5f,.5f);
            t.localRotation=Quaternion.Euler(0,0,45);
        }

        private void Turn(int dir)
        {
            int pages=(itemCount+PerPage-1)/PerPage;
            if(pages>1) DrawBag(bagPage,(bagIndex/PerPage+dir+pages)%pages*PerPage);
        }

        private void DrawBag(BagPage page,int index)
        {
            CleanupPanel();
            var items=Belongings(page);
            itemCount=items.Count;
            int equipped=Equipped(page);
            index=Mathf.Clamp(index,0,Mathf.Max(0,itemCount-1));
            bagIndex=index;bagPage=page;
            var panel=Frame(book,0,0,1390,758,Brass,Night).parent as RectTransform;
            panel.anchorMin=panel.anchorMax=panel.pivot=new(.5f,.5f);
            panel.anchoredPosition=Vector2.zero;
            Frame(panel,6,6,1378,746,Border,Night);
            for(int i=0;i<4;i++)
            {
                int u=i%2==0?1:-1,v=i<2?1:-1;
                Diamond(panel,u==1?7:1383,v==1?7:751,8,Brass);
                Box(panel,u==1?17:1329,v==1?6:750,44,2,Brass);
            }
            Label(panel,31,15,225,56,"Túi trữ vật",31,Paper,true);
            for(int i=0;i<BagTabs.Length;i++)
            {
                var tab=(BagPage)i;
                bool active=page==tab;
                var b=Button(panel,255+157*i,22,150,43,BagTabs[i],active?Jade:Panel,()=>DrawBag(tab,Equipped(tab)));
                b.color=active?Paper:Fog;
                if(active) Box(panel,255+157*i,63,150,2,Mint);
            }
            Button(panel,1222,22,139,43,"Tab   Đóng",Row,Close);
            Box(panel,22,81,1346,1,Border);
            int first=index/PerPage*PerPage;
            int pages=(itemCount+PerPage-1)/PerPage;
            Label(panel,30,94,300,35,BagTabs[(int)page].ToUpperInvariant()+"    /    "+itemCount,17,Brass,true);
            if(pages>1)
            {
                Button(panel,344,93,41,34,"‹",Row,()=>Turn(-1)).fontSize=23;
                Center(panel,385,91,74,38,$"{first/PerPage+1} / {pages}",17,Paper);
                Button(panel,459,93,41,34,"›",Row,()=>Turn(1)).fontSize=23;
            }
            for(int i=0;i<Mathf.Min(PerPage,itemCount-first);i++)
            {
                int slot=first+i,x=26+160*(i%3),y=139+145*(i/3);
                var entry=items[slot];
                bool active=slot==index;
                var frame=Box(panel,x,y,153,138,active?Mint:Border);
                var hit=Button(frame,1,1,151,136,"",active ? new Color32(27,69,67,255) : new Color32(30,38,36,255),
                    ()=>DrawBag(page,slot)).transform.parent;
                var tile=Frame(hit,40,7,71,69,active?Mint:Border,new Color32(14,21,21,255));
                Icon(tile,entry,slot,2,1,65);
                Center(hit,4,76,143,37,entry.title,16,Paper,true);
                Center(hit,0,111,151,22,entry.grade,14,active?Mint:Brass);
                if(slot==equipped)
                {
                    Diamond(hit,13,14,11,Brass);
                    Diamond(hit,13,14,5,Night);
                }
                if(entry.count>1) Center(hit,113,4,35,24,"×"+entry.count,16,Gold,true);
            }
            if(itemCount==0) Center(panel,34,182,443,94,"Kỷ vật sẽ xuất hiện khi bạn tiến sâu hơn\nvào cốt truyện hoặc bái sư.",19,Fog);
            var item=itemCount>0?items[index]:new Entry("paper","Tàng thư","Kỷ vật","Nhấn J sau khi đóng túi để xem hành trình.");
            DrawStage(panel,page,index,item);
            GearDetails(panel,page,index,item,equipped);
            Box(panel,26,719,1334,1,Border);
            Label(panel,30,719,655,29,$"{story.Rank}    /    {Master?.Name??"Chưa nhập phong"}    /    {story.merit} cống hiến",15,Fog);
            Label(panel,718,719,639,29,"Phím trái, phải   Đổi trang       ·       Tab / Esc   Đóng",15,Fog).alignment=TextAnchor.MiddleRight;
        }

        private void DrawStage(Transform panel,BagPage page,int index,Entry item)
        {
            var frame=Frame(panel,517,97,499,368,Border,Night);
            var scene=Rect(frame,0,0,497,366);
            scene.gameObject.AddComponent<RawImage>();
            scene.gameObject.AddComponent<TreasureStage>().Setup(item.tint);
            var strip=Box(scene,0,0,497,36,new Color(.025f,.059f,.077f,.74f));
            Center(strip,0,0,497,36,page==BagPage.Beasts?"DỊ THÚ CHÍ":"THANH HUYỀN TÔNG",15,Paper,true);
            int cloth=page==BagPage.Robes?index:Gear.robe;
            if(page==BagPage.Beasts)
                Icon(scene,item,index,119,44,260);
            else
            {
                Icon(scene,new Entry("robe","","",""),cloth,113,55,266);
                bool show=page!=BagPage.Keepsakes && page!=BagPage.Robes;
                var display=show ? item : Belongings(BagPage.Swords)[Equipped(BagPage.Swords)];
                bool blade=page==BagPage.Swords||!show;
                int size=blade?157:113;
                var glow=Rect(scene,344,168,size,size);
                glow.pivot=new Vector2(.5f,.5f);
                var halo=glow.gameObject.AddComponent<Image>();
                halo.sprite=AmbienceSprites.SoftDot;halo.color=new Color(item.tint.r,item.tint.g,item.tint.b,.39f);
                Icon(glow,display,index,0,0,size);
                if(blade)glow.localRotation=Quaternion.Euler(0,0,37);
            }
            var title=Box(scene,58,314,381,40,new Color(.027f,.066f,.075f,.92f));
            Center(title,0,0,381,40,item.title,21,Paper,true);
            Label(panel,522,482,482,30,"ĐANG TRANG BỊ",17,Brass,true);
            var slots=new[]{BagPage.Swords,BagPage.Relics,BagPage.Robes};
            for(int i=0;i<slots.Length;i++)
            {
                var category=slots[i];
                int at=Equipped(category);
                int x=517+168*i;
                var cell=Button(panel,x,521,161,181,"",Panel,()=>DrawBag(category,at)).transform.parent;
                Center(cell,0,6,161,30,BagTabs[(int)category],16,Fog);
                if(at<0){Center(cell,0,50,161,70,"+",36,Brass);Center(cell,0,131,161,38,"Chưa đeo",16,Fog);continue;}
                var selectedItem=Belongings(category)[at];
                Icon(cell,selectedItem,at,34,35,93);
                Center(cell,6,129,149,43,selectedItem.title,16,Paper,true);
            }
        }
        private void GearDetails(Transform panel,BagPage page,int index,Entry item,int equipped)
        {
            var box=Frame(panel,1028,97,336,605,Border,new Color32(20,34,35,255));
            var active=equipped==index;
            var tag=Label(box,20,16,294,25,item.data!=null ? item.group+"   ·   "+item.grade : item.group.ToUpperInvariant(),16,item.tint,true);
            tag.resizeTextForBestFit=true; tag.resizeTextMaxSize=16;
            var name=Label(box,18,48,298,61,item.title,26,Paper,true);
            name.resizeTextForBestFit=true;name.resizeTextMinSize=17;name.resizeTextMaxSize=26;
            Box(box,20,116,292,1,Border);
            var lore=Label(box,20,132,293,88,item.description,17,Fog);
            lore.alignment=TextAnchor.UpperLeft;lore.resizeTextForBestFit=true;
            lore.resizeTextMinSize=13;lore.resizeTextMaxSize=17;
            bool wild=page==BagPage.Beasts;
            if(wild)
            {
                Label(box,20,224,288,35,"LINH THÚ HOANG DÃ",17,Brass,true);
                Label(box,20,271,287,124,index switch
                {
                    0=>"Kỳ Lân băng qua cổng Tạp Dịch, đạp mây lên Ngoại Môn rồi trở về chân núi.",
                    1=>"Bạch Long trấn giữ bầu trời Nội Môn. Vảy bạc sáng lên khi thân rồng lướt qua mái Thánh Điện.",
                    _=>"Phượng Hoàng sải cánh bên thác nước phía đông, lượn quanh sân Ngoại Môn."
                },18,Paper).alignment=TextAnchor.UpperLeft;
                Label(box,20,416,288,92,"Chỉ có thể quan sát.\nKhông thể thuần phục hay triệu hồi.",17,Mint,true);
                Button(box,17,533,300,50,"Quan sát linh thú",Jade,()=>Watch(index));
                return;
            }
            var effect=item.stats.Effects();
            string description=effect!="" ? effect :
                page==BagPage.Swords ? "Dùng khi ngự kiếm và ra đòn K." :
                page==BagPage.Robes ? "Đổi diện mạo trong tông môn." :
                page==BagPage.Keepsakes ? "Ghi nhận theo tiến độ hành trình." :
                item.icon=="pill" ? $"Còn {Gear.pills} viên" : item.icon=="paper" ? "Không tiêu hao" : "Chỉ đeo một ngọc bội mỗi lần.";
            var block=Frame(box,18,222,298,84,Border,Night);
            Center(block,7,2,280,78,description,16,Mint,true);
            var sum=TreasureStats.Sum(page==BagPage.Swords?Mathf.Max(0,index-3):Gear.weapon,
                page==BagPage.Relics?index+1:Gear.relic);
            Center(box,10,311,314,28,"THƯỞNG VŨ KHÍ VÀ PHÁP BẢO",14,Brass,true);
            Rect(box,105,366,124,124).gameObject.AddComponent<GearRadar>().Show(sum,item.tint);
            Center(box,88,337,156,24,$"Công +{sum.Power}%",14,Fog);
            Center(box,220,363,111,47,$"Giảm đòn\n{sum.Guard}%",14,Fog);
            Center(box,220,447,111,47,$"Tiết kiệm khí\n{sum.Focus}%",14,Fog);
            Center(box,79,494,177,25,$"Chạy +{sum.Run}%",14,Fog);
            Center(box,2,445,105,47,$"Bay\n+{sum.Flight}%",14,Fog);
            Center(box,2,362,105,47,$"Tầm đánh\n+{sum.Reach}%",14,Fog);
            void Action(string caption,System.Action apply) =>
                Button(box,17,533,300,50,caption,Jade,()=>{apply(); DrawBag(page,index);});
            if(page==BagPage.Swords && !active)
                Action("Trang bị",()=>{if(index<4) Gear.EquipSword(index); else Gear.EquipWeapon(index-3);});
            else if(page==BagPage.Relics)
                Action(active?"Tháo pháp bảo":"Trang bị pháp bảo",()=>Gear.ToggleRelic(index+1));
            else if(page==BagPage.Robes && !active)
                Action("Mặc trang phục",()=>Gear.Wear(index));
            else if(page==BagPage.Supplies && index<3)
                Action(active?"Tháo ngọc bội":"Đeo ngọc bội",()=>Gear.ChangeCharm(index+1));
            else if(page==BagPage.Supplies && item.icon=="paper")
                Button(box,17,533,300,50,"Về cổng Tạp Dịch",Jade,()=>{Close();player.TeleportTo(new Vector2(0,-57));});
            else if(item.icon=="pill" && Gear.Boost<=0)
                Action("Dùng một viên",Gear.Drink);
            else Center(box,17,533,300,50,active?"Đang trang bị":item.icon=="pill"?"Đang tăng tốc":"Đã lưu trong túi",18,Gold,true);
        }

        private void CleanupPanel()
        {
            foreach(Transform child in book){child.gameObject.SetActive(false);Destroy(child.gameObject);}
        }

        private void Browse(int direction)
        {
            if(watching) Watch((bagIndex+direction+SacredBeast.All.Length)%SacredBeast.All.Length);
            else Turn(direction);
        }

        private void Watch(int index)
        {
            var flights=TongMonView.Active.Flights;
            if(flights==null) return;
            CleanupPanel();
            bagIndex=index;
            watching=true;
            book.GetComponent<Image>().enabled=false;
            flights.Watching=index;
            flights.CloseUp=false;
            map.Minimap.SetActive(false);
            var bar=Box(book,0,0,830,68,Night);
            bar.anchorMin=bar.anchorMax=bar.pivot=new(.5f,0);
            bar.anchoredPosition=new Vector2(0,25);
            Button(bar,12,11,50,46,"‹",Row,()=>Browse(-1)).fontSize=26;
            Center(bar,65,5,236,36,SacredBeast.All[index].Name,23,Gold,true);
            Center(bar,65,39,236,21,"Lăn chuột để thu phóng",14,Fog);
            Button(bar,305,11,50,46,"›",Row,()=>Browse(1)).fontSize=26;
            Button(bar,373,11,162,46,"C   Cận cảnh",Jade,ChangeLens);
            Button(bar,545,11,124,46,"Về túi",Panel,()=>{StopWatching();DrawBag(BagPage.Beasts,index);});
            Button(bar,678,11,139,46,"Esc   Thoát",Row,Close);
        }

        private void ChangeLens()
        {
            var flights=TongMonView.Active.Flights;
            flights.NextLens();
            foreach(var label in book.GetComponentsInChildren<Text>())
                if(label.text.StartsWith("C   "))label.text=!flights.CloseUp?"C   Cận cảnh":
                    flights.Watching==1 && !flights.Iris?"C   Mắt rồng":"C   Toàn cảnh";
        }

        private void StopWatching()
        {
            if(!watching) return;
            watching=false;
            TongMonView.Active.Flights.Watching=-1;
            book.GetComponent<Image>().enabled=true;
            map.Minimap.SetActive(true);
        }
    }
}
