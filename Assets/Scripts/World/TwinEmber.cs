using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.World
{
    // One upright sprite, with its origin in the palm. The crossed pair is only a thumbnail.
    internal static class TwinEmber
    {
        public const int Id=7;
        public const int Width=94, Height=256, Grip=60;
        public static bool IsPair(Treasure item) => item==TreasureCatalog.Weapons[Id-1];
        private static Texture2D single, pair;
        private static Sprite model;
        public static Texture2D Single => single ? single : single=Paint(false);
        public static Texture2D Pair => pair ? pair : pair=Paint(true);
        public static Sprite Model => model ? model : model=Sprite.Create(Single,new Rect(0,0,Width,Height),
            new Vector2(.5f,Grip/(float)Height),Height-Grip,0,SpriteMeshType.FullRect);

        private static Texture2D Paint(bool crossed)
        {
            int w=crossed ? 192:Width, h=crossed ? 192:Height;
            var art=new ArmoryPixels(w,h);
            if(crossed)
            {
                art.Draw(44,.90f);
                art.Draw(-44,.90f);
            }
            else
            {
                art.Draw(0,1);
                art.PalmGap(Grip,8);
            }
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false)
            {
                name=crossed?"Xích Viêm · song kích":"Xích Viêm · đơn kích",
                filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
            };
            texture.SetPixels32(art.Data);
            texture.Apply(false,true);
            return texture;
        }

    }

    // Facets and gilt line work are rasterised once at their display size. y increases
    // from the red tassel to the tip. The same design feeds the UI and both hands.
    internal sealed partial class ArmoryPixels
    {
        public readonly Color32[] Data;
        private readonly int w,h;
        private readonly Vector2[] corners=new Vector2[32];
        private readonly float[] cuts=new float[32];
        private float dx=1,dy;
        private int mirror=1;
        private const int Ink=0x240F24, Plum=0x561A33, Ruby=0xA51B29, Red=0xEE3221,
            Ember=0xFF7126, Amber=0xFFAC32, Light=0xFFE684, White=0xFFFFDF,
            Copper=0x984027, Gold=0xD77B23, Steel=0x464057;

        public ArmoryPixels(int width,int height)
        {
            w=width;h=height;
            Data=new Color32[w*h];
        }

        private void Shape(int rgb,params int[] points)
        {
            var color=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            int count=points.Length/2;
            float min=h,max=0;
            for(int i=0;i<count;i++)
            {
                float x=points[i*2]*mirror,y=points[i*2+1]-128;
                var p=new Vector2(w*.5f+dx*x-dy*y,h*.5f+dy*x+dx*y);
                corners[i]=p;
                min=Min(min,p.y); max=Max(max,p.y);
            }
            for(int y=Max(0,FloorToInt(min));y<Min(h,CeilToInt(max));y++)
            {
                int n=0;
                for(int i=0,j=count-1;i<count;j=i++)
                {
                    var a=corners[j]; var b=corners[i];
                    if((a.y>y+.5f)==(b.y>y+.5f)) continue;
                    cuts[n++]=a.x+(y+.5f-a.y)*(b.x-a.x)/(b.y-a.y);
                }
                Array.Sort(cuts,0,n);
                for(int i=0;i+1<n;i+=2)
                {
                    int end=Min(w,CeilToInt(cuts[i+1]-.5f));
                    for(int x=Max(0,CeilToInt(cuts[i]-.5f));x<end;x++) Data[y*w+x]=color;
                }
            }
        }

        private void Band(int y,int r)
        {
            Shape(Ink,-r,y-4, r,y-4, r,y+4, -r,y+4);
            Shape(Copper,1-r,y-3, r-1,y-3, r-1,y+2, 1-r,y+2);
            Shape(Amber,1-r,y, r-1,y, r-1,y+3, 1-r,y+3);
            Shape(White,-3,y-1, 0,y-1, 0,y+3, -3,y+3);
        }

        public void Draw(float degrees,float scale)
        {
            dx=scale*Cos(degrees*Deg2Rad); dy=scale*Sin(degrees*Deg2Rad);
            mirror=1;
            Shape(Ink,-5,24, -5,156, 5,156, 5,24, 8,16, 0,2, -8,16);
            Shape(Plum,-3,23, -3,149, 3,149, 3,23);
            Shape(Copper,0,22, 0,151, 3,151, 3,22);
            Shape(Amber,-3,23,-3,146,-1,146,-1,23);
            Shape(Gold,-5,16,0,22,5,16,0,6);
            Shape(Light,-5,16,0,19,0,7);
            Shape(Ruby,0,20,4,16,0,11);
            for(int i=34;i<=118;i+=9)
            {
                Shape(Ink,-4,i-3,4,i+1,4,i+5,-4,i+1);
                Shape(Red,-3,i,3,i+3,3,i+4,-3,i+2);
            }
            Band(26,7);Band(44,6);Band(77,6);Band(117,7);
            Shape(Ink,-7,125, -11,141, 0,167,11,141,7,125,0,115);
            Shape(Amber,-5,126,-8,141,0,152,8,141,5,126,0,119);
            Shape(Ruby,0,123,-4,133,0,142,4,133);
            Shape(White,-2,130,0,138,1,130,0,127);

            for(mirror=-1;mirror<=1;mirror+=2)
            {
                // Split silk pennants, cut inward beside the socket.
                Shape(Ink,4,149,18,134,20,116,29,104,28,89,19,99,12,112,11,128,2,138);
                Shape(Ruby,6,145,17,132,18,115,27,104,26,94,15,111,13,128,6,136);
                Shape(Red,8,141,15,133,17,114,24,104,17,109,12,130);
                Shape(Amber,14,130,17,114,22,106,16,112);
                // Forks swept up into two inward-facing tongues of flame.
                Shape(Ink,3,136,14,142,26,156,32,175,43,197,31,193,19,180,15,164,4,157);
                Shape(Ruby,5,141,14,145,24,159,30,176,39,193,31,190,21,179,17,163,5,155);
                Shape(Red,9,147,21,161,26,178,37,189,25,183,20,171,17,160);
                Shape(Ember,9,148,21,159,28,180,23,175,21,167,16,158);
                Shape(Light,8,144,18,151,25,162,31,179,40,194,32,185,23,165,16,155);
                Shape(White,31,186,39,194,34,185);
                Shape(Ink,21,157,31,162,44,166,34,156,24,151,11,148);
                Shape(Amber,20,154,31,160,39,163,32,157,26,154);
                Shape(Red,10,169,13,191,22,207,20,193,16,184,15,171);
                Shape(Amber,15,182,19,198,14,190);
            }
            mirror=1;
            Shape(Ink,-7,151,-14,185,-8,210,0,255,8,210,14,185,7,151);
            Shape(Ruby,-6,156,-12,186,-7,210,0,248,7,209,12,185,6,156);
            Shape(Red,0,163,-10,186,-5,215,0,248,4,208);
            Shape(Ember,0,166,3,193,0,238,-5,198,-6,188);
            Shape(Amber,0,177,-3,192,0,239,2,193);
            Shape(Light,0,189,-1,196,0,227,1,195);
            Shape(White,0,248,-6,211,-10,191,-7,199,-2,229);
            Shape(Gold,3,174,11,184,6,210,7,190);
            for(mirror=-1;mirror<=1;mirror+=2)
            {
                Shape(Ink,0,131,12,144,17,161,12,158,7,177,0,166);
                Shape(Gold,1,136,11,146,14,157,10,154,7,172,1,161);
                Shape(Light,2,138,12,151,7,149,4,163,2,157);
                Shape(White,10,149,13,156,8,153);
            }
            mirror=1;
            Shape(Ink,-9,151,0,171,9,151,0,135);
            Shape(Amber,-7,151,0,166,7,151,0,138);
            Shape(Ruby,-5,152,0,163,5,152,0,141);
            Shape(Red,-4,152,0,161,3,152,0,145);
            Shape(White,-4,152,0,158,0,150,-2,147);
            Band(126,7);
        }
    }
}
