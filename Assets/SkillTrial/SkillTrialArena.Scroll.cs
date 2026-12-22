using PhamNhanVanDao.World;
using UnityEngine;

namespace PhamNhanVanDao.SkillTrial
{
    public sealed partial class SkillTrialArena
    {
        private TrialSkill scrollSkill;
        private Vector2 scrollCenter;
        private int scrollBeat;
        private float scrollShock,scrollDamage,scrollSide;
        private readonly float[] scrollContact=new float[Stances.Length];
        private bool HasScroll => equipment.weapon==ScrollWeapon.Id;
        private int scrollMove;
        private bool scrollAttack;
        private float scrollComboUntil,scrollTravel;
        private Vector2 scrollAim,scrollMuzzle;

        private void StartScrollAttack()
        {
            EndArt();
            stage.StopCast();
            stage.EndGesture();
            stage.Relics.Reset();
            swordMove=null;
            pose="Cast";
            scrollAttack=true;
            scrollMove=Now<scrollComboUntil ? (scrollMove+1)%3 : 0;
            var weapon=WeaponForm.For(ScrollWeapon.Id);
            var origin=player;
            float reach=Metres((weapon.Reach+(scrollMove==2?.4f:0))*(1+equipment.ReachBonus*.01f));
            var delta=Vector2.ClampMagnitude((aimManual?pointer:Dummy)-origin,reach);
            if(delta.sqrMagnitude>1) look=delta.normalized;
            facing=look.x<0 ? 1 : -1;
            scrollAim=origin+delta;
            swingAt=Now;
            float duration=SkillTempo.FromSeconds(SectCombat.BasicDuration(scrollMove)*weapon.Speed);
            castUntil=recovery=Now+duration;
            scrollComboUntil=castUntil+SkillTempo.FromSeconds(.42f);
            scrollTravel=.47f*delta.magnitude/reach;
            artCaption.text=equippedWeapon.Name;
            artCaption.color=equippedWeapon.Tint;
            statusText.text=artName.text=weapon.Name(scrollMove);
            chainText.text="";
            int move=scrollMove;
            var aim=scrollAim;
            float power=SectCombat.BasicPower(move)*(1+equipment.PowerBonus*.01f);
            Later(Now+duration*(SectCombat.FirePhase(0)+scrollTravel),()=>{
                if(state.Health<=0) return;
                for(int i=0;i<formation.Length;i++)
                {
                    if(i>0 && !flankLabels[i-1].enabled) continue;
                    if(EnemyHealth(i)<=0 || !SegmentHit(origin,aim,formation[i])) continue;
                    ScrollHit(i,power,delta.normalized,equippedWeapon.Tint,ScrollWeapon.Source,move);
                }
            });
        }

        private void DrawEquippedScroll()
        {
            if(state.Health<=0 || (!scrollAttack && Now<castUntil))return;
            const float scale=TrialState.PixelsPerMetre;
            float phase=scrollAttack ? (Now-swingAt)/(castUntil-swingAt)-SectCombat.FirePhase(0) : -1;
            float pulse=ScrollWeapon.Pulse(phase);
            float side=look.x<0?-1:1;
            var gesture=ScrollWeapon.Gesture(side,scrollMove,phase,Now);
            Vector2 at=player/scale+gesture.offset;
            DrawCrimson(HeavenScroll.Roll,4,Mathf.Repeat(Now*.85f,1),at,ScrollWeapon.Width(pulse),
                gesture.angle,Now<state.StealthUntil?.45f:1,true);
            if(phase<=0) scrollMuzzle=at;
            if(phase<=0 || phase>=scrollTravel)return;
            float f=phase/scrollTravel;
            var fx=ScrollWeapon.Stroke(scrollMove,f);
            var flight=ScrollWeapon.Flight(scrollMove,f,scrollMuzzle,(scrollAim+ActorHeight)/scale);
            DrawCrimson(fx.key,fx.grid,(fx.cell+.1f)/(fx.grid*fx.grid),flight.point,fx.width,flight.angle,1,true);
        }

        private float ScrollHit(int i,float power,Vector2 dir,Color tint,string source,int beat)
        {
            float before=EnemyHealth(i);
            if(i==0) Hit(power,tint,incoming:dir,heavy:beat==2,rising:beat==1,source:source,beat:beat);
            else
            {
                flankHealth[i-1]=Mathf.Max(0,before-state.OutgoingDamage(power,Now));
                Impact(i,dir,before-EnemyHealth(i),heavy:beat==2,rising:beat==1,source:source,beat:beat);
                visuals.Number($"-{before-EnemyHealth(i):0.#}",ScrollFoot(i)+ActorHeight+Vector2.up*44,tint,Now);
            }
            return before-EnemyHealth(i);
        }

        private Vector2 ScrollFoot(int slot) => formation[slot]+Vector2.up*Metres(stage.Seals[slot].Lift);

        // A pointer over a flying actor refers to its ground projection, even
        // when the actor's head is visually outside the seal's radius.
        private Vector2 SealAim(TrialSkill skill)
        {
            Vector2 best=aimManual?pointer:Dummy;
            float score=aimManual?ActorHeight.sqrMagnitude:float.PositiveInfinity;
            for(int i=0;i<formation.Length;i++)
            {
                float lift=stage.RivalHeight(i);
                if(lift<=.1f || EnemyHealth(i)<=0 || (PeakTraining.Battle && i!=0)) continue;
                float range=(formation[i]-player).magnitude;
                if(range>Metres(skill.range)) continue;
                var chest=formation[i]+Vector2.up*Metres(lift)+ActorHeight;
                float distance=aimManual?(chest-pointer).sqrMagnitude:range*range;
                if(distance>=score) continue;
                score=distance;
                best=formation[i];
            }
            return best;
        }

        private void StartScroll(TrialSkill s,Vector2 point,Vector2 direction)
        {
            EndArt();
            stage.Relics.Reset();
            scrollSkill=s;
            scrollCenter=point;
            scrollSide=direction.x<0?-1:1;
            scrollBeat=0;
            scrollDamage=scrollShock=0;
            System.Array.Fill(scrollContact,float.NegativeInfinity);
            TrackSeals(0);
            recovery=castUntil=Now+s.span;
            stage.Cast(s.id,direction.x<0,s.contacts[0],s.span,s.contacts);
            Accent(s,player,point);
            artCaption.color=chainText.color=new Color(.54f,1,.92f);
        }

        private void ResetScrollLens()
        {
            arena.anchoredPosition=Vector2.zero;
            arena.localScale=Vector3.one;
            liveView.rectTransform.anchoredPosition=Vector2.zero;
            liveView.rectTransform.localScale=Vector3.one;
        }

        private (Vector2 center,float width) ScrollLens(float t,float span)
        {
            // The fixed 1008 x 568 court has less headroom than the world
            // camera. Track the tips, then ease back to show the full wall.
            const float scale=TrialState.PixelsPerMetre;
            float follow=Mathf.SmoothStep(0,1,Mathf.Min(t/.53f,(span-t)/.55f));
            float close=HeavenScroll.CloseUp(t);
            float zoom=1+follow*(-.18f+.135f*close+.084f*HeavenScroll.StrikeZoom(t));
            var subject=player+Vector2.up*123;
            subject.x+=scrollSide*98*(1-Mathf.SmoothStep(0,1,(t-1)/.42f));
            float sea=HeavenScroll.Breach(t-scrollSkill.contacts[2]);
            var field=Vector2.Lerp(player,scrollCenter,.5f+.15f*sea)+Vector2.up*(127+26*sea);
            var center=Vector2.Lerp(field,subject,close)*follow;
            var shake=new Vector2(Mathf.Sin(t*107),Mathf.Cos(t*91))*(scrollShock*6);
            BattleLens(center,zoom,shake);
            return (center/scale,14.2f/zoom);
        }

        private void BattleLens(Vector2 center,float zoom,Vector2 shake)
        {
            arena.anchoredPosition=shake-zoom*center;
            arena.localScale=Vector3.one*zoom;
            // The court is a full-frame image with a top-left pivot. Keep it
            // covering the viewport while the actors and effects move together.
            Vector2 corner=new Vector2(-arena.rect.width,arena.rect.height)*.5f;
            liveView.rectTransform.anchoredPosition=corner*(1/zoom-1)+center;
            liveView.rectTransform.localScale=Vector3.one/zoom;
        }

        private void ClearSeals() => System.Array.Clear(stage.Seals,0,stage.Seals.Length);

        private void TrackSeals(float t)
        {
            if(t>=HeavenScroll.Impact) return;
            for(int i=0;i<formation.Length;i++)
            {
                ref var seal=ref stage.Seals[i];
                if((PeakTraining.Battle && i!=0) || EnemyHealth(i)<=0) { seal=default; continue; }
                float height=stage.RivalHeight(i);
                if(!seal.Held && height>.1f && (formation[i]-scrollCenter).magnitude<=Metres(scrollSkill.radius))
                    seal.Catch(t,height);
                seal.Track(t);
                if(i==0 && seal.Held) attackAt=0;
            }
        }

        private void TickScroll()
        {
            var s=scrollSkill;
            float t=Now-swingAt;
            crimsonUsed=0;
            if(state.Health<=0)
            {
                resonance.Stop();
                stage.StopCast();
                scrollSkill=null;
                ClearSeals();
                ResetScrollLens();
                HideUnusedLayers();
                return;
            }
            scrollShock=Mathf.MoveTowards(scrollShock,0,Time.deltaTime*4);
            TrackSeals(t);
            while(scrollBeat<s.contacts.Length && t>=s.contacts[scrollBeat])
            {
                int beat=scrollBeat++;
                scrollShock=HeavenScroll.Shock(beat);
                for(int i=0;i<formation.Length;i++)
                {
                    if((PeakTraining.Battle && i!=0) || EnemyHealth(i)<=0) continue;
                    var delta=formation[i]-scrollCenter;
                    ref var seal=ref stage.Seals[i];
                    if(!seal.Held && delta.magnitude>Metres(s.radius)) continue;
                    if(beat==2) seal=default;
                    var dir=delta.sqrMagnitude<1?look:delta.normalized;
                    float lost=ScrollHit(i,HeavenScroll.Power(s,beat),dir,chainText.color,s.id,beat);
                    if(EnemyHealth(i)<=0) seal=default;
                    else if(beat==1 && lost>0)
                    {
                        seal.Catch(s.contacts[beat],stage.RivalHeight(i));
                        if(i==0) attackAt=0;
                    }
                    if(seal.Held) velocity[i]=default;
                    if(lost<=0) continue;
                    scrollDamage+=lost;
                    scrollContact[i]=s.contacts[beat];
                }
                chainText.text=$"Nhịp {scrollBeat}/{s.contacts.Length}  ·  {scrollDamage:0.#} sát thương";
            }
            if(t<s.span)
            {
                const float scale=TrialState.PixelsPerMetre;
                var body=HeavenScroll.Body(t);
                var hero=player/scale+new Vector2(scrollSide*body.Shift,body.Lift);
                var lens=ScrollLens(t,s.span);
                HeavenScroll.Draw(s,t,hero,scrollCenter/scale,scrollSide,HasScroll,lens.center,lens.width,DrawCrimson);
                for(int i=0;i<formation.Length;i++)
                {
                    var seal=stage.Seals[i];
                    seal.Draw(DrawCrimson,formation[i]/scale,t);
                    HeavenScroll.Contact(DrawCrimson,formation[i]/scale+Vector2.up*seal.Lift,t-scrollContact[i],scrollBeat-1);
                }
            }
            else
            {
                ResetScrollLens();
                ClearSeals();
                scrollSkill=null;
            }
            HideUnusedLayers();
        }
    }
}
