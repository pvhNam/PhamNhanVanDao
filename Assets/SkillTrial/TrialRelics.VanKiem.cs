using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

namespace PhamNhanVanDao.SkillTrial
{
    internal sealed partial class TrialRelics
    {
        public const string Myriad="VK01-1";
        // One timeline drives the visible tip, collision and damage. Indices are in
        // launch order, including the twelve red sentinels and the finishing blade.
        public const int Count=350, GuardCount=12, Last=Count-1, SilverCount=Last-GuardCount;
        public const float Finish=9.82f;
        public const float SealRadius=146.5f;
        internal const float Flight=1.11f;
        public const int Opening=12;
        public static float Launch(int i)
        {
            if(i<Opening)return 1.47f+i*.054f;
            if(i<SilverCount)
            {
                // Five surges. The slope stays positive, preserving contact order.
                float x=(i-Opening)/(float)(SilverCount-Opening);
                return 2.12f+5.38f*x-.022f*Sin(5*Circle*x);
            }
            return i<Last ? 7.54f+(i-SilverCount)*.089f : 9.12f;
        }
        public static float Arrival(int i) => i==Last ? Finish : Launch(i)+Flight;
        public static float PowerShare(int i) => i<SilverCount ? .7f/SilverCount :
            i<Last ? .15f/GuardCount : .15f;

        private static float Lane(int i) => Repeat(i*.618034f+.31f,1)*2-1;
        public const int HaloCount=24;
        public static float HaloAngle(float age) => age*.66f+.08f*Sin(age*3);
        // Randomness belongs to the seal, not to the game's combat RNG.
        private readonly System.Random sealRandom = new();
        private readonly Vector2[] endpoints = new Vector2[Count];
        private readonly Vector2[] exits = new Vector2[Count];
        private readonly int[] routes = new int[Count];
        private readonly Vector2[] bendFrom = new Vector2[Count];
        private readonly float[] bendStart = new float[Count];
        private readonly float[] bendEnd = new float[Count];

        private Vector2 SampleSeal(Vector2 torso)
        {
            // Uniform area, with a small inset for the glint. At point blank
            // range only the part of the seal behind the target can fire.
            const float radius=SealRadius-12;
            Vector2 center=Gate;
            float right=Max(center.x-34,torso.x-55);
            Vector2 point;
            do
            {
                float angle=Circle*(float)sealRandom.NextDouble();
                float r=radius*Sqrt((float)sealRandom.NextDouble());
                point=center+Oval(angle,r,r);
            }
            while(point.x>right || point.x < -496 || point.y>276);
            return point;
        }

        public void ReleaseBlade(int i, Vector2 torso, int route)
        {
            // Sample once. Re-aiming and redrawing the wake must never move
            // the launch point. The finishing sword still descends from above.
            if(i!=Last)exits[i]=SampleSeal(torso);
            routes[i]=route;
            bendStart[i]=bendEnd[i]=-1;
            AimBlade(i,torso);
        }

        public void Redirect(int i,Vector2 torso,int route)
        {
            if(i!=Last)
            {
                float time=CastAge;
                Vector2 tip=TrailPoint(i,time);
                routes[i]=route;
                AimBlade(i,torso);
                bendStart[i]=time;
                bendEnd[i]=Min(time+.21f,Arrival(i));
                bendFrom[i]=tip-StreamPoint(i,InverseLerp(Launch(i),Arrival(i),time));
            }
            else AimBlade(i,torso);
        }

        public void AimBlade(int i, Vector2 torso)
        {
            endpoints[i]=torso+(i==Last?Vector2.zero:new Vector2(-14,Lane(i)*11));
        }

        public Vector2 Endpoint(int i) => endpoints[i];

        public Vector2 ContactDirection(int i)
        {
            // Sample one frame before contact so the spark follows the final
            // approach, including a late switch to a surviving target.
            if(i==Last)return Vector2.down;
            return (endpoints[i]-TrailPoint(i,Arrival(i)-.04f)).normalized;
        }

        private float landingHeight, landingTime;
        public void CancelMyriad()
        {
            landingHeight=Elevation;
            landingTime=Time.time;
            action=null;
            procession?.Hide();
        }

        private Vector2 Source(int i, Vector2 gate)
        {
            return gate+Oval(Circle*Repeat(i*.381966f,1),109,109);
        }

        public Vector2 HaloCenter => Gate;
        public Vector2 LaunchPoint(int i) => exits[i];

        private Vector2 StreamPoint(int i,float u)
        {
            Vector2 start=exits[i], end=endpoints[i];
            float span=Max(0,end.x-start.x);
            // Each target has a distinct sweep. Start exactly at the sampled
            // point and gather into the stream in flight, never at a common exit.
            float mid=(start.y+end.y)*.5f;
            float dip=routes[i] switch
            {
                0 => Min(.47f*span,mid+163),
                1 => Min(.31f*span,mid-35),
                _ => Min(.36f*span,mid+55)
            };
            float t=u*(.9f+.1f*u*u*u);
            Vector2 point=Vector2.Lerp(start,end,t);
            point.y-=4*t*(1-t)*Max(0,dip-Lane(i)*15);
            return point;
        }

        public Vector2 TrailPoint(int i,float age)
        {
            float u=InverseLerp(Launch(i),Arrival(i),age);
            Vector2 tip=StreamPoint(i,u);
            if(bendEnd[i]>age)
                tip+=bendFrom[i]*(1-SmoothStep(0,1,InverseLerp(bendStart[i],bendEnd[i],age)));
            return tip;
        }

        public Vector2 PixelTip(int i,float age)
        {
            if(i!=Last)return TrailPoint(i,age);
            float u=InverseLerp(Launch(i),Arrival(i),age);
            Vector2 end=endpoints[i];
            return end+Up*(Max(240,280-end.y)*(1-u*u*u)-52);
        }

        private Vector2 ReadyTip(int i,Vector2 source)
        {
            float reach=i==Last ? 0 : i>=SilverCount ? 112 : 26+31*Repeat(i*.75487767f,1);
            return source+Right*Min(reach,(origin.x-source.x)*.85f);
        }

        // A horizontal launch bends towards the selected fighter. Orient the
        // model and both parts of its trail along the tangent of the same curve.
        private Vector2 TipAt(int i, Vector2 start, float u, out Vector2 heading)
        {
            Vector2 end=endpoints[i];
            float span=end.x-start.x;
            Vector2 control=start+Right*(span*.43f);
            Vector2 a=Vector2.Lerp(start,control,u);
            Vector2 b=Vector2.Lerp(control,end,u);
            heading=(b-a).normalized;
            return Vector2.Lerp(a,b,u);
        }

        public const float LandedAt=Finish+.68f;
        public float Elevation
        {
            get
            {
                if(!MyriadActive) return landingHeight*(1-SmoothStep(0,1,(Time.time-landingTime)/.17f));
                float s=CastAge;
                float height=Min(127,148-origin.y)+5*Sin(s*2.75f);
                return height*Ease(.06f,1.07f,s)*(1-Ease(Finish-.04f,LandedAt,s));
            }
        }

        public bool MyriadActive => action==Myriad;
        public float CastAge => Time.time-begin;
        public bool SideCast => MyriadActive && CastAge<LandedAt;
        private Procession procession;
        private static readonly Color Crimson=new(1,.005f,.066f);
        private static readonly Color Silver=new(.72f,.88f,1);
        private static readonly Color Amber=new(1,.55f,.12f);
        private static readonly Vector2 Right=Vector2.right;
        // The seal rises with the caster and settles before the first launch.
        private const float SealHeight=241f;
        private const float SealWidth=157f;
        private Vector2 Gate
        {
            get
            {
                return origin+new Vector2(-21,36+Elevation);
            }
        }
        public Vector4 SealGeometry => new(SealWidth,SealHeight,0,0);

        public Vector4 Seal
        {
            get
            {
                if(!MyriadActive) return Vector4.zero;
                float s=CastAge;
                Vector2 gate=Gate;
                float power=Ease(.05f,.78f,s)*(1-Ease(Finish-.04f,Finish+.14f,s));
                return new Vector4(gate.x,gate.y,s,power);
            }
        }

        private void VanKiem(float s)
        {
            procession ??= new Procession(root,skins[0]);
            procession.Start();
            Vector2 gate=Gate;
            if(s<Finish) Embers(gate,s);
            if(Elevation>0) Ascension(s,Elevation);
            for(int i=0;i<=Last;i++)
            {
                bool final=i==Last, guard=i>=SilverCount && !final;
                float release=Launch(i), arrival=Arrival(i);
                float form=guard ? .19f+(i-SilverCount)*.053f : final ? release : release-1.08f;
                float after=s-arrival;
                float fade=final ? .70f : .105f;
                if(s<=form || after>=fade) continue;
                Vector2 source=Source(i,gate);
                float u=InverseLerp(release,arrival,s);
                float reveal=Ease(form,Min(form+.59f,release),s);
                Vector2 start=ReadyTip(i,source);
                Vector2 heading=Right;
                Vector2 p=s<release ? Vector2.Lerp(source,start,reveal) : TipAt(i,start,u,out heading);
                if(after>0) p+=heading*(final ? 100*Ease(0,.45f,after) : 34*after/fade);
                float depth=(i%4) switch {0=>1,1=>.54f,_=>.12f};
                float length=final ? 314 : guard ? 118 : 54+depth*61+20*Repeat(i*.75487767f,1);
                length*=1-Ease(final?.22f:0,fade,after);
                float z=final ? 95 : guard ? 143 : 419-203*depth;
                if(!final) z-=530*Ease(.77f,.97f,u);
                Color tint=final ? Amber : guard ? Crimson : Silver;
                float glow=final || guard ? .81f : .19f+.23f*depth;
                Blade(source,p,heading,length,z,tint,glow,14*Sin(i+s),1.28f+.16f*depth,guard);
                if(s>=release && u<.19f)
                    procession.Light(source-Up*10,source+Up*10,8,tint,.68f*(1-Ease(0,.19f,u)),116);
            }
            procession.Flush();
        }

        // The model runs from tip to pommel. Reveal the blade and its trail only as
        // they clear the seal, so nothing streams in from the left of the emitter.
        private void Blade(Vector2 source,Vector2 tip,Vector2 heading,float length,float z,Color tint,float glow,float roll,float width=1,bool sentinel=false)
        {
            float reach=Vector2.Distance(tip,source);
            length=Min(length,reach);
            if(length<1) return;
            Place(0,tip,-heading,length,z,roll,width,sentinel?procession.Ruby:procession.Steel);
            // Use a narrow aura behind the metal, leaving the guard and grip unlit.
            float radius=Clamp(length*.095f,3,19);
            Vector2 tail=tip-heading*length;
            procession.Light(tip,tip-heading*length*.7f,radius,tint,glow,z+9);
            float trail=Min(reach-length,length*.68f);
            if(trail>1) procession.Light(tail,tail-heading*trail,radius*.48f,tint,glow*.37f,z+11);
        }

        private void Ascension(float s,float lift)
        {
            float alpha=Clamp01(lift/50);
            for(int j=0;j<26;j++)
            {
                float u=Repeat(j*.618f+s*.76f,1);
                float angle=j*2.4f+u*4;
                Vector2 p=origin+new Vector2(Cos(angle)*(46-25*u),lift*u+7*Sin(angle));
                procession.Light(p,p+new Vector2(-3*Sin(angle),6+8*u),2,Amber,alpha*Sin(PI*u),-195);
            }
            Vector2 foot=origin+Up*lift;
            for(int j=0;j<44;j++)
            {
                float a=Circle*j/44+s*2;
                procession.Light(foot+Oval(a,38,8),foot+Oval(a+.15f,38,8),2.4f,
                    Amber,alpha*(.58f+.31f*Cos(a*3)), -185);
            }
        }

        private void Embers(Vector2 gate,float s)
        {
            for(int i=0;i<72;i++)
            {
                float f=Repeat(i*.61803f+s*(.47f+.13f*Sin(i)),1);
                Vector2 p=gate+new Vector2(f*Min(235,destination.x-gate.x),Sin(i*49+f*.36f)*129);
                procession.Light(p,p+Right*(5+16*Abs(Sin(i))),2,Amber,Sin(f*PI)*Ease(.22f,.93f,s),320);
            }
        }

        private sealed class Procession : IDisposable
        {
            private readonly Mesh light=new(){name="Kiếm quang"};
            private readonly Material bloom=new(Resources.Load<Shader>(Folder+"MyriadLight"));
            private readonly MeshRenderer beams;
            private readonly List<Vector3> points=new(2048);
            private readonly List<Color32> colors=new(2048);
            private readonly List<Vector2> uv=new(2048);
            private readonly List<int> indices=new(3072);

            public readonly Material Steel, Ruby;

            public Procession(Transform parent,Material source)
            {
                Steel=new Material(source);
                Ruby=new Material(source);
                Steel.SetFloat("_Formation",1);
                Ruby.SetFloat("_Formation",2);
                var go=new GameObject(light.name,typeof(MeshFilter),typeof(MeshRenderer)){layer=30};
                go.transform.SetParent(parent,false);
                go.GetComponent<MeshFilter>().sharedMesh=light;
                beams=go.GetComponent<MeshRenderer>();
                beams.sharedMaterial=bloom;
                light.MarkDynamic();
            }

            public void Start()
            {
                points.Clear();colors.Clear();uv.Clear();indices.Clear();
            }

            public void Light(Vector2 a,Vector2 b,float radius,Color tint,float strength,float z)
            {
                if(strength<.003f || radius<=0 || (a-b).sqrMagnitude<.25f) return;
                Vector2 d=Vector2.Perpendicular((b-a).normalized)*radius;
                int k=points.Count;
                points.Add(new Vector3(a.x-d.x,a.y-d.y,z));points.Add(new Vector3(a.x+d.x,a.y+d.y,z));
                points.Add(new Vector3(b.x+d.x,b.y+d.y,z));points.Add(new Vector3(b.x-d.x,b.y-d.y,z));
                uv.Add(new(-1,-1));uv.Add(new(1,-1));uv.Add(new(1,1));uv.Add(new(-1,1));
                tint.a=Clamp01(strength);
                for(int j=0;j<4;j++) colors.Add(tint);
                indices.Add(k);indices.Add(k+1);indices.Add(k+2);indices.Add(k);indices.Add(k+2);indices.Add(k+3);
            }

            public void Flush()
            {
                beams.enabled=points.Count>0;
                if(!beams.enabled) return;
                light.Clear();
                light.SetVertices(points);light.SetColors(colors);light.SetUVs(0,uv);light.SetTriangles(indices,0);
            }

            public void Hide() { beams.enabled=false; }
            public void Dispose()
            {
                Object.Destroy(light); Object.Destroy(bloom);
                Object.Destroy(Steel); Object.Destroy(Ruby);
            }
        }

    }
}
