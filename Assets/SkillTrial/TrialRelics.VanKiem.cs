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
        public const int SilverCount=144, GuardCount=12, Last=SilverCount+GuardCount;
        public const float Finish=9.82f;
        private const float Flight=.86f;
        public static float Launch(int i) => i<SilverCount ? 1.18f+i*.046f :
            i<Last ? 7.86f+(i-SilverCount)*.085f : 9.12f;
        public static float Arrival(int i) => i==Last ? Finish : Launch(i)+Flight;

        public static float PowerShare(int i) => i<SilverCount ? 3f/(7*SilverCount) :
            i<Last ? 2f/(7*GuardCount) : 2f/7;

        private static float Lane(int i) => Repeat(i*.618034f+.31f,1)*2-1;

        // Target and endpoint are locked at release. The contact spark and the
        // mesh share the same endpoint, including the small spread on the torso.
        private readonly Vector2[] endpoints = new Vector2[Last+1];

        public void AimBlade(int i, Vector2 torso)
        {
            endpoints[i] = torso + Up * (i==Last ? 0 : Lane(i)*18);
        }

        public Vector2 Endpoint(int i) => endpoints[i];

        private Vector2 Source(int i, Vector2 gate)
        {
            if(i==Last) return gate;
            float width=Min(SealWidth,origin.x-gate.x-4);
            if(i>=SilverCount)
            {
                float angle=Circle*((i-SilverCount)*5+.5f)/GuardCount;
                return gate+Oval(angle,width*.73f,SealHeight*.91f);
            }
            float lane=Lane(i);
            return gate+new Vector2(width*.61f*Sqrt(1-lane*lane)*Sin(i*31),lane*SealHeight*.91f);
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
                if(!MyriadActive) return 0;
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
        private const float SealHeight=222f;
        private const float SealWidth=140f;
        private Vector2 Gate
        {
            get
            {
                float y=Clamp(origin.y+38,-110,0);
                return new Vector2(Max(origin.x-104,-451),Lerp(y,Min(24,origin.y+157),Ease(.06f,1.07f,CastAge)));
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
