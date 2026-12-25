using PhamNhanVanDao.SkillTrial;
using UnityEngine;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.World
{
    // The icon, the moving weapon, the portrait and the ultimate share the same 4 x 4 sheet.
    internal static class ScrollWeapon
    {
        internal const int Id=WeaponForm.ScrollId;
        internal const string Source="weapon-scroll";
        static Texture2D atlas;
        internal static Texture2D Atlas => atlas ? atlas : atlas=Resources.Load<Texture2D>("SkillTrial/PixelFX/"+HeavenScroll.Roll);
        static readonly Sprite[] pages=new Sprite[16], seals=new Sprite[9], strokes=new Sprite[16], quill=new Sprite[1];
        internal static Rect UV(int cell) => TrialVisuals.Tile(cell,new Vector2Int(4,4));
        internal static int Cell(float time) => FloorToInt(Repeat(time*.85f,1)*16);

        static Sprite Tile(Sprite[] cache,string name,int n,int index)
        {
            if(cache[index]) return cache[index];
            var tex=name==HeavenScroll.Roll ? Atlas : Resources.Load<Texture2D>("SkillTrial/PixelFX/"+name);
            int w=tex.width/n,h=tex.height/n;
            var rect=new Rect(index%n*w,(n-1-index/n)*h,w,h);
            var sprite=Sprite.Create(tex,rect,new Vector2(.5f,.5f),w,0,SpriteMeshType.FullRect);
            sprite.name=name+" "+index;
            sprite.hideFlags=HideFlags.HideAndDontSave;
            return cache[index]=sprite;
        }

        internal static Sprite Page(int index) => Tile(pages,HeavenScroll.Roll,4,index);
        internal static (string key,int grid,int cell,float width) Stroke(int move,float travel) => move switch
        {
            1 => ("ScriptureSigns",3,1,1.04f+.20f*Sin(PI*travel)),
            2 => ("ScriptureBrush",4,Clamp((int)(travel*16),0,15),2.08f),
            _ => ("ScriptureQuill",1,0,1.13f)
        };
        internal static Sprite Shot(int move,float travel)
        {
            var fx=Stroke(move,travel);
            return Tile(move==1?seals:move==2?strokes:quill,fx.key,fx.grid,fx.cell);
        }

        // The page dips when the seal separates and settles back beside the wrist.
        internal static float Pulse(float offset) => SmoothStep(1,0,Abs(offset)/.23f);
        internal static float Tilt(float time,float pulse) => 3.5f*Sin(time*3.8f)-8*pulse;
        internal static float Hover(float time,float pulse) => .055f*Sin(time*4.1f)+.13f*pulse;
        internal static Vector2 Offset(float side,float pulse,float time) =>
            new Vector2(side*(.94f+.09f*pulse),.65f+Hover(time,pulse));
        internal static float Width(float pulse) => 1.56f+.3f*pulse;

        // The book follows the wrist through the wind-up, release and rebound.
        // Phase zero is the separation frame in both the arena and the world.
        internal static (Vector2 offset,float angle) Gesture(float side,int move,float phase,float time)
        {
            float fire=Pulse(phase);
            float wind=SmoothStep(1,0,Abs(phase+.16f)/.18f);
            float follow=SmoothStep(1,0,Abs(phase-.21f)/.31f);
            float x=-.19f*wind+.21f*fire-.10f*follow;
            float y=move switch
            {
                1 => -.22f*wind+.18f*fire+.26f*follow,
                2 => .35f*wind+.27f*fire-.21f*follow,
                _ => .07f*wind-.09f*follow
            };
            float tilt=move switch
            {
                1 => -11*wind+23*fire+9*follow,
                2 => 21*wind-10*fire-16*follow,
                _ => 9*wind-4*follow
            };
            return (Offset(side,fire,time)+new Vector2(side*x,y),side*(Tilt(time,fire)+tilt));
        }

        internal static (Vector2 point,float angle) Flight(int move,float f,Vector2 start,Vector2 end)
        {
            Vector2 path=end-start;
            float d=path.magnitude;
            float arc=move==1 ? Min(.53f,d*.17f) : move==2 ? Min(.87f,d*.28f) : 0;
            float bend=move==2 ? 4*f*(1-f) : Sin(PI*f);
            float slope=move==2 ? 4-8*f : PI*Cos(PI*f);
            Vector2 point=start+path*f+Vector2.up*(arc*bend);
            if(move==1) return (point,Sign(path.x)*(24*Sin(PI*2*f)-12*(1-f)));
            Vector2 tangent=path+Vector2.up*(arc*slope);
            point-=tangent.normalized*(Min(Stroke(move,f).width*.43f,d*.40f)*f);
            return (point,Atan2(tangent.y,tangent.x)*Rad2Deg);
        }
    }
}
