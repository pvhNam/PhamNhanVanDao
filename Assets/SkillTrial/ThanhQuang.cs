using System;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.SkillTrial
{
    // Both scenes submit the same two transparent 2D layers, split at the actors.
    // Coordinates are camera-facing metres from the character's feet.
    internal sealed partial class ThanhQuang : IDisposable
    {
        private sealed class Layer : IDisposable
        {
            internal readonly VertexHelper Pen = new();
            internal readonly Mesh Mesh = new() {name="Thanh quang", hideFlags=HideFlags.DontSave};
            private readonly MeshRenderer world;
            private readonly ThanhQuangLayer ui;
            private readonly float scale;
            internal Layer(Transform root, Transform before, Material material, Texture2D sheet, int order)
            {
                Mesh.MarkDynamic();
                if(before)
                {
                    ui=new GameObject("Thanh quang",typeof(RectTransform),typeof(CanvasRenderer))
                        .AddComponent<ThanhQuangLayer>();
                    ui.raycastTarget=false;
                    ui.transform.SetParent(root,false);
                    ui.transform.SetSiblingIndex(before.GetSiblingIndex());
                    ui.rectTransform.sizeDelta=((RectTransform)root).sizeDelta;
                    ui.Source=Mesh;
                    ui.Sheet=sheet;
                    scale=TrialState.PixelsPerMetre;
                    ui.enabled=false;
                }
                else
                {
                    var go=new GameObject("Thanh quang");
                    go.transform.SetParent(root,false);
                    go.AddComponent<MeshFilter>().sharedMesh=Mesh;
                    world=go.AddComponent<MeshRenderer>();
                    world.sharedMaterial=material;
                    world.sortingOrder=order;
                    world.enabled=false;
                    scale=1;
                }
            }
            internal void Flush(float depth)
            {
                bool show=Pen.currentVertCount>0;
                if(show) Pen.FillMesh(Mesh);
                if(ui)
                {
                    ui.enabled=show;
                    if(show)ui.SetVerticesDirty();
                }
                else
                {
                    world.enabled=show;
                    if(show)world.transform.position=new Vector3(0,0,depth);
                }
            }
            internal void Vertex(Vector2 p,Color c) => Vertex(p,c,new Vector2(.5f/AtlasSize,1-.5f/AtlasSize));
            internal void Vertex(Vector2 p,Color c,Vector2 uv)
            {
                // Retain the thin edges of high-resolution blades while panning.
                const float grid=224;
                p.x=Round(p.x*grid)*(scale/grid);
                p.y=Round(p.y*grid)*(scale/grid);
                Pen.AddVert(p,c,uv);
            }
            public void Dispose()
            {
                Pen.Dispose();
                UnityEngine.Object.Destroy(Mesh);
                if(ui)UnityEngine.Object.Destroy(ui.gameObject);
                if(world)UnityEngine.Object.Destroy(world.gameObject);
            }
        }

        private readonly Material ink;
        private readonly Layer back,front;
        private Layer layer;
        private readonly Vector2[] path=new Vector2[96];
        private const float Tau=PI*2;
        private static readonly Vector2 Up=Vector2.up, Right=Vector2.right;
        private static readonly Color Pearl=new(1,.99f,.95f), Gold=new(1,.73f,.32f), Night=new(.07f,.055f,.19f);
        private Color hue,light;
        private float opacity;
        private readonly float ceiling;
        private float RoomAbove(Vector2 p)=>Clamp(ceiling-p.y,1.48f,7.8f);
        internal ThanhQuang(Transform root, Transform actors=null, Transform labels=null)
        {
            var sheet=Resources.Load<Texture2D>("SkillTrial/PixelFX/ThanhQuangFrames");
            // Only the trial has a fixed canvas. In the world, y is an absolute
            // map coordinate and must never set the size of the artwork.
            ceiling=actors ? ((RectTransform)root).rect.yMax/TrialState.PixelsPerMetre : float.PositiveInfinity;
            if(!actors)
            {
                ink=new Material(Resources.Load<Shader>("SkillTrial/ThanhQuang"));
                ink.mainTexture=sheet;
            }
            back=new Layer(root,actors,ink,sheet,-1);
            front=new Layer(root,labels,ink,sheet,12);
        }

        internal void Clear()
        {
            back.Pen.Clear();front.Pen.Clear();
            layer=front;
            opacity=1;
        }

        internal void Submit(float depth=0)
        {
            back.Flush(depth);front.Flush(depth);
        }

        public void Dispose()
        {
            back.Dispose();front.Dispose();
            if(ink)UnityEngine.Object.Destroy(ink);
        }

        private static Vector2 Dir(float angle) => new(Cos(angle),Sin(angle));
        private static Vector2 Oval(float a,float r,float ratio=.49f) => new(Cos(a)*r,Sin(a)*r*ratio);
        private static Vector2 Normal(Vector2 v) => new(-v.y,v.x);
        private static float Ramp(float x) => SmoothStep(0,1,x);
        private static float Ease(float x) => 1-(1-Clamp01(x))*(1-Clamp01(x));
        private static float Hash(int n)
        {
            uint u=unchecked((uint)n*2654435761u);
            u=unchecked((u^(u>>16))*2246822519u);
            return ((u^(u>>13))&65535)/65535f;
        }
        private static Color Alpha(Color c, float value){c.a*=Clamp01(value);return c;}
        private static Color Rgb(uint hex) => new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
        private void Colour(uint hex)
        {
            hue=Rgb(hex);
            light=Color.Lerp(hue,Pearl,.72f);
        }
        private void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d, Color c0,Color c1,Color c2,Color c3)
        {
            var pen=layer.Pen;
            int n=pen.currentVertCount;
            layer.Vertex(a,Alpha(c0,opacity));layer.Vertex(b,Alpha(c1,opacity));
            layer.Vertex(c,Alpha(c2,opacity));layer.Vertex(d,Alpha(c3,opacity));
            pen.AddTriangle(n,n+1,n+2);pen.AddTriangle(n,n+2,n+3);
        }
        private void Gem(Vector2 p,Vector2 axis,float w,Color c,Color edge)
        {
            Vector2 v=Normal(axis.normalized)*w;
            Quad(p-axis,p+v,p+axis,p-v,c,edge,c,edge);
        }
        private void Glow(Vector2 p,float w,float h,Color c)
        {
            if(c.a*opacity<.012f || w<.01f)return;
            var pen=layer.Pen;
            int k=pen.currentVertCount;
            layer.Vertex(p,Alpha(c,opacity));
            c.a=0;
            for(int i=0;i<12;i++)
            {
                layer.Vertex(p+new Vector2(w,h)*Dir(i*Tau/12),c);
                pen.AddTriangle(k,k+1+i,k+1+(i+1)%12);
            }
        }
        private void Glint(Vector2 p,float size,Color c)
        {
            Glow(p,size,size,c);
            Gem(p,Right*size*.92f,size*.09f,Alpha(c,0),Pearl);
            Gem(p,Up*size*1.3f,size*.08f,Alpha(c,0),Pearl);
        }
        // A strip with a hot inner filament and transparent feathered edges.
        // Reuse joint vertices so elbows stay continuous as the endpoints move.
        private void Stroke(int n,float width,Color rim,Color core,float taper=0,bool fadeTail=false)
        {
            if(width<=0 || n<2 || opacity<.003f)return;
            var pen=layer.Pen;
            for(int i=0;i<n;i++)
            {
                float f=i/(n-1f);
                Vector2 p=path[i], tangent=path[Min(i+1,n-1)]-path[Max(0,i-1)];
                Vector2 v=Normal(tangent.normalized)*(width*Lerp(1,fadeTail?f:Sin(f*PI),taper));
                float alpha=opacity*(fadeTail?f:1);
                int k=pen.currentVertCount;
                layer.Vertex(p-v*3.7f,Alpha(rim,0));
                layer.Vertex(p-v*.78f,Alpha(rim,.8f*alpha));
                layer.Vertex(p,Alpha(core,alpha));
                layer.Vertex(p+v*.78f,Alpha(rim,.8f*alpha));
                layer.Vertex(p+v*3.7f,Alpha(rim,0));
                if(i==0)continue;
                for(int j=k;j<k+4;j++)
                {
                    pen.AddTriangle(j-5,j-4,j);pen.AddTriangle(j-4,j+1,j);
                }
            }
        }
        private void Ray(Vector2 a,Vector2 b,float w,Color c,float power=1)
        {
            path[0]=a;path[1]=b;
            Stroke(2,w,Alpha(c,power*.6f),Alpha(Color.Lerp(c,Pearl,.82f),power));
        }
        private void Arc(Vector2 p,float r,float ratio,float start,float sweep,float width,float power=1)
        {
            if(power<.006f||r<.006f)return;
            int n=Clamp(CeilToInt(Abs(sweep)*Max(4,r*5)),10,58);
            for(int j=0;j<=n;j++)path[j]=p+Oval(start+sweep*j/n,r,ratio);
            Stroke(n+1,width,Alpha(hue,.55f*power),Alpha(light,power),Abs(sweep)<6.27f?1:0);
        }

        // Violet/azure lightning. The ends stay pinned even when branches regenerate.
        private void Bolt(Vector2 a,Vector2 b,float width,float energy,int key,bool fork=true)
        {
            if(energy<=.012f)return;
            float length=Vector2.Distance(a,b);
            Vector2 side=Normal((b-a).normalized);
            int n=Clamp(CeilToInt(length*6),5,28);
            float reach=Min(.26f,length*.10f);
            for(int i=0;i<=n;i++)
            {
                float f=i/(float)n;
                path[i]=Vector2.Lerp(a,b,f)+side*(Sin(PI*f)*reach*(1.3f*Hash(key+7*i)-.65f+.46f*Sin(f*11+key)));
            }
            Stroke(n+1,width,Alpha(hue,.8f*energy),Alpha(Pearl,energy));
            if(!fork || length<1.4f)return;
            Vector2 split=path[n/3], split2=path[n*2/3];
            Bolt(split,split+(b-a)*.2f+side*reach*1.92f,width*.57f,energy*.62f,key+47,false);
            Bolt(split2,split2+(b-a)*.16f-side*reach*1.38f,width*.46f,energy*.54f,key+14,false);
        }

        // The tip is the contact anchor. Guard, fuller, grip and pommel have
        // separate silhouettes even on the smallest orbiting swords.
        private void Jian(Vector2 tip,Vector2 dir,float length,float alpha)
        {
            if(length<.06f||alpha<.02f)return;
            var forward=dir.normalized;
            if(forward.sqrMagnitude<.5f)return;
            float size=length*1.1f;
            Vector2 guard=tip-forward*(.746f*length);
            Glow(guard,.2f*length,.2f*length,Alpha(hue,alpha*.65f));
            Ray(tip,guard,length*.056f,hue,.58f*alpha);
            // The tassel and blade glint travel independently of the sword's trajectory.
            Paint(StrokeArt.Sword,Repeat(age*1.65f+length*.42f,1),
                tip-.445f*size*forward,Normal(forward),size,size,Alpha(light,alpha));
        }
        private static readonly int[] Sides={-1,1};
    }
}
