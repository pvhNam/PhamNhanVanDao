using PhamNhanVanDao.Core;
using UnityEngine;
using UnityEngine.UI;
using Crop = PhamNhanVanDao.Core.HerbGarden.Crop;

namespace PhamNhanVanDao.World
{
    public sealed partial class SectPeaks
    {
        private readonly GardenStation[] stations = new GardenStation[HerbGarden.Plots+1];
        private TongMonBackdrop gardenMap;
        private GardenStation nearby;
        private RectTransform gardenCard, gardenFill;
        private RawImage plantIcon, flaskIcon;
        private Text gardenName, gardenCount, gardenHelp, gardenAction, gardenNotice;
        private Button gardenButton;
        private int lastTendFrame = -1;
        private float noticeUntil, nextCardUpdate;

        private RawImage GardenIcon(Transform parent,float x,float y,float size,bool pill)
        {
            var img = Rect(parent,x,y,size,size).gameObject.AddComponent<RawImage>();
            img.texture = gardenMap.GardenArt;
            img.uvRect = new Rect((pill ? 48 : 0) / (float)img.texture.width, 1-688f/img.texture.height,
                48f/img.texture.width,48f/img.texture.height);
            img.raycastTarget = false;
            return img;
        }

        private void GardenRecipe(Transform box,bool pill)
        {
            Center(box,12,316,310,26,"ĐAN PHƯƠNG   ·   KHINH THÂN ĐAN",16,Brass,true);
            var recipe = Frame(box,18,349,298,116,Border,Panel);
            GardenIcon(recipe,37,8,64,false);
            GardenIcon(recipe,195,8,64,true);
            for (int i=0; i<4; i++)
                Box(recipe,156-i*4,36-i*4,4,4+i*8,Brass);
            Box(recipe,131,36,16,4,Brass);
            Center(recipe,5,77,129,26,$"{HerbGarden.Cost} linh thảo",17,Paper,true);
            Center(recipe,162,77,129,26,"1 viên đan",17,Paper,true);
            Center(box,16,470,300,46,$"Lò Đan phong   ·   {HerbGarden.BrewMs/1000} giây mỗi mẻ",17,Mint);
            if (pill && Gear.Boost<=0)
                Button(box,17,533,300,50,"Dùng một viên",Jade,()=>{ Gear.Drink(); DrawBag(BagPage.Supplies,bagIndex); });
            else Center(box,17,533,300,50,pill ? "Đang tăng tốc" : "Đóng túi rồi nhấn M để tìm lò",17,Gold,true);
        }

        private void SetupGarden()
        {
            gardenMap = FindAnyObjectByType<TongMonBackdrop>();
            if (!gardenMap || !gardenMap.GardenArt || !Interactor) return;

            // Ground coordinates, in the same order as VillageGround. Cell zero is the pond.
            Rect[] areas = {
                RectArea(-41,-60.5f,-30,-50.5f), RectArea(-27,-60.5f,-17,-50.5f),
                RectArea(-14,-60,-8,-49), RectArea(18,-60.5f,30,-50.5f),
                RectArea(33,-60.5f,44,-52), RectArea(-19.75f,28,-15.25f,32)
            };
            static Rect RectArea(float l,float b,float r,float t) => UnityEngine.Rect.MinMaxRect(l,b,r,t);
            for (int i=0; i<areas.Length; i++)
            {
                var station = new GameObject().AddComponent<GardenStation>();
                station.transform.SetParent(transform,false);
                station.Setup(this,i,areas[i]);
                stations[i] = station;
            }

            gardenCard = Box(hud,-318,0,298,177,Brass);
            gardenCard.name = "Linh điền và đan dược";
            gardenCard.anchorMin = gardenCard.anchorMax = new Vector2(1,.5f);
            gardenCard.anchoredPosition = new Vector2(-318,-43);
            var panel = Box(gardenCard,1,1,296,175,Ink);
            Box(panel,0,0,296,63,Panel);
            plantIcon = GardenIcon(panel,9,7,48,false);
            flaskIcon = GardenIcon(panel,9,7,48,true);
            gardenName = Label(panel,65,5,224,29,"",20,Gold,true);
            gardenCount = Label(panel,65,33,221,24,"",16,Mint);
            gardenHelp = Center(panel,10,68,276,30,"",16,Paper);
            var track = Box(panel,14,102,268,5,Row);
            gardenFill = Box(track,0,0,0,5,Mint);
            gardenAction = Button(panel,14,119,268,43,"",Jade,()=>Tend(nearby));
            gardenButton = gardenAction.transform.parent.GetComponent<Button>();
            gardenCard.gameObject.SetActive(false);

            var notice = Box(hud,0,0,298,40,new Color(.04f,.11f,.13f,.96f));
            notice.anchorMin = notice.anchorMax = new Vector2(1,.5f);
            notice.anchoredPosition = new Vector2(-318,-225);
            notice.GetComponent<Image>().raycastTarget = false;
            gardenNotice = Center(notice,3,0,292,40,"",17,Gold,true);
            notice.gameObject.SetActive(false);
        }

        private bool GardenFree => !player.Actions.Flying && !player.Actions.Jumping &&
            !player.Actions.Attacking && player.Actions.Altitude <= .02f && !Combat.ScrollCinematic;

        internal bool CanTend(GardenStation station)
        {
            if (!player.enabled || !LabelsVisible || !GardenFree) return false;
            var garden = SaveGame.Current.garden;
            if (station.Furnace) return garden.CanBrew(Gear);
            var stage = garden.Stage(station.Index,HerbGarden.Now);
            return stage is Crop.Empty or Crop.Ripe;
        }

        private void AnnounceGarden(string text)
        {
            gardenNotice.text = text;
            noticeUntil = Time.unscaledTime + 2.4f;
            nextCardUpdate = 0;
        }

        internal void Tend(GardenStation station)
        {
            if (!station || lastTendFrame == Time.frameCount || !station.CanInteract ||
                Vector2.Distance(player.transform.position,station.Position)>station.Range) return;
            long now = HerbGarden.Now;
            var garden = SaveGame.Current.garden;
            if (station.Furnace)
            {
                if (!garden.StartBrew(Gear,now)) return;
                AnnounceGarden("Đã nhóm lửa luyện Khinh Thân Đan");
            }
            else
            {
                if (!garden.Tend(station.Index,Gear,now)) return;
                AnnounceGarden(garden.readyAt[station.Index]<0 ?
                    $"Thu hoạch   +{HerbGarden.Yield} linh thảo" : "Đã gieo hạt linh thảo");
            }
            lastTendFrame = Time.frameCount;
            SaveGame.Save();
            gardenMap.ShowGarden(garden,now);
        }

        private void UpdateGarden(bool controls)
        {
            if (!gardenCard) return;
            long now = HerbGarden.Now;
            var garden = SaveGame.Current.garden;
            if (garden.FinishBrew(Gear,now))
            {
                SaveGame.Save();
                AnnounceGarden("Luyện thành   +1 Khinh Thân Đan");
                if (inBag && book.gameObject.activeSelf && bagPage==BagPage.Supplies)
                    DrawBag(BagPage.Supplies,bagIndex);
            }
            gardenMap.ShowGarden(garden,now);
            gardenNotice.transform.parent.gameObject.SetActive(controls && Time.unscaledTime<noticeUntil);

            GardenStation closest = null;
            if (controls && GardenFree)
            {
                float best = float.MaxValue;
                foreach (var station in stations)
                {
                    float d = Vector2.Distance(player.transform.position,station.Position);
                    if (d>station.Range || d>=best) continue;
                    best = d;
                    closest = station;
                }
            }
            gardenCard.gameObject.SetActive(closest!=null);
            if (nearby != closest) nextCardUpdate=0;
            nearby = closest;
            if (!nearby || Time.unscaledTime<nextCardUpdate) return;
            nextCardUpdate = Time.unscaledTime + .1f;
            bool stove = nearby.Furnace;
            plantIcon.enabled = !stove;
            flaskIcon.enabled = stove;
            gardenName.text = stove ? "Lò luyện đan" : $"Linh điền   {nearby.Index+1} / {HerbGarden.Plots}";
            gardenCount.text = $"{Gear.herbs} linh thảo    ·    {Gear.pills} viên đan";
            long left = (stove ? garden.brewUntil : garden.readyAt[nearby.Index]) - now;
            float progress = Mathf.Clamp01(1f - left/(float)(stove?HerbGarden.BrewMs:HerbGarden.GrowMs));
            string caption;
            if (stove)
            {
                gardenHelp.text = garden.Brewing ? "Đan thành sẽ tự vào túi" :
                    Gear.herbs < HerbGarden.Cost ? "Hái linh thảo ở cổng Tạp Dịch" :
                    $"{HerbGarden.Cost} linh thảo luyện 1 Khinh Thân Đan";
                caption = garden.Brewing ? $"Đang luyện   {(left+999)/1000} giây" :
                    Gear.herbs < HerbGarden.Cost ? $"Thiếu {HerbGarden.Cost-Gear.herbs} linh thảo" : $"Luyện đan   ·   {HerbGarden.BrewMs/1000} giây";
                if (!garden.Brewing) progress=Mathf.Min(1f,Gear.herbs/(float)HerbGarden.Cost);
            }
            else
            {
                var stage = garden.Stage(nearby.Index,now);
                if (stage == Crop.Empty) progress=0;
                gardenHelp.text = stage switch
                {
                    Crop.Empty => $"Có sẵn hạt giống   ·   {HerbGarden.GrowMs/1000} giây mỗi vụ",
                    Crop.Ripe => "Mang linh thảo đến lò ở Đan phong",
                    Crop.Sprout => "Hạt đã nảy mầm",
                    _ => "Linh thảo đang ra lá"
                };
                caption = stage switch
                {
                    Crop.Empty => "Gieo hạt",
                    Crop.Ripe => $"Thu hoạch   +{HerbGarden.Yield} linh thảo",
                    _ => $"Còn {(left+999)/1000} giây"
                };
            }
            gardenFill.sizeDelta = new Vector2(progress*268,5);
            gardenFill.GetComponent<Image>().color = stove ? Gold : Mint;
            gardenButton.interactable = nearby.CanInteract;
            gardenAction.text = (Interactor.Target==nearby && gardenButton.interactable ? "[E]   " : "") + caption;
        }
    }
}
