using UnityEngine;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.SkillTrial
{
    // Both views use projected metres. World draws sprites and the trial draws UI quads.
    internal static class CrimsonArts
    {
        internal const string Fang="HA01-1", Wheel="HA01-2", Triad="HA01-3", Ward="HA01-4", Prison="HA01-5";
        internal const float PierceBonus=1.18f;
        // The baked rain strip still starts 0.88 s before the first contact.
        // Only the cast clock includes the extra time spent forming the seal.
        internal const float IntroEnd=2.68f;
        internal static bool RadialFinish(TrialSkill s) => s.id is Triad or Ward or Prison;
        internal static bool InZone(TrialSkill s,Vector2 center,Vector2 foot,bool locked) =>
            s.id==Fang ? locked : (foot-center).sqrMagnitude<=s.radius*s.radius;

        // Power is per cast. Reserve extra weight for the final strike.
        private static int ExtraWeight(TrialSkill s) => s.id switch
        {
            Triad => s.contacts.Length-2, // half the cast on the closing impact
            Ward => 3,
            _ => 1
        };
        // Eleven showers, two alternating walls of blades, one execution.
        private static int PrisonWeight(int hits) => hits<=BloodStorm.RainBeats ? hits*50 :
            hits<=BloodStorm.LastBeat ? 550+(hits-BloodStorm.RainBeats)*55 : 1320;

        internal static float Power(TrialSkill s,int beat,bool pierced)
        {
            if(s.id==Prison)
                return s.power*(pierced?PierceBonus:1f)*(PrisonWeight(beat+1)-PrisonWeight(beat))/1320f;
            int extra=ExtraWeight(s);
            int weight=beat==s.contacts.Length-1 ? 1+extra : 1;
            return s.power*(pierced?PierceBonus:1f)*weight/(s.contacts.Length+extra);
        }

        // Posts use integer HP. Round cumulative damage to conserve each cast's total.
        internal static int Portion(TrialSkill s,int beat,int total)
        {
            if(s.id==Prison)
                return RoundToInt(total*(PrisonWeight(beat+1)/1320f))-RoundToInt(total*(PrisonWeight(beat)/1320f));
            float unit=(float)total/(s.contacts.Length+ExtraWeight(s));
            int end=beat==s.contacts.Length-1 ? total : RoundToInt((beat+1)*unit);
            return end-RoundToInt(beat*unit);
        }

        internal static float Shake(TrialSkill s,bool last) => s.id switch
        {
            Triad => last?1.08f:.21f,
            Prison => last?2.25f:.52f,
            Ward => last?.68f:.10f,
            _ => last?.38f:.085f
        };

        // Simulate both scenes in ground metres. Project the arena's short axis
        // only at the boundary so a foot outside the red ellipse cannot be hit.
        internal sealed class WardRush
        {
            private const float Approach=.055f, FollowThrough=.035f, ReturnLead=.055f;
            private const float EchoLife=.175f;
            public const int EchoCapacity=12;
            private readonly float[] born=new float[EchoCapacity];
            private int cursor,sample,samples;
            public Vector2 From { get; private set; }
            public Vector2 To { get; private set; }
            public Vector2 Target { get; private set; }
            public Vector2 Direction { get; private set; }
            public int Slot { get; private set; }
            private int next,leg;
            private float begin,hit,end,split;

            public void Reset(int first,Vector2 center)
            {
                leg=Slot=-1;
                next=Max(0,first);
                From=To=Target=center;
                cursor=sample=samples=0;
                System.Array.Fill(born,float.NegativeInfinity);
            }

            private static float Launch(TrialSkill s,int beat) => beat<s.contacts.Length
                ? s.contacts[beat]-Approach : s.contacts[^1]+ReturnLead;

            public bool Ready(TrialSkill s,int beat,float t) => beat!=leg && t>=Launch(s,beat);

            // Always cross the victim first. Shorten the exit by a wall, then
            // turn along the edge if there is no room to continue straight.
            private Vector2 Exit(TrialSkill s,Vector2 center,System.Func<Vector2,Vector2,bool> clear)
            {
                float heading=Atan2(Direction.y,Direction.x)*Rad2Deg;
                for(int k=0;k<9;k++)
                {
                    float turn=((k+1)/2)*28*(k%2==0?1:-1);
                    Vector2 ray=k==0 ? Direction : Axis(heading+turn);
                    for(float d=1.28f;d>=.63f;d-=.32f)
                    {
                        Vector2 at=Target+ray*d;
                        if(InZone(s,center,at,false) && clear(Target,at) && clear(center,at))
                            return at;
                    }
                }
                return Vector2.MoveTowards(Target,From,.8f);
            }

            private static float Projected(Vector2 v) => new Vector2(v.x,v.y*.5f).magnitude;

            public void Plan(TrialSkill s,int beat,Vector2 center,Vector2 feet,int count,
                System.Func<int,Vector2?> enemy,System.Func<Vector2,Vector2,bool> clear)
            {
                leg=beat;
                Slot=-1;
                From=feet;
                Target=To=center;
                begin=Launch(s,beat);
                bool recall=beat==s.contacts.Length;
                hit=recall ? begin : s.contacts[beat];
                end=recall ? begin+.12f : hit+FollowThrough;
                for(int i=0;!recall && i<count;i++)
                {
                    int index=(next+i)%count;
                    var enemyAt=enemy(index);
                    if(!enemyAt.HasValue) continue;
                    Vector2 point=enemyAt.Value;
                    if(!InZone(s,center,point,false) || !clear(feet,point) || !clear(center,point)) continue;
                    Target=point;
                    Direction=(point-feet).normalized;
                    if(Direction==Vector2.zero) Direction=Axis(beat*137+19);
                    To=Exit(s,center,clear);
                    Slot=index;
                    next=(index+1)%count;
                    break;
                }
                float approach=Projected(Target-From);
                float distance=approach+Projected(To-Target);
                split=distance>.0001f ? approach/distance : 1;
                sample=0;
                samples=distance<.23f ? 0 : Clamp(CeilToInt(distance/.96f),1,6);
            }

            private float Progress(float t)
            {
                if(Slot<0) return Ease(InverseLerp(begin,end,t));
                if(t<hit)
                {
                    float u=InverseLerp(begin,hit,t);
                    return split*u*u*(2-u);
                }
                float left=1-InverseLerp(hit,end,t);
                return 1-(1-split)*left*left;
            }

            private Vector2 Along(float u) => u<split
                ? Vector2.Lerp(From,Target,InverseLerp(0,split,u))
                : Vector2.Lerp(Target,To,InverseLerp(split,1,u));

            public Vector2 At(float t) => leg<0 ? From : Along(Progress(t));

            // Emit at fixed distances, including any marks crossed in a slow
            // frame. A saved pose stays at its own footprint as the hero turns.
            public bool TakeEcho(float t,out int index,out Vector2 foot)
            {
                index=-1;
                foot=default;
                if(sample>=samples || Progress(t)*samples<sample+.56f) return false;
                float u=(sample+.06f)/samples;
                sample++;
                index=cursor;
                cursor=(cursor+1)%EchoCapacity;
                born[index]=Min(t,Lerp(begin,end,u));
                foot=Along(u);
                return true;
            }

            public Color EchoColor(int index,float t)
            {
                float age=Clamp01((t-born[index])/EchoLife);
                return new Color(1,Lerp(.69f,.08f,age),Lerp(.76f,.25f,age),.70f*(1-Ease(age)));
            }

            public bool Reached(int index,Vector2 feet,Vector2 point) =>
                index==Slot && (point-feet).sqrMagnitude<=.05f*.05f;

            public void Draw(float t,Vector2 from,Vector2 hero,Vector2 mark,Paint paint)
            {
                if(leg<0) return;
                float dt=t-end;
                Vector2 line=hero-from;
                float distance=line.magnitude;
                if(distance>.10f && dt<.085f)
                {
                    float slope=Atan2(line.y,line.x)*Rad2Deg;
                    paint("CrimsonRush",1,0,(hero+from)*.5f+Vector2.up*.55f,distance,slope,
                        .78f*Ease((.085f-dt)/.085f),false);
                }
                dt=t-hit;
                if(Slot<0 || dt<-.034f || dt>.099f) return;
                Vector2 aim=mark-from;
                if(aim.sqrMagnitude<.0001f) aim=Direction;
                float angle=Atan2(aim.y,aim.x)*Rad2Deg+(leg%2==0?22:-24);
                paint("CrimsonCut",4,InverseLerp(-.034f,.099f,dt),
                    mark+Vector2.up*.69f,2.86f,angle,1,true);
            }
        }

        internal static float Frame(float t,float[] hits,float span,bool rush=false)
        {
            if(t<hits[0]) return Lerp(0,8,t/hits[0]);
            for(int i=1;i<hits.Length;i++)
                if(t<hits[i])
                {
                    float u=InverseLerp(hits[i-1],hits[i],t);
                    return rush ? 8+4*Sin(2*PI*u) : 8+3*Sin(PI*u);
                }
            return Lerp(8,15,InverseLerp(hits[hits.Length-1],span,t));
        }

        internal delegate void Paint(string key,int grid,float phase,Vector2 at,float size,float angle,float alpha,bool front);

        // The steel sprite points along +X. Its tip lies 41 pixels to the right
        // of the pivot in a 128 pixel cell. The target and the tip meet on contact.
        private readonly struct Blade
        {
            public readonly Vector2 Center;
            public readonly float Angle, Size, Light;
            public Vector2 Tip => Center+Axis(Angle)*(Size*41f/128f);

            public Blade(Vector2 center,float angle,float size=1.64f,float light=1)
            {
                Center=center;
                Angle=angle;
                Size=size;
                Light=light;
            }

            public static Blade AtTip(Vector2 tip,float angle,float size) =>
                new(tip-Axis(angle)*(size*41f/128f),angle,size);
        }

        private static Vector2 Axis(float degrees) =>
            new(Cos(degrees*Deg2Rad),Sin(degrees*Deg2Rad));

        private static float Ease(float t) => SmoothStep(0,1,t);

        private static Blade Travel(Blade a,Blade b,float f,float arc=0)
        {
            float u=Ease(f);
            return new Blade(Vector2.Lerp(a.Center,b.Center,u)+Vector2.up*(4*u*(1-u)*arc),
                LerpAngle(a.Angle,b.Angle,u),Lerp(a.Size,b.Size,u),Lerp(a.Light,b.Light,u));
        }

        private static Blade Hover(Vector2 hero,int i)
        {
            Vector2 offset=i switch
            {
                -1 => new Vector2(-1.24f,.87f),
                 0 => new Vector2(-.91f,.66f),
                 _ => new Vector2(.99f,.79f)
            };
            float phase=Time.time*3.4f+i*2*PI/3;
            float tilt=i switch { -1=>-14f, 0=>-4f, _=>11f };
            return new Blade(hero+offset+new Vector2(.038f*Cos(phase),.075f*Sin(phase)),
                -90+tilt+2.5f*Sin(Time.time*3+i),1.34f,0);
        }

        private static void Sword(Paint paint,Blade blade,int index,bool front,float alpha=1)
        {
            if(alpha<=.001f) return;
            if(blade.Light>0)
                paint("CrimsonJian",1,0,blade.Center,blade.Size,blade.Angle,alpha*blade.Light,front);
            paint("CrimsonSteel",4,Repeat(Time.time*1.4f+index*.29f,1),
                blade.Center,blade.Size,blade.Angle,alpha,front);
        }

        internal static void Blades(Vector2 hero,Paint paint)
        {
            for(int i=-1;i<=1;i++) Sword(paint,Hover(hero,i),i,false);
        }

        private static Blade Ring(TrialSkill s,Vector2 origin,float time,int slot)
        {
            // Slots 0, 4, 8 belong to the caster's three swords. Other slots are echoes.
            bool main=slot%4==0;
            if(s.id==Ward)
            {
                float a=slot*PI/6f-time*1.38f;
                float pulse=0;
                foreach(float hit in s.contacts) pulse=Max(pulse,Clamp01(1-Abs(time-hit)/.18f));
                float collapse=Ease(1+(time-s.contacts[^1])/.15f);
                float r=s.radius*(.85f+.09f*pulse-.66f*collapse);
                var point=origin+new Vector2(Cos(a)*r,Sin(a)*r*.495f+.68f+.09f*Cos(4*time+slot));
                return new Blade(point,-90+(21-75*collapse)*Cos(a),main?2.02f:1.44f,.62f+.38f*pulse);
            }
            float angle=slot*30+(s.id==Wheel?95:-41)*time+20;
            float radius=(s.id==Wheel?1.44f:1.68f)*Lerp(.25f,1,Ease(time/.43f));
            return new Blade(origin+Axis(angle)*radius,angle,main?1.62f:1.17f,.86f);
        }

        private static Blade Volley(TrialSkill s,float t,int i,Blade home,Vector2 gate,Vector2 target)
        {
            bool fang=s.id==Fang;
            Blade orbit=fang ? home : Travel(home,Ring(s,gate,t,4*i),t/.19f);
            if(!fang) orbit=Travel(orbit,home,InverseLerp(s.span-.28f,s.span,t));
            for(int beat=i;beat<s.contacts.Length;beat+=3)
            {
                float dt=t-s.contacts[beat];
                float duration=fang?.24f:.26f;
                float back=fang?.33f:.23f;
                if(dt< -duration-.11f || dt>back+.02f) continue;
                Vector2 from=fang ? home.Center+Vector2.up*(i==1?-.18f:.48f)
                    : Ring(s,gate,s.contacts[beat]-duration,4*i).Center;
                Vector2 dir=target-from;
                float angle=Atan2(dir.y,dir.x)*Rad2Deg;
                var ready=new Blade(from,angle);
                var strike=Blade.AtTip(target,angle,1.78f);
                if(dt< -duration) return Travel(orbit,ready,(dt+duration+.11f)/.11f);
                if(dt<=0) return Travel(ready,strike,1+dt/duration);
                return Travel(strike,orbit,(dt-.02f)/back,i==1?-.32f:.58f);
            }
            return orbit;
        }

        private static Blade Triangle(TrialSkill s,float t,int i,Blade home,Vector2 goal)
        {
            // Match the three helix anchors on the foreshortened PixelFX floor.
            Vector2 vertex=Axis(90-120*i)*(.89f*s.radius);
            vertex.y*=.495f;
            float drop=t-s.contacts[i];
            Blade planted=Blade.AtTip(goal+vertex,-90,2.86f);
            if(drop<-.22f)
                return Travel(home,new Blade(planted.Center+Vector2.up*1.62f,-90,planted.Size),
                    t/(s.contacts[i]-.22f),.72f);
            if(drop<0) return new Blade(planted.Center+Vector2.up*(1.62f*Ease(-drop/.22f)),-90,planted.Size);
            float finish=t-s.contacts[3];
            // The two side seals release their swords before the central
            // blade falls. Only the upper vertex supplies the executioner.
            if(i!=0) return Travel(planted,home,InverseLerp(-.54f,-.20f,finish),.82f);
            return Plunge(planted,home,goal,finish,4.82f,1.84f,.13f,.42f);
        }

        private static Blade Plunge(Blade from,Blade home,Vector2 goal,float dt,
            float size,float lift,float hold,float recall)
        {
            var impact=Blade.AtTip(goal+Vector2.up*.18f,-90,size);
            var raised=new Blade(impact.Center+Vector2.up*lift,-90,size);
            if(dt<-.21f) return Travel(from,raised,InverseLerp(-.54f,-.21f,dt),.36f);
            // Accelerate vertically all the way to contact.
            if(dt<0)
            {
                float u=1+dt/.21f;
                return new Blade(Vector2.Lerp(raised.Center,impact.Center,u*u),-90,size);
            }
            return Travel(impact,home,(dt-hold)/recall,.72f);
        }

        // The generator bakes only the light, dust and cracks. Use the same polar
        // pattern here for the six accompanying swords in each rain wave.
        private const int RainLanes=7;
        private static Vector2 RainPoint(TrialSkill s,Vector2 goal,int beat,int lane)
        {
            float a=beat*2.39996f+2*PI*lane/RainLanes;
            float spread=Sin(beat*9+lane);
            float r=(lane==0?18:48+41*spread*spread)*s.radius/110;
            return goal+new Vector2(Cos(a)*r,-Sin(a)*r*.495f);
        }

        private static Blade Rain(TrialSkill s,float t,int i,Blade home,Vector2 gate,Vector2 goal)
        {
            int last=s.contacts.Length-1;
            var orbit=Travel(home,Ring(s,gate,t,i*4),t/.37f);
            for(int beat=i;beat<BloodStorm.RainBeats;beat+=3)
            {
                float dt=t-s.contacts[beat];
                if(dt<-.36f || dt>.32f) continue;
                var impact=Blade.AtTip(RainPoint(s,goal,beat,0),-90,3.51f);
                var raised=new Blade(impact.Center+Vector2.up*5.3f,-90,impact.Size);
                if(dt<-.16f) return Travel(orbit,raised,(dt+.36f)/.2f,.58f);
                if(dt<0)
                {
                    float u=1+dt/.16f;
                    return new Blade(Vector2.Lerp(raised.Center,impact.Center,u*u),-90,impact.Size);
                }
                return Travel(impact,orbit,(dt-.04f)/.28f,.94f);
            }
            float end=t-s.contacts[last];
            if(end<-.54f) return orbit;
            if(i!=1) return Travel(orbit,home,InverseLerp(-.54f,-.21f,end),.28f);
            return Plunge(orbit,home,goal,end,6.48f,2.24f,.22f,.51f);
        }

        private static void RainEchoes(TrialSkill s,float t,Vector2 goal,Paint paint)
        {
            int last=s.contacts.Length-1;
            for(int beat=0;beat<BloodStorm.RainBeats;beat++)
            {
                float delta=t-s.contacts[beat];
                if(delta<-.16f || delta>.5f) continue;
                for(int lane=1;lane<RainLanes;lane++)
                {
                    float f=(delta+.19f-lane*.012f)/.405f;
                    if(f<=0 || f>=1) continue;
                    float h=(91+22*Cos(beat+lane))*s.radius/110;
                    float fall=Clamp01(f/.405f);
                    float angle=-90+Cos(beat+lane)*12;
                    Vector2 tip=RainPoint(s,goal,beat,lane)-Axis(angle)*(5.8f*(1-fall*fall));
                    if(fall<1)
                        paint("CrimsonTrail",1,0,tip-Axis(angle)*2.47f,4.95f,angle,.84f*fall,false);
                    Sword(paint,Blade.AtTip(tip,angle,h),lane,false,.94f*Ease(f/.12f)*Ease((1-f)/.42f));
                }
            }
            float burst=t-s.contacts[last];
            if(t>s.contacts[BloodStorm.RainBeats-1] && burst<-.53f)
                Cage(s,t,goal,paint);
            if(burst<-.77f || burst>=-.12f) return;
            float k=Ease(1+burst/.77f);
            // Follow the rising seal. Shorten each blade as it enters the eye
            // so the points never stack over one another in the centre.
            for(int j=0;j<16;j++)
            {
                float angle=22.5f*j-k*78;
                float inward=Ease((burst+.41f-.019f*(j%4))/.18f);
                float lift=Ease((burst+.77f)/.38f);
                float distance=Lerp(.76f*s.radius,1.74f,lift)*(1-.8f*inward);
                Vector2 pos=Axis(angle)*distance;
                pos.y=pos.y*Lerp(.48f,1,lift)+Lerp(1.28f,4.13f,lift);
                Sword(paint,new Blade(goal+pos,angle+180,2.02f*(1-.78f*inward)),j,false,
                    .98f*Ease(k*4)*(1-inward));
            }
        }

        private static void Cage(TrialSkill s,float t,Vector2 goal,Paint paint)
        {
            float opened=t-s.contacts[BloodStorm.RainBeats-1];
            float exit=Ease((t-s.contacts[^1]+.99f)/.46f);
            float turn=47*opened+39*exit;
            for(int j=0;j<16;j++)
            {
                int side=j%2;
                float dt=t-s.contacts[BloodStorm.RainBeats+side];
                float rise=Ease((opened-.024f*(j%4))/.43f);
                float drive=Ease((dt+.27f)/.27f)*(1-Ease((dt-.044f)/.38f));
                float orbit=22.5f*j+turn;
                Vector2 axis=Axis(orbit);
                var edge=goal+new Vector2(axis.x*s.radius,axis.y*s.radius*.49f);
                var at=edge+Vector2.up*(rise*(1.22f+side*.52f+.18f*Sin(6*t+j))-.39f);
                var tip=goal+new Vector2(axis.x*.54f,.69f+axis.y*.34f);
                float heading=Atan2(tip.y-at.y,tip.x-at.x)*Rad2Deg;
                var point=Vector2.Lerp(at,tip,drive)+Vector2.up*(2.34f*exit);
                float tilt=LerpAngle(90+11*axis.x,heading,drive);
                float visible=rise*(1-exit);
                if(drive>.08f)
                    paint("CrimsonTrail",1,0,(point+at)*.5f,(point-at).magnitude,heading,.83f*drive*visible,false);
                Sword(paint,Blade.AtTip(point,tilt,1.98f+side*.41f),j,axis.y<0 && drive<.86f,visible);
            }
            for(int j=0;j<2;j++)
            {
                float f=(t-s.contacts[BloodStorm.RainBeats+j])/.49f;
                if(f<0 || f>=1) continue;
                paint("CrimsonRupture",4,f,goal+Vector2.up*.77f,6.1f+f,0,.97f*(1-f*f),false);
            }
        }

        private static Blade Path(TrialSkill s,float t,int i,Blade home,Vector2 gate,Vector2 goal)
        {
            if(s.id==Ward)
            {
                float active=Min(t/.28f,(s.span-t)/.31f);
                return Travel(home,Ring(s,goal,t,i*4),active);
            }
            if(s.id==Prison) return Rain(s,t,i,home,gate,goal);
            if(s.id==Fang || s.id==Wheel) return Volley(s,t,i,home,gate,goal+Vector2.up*.7f);
            return Triangle(s,t,i,home,goal);
        }

        private static void Formation(TrialSkill s,float t,Vector2 hero,Vector2 gate,Vector2 goal,float side,Paint paint,bool storm)
        {
            if(s.id==Ward || s.id==Wheel || s.id==Prison)
            {
                float release=s.id==Prison ? s.contacts[s.contacts.Length-1]-.54f : s.span;
                float opacity=.92f*Ease(t/.4f)*Ease((release-t)/.38f);
                for(int slot=0;slot<12;slot++)
                {
                    if(slot%4==0) continue;
                    var echo=Ring(s,s.id==Ward?goal:gate,t,slot);
                    Sword(paint,echo,slot,s.id==Ward && echo.Center.y<hero.y,opacity);
                }
            }
            if(s.id==Prison) RainEchoes(s,t,goal,paint);
            for(int i=0;i<3;i++)
            {
                // The caster turns on every dash. Keep each sword in its own slot.
                int lane=(i-1)*(s.id==Ward?1:(int)side);
                Blade home=Hover(hero,lane);
                // The centre blade becomes the full-scale dragon sword in BloodRupture.
                // Disappear into the seal before it drops, then materialise at the caster.
                if(storm && i==1 && t>s.contacts[^1]-.54f)
                {
                    float end=t-s.contacts[^1];
                    if(end<-.28f)
                    {
                        float u=(end+.54f)/.26f;
                        var to=new Blade(goal+Vector2.up*4.3f,-90,3);
                        Sword(paint,Travel(Ring(s,gate,t,4),to,u,.47f),lane,false,1-Ease(u));
                    }
                    else if(end>.43f) Sword(paint,home,lane,false,Ease((end-.43f)/.31f));
                    continue;
                }
                Blade current=Path(s,t,i,home,gate,goal);
                Blade previous=Path(s,Max(0,t-.066f),i,home,gate,goal);
                Vector2 trail=current.Tip-previous.Tip;
                float len=trail.magnitude;
                if(len>.09f)
                    paint("CrimsonTrail",1,0,(current.Tip+previous.Tip)*.5f,len,
                        Atan2(trail.y,trail.x)*Rad2Deg,.85f*current.Light,false);
                // Keep steel behind the caster until it clears their silhouette.
                bool front=current.Light>.5f && (current.Center-hero-Vector2.up*.75f).sqrMagnitude>1.1f;
                Sword(paint,current,lane,front);
            }
        }

        internal static void Contact(TrialSkill s,int beat,float elapsed,Vector2 foot,Paint paint)
        {
            if(beat<0 || elapsed<0 || elapsed>=.27f) return;
            bool last=beat==s.contacts.Length-1;
            float size=last ? s.id==Prison?3.34f:s.id==Triad?3.8f:2.65f : 1.72f;
            paint("CrimsonContact",4,elapsed/.27f,foot+Vector2.up*.74f,size,beat*33,1,true);
        }

        internal static void Draw(TrialSkill s,float t,Vector2 hero,Vector2 goal,float side,Paint paint,bool storm=false)
        {
            var clip=World.SectArts.Clips[s.id];
            float lead=s.id==Prison ? s.contacts[0]-.88f : 0;
            float phase=InverseLerp(lead,s.id==Prison?lead+clip.duration:s.span,t);
            float k=Clamp01(Min(t*7,(s.span-t)*3.3f));
            var chest=hero+Vector2.up*.76f;
            var gate=chest+new Vector2(-.43f*side,.27f);

            // A short, local lighting change beneath the actors. HUD brightness stays constant.
            float shadow=s.id switch {Fang=>.27f,Wheel=>.45f,Prison=>.72f,_=>.57f};
            float impact=t-s.contacts[^1];
            if(s.id is Triad or Prison)
                shadow+=.19f*Ease(1+impact/.52f)*(1-Ease(1+impact/.07f));
            paint("CrimsonDusk",1,0,s.id==Ward?goal:hero,40,0,shadow*k,false);
            if(s.id==Fang)
            {
                paint(s.fx,clip.grid,phase,goal+Vector2.up*.7f,3.12f,0,k,true);
            }
            else if(s.id==Wheel)
            {
                paint(s.fx,clip.grid,phase,gate,3.83f,0,k,false);
            }
            else
            {
                // 110 px from centre to the last circle, floor origin 34 px below centre.
                float width=256*s.radius/110;
                Vector2 center=goal+Vector2.up*((clip.y-128)*width/256f);
                float seal=storm ? .39f*(1-Ease((impact+.72f)/.55f)) : 1;
                if(s.id==Prison) seal*=1-Ease((t-s.contacts[BloodStorm.RainBeats-1])/.55f);
                paint(s.fx,clip.grid,phase,center,width,0,k*seal,false);
                if(s.id==Prison)
                {
                    float gather=Ease((impact+.64f)/.44f);
                    float scatter=Ease(impact/.38f);
                    float halo=4.2f*SmoothStep(.18f,1,t/.62f);
                    paint("CrimsonHalo",1,0,gate,halo,-41*t,k*(storm?.64f:.93f)*(1-gather),false);
                    if(!storm && gather>0 && scatter<1)
                    {
                        // Transfer the seal to the falling sword, then discharge it at the tip.
                        float drop=Clamp01(1+impact/.21f);
                        var hub=goal+Vector2.up*(3.97f-3.5f*drop*drop);
                        paint("CrimsonHalo",1,0,hub,5.9f-2.8f*gather+6*scatter,216*impact,
                            gather*(1-scatter),false);
                        if(impact>=0)
                            paint("sunburst",7,scatter,goal+Vector2.up*.32f,2.45f+scatter*6.55f,
                                0,.94f*(1-scatter),false);
                    }
                }
                float after=impact/(s.span-s.contacts[^1]);
                if(!storm && after>=0 && after<1)
                {
                    bool nova=s.id==Prison;
                    float size=s.radius*(nova?3.21f:s.id==Ward?2.13f:2.92f);
                    paint(nova?"CrimsonNova":"CrimsonRupture",4,after,goal+Vector2.up*(size*.125f),
                        size,0,1-Ease((after-.58f)/.42f),false);
                }
            }

            Formation(s,t,hero,gate,goal,side,paint,storm);
        }
    }
}
