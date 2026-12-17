using PhamNhanVanDao.SkillTrial;
using UnityEngine;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.World
{
    // Use the project's original catalogue for both views. The four flying relics
    // use the same UVs as BagIcon. Other items use the artist's individual cells.
    internal sealed partial class ArmoryPixels
    {
        const int CellSize=56;
        internal Texture2D Bake(string label)
        {
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false)
            {
                name=label, filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp
            };
            tex.SetPixels32(Data);
            tex.Apply(false,true);
            return tex;
        }

        // Work on temporary render targets only. Existing import settings and source
        // textures stay intact, including on platforms with texture readback disabled.
        static Color32[] Sample(Texture2D texture,Rect uv,int width,int height)
        {
            var before=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var copy=new Texture2D(width,height,TextureFormat.RGBA32,false);
            try
            {
                Graphics.Blit(texture,rt,uv.size,uv.min);
                RenderTexture.active=rt;
                copy.ReadPixels(new Rect(0,0,width,height),0,0,false);
                return copy.GetPixels32();
            }
            finally
            {
                RenderTexture.active=before;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.Destroy(copy);
            }
        }

        // Project the textured silhouette of the actual relic into a point-sampled sprite.
        // The icon and actor then share the original blade, guard, gem and tassel.
        internal void Relic(int key)
        {
            var name=Player.HeroBag.Models[-key];
            var mesh=TrialRelics.LoadMesh(name);
            var tex=Resources.Load<Texture2D>("SkillTrial/Relics/"+name);
            var vertices=mesh.vertices;
            var uv=mesh.uv;
            var tri=mesh.triangles;
            UnityEngine.Object.Destroy(mesh);
            var source=Sample(tex,new Rect(0,0,1,1),tex.width,tex.height);
            int stride=tex.width;
            var xy=new Vector2[vertices.Length];
            for(int i=0;i<xy.Length;i++)
                xy[i]=new Vector2(128+vertices[i].x*345,253-250*vertices[i].y);
            for(int i=0;i<tri.Length;i+=3)
            {
                int ia=tri[i], ib=tri[i+1], ic=tri[i+2];
                var a=xy[ia];var b=xy[ib];var c=xy[ic];
                var ab=b-a;var ac=c-a;
                float det=ab.x*ac.y-ab.y*ac.x;
                if(Abs(det)<.00001f) continue;
                int x0=Max(0,FloorToInt(Min(a.x,Min(b.x,c.x))));
                int x1=Min(255,CeilToInt(Max(a.x,Max(b.x,c.x))));
                int y0=Max(0,FloorToInt(Min(a.y,Min(b.y,c.y))));
                int y1=Min(255,CeilToInt(Max(a.y,Max(b.y,c.y))));
                for(int y=y0;y<=y1;y++)
                for(int x=x0;x<=x1;x++)
                {
                    float u=x+.5f-a.x, v=y+.5f-a.y;
                    float s=(u*ac.y-v*ac.x)/det, t=(v*ab.x-u*ab.y)/det;
                    if(s<-.001f || t<-.001f || s+t>1.001f) continue;
                    var coord=uv[ia]*(1-s-t)+uv[ib]*s+uv[ic]*t;
                    int px=Clamp((int)(coord.x*stride),2,stride-3);
                    int py=Clamp((int)(coord.y*tex.height),2,tex.height-3);
                    int red=0,green=0,blue=0;
                    for(int j=-2;j<=2;j+=2)
                    for(int k=-2;k<=2;k+=2)
                    {
                        var p=source[(py+j)*stride+px+k];
                        red+=p.r;green+=p.g;blue+=p.b;
                    }
                    Data[y*w+x]=new Color32((byte)(red/9),(byte)(green/9),(byte)(blue/9),255);
                }
            }
            Contrast(2);
            Outline(2);
        }

        // Tighten internal detail without ringing at the transparent silhouette.
        void Contrast(int step)
        {
            var src=(Color32[])Data.Clone();
            static byte Sharpen(byte c,int sum) => (byte)Clamp(c+(4*c-sum)/8,0,255);
            for(int y=step;y<h-step;y++)
            for(int x=step;x<w-step;x++)
            {
                int i=y*w+x;
                var m=src[i];
                if(m.a==0) continue;
                var l=src[i-step];var r=src[i+step];var t=src[i+w*step];var b=src[i-w*step];
                if(l.a*r.a*t.a==0 || b.a==0) continue;
                Data[i]=new Color32(Sharpen(m.r,l.r+r.r+t.r+b.r),Sharpen(m.g,l.g+r.g+t.g+b.g),
                    Sharpen(m.b,l.b+r.b+t.b+b.b),255);
            }
        }

        // Resolve stair steps on diagonals from the neighbours' palette. A corner is
        // replaced only when the two adjacent colours agree and the opposite ones split.
        ArmoryPixels Expand()
        {
            var bigger=new ArmoryPixels(w*2,h*2);
            static bool Same(Color32 a,Color32 b) => a.a==b.a &&
                Abs(a.r-b.r)+Abs(a.g-b.g)+Abs(a.b-b.b)<72;
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                int i=y*w+x,j=(y*2)*bigger.w+2*x;
                var p=Data[i];
                var l=x>0?Data[i-1]:p;var r=x<w-1?Data[i+1]:p;
                var d=y>0?Data[i-w]:p;var u=y<h-1?Data[i+w]:p;
                bool corner=!Same(l,r) && !Same(d,u);
                bigger.Data[j]=corner && Same(l,d)?l:p;
                bigger.Data[j+1]=corner && Same(d,r)?r:p;
                bigger.Data[j+bigger.w]=corner && Same(u,l)?l:p;
                bigger.Data[j+bigger.w+1]=corner && Same(u,r)?r:p;
            }
            return bigger;
        }

        internal void Outline(int radius)
        {
            var line=new Color32(18,17,34,235);
            for(int y=radius;y<h-radius;y++)
            for(int x=radius;x<w-radius;x++)
            {
                int i=y*w+x;
                if(Data[i].a!=0) continue;
                if(Data[i-radius].a==255 || Data[i+radius].a==255 ||
                    Data[i-w*radius].a==255 || Data[i+w*radius].a==255) Data[i]=line;
            }
        }

        // Hand sockets in the original 56 px cells, from the upper left, followed by
        // the local axis. Some items in the supplied sheets point down or to the left.
        static (int x,int y,float degrees) Socket(int k) => k switch
        {
             1=>(15,43,46), 2=>(21,35,52), 3=>(16,40,46), 4=>(15,42,47),
             5=>(17,39,46), 6=>(22,31,43), 8=>(14,43,35), 9=>(37,40,135),
            10=>(13,41,48),11=>(22,35,63),12=>(24,34,53),13=>(28,29,45),
            14=>(15,42,44),15=>(22,32,43),16=>(12,39,58),17=>(15,42,28),
            18=>(18,37,45),19=>(28,39,90),20=>(16,40,52),21=>(14,42,45),
            22=>(14,41,45),23=>(19,35,35),24=>(15,41,46),25=>(29,27,42),
            26=>(28,11,90),27=>(41,15,-135),28=>(16,39,45),29=>(15,42,45),
            30=>(28,12,-90),31=>(28,39,90),32=>(34,24,35),33=>(19,43,46),
            34=>(13,45,45),35=>(17,43,52),36=>(18,43,47),37=>(28,36,90),
            _=>throw new System.ArgumentOutOfRangeException(nameof(k))
        };

        internal Texture2D Catalogue(int key,out int palm)
        {
            var item=TreasureCatalog.Weapons[key-1];
            var tile=new ArmoryPixels(CellSize,CellSize);
            var colors=Sample(item.Texture,item.UV,CellSize,CellSize);
            for(int i=0;i<colors.Length;i++)
            {
                Color32 p=colors[i];
                if(key is not (18 or 19 or 37))
                {
                    // Same colour key as TreasureIcon, plus the rose medallions under
                    // the two flower pins. These belong to the card, not the pin.
                    float error=Max(Abs(p.g-.69f*p.r),Abs(p.b-.397f*p.r));
                    if(error+Max(p.r-65,0)+Max(17-p.r,0)<4.6f) continue;
                    if(key is 34 or 36 && p.r<111 && p.r>52 && p.g>27 && p.g<62 &&
                        Abs(p.b-p.g)<14 && p.r>p.g+16) continue;
                    if(key==26 && p.r<86 && p.r>37 && p.g>26 && p.g<51 && Abs(p.b-p.g)<9) continue;
                }
                tile.Data[i]=p;
            }
            tile.Contrast(1);
            var icon=tile.Bake(item.Name);
            // The crossed pair belongs on the card. Each hand needs just one arrow.
            if(key==37)
            {
                palm=78;
                // Keep the cyan and white centre and the gold fletching of the paired icon.
                Shape(0x15152E,-7,6,7,6,7,204,-7,204);
                Shape(0x079AD0,-5,16,5,16,5,211,-5,211);
                Shape(0xCDFDFF,-3,15,1,15,1,209,-3,209);
                for(mirror=-1;mirror<=1;mirror+=2)
                {
                    Shape(0x1A1932,4,23,21,3,21,34,4,58);
                    Shape(0xD36B1D,5,25,18,10,18,34,5,53);
                    Shape(0xFFCE47,6,31,15,20,16,32,6,46);
                    Shape(0xFFFAAB,5,38,18,21,18,26,5,43);
                    Shape(0x15152E,0,199,27,181,19,218,0,254);
                    Shape(0x079DD4,0,203,23,187,15,218,0,250);
                    Shape(0x54E4FE,0,208,15,197,13,217,0,248);
                    Shape(0xE9FFFF,0,203,4,213,0,248);
                    Shape(0xB0F8FF,6,207,21,192,9,209);
                }
                mirror=1;
                Band(57,9);Band(194,9);
                return icon;
            }
            var socket=Socket(key);
            var up=new Vector2(Cos(socket.degrees*Deg2Rad),Sin(socket.degrees*Deg2Rad));
            var right=new Vector2(up.y,-up.x);
            var pivot=new Vector2(socket.x+.5f,CellSize-socket.y-.5f);
            float low=0,high=0,wide=0;
            for(int j=0;j<tile.Data.Length;j++)
            {
                if(tile.Data[j].a==0) continue;
                var delta=new Vector2(j%56+.5f,j/56+.5f)-pivot;
                float u=Vector2.Dot(delta,up);
                low=Min(low,u);high=Max(high,u);wide=Max(wide,Abs(Vector2.Dot(delta,right)));
            }
            var expanded=tile.Expand().Expand();
            // Stretch only a strip above the hand in the held sprite. Keep the
            // original proportions of the head and the unmodified inventory icon.
            (float strip,float extra)=key switch
            {
                16 => (15,18), // Huyết Ma Liêm
                20 => (12,13), // Xích Kim Phủ
                22 => (15,12), // Huyết Ma Phủ
                33 => (5,30),  // Phá Sơn Chùy
                _ => (0,0)
            };
            high+=extra;
            float scale=Min(248/(high-low+1),123/(wide+1));
            palm=Clamp(RoundToInt(128-(low+high)*.5f*scale),7,248);
            for(int y=0;y<h;y++)
            {
                float row=(y+.5f-palm)/scale;
                if(extra>0) row-=extra*Clamp01(row/(strip+extra));
                for(int x=0;x<w;x++)
                {
                    var p=pivot+right*((x-127.5f)/scale)+up*row;
                    int u=FloorToInt(p.x*4),v=FloorToInt(p.y*4);
                    if(u<0 || v<0 || u>=expanded.w || v>=expanded.h) continue;
                    Data[y*w+x]=expanded.Data[v*expanded.w+u];
                }
            }
            Outline(1);
            return icon;
        }

        internal void PalmGap(int palm,int radius)
        {
            for(int j=-radius;j<=radius;j++)
            for(int i=-radius;i<=radius;i++)
                if(i*i+j*j<=radius*radius && palm+j>=0 && palm+j<h)
                    Data[(palm+j)*w+w/2+i]=default;
        }
    }
}
