using System;
using PhamNhanVanDao.SkillTrial;
using UnityEngine;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.World
{
    // Draw commands are in plan metres, with separate vertical height for
    // falling projectiles. The atlas has 48 looping cels per spirit followed
    // by neutral brushes. Both the grimoire and combat use this timeline.
    internal static class FlameVfx
    {
        internal const string Atlas="SkillTrial/PixelFX/DiHoa";
        internal const int Frames=48;
        internal const float FlightTime=FlameFlight.Duration,Release=FlameFlight.Release;
        internal static float Travel(float time)=>FlameFlight.Travel(time);
        internal static float Palm(float length,float charge)=>
            FlameFlight.Palm(length)*SmoothStep(.17f,1,charge/.77f);
        internal static float CastFrame(TrialSkill s,float age)
        {
            float release=s.contacts[0]-FlightTime;
            if(age<release)return 8*SmoothStep(0,1,age/release);
            if(age>=s.contacts[^1])return Lerp(8,15,InverseLerp(s.contacts[^1],s.span,age));
            // Recoil the arms between bursts, returning to full extension at contact.
            float previous=release;
            foreach(var next in s.contacts)
            {
                if(age<next)return 8+Min(3,6*(next-previous))*Sin(PI*InverseLerp(previous,next,age));
                previous=next;
            }
            return 8;
        }
        internal static Rect CastUV(int tile)=>new((tile%8)/8f,(7-tile/8)/8f,1/8f,1/8f);
        internal static Rect SurgeUV(int tile)=>new((tile%8)/8f,(15-tile/8)/16f,1/8f,1/16f);
        internal static Texture2D Loop(int fire) => Resources.Load<Texture2D>(Atlas+"Loop"+fire);
        internal static Rect LoopUV(int frame) => new((frame%15)/15f,(7-frame/15)/8f,1/15f,1/8f);
        internal static Rect UV(int tile) => new((tile%32)/32f,(31-tile/32)/32f,1/32f,1/32f);

        internal readonly struct Stamp
        {
            internal readonly int Tile, Order, Fire;
            internal readonly Vector2 Position;
            internal readonly float Width, Height, Angle, Lift;
            internal readonly Color Tint;
            internal readonly bool Floor, Cast, Surge, Seal, Lotus, Spirit, Attached;
            internal Stamp(int tile,Vector2 p,float w,float h,float deg,Color tint,int order,bool floor,float lift,bool cast,
                bool surge=false,int fire=-1,bool seal=false,bool lotus=false,bool spirit=false,bool attached=false)
            {
                Fire=fire; Seal=seal; Lotus=lotus; Spirit=spirit; Attached=attached;
                Tile=tile; Position=p; Width=w; Height=h; Angle=deg; Tint=tint;
                Order=order; Floor=floor; Lift=lift; Cast=cast; Surge=surge;
            }
        }
        // A collapsing ring can take several waves to reach the lock. Detonate
        // when it actually closes, leaving the centre safe until that beat.
        internal static Vector2 Impact(TrialSkill s,float distance,out int beat)
        {
            var at=new Vector2(distance,0);
            for(beat=0;beat<s.waves.Length;beat++)
                if(s.waves[beat].Hits(distance,distance,0,0))return at;
            // With no central hit, land the projectile on the first real area.
            beat=0;
            var wave=s.waves[beat];
            Vector2 closest=default;
            float best=float.MaxValue;
            foreach(var a in wave.areas)
            {
                var p=new Vector2(a.From(distance),a.y);
                if(a.type==0)
                {
                    var v=new Vector2(a.To(distance),a.v)-p;
                    p+=v*Clamp01(Vector2.Dot(at-p,v)/Max(.0001f,v.sqrMagnitude));
                }
                else if(a.type==2)
                    p+=((at-p).sqrMagnitude>.001f?(at-p).normalized:Vector2.right)*((a.hole+a.r)*.5f);
                else if(a.type==3)
                    p+=new Vector2(Cos(a.angle),Sin(a.angle))*(.72f*a.r);
                float d=(at-p).sqrMagnitude;
                if(d<best){closest=p;best=d;}
            }
            return closest;
        }
        private static readonly Color[] tones=new Color[15];
        internal static Color Tone(int fire,float alpha=1,float heat=0)
        {
            if(fire==NineLotus.Code-1)return Color.Lerp(SectArts.Lotus.FlameTint,Color.white,heat)*new Color(1,1,1,Clamp01(alpha));
            if(tones[fire].a==0)
                foreach(var art in SectArts.Flames)tones[art.fire]=art.FlameTint;
            var color=Color.Lerp(tones[fire],Color.white,heat);
            color.a=Clamp01(alpha);
            return color;
        }
        internal static float Height(float u)=>1.07f-.53f*u+.35f*Sin(PI*u);

        // Use a separate atlas index for every projectile. A surviving shot
        // is redrawn along its original timeline, never restarted at the clash.
        internal static void Flight(int fire,Vector2 start,Vector2 end,float age,float strike,
            Action<Stamp> emit,float consumedAt=float.PositiveInfinity,float cap=float.PositiveInfinity)
        {
            if(age<0 || age>=strike+.8f)return;
            int grade=FlameGrade.Tier(fire+1);
            Vector2 delta=end-start;
            float length=delta.magnitude;
            Vector2 dir=length>.001f?delta/length:Vector2.right;
            void Sheet(int tile,Vector2 pos,float r,float height,float rotation,float alpha,bool seal=false)
            {
                if(alpha<=.002f || r<.001f)return;
                emit(new Stamp(tile,pos,r,r,rotation,new Color(1,1,1,Clamp01(alpha)),
                    seal?-2:14,false,height,false,!seal,fire,seal));
            }

            if(grade>1 && age<.96f)
            {
                bool sacred=grade==3;
                float t=age/.96f;
                float scale=sacred?4.34f:3.06f;
                float opacity=sacred?.99f:.71f;
                Sheet(Min(63,(int)(t*64)),start,scale,1.04f,0,opacity,true);
                // The shock front leaves the feet, behind the flying seed.
                float shock=InverseLerp(Release,.93f,age);
                if(sacred && shock>0 && shock<1)
                {
                    // Break the halo into hot petals. They leave from the
                    // summoner, never tracing a second projectile to the lock.
                    for(int i=0;i<12;i++)
                    {
                        float angle=i*PI/6+shock*.39f;
                        float r=(.68f+(i%3)*.12f)*(1+1.76f*Sqrt(shock));
                        float w=(.73f+.19f*(i%2))*(1-shock*shock);
                        var spark=start+Vector2.right*(r*Cos(angle));
                        float y=1.04f+r*.78f*Sin(angle);
                        if(y<.06f)continue;
                        emit(new Stamp(40+(int)Repeat(26*shock+3*i,32),spark,w,w*.49f,
                            angle*Rad2Deg,new Color(1,1,1,1-shock),-1,false,y,false,true,fire));
                    }
                    float d=1.7f+4.67f*Sqrt(shock);
                    emit(new Stamp(864+(int)(shock*15),start,d,d*.7f,0,
                        Tone(fire,.93f*(1-shock)),2,true,0,false));
                }
            }
            if(age<Release)
            {
                float t=age/Release;
                float r=2.24f+.12f*(grade-2);
                Sheet(Min(39,(int)(t*40)),start+dir*Palm(length,t),r,.25f*r,0,SmoothStep(0,1,t/.14f));
                return;
            }
            if(age<FlameFlight.Arrival)
            {
                float time=(age-Release)/FlightTime;
                float u=Travel(time);
                var palm=start+dir*FlameFlight.Palm(length);
                var head=Vector2.Lerp(palm,end,u);
                var tangent=end-palm;
                float angle=Atan2(tangent.y-.53f+.35f*PI*Cos(PI*u),tangent.x);
                float boost=age>=consumedAt?1+.36f*SmoothStep(0,1,(age-consumedAt)/.062f):1;
                float r=Min(1.56f+.32f*grade,Max(1.18f,length*.59f))*boost*(1+.1f*u);
                head.x-=Cos(angle)*r*.234375f;
                Sheet(40+(int)(time*32),head,r,Height(u)-Sin(angle)*r*.234375f,angle*Rad2Deg,1);
                return;
            }
            // A delayed ring can still be closing. Keep only a small glowing
            // seed there until the actual damaging beat, then open the blast.
            float dt=age-strike;
            if(dt<0)
            {
                Sheet(36+(int)Repeat(age*18,4),end,1.2f+.1f*Sin(age*14),.28f,0,.84f);
                return;
            }
            float size=Min(cap,2.62f+grade*.91f)*(age>=consumedAt?1.14f:1);
            Sheet(72+Min(55,(int)(dt*70)),end,size,.52f,0,1-SmoothStep(0,1,(dt-.58f)/.22f));
            for(int i=1;i<grade;i++)
            {
                float spread=(dt-i*.069f)/.48f;
                if(spread<0 || spread>1)continue;
                float rad=size*(.18f+.85f*Sqrt(spread));
                emit(new Stamp(864+Min(15,(int)(spread*16)),end,rad,rad,-i*47,
                    Tone(fire,.65f*(1-spread),.18f),10,true,0,false));
            }
        }

        // Both heads disappear immediately. Opposite-colour eruptions and
        // fragments share the same centre, with no surviving forward streak.
        private static void CancelBoth(Vector2 point,float age,int a,int b,Action<Stamp> emit)
        {
            if(age<0 || age>=.6f)return;
            float u=age/.6f,fade=1-SmoothStep(0,1,(u-.16f)/.84f);
            for(int side=0;side<2;side++)
            {
                int fire=side==0?a:b,sign=side==0?-1:1;
                float size=2.25f+2.05f*Sqrt(u);
                int atlas=Min(fire,14);
                emit(new Stamp(72+Min(55,(int)(u*56)),point+Vector2.right*(sign*.24f*Sin(PI*u)),
                    size,size,sign*58,new Color(1,1,1,.96f*fade),13,false,1.11f,false,true,atlas));
                float radius=(side==0?5.8f:4.56f)*Sqrt(u+.02f);
                emit(new Stamp(864+Min(15,(int)(16*u)),point,radius,radius,0,Tone(fire,fade,.24f),14,false,1.13f,false));
            }
            for(int k=0;k<22;k++)
            {
                float turn=2*PI*k/22,reach=(1-Pow(1-u,3))*(.8f+1.41f*Repeat(k*.619f,1));
                float lift=1.11f+reach*Sin(turn)-u*u*.61f;
                if(lift<0)continue;
                var p=point+Vector2.right*(reach*Cos(turn));
                emit(new Stamp(720,p,.65f*fade,.18f*fade,turn*Rad2Deg,Tone(k%2==0?a:b,fade,.28f),18,false,lift,false));
            }
            emit(new Stamp(720,point,3.85f,2.01f,0,new Color(1,1,1,Exp(-13*age)),19,false,1.13f,false));
        }

        internal static void Consume(Vector2 point,Vector2 dir,float age,int winner,int loser,Action<Stamp> emit)
        {
            if(FlameGrade.Clash(winner+1,loser+1)==0)
            {
                CancelBoth(point,age,winner,loser,emit);
                return;
            }
            winner=Min(winner,14);
            if(age<0 || age>.34f)return;
            float t=age/.34f,fade=(1-t)*(1-t);
            float d=.62f+2.63f*Sqrt(t);
            emit(new Stamp(864+Min(15,(int)(t*16)),point,d,d,0,Tone(winner,fade,.15f),16,false,1.1f,false));
            // Split the losing flame above and below the line of flight. Its
            // colour burns away from the outside in, leaving two hot wakes.
            float split=1-Pow(1-t,4);
            float height=Height(.36f);
            for(int k=0;k<12;k++)
            {
                float sign=k%2==0?1:-1;
                float seed=Repeat(k*.618034f,1);
                float wave=Sin(PI*Min(1,t*(1+.31f*seed)));
                float outward=(.18f+split*(.45f+.67f*seed))*(1-.48f*t);
                float along=.04f+wave*(.12f+.78f*seed)-split*(.25f+.43f*Sin(k*4));
                var pos=point+dir*along+Vector2.right*(.13f*Cos(k*3.7f)*split);
                float lift=height+sign*outward;
                float r=(.39f+.57f*seed)*(1-t);
                if(lift<.03f||r<.02f)continue;
                float angle=Atan2(sign*(1-1.62f*t),dir.x*(.32f+wave))*Rad2Deg;
                emit(new Stamp(40+(int)Repeat(t*28+3*k,32),pos,r,r*.7f,angle,
                    new Color(1,1,1,1-t*t),18,false,lift,false,true,loser));
                float spark=.13f+.16f*seed;
                emit(new Stamp(720,pos,spark,spark,0,Tone(loser,fade,.48f),19,false,lift,false));
            }
            // A short, bright shock behind the surviving seed. The moving
            // head remains visible on top and does not pause at the contact.
            float pop=1.28f+1.02f*Sqrt(t);
            emit(new Stamp(72+(int)(t*37),point,pop,pop,0,new Color(1,1,1,.87f*fade),13,false,height,false,true,winner));
        }
        internal static void Draw(TrialSkill s,float age,float clock,Vector2 start,Vector2 aim,float length,
            Action<Stamp> emit, bool preview=false,int rival=-1,float consumedAt=float.PositiveInfinity,int petals=0,int castSerial=1)
        {
            var tint=s.FlameTint;
            var hot=Color.Lerp(tint,Color.white,.33f);
            float heading=Atan2(aim.y,aim.x)*Rad2Deg;
            var side=new Vector2(-aim.y,aim.x);
            Vector2 Local(float x,float y)=>start+aim*x+side*y;
            void Put(int tile,Vector2 p,float w,float h,float angle,Color col,float alpha,int order=6,bool floor=true,float lift=0,bool cast=false,bool surge=false)
            {
                col.a=Clamp01(alpha);
                if(col.a>.003f && w>.001f && h>.001f)
                    emit(new Stamp(tile,p,w,h,angle,col,order,floor,lift,cast,surge));
            }

            // Horizontal flow has a looping head. The vertical burst is a
            // one-shot with its base 3/4 of the way down the cel.
            void Stream(Vector2 p,Vector2 q,float width,float strength,int cel)
            {
                var v=q-p;
                Put(cel,(p+q)*.5f,v.magnitude*(128f/116),width,Atan2(v.y,v.x)*Rad2Deg,
                    Color.white,strength,9,true,0,true);
            }
            void Burst(Vector2 at,float size,float dt,float alpha)
            {
                if(dt<-.07f || dt>=.54f)return;
                int cel=32+Min(31,FloorToInt((dt+.07f)*32/.61f));
                float power=SmoothStep(0,1,(dt+.07f)/.07f)*(1-SmoothStep(0,1,(dt-.16f)/.38f));
                Put(cel,at,size,size,0,Color.white,power*alpha,12,false,size*.25f,true);
            }

            var lockPoint=Impact(s,length,out int strike);
            float contact=s.contacts[strike];
            var focus=Local(lockPoint.x,lockPoint.y);
            if(s.IsLotus && age<0)
            {
                FireLotusVfx.Draw(petals,start,start,NineLotus.Seal+1.484f+.092f*Sin(clock*2),emit,still:true);
                return;
            }
            if(age<0)
            {
                Put(720,start,4,4,0,tint,.46f,1);
                Put(s.fire*Frames+FloorToInt(Repeat(clock*24,Frames)),start,3.18f,3.18f,0,Color.white,1,-1,false,.7f);
                return;
            }
            if(rival>=0)
            {
                int clash=FlameGrade.Clash(s.FireCode,rival+1);
                float meet=FlameFlight.Meeting(length,s.FireCode,rival+1,out float along);
                bool collided=age>=meet;
                var opponent=Local(length,0);
                float delay=FlameFlight.Delay(s.FireCode);
                if(age>=delay && (!collided || clash<0))
                    Flight(rival,opponent,start,age-delay,FlameFlight.Arrival,emit,clash<0?meet-delay:float.PositiveInfinity);
                if(collided)
                {
                    Consume(Local(along,0),clash>0?aim:-aim,age-meet,clash>0?s.fire:rival,clash>0?rival:s.fire,emit);
                    if(clash<=0)return;
                    consumedAt=meet;
                }
                if(!collided && !s.IsLotus)
                {
                    Flight(s.fire,start,focus,age,contact,emit);
                    return;
                }
            }
            if(s.IsLotus)
            {
                FireLotusVfx.Draw(petals,start,focus,age,emit);
                if(preview || age<NineLotus.Span)
                    FireLotusVfx.Ground(petals,focus,SkillTempo.ToSeconds(age-NineLotus.Span),emit,preview,castSerial);
                return;
            }
            for(int beat=0;beat<s.contacts.Length;beat++)
            {
                float dt=age-s.contacts[beat];
                if(dt<-.48f || dt>=.54f)continue;
                int frame=FloorToInt(Repeat((dt+.48f)*31,16));
                int phase=FloorToInt(Repeat((dt+.48f)*56+beat*5,32));
                float rise=SmoothStep(0,1,(dt+.48f)/.13f);
                float life=1-SmoothStep(0,1,dt/.54f);
                // Leave the comet silhouette readable until just before impact.
                float leadIn=beat==0?.126f:.29f;
                float travel=SmoothStep(0,1,(dt+leadIn)/leadIn);
                float build=SmoothStep(0,1,(dt+leadIn)/(.52f*leadIn));
                float glow=Exp(-dt*dt*104);
                float swell=.86f+.18f*SmoothStep(0,1,dt/.15f);
                var areas=s.waves[beat].areas;
                for(int index=0;index<areas.Length;index++)
                {
                    var a=areas[index];
                    int flow=(phase+index*11)%32;
                    var p=Local(a.From(length),a.y);
                    var q=Local(a.To(length),a.v);
                    var line=q-p;
                    bool strip=a.type==0,fan=a.type==3;
                    var mid=strip?(p+q)*.5f:p;
                    float angle=strip?Atan2(line.y,line.x)*Rad2Deg:fan?heading+a.angle*Rad2Deg:0;
                    float diameter=a.r*128/54;
                    float w=strip?line.magnitude*128/116:diameter;
                    float h=strip?a.r*128/22:diameter;
                    int brush=736+a.brush*16+frame;
                    if(dt<0)
                    {
                        float warn=rise*(.45f+.15f*Cos(dt*13))*(preview?.43f:1);
                        Put(722+a.type,mid,w,h,angle,tint,warn,3);
                        if(a.type==2)Put(724,p,a.hole*128/54,a.hole*128/54,0,tint,warn,3);
                        if(dt< -leadIn)continue;
                    }

                    if(strip)
                    {
                        var tip=Vector2.Lerp(p,q,travel);
                        float tail=SmoothStep(0,1,dt/.51f)*.86f;
                        Stream(Vector2.Lerp(p,q,tail),tip,h*(.76f+.36f*glow),build*life,flow);
                        if(a.brush>=14)
                        {
                            float missile=Max(1.22f,a.r*3.32f);
                            Put(brush,tip,missile*1.48f,missile,angle,hot,build*(1-SmoothStep(0,1,dt/.14f)),11);
                        }
                        if(dt>=0)
                        {
                            int track=a.brush>=14?736+frame:brush;
                            Put(track,mid,w,h*swell,angle,tint,life*.51f,7);
                            Put(720,mid,w,h*.68f,angle,tint,glow*.62f,6);
                        }
                        Burst(q,Clamp(a.r*4.4f,1.45f,3.35f),dt,.86f);
                        // Fissures and walls of candles erupt along their full length.
                        if(a.brush==2 || s.fire==14)
                            for(int j=0;j<3;j++)Burst(Vector2.Lerp(p,q,.09f+.31f*j),Min(2.7f,h),dt-.022f*j,.84f);
                    }
                    else if(fan)
                    {
                        // Let the front open from the centre, then peel off at the edges.
                        for(int j=-2;j<=2;j++)
                        {
                            float swing=Sin(dt*12+j+beat);
                            float b=(angle+j*(10+travel*7)+swing*3)*Deg2Rad;
                            var ray=new Vector2(Cos(b),Sin(b))*a.r;
                            float lead=SmoothStep(.03f,.97f-.06f*Abs(j),travel);
                            float tail=.03f+.77f*SmoothStep(0,1,dt/.49f);
                            Stream(p+ray*tail,p+ray*Max(tail,lead),w*(.36f+.04f*swing),
                                build*life*.75f,(flow+6*j+32)%32);
                            if(j%2==0)Burst(p+ray*(.9f-.05f*Abs(j)),Min(3.3f,a.r*.56f),dt,.73f);
                        }
                        if(dt>=0)Put(brush,p,w*swell,w*swell,angle,tint,life*.6f,7);
                    }
                    else if(a.type==2)
                    {
                        // Keep the safe centre empty even on the largest waves.
                        float inner=a.hole*128/54;
                        float rad=Lerp(a.hole,a.r,.5f);
                        float chord=Min(2.7f,(a.r-a.hole)*1.9f);
                        for(int j=0;j<5;j++)
                        {
                            float b=(j*2*PI/5)+beat*.74f;
                            Burst(p+rad*new Vector2(Cos(b),Sin(b)),chord,dt,.78f);
                        }
                        if(dt>=0)
                        {
                            float scale=Lerp(inner,diameter,Clamp01(.27f+dt*2.6f));
                            Put(brush,p,scale,scale,clock*72,tint,life,7);
                            Put(864+frame,p,diameter,diameter,0,hot,life*.53f,8);
                        }
                    }
                    else
                    {
                        // Connect successive orbs without moving the actual impact zones.
                        if(dt<0 && beat>0 && (a.brush is 7 or 11 or 12))
                        {
                            var prev=s.waves[beat-1].areas;
                            float span=Min(.29f,s.contacts[beat]-s.contacts[beat-1]);
                            if(dt>-span && prev.Length==areas.Length && prev[index].type==1)
                            {
                                var old=prev[index];
                                var from=Local(old.From(length),old.y);
                                float u=1+dt/span;
                                float blend=Sin(PI*u);
                                var bend=p-from;
                                var tip=Vector2.Lerp(from,p,u)+new Vector2(-bend.y,bend.x)*(.14f*blend);
                                Stream(Vector2.Lerp(from,p,u*u*.78f),tip,Min(2.2f,w),blend,flow);
                                Put(720,tip,1,1,0,hot,.88f*blend,10);
                            }
                        }
                        if(a.brush==15)
                        {
                            // Tail follows the falling body and collapses at contact.
                            float lift=(1-travel)*4,span=1.9f+1.32f*travel;
                            float power=build*(1-SmoothStep(0,1,dt/.13f));
                            Put(flow,p,span,Min(diameter,3.4f),-90,Color.white,power,10,false,lift+span*.5f,true);
                            Put(brush,p,diameter*.85f,diameter*.85f,-90,hot,power,11,false,lift+.36f);
                        }
                        Burst(p,Clamp(diameter*1.18f,1.66f,5.3f),dt,1);
                        if(dt<0)continue;
                        int floorTile=a.brush is 4 or 5 or 6 or 1 or 15?880+frame:brush;
                        Put(720,p,w,h,0,tint,(.39f+.41f*glow)*life,4);
                        Put(floorTile,p,w*swell,h*swell,dt*120,tint,life*.84f,7);
                        Put(864+frame,p,w,h,0,hot,life*.62f,8);
                        if(a.brush==1)
                            Put(brush,p,4.9f,w*.84f,90,hot,life*.92f,13,false,2.1f);
                        else if(a.brush is 4 or 5 or 6)
                        {
                            float up=Min(3.3f,h*1.19f)*swell;
                            Put(brush,p,w*.77f,up,0,hot,life*.54f,11,false,up*.29f);
                        }
                    }
                }
            }

            var zone=s.waves[strike].areas[0];
            float cap=zone.type==2?2.15f*(zone.r-zone.hole):float.PositiveInfinity;
            Flight(s.fire,start,focus,age,contact,emit,consumedAt,cap);
            float since=age-contact;
            if(since>=0 && since<.28f)
                Put(720,focus,3.4f,3.4f,0,hot,Exp(-since*since*156)*.78f,10,false,.48f);
        }
    }

    internal sealed partial class SectSkillView
    {
        private readonly Sprite[] lotusTiles=new Sprite[FireLotusVfx.FirstWard+FireLotusVfx.WardFrames];
        private Texture2D lotusTexture, lotusBlast, lotusWard;
        private readonly SectClip[] spiritLoops=new SectClip[15];

        private Sprite LotusTile(int tile)
        {
            if(lotusTiles[tile])return lotusTiles[tile];
            var atlas=tile>=FireLotusVfx.FirstWard ? (lotusWard??=Texture(FireLotusVfx.Sheet+"Ward"))
                : tile>=FireLotusVfx.FirstBlast
                ? (lotusBlast??=Texture(FireLotusVfx.Sheet+"Blast"))
                : (lotusTexture??=Texture(FireLotusVfx.Sheet));
            var uv=FireLotusVfx.UV(tile);
            float w=atlas.width,h=atlas.height;
            var rect=new Rect(w*uv.x,h*uv.y,w*uv.width,h*uv.height);
            return lotusTiles[tile]=Make(atlas,rect,new Vector2(.5f,.5f),rect.width);
        }
        private static readonly SectClip FlameSheet=new(){name="DiHoa",grid=32,w=2,h=2,x=1,y=1};
        private readonly SectClip fireTrail=new(){grid=8,w=2,h=2,x=1,y=1};
        private readonly SectClip fireSurge=new(){grid=8,w=2,h=2,x=1,y=1};
        private readonly SectClip[] fireSeals=new SectClip[15];
        private int trailFire=-1,surgeFire=-1;
        private Material flameMaterial;
        private Sprite loopSprite;
        private int loopFire=-1;
        private Action<FlameVfx.Stamp> flameSink;
        // SpriteRenderer can batch the first draw after import with the 32x32
        // brush atlas. The 8-column sheets must always sample their own texture.
        private MaterialPropertyBlock fireSheet;
        private void BindSheet(SpriteRenderer part)
        {
            fireSheet??=new MaterialPropertyBlock();
            fireSheet.SetTexture("_MainTex",part.sprite.texture);
            part.SetPropertyBlock(fireSheet);
        }
        // A single anchor keeps both edges of the lotus attached even over
        // steps, slopes or while the caster is coming down from sword flight.
        private Vector3 lotusOrigin;
        private Vector2 lotusFeet;
        private float lotusAltitude;
        private void DrawFlame(Vector3? hero=null)
        {
            flameSink??=FlameStamp;
            if(c.Skill.IsLotus)
            {
                lotusFeet=c.Start;
                var ground=TongMonView.GroundPoint(lotusFeet);
                lotusOrigin=hero.HasValue?hero.Value-Vector3.up*LotusRider.Rise(c.Age):ground;
                lotusAltitude=(lotusOrigin.y-ground.y)*(1-InverseLerp(NineLotus.Release,NineLotus.Arrival,c.Age));
            }
            var duel=c.FireDuel;
            float win=duel.clashId!=0 && duel.clashWinner==c.Skill.FireCode && duel.fireCast==c.CastSerial
                ? c.Age-c.ClashAge : float.PositiveInfinity;
            FlameVfx.Draw(c.Skill,c.Age,SkillTempo.ToSeconds(c.Age),c.Start,c.Aim,Vector2.Distance(c.Goal,c.Start),
                flameSink,false,c.PracticeRival,win,c.Petals,c.CastSerial);
            if(c.Skill.IsLotus){lotusAltitude=0;return;}
            foreach(var post in c.Posts)
            {
                if(!post.Placed || post.Source!=c.Skill.id || post.Age>.35f)continue;
                float t=post.Age/.35f;
                var at=SectCombatView.PresentedFeet(post)+Vector3.up*.51f;
                Color tint=c.Skill.FlameTint;
                tint.a=1-t;
                float size=1.16f+1.25f*t;
                Show(Cell(FlameSheet,(880.5f+FloorToInt(t*15))/1024),at,size,size,tint,16);
                if(trailFire==c.Skill.fire)
                    BindSheet(Show(Cell(fireTrail,(32.5f+FloorToInt(t*31))/64),at+Vector3.up*.27f,1.23f,1.23f,
                        new Color(1,1,1,(1-t)*.84f),17));
            }
        }
        private void DrawLotusResponse(Vector3 hero)
        {
            if(Time.time>=c.RecoilUntil && Time.time>=c.CounterUntil)return;
            var pos=hero-Vector3.up*.06f;
            // Use the actual hero transform so the response follows a new move.
            bool recoil=Time.time<c.RecoilUntil;
            float duration=recoil?.62f:.48f;
            FireLotusVfx.Response(Vector2.zero,duration+Time.time-(recoil?c.RecoilUntil:c.CounterUntil),recoil,s=>
            {
                var point=pos+Vector3.right*s.Position.x+Vector3.up*s.Lift;
                BindSheet(Show(LotusTile(s.Tile),point,s.Width,s.Height,s.Tint,s.Order,s.Angle));
            });
        }

        private void DrawFireMarks()
        {
            foreach(var post in c.Posts)
            {
                int code=post.FireCode;
                if(code==0)continue;
                var at=SectCombatView.PresentedFeet(post);
                int frame=FloorToInt(Repeat(Time.time*24,48));
                float size=.81f+.17f*FlameGrade.Tier(code);
                Show(Cell(FlameSheet,((Min(code,15)-1)*48+frame+.5f)/1024),at+Vector3.up*(size*.28f),size,size,
                    new Color(1,1,1,post.FireFade*.71f),8);
            }
            flameSink??=FlameStamp;
            foreach(var zone in c.LotusFields)
                FireLotusVfx.Ground(zone.Petals,zone.Center,zone.Seconds,flameSink,cast:zone.Cast);
            // Peers also see the seat outside duelling arenas. Its pose and
            // height come from the avatar, while attacks use server fire time.
            var players=c.Network?.World?.players;
            if(players!=null)
                foreach(var actor in players)
                {
                    var p=actor.pose;
                    // Khi có hoạt ảnh đầy đủ, DrawRemote đã vẽ cả người ngồi và đài sen.
                    if(p==null || p.skill?.id==NineLotus.Id || p.frame==null || !LotusRider.TryAge(p.frame,out float seatTime))continue;
                    lotusFeet=new Vector2(p.x,p.y);
                    lotusOrigin=TongMonView.ToView(lotusFeet,TongMonView.HeightAt(lotusFeet)+p.lift);
                    FireLotusVfx.Draw(actor.fight.lotusFires,lotusFeet,lotusFeet,seatTime,flameSink,part:FireLotusVfx.Part.Seat);
                }
            for(int i=0;i<c.Rivals.Count;i++)
            {
                var post=c.Rivals[i];
                var f=post.Flight;
                if(f.lotusGround!=null)
                    foreach(var z in f.lotusGround)
                        FireLotusVfx.Ground(z.petals,new Vector2(z.x,z.y),z.seconds+post.SnapshotAge,flameSink,cast:z.cast);
                // Chỉ vẽ đường bay dự phòng nếu chưa có hoạt ảnh của chính lần tung này.
                if(post.ShowingFirePose || f.activeFire==0 || f.fireCast<=0)continue;
                if(f.activeFire==NineLotus.Code)
                {
                    var goal=new Vector2(f.fireToX,f.fireToY);
                    float age=post.FlightAge;
                    FireLotusVfx.Draw(f.lotusFires,new Vector2(f.fireX,f.fireY),goal,age,flameSink,part:FireLotusVfx.Part.Attack);
                    if(age<NineLotus.Span)
                        FireLotusVfx.Ground(f.lotusFires,goal,SkillTempo.ToSeconds(age-NineLotus.Span),flameSink,cast:f.fireCast);
                    continue;
                }
                float win=f.clashId!=0 && f.activeFire==f.clashWinner ? f.fireAge-f.clashAge : float.PositiveInfinity;
                FlameVfx.Flight(f.activeFire-1,new Vector2(f.fireX,f.fireY),new Vector2(f.fireToX,f.fireToY),
                    post.FlightAge,f.fireStrike,flameSink,win);
            }
            // The losing cast is already stopped. Its impact must outlive it.
            var duel=c.FireDuel;
            if(!remote && duel.clashId!=0)
                FlameVfx.Consume(new Vector2(duel.clashX,duel.clashY),new Vector2(duel.clashDirX,duel.clashDirY),
                    c.ClashAge,duel.clashWinner-1,duel.clashLoser-1,flameSink);
        }
        private void FlameStamp(FlameVfx.Stamp s)
        {
            var at=TongMonView.GroundPoint(s.Position)+Vector3.up*s.Lift;
            int tile=s.Tile;
            if(s.Attached)
                at=lotusOrigin+Vector3.right*(s.Position.x-lotusFeet.x)+Vector3.up*s.Lift;
            else if(s.Lotus)at.y+=lotusAltitude;
            if(s.Spirit)
            {
                var loop=spiritLoops[s.Fire]??=new SectClip{name="DiHoaLoop"+s.Fire,grid=15,w=2,h=2,x=1,y=1};
                BindSheet(Show(Cell(loop,(tile+.5f)/120,8),at,s.Width,s.Height,s.Tint,s.Order,s.Angle));
                return;
            }
            if(s.Lotus)
            {
                var lotus=Show(LotusTile(tile),at,s.Width,s.Height,s.Tint,s.Order,s.Angle);
                BindSheet(lotus);
                if(s.Floor)lotus.transform.rotation=Quaternion.Euler(90f-TongMonView.Elevation,0,0);
                return;
            }
            if(s.Seal)
            {
                var seal=fireSeals[s.Fire]??=new SectClip{name=TrialSkill.FlameSeal(s.Fire),grid=8,w=2,h=2,x=1,y=1};
                BindSheet(Show(Cell(seal,(tile+.5f)/64),at,s.Width,s.Height,s.Tint,s.Order,s.Angle));
                return;
            }
            if(s.Surge)
            {
                if(surgeFire!=s.Fire)
                {
                    surgeFire=s.Fire;
                    fireSurge.name="DiHoaSurge"+surgeFire;
                }
                BindSheet(Show(Cell(fireSurge,(tile+.5f)/128,16),at,s.Width,s.Height,s.Tint,s.Order,s.Angle));
                return;
            }
            if(s.Cast)
            {
                if(trailFire!=c.Skill.fire)
                {
                    trailFire=c.Skill.fire;
                    fireTrail.name="DiHoaCast"+trailFire;
                }
                var vfx=Show(Cell(fireTrail,(tile+.5f)/64),at,s.Width,s.Height,s.Tint,s.Order,s.Angle);
                BindSheet(vfx);
                if(s.Floor)vfx.transform.rotation=Quaternion.Euler(90f-TongMonView.Elevation,0,s.Angle);
                return;
            }
            if(tile<720 && s.Fire<0)
            {
                if(!flameMaterial)
                {
                    var shader=Resources.Load<Shader>("SkillTrial/DiHoaFlow");
                    if(shader && shader.isSupported) flameMaterial=new Material(shader);
                }
                if(flameMaterial)
                {
                    if(!loopSprite || loopFire!=c.Skill.fire)
                    {
                        if(loopSprite)UnityEngine.Object.Destroy(loopSprite);
                        loopFire=c.Skill.fire;
                        var tex=FlameVfx.Loop(loopFire);
                        int w=tex.width/15,h=tex.height/8;
                        loopSprite=Sprite.Create(tex,new Rect(0,7*h,w,h),new Vector2(.5f,.5f),w,0,SpriteMeshType.FullRect);
                    }
                    float age=SkillTempo.ToSeconds(c.Age),cell=Repeat(age*60,120);
                    int next=(FloorToInt(cell)+1)%120;
                    flameMaterial.SetVector("_Flow",new Vector4(Floor(cell),next,cell-Floor(cell),age*PI));
                    flameMaterial.SetFloat("_Pulse",c.Beat>0?Clamp01(1-(c.Age-c.Skill.contacts[c.Beat-1])/.3f):0);
                    var core=Show(loopSprite,at,s.Width,s.Height,s.Tint,s.Order);
                    core.sharedMaterial=flameMaterial;
                    return;
                }
            }
            var part=Show(Cell(FlameSheet,(tile+.5f)/1024),at,s.Width,s.Height,s.Tint,s.Order,s.Angle);
            if(s.Floor)part.transform.rotation=Quaternion.Euler(90f-TongMonView.Elevation,0,s.Angle);
        }
    }
}
