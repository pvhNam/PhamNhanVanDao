using System.Collections.Generic;
using System.Linq;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.Player;
using UnityEngine.InputSystem;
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
        private enum BagPage { Swords, Relics, Techniques, Robes, Supplies, Keepsakes }
        private static readonly string[] BagTabs = {"Vũ khí", "Pháp bảo", "Chiêu thức", "Trang phục", "Vật phẩm", "Kỷ vật"};
        private readonly Material[] previews = new Material[5];
        private Texture2D portrait;
        private Material cutout;
        private BagPage bagPage;
        private int bagIndex, itemCount;
        private const int PerPage=12;
        private static readonly Color Night=new Color32(12,24,26,255), Border=new Color32(97,87,61,255),
            Brass=new Color32(229,189,112,255), Mint=new Color32(143,233,208,255), Fog=new Color32(211,227,221,255);
        private HeroBag Gear=>player.Actions.Bag;

        private readonly struct Entry
        {
            public readonly string icon, title, group, description;
            public readonly int count;
            public readonly string grade;
            public readonly Treasure data;
            public readonly Color tint;
            public readonly TreasureStats stats;
            // vật phẩm trong túi (ItemDefinition); null với kiếm, pháp bảo, áo, ngọc bội, phù và kỷ vật theo cốt truyện
            public readonly ItemDefinition item;
            public Entry(string art,string name,string category,string detail,int quantity=1,Treasure relic=null,TreasureStats effect=default,Color accent=default)
            {
                icon=art; title=name; group=category; description=detail; count=quantity;
                data=relic; grade=relic?.Grade??category;
                tint=relic?.Tint??(accent==default ? Brass : accent);
                stats=effect; item=null;
            }
            public Entry(ItemDefinition owned,int quantity)
            {
                icon=owned.iconKey; title=owned.title; group=ItemBook.KindText(owned.kind);
                description=owned.description; count=quantity; item=owned;
                data=null; grade=group; tint=Brass; stats=default;
            }
        }

        private void AddBagShortcut()
        {
            bagButton=HudCard.Create(hud,182,90,154,58,"Tab",font,OpenBag);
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
            if(!BeginBag()) return;
            DrawBag(BagPage.Swords,Equipped(BagPage.Swords));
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

        private static bool IsIngredient(Entry entry) =>
            entry.item != null && entry.item.id is Inventory.LinhThao or Inventory.KhinhThanDan;

        private void Icon(Transform parent,Entry item,int index,float x,float y,float w)
        {
            if (IsIngredient(item) && gardenMap && gardenMap.GardenArt)
            {
                GardenIcon(parent,x,y,w,item.item.id==Inventory.KhinhThanDan);
                return;
            }
            if(item.item!=null && item.item.icon)
            {
                var picture=Rect(parent,x,y,w,w).gameObject.AddComponent<Image>();
                picture.sprite=item.item.icon;
                picture.preserveAspect=true;
                picture.raycastTarget=false;
                return;
            }
            int imported=item.data==null ? -1 : System.Array.IndexOf(TreasureCatalog.Weapons,item.data);
            int sword=System.Array.IndexOf(HeroBag.Models,item.icon);
            if(imported>=0 || sword>=0)
            {
                var tile=Rect(parent,x+4,y+4,w-8,w-8).gameObject.AddComponent<RawImage>();
                tile.texture=WeaponLook.Get(imported>=0?imported+1:-sword).Icon;
                tile.material=WeaponLook.PixelMaterial;
                if(imported==ScrollWeapon.Id-1)
                {
                    tile.uvRect=item.data.UV;
                    tile.rectTransform.sizeDelta=new Vector2(w,w*.5f);
                    tile.rectTransform.anchoredPosition=new Vector2(x,-y-w*.25f);
                }
                if(sword>=0)
                {
                    tile.rectTransform.pivot=new Vector2(.5f,.5f);
                    tile.rectTransform.anchoredPosition+=new Vector2(w*.5f-4,-w*.5f+4);
                    tile.rectTransform.localRotation=Quaternion.Euler(0,0,-45);
                    tile.rectTransform.sizeDelta=Vector2.one*(w*1.07f);
                }
                tile.raycastTarget=false;
                return;
            }
            if(item.data!=null)
            {
                var image=Rect(parent,x,y,w,w).gameObject.AddComponent<RawImage>();
                image.raycastTarget=false;
                if(!cutout) cutout=new Material(Resources.Load<Shader>("SkillTrial/TreasureIcon"));
                image.texture=item.data.Texture;
                image.uvRect=item.data.UV;
                image.material=cutout;
                return;
            }
            if(item.icon!="robe")
            {
                Rect(parent,x,y,w,w).gameObject.AddComponent<BagIcon>().Show(item.icon);
                return;
            }
            DrawRobe(parent,index,x,y,w);
        }

        private RawImage DrawRobe(Transform parent,int index,float x,float y,float w)
        {
            if(!portrait) portrait=Resources.Load<Texture2D>("SkillTrial/HeroFront");
            if(!previews[index])
            {
                var mat=new Material(Resources.Load<Shader>("SkillTrial/AirborneHero"));
                mat.SetFloat("_Robe",index);
                mat.SetFloat("_Preview",1);
                mat.SetFloat("_Lift",0);
                previews[index]=mat;
            }
            // Keep the full portrait at its original aspect, anchored at the feet.
            var rect=Rect(parent,x+w*.5f,y+w,w*portrait.width/portrait.height,w);
            rect.pivot=new Vector2(.5f,0);
            var preview=rect.gameObject.AddComponent<RawImage>();
            preview.texture=portrait;
            preview.material=previews[index];
            preview.raycastTarget=false;
            return preview;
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
            l.resizeTextForBestFit=true;l.resizeTextMinSize=14;l.resizeTextMaxSize=size;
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
            if(page==BagPage.Techniques){ DrawTechniques(); return; }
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
                Icon(tile,entry,slot,-1,-2,71);
                Center(hit,3,77,145,36,entry.title,19,Paper,true);
                Center(hit,0,112,151,22,entry.grade,16,active?Mint:Brass);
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
            Label(panel,30,719,655,29,$"{GameHud.RealmText(SaveGame.Player.realm,SaveGame.Player.stage)}    /    {Master?.Name??"Chưa nhập phong"}    /    {story.merit} cống hiến",15,Fog);
            Label(panel,718,719,639,29,"Phím trái, phải   Đổi trang       ·       Tab / Esc   Đóng",15,Fog).alignment=TextAnchor.MiddleRight;
        }

        private void DrawStage(Transform panel,BagPage page,int index,Entry item)
        {
            var frame=Frame(panel,517,97,499,368,Border,Night);
            var scene=Rect(frame,0,0,497,366);
            scene.gameObject.AddComponent<RawImage>();
            scene.gameObject.AddComponent<TreasureStage>().Setup(item.tint);
            var strip=Box(scene,0,0,497,36,new Color(.025f,.059f,.077f,.74f));
            Center(strip,0,0,497,36,"THANH HUYỀN TÔNG",15,Paper,true);
            int cloth=page==BagPage.Robes?index:Gear.robe;
            {
                bool show=page!=BagPage.Keepsakes && page!=BagPage.Robes;
                var display=show ? item : Belongings(BagPage.Swords)[Equipped(BagPage.Swords)];
                bool blade=page==BagPage.Swords||!show;
                var avatar=DrawRobe(scene,cloth,119,46,259);
                if(blade)
                {
                    int slot=show?index:Equipped(BagPage.Swords);
                    var preview=scene.gameObject.AddComponent<WeaponPreview>();
                    preview.Setup(avatar,WeaponLook.Get(WeaponLook.FromSlot(slot)));
                    Button(scene,377,3,116,30,"Thử chiêu",Jade,preview.Replay);
                }
                else
                {
                    const int size=135;
                    var glow=Rect(scene,367,171,size,size);
                    glow.pivot=new Vector2(.5f,.5f);
                    var halo=glow.gameObject.AddComponent<Image>();
                    halo.sprite=AmbienceSprites.SoftDot;halo.color=new Color(item.tint.r,item.tint.g,item.tint.b,.39f);
                    Icon(glow,display,index,0,0,size);
                }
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
                Center(cell,6,129,149,43,selectedItem.title,18,Paper,true);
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
            var lore=Label(box,20,132,293,88,item.description,19,Paper);
            lore.alignment=TextAnchor.UpperLeft;lore.resizeTextForBestFit=true;
            lore.resizeTextMinSize=15;lore.resizeTextMaxSize=19;
            var effect=item.stats.Effects();
            string description=effect!="" ? effect :
                page==BagPage.Swords ? "Dùng khi ngự kiếm và ra đòn K." :
                page==BagPage.Robes ? "Đổi diện mạo trong tông môn." :
                page==BagPage.Keepsakes ? "Ghi nhận theo tiến độ hành trình." :
                item.item != null && item.item.id == Inventory.LinhThao ? $"Có {item.count} linh thảo\n{HerbGarden.Cost} cây luyện được 1 viên" :
                item.item != null ? $"Đang có {item.count}" : item.icon=="paper" ? "Không tiêu hao" : "Chỉ đeo một ngọc bội mỗi lần.";
            if(page==BagPage.Swords)
            {
                string style=WeaponForm.For(Mathf.Max(0,index-3)).Description;
                description=effect.Length>0 ? style+"\n"+effect : style;
            }
            var block=Frame(box,18,222,298,84,Border,Night);
            Center(block,7,2,280,78,description,18,Mint,true);
            if (page==BagPage.Supplies && IsIngredient(item) && gardenMap && gardenMap.GardenArt)
            {
                GardenRecipe(box,item.item);
                return;
            }
            var sum=TreasureStats.Sum(page==BagPage.Swords?Mathf.Max(0,index-3):Gear.weapon,
                page==BagPage.Relics?index+1:Gear.relic);
            Center(box,10,311,314,28,"THƯỞNG VŨ KHÍ VÀ PHÁP BẢO",16,Brass,true);
            Rect(box,105,366,124,124).gameObject.AddComponent<GearRadar>().Show(sum,item.tint);
            Center(box,88,337,156,24,$"Công +{sum.Power}%",14,Fog);
            Center(box,220,363,111,47,$"Giảm đòn\n{sum.Guard}%",14,Fog);
            Center(box,220,447,111,47,$"Tiết kiệm khí\n{sum.Focus}%",14,Fog);
            Center(box,79,494,177,25,$"Chạy +{sum.Run}%",14,Fog);
            Center(box,2,445,105,47,$"Bay\n+{sum.Flight}%",14,Fog);
            Center(box,2,362,105,47,$"Tầm đánh\n+{sum.Reach}%",14,Fog);
            string reason="Đã lưu trong túi";
            bool usable=item.item!=null && ItemBook.CanUse(item.item,out reason);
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
            else if(page==BagPage.Supplies && item.item==null && item.icon=="paper")
                Button(box,17,533,300,50,"Về cổng Tạp Dịch",Jade,()=>{Close();player.TeleportTo(new Vector2(0,-57));});
            else if(usable)
            {
                var owned=item.item;
                Action(owned.kind==ItemKind.Pill ? "Dùng một viên" : "Dùng",()=>ItemBook.Use(owned));
            }
            else Center(box,17,533,300,50,active?"Đang trang bị":reason,18,Gold,true);
        }

        private void CleanupPanel()
        {
            foreach(Transform child in book){child.gameObject.SetActive(false);Destroy(child.gameObject);}
        }

        private void Browse(int direction)
        {
            if (bagPage == BagPage.Techniques) ChangeSkillGroup(direction);
            else Turn(direction);
        }
    }
}
