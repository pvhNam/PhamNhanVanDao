using System;
using Vec2 = System.Numerics.Vector2;

namespace PhamNhanVanDao.SkillTrial
{
#pragma warning disable CS0649 // Unity JsonUtility and System.Text.Json fill the fields at load.
    // Shared by the client, the duel server and the animated preview. The X axis
    // points towards the lock, Y is transverse. Anchor 0 = caster, 1 = lock.
    [Serializable]
    internal sealed class FlameArea
    {
        public int type, brush;
        public float a, x, y, b, u, v, r, hole, angle;
        public float From(float length) => a * length + x;
        public float To(float length) => b * length + u;

        public bool Contains(float length, float forward, float side, float tolerance)
        {
            float px=forward-From(length), py=side-y;
            if (type==0)
            {
                float dx=To(length)-From(length), dy=v-y;
                float t=Math.Clamp((px*dx+py*dy)/Math.Max(.0001f,dx*dx+dy*dy),0f,1f);
                px-=t*dx;
                py-=t*dy;
            }
            float d=px*px+py*py;
            if (d>(r+tolerance)*(r+tolerance)) return false;
            if (type==2 && hole>tolerance && d<(hole-tolerance)*(hole-tolerance)) return false;
            if (type!=3) return true;
            float cos=MathF.Cos(angle),sin=MathF.Sin(angle);
            return px*cos+py*sin+tolerance*1.414214f>=Math.Abs(py*cos-px*sin);
        }
    }

    // One bit per fire, in the same order as DiHoa.json. Select by grade,
    // then catalogue order, so an extra low-grade flame never weakens a lotus.
    internal static class NineLotus
    {
        // One cast owns its backlash even after the caster changes skills.
        internal sealed class Cast
        {
            internal readonly int Realm;
            internal readonly int Serial;
            private bool backlash;
            internal Cast(int realm,int serial){Realm=realm;Serial=serial;}
            internal bool Counters(int enemyRealm,string source)=>enemyRealm==Realm && source!=Id;
            internal bool TakeBacklash(int enemyRealm)
            {
                if(backlash || enemyRealm<=Realm)return false;
                return backlash=true;
            }
        }

        internal const int Count=9, All=(1<<15)-1, Code=16;
        internal const string Id="DH-KL", Name="Cửu Hỏa Kim Liên";
        internal const float Range=9f, Radius=4.6f;
        // The nine spirits orbit during the seal. Only the condensed bud can collide.
        internal const float Seal=2.4f, Release=Seal+FlameFlight.Release, Arrival=Seal+FlameFlight.Arrival;
        internal const float Bloom=Seal+1.78f, Echo=Seal+2.12f, Span=Seal+3.32f;
        // The field clock is in game seconds, independent of animation playback.
        internal const float BurnSeconds=5f, Interval=.5f, FieldRadius=3.65f;
        internal const int Pulses=(int)(BurnSeconds/Interval);
        internal const float BurnInterval=Interval*FlameGrade.Tempo;
        internal static int PulseCount(float seconds)=>Math.Clamp((int)((seconds+.00001f)/Interval),0,Pulses);
        internal static int BurnDamage(int petals)=>Strength(petals)/4;
        internal static readonly float[] Contacts={Arrival,Bloom,Echo,Echo+BurnInterval,Echo+2*BurnInterval};
        internal static readonly FlameWave[] Waves={Disc(1.65f),Disc(Radius),Disc(FieldRadius),Disc(FieldRadius),Disc(FieldRadius)};
        internal static int Reaction(int beat)=>beat>=3?0:beat;
        static FlameWave Disc(float r)=>new FlameWave{areas=new[]{new FlameArea{type=1,a=1,r=r}}};

        internal static int CountOf(int mask)
        {
            int n=0;
            for(mask&=All;mask!=0;mask&=mask-1)n++;
            return n;
        }
        internal static int Best(int collection)
        {
            int selected=0,n=0;
            for(int grade=2;grade>=0 && n<Count;grade--)
                for(int i=0;i<5 && n<Count;i++)
                {
                    int bit=1<<(grade*5+i);
                    if((collection&bit)==0)continue;
                    selected|=bit;
                    n++;
                }
            return selected;
        }
        // Match the catalogue multipliers ×1 / ×1.6 / ×2.6. The final two
        // shares cover the shockwave and the fire left on the ground.
        internal static int Strength(int petals)
        {
            if(CountOf(petals)!=Count)return 0;
            return 10*CountOf(petals&31)+16*CountOf((petals>>5)&31)+26*CountOf((petals>>10)&31);
        }
        internal static int Damage(int petals,int beat)
        {
            int power=Strength(petals),burn=power/4;
            // Keep the full 8x total even when a quarter is not an integer.
            return beat switch {0=>power,1=>5*power,2=>2*(power-burn),3 or 4=>burn,_=>0};
        }
    }

    // Zero is unlit on the wire. 1..15 are the catalogue indices plus one.
    // 16 is the combined technique, never a sixteenth collectible.
    // The same comparison drives local hits, the duel server and the grimoire.
    internal static class FlameGrade
    {
        public const int PerTier=5, LifetimeMs=5000;
        public const float Tempo=.8f;
        public static int Tier(int code) => code is >=1 and <=NineLotus.Code ? 1+(code-1)/PerTier : 0;
        public static int Clash(int source,int target) =>
            Tier(target)==0 ? 0 : Tier(source).CompareTo(Tier(target));
    }

    // The flying seed ends when the first wave opens. Subsequent area
    // contacts, ground burns and the charging pose are not projectiles.
    internal static class FlameFlight
    {
        public const float Release=.64f, Duration=.48f, Arrival=Release+Duration;
        public static float Delay(int code)=>code==NineLotus.Code ? NineLotus.Seal : 0;
        public static float Palm(float distance)=>Math.Min(.89f,.192f*distance);
        public static float Travel(float u)=>u*u*(2.15f-1.15f*u);
        public static float Radius(int code)=>.135f+.04f*FlameGrade.Tier(code);

        private static Vec2 Head(Vec2 hand,Vec2 target,float age)
        {
            float u=Math.Clamp((age-Release)/Duration,0,1);
            return Vec2.Lerp(hand,target,Travel(u));
        }
        // Ages are relative to the same instant. Sweep both heads in relative
        // space so crossing between packets is detected even on a delayed tick.
        public static bool Intersect(Vec2 a,Vec2 toA,int codeA,float ageA,
            Vec2 b,Vec2 toB,int codeB,float ageB,out float ago,out Vec2 point)
        {
            ago=0;
            point=default;
            ageA-=Delay(codeA);
            ageB-=Delay(codeB);
            float from=Release-Math.Min(ageA,ageB),until=Math.Min(0,Arrival-Math.Max(ageA,ageB));
            if(from>until || codeA==0 || codeB==0)return false;
            float da=Vec2.Distance(a,toA),db=Vec2.Distance(b,toB);
            if(da<.01f || db<.01f)return false;
            Vec2 ha=Vec2.Lerp(a,toA,Palm(da)/da),hb=Vec2.Lerp(b,toB,Palm(db)/db);
            float ra=Radius(codeA),r=ra+Radius(codeB);
            Vec2 pa=Head(ha,toA,ageA+from),pb=Head(hb,toB,ageB+from);
            int steps=Math.Max(1,(int)MathF.Ceiling((until-from)*80));
            for(int i=1;i<=steps;i++)
            {
                float t=from+(until-from)*i/steps;
                Vec2 na=Head(ha,toA,ageA+t),nb=Head(hb,toB,ageB+t);
                Vec2 q=pa-pb,d=na-nb-q;
                float c=q.LengthSquared()-r*r, v=d.LengthSquared(),dot=Vec2.Dot(q,d);
                float disc=dot*dot-v*c;
                if(c<=0 || (v>1e-10f && dot<0 && disc>=0 && -dot-MathF.Sqrt(disc)<=v))
                {
                    float fraction=c<=0?0:Math.Clamp((-dot-MathF.Sqrt(disc))/v,0,1);
                    ago=-(from+(until-from)*(i-1+fraction)/steps);
                    point=Vec2.Lerp(Vec2.Lerp(pa,na,fraction),Vec2.Lerp(pb,nb,fraction),ra/r);
                    return true;
                }
                pa=na;
                pb=nb;
            }
            return false;
        }

        public static float Meeting(float distance,int code,int rival,out float along)
        {
            var end=new Vec2(distance,0);
            // In the practice duel the opponent times its cast to meet our release.
            float arrival=Arrival+Delay(code);
            bool meets=Intersect(default,end,code,arrival,end,default,rival,Arrival+Delay(rival),out float ago,out var p);
            along=p.X;
            return meets?arrival-ago:float.PositiveInfinity;
        }
    }

    [Serializable]
    internal sealed class FlameWave
    {
        public FlameArea[] areas=Array.Empty<FlameArea>();
        public bool Hits(float distance,float forward,float side,float tolerance)
        {
            foreach (var area in areas)
                if (area.Contains(distance,forward,side,tolerance)) return true;
            return false;
        }
    }
#pragma warning restore CS0649
}
