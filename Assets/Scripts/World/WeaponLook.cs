using UnityEngine;
using PhamNhanVanDao.Player;
using PhamNhanVanDao.SkillTrial;
using static PhamNhanVanDao.Player.BattlePose;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.World
{
    // A pose is expressed relative to the natural hand socket. Both views sample the
    // same preparation, release and recovery, even when the game clock is paused.
    internal sealed class WeaponLook
    {
        internal readonly int Key, Palm, PreviewHeight;
        internal readonly float Height, Rest, WidthScale;
        internal readonly WeaponForm Form;
        internal readonly Color Tint;
        internal readonly Texture2D Icon, Held;
        internal readonly Sprite Model, Flight;
        static Material pointMaterial;
        internal static Material PixelMaterial => pointMaterial ? pointMaterial :
            pointMaterial=new Material(Resources.Load<Shader>("SkillTrial/WeaponPixel")) { hideFlags=HideFlags.HideAndDontSave };
        readonly float wind, impact, finish;
        static readonly WeaponLook[] cache = new WeaponLook[Player.HeroBag.Models.Length + TreasureCatalog.Weapons.Length];
        internal static WeaponLook Get(int key)
        {
            ref var look=ref cache[key+Player.HeroBag.Models.Length-1];
            if(look==null || !look.Model || !look.Icon) look=Create(key);
            return look;
        }
        internal static int FromSlot(int slot) => slot<4 ? -slot : slot-3;

        // Key, height on the 259 px portrait, rest, preparation, release, recovery,
        // then optional extra width for narrow artwork at the map's pixel density.
        static WeaponLook Create(int k) => k switch
        {
            -3 => new(k,182,30,123,0,-55,1.19f),
            -2 => new(k,178,47,-44,0,84,1.36f),
            -1 => new(k,178,58,108,0,-22,1.12f),
             0 => new(k,180,54,103,0,-61,1.36f),
             1 => new(k,154,56,81,0,-31,1.13f),
             2 => new(k,158,55,126,0,-49),
             3 => new(k,152,40,90,0,-70,1.09f),
             4 => new(k,160,43,116,0,-84),
             5 => new(k,178,57,24,0,19),
             6 => new(k,93,53,6,15,37),
             7 => new(k,150,64,85,0,-72),
             8 => new(k,118,41,134,6,-37),
             9 => new(k,100,39,24,0,18),
            10 => new(k,165,60,134,0,-39,1.14f),
            11 => new(k,112,32,116,17,-23),
            12 => new(k,80,56,98,0,-20),
            13 => new(k,119,47,11,0,23),
            14 => new(k,81,38,-56,0,56),
            15 => new(k,96,37,39,9,-9),
            16 => new(k,236,57,154,22,-68),
            17 => new(k,120,39,105,4,-54),
            18 => new(k,159,74,114,0,65),
            19 => new(k,91,82,116,77,97),
            20 => new(k,212,52,126,0,-69),
            21 => new(k,166,34,-52,0,109,1.15f),
            22 => new(k,219,56,-89,0,92),
            23 => new(k,172,41,-51,0,86),
            24 => new(k,147,78,118,38,12),
            25 => new(k,58,18,74,0,28),
            26 => new(k,76,110,152,88,54),
            27 => new(k,196,48,131,0,-66),
            28 => new(k,163,58,91,0,-85,1.09f),
            29 => new(k,166,43,145,0,-72,1.09f),
            30 => new(k,160,29,-68,0,70),
            31 => new(k,108,35,9,69,124),
            32 => new(k,146,5,31,14,21),
            33 => new(k,215,49,137,0,-87),
            34 => new(k,86,49,29,0,53),
            35 => new(k,188,46,136,0,-56),
            36 => new(k,79,69,-28,0,78),
            37 => new(k,116,57,82,0,-56),
            ScrollWeapon.Id => new(k,96,0,0,0,0),
            _ => throw new System.ArgumentOutOfRangeException(nameof(k))
        };

        WeaponLook(int key,int preview,float idle,float windup,float release,float follow,float widthScale=1)
        {
            Key=key; PreviewHeight=preview;
            WidthScale=widthScale;
            // Scale against the character, not collision range or the distance to the target.
            Height=preview*.00585f;
            Rest=idle; wind=windup; impact=release; finish=follow;
            Form=WeaponForm.For(key);
            Ornament=MakeOrnament(key);
            Tint=key>0 ? TreasureCatalog.Weapons[key-1].Tint : key switch
            {
                -3 => new Color(.48f,.39f,1), -2 => new Color(.85f,.36f,1),
                -1 => new Color(.21f,.95f,1), _ => new Color(1,.79f,.32f)
            };
            if(key==ScrollWeapon.Id)
            {
                Icon=Held=ScrollWeapon.Atlas;
                Model=ScrollWeapon.Page(0);
                Flight=ScrollWeapon.Shot(0,0);
                return;
            }
            if(key==TwinEmber.Id)
            {
                Palm=TwinEmber.Grip; Icon=TwinEmber.Pair; Held=TwinEmber.Single; Model=TwinEmber.Model;
                return;
            }
            var art=new ArmoryPixels(256,256);
            if(key<=0)
            {
                art.Relic(key);
                Palm=key==-1 ? 39:35;
                Icon=art.Bake("Linh kiem "+key);
            }
            else Icon=art.Catalogue(key,out Palm);
            if(Form.Style is HandStyle.Arrows or HandStyle.Needle)
                Flight=Sprite.Create(art.Bake("Projectile "+key),new Rect(0,0,256,256),
                    new Vector2(.5f,Palm/256f),256,0,SpriteMeshType.FullRect);
            // Keep a roughly one-pixel silhouette against the pale training yard.
            if(Form.Style is HandStyle.Sword or HandStyle.Heavy or HandStyle.Saber or HandStyle.Axe)
                art.Outline(3);
            if(key!=25) art.PalmGap(Palm,RoundToInt(1350f/preview));
            Held=art.Bake("Binh khi "+key);
            Model=Sprite.Create(Held,new Rect(0,0,256,256),new Vector2(.5f,Palm/256f),256,0,SpriteMeshType.FullRect);
            Model.name=Held.name;
        }

        // Small moving details stay beside the silhouette so the original sprite is readable.
        internal Sprite Ornament { get; private set; }
        static Sprite MakeOrnament(int key)
        {
            string[] glyph=key switch
            {
                0 or 10 => new[]{"....+....","....*....","..+.*.+..","...***...","+**###**+","...***...","..+.*.+..","....*....","....+...."},
                -1 or 28 => new[]{"....*....",".+..*..+.","..*.*.*..","...*#*...","***###***","...*#*...","..*.*.*..",".+..*..+.","....*...."},
                -2 or 24 => new[]{"....+....","...*#*...","..*##**..","..*#*.*..",".*#*...*.","..**..*..","..****+..","...**+...","....+...."},
                -3 or 17 => new[]{"......**.",".....**..","....#*...","...##....","..*###*..","....#*...","...#*....","..**.....",".+......."},
                1 or 2 or 18 or 21 => new[]{"......**.","....***..","..**#**..",".**##**..",".*##***..",".*#***...",".***.....","*........","........."},
                7 or 20 or 29 => new[]{".....+...","....**...","...**..+.","..***..*.","..*#****.",".**##***.",".**###**.","..*###*..","...***..."},
                16 or 22 or 30 => new[]{"....+....","....*....","...***...","...***...","..*#***..",".**#****.",".*******.",".+*****+.","...+++..."},
                34 or 36 => new[]{"...*.*...","..*****..","...***...",".**.#.**.","***###***",".**.#.**.","...***...","..*****..","...*.*..."},
                _ => null
            };
            if(glyph==null) return null;
            var t=new Texture2D(9,9,TextureFormat.RGBA32,false)
                {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,name="Linh quang "+key};
            var colors=new Color32[81];
            for(int y=0;y<9;y++)
            for(int x=0;x<9;x++)
                colors[y*9+x]=glyph[8-y][x] switch
                {
                    '#'=>new Color32(255,255,255,255),
                    '*'=>new Color32(255,255,255,210),
                    '+'=>new Color32(255,255,255,111),
                    _=>default
                };
            t.SetPixels32(colors);t.Apply(false,true);
            return Sprite.Create(t,new Rect(0,0,9,9),new Vector2(.5f,.5f),9,0,SpriteMeshType.FullRect);
        }

        internal Vector2 Glimmer(float time,int i,out Color color,out float tilt)
        {
            float t=Repeat(time*(Key switch { 29 or 7=>1.17f, -3=>1.6f, -2=>.43f, _=>.68f })+.43f*i,1);
            float pulse=Sin(PI*t);
            float side=i==0?1:-1;
            color=Color.Lerp(Tint,Color.white,.24f+pulse*.2f);
            color.a=pulse*.96f;
            tilt=Key switch {-1 or 28 or -2=>90*t,1 or 2 or 21 or 18=>side*37+30*t,_=>0};
            return Key switch
            {
                0 or 10=>new Vector2(.22f+t*.73f,side*.037f),
                -3 or 17=>new Vector2(.32f+t*.62f,side*(.068f+.023f*Sin(t*19))),
                29 or 7 or 20=>new Vector2(.56f+i*.25f,.07f+t*.15f),
                16 or 22 or 30=>new Vector2(.75f-i*.32f,-.065f-.12f*t),
                _=>new Vector2(.45f+i*.34f+Cos(t*PI)*.07f,side*(.08f+.067f*t))
            };
        }

        internal float Beat(int hand) => Form.Style==HandStyle.Lash ? .47f :
            Form.Ranged ? SectCombat.FirePhase(hand) : Form.Paired ? SectCombat.TwinPhase(hand) : .4f;

        // Signed phase, zero at contact. Negative angles are intentional reverse arcs.
        internal float Swing(float phase,int hand,int move)
        {
            float side=hand==0?1:-1;
            bool melee=!Form.Ranged && Form.Style!=HandStyle.Lash;
            float arc=melee ? move==1 ? -.81f : move==2 ? .21f : 1 : 1;
            float a=wind*side*arc, b=impact*side, c=finish*side*arc;
            float rest=hand==0?Rest:180-Rest;
            if(Form.Style==HandStyle.Gloves && hand==1) {a=108;b=0;c=40;}
            if(phase<-.17f) return LerpAngle(rest,a,SmoothStep(0,1,(phase+.34f)/.17f));
            if(phase<0) return Lerp(a,b,SmoothStep(0,1,1+phase/.17f));
            if(phase<.16f) return Lerp(b,c,SmoothStep(0,1,phase/.16f));
            return LerpAngle(c,rest,SmoothStep(0,1,(phase-.16f)/.22f));
        }

        // The swing and the body share a clock. The two hands strike at different
        // times, and a ranged pose releases at the origin, not on projectile arrival.
        internal static BattlePose BasicPose(HandStyle style,float t,int move)
        {
            if(t<=0 || t>=.88f) return Ready;
            return style switch
            {
                HandStyle.Twin or HandStyle.Gloves =>
                    t<SectCombat.TwinPhase(0)-.1f ? (move==1 ? Low : High) :
                    t<SectCombat.TwinPhase(1)-.1f ? Strike : t<.68f ? Lunge :
                    style==HandStyle.Gloves ? Strike : move==1 ? High : Low,
                HandStyle.Arrows => t<SectCombat.FirePhase(0)-.08f ? High :
                    t<SectCombat.FirePhase(1)-.05f ? Strike : t<.62f ? Lunge : Strike,
                HandStyle.Lash => t<.30f ? High : t<.41f ? Strike : t<.59f ? Lunge : Low,
                HandStyle.Scroll when move==1 => t<.24f ? Low : t<.39f ? Strike : t<.72f ? High : Ready,
                HandStyle.Scroll when move==2 => t<.27f ? High : t<.43f ? Lunge : t<.76f ? Low : Ready,
                HandStyle.Scroll => t<.23f ? High : t<.51f ? Strike : Ready,
                HandStyle.Banner => t<.27f ? High : t<.55f ? Strike : Low,
                HandStyle.Fan => t<.25f ? (move==1 ? Low : High) : t<.48f ? Strike : move==1 ? High : Low,
                HandStyle.Needle => t<.24f ? High : t<.44f ? Lunge : t<.65f ? Strike : Ready,
                HandStyle.Shot => t<.11f ? Ready : t<.29f ? Strike : t<.49f ? Lunge : t<.72f ? Strike : Ready,
                HandStyle.Lyre => t<.28f ? Ready : t<.48f ? Strike : t<.62f ? Ready : Strike,
                HandStyle.Censer => t<.23f ? Strike : t<.56f ? High : Strike,
                HandStyle.Chime => t<.28f ? High : t<.51f ? Strike : t<.69f ? High : Ready,
                HandStyle.Heavy or HandStyle.Axe when move==1 => t<.30f ? Low : t<.53f ? Strike : High,
                HandStyle.Heavy or HandStyle.Axe => t<.31f ? High : t<.46f ? Strike : t<.77f ? Low : Ready,
                HandStyle.Pole when move==0 => t<.23f ? High : t<.57f ? Strike : Low,
                HandStyle.Pole => t<.31f ? Strike : t<.60f ? Lunge : Strike,
                HandStyle.Saber when move==2 => t<.29f ? High : t<.48f ? Lunge : Low,
                _ when move==2 => t<.19f ? High : t<.31f ? Strike : t<.62f ? Lunge : Strike,
                _ when move==1 => t<.27f ? Low : t<.54f ? Strike : High,
                _ => t<.26f ? High : t<.53f ? Strike : Low
            };
        }

        internal static BattlePose PoseFor(SectCombat c)
        {
            if(!c.Active || c.Myriad) return Ready;
            if(!c.Casting) return BasicPose(c.Form.Style,c.Phase,c.Move);

            float frame=c.Frame;
            if(frame<.65f || frame>=13.6f) return Ready;
            if(c.Skill.id==HeavenScroll.Id)
            {
                if(c.Age<.3f) return frame<6 ? Ready : Low;
                if(c.Age>=.46f && c.Age<=.98f) return Strike;
                if(c.Age>1.4f && c.Age<1.69f || c.Age>HeavenScroll.Impact-.10f && c.Age<HeavenScroll.Impact-.01f) return Lunge;
                return frame<5.9f ? High : frame<9.8f ? Strike : frame<12.6f ? Low : Ready;
            }
            if(c.Manifesting) return frame<6.8f ? High : frame<8.9f ? Strike : Low;
            if(c.IsDash) return frame<5 ? Low : frame<11 ? Lunge : Strike;
            float elapsed=c.Age-c.Release;
            if(c.Skill.mode=="Combo" && elapsed>=-.06f && elapsed<.53f)
                return elapsed<.09f ? Strike : elapsed<.16f ? Low : elapsed<.30f ? Strike :
                    elapsed<.38f ? High : Lunge;
            if(c.PairGap>0 && elapsed>=-.05f && elapsed<c.PairGap+.10f)
                return elapsed<c.PairGap*.5f ? Strike : Lunge;

            // Read the authored wrist height, extension and stance at the three
            // key poses. Holding the sampled pose prevents flicker during hit stop.
            if(frame>=6.6f && frame<9.7f)
            {
                if(c.SelfCast) return c.Pose(5)<-24 ? High : Strike;
                if(c.HandLaunch) return BasicPose(c.Form.Style,SectCombat.FirePhase(0),0);
                return c.Pose(4)>=17 || c.Skill.mode=="Assassin" ? Lunge : Strike;
            }
            bool windup=frame<6.6f;
            var motion=SectArts.Motion[c.Skill.id];
            float stop=windup ? 4 : 11;
            if(motion.Sample(5,stop)<-26 || motion.Sample(6,stop)<-95) return High;
            if(motion.Sample(1,stop)>=6) return Low;
            if(motion.Sample(4,stop)>=15) return Strike;
            return windup ? High : c.SelfCast ? Ready : Low;
        }

        internal static float Lean(HandStyle style,float t,int move)
        {
            float center=style==HandStyle.Lash?.47f:.4f;
            float wind=Sin(PI*Clamp01(t/(center-.04f)));
            float drive=SmoothStep(1,0,Abs(t-center)/.23f);
            float back=SmoothStep(1,0,Abs(t-.61f)/.19f);
            return style switch
            {
                HandStyle.Twin=>13*drive-9*wind-7*back,
                HandStyle.Arrows=>8*drive-9*wind+11*back,
                HandStyle.Gloves=>17*drive-10*wind+14*back,
                HandStyle.Lash=>19*drive-14*wind+4*back,
                HandStyle.Shot=>-9*wind-6*drive+4*back,
                HandStyle.Lyre=>3*drive*Sin(t*39),
                HandStyle.Scroll=>(move==2?13:7)*drive-7*wind+3*back,
                HandStyle.Censer=>-8*drive+5*back,
                HandStyle.Chime=>-6*wind+3*drive,
                HandStyle.Heavy=>22*drive-14*wind+11*back,
                HandStyle.Axe=>17*drive-12*wind+7*back,
                HandStyle.Pole=>21*drive-9*wind,
                HandStyle.Banner=>16*drive-15*wind-3*back,
                HandStyle.Fan=>7*drive-7*wind+5*back,
                HandStyle.Saber=>18*drive-8*wind+3*back,
                HandStyle.Needle=>13*drive-5*wind,
                _=>move==1 ? 10*wind-6*drive : move==2 ? 23*drive-12*wind : 14*drive-8*wind
            };
        }

        internal Vector2 Flex(float phase)
        {
            float windup=SmoothStep(1,0,Abs(phase+.15f)/.17f);
            float release=SmoothStep(1,0,Abs(phase)/.14f);
            return Form.Style switch
            {
                HandStyle.Fan => new(1-.77f*windup,1),
                HandStyle.Shot => new(1-.12f*windup,1+.25f*windup),
                HandStyle.Gloves => Vector2.one*(1+.29f*release),
                HandStyle.Banner => new(1-.64f*windup,1),
                HandStyle.Pole when Key==5 => new(1,1-.18f*windup+.04f*release),
                _ => Vector2.one
            };
        }
    }
}
