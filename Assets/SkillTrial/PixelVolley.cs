using UnityEngine;
using UnityEngine.UI;

namespace PhamNhanVanDao.SkillTrial
{
    // One quad for each flying sword plus the independent rotating halo.
    internal sealed class PixelVolley : RawImage
    {
        private TrialRelics relics;
        private int first,limit;
        private float age;
        private Vector2[] feet;
        private int[] slots;
        private Vector2 chest;

        public void Refresh(TrialRelics source,int from,int to,int[] targets,Vector2[] formation,Vector2 height)
        {
            relics=source; first=from; limit=to; slots=targets; feet=formation;
            chest=height; age=source.CastAge;
            SetVerticesDirty();
        }

        private struct Blade
        {
            public Vector2 Tip, Direction;
            public float Length, Exposure;
            public int Depth, Variant;
        }
        private readonly Blade[] blades=new Blade[TrialRelics.Count];

        // Sample the same flight curve as the tip, from the hilt back toward the seal.
        // A fixed time step keeps the ribbon smooth even at low frame rates.
        private const float SampleStep=.013f;
        private const int Samples=(int)(TrialRelics.Flight/SampleStep)+1;
        private readonly Vector2[] path=new Vector2[Samples+1];
        private static readonly Vector2 WhiteUV=new Vector2(70.5f/128,1-15.5f/96);

        private void Trace(VertexHelper vh,int i)
        {
            int slot=slots[i];
            if(slot>=0)relics.AimBlade(i,feet[slot]+chest);
            bool final=i==TrialRelics.Last, guard=i>=TrialRelics.SilverCount;
            int depth=guard || i<TrialRelics.Opening ? 2 : (i*7%5)%3;
            float length=final?344:guard?110:depth==2?92:depth==1?77:66;
            if(!final)
            {
                float t=Mathf.InverseLerp(TrialRelics.Launch(i),TrialRelics.Arrival(i),age);
                length*=Mathf.SmoothStep(.60f,1,Mathf.InverseLerp(.18f,.72f,t));
            }
            Vector2 tip=relics.PixelTip(i,age);
            ref Blade blade=ref blades[i];
            blade=new Blade {Tip=tip,Direction=Vector2.down,Length=length,Depth=depth,
                Exposure=1,Variant=final?2:guard?1:0};
            if(final)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    for(int j=0;j<14;j++)
                        path[j]=tip+new Vector2(side*(9+1.7f*j),16+22*j);
                    Ribbon(vh,14,7,new Color(1,.57f,.09f,.46f));
                    Ribbon(vh,14,1.6f,new Color(1,.95f,.62f,.98f));
                }
                return;
            }

            // Find the point one rigid blade length behind the tip. The trail starts
            // exactly there, without sliding sideways through the handle on turns.
            float elapsed=age-TrialRelics.Launch(i);
            if(elapsed<.125f)
            {
                float fade=1-Mathf.Clamp01(elapsed/.125f);
                Vector2 origin=relics.LaunchPoint(i);
                Color spark=guard?new Color(1,.66f,.31f,fade):new Color(.8f,1,.96f,fade);
                PixelBar(vh,origin,new Vector2(6*fade,1),spark);
                PixelBar(vh,origin,new Vector2(1,6*fade),spark);
            }
            Vector2 prev=tip;
            int n=0;
            for(int step=1;step<=Samples;step++)
            {
                float back=Mathf.Min(elapsed,step*SampleStep);
                Vector2 point=relics.TrailPoint(i,age-back);
                if(n==0)
                {
                    float d=(tip-point).magnitude;
                    if(d>=length)
                    {
                        float prior=(tip-prev).magnitude;
                        Vector2 hilt=Vector2.Lerp(prev,point,Mathf.InverseLerp(prior,d,length));
                        blade.Direction=(tip-hilt).normalized;
                        path[n++]=tip-blade.Direction*length;
                    }
                }
                else path[n++]=point;
                prev=point;
                if(back>=elapsed || n>=15)break;
            }
            if(n==0)
            {
                // Reveal only the length that has actually cleared its launch point.
                Vector2 visible=tip-prev;
                blade.Direction=visible.normalized;
                blade.Exposure=Mathf.Clamp01(visible.magnitude/length);
                return;
            }
            if(n<2)return;
            Color glow=guard?new Color(1,.21f,.09f,.54f):new Color(.06f,.95f,.72f,.09f);
            Color core=guard?new Color(1,.86f,.52f,.95f):new Color(.76f,1,.91f,.25f);
            Ribbon(vh,n,guard?8:5,glow);
            Ribbon(vh,n,guard?2:1.15f,core);
        }

        private static void PixelBar(VertexHelper vh,Vector2 center,Vector2 half,Color tint)
        {
            int k=vh.currentVertCount;
            Vector2 other=new Vector2(half.x,-half.y);
            vh.AddVert(center-half,tint,WhiteUV);
            vh.AddVert(center+other,tint,WhiteUV);
            vh.AddVert(center+half,tint,WhiteUV);
            vh.AddVert(center-other,tint,WhiteUV);
            vh.AddTriangle(k,k+1,k+2);
            vh.AddTriangle(k,k+2,k+3);
        }

        private void Ribbon(VertexHelper vh,int n,float width,Color color)
        {
            float opacity=color.a;
            for(int j=0;j<n;j++)
            {
                float w=1-j/(n-1f);
                Vector2 tangent=path[Mathf.Min(n-1,j+1)]-path[Mathf.Max(0,j-1)];
                Vector2 normal=Vector2.Perpendicular(tangent.normalized)*(width*w);
                color.a=opacity*w;
                int k=vh.currentVertCount;
                vh.AddVert(path[j]-normal,color,WhiteUV);
                vh.AddVert(path[j]+normal,color,WhiteUV);
                if(j==0)continue;
                vh.AddTriangle(k-2,k-1,k+1);
                vh.AddTriangle(k-2,k+1,k);
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if(relics==null)return;
            for(int i=first;i<limit;i++) Trace(vh,i);
            // Draw all blades above the trails to preserve the gold guards and edges.
            for(int layer=0;layer<3;layer++)
            for(int i=first;i<limit;i++)
            {
                ref Blade blade=ref blades[i];
                if(blade.Depth!=layer)continue;
                DrawBlade(vh,blade.Tip,blade.Direction,blade.Length,blade.Exposure,blade.Variant,
                    layer==0?new Color(.33f,.62f,.67f,.96f):layer==1?new Color(.67f,.88f,.85f,1):Color.white);
            }
            float impact=age-TrialRelics.Finish;
            if(impact>=0 && impact<.48f && limit>TrialRelics.Last)
            {
                Vector2 tip=relics.Endpoint(TrialRelics.Last)-Vector2.up*52;
                DrawBlade(vh,tip,Vector2.down,344,1,2,new Color(1,1,1,1-Mathf.InverseLerp(.21f,.48f,impact)));
            }
            float power=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.04f,.83f,age))*
                (1-Mathf.InverseLerp(8.94f,9.52f,age));
            if(power<=0)return;
            for(int i=0;i<TrialRelics.HaloCount;i++)
            {
                float a=TrialRelics.HaloAngle(age)+2*Mathf.PI*i/TrialRelics.HaloCount;
                Vector2 d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                float size=(i%2==0?101:80)*power;
                Vector2 tip=relics.HaloCenter+d*(72*power+size);
                DrawBlade(vh,tip,d,size,1,0,new Color(1,1,1,power));
            }
        }

        private static void DrawBlade(VertexHelper vh,Vector2 tip,Vector2 d,float length,float exposed,int variant,Color tint)
        {
            if(exposed<=0)return;
            Vector2 h=Vector2.Perpendicular(d)*(length*(variant==2?.092f:.087f));
            Vector2 a=tip-d*(exposed*length), b=tip;
            float bottom=(2-variant)/3f+.002f,top=(3-variant)/3f-.002f;
            int k=vh.currentVertCount;
            vh.AddVert(a-h,tint,new Vector2(1-exposed,bottom));
            vh.AddVert(a+h,tint,new Vector2(1-exposed,top));
            vh.AddVert(b+h,tint,new Vector2(1,top));
            vh.AddVert(b-h,tint,new Vector2(1,bottom));
            vh.AddTriangle(k,k+1,k+2);
            vh.AddTriangle(k,k+2,k+3);
        }
    }
}
