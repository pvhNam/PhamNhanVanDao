using System.Collections.Generic;
using PhamNhanVanDao.World;
using UnityEngine;
using UnityEngine.UI;

namespace PhamNhanVanDao.SkillTrial
{
    public sealed partial class SkillTrialArena
    {
        private readonly float[] brokenUntil=new float[Stances.Length];
        private readonly float[] crimsonContact=new float[Stances.Length];
        private readonly List<RawImage> crimsonLayers=new();
        private readonly Dictionary<string,Texture2D> crimsonTextures=new();
        private TrialSkill crimsonSkill;
        private Vector2 crimsonCenter;
        private int crimsonSlot,crimsonBeat,crimsonUsed;
        private float crimsonDamage,crimsonShock;
        private readonly BloodStorm storm=new();
        private RawImage stormLayer;
        private readonly CrimsonArts.WardRush rush=new();
        private readonly RawImage[] rushEchoes=new RawImage[CrimsonArts.WardRush.EchoCapacity];
        private const float WardDepth=.495f;
        private static Vector2 WardGround(Vector2 px) => new(px.x/TrialState.PixelsPerMetre,px.y/(TrialState.PixelsPerMetre*WardDepth));
        private static Vector2 WardView(Vector2 at) => new(at.x,at.y*WardDepth);
        private Vector2? WardEnemy(int i) => EnemyHealth(i)>0 && (!PeakTraining.Battle || i==0) ? WardGround(formation[i]) : null;
        private static bool WardFree(Vector2 from,Vector2 at)
        {
            var px=WardView(at)*TrialState.PixelsPerMetre;
            return px==Clamp(px);
        }

        private void AdvanceRush(TrialSkill s,float t)
        {
            if(rush.Ready(s,crimsonBeat,t))
            {
                var from=crimsonBeat>0 ? rush.To : WardGround(player);
                rush.Plan(s,crimsonBeat,WardGround(crimsonCenter),from,formation.Length,WardEnemy,WardFree);
                crimsonSlot=rush.Slot;
                if(crimsonSlot>=0)
                {
                    look=WardView(rush.Direction).normalized;
                    facing=look.x<0?1:-1;
                }
            }
            float at=crimsonBeat<s.contacts.Length ? Mathf.Min(t,s.contacts[crimsonBeat]) : t;
            player=WardView(rush.At(at))*TrialState.PixelsPerMetre;
        }

        // Capture the actual casting cell after Animate has applied the pose,
        // including its weapon and the signed UVs for a left-facing attack.
        private void DrawRushEchoes()
        {
            if(crimsonSkill?.id!=CrimsonArts.Ward)
            {
                if(rushEchoes[0])
                    foreach(var echo in rushEchoes)
                        if(echo && echo.enabled) echo.enabled=false;
                return;
            }
            var caster=stage.HeroImage;
            var pose=caster.rectTransform;
            float t=Now-swingAt;
            while(rush.TakeEcho(t,out int index,out Vector2 foot))
            {
                var echo=rushEchoes[index];
                if(!echo) echo=rushEchoes[index]=Actor("Tàn ảnh Xích Kiếm","PixelFX/Jade",1,1);
                echo.texture=caster.texture;
                echo.uvRect=caster.uvRect;
                var r=echo.rectTransform;
                r.pivot=pose.pivot;
                r.sizeDelta=pose.sizeDelta;
                r.localRotation=pose.localRotation;
                r.localScale=pose.localScale;
                r.anchoredPosition=WardView(foot)*TrialState.PixelsPerMetre+(pose.anchoredPosition-player);
                int order=pose.GetSiblingIndex();
                r.SetSiblingIndex(order-(r.GetSiblingIndex()<order?1:0));
                echo.enabled=true;
            }
            for(int i=0;i<rushEchoes.Length;i++)
            {
                var echo=rushEchoes[i];
                if(!echo || !echo.enabled) continue;
                var tint=rush.EchoColor(i,t);
                if(tint.a<.01f) echo.enabled=false;
                else echo.color=tint;
            }
        }

        private int CrimsonTarget(TrialSkill skill)
        {
            int slot=-1;
            float nearest=float.MaxValue;
            for(int i=0;i<formation.Length;i++)
            {
                if(!InReach(i,skill)) continue;
                float d=aimManual ? (formation[i]+ActorHeight-pointer).sqrMagnitude :
                    (formation[i]-player).sqrMagnitude;
                if(d>=nearest) continue;
                slot=i;
                nearest=d;
            }
            return slot;
        }

        private void StartCrimson(TrialSkill s,int slot,Vector2 direction)
        {
            EndArt();
            stage.Relics.Reset();
            crimsonSkill=s;
            crimsonSlot=slot;
            crimsonCenter=s.id==CrimsonArts.Ward ? player : formation[slot];
            if(s.id==CrimsonArts.Ward) rush.Reset(slot,WardGround(player));
            crimsonBeat=0;
            System.Array.Fill(crimsonContact,float.NegativeInfinity);
            crimsonDamage=crimsonShock=0;
            recovery=castUntil=Now+s.span;
            stage.Cast(s.id,direction.x<0,s.contacts[0],s.span,s.contacts);
            var clip=Resources.Load<AudioClip>(s.ResonancePath);
            if(clip) resonance.PlayOneShot(clip);
            artCaption.color=chainText.color=new Color(1,.54f,.57f);
        }

        private void ClearCrimson()
        {
            if(crimsonSkill?.id==CrimsonArts.Prison) ResetScrollLens();
            crimsonSkill=null;
            if(stormLayer) stormLayer.enabled=false;
            foreach(var raw in crimsonLayers) raw.enabled=false;
            System.Array.Clear(brokenUntil,0,brokenUntil.Length);
        }

        private void TickCrimson()
        {
            if(stormLayer) stormLayer.enabled=false;
            var s=crimsonSkill;
            const float scale=TrialState.PixelsPerMetre;
            if(s==null)
            {
                crimsonUsed=0;
                if(HasScroll && !state.Mountain.Active && activeMyriad==null)
                    DrawEquippedScroll();
                else if(Current.Crimson && Now>=castUntil && state.Health>0 && !state.Mountain.Active)
                    CrimsonArts.Blades(player/scale,DrawCrimson);
                HideUnusedLayers();
                return;
            }
            float t=Now-swingAt;
            bool dashing=s.id==CrimsonArts.Ward;
            if(dashing && state.Health<=0)
            {
                crimsonSkill=null;
                crimsonUsed=0;
                arena.anchoredPosition=Vector2.zero;
                resonance.Stop();
                stage.StopCast();
                HideUnusedLayers();
                return;
            }
            crimsonShock=Mathf.MoveTowards(crimsonShock,0,Time.deltaTime*4);
            while(true)
            {
                if(dashing) AdvanceRush(s,t);
                if(crimsonBeat>=s.contacts.Length || t<s.contacts[crimsonBeat]) break;
                int beat=crimsonBeat++;
                bool final=crimsonBeat==s.contacts.Length;
                if(final && s.id is CrimsonArts.Triad or CrimsonArts.Prison)
                    crimsonShock=CrimsonArts.Shake(s,true);
                for(int i=0;i<formation.Length;i++)
                {
                    if(dashing)
                    {
                        if(!InReach(i,s) || !final && !rush.Reached(i,WardGround(player),WardGround(formation[i]))) continue;
                    }
                    else if((PeakTraining.Battle && i!=0) || EnemyHealth(i)<=0 ||
                            !CrimsonArts.InZone(s,crimsonCenter/scale,formation[i]/scale,i==crimsonSlot)) continue;
                    float before=EnemyHealth(i);
                    float power=CrimsonArts.Power(s,beat,brokenUntil[i]>Now);
                    bool cage=s.id==CrimsonArts.Prison && !final && beat>=BloodStorm.RainBeats;
                    Vector2 dir=(formation[i]-(cage || final && CrimsonArts.RadialFinish(s)?crimsonCenter:player)).normalized;
                    if((dashing && !final) || dir==Vector2.zero) dir=look;
                    if(i==0) BladeHit(s,power,Red,final||cage,!final&&!cage,beat,dir);
                    else
                    {
                        flankHealth[i-1]=Mathf.Max(0,before-state.OutgoingDamage(power,Now));
                        Impact(i,dir,before-EnemyHealth(i),final||cage,!final&&!cage,source:s.id,beat:beat);
                    }
                    float loss=before-EnemyHealth(i);
                    if(loss>0 && final && s.id==CrimsonArts.Fang)
                    {
                        brokenUntil[i]=Now+SkillTempo.FromSeconds(s.duration);
                        visuals.Number("Phá giáp",formation[i]+ActorHeight+Vector2.up*53,Gold,Now);
                    }
                    crimsonDamage+=loss;
                    crimsonContact[i]=s.contacts[beat];
                    crimsonShock=CrimsonArts.Shake(s,final);
                }
                chainText.text=$"Nhịp {crimsonBeat}/{s.contacts.Length}  ·  {crimsonDamage:0.#} sát thương";
            }
            crimsonUsed=0;
            if(t<s.span)
            {
                var rupture=storm.At(s,t);
                if(s.id==CrimsonArts.Prison)
                {
                    float dt=t-s.contacts[^1];
                    float reveal=BloodStorm.Reveal(dt),blast=BloodStorm.Blast(dt);
                    float follow=Mathf.SmoothStep(0,1,Mathf.Min((t-2.36f)/.73f,(s.span-t)/.71f));
                    float zoom=1-follow*(.14f+.365f*reveal+.215f*blast+.135f*BloodStorm.ContactFrame(dt));
                    var center=Vector2.Lerp(player,crimsonCenter,.62f+.21f*reveal)+
                        Vector2.up*((1.27f+2.89f*reveal+.62f*blast+1.04f*BloodStorm.ContactFrame(dt))*scale);
                    BattleLens(center*follow,zoom,BloodStorm.Recoil(dt,crimsonShock,t)*scale);
                }
                else arena.anchoredPosition=new Vector2(Mathf.Sin(t*107),Mathf.Cos(t*91))*(crimsonShock*7);
                Vector2 origin=player/scale;
                if(rupture)
                {
                    if(!stormLayer)
                    {
                        stormLayer=Rect("Huyết Ngục • Địa chấn",arena).gameObject.AddComponent<RawImage>();
                        stormLayer.raycastTarget=false;
                        stormLayer.material=rupture;
                        stormLayer.rectTransform.sizeDelta=Vector2.one*(BloodStorm.Span*scale);
                        stormLayer.rectTransform.pivot=new Vector2(.5f,.34f);
                    }
                    stormLayer.enabled=true;
                    stormLayer.rectTransform.anchoredPosition=crimsonCenter;
                    origin.y+=BloodStorm.Lift(t,s.contacts[^1]);
                }
                CrimsonArts.Draw(s,t,origin,crimsonCenter/scale,look.x<0?-1:1,DrawCrimson,rupture);
                if(dashing) rush.Draw(t,WardView(rush.From),player/scale,WardView(rush.Target),DrawCrimson);
                for(int i=0;i<formation.Length;i++)
                    CrimsonArts.Contact(s,crimsonBeat-1,t-crimsonContact[i],formation[i]/scale,DrawCrimson);
            }
            else
            {
                if(dashing) player=crimsonCenter;
                ResetScrollLens();
                crimsonSkill=null;
            }
            HideUnusedLayers();
        }

        private void HideUnusedLayers()
        {
            for(int i=crimsonUsed;i<crimsonLayers.Count;i++)
                if(crimsonLayers[i].enabled) crimsonLayers[i].enabled=false;
        }

        private Transform previousBack,previousFront;

        private void DrawCrimson(string key,int grid,float phase,Vector2 at,float size,float angle,float alpha,bool front)
        {
            if(!crimsonTextures.TryGetValue(key,out var texture))
                crimsonTextures[key]=texture=visuals.Texture("PixelFX/"+key);
            if(crimsonUsed==crimsonLayers.Count)
            {
                var layer=Actor("Huyết Ảnh","PixelFX/"+key,1,1);
                layer.enabled=false;
                crimsonLayers.Add(layer);
            }
            if(crimsonUsed==0) previousBack=previousFront=null;
            var raw=crimsonLayers[crimsonUsed++];
            var boundary=front ? dummyLabel.transform : stage.FirstActor;
            // As pens leave or slips break the pool reuses slots with new
            // neighbours. Preserve the order in which this frame was drawn.
            var previous=front ? previousFront : previousBack;
            if(!raw.enabled || raw.texture!=texture ||
                ((scrollSkill!=null || crimsonSkill?.id==CrimsonArts.Prison) &&
                    previous && raw.transform.GetSiblingIndex()<previous.GetSiblingIndex()) ||
                front!=(raw.transform.GetSiblingIndex()>stage.FirstActor.GetSiblingIndex()))
            {
                raw.texture=texture;
                int index=boundary.GetSiblingIndex();
                raw.transform.SetSiblingIndex(index-(raw.transform.GetSiblingIndex()<index?1:0));
            }
            if(front)previousFront=raw.transform;else previousBack=raw.transform;
            if(stormLayer && stormLayer.enabled && key==crimsonSkill?.fx)
            {
                // The storm sits above the floor plate but below the actors and steel.
                int plate=raw.transform.GetSiblingIndex();
                int layer=stormLayer.transform.GetSiblingIndex();
                if(layer!=plate+1) stormLayer.transform.SetSiblingIndex(plate+(layer<plate?0:1));
                previousBack=stormLayer.transform;
            }
            raw.enabled=true;
            raw.color=new Color(1,1,1,alpha);
            int cell=Mathf.Clamp((int)(phase*grid*grid),0,grid*grid-1);
            raw.uvRect=TrialVisuals.Tile(cell,new Vector2Int(grid,grid));
            raw.rectTransform.anchoredPosition=at*TrialState.PixelsPerMetre;
            raw.rectTransform.sizeDelta=new Vector2(Metres(size),Metres(size)*raw.texture.height/raw.texture.width);
            raw.rectTransform.localScale=(key is "ScriptureKun" or "ScriptureBreach") && scrollSide<0 ? new Vector3(-1,1,1) : Vector3.one;
            raw.rectTransform.localRotation=Quaternion.Euler(0,0,angle);
        }
    }
}
