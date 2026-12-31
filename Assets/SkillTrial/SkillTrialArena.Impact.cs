using UnityEngine;

namespace PhamNhanVanDao.SkillTrial
{
    public sealed partial class SkillTrialArena
    {
        // The current feet are the collision positions. Sparring opponents step back
        // to their starting marks after the impulse, unless the hit defeated them.
        private static readonly Vector2[] Stances = { new(65,-34), new(213,-167), new(391,-48) };
        private readonly Vector2[] formation = (Vector2[])Stances.Clone();
        private readonly Vector2[] velocity = new Vector2[Stances.Length];
        private readonly float[] resume = new float[Stances.Length];
        private readonly float[] stagger = new float[Stances.Length];
        private readonly float[] lastRapidNumber = new float[Stances.Length];
        private readonly int[] rapidCount = new int[Stances.Length];
        private readonly float[] rapidLoss = new float[Stances.Length];
        private Vector2 heroImpulse;
        private readonly float[] nextFlinch=new float[3];
        private float anchored, resist, haste, hasteFactor, bound;
        private float MoveRate => Now<anchored?.7f:Now<haste?hasteFactor:1;

        private void Gesture(TrialSkill skill,int actor,float when)
        {
            float side=actor==1 ? Dummy.x-player.x : actor==2 ? 1 : look.x;
            Later(when,() =>
            {
                if(actor==1 && state.TargetHealth<=0 || actor==0 && state.Health<=0) return;
                stage.Respond(actor,skill.id,side);
            });
        }

        private void ResetImpacts()
        {
            heroImpulse=default;
            anchored=resist=haste=bound=0;
            stage.ResetReactions();
            for(int i=0;i<formation.Length;i++)
            {
                formation[i]=Stances[i];
                nextFlinch[i]=rapidCount[i]=0;
                velocity[i]=default;
                resume[i]=stagger[i]=rapidLoss[i]=0;
                lastRapidNumber[i]=-1;
            }
        }

        private void MoveImpacts()
        {
            float dt=Time.deltaTime, decay=Mathf.Exp(-14f*dt);
            for(int i=0;i<formation.Length;i++)
            {
                if(stage.Seals[i].Held) velocity[i]=default;
                formation[i]=Clamp(formation[i]+velocity[i]*((1-decay)/14f));
                velocity[i]*=decay;
                if(!stage.Seals[i].Held && Now>=resume[i] && EnemyHealth(i)>0 && (i!=0 || Now>=bound))
                    formation[i]=Vector2.MoveTowards(formation[i],Stances[i],dt*(i==0 && Now<state.TargetSlowUntil?62:155));
                if(rapidLoss[i]>0 && Now-lastRapidNumber[i]>.52f)
                {
                    string hits=rapidCount[i]>1?$" · {rapidCount[i]} kiếm":"";
                    visuals.Number($"−{rapidLoss[i]:0.##}"+hits,formation[i]+new Vector2(i==2?-36:0,94),Gold,Now,compact:true);
                    rapidCount[i]=0;
                    lastRapidNumber[i]=Now;
                    rapidLoss[i]=0;
                }
            }
            if(!IsBladeActive(swordMove,Now-swingAt) && activeMyriad==null)
                player=Clamp(player+heroImpulse*((1-decay)/14f));
            heroImpulse*=decay;
        }

        private void ContactFlash(Vector2 foot,Vector2 dir,bool blocked,bool broken,float force,bool rapid)
        {
            float size=rapid?88:broken?212:116+force*60;
            Vector2 point=foot+ActorHeight-dir*(blocked?38:11);
            visuals.Spawn("PixelFX/"+(broken?"Crack":blocked?"Deflect":"Strike"),point,
                point+dir*(rapid?6:14),size,size,Color.white,Now-.009f,rapid?.15f:.32f,
                Heading(dir),sheetGrid:4);
            if(force>=1 && !blocked)
                visuals.Spawn("PixelFX/Cinders",foot,foot+dir*27,184,119,Color.white,Now,.41f,sheetGrid:4);
        }

        private void Impact(int slot,Vector2 incoming,float loss,bool heavy=false,bool rapid=false,
            bool blocked=false,bool broken=false,bool rising=false,string source=null,int beat=0)
        {
            bool repulse=source=="CP42-2";
            if(loss<=0 && !blocked && !repulse)return;
            // Resolve damage for every contact, only coalesce visual feedback.
            if(rapid)
            {
                if(!blocked){ rapidLoss[slot]+=loss; rapidCount[slot]++; }
                if(!broken && EnemyHealth(slot)>0 && Now<nextFlinch[slot])return;
                nextFlinch[slot]=Now+.074f;
            }
            if(!blocked && ThanhQuang.Supports(source))
            {
                inkHits[slot]=source;
                inkTimes[slot]=Now;
            }
            var motion=SkillMotion.For(source,beat,rapid);
            bool fatal=EnemyHealth(slot)<=0;
            Vector2 dir=incoming.sqrMagnitude<.01f?Vector2.right:incoming.normalized;
            float force=fatal?1.4f:broken?1.05f:blocked?.15f:rapid?.30f:heavy||loss>=44?1.18f:
                Mathf.Lerp(.43f,.88f,loss/43);
            if(!repulse) ContactFlash(ScrollFoot(slot),dir,blocked,broken,force,rapid);
            float distance=blocked&&!broken?2:motion.Push!=0?motion.Push:force*36;
            if(!blocked && !rapid && Mathf.Abs(distance)<55 && source!="CP13-1" && source!="CP33-2")
                distance*=1.32f;
            if(source=="CP47-2" && Now<anchored) distance=Metres(2);
            if(repulse) distance=Metres(1.5f);
            if((slot==0 && Now<bound) || (source==EmperorDamage.Id && beat==2)) distance=0;
            // Limit the travel of sustained attacks without suppressing individual impacts.
            Vector2 target=Stances[slot]+Vector2.ClampMagnitude(formation[slot]-Stances[slot]+dir*distance,rapid?21:Mathf.Max(54,Mathf.Abs(distance)));
            velocity[slot]=(target-formation[slot])*14;

            float span=rapid?.12f:blocked&&!broken?.16f:fatal?.5f:force>=1?.44f:.295f;
            if((!fatal || source==CrimsonArts.Prison && beat==BloodStorm.LastBeat) &&
                (!blocked || broken) && motion.Span>0) span=motion.Span;
            resume[slot]=Now+(rapid?.075f:Mathf.Max(.21f,span));
            stagger[slot]=Now+span;
            if(slot==0 && (fatal || (!rapid && (!blocked || broken)))) attackAt=0;
            if(slot==0) hurtAt=Now+span;
            else flankFlash[slot-1]=Now+span;
            stage.React(slot==0?1:slot+2,dir,force,span,blocked&&!broken,rising,fatal,source,blocked&&!broken?default:motion);

        }
    }
}
