using System;
using System.Collections.Generic;
using System.IO;
using PhamNhanVanDao.World;
using UnityEngine;
using static UnityEngine.Mathf;
using Object = UnityEngine.Object;

namespace PhamNhanVanDao.SkillTrial
{
    // The local XY plane is in arena pixels. Z remains a real depth axis in the stage camera.
    internal sealed partial class TrialRelics : IDisposable
    {
        private const float Circle = PI*2;
        private static readonly string[] Names = { "KimVan", "TuTinh", "HacLong", "BangTam", "DragonCrown" };
        private const string Folder = "SkillTrial/Relics/";
        private readonly Mesh[] models = new Mesh[Names.Length + 1];
        private readonly Material[] skins = new Material[Names.Length + 1];
        private readonly List<MeshFilter> pool = new();
        private readonly List<MeshRenderer> renderers = new();
        private readonly Transform root;
        private readonly DragonSpine dragon;
        private int used, handStyle;
        private readonly int equippedStyle = Array.IndexOf(Names, Player.HeroBag.Models[Player.HeroBag.Load().sword]);
        private string action;
        private float begin, peak, echoUntil;
        private Vector2 destination, origin, echo;
        private static readonly Vector2 Up = Vector2.up;
        private static readonly Vector2 Mid = Vector2.up*58;
        private static float Ease(float a,float b,float s) => SmoothStep(0,1,InverseLerp(a,b,s));
        private static Vector2 Oval(float t,float x,float y) => new(Cos(t)*x,Sin(t)*y);

        // Canvas mode uses the time and target data only.
        internal TrialRelics() { }

        public TrialRelics(Camera camera, int sword, Treasure weapon)
        {
            root = new GameObject("Kiếm trận • Long linh").transform;
            root.SetParent(camera.transform,false);
            root.localPosition = Vector3.forward*24;
            root.localScale = Vector3.one/54;
            var shader=Resources.Load<Shader>(Folder+"Relic");
            for(int i=0;i<Names.Length;i++)
            {
                models[i]=LoadMesh(Names[i]);
                skins[i]=new Material(shader) { mainTexture=Resources.Load<Texture2D>(Folder+Names[i==4?2:i]) };
                skins[i].SetVector("_Glow",i switch
                {
                    0=>new Vector4(1,.74f,.21f,.49f),
                    1=>new Vector4(.67f,.15f,1,.42f),
                    3=>new Vector4(.1f,.78f,1,.55f),
                    _=>new Vector4(.49f,.11f,1,.22f)
                });
            }
            equippedStyle=Array.IndexOf(Names,Player.HeroBag.Models[sword]);
            if (weapon != null)
            {
                equippedStyle=Names.Length;
                models[equippedStyle]=ItemMesh(weapon);
                skins[equippedStyle]=ItemMaterial(weapon);
            }
            handStyle=equippedStyle;
            // Spell graphics are rendered by the PixelFX canvas.
        }

        // Match the animated fighter's existing hand space. Different cells of
        // the supplied sheets face different ways, so transform only the quad.
        internal static Mesh ItemMesh(Treasure item)
        {
            int index = Array.IndexOf(TreasureCatalog.Weapons,item);
            float degrees = index switch
            {
                6 or 10 or 18 or 25 or 30 => 90f,
                8 => 135f, 26 => 225f, 29 => -90f, 22 or 31 => 35f,
                _ => 45f
            };
            // Compact accessories should hover close to the hand.
            float size = index switch
            {
                18 or 24 or 25 => .61f, 6 or 8 or 10 or 12 or 30 => .84f,
                29 => 1.04f, _ => .86f
            };
            var turn = Quaternion.Euler(0,0,-90f-degrees);
            Vector3 Corner(float u,float v) =>
                new Vector3(0,.88f-.45f*size,0) + turn * new Vector3(u,v,0) * (size*.95f);
            var uv = item.UV;
            return new Mesh
            {
                name = item.Name,
                vertices = new[] { Corner(-.5f,-.5f), Corner(-.5f,.5f), Corner(.5f,.5f), Corner(.5f,-.5f) },
                uv = new[] { uv.min, new Vector2(uv.xMin,uv.yMax), uv.max, new Vector2(uv.xMax,uv.yMin) },
                colors = new[] { Color.white, Color.white, Color.white, Color.white },
                triangles = new[] { 0,1,2, 0,2,3 }
            };
        }

        internal static Material ItemMaterial(Treasure item) =>
            new Material(Resources.Load<Shader>("SkillTrial/TreasureIcon")) { mainTexture = item.Texture };

        internal static Mesh LoadMesh(string name)
        {
            using var input=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>(Folder+name).bytes));
            var xyz=new Vector3[input.ReadInt32()];
            var uv=new Vector2[xyz.Length];
            var tri=new int[input.ReadInt32()];
            for(int i=0;i<xyz.Length;i++)
            {
                xyz[i]=new Vector3(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
                uv[i]=new Vector2(input.ReadSingle(),input.ReadSingle());
            }
            for(int i=0;i<tri.Length;i++) tri[i]=input.ReadUInt16();
            var m=new Mesh {name=name, vertices=xyz, uv=uv, triangles=tri};
            m.RecalculateNormals();
            return m;
        }

        public void Dispose()
        {
            foreach(var m in models) if(m) Object.Destroy(m);
            foreach(var s in skins) if(s) Object.Destroy(s);
            procession?.Dispose();
            dragon?.Dispose();
            Object.Destroy(root.gameObject);
        }

        public void Reset()
        {
            procession?.Hide();
            landingHeight=0;
            action=null;
            handStyle=equippedStyle;
            echoUntil=0;
            used=0;
            HideUnused();
            dragon?.Hide();
        }

        public void Cast(string id,Vector2 from,Vector2 to,float time,float hit)
        {
            procession?.Hide();
            landingHeight=0;
            action=id;
            begin=time;
            peak=hit;
            origin=from;
            destination=to;
            handStyle=id switch
            {
                "basic-thrust" => equippedStyle,
                "CP11-2" or "CP13-1" or "CP14-1" or "CP40-1" or "CP40-2" => 1,
                "CP12-2" or "CP14-2" or "CP15-1" => 3,
                "CP13-2" or "CP39-1" or "CP39-2" or "CP38-1" or "CP38-2" => 2,
                _=>0
            };
            if(id=="CP15-1") { echo=from; echoUntil=time+4; }
        }

        public void ConsumeEcho() => echoUntil=0;

        private void Place(int model,Vector2 tip,Vector2 axis,float length,float z,float roll=0,float width=1,Material surface=null)
        {
            if(length<.5f) return;
            if(used==pool.Count)
            {
                var go=new GameObject("Linh khí",typeof(MeshFilter),typeof(MeshRenderer)) { layer=30 };
                go.transform.SetParent(root,false);
                pool.Add(go.GetComponent<MeshFilter>());
                renderers.Add(go.GetComponent<MeshRenderer>());
            }
            var renderer=renderers[used];
            var f=pool[used++];
            if(!f.gameObject.activeSelf) f.gameObject.SetActive(true);
            if(f.sharedMesh!=models[model]) f.sharedMesh=models[model];
            surface ??= skins[model];
            if(renderer.sharedMaterial!=surface) renderer.sharedMaterial=surface;
            f.transform.localPosition=new Vector3(tip.x,tip.y,z);
            f.transform.localRotation=Quaternion.Euler(0,0,Atan2(-axis.x,axis.y)*Rad2Deg)*Quaternion.Euler(0,roll,0);
            f.transform.localScale=new Vector3(length*width,length,length);
        }

        private void HideUnused()
        {
            for(int i=used;i<pool.Count;i++)
                if(pool[i].gameObject.activeSelf) pool[i].gameObject.SetActive(false);
        }

        public float Sky(float time) => 0;

        public void Animate(float time,Vector2 hilt,Vector2 tip,bool armed,bool idle)
        {
            used=0;
            float s=time-begin, t=time-peak;
            var p=destination+Mid;
            if(armed)
            {
                Vector2 v=tip-hilt;
                int held=idle ? equippedStyle : handStyle;
                if (held==Names.Length)
                    Place(held,tip,-v,Max(14,v.magnitude*1.14f),-182);
                else
                    Place(held,tip,-v,Max(14,v.magnitude*1.14f),-182,Sin(time*3)*19,1.45f);
            }
            HideUnused();
        }

        private void Court(float s,float t)
        {
            float open=Ease(.04f,.69f,s);
            float drop=Ease(-.51f,.02f,t);
            float linger=1-Ease(.38f,.84f,t);
            Vector2 pivot=Vector2.Lerp(Vector2.zero,destination,drop);
            // Two rings of descending blades stagger their arrival before turning toward the seal.
            for(int i=0;i<32;i++)
            {
                float phase=i*Circle/32+s*.36f;
                float approach=Ease(.11f+i%7*.091f,.84f+i%7*.091f,s);
                Vector2 side=Oval(phase,419,56);
                float y=-128+side.y+362*(1-approach);
                Vector2 point=Vector2.Lerp(new Vector2(side.x,y),destination,drop);
                float length=(198+95*Cos(phase*2)+37*Sin(i*23))*approach*(1-drop);
                if (Abs(point.x)<76 && drop<.08f) continue;
                Place(i%5==0?3:0,point,new Vector2(side.x*.00056f*(1-drop),1),length,240+114*Sin(phase),33*Sin(phase+s),1.19f);
            }
            for(int i=0;i<16;i++)
            {
                float u=i*Circle/16-s*.56f;
                Vector2 ray=Oval(u,278,61);
                Vector2 axis=Vector2.Lerp(new Vector2(ray.x*.003f,ray.y*.005f),Up,drop);
                Place(i%2==0?0:2,new Vector2(0,177)+ray*.49f,axis,115*open*(1-drop),181,18*Sin(u),1.3f);
            }
            for(int i=0;i<8;i++)
            {
                float angle=i*PI*.25f+s*.68f;
                Vector2 arc=Oval(angle,331,137);
                Vector2 v=Vector2.Lerp(new Vector2(arc.x,-208+arc.y*.48f),arc*.81f,Ease(2.49f,3.31f,s));
                float merge=Ease(-.75f+i*.04f,-.15f+i*.024f,t);
                Vector2 axis=Vector2.Lerp(Up,arc.normalized,Ease(2.44f,3.46f,s));
                Place(i%2,Vector2.Lerp(v,destination,merge),axis,open*(280+Sin(angle)*52)*(1-merge),38+46*Sin(angle),Sin(angle)*31,1.19f);
            }
            Vector2 tip=pivot+Up*(340*(1-open)-113+239*Ease(2.24f,3.33f,s))*(1-drop);
            Place(0,tip,Up,(397-102*drop)*open*linger,92-298*drop,Sin(2*s)*21,1.67f);
        }
        private void Dragon(Vector2 centre,float s,float scale,float size)
        {
            Vector3 neck=dragon.Coil(centre,s,scale,size);
            Vector2 down=new Vector2(Sin(s*3)*.2f,-1).normalized;
            float h=224*scale*size;
            Place(4,(Vector2)neck+down*(h*.67f),-down,h,-308,13*Sin(s*5));
        }

        private sealed class DragonSpine : IDisposable
        {
            private const int Rows=108, Sides=19;
            private readonly Mesh skin=new Mesh {name="Long linh • vảy"};
            private readonly Vector3[] points=new Vector3[Rows*Sides+3*Rows];
            private readonly MeshRenderer renderer;
            private readonly Material scales;

            public DragonSpine(Transform root,Shader shader)
            {
                var go=new GameObject("Long linh",typeof(MeshRenderer),typeof(MeshFilter)){layer=30};
                go.transform.SetParent(root,false);
                scales=new Material(shader);
                scales.SetFloat("_Serpent",1);
                scales.SetVector("_Glow",new Vector4(.52f,.16f,1,.49f));
                renderer=go.GetComponent<MeshRenderer>();
                renderer.sharedMaterial=scales;
                go.GetComponent<MeshFilter>().sharedMesh=skin;
                var uv=new Vector2[points.Length];
                var triangles=new List<int>();
                for(int j=0;j<Rows;j++)
                {
                    for(int i=0;i<Sides;i++)
                    {
                        int k=j*Sides+i;
                        uv[k]=new Vector2((float)i/(Sides-1),(float)j/Rows);
                        if(j==0||i==0) continue;
                        triangles.AddRange(new[]{k-Sides-1,k-Sides,k,k,k-1,k-Sides-1});
                    }
                    int d=Rows*Sides+j*3;
                    triangles.AddRange(new[]{d,d+1,d+2});
                }
                skin.MarkDynamic();
                skin.vertices=points;
                skin.uv=uv;
                skin.triangles=triangles.ToArray();
                Hide();
            }

            public void Hide() => renderer.enabled=false;
            public void Dispose() { Object.Destroy(skin); Object.Destroy(scales); }

            private static Vector3 Path(float s,float t)
            {
                float a=s*2.03f-3.65f-t*7.86f;
                float x=255*Cos(a)+60*Sin(t*6+s);
                float y=78-89*t+82*Sin(a*1.44f)+24*Cos(a);
                return new Vector3(x,y, -61+70*Sin(a));
            }

            public Vector3 Coil(Vector2 centre,float s,float scale,float size)
            {
                renderer.enabled=true;
                for(int j=0;j<Rows;j++)
                {
                    float u=j/(Rows-1f);
                    Vector3 p=(Vector3)centre+Path(s,u)*size;
                    Vector3 forward=(Path(s,u+.002f)-Path(s,u-.002f)).normalized;
                    Vector3 right=Vector3.Cross(Vector3.forward,forward).normalized;
                    Vector3 outwards=Vector3.Cross(forward,right).normalized;
                    float radius=(27+1.3f*Cos(92*u))*scale*size*(1-Pow(u,2.7f));
                    for(int i=0;i<Sides;i++)
                    {
                        float a=i*Circle/(Sides-1);
                        points[j*Sides+i]=p+radius*(right*Cos(a)+outwards*Sin(a));
                    }
                    int b=Rows*Sides+j*3;
                    Vector3 spine=(right*.86f-outwards*.47f).normalized;
                    points[b]=p+spine*radius*.85f;
                    points[b+1]=points[b]+forward*radius*.59f;
                    points[b+2]=p+spine*(radius*1.63f)+forward*radius*1.04f;
                }
                skin.vertices=points;
                skin.RecalculateNormals();
                skin.RecalculateBounds();
                return (Vector3)centre+Path(s,0)*size;
            }
        }
    }
}

