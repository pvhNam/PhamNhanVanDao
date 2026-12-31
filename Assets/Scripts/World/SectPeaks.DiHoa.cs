using System;
using System.Collections.Generic;
using System.Linq;
using PhamNhanVanDao.SkillTrial;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PhamNhanVanDao.World
{
    public sealed partial class SectPeaks
    {
        private bool viewingFlames, showFlameMove, lotusMode;
        private Texture2D lotusAtlas,lotusBlast,lotusWard;
        private bool previewHigher;
        private int lotusMask,lastLotusQi;
        private int FirePage=>flameIndex/FlameGrade.PerTier;
        private int castAtlasIndex;
        private int flameIndex, flameMove, flameParts,backParts,rivalTier;
        private int rivalMember=-1;
        private int RivalFire=>rivalTier==0?-1:(rivalTier-1)*FlameGrade.PerTier+
            (rivalMember<0?(flameIndex+2)%FlameGrade.PerTier:rivalMember);
        private void CycleRival(int step)
        {
            rivalMember=(RivalFire+step+FlameGrade.PerTier)%FlameGrade.PerTier;
            DrawFlames();
        }
        private static string Power(TrialSkill skill)=>"×"+skill.scale.ToString("0.#").Replace('.',',');
        private float flameBegan;
        private float fireScale,fireOrigin,fireFeet,wideScale,wideOrigin;
        private int strikeBeat;
        private RawImage fireLock;
        private RectTransform flameStage;
        private RawImage flameCaster,flameDefender;
        private Text flameDamage,flameNote,lotusQi;
        private Vector2 impactSpot;
        private string flameHint,flameClash;
        private readonly Texture2D[] lotusSpirits=new Texture2D[15];
        private Texture2D flameAtlas,selectedLoop,selectedCast,selectedSurge,rivalSurge,selectedSeal,rivalSeal;
        private float stageDistance,meeting;
        private Texture2D castActor;
        private RawImage surgeFlash,fireBanner,fireHeart;
        private Text introLabel;
        private CanvasGroup opening;
        private readonly List<RawImage> flamePool=new();
        private readonly RawImage[] thumbnails=new RawImage[FlameGrade.PerTier];
        // Never load Resources while Unity is deserializing the MonoBehaviour.
        private TrialSkill[][] fireGroups;
        private TrialSkill[][] Fires => fireGroups??=SectArts.Flames.GroupBy(s=>s.fire).Select(g=>g.ToArray()).ToArray();
        private TrialSkill ChosenFlame => lotusMode && SectCombat.LotusReady?SectArts.Lotus:Fires[flameIndex][flameMove];
        private Action<FlameVfx.Stamp> previewStamp;

        private void OpenFlames()
        {
            if(BeginBag()) DrawFlames();
        }

        private void ChooseFire(int i)
        {
            lotusMode=false;
            flameIndex=(i+Fires.Length)%Fires.Length;
            flameMove=0;
            if(rivalTier>0)showFlameMove=true;
            DrawFlames();
        }

        private void ChooseMove(int i)
        {
            if(lotusMode)return;
            int n=Fires[flameIndex].Length;
            flameMove=(i+n)%n;
            showFlameMove=true;
            DrawFlames();
        }

        private void CastFlame()
        {
            Close();
            Combat.Request(ChosenFlame,showFlameMove?RivalFire:-1);
        }

        private void BindFlame(int index)
        {
            Combat.Bind(index,ChosenFlame);
            DrawFlames();
        }

        private void ReadFlames(Keyboard keys)
        {
            if(keys!=null)
            {
                if(keys.vKey.wasPressedThisFrame){Close();return;}
                if(keys.enterKey.wasPressedThisFrame){CastFlame();return;}
                if(keys.leftArrowKey.wasPressedThisFrame){ChooseFire(flameIndex-1);return;}
                if(keys.rightArrowKey.wasPressedThisFrame){ChooseFire(flameIndex+1);return;}
                if(keys.upArrowKey.wasPressedThisFrame){ChooseMove(flameMove-1);return;}
                if(keys.downArrowKey.wasPressedThisFrame){ChooseMove(flameMove+1);return;}
                for(int i=0;i<5;i++)
                    if(keys[(Key)((int)Key.Digit1+i)].wasPressedThisFrame){BindFlame(i);return;}
            }
            AnimateFlames();
        }

        private RawImage FlameImage(Transform parent,float x,float y,float w)
        {
            var raw=Rect(parent,x,y,w,w).gameObject.AddComponent<RawImage>();
            raw.texture=flameAtlas;
            raw.raycastTarget=false;
            return raw;
        }

        private void PaintFlame(FlameVfx.Stamp s)
        {
            if(flameParts==flamePool.Count)
            {
                var next=FlameImage(flameStage,0,0,1);
                next.rectTransform.pivot=new Vector2(.5f,.5f);
                flamePool.Add(next);
            }
            var img=flamePool[flameParts++];
            img.enabled=true;
            img.color=s.Tint;
            bool core=s.Fire<0 && !s.Lotus && !s.Cast && !s.Surge && !s.Seal && s.Tile<720 && s.Tile/FlameVfx.Frames==castAtlasIndex;
            img.texture=s.Spirit?lotusSpirits[s.Fire]:s.Lotus?(s.Tile>=FireLotusVfx.FirstWard?lotusWard:s.Tile>=FireLotusVfx.FirstBlast?lotusBlast:lotusAtlas):s.Seal?(s.Fire==castAtlasIndex?selectedSeal:rivalSeal):s.Surge?(s.Fire==castAtlasIndex?selectedSurge:rivalSurge)
                :s.Cast?selectedCast:core?selectedLoop:flameAtlas;
            img.uvRect=s.Spirit?FlameVfx.LoopUV(s.Tile):s.Lotus?FireLotusVfx.UV(s.Tile):s.Surge?FlameVfx.SurgeUV(s.Tile):s.Cast||s.Seal?FlameVfx.CastUV(s.Tile):core
                ?FlameVfx.LoopUV(Mathf.FloorToInt(Mathf.Repeat(Time.unscaledTime*60,120)))
                :FlameVfx.UV(s.Tile);
            var rt=img.rectTransform;
            rt.anchoredPosition=new Vector2(fireOrigin,showFlameMove?fireFeet:-325)+
                new Vector2(s.Position.x,s.Position.y+s.Lift)*fireScale;
            rt.sizeDelta=new Vector2(s.Width,s.Height*(s.Floor&&!showFlameMove?.58f:1))*fireScale;
            rt.localRotation=Quaternion.Euler(0,0,s.Angle);
            if(s.Order<0 && showFlameMove)rt.SetSiblingIndex(backParts++);
            else rt.SetAsLastSibling();
        }

        // Use a single scale for both axes, so slanted telegraphs still meet the
        // projectile tips. Reserve space around the most distant contact.
        private void FitFireStage(TrialSkill skill)
        {
            if(!showFlameMove){fireScale=skill.IsLotus?64:118;fireOrigin=258;return;}
            if(skill.IsLotus)
            {
                wideScale=fireScale=39;
                wideOrigin=fireOrigin=301-stageDistance*wideScale;
                return;
            }
            float left=-1.6f,right=stageDistance+1.45f,y=3;
            foreach(var wave in skill.waves)
                foreach(var a in wave.areas)
                {
                    float lo=a.From(stageDistance),hi=lo,reach=Mathf.Abs(a.y);
                    if(a.type==0)
                    {
                        float end=a.To(stageDistance);
                        lo=Mathf.Min(lo,end);
                        hi=Mathf.Max(hi,end);
                        reach=Mathf.Max(reach,Mathf.Abs(a.v));
                    }
                    float margin=a.r+(a.brush>=14?.62f:0);
                    left=Mathf.Min(left,lo-margin);
                    right=Mathf.Max(right,hi+margin);
                    y=Mathf.Max(y,reach+margin);
                }
            wideScale=fireScale=Mathf.Min(55,470/(right-left),178/y);
            wideOrigin=fireOrigin=258-(left+right)*fireScale*.5f;
        }

        private RawImage FlameActor(string sheet,float w,float h,float pivotX,float pivotY)
        {
            var img=FlameImage(flameStage,0,0,1);
            img.texture=Resources.Load<Texture2D>("SkillTrial/PixelFX/"+sheet);
            img.rectTransform.pivot=new Vector2(pivotX,pivotY);
            img.rectTransform.sizeDelta=new Vector2(w,h)*(fireScale*.0305f);
            return img;
        }

        private void AnimateSparring(TrialSkill skill,float age,float clock)
        {
            int clash=FlameGrade.Clash(skill.FireCode,RivalFire+1);
            bool cancelled=RivalFire>=0 && clash==0 && age>=meeting;
            bool resisted=clash<0 && age>=meeting;
            float rivalAge=age-FlameFlight.Delay(skill.FireCode);
            float counter=rivalAge-FlameFlight.Arrival;
            int pose=Mathf.Clamp(Mathf.RoundToInt(FlameVfx.CastFrame(skill,age)),1,14);
            if(resisted || cancelled)pose=Mathf.Clamp(8+Mathf.FloorToInt((age-meeting)*21),8,14);
            flameCaster.uvRect=new Rect(pose/16f,1-(skill.gesture%25+1)/25f,1/16f,1/25f);
            var at=new Vector2(fireOrigin,fireFeet);
            var zoom=Vector3.one*(fireScale/wideScale);
            flameCaster.rectTransform.localScale=zoom;
            flameDefender.rectTransform.localScale=zoom;
            bool recoil=resisted && counter>=0 && counter<.38f;
            float recoilPhase=recoil?counter/.38f:0;
            float jolt=Mathf.Sin(recoilPhase*Mathf.PI);
            flameCaster.texture=recoil?flameDefender.texture:castActor;
            if(recoil)flameCaster.uvRect=new Rect(Mathf.Floor(8*recoilPhase)/8f,1-8/25f,1/8f,1/25f);
            flameCaster.rectTransform.sizeDelta=(recoil?new Vector2(96,64):new Vector2(128,80))*(wideScale*.0305f);
            flameCaster.rectTransform.anchoredPosition=at+fireScale*new Vector2(-.28f,.16f)*jolt;
            flameCaster.rectTransform.localRotation=Quaternion.Euler(0,0,12*jolt);
            if(skill.IsLotus)
            {
                var rt=flameCaster.rectTransform;
                flameCaster.texture=LotusRider.Sheet;
                flameCaster.uvRect=LotusRider.UV(age);
                rt.pivot=new Vector2(.5f,LotusRider.Pivot);
                rt.sizeDelta=Vector2.one*(LotusRider.PreviewWidth*wideScale);
                rt.anchoredPosition=at+Vector2.up*(fireScale*LotusRider.Rise(age));
            }
            int beat=-1;
            for(int k=0;k<skill.contacts.Length && age>=skill.contacts[k];k++)
                if(skill.waves[k].Hits(stageDistance,impactSpot.x,impactSpot.y,.001f))beat=k;
            float secondsOnGround=SkillTempo.ToSeconds(age-NineLotus.Span);
            int groundTick=skill.IsLotus ? NineLotus.PulseCount(secondsOnGround) : 0;
            int row=0,frame=Mathf.FloorToInt(Mathf.Repeat(clock*9,8));
            if((RivalFire>=0 || skill.IsLotus && !previewHigher) && rivalAge>=0 && rivalAge<.87f){row=3;frame=Mathf.Min(7,(int)(rivalAge*10));}
            float push=0,lift=0,tilt=0;
            flameDamage.enabled=false;
            var feet=at+impactSpot*fireScale;
            fireLock.rectTransform.anchoredPosition=feet;
            if(beat>=0 && !resisted && !cancelled)
            {
                var hit=SkillMotion.For(skill.id,skill.IsLotus?NineLotus.Reaction(beat):beat==skill.contacts.Length-1?2:beat%2);
                float seconds=groundTick>0 ? secondsOnGround-groundTick*NineLotus.Interval
                    : SkillTempo.ToSeconds(age-skill.contacts[beat]);
                float u=Mathf.Clamp01(seconds/hit.Span);
                float arc=Mathf.Sin(Mathf.PI*u);
                if(u<1)
                {
                    row=(int)(u<.6f?hit.Contact:hit.Recover);
                    frame=Mathf.RoundToInt(7*(u<.6f?u/.6f:(u-.6f)/.4f));
                    tilt=-hit.Tilt*arc;
                    push=skill.IsLotus && beat>=3?0:hit.Push*arc/TrialState.PixelsPerMetre;
                    lift=hit.Lift*arc/TrialState.PixelsPerMetre;
                }
                if(seconds<.49f)
                {
                    flameDamage.enabled=true;
                    flameDamage.text="−"+(skill.IsLotus?NineLotus.Damage(lotusMask,beat):skill.power);
                    float aboveRing=skill.IsLotus && beat>=3 ? 3.24f : 1.83f;
                    flameDamage.rectTransform.anchoredPosition=feet+Vector2.up*(fireScale*aboveRing+seconds*48);
                    flameDamage.color=FlameVfx.Tone(skill.fire,1-Mathf.InverseLerp(.29f,.49f,seconds),.45f);
                    flameDamage.transform.SetAsLastSibling();
                }
            }
            flameDefender.uvRect=new Rect((frame+1)/8f,1-(row+1)/25f,-1/8f,1/25f);
            flameDefender.rectTransform.anchoredPosition=feet+new Vector2(push,lift)*fireScale;
            flameDefender.rectTransform.localRotation=Quaternion.Euler(0,0,tilt);
            if(resisted && counter>=0 && counter<.39f)
            {
                flameDamage.enabled=true;
                flameDamage.text="−"+Fires[RivalFire][0].power;
                flameDamage.rectTransform.anchoredPosition=at+Vector2.up*(fireScale*1.84f+counter*64);
                flameDamage.color=FlameVfx.Tone(RivalFire,1-Mathf.InverseLerp(.23f,.39f,counter),.45f);
                flameDamage.transform.SetAsLastSibling();
            }
            bool contacted=age>=meeting && RivalFire>=0;
            bool onGround=skill.IsLotus && secondsOnGround>=0 && secondsOnGround<NineLotus.BurnSeconds;
            flameNote.text=onGround?$"9 dị hỏa   ·   Còn {Mathf.CeilToInt(NineLotus.BurnSeconds-secondsOnGround)} giây":contacted?flameClash:flameHint;
            if(RivalFire>=0)
                flameNote.color=FlameVfx.Tone(contacted && clash>0?skill.fire:RivalFire,1,.32f);
            if(skill.IsLotus && !onGround && RivalFire<0)
            {
                bool hit=age>=(previewHigher?NineLotus.Arrival:NineLotus.Seal+.94f);
                flameNote.text=previewHigher
                    ? hit?"Phản phệ  ·  Mất 50% máu hiện tại":"Đối thủ cao hơn một đại cảnh giới"
                    : hit?"Đồng cảnh  ·  Hóa giải công pháp":age<.94f?"Tọa sen  ·  Thăng không":age<NineLotus.Seal-.26f?"Kết ấn  ·  Cửu hỏa hộ thân":age<NineLotus.Release?"Chín lửa kết sen":"Kim Liên xuất kích";
                flameNote.color=hit&&previewHigher?new Color(1,.53f,.51f):Gold;
            }
        }

        private void AnimateFlames()
        {
            float clock=Time.unscaledTime;
            var skill=ChosenFlame;
            if(skill.IsLotus && lotusQi)
            {
                int percent=SectCombat.QiPercent;
                if(lotusQi.text.Length==0 || percent!=lastLotusQi)
                {
                    lastLotusQi=percent;
                    lotusQi.text=SectCombat.LotusCharged?"Đã đủ linh lực để kết sen":$"Linh lực {percent}%  ·  Hồi đầy bằng C hoặc đan";
                    lotusQi.color=SectCombat.LotusCharged?Mint:Gold;
                }
            }
            float length=skill.span+(skill.IsLotus?SkillTempo.FromSeconds(NineLotus.BurnSeconds):0);
            float elapsed=(clock-flameBegan)*SkillTempo.Rate;
            float age=showFlameMove?Mathf.Repeat(elapsed,length+.6f):-1;
            for(int i=0;i<thumbnails.Length;i++)
            {
                int k=FirePage*FlameGrade.PerTier+i;
                thumbnails[i].uvRect=FlameVfx.UV(k*48+Mathf.FloorToInt(Mathf.Repeat(clock*24+k*3,48)));
            }
            if(showFlameMove)
            {
                if(skill.Grade>=2)
                {
                    var cue=new UltimateSequence(false,Combat.Mountain,false,age,skill);
                    float progress=Mathf.Clamp01(cue.Portrait);
                    opening.alpha=Mathf.SmoothStep(0,1,progress/.16f)*(1-Mathf.SmoothStep(0,1,(progress-.72f)/.28f));
                    float burst=skill.Grade>=3?Mathf.Exp(-Mathf.Abs(age-.64f)*29):0;
                    fireBanner.uvRect=TrialVisuals.Tile(cue.Frame,new Vector2Int(5,5));
                    fireBanner.rectTransform.localScale=Vector3.one*(1+.11f*burst);
                    fireHeart.uvRect=FlameVfx.LoopUV((int)Mathf.Repeat(age*75,120));
                    fireHeart.rectTransform.localScale=Vector3.one*(1+.31f*burst);
                    introLabel.transform.localScale=Vector3.one*(1+.04f*burst);
                }
                float attack=age-FlameFlight.Delay(skill.FireCode);
                float wide=Mathf.SmoothStep(0,1,(attack-1.015f)/.34f)*Mathf.SmoothStep(0,1,(length+.6f-age)/.66f);
                float close=skill.IsLotus?47:RivalFire>=0?56:68;
                fireScale=Mathf.Lerp(close,wideScale,wide);
                fireOrigin=Mathf.Lerp(258-stageDistance*close*.5f,wideOrigin,wide);
                fireFeet=Mathf.Lerp(skill.IsLotus?-396:-334,skill.IsLotus?-300:-264,wide);
                float hit=age-(skill.IsLotus?NineLotus.Bloom:skill.Grade<rivalTier?FlameFlight.Arrival:skill.contacts[strikeBeat]);
                float pulse=attack-FlameFlight.Release;
                float shock=skill.Grade>=3 && pulse>=0?Mathf.Exp(-pulse*15):0;
                float shake=shock*5;
                bool mutual=RivalFire>=0 && skill.Grade==rivalTier;
                if(age>=meeting)shake+=(mutual?8:3)*Mathf.Exp(-(age-meeting)*16);
                if(!mutual && hit>=0 && hit<.35f)shake+=Mathf.Max(skill.Grade,rivalTier)*3*Mathf.Exp(-hit*10);
                if(skill.IsLotus && age>=NineLotus.Echo)shake+=6*Mathf.Exp((NineLotus.Echo-age)*12);
                fireOrigin+=shake*Mathf.Sin(126*age);
                fireFeet+=shake*Mathf.Cos(93*age);
                float flash=skill.IsLotus && hit>=0?.39f*Mathf.Exp(-hit*14):0;
                if(skill.IsLotus && age>=NineLotus.Echo)flash+=.10f*Mathf.Exp((NineLotus.Echo-age)*14);
                surgeFlash.color=FlameVfx.Tone(skill.fire,.29f*shock+flash,.11f);
                surgeFlash.transform.SetAsLastSibling();
            }
            flameParts=backParts=0;
            previewStamp??=PaintFlame;
            FlameVfx.Draw(skill,age,clock,Vector2.zero,Vector2.right,stageDistance,previewStamp,true,RivalFire,
                petals:lotusMask,castSerial:1+Mathf.FloorToInt(elapsed/(length+.6f)));
            if(showFlameMove && skill.IsLotus && RivalFire<0)
            {
                float since=age-(previewHigher?NineLotus.Arrival:NineLotus.Seal+.94f);
                float rise=LotusRider.Rise(age);
                if(!previewHigher && since<0 && since>-.38f)
                {
                    float x=Mathf.Lerp(.49f,stageDistance,-since/.38f);
                    PaintFlame(new FlameVfx.Stamp(3,Vector2.right*x,1.36f,.61f,180,new Color(.5f,.9f,1),10,false,.92f+rise*Mathf.Clamp01(1+since/.38f),false,lotus:true));
                }
                FireLotusVfx.Response(Vector2.zero,since,previewHigher,previewStamp,rise);
            }
            for(int i=flameParts;i<flamePool.Count;i++)flamePool[i].enabled=false;
            if(showFlameMove)AnimateSparring(skill,age,clock);
        }

        private void DrawFlames()
        {
            CleanupPanel();
            lotusMode &= SectCombat.LotusReady;
            lotusMask=NineLotus.Best(SectCombat.Collection);
            if(lotusMode)
                for(int i=0;i<lotusSpirits.Length;i++)
                    if((lotusMask&(1<<i))!=0 && !lotusSpirits[i])lotusSpirits[i]=FlameVfx.Loop(i);
            if(lotusMode && !lotusAtlas)
            {
                lotusAtlas=Resources.Load<Texture2D>(FireLotusVfx.Path);
                lotusBlast=Resources.Load<Texture2D>(FireLotusVfx.Path+"Blast");
                lotusWard=Resources.Load<Texture2D>(FireLotusVfx.Path+"Ward");
            }
            viewingFlames=true;
            bagPage=BagPage.Techniques;
            flameBegan=Time.unscaledTime;
            flamePool.Clear();
            if(!flameAtlas)flameAtlas=Resources.Load<Texture2D>(FlameVfx.Atlas);
            castAtlasIndex=ChosenFlame.fire;
            selectedLoop=FlameVfx.Loop(castAtlasIndex);
            selectedCast=Resources.Load<Texture2D>(FlameVfx.Atlas+"Cast"+castAtlasIndex);
            selectedSurge=Resources.Load<Texture2D>(FlameVfx.Atlas+"Surge"+castAtlasIndex);
            rivalSurge=RivalFire>=0?Resources.Load<Texture2D>(FlameVfx.Atlas+"Surge"+RivalFire):null;
            selectedSeal=castAtlasIndex>=5?Resources.Load<Texture2D>("SkillTrial/PixelFX/"+TrialSkill.FlameSeal(castAtlasIndex)):null;
            rivalSeal=RivalFire>=5?Resources.Load<Texture2D>("SkillTrial/PixelFX/"+TrialSkill.FlameSeal(RivalFire)):null;
            stageDistance=RivalFire>=0 || lotusMode ? 4.86f : 3.45f;
            meeting=FlameFlight.Meeting(stageDistance,ChosenFlame.FireCode,RivalFire+1,out _);
            var p=Frame(book,0,0,1390,758,Brass,Night).parent as RectTransform;
            p.anchorMin=p.anchorMax=p.pivot=new Vector2(.5f,.5f);
            p.anchoredPosition=Vector2.zero;
            var skill=ChosenFlame;
            Color theme=skill.FlameTint;
            FitFireStage(skill);
            Label(p,31,12,262,57,"Dị hỏa ngũ hành",28,Paper,true);
            Label(p,302,16,268,50,$"{NineLotus.CountOf(SectCombat.Collection)}/15 đã thu thập   ·   {(SectCombat.LotusReady?56:55)} chiêu",18,Gold,true);
            Button(p,677,19,280,45,Combat.FreePractice?(lotusMode?"Luyện thử  ·  Vẫn tốn khí":"Luyện thử  ·  Miễn phí"):"Dùng khí và hồi chiêu",
                Combat.FreePractice?Jade:Row,()=>{Combat.FreePractice=!Combat.FreePractice;Combat.ResetPractice();DrawFlames();});
            Button(p,972,19,217,45,"Sổ chiêu thức",Panel,()=>{viewingFlames=false;DrawTechniques();});
            Button(p,1204,19,157,45,"V    Đóng",Row,Close);
            Box(p,28,79,1334,1,Border);
            for(int i=0;i<3;i++)
            {
                int page=i*FlameGrade.PerTier;
                var entry=Fires[page][0];
                var name=entry.realm+"  "+Power(entry);
                var tab=Button(p,28+i*143,97,136,45,name,FirePage==i?Jade:Panel,
                    ()=>ChooseFire(page+flameIndex%FlameGrade.PerTier));
                tab.fontSize=15;
            }
            for(int i=0;i<thumbnails.Length;i++)
            {
                int k=FirePage*FlameGrade.PerTier+i;
                var entry=Fires[k][0];
                var shade=entry.FlameTint;
                var b=Button(p,28,151+i*90,422,82,"",Color.Lerp(Ink,shade,!lotusMode && k==flameIndex?.25f:.045f),()=>ChooseFire(k));
                var tile=b.transform.parent;
                if(!lotusMode && k==flameIndex)Box(tile,0,0,4,82,shade);
                thumbnails[i]=FlameImage(tile,8,-1,84);
                Label(tile,98,7,310,36,entry.manual,21,!lotusMode && k==flameIndex?Color.white:Paper,true);
                Label(tile,99,42,194,28,"Hệ "+entry.kind+"     ·     "+Fires[k].Length+" chiêu",16,shade,true);
                if((SectCombat.Collection&(1<<k))!=0)
                    Center(tile,302,42,114,28,lotusMode && (lotusMask&(1<<k))!=0?"Kết sen":"Đã thu",15,Gold,true);
            }
            if(SectCombat.LotusReady)
                Button(p,28,606,422,48,NineLotus.Name+"   ·   9 cánh",lotusMode?Jade:Row,()=>{
                    lotusMode=true;showFlameMove=true;DrawFlames();
                });
            else
                Center(p,28,606,422,48,$"Đánh trúng bia hoặc quái để thu thập   ·   {NineLotus.CountOf(SectCombat.Collection)}/9",16,Gold,true);
            var stage=Frame(p,467,97,517,497,Border,new Color32(7,16,25,255));
            flameStage=Rect(stage,0,0,515,495);
            var stageMask=flameStage.gameObject.AddComponent<RectMask2D>();
            if(showFlameMove)
            {
                stageMask.padding=new Vector4(0,47,0,81);
                stageMask.softness=new Vector2Int(7,15);
            }
            if(showFlameMove)
            {
                impactSpot=FlameVfx.Impact(skill,stageDistance,out strikeBeat);
                fireLock=FlameImage(flameStage,0,0,40);
                fireLock.rectTransform.pivot=Vector2.one*.5f;
                fireLock.uvRect=FlameVfx.UV(727);
                fireLock.color=skill.FlameTint;
                flameCaster=FlameActor("Casting1",128,80,62/128f,9/80f);
                castActor=(Texture2D)flameCaster.texture;
                flameDefender=FlameActor("Ember",96,64,.5f,6/64f);
                surgeFlash=FlameImage(flameStage,0,0,515);
                surgeFlash.texture=Texture2D.whiteTexture;
                flameDamage=Center(flameStage,0,0,100,32,"−"+skill.power,19,Gold,true);
                flameDamage.rectTransform.pivot=Vector2.one*.5f;
                var outline=flameDamage.gameObject.AddComponent<Outline>();
                outline.effectColor=new Color32(30,10,18,240);
            }
            Center(stage,0,17,515,29,skill.realm.ToUpperInvariant()+"     /     HỆ "+skill.kind.ToUpperInvariant(),16,theme,true);
            Center(stage,5,44,505,47,skill.manual,32,Paper,true);
            if(showFlameMove && skill.Grade>=2)
            {
                int width=skill.IsLotus?320:skill.Grade>=3?372:306;
                var ribbon=Rect(stage,(515-width)/2,84,width,width*.28f);
                opening=ribbon.gameObject.AddComponent<CanvasGroup>();
                opening.blocksRaycasts=false;
                fireBanner=FlameImage(ribbon,0,0,width);
                fireBanner.rectTransform.sizeDelta=new Vector2(width,width*.28f);
                fireBanner.texture=Resources.Load<Texture2D>("SkillTrial/PixelFX/"+(skill.IsLotus?FireLotusVfx.Sheet:TrialSkill.FlameSeal(skill.fire))+"Intro");
                introLabel=Center(ribbon,width*.01f,width*.064f,width*.45f,width*.13f,skill.name,14,Paper,true);
                introLabel.resizeTextForBestFit=true;
                introLabel.resizeTextMinSize=10;
                introLabel.resizeTextMaxSize=15;
                fireHeart=FlameImage(ribbon,width*.578f,1,width*.265f);
                fireHeart.texture=selectedLoop;
                fireHeart.enabled=!skill.IsLotus;
            }
            string hint=showFlameMove?(skill.IsLotus?"Kết sen  ·  Tiêu hết linh lực":skill.name):skill.IsLotus?"Mỗi cánh mang màu của một dị hỏa":"Đồng giai triệt tiêu, khác giai lửa mạnh đi tiếp";
            if(showFlameMove && RivalFire>=0)
            {
                var foe=Fires[RivalFire][0];
                hint=skill.Grade==foe.Grade?"Đồng giai  ·  Bùng nổ và triệt tiêu":
                    skill.Grade>foe.Grade?skill.manual+" thiêu rụi "+foe.manual:skill.manual+" bị "+foe.manual+" dập tắt";
            }
            flameClash=hint;
            flameHint=showFlameMove && RivalFire>=0?"Đối đầu với "+Fires[RivalFire][0].manual:hint;
            bool duelling=showFlameMove && RivalFire>=0;
            int margin=duelling?57:10;
            flameNote=Center(stage,margin,439,515-2*margin,38,flameHint,17,Muted);
            flameNote.resizeTextForBestFit=true;
            flameNote.resizeTextMinSize=12;
            flameNote.resizeTextMaxSize=17;
            if(duelling)
            {
                var colour=Color.Lerp(Row,Fires[RivalFire][0].FlameTint,.27f);
                Button(stage,9,437,42,42,"‹",colour,()=>CycleRival(-1));
                Button(stage,464,437,42,42,"›",colour,()=>CycleRival(1));
            }
            bool realmDemo=lotusMode && showFlameMove;
            if(realmDemo)
                Button(p,614,606,189,48,previewHigher?"Xem  ·  Vượt cảnh":"Xem  ·  Đồng cảnh",Row,()=>{
                    previewHigher=!previewHigher;rivalTier=0;DrawFlames();
                });
            Button(p,467,606,realmDemo?140:230,48,showFlameMove?"Xem dáng lửa":"Xem chiêu đang chọn",Panel,()=>{
                showFlameMove=!showFlameMove;DrawFlames();
            });
            Button(p,realmDemo?810:707,606,realmDemo?174:277,48,(realmDemo?"Đối  ·  ":"Đối hỏa  ·  ")+(RivalFire<0?"Tắt":Fires[RivalFire][0].realm),
                RivalFire<0?Row:Jade,()=>{rivalTier=(rivalTier+1)%4;showFlameMove=true;DrawFlames();});
            if(lotusMode)
            {
                Label(p,1008,98,350,38,"CHÍN CÁNH   ·   9 LỬA MẠNH NHẤT",17,Gold,true);
                for(int i=0,j=0;i<15;i++)
                {
                    if((lotusMask&(1<<i))==0)continue;
                    int y=139+j*34;
                    var art=Fires[i][0];
                    Box(p,1009,y+4,3,21,art.FlameTint);
                    Label(p,1020,y,240,29,art.manual,16,art.FlameTint,true);
                    Label(p,1265,y,98,29,art.realm,15,Muted);
                    j++;
                }
                int strength=NineLotus.Strength(lotusMask);
                int burn=NineLotus.BurnDamage(lotusMask);
                Label(p,1009,440,355,29,$"Sát thương chiêu   ·   {8*strength}",16,Paper);
                Label(p,1009,468,355,28,$"Lửa trên đất 5 giây   ·   {burn} × {NineLotus.Pulses} nhịp",16,Gold);
                Label(p,1009,496,350,31,$"Tối đa {8*strength+burn*NineLotus.Pulses} sát thương",19,Gold,true);
            }
            else DrawFireMoves(p,skill,theme);
            if(lotusMode)
            {
                string timing=Combat.FreePractice?"Bỏ hồi chiêu":$"Hồi chiêu {skill.cd} s";
                Label(p,1009,529,355,28,"Tốn 100% linh lực  ·  "+timing,16,Paper);
                lotusQi=Label(p,1009,557,355,28,"",16,Gold,true);
            }
            else Label(p,1009,528,350,36,$"{Combat.Cost(skill):0.#} linh lực    ·    Hồi chiêu {skill.cd} s",17,Muted);
            bool practice=showFlameMove && RivalFire>=0 && Combat.FreePractice && Combat.Network==null;
            Button(p,1006,596,355,58,practice?"Enter    Đối hỏa với người rơm":"Enter    Thi triển trên bản đồ",Jade,CastFlame);
            Label(p,476,676,218,48,"Gán vào phím",18,Gold,true);
            for(int i=0;i<5;i++)
            {
                int k=i;
                var bound=Combat.Slots[i];
                var key=Button(p,622+149*i,668,141,61,(i+1)+"   "+bound.name,skill==bound?Jade:Row,()=>BindFlame(k));
                key.resizeTextForBestFit=true;
                key.resizeTextMinSize=13;
                key.resizeTextMaxSize=16;
            }
            AnimateFlames();
        }

        private void DrawFireMoves(RectTransform p,TrialSkill skill,Color theme)
        {
            Label(p,1008,98,350,38,"HỎA KỸ    /    "+Fires[flameIndex].Length,18,theme,true);
            for(int i=0;i<Fires[flameIndex].Length;i++)
            {
                int k=i;
                Button(p,1006,143+59*i,355,51,(i+1)+"     "+Fires[flameIndex][i].name,
                    k==flameMove?Color.Lerp(Ink,theme,.32f):Panel,()=>ChooseMove(k));
            }
            Label(p,1009,386,342,103,skill.description,18,Paper);
            Label(p,1009,490,350,37,skill.contacts.Length+" nhịp    ·    "+skill.power+" sát thương / nhịp",17,theme,true);
        }
    }
}
