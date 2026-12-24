using UnityEngine;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Small pictures drawn in code when play starts, for the moving life of the sect: a soft dot (smoke, fireflies,
    /// mist), a rune ring (teleport arrays), a koi, a ripple ring, a bird in two wing positions and a water streak.
    /// </summary>
    public static class AmbienceSprites
    {
         private static Sprite softDot, ring, koi, ripple, streak, thread;
        private static Sprite pixelRipple, spray, firefly, smokePixel, seal, staff;
        private static Sprite[] cranes;
        private static Sprite[] bird;

        /// <summary>White disc fading to clear at the edge; 1 unit across.</summary>
        public static Sprite SoftDot => softDot != null ? softDot : softDot = Make(32, 32, 32f, (u, v) =>
        {
            float d = Mathf.Clamp01(Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f);
            float a = 1f - d;
            return new Color(1f, 1f, 1f, a * a * (3f - 2f * a));
        });

        /// <summary>White ring with rune ticks; 1 unit across.</summary>
        public static Sprite Ring => ring != null ? ring : ring = Make(128, 128, 128f, (u, v) =>
        {
            var p = new Vector2(u - 0.5f, v - 0.5f);
            float r = p.magnitude;
            float angle = Mathf.Atan2(p.y, p.x) / (Mathf.PI * 2f) + 0.5f;
            float a = Band(r, 0.455f, 0.48f, 0.012f) * 0.95f;
            a = Mathf.Max(a, Band(r, 0.3f, 0.315f, 0.01f) * 0.7f);
            // twelve runes between the rings
            float tick = Mathf.Repeat(angle * 12f, 1f);
            if (tick > 0.38f && tick < 0.62f)
                a = Mathf.Max(a, Band(r, 0.345f, 0.42f, 0.012f) * 0.8f);
            return new Color(1f, 1f, 1f, a);
        });

        /// <summary>A thin soft ring of water spreading out, a little brighter on its outer edge; 1 unit across.</summary>
        public static Sprite Ripple => ripple != null ? ripple : ripple = Make(96, 96, 96f, (u, v) =>
        {
            float r = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            float outer = Band(r, 0.86f, 0.95f, 0.05f);
            float inner = Band(r, 0.62f, 0.7f, 0.06f) * 0.45f;
            return new Color(1f, 1f, 1f, Mathf.Max(outer, inner));
        });

        // Camera foreshortening halves the height of a ring on the water.
        // Use an extra row per ripple pixel, with gaps in the reflected sky.
        public static Sprite PixelRipple => pixelRipple != null ? pixelRipple : pixelRipple = Make(32, 32, 32f, (u, v) =>
        {
            float x = u - .5f, y = v - .5f, r = x*x + y*y;
            if (r > .18f && r < .245f && (Mathf.Abs(x) < .36f || y > .06f))
                return new Color(.78f, 1, .95f, y < 0 ? 1 : .65f);
            return r > .084f && r < .12f && x*y < 0 ? new Color(.55f, .94f, 1, .64f) : Color.clear;
        }, FilterMode.Point);

        public static Sprite Spray => spray != null ? spray : spray = Make(16, 16, 16f, (u, v) =>
        {
            int x = (int)(u*16), y = (int)(v*16);
            if ((x == 9 && (y == 10 || y == 11)) || (x == 3 && y == 6) || (x == 13 && y == 3))
                return Color.white;
            return (x == 8 && y == 10) || (x == 5 && y == 4) ? new Color(.52f, .93f, 1f) : Color.clear;
        }, FilterMode.Point);

        /// <summary>A koi seen from above, nose to the right (+x); 0.6 units long.</summary>
        public static Sprite Koi => koi != null ? koi : koi = Make(40, 16, 66f, (u, v) =>
        {
            float x = u, y = (v - 0.5f) * 2f;
            // body: a fat teardrop from the tail (x 0.18) to the nose (x 0.95)
            float t = Mathf.InverseLerp(0.18f, 0.95f, x);
            float half = t <= 0f || t >= 1f ? 0f : Mathf.Sin(Mathf.Pow(t, 0.8f) * Mathf.PI) * 0.62f;
            bool body = Mathf.Abs(y) < half;
            // tail fan
            float tailT = Mathf.InverseLerp(0.2f, 0.0f, x);
            bool tail = tailT > 0f && tailT < 1f && Mathf.Abs(y) < 0.15f + tailT * 0.75f;
            if (!body && !tail)
                return Color.clear;
            Color orange = new Color(0.98f, 0.45f, 0.12f), white = new Color(0.97f, 0.95f, 0.9f);
            // white patches
            bool patch = (Mathf.Sin(x * 23f + 1.3f) + Mathf.Cos(y * 3f)) > 1.15f;
            Color c = tail ? new Color(1f, 0.62f, 0.32f, 0.8f) : patch ? white : orange;
            if (body && x > 0.86f)
                c = Color.Lerp(c, white, 0.5f);
            return c;
        });

        internal static Sprite Staff => staff ? staff : staff = Make(33,68,25,(u,v) =>
        {
            int x=(int)(u*33)-16, d=Mathf.Abs(x), y=(int)(v*68);
            Color rim=new Color32(46,30,46,255), brass=new Color32(205,121,49,255);
            Color pearl=new Color32(255,236,157,255), wood=new Color32(114,54,42,255);
            if (y<8 && d<=6-y/3)
                return y%3==0 || d==6-y/3 ? rim : y==5 ? brass : y%3==2 ? new Color32(185,195,201,255) : new Color32(89,95,122,255);
            if (d+Mathf.Abs(y-64)<4) return d+Mathf.Abs(y-64)==3 ? rim : y>64 ? pearl : brass;
            if (d>=12 && d<16 && y>=57 && y<=62) return d==12 || y==57 ? rim : y==62 ? pearl : brass;
            if (y>=58 && y<=61 && d<=12) return y==61 || y==58 ? rim : y==60 ? pearl : brass;
            if (d>1 || y>62) return Color.clear;
            if (y==9 || y==13 || y==23) return brass;
            return x==1 ? rim : x==0 ? brass : wood;
        },FilterMode.Point);

        // One nine-column emblem for each school, plus an unmarked seal for tasks and hidden schools.
        private static readonly int[][] Crests =
        {
            new[]{16,56,56,56,56,56,56,186,254,16,16,56},
            new[]{16,56,84,254,0,511,325,170,130,124,68,198},
            new[]{16,186,124,238,325,273,325,238,124,186,16,0},
            new[]{0,30,252,252,30,16,16,56,511,254,56,124},
            new[]{0,108,108,0,387,403,56,124,254,238,68,0},
            new[]{60,112,224,194,199,194,192,224,113,62,12,0},
            new[]{16,254,130,186,146,186,130,254,16,84,56,16},
            new[]{16,56,254,387,403,403,403,403,198,108,56,16},
            new[]{16,56,108,198,403,313,403,198,108,56,16,0}
        };

        internal static Sprite Banner(int school,Color tint)
        {
            int[] glyph=Crests[school<0?8:school];
            return Make(25,43,25,(u,v) =>
            {
                int x=(int)(u*25)-12, d=Mathf.Abs(x), y=42-(int)(v*43);
                Color dark=new Color32(26,26,43,255), gold=new Color32(255,201,101,255);
                int edge=32+Mathf.Min(d,20-d)-y;
                if (d>11 || edge<0) return Color.clear;
                if (edge==0 || d==11 || y==0) return dark;
                if (edge==1 || d==10 || y==2 || y==5) return gold;
                if (y<5) return x%5==0 ? dark : tint;
                if (y>=12 && y<24 && d<=4 && (glyph[y-12] & (1<<(x+4)))!=0)
                    return y<17 ? new Color32(255,249,206,255) : gold;
                if (d==8 || edge==3 || d+Mathf.Abs(18-y)==8 || d+Mathf.Abs(y-29)<=1) return tint;
                return Color.Lerp(dark,tint,(x+16)%7<2?.36f:.23f);
            },FilterMode.Point);
        }

        public static Sprite Firefly => firefly ? firefly : firefly = Make(10,10,10,(u,v) =>
        {
            float d = Mathf.Abs(u-.5f)+Mathf.Abs(v-.5f);
            return new Color(1,1,1,d<.21f?1:d<.41f?.47f:d<.58f?.14f:0);
        },FilterMode.Point);

        public static Sprite SmokePixel => smokePixel ? smokePixel : smokePixel = Make(16,16,16,(u,v) =>
        {
            float d = Vector2.Distance(new Vector2(u,v),new Vector2(.47f,.48f));
            if (d>.46f) return Color.clear;
            return new Color(1,1,1,d<.2f?.95f:d<.31f?.68f:d<.39f?.39f:.17f);
        },FilterMode.Point);

        public static Sprite FlagSeal => seal ? seal : seal = Make(40,40,40,(u,v) =>
        {
            float x = Mathf.Abs(u-.5f), y = Mathf.Abs(v-.5f);
            float d = Mathf.Sqrt(x*x+y*y);
            if (d>.46f && d<.49f || d>.33f && d<.36f) return Color.white;
            if (d>.35f && d<.45f && (x<.035f || y<.035f || Mathf.Abs(x-y)<.035f))
                return new Color(1,.89f,.57f);
            return Color.clear;
        },FilterMode.Point);

        // Side view. The near wing folds into the downstroke a beat after the far wing.
        internal static Sprite Crane(int frame)
        {
            cranes ??= new Sprite[8];
            if (cranes[frame]) return cranes[frame];
            float phase = frame * Mathf.PI / 4;
            return cranes[frame] = Make(25,23,29,(u,v) =>
            {
                int x=(int)(u*25), y=(int)(v*23)-11;
                Color dark=new Color32(32,40,64,255), pearl=new Color32(250,245,218,255);
                Color grey=new Color32(157,188,194,255);
                Color WingPixel(int root,float a,Color col)
                {
                    int reach=root-x;
                    if (reach<0 || reach>10) return Color.clear;
                    int dy=y-Mathf.RoundToInt(Mathf.Cos(a)*reach+Mathf.Sin(reach*.35f)*2);
                    int width=reach<2 ? 2 : reach<6 ? 3 : reach<9 ? 2 : 1;
                    if (dy>0 || dy< -width || (dy== -width && reach%2==0)) return Color.clear;
                    return reach>6 || dy== -width ? dark : col;
                }
                var wing=WingPixel(13,phase,pearl);
                if (wing.a>0) return wing;
                if (x>=21 && y==2) return new Color32(237,155,64,255);
                if (x>=18 && x<=20 && y==3) return new Color32(206,70,49,255);
                if (x>=13 && x<=20 && (y==1 || y==2)) return x==20 && y==2 ? dark : pearl;
                if (x>=5 && x<=15 && y>=-1 && y<=1) return y<0 ? grey : pearl;
                if (x<6 && (y==0 || y== -2)) return dark;
                return WingPixel(15,phase+.9f,grey);
            },FilterMode.Point);
        }

        /// <summary>Two frames of a bird with its wings up and down; 0.4 units across.</summary>
        public static Sprite[] Bird => bird != null ? bird : bird = new[]
        {
            Make(24, 12, 60f, (u, v) => Wing(u, v, 0.35f)),
            Make(24, 12, 60f, (u, v) => Wing(u, v, -0.25f)),
        };

        /// <summary>Thin vertical streak, bright in the middle; 0.08 x 0.6 units.</summary>
        public static Sprite Streak => streak != null ? streak : streak = Make(4, 32, 53f, (u, v) =>
        {
            float a = Mathf.Sin(v * Mathf.PI) * (1f - Mathf.Abs(u - 0.5f) * 1.6f);
            return new Color(1f, 1f, 1f, Mathf.Clamp01(a));
        });

        /// <summary>A strand of silk hanging down, fading out at its upper end; 0.06 x 1 units.</summary>
        public static Sprite Thread => thread != null ? thread : thread = Make(2, 32, 32f, (u, v) =>
            new Color(0.93f, 0.95f, 0.9f, Mathf.Clamp01((1f - v) * 3.5f)));

        private static Color Wing(float u, float v, float lift)
        {
            // a flat V: two arcs from the body in the middle out to the wing tips
            float x = (u - 0.5f) * 2f;
            float centre = 0.45f + lift * Mathf.Abs(x) - 0.25f * x * x;
            float thickness = 0.16f * (1f - Mathf.Abs(x) * 0.7f) + (Mathf.Abs(x) < 0.12f ? 0.1f : 0f);
            float d = Mathf.Abs(v - centre);
            return d < thickness ? new Color(1f, 1f, 1f, 1f) : Color.clear;
        }

        private static float Band(float r, float inner, float outer, float soft)
        {
            return Mathf.Clamp01((r - inner) / soft + 1f) * Mathf.Clamp01((outer - r) / soft + 1f);
        }

        private static Sprite Make(int w, int h, float ppu, System.Func<float, float, Color> paint,
            FilterMode filter = FilterMode.Bilinear)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = filter };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = paint((x + 0.5f) / w, (y + 0.5f) / h);
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu);
        }
    }
}
