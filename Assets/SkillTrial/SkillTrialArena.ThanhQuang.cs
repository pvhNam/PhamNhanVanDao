using UnityEngine;

namespace PhamNhanVanDao.SkillTrial
{
    public sealed partial class SkillTrialArena
    {
        private ThanhQuang ink;
        private TrialSkill inkSkill;
        private string inkWard;
        private float wardStart,wardEnd;
        private bool wardAlly;
        private Vector2 inkFrom,inkTo,inkDirection;
        private float inkStarted,inkLaunch,inkImpact,inkFinish;
        private float[] inkBeats;
        private readonly string[] inkHits=new string[Stances.Length];
        private readonly float[] inkTimes=new float[Stances.Length];

        private void BeginInk(TrialSkill skill,Vector2 origin,Vector2 point,Vector2 aim,
            float release,float hit,float[] beats=null)
        {
            if(!ThanhQuang.Supports(skill.id))return;
            inkSkill=skill;
            if(skill.id is "CP46-1" or "CP48-1")
            {
                inkWard=skill.id;
                wardAlly=skill.id=="CP46-1" && point==Ally;
                wardStart=Now;
                wardEnd=skill.id=="CP48-1"?state.GuardUntil:
                    wardAlly?state.AllyShieldUntil:state.ShieldUntil;
            }
            inkFrom=origin;
            // RunCast checks the whole ray for the forge cannon. Stop the art
            // at the struck dummy without shortening the gameplay segment.
            inkTo=skill.id=="CP26-2" && SegmentHit(origin,point,Dummy) ? Dummy : point;
            inkDirection=aim;
            inkStarted=Now;
            inkLaunch=release;
            inkImpact=hit;
            inkBeats=beats;
            float last=beats is {Length:>0}?Mathf.Max(hit,inkStarted+beats[^1]):hit;
            inkFinish=Mathf.Max(castUntil,last+.55f);
            inkFinish=Mathf.Max(inkFinish,hit+ThanhQuang.RuneRecovery(skill.id));
            if(skill.id=="CP23-1")inkFinish=Mathf.Max(inkFinish,inkStarted+1.41f);
            if(skill.id=="CP14-1")inkFinish=Mathf.Max(inkFinish,hit+ThanhQuang.SwordHold);
        }

        private void StartBladeInk(TrialSkill skill,SwordMove move,Vector2 direction)
        {
            inkSkill=null;
            if(!ThanhQuang.Supports(skill.id))return;
            Vector2 delta=Dummy-swordEnd;
            bool shot=move.Form is BladeForm.Wave or BladeForm.Frost;
            float reach=shot ? Metres(skill.range) : Mathf.Min(move.Reach,Metres(skill.range));
            Vector2 target=move.Form==BladeForm.Dash ? swordEnd :
                delta.magnitude<=reach+HitRadius && Vector2.Dot(direction,delta.normalized)>=move.Alignment
                    ? Dummy : Clamp(swordEnd+direction*reach);
            float contact=Now+move.Contacts[0];
            BeginInk(skill,shot?swordEnd:swordStart,target,direction,contact,
                shot?contact+.32f:contact,move.Contacts);
        }

        // Flight time is resolved by ReleaseSword, after the opening step.
        private void LaunchInk(TrialSkill skill,Vector2 origin,Vector2 target,float hit)
        {
            if(inkSkill!=skill)return;
            inkFrom=origin;
            inkTo=target;
            inkLaunch=Now;
            inkImpact=hit;
            inkFinish=Mathf.Max(castUntil,hit+.55f);
        }

        private void DrawInk()
        {
            if(ink==null)return;
            const float px=TrialState.PixelsPerMetre;
            ink.Clear();
            float now=Now;
            if(inkWard!=null && inkSkill?.id!=inkWard && !stage.Relics.SideCast &&
                scrollSkill==null && crimsonSkill==null && !state.Mountain.Active && swordMove?.Form!=BladeForm.Flight)
            {
                if(now>=wardEnd || (inkWard=="CP46-1" && (wardAlly?state.AllyShield:state.Shield)<=0))
                    inkWard=null;
                else ink.Ward(inkWard,(wardAlly?Ally:player)/px,now-wardStart,wardEnd-now);
            }
            if(zone!=null && zone.Placed<=now && now<zone.Until)
                ink.Field(zone.Skill,zone.Point/px,zone.Radius/px,now);
            if(inkSkill!=null)
            {
                bool disc=inkSkill.mode=="Boomerang";
                if(disc) inkFinish=Mathf.Max(inkFinish,now+.4f);
                if(now>=inkFinish || (disc && !discActive))inkSkill=null;
                else ink.Cast(inkSkill,inkFrom/px,player/px,inkTo/px,inkDirection,
                    now-inkStarted,inkLaunch-inkStarted,inkImpact-inkStarted,inkFinish-inkStarted,
                    inkBeats,disc:disc?discPoint/px:null,petKind:petKind);
            }
            for(int i=0;i<inkHits.Length;i++)
            {
                if(inkHits[i]==null)continue;
                float elapsed=now-inkTimes[i];
                if(elapsed>=.29f)inkHits[i]=null;
                else ink.Contact(inkHits[i],ScrollFoot(i)/px,elapsed);
            }
            ink.Submit();
        }
    }
}
