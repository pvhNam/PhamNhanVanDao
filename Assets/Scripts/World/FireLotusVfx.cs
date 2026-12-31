using System;
using UnityEngine;
using PhamNhanVanDao.SkillTrial;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.World
{
    // Stance, supporting petals and HUD share one clock. Rise is screen
    // height in metres; only the map actor needs inverse projection.
    internal static class LotusRider
    {
        private const int Grid=14, Size=128;
        internal const float Pivot=4f/Size, PreviewWidth=Size*1.82f/107;
        internal const float Peak=3.32f;
        internal static float Rise(float t)
        {
            float up=SmoothStep(0,1,(t-.18f)/.9f),down=SmoothStep(0,1,(t-NineLotus.Seal-2.46f)/.68f);
            return up*(1-down)*(Peak+.075f*Sin((t-NineLotus.Release)*5.2f));
        }
        private static float Push(float age)=>SmoothStep(0,1,(age-NineLotus.Seal-.253f)/.236f);
        internal static float Hand(float distance,float age)=>FlameFlight.Palm(distance)*Push(age);
        internal static float SeedHeight(float age)
        {
            if(age<NineLotus.Release)return Rise(age)+.37f+1.91f*Push(age);
            float u=SmoothStep(0,1,InverseLerp(NineLotus.Release,NineLotus.Arrival,age));
            return Peak+2.28f-(Peak+1.24f)*u+.29f*Sin(PI*u)+.23f*SmoothStep(0,1,(age-NineLotus.Seal-1.095f)/.26f);
        }
        private static readonly Sprite[] frames=new Sprite[Grid*Grid];
        private static readonly System.Collections.Generic.Dictionary<string,float> poseTimes=new();
        internal static bool TryAge(string frame,out float age)=>poseTimes.TryGetValue(frame,out age);
        internal static float Lift(float age)=>Rise(age)/TongMonView.Cos;
        private static Texture2D sheet;
        internal static Texture2D Sheet=>sheet?sheet:(sheet=Resources.Load<Texture2D>(FireLotusVfx.Path+"Rider"));
        private static int Index(float age)=>RoundToInt(Clamp01(age/NineLotus.Span)*(frames.Length-1));
        internal static Rect UV(float age)
        {
            int n=Index(age);
            return new Rect((n%Grid)/(float)Grid,(Grid-1-n/Grid)/(float)Grid,1f/Grid,1f/Grid);
        }
        internal static Sprite Frame(float age)=>Cell(Index(age));
        internal static void Register(System.Collections.Generic.Dictionary<string,Sprite> avatars)
        {
            for(int n=0;n<frames.Length;n++)
            {
                var sprite=Cell(n);
                avatars[sprite.name]=sprite;
                poseTimes[sprite.name]=NineLotus.Span*n/(frames.Length-1);
            }
        }
        private static Sprite Cell(int n)
        {
            if(frames[n])return frames[n];
            var rect=new Rect(n%Grid*Size,(Grid-1-n/Grid)*Size,Size,Size);
            var s=Sprite.Create(Sheet,rect,new Vector2(.5f,Pivot),112,0,SpriteMeshType.FullRect);
            s.name="lotus_seat_"+n;
            return frames[n]=s;
        }
    }

    // The filigree keeps its rainbow colours. The masks point to one of the nine
    // spirits locked at release. The same binary timeline drives the web demo.
    internal static class FireLotusVfx
    {
        internal const string Sheet="DiHoaLotus";
        internal const int FirstBlast=32, BlastFrames=64, FirstWard=FirstBlast+BlastFrames, WardFrames=64;
        internal const string Path="SkillTrial/PixelFX/"+Sheet;
        // 4 columns by 8 rows. The original lotus at 25 spans four cells.
        internal static Rect UV(int tile)
        {
            if(tile>=FirstBlast)
            {
                int i=tile>=FirstWard?tile-FirstWard:tile-FirstBlast;
                return new Rect(i%8*.125f,(7-i/8)*.125f,.125f,.125f);
            }
            return tile==25 ? new Rect(.25f,0,.5f,.25f)
                : new Rect((tile%4)*.25f,(7-tile/4)*.125f,.25f,.125f);
        }
        private const int Stride=13;
        private static readonly byte[] data;
        private static readonly int[] offsets;
        private static readonly int fps, scatterStart, scatterCount;
        private static int U16(int i)=>data[i]|(data[i+1]<<8);
        private static float Read(int i)=>unchecked((short)U16(i))/1024f;

        static FireLotusVfx()
        {
            data=Resources.Load<TextAsset>(Path+"Frames").bytes;
            fps=U16(0);
            offsets=new int[U16(2)];
            int at=4;
            for(int i=0;i<offsets.Length;i++)
            {
                offsets[i]=at;
                at+=2+Stride*U16(at);
            }
            scatterCount=U16(at);
            scatterStart=at+2;
            if(scatterCount==0 || scatterStart+scatterCount*NineLotus.Count*4!=data.Length)
                throw new InvalidOperationException("DiHoaLotusFrames");
        }

        // seconds == 0 is the end of the cast. The first nine flames take over
        // from the burst at Echo and continue without restarting at the handoff.
        private const float Lead=(NineLotus.Span-NineLotus.Echo)/FlameGrade.Tempo;
        internal static float Glow(float seconds)=>SmoothStep(0,1,(seconds+Lead)/.38f)*
            SmoothStep(0,1,(NineLotus.BurnSeconds-seconds)/.38f);

        // Each flame plays its original 120-frame spirit loop. Map
        // coordinates stay in the ground plane; the book uses the same 30° view.
        internal static void Ground(int petals,Vector2 center,float seconds,Action<FlameVfx.Stamp> emit,bool preview=false,int cast=1)
        {
            float rise=seconds+Lead;
            if(rise<0 || seconds>=NineLotus.BurnSeconds || NineLotus.CountOf(petals)!=NineLotus.Count)return;
            float fade=Glow(seconds),phase=Repeat(seconds,NineLotus.Interval)/NineLotus.Interval;
            float pulse=Pow(1-phase,3),squash=preview?.5f:1;
            // Keep the same landings across cameras, replay and the switch from
            // the active cast to its lingering field. A new cast gets a new scatter.
            int pattern=(int)(((uint)(petals^(petals>>7))+(uint)cast*37u)%scatterCount);
            int point=scatterStart+4*NineLotus.Count*pattern;
            for(int i=0,n=0;i<15;i++)
            {
                if((petals&(1<<i))==0)continue;
                var offset=new Vector2(Read(point),Read(point+2));
                point+=4;
                float t=Clamp01(rise/(.26f+.063f*offset.magnitude+.022f*(n%3)));
                float path=t*(1.25f-.25f*t), height=(1-t)*(.98f+t*(2.8f+.5f*(n%4)));
                offset.y*=squash;
                var pos=center+offset*path;
                float flicker=Sin(5*seconds+n*2.4f);
                float size=(1.77f+.07f*(i/5)+.09f*flicker+.25f*pulse)*(.54f+.46f*t);
                int tile=FloorToInt(Repeat(60*rise+n*13,120));
                float landed=fade*SmoothStep(0,1,(t-.8f)/.2f);
                var tone=FlameVfx.Tone(i,landed*(.59f+.32f*pulse));
                emit(new FlameVfx.Stamp(28,pos,1.74f,1.48f*squash,0,new Color(1,1,1,.68f*landed),1,true,.015f,false,lotus:true));
                emit(new FlameVfx.Stamp(31,pos,1.59f,1.24f*squash,0,tone,2,true,.018f,false,lotus:true));
                tone.a=fade*(.66f+.23f*pulse);
                emit(new FlameVfx.Stamp(5,pos,2.13f,1.26f,0,tone,4,false,.16f+height,false,lotus:true));
                emit(new FlameVfx.Stamp(tile,pos,size,size,0,new Color(1,1,1,fade),17,false,size*.30f+height,false,fire:i,spirit:true));
                float spark=Repeat(seconds*1.15f+n*.61f,1);
                tone.a=fade*Sin(PI*spark);
                emit(new FlameVfx.Stamp(6,pos+Vector2.right*(flicker*.17f),.17f,.26f,0,tone,18,false,.74f+spark*.89f+height,false,lotus:true));
                n++;
            }
        }

        // Red recoil contracts into the caster, a successful block breaks outwards.
        internal static void Response(Vector2 at,float age,bool backlash,Action<FlameVfx.Stamp> emit,float lift=0)
        {
            float u=Clamp01(age/(backlash?.62f:.48f));
            if(age<0 || u>=1)return;
            float strength=1-SmoothStep(0,1,u);
            Color tint=backlash?new Color(1,.09f,.18f,strength):new Color(1,.86f,.5f,strength);
            float r=backlash?Lerp(1.92f,.24f,Sqrt(u)):Lerp(.62f,2.38f,Sqrt(u));
            emit(new FlameVfx.Stamp(7,at,2*r,2*r,0,tint,20,false,.88f+lift,false,lotus:true));
            for(int j=0;j<16;j++)
            {
                float a=j*2.4f;
                float d=r*(.83f+.19f*Cos(j*16));
                var p=at+Vector2.right*(Cos(a)*d);
                emit(new FlameVfx.Stamp(3,p,1.19f,.39f,a*Rad2Deg+(backlash?180:0),tint,20,false,.88f+lift+Sin(a)*d,false,lotus:true));
            }
            tint.a*=.64f;
            emit(new FlameVfx.Stamp(5,at,3.88f,3.88f,0,tint,19,false,.92f+lift,false,lotus:true));
        }

        internal enum Part { All, Seat, Attack }
        internal static void Draw(int petals,Vector2 start,Vector2 goal,float age,Action<FlameVfx.Stamp> emit,bool still=false,Part part=Part.All)
        {
            if(NineLotus.CountOf(petals)!=NineLotus.Count || age>=NineLotus.Span)return;
            float rise=LotusRider.Rise(age);
            if(!still && part!=Part.Attack)
            {
                int frame=RoundToInt(Clamp01(age/NineLotus.Span)*(WardFrames-1));
                emit(new FlameVfx.Stamp(FirstWard+frame,start,4.05f,4.05f,0,Color.white,-2,false,rise+.67f,false,lotus:true,attached:true));
            }
            var path=goal-start;
            var palm=start+path.normalized*LotusRider.Hand(path.magnitude,age);
            var center=Vector2.Lerp(palm,goal,FlameFlight.Travel(InverseLerp(NineLotus.Release,NineLotus.Arrival,age)));
            Span<Color> palette=stackalloc Color[11];
            Span<int> spirits=stackalloc int[NineLotus.Count];
            for(int i=0,n=0;i<15;i++)
                if((petals&(1<<i))!=0)
                {
                    spirits[n]=i;
                    palette[n++]=FlameVfx.Tone(i);
                }
            palette[9]=Color.white;
            palette[10]=new Color32(255,191,65,255);
            int ptr=offsets[Clamp(RoundToInt(age*fps),0,offsets.Length-1)];
            int count=U16(ptr);
            ptr+=2;
            for(int k=0;k<count;k++,ptr+=Stride)
            {
                // 7 = behind, 6 = in front of the seated actor, 5 = live fire loop.
                int tile=data[ptr],flags=data[ptr+1],slot=flags&15;
                bool seat=(flags&192)!=0,behind=(flags&128)!=0,spirit=(flags&32)!=0;
                if(seat ? still || part==Part.Attack : part==Part.Seat)continue;
                var tint=spirit?Color.white:palette[slot];
                tint.a=data[ptr+2]/255f;
                int order=tile switch {4=>3,0=>13,1 or 25=>14,2 or 27=>15,6=>16,3=>12,>=FirstBlast=>11,>=16=>13,_=>9};
                var anchor=seat?start:center;
                emit(new FlameVfx.Stamp(tile,anchor+Vector2.right*Read(ptr+3),
                    Read(ptr+7),Read(ptr+9),Read(ptr+11)*100,tint,behind?-1:spirit?17:order,false,
                    Read(ptr+5)+(seat?rise:0),false,fire:spirit?spirits[slot]:-1,lotus:true,spirit:spirit,attached:seat));
            }
        }
    }
}
