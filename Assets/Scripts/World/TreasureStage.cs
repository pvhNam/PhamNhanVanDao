using System;
using UnityEngine;
using UnityEngine.UI;

namespace PhamNhanVanDao.World
{
    // The inventory rebuilds when a selection changes. Retain the painted backdrop
    // until the last preview is destroyed, and animate only the light and mist.
    [RequireComponent(typeof(RawImage))]
    internal sealed class TreasureStage : MonoBehaviour
    {
        private static Texture2D landscape;
        private static int viewers;
        private Material sky;

        public void Setup(Color accent)
        {
            if (!sky)
            {
                if (!landscape)
                {
                    landscape = new Texture2D(Painter.W, Painter.H, TextureFormat.RGBA32, false)
                    {
                        name = "Nguyệt đài", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
                    };
                    landscape.SetPixels32(new Painter().Paint());
                    landscape.Apply(false, true);
                }
                var image = GetComponent<RawImage>();
                image.raycastTarget = false;
                image.texture = landscape;
                sky = new Material(Resources.Load<Shader>("SkillTrial/TreasureStage"));
                image.material = sky;
                viewers++;
            }
            sky.SetColor("_Accent", accent);
        }

        private void OnDestroy()
        {
            if (!sky) return;
            Destroy(sky);
            if (--viewers > 0) return;
            Destroy(landscape);
            landscape = null;
        }

        // Pixel coordinates are measured from the upper left. Alpha stores a
        // lighting mask consumed by the shader, not the opacity of the panel.
        private sealed class Painter
        {
            public const int W = 256, H = 188;
            private const int C = W / 2;
            private readonly Color32[] pixels = new Color32[W * H];
            private readonly System.Random rng = new(1689);
            private byte mask = 204;
            private static int Mix(int a, int b, float f)
            {
                int k = (int)(Math.Max(0f, Math.Min(1f, f)) * 256);
                int red = ((a >> 16) * (256-k) + (b >> 16) * k) >> 8;
                int grn = (((a >> 8) & 255) * (256-k) + ((b >> 8) & 255) * k) >> 8;
                int blu = ((a & 255) * (256-k) + (b & 255) * k) >> 8;
                return (red << 16) | (grn << 8) | blu;
            }

            private void Dot(int x, int y, int color)
            {
                if ((uint)x >= W || (uint)y >= H) return;
                pixels[(H-1-y)*W+x] = new Color32((byte)(color>>16), (byte)(color>>8), (byte)color, mask);
            }

            private void Box(int x, int y, int w, int h, int color)
            {
                for(int j=y; j<y+h; ++j)
                    for(int i=x; i<x+w; ++i) Dot(i,j,color);
            }

            private void Oval(int x, int y, int w, int h, int color)
            {
                for(int j=-h; j<=h; ++j)
                {
                    int r = (int)(w*Math.Sqrt(1.0 - (double)(j*j)/((h+.35)*(h+.35))));
                    Box(x-r,y+j,2*r+1,1,color);
                }
            }

            public Color32[] Paint()
            {
                Night();
                Ridge(88, 29, 0x397088, 0x81b3b5);
                Ridge(103, 41, 0x224861, 0x5e949f);
                Ridge(115, 32, 0x113049, 0x45838c);
                mask = 255;
                Tower(57,94,9,2,true);
                Tower(202,80,8,3,true);
                Tower(20,65,19,3,false);
                Tower(237,53,18,4,false);
                Pine(0,36,1);
                Pine(W-1,23,-1);
                Terrace();
                Platform();
                return pixels;
            }

            private void Night()
            {
                for(int y=0; y<=131; ++y)
                for(int x=0; x<W; ++x)
                {
                    float d = (float)Math.Sqrt((x-C)*(x-C)+(y-62)*(y-62));
                    float jitter = ((x+y)%2==0 ? 1 : -1) * .017f + rng.Next(-10,11)*.0009f;
                    float f = (int)((y/124f+jitter)*24)/24f;
                    int color = Mix(0x090e24, 0x24597a, f*1.6f);
                    color = Mix(color,0x9dd5cb, (f-.53f)*2.2f);
                    float shine = (int)((1.02f-d/107+jitter)*23)/23f;
                    color = Mix(color,0xa9efed,shine*shine*.94f);
                    if (d < 43)
                    {
                        color = Mix(0xfff4cc,0x86c6c9,y/98f + 2*jitter);
                        if (d>41.5f) color=0xc6f1e3;
                    }
                    if (Math.Abs(d-47)<.45f) color=Mix(color,0x9ce6dd,.43f);
                    if (d>48 && y<88 && rng.Next(140)==1)
                    {
                        mask = 160;
                        color = rng.Next(4)==0 ? 0xf9dc96 : 0xbae5eb;
                    }
                    Dot(x,y,color);
                    mask=204;
                }
            }

            private void Ridge(int line, int height, int rock, int haze)
            {
                for(int c=-14; c<W+30; c+=rng.Next(14,34))
                {
                    int r=rng.Next(11,27), peak=height*rng.Next(5,12)/10;
                    if(Math.Abs(c-C)<55) peak=peak*2/5;
                    for(int i=-r;i<=r;++i)
                    {
                        float q=Math.Abs((float)i/r);
                        float steep=1f-(float)Math.Pow(q,1.4);
                        int top=line-(int)(peak*steep*steep)+rng.Next(-1,2);
                        int edge=(i+37)%7==0 ? 6 : 1;
                        for(int y=top;y<=128;++y)
                        {
                            float fade=(y-top)/(132f-top);
                            if((c<C)==(i>0) && y<top+edge) fade+=.27f;
                            Dot(c+i,y,Mix(rock,haze,(int)(fade*14)/14f));
                        }
                        if(line>100 && rng.Next(7)==0)
                        {
                            int n=rng.Next(2,7);
                            for(int j=0;j<n;j++) Box(c+i-j/3,top-n+j,1+2*(j/3),1,rock);
                        }
                    }
                }
            }

            private void Tower(int x,int y,int width,int floors,bool distant)
            {
                int ink=distant?0x24485d:0x091529, dark=distant?0x355970:0x172c45;
                int rim=distant?0x518599:0x4b7283, gold=distant?0xaeb79a:0xe2ac58;
                int step=width+2;
                Box(x-1,y-width,3,width+2,ink);
                for (int j=0;j<3;j++) Box(x-2,y-4*j-3,5,1,rim);
                Dot(x,y-width-1,gold);
                for(int k=0;k<floors;k++,y+=step)
                {
                    int r=width-4+k;
                    Box(x-r,y,2*r+1,step+2,ink);
                    Box(x-r+1,y+3,2*r-1,step-1,dark);
                    int span=distant?4:6;
                    for(int i=x-r+3; i<x+r-1; i+=span)
                    {
                        int high=step-7;
                        Box(i-1,y+4,span-1,high+1,ink);
                        Box(i,y+4,span-3,high,gold);
                        if(!distant)
                        {
                            Box(i,y+5,span-3,high-4,0xffdc84);
                            Box(i,y+7,span-3,1,0xba7437);
                            Box(i+1,y+4,1,high,0xb97b42);
                        }
                    }
                    Box(x-r-2,y+step-3,2*r+5,1,rim);
                    for(int i=-r-6;i<=r+6;i++)
                    {
                        float a=Math.Abs((float)i/(r+6));
                        float apex=k==0? (1-a)*(1-a)*width*.81f : Math.Max(0,.75f-a)*6;
                        int bend=(int)(a*a*a*a*a*5);
                        int eave=y+2-bend;
                        int ridge=eave-4-(int)apex;
                        Box(x+i,ridge,1,eave-ridge+1,ink);
                        Box(x+i,ridge+1,1,eave-ridge-3,i%4==0 ? rim : dark);
                        Dot(x+i,ridge,Math.Abs(i)>r+4 ? gold : rim);
                        Dot(x+i,eave-1,0x293f53);
                        if(i%5==0) Dot(x+i,eave,0x956841);
                    }
                }
            }

            private void Pine(int x,int y,int side)
            {
                for(int i=0;i<54;i++)
                {
                    int b=y-i/5+i%4/3;
                    Box(x+side*i,b,1,4-i/15,0x08172a);
                    if(i%6!=0) continue;
                    int top=b-rng.Next(5,13);
                    for(int j=0;j<b-top;j++) Dot(x+(i+j)*side,b-j,0x0a182a);
                    for(int j=0;j<6;j++)
                    {
                        int px=x+(i+6+rng.Next(-9,10))*side,py=top+rng.Next(-5,4);
                        Oval(px,py,rng.Next(4,10),rng.Next(2,5),0x0a1f31);
                        Box(px-4,py-2,7,1,0x164051);
                        Dot(px+side*3,py,0x296667);
                    }
                }
            }

            private void Terrace()
            {
                for(int y=128; y<H; y++)
                {
                    int r=y-128;
                    int row=(int)Math.Sqrt(2*r);
                    int seam=row*row/2;
                    for(int x=0;x<W;x++)
                    {
                        float a=(x-C)/(21f+r*.87f)+(row%2)*.5f;
                        int shade=Mix(0x385363,0x060e20,r/59f+rng.Next(-2,3)*.018f);
                        if(Math.Abs(a-Math.Round(a))<.019 || r==seam) shade=0x0e2031;
                        if(r==seam+1) shade=Mix(shade,0x59969b,.25f);
                        Dot(x,y,shade);
                    }
                }
                Box(0,116,W,3,0x0f2639);
                Box(0,116,W,1,0x76a3a7);
                Box(0,126,W,6,0x0c2032);
                Box(0,127,W,1,0x588892);
                Box(0,131,W,1,0x395264);
                for(int i=0;i<W;i+=8)
                {
                    Box(i,119,3,7,0x132636);
                    Box(i+2,119,1,7,0x4f717b);
                }
                for(int i=0;i<W;i+=32)
                {
                    Box(i-3,112,7,21,0x102439);
                    Box(i-2,115,5,16,0x324663);
                    Box(i-4,112,9,1,0x648792);
                    Box(i-1,110,3,2,0xad9a6d);
                }
                foreach(int x in new[]{41,W-42})
                {
                    Box(x-8,133,17,4,0x0c192e);
                    Box(x-5,122,11,11,0x1c3244);
                    Box(x-8,132,17,1,0x7a8874);
                    Box(x-6,121,13,3,0x0d1e31);
                    Box(x-5,108,11,13,0x321f2c);
                    mask=112;
                    Box(x-4,109,9,11,0xe58039);
                    Box(x-3,109,7,9,0xffdb70);
                    Box(x-2,110,5,7,0xfff6ba);
                    mask=255;
                    Box(x-9,107,19,2,0x0e2033);
                    for(int i=0;i<=8;i++)
                    {
                        int a=107-(8-i)*(8-i)/11;
                        Box(x-i,a,2*i+1,107-a,0x142c46);
                        Dot(x-i,a,0x81b8b3);
                        Dot(x+i,a,0x81b8b3);
                    }
                    Box(x-1,99,3,3,0xd2a25e);
                    Dot(x,98,0xffebb4);
                }
            }

            private void Platform()
            {
                const int y=148;
                Oval(C,y+10,78,18,0x070f1b);
                Oval(C,y+9,71,16,0x375565);
                Oval(C,y+8,70,16,0x12283a);
                for(int i=-67;i<=67;i++)
                {
                    int edge=(int)Math.Sqrt(16f*16*(1-i*i/4624f));
                    int shade=Math.Abs(i)%11;
                    Box(C+i,y+edge,1,7,shade==1?0x6b6040:shade==0?0x142439:0x223949);
                }
                Oval(C,y+3,70,16,0xaa7c44);
                Oval(C,y+2,70,16,0xefe2a1);
                Oval(C,y+1,71,16,0x1a363e);
                Oval(C,y,70,16,0x598c84);
                mask=64;
                Oval(C,y,68,15,0x163341);
                Oval(C,y,61,13,0x77e5b9);
                Oval(C,y,59,12,0x0f3941);
                Oval(C,y,44,9,0x3b8679);
                Oval(C,y,41,8,0x165256);
                for(int i=0;i<32;i++)
                {
                    double a=i*Math.PI/16.0;
                    int px=(int)Math.Round(64*Math.Cos(a));
                    int py=(int)Math.Round(14*Math.Sin(a));
                    Dot(C+px,y+py,0xffe492);
                    if(i%4==0) Box(C+px-1,y+py,3,1,0xffe5a3);
                    for(int j=0;j<7;j++)
                    {
                        double angle=a+Math.Abs(j-3)*.024;
                        int dx=(int)(Math.Cos(angle)*(45+j*2));
                        int dy=(int)(Math.Sin(angle)*(9+j*.36f));
                        Dot(C+dx,y+dy,0x55b393);
                    }
                }
                mask=255;
                for(int i=0;i<4;i++)
                {
                    int r=25+i*4, top=y+16+i*4;
                    Box(C-r,top,r*2+1,5,0x0b1829);
                    Box(C-r+1,top,r*2-1,2,0x2c4653);
                    Box(C-r+3,top,r*2-5,1,0x527178);
                    Box(C-r,top,3,3,0xc39358);
                    Box(C+r-2,top,3,3,0xc39358);
                }
            }
        }
    }
}
