using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.SkillTrial
{
    internal sealed partial class TrialSwordFx
    {
        private struct Art
        {
            public TrialSkill Skill;
            public Vector2 From, To;
            public float Radius, At, End;
            public string Beast;
        }

        private readonly List<Art> arts = new();
        private Art field, marker, inscription;
        private Vector2 owner;
        public Vector2? Disc { get; set; }
        private static readonly Color Jade = new(.16f,1,.72f);
        private static readonly Color Flame = new(1,.23f,.06f);
        private static readonly Color Violet = new(.66f,.42f,1);
        private static readonly Color Ice = new(.23f,.8f,1);
        private static readonly Color Ink = new(.09f,.04f,.19f);
        private static readonly Vector2 Up = Vector2.up;
        private static readonly Vector2 Chest = Vector2.up * 58;
        private const float Turn = PI * 2;

        public void InvokeArt(TrialSkill skill, Vector2 from, Vector2 to, float radius, float at, string beast = null)
        {
            float life = skill.kind switch
            {
                "beam" => .57f, "redirect" => .42f, "chain" or "detonate" => .93f,
                "link" or "veil_ring" or "deflect" => skill.duration,
                "shield" or "stance" or "shell" or "flame_aura" => 2.1f,
                _ => 1.26f
            };
            arts.Add(new Art { Skill = skill, From = from, To = to, Radius = radius, At = at, End = at + life, Beast = beast });
            if (arts.Count > 5) arts.RemoveAt(0);
        }

        // Keep the visual footprint tied to the live gameplay object, including consumption and expiry.
        public void Field(TrialSkill zone, Vector2 centre, float radius, float placed, float until,
            TrialSkill mark, Vector2 point, float expires, TrialSkill rune, Vector2 target, float runeEnd, Vector2 player, Vector2 markSource, Vector2 runeSource)
        {
            owner = player;
            field = new Art { Skill = zone, To = centre, Radius = radius, At = placed, End = until };
            marker = new Art { Skill = mark, From = markSource, To = point, Radius = 64, At = expires - (mark?.duration ?? 0), End = expires };
            inscription = new Art { Skill = rune, From = runeSource, To = target, Radius = 50, At = runeEnd - (rune?.duration ?? 0), End = runeEnd };
        }

        private void DrawSchools(VertexHelper m)
        {
            DrawArt(m, field);
            DrawArt(m, marker);
            DrawArt(m, inscription);
            for (int i = arts.Count - 1; i >= 0; --i)
            {
                if (now >= arts[i].End) arts.RemoveAt(i);
                else DrawArt(m, arts[i]);
            }
            if (Disc.HasValue) Wheel(m, Disc.Value, 40, now * 12, 1);
        }

        private void DrawArt(VertexHelper m, Art e)
        {
            if (e.Skill == null || now < e.At || now >= e.End || m.currentVertCount > 35000) return;
            float s = now - e.At;
            float a = Clamp01(s * 7) * Clamp01((e.End - now) * 3.2f);
            float r = e.Radius * (1 - Pow(1 - Clamp01(s * 3.2f), 3));
            if(e.Skill.id is "CP16-2" or "CP18-1" or "CP19-1" or "CP19-2" or "CP31-2" or "CP38-2" or "CP42-1" or "CP44-2") return;
            if(e.Skill.id is "CP36-1" or "CP36-2" or "CP38-1" or "CP39-2" or "CP41-1" or "CP45-1") a*=.41f;
            if(e.Skill.id=="CP07-2") Pulse(m,e.To+Up*(76+9*Sin(s*5)),21,Amber,a);
            if(e.Skill.id=="CP07-1") Ring(m,e.To,95,39,Violet,a,s);
            switch (e.Skill.group)
            {
                case "alchemy": Bloom(m,e,s,r,a); break;
                case "formation": ArraySeal(m,e,s,r,a); break;
                case "forge": Forge(m,e,s,r,a); break;
                case "beast": Beast(m,e,s,r,a); break;
                case "shadow": Mist(m,e,s,a); break;
                case "rune": Script(m,e,s,r,a); break;
                case "guard": Guard(m,e,s,r,a); break;
            }
        }

        private static Vector2 Orbit(float t, float r, float aspect = .48f) => new(Cos(t)*r, Sin(t)*r*aspect);

        private static void Petal(VertexHelper m, Vector2 p, Vector2 axis, float w, Color c, float a)
        {
            Vector2 side = Vector2.Perpendicular(axis.normalized) * w;
            Vector2 mid = p + axis * .48f;
            Quad(m,p,mid+side,p+axis,mid-side,Alpha(c,.1f*a),Alpha(c,a),Alpha(Pearl,.85f*a),Alpha(c,.54f*a));
            Streak(m,p,p+axis,1.4f,Pearl,a);
        }

        private static void Bloom(VertexHelper m, Art e, float s, float r, float a)
        {
            string k = e.Skill.kind;
            bool fire = k is "inferno" or "flame_aura";
            bool pool = e.Skill.mode.EndsWith("Zone");
            bool drop = e.Skill.id == "CP18-1";
            Color c = fire ? Flame : drop || k is "transfer" or "delay" ? Ice : Jade;
            Vector2 p = e.To;
            if (!pool) r = Min(r, k == "heal" ? 90 : 67);
            if (pool) Ring(m,p,r,.48f*r,c,a*.74f,s);
            Fan(m,p,new Vector2(r*1.18f,r*.61f),Alpha(c,.22f*a));
            if (!fire)
            {
                for (int i=0;i<12;i++)
                {
                    float angle = i*Turn/12 + s*.47f;
                    Vector2 leaf = Orbit(angle,r*.78f) + Up * (10 + 9*Sin(angle*3+s*4));
                    Petal(m,p,leaf,r*.11f,i%2==0?c:new Color(.78f,1,.51f),a*.64f);
                }
            }
            int count = fire ? 44 : 29;
            for (int i=0;i<count;i++)
            {
                float u = Repeat(s*(fire ? 1.63f : .82f)+i*.618f,1);
                float angle = i*2.4f + s*(k == "transfer" ? -2.6f : 1.33f);
                Vector2 basePoint = p+Orbit(angle,r*(.38f+.53f*Repeat(i*.324f,1))*(k=="transfer"?1-u:1));
                float glow = Sin(u*PI)*a;
                Vector2 tip = basePoint + Up*(drop ? 142*(1-u) : u*(fire?82:126));
                if (fire)
                {
                    Vector2 flick = new(17*Sin(7*u+i),19+40*glow);
                    Fan(m,tip,new Vector2(25,50),Alpha(Flame,.40f*glow));
                    Vector2 prev=tip;
                    for(int n=1;n<=7;n++)
                    {
                        float t=n/7f;
                        Vector2 next=tip+flick*t+Vector2.right*(10*Sin(6*t+i+s*6)*Sin(t*PI));
                        Streak(m,prev,next,(1-t)*14+2,Color.Lerp(Amber,Flame,t),glow);
                        prev=next;
                    }
                    Fan(m,prev+Up*10,Vector2.one*3,Alpha(Amber,glow));
                }
                else
                {
                    Vector2 drift = Unit(angle+u*2)*13 + Up*(drop?-16:7);
                    Petal(m,tip,drift,4,c,glow);
                    Fan(m,tip,new Vector2(12,14),Alpha(c,glow*.5f));
                }
            }
            if (k is "shield" or "delay") Dome(m,p,Min(83,r),s,c,a);
        }

        private static void Bolt(VertexHelper m, Vector2 p, Vector2 end, Color c, float s, float a)
        {
            Vector2 q = p;
            Vector2 side = Vector2.Perpendicular((end-p).normalized);
            for (int i=1;i<=11;i++)
            {
                Vector2 next = Vector2.Lerp(p,end,i/11f) + side * (i==11?0:Sin(i*31.8f+Floor(s*19)*8+i*i)*15);
                Beam(m,q,next,c,9,a);
                if (i%4==0) Streak(m,next,next+side*28+Up*24,2,c,.8f*a);
                q = next;
            }
        }

        private static void Flag(VertexHelper m, Vector2 p, float t, Color c, float a)
        {
            Vector2 top = p + Up*98;
            Beam(m,p,top,Amber,4,a);
            Petal(m,top-Up*4,Up*22,5,Amber,a);
            Vector2 prev = top;
            for (int i=1;i<=9;i++)
            {
                Vector2 next = top + new Vector2(5*i,Sin(t*6-i*.56f)*6);
                float h = 34-Max(0,i-6)*5;
                Quad(m,prev,prev-Up*(h+(i>6?5:0)),next-Up*h,next,Alpha(c,a),Alpha(Ink,.88f*a),Alpha(Ink,.88f*a),Alpha(c,a));
                Streak(m,prev,next,2,Amber,a);
                prev = next;
            }
            Petal(m,top + new Vector2(19,-25),Up*18,6,Amber,a);
        }

        private static void ArraySeal(VertexHelper m, Art e, float s, float r, float a)
        {
            string k = e.Skill.kind;
            Vector2 p = e.To;
            bool water = k=="water";
            Color c = water ? Ice : k is "invert" or "seal" ? Flame : Violet;
            if (k=="swap")
            {
                Bolt(m,e.From+Chest,p+Chest,c,s,a);
                r = Min(76,r);
            }
            if (k=="detonate")
            {
                for (int i=-1;i<=1;i++)
                    Bolt(m,p+new Vector2(i*122,290),p+Orbit(i*2,36),Ice,s+i,a*Abs(Sin(17*s+i)));
                Fan(m,p,new Vector2(154,129),Alpha(Ice,.67f*a));
            }
            Ring(m,p,r,.48f*r,c,a,s);
            Ring(m,p,r*.74f,.355f*r,water?Pearl:Amber,a*.67f,-s);
            for (int i=0;i<8;i++)
            {
                float angle = i*PI/4+s*(k=="invert"?-1.2f:.3f);
                Vector2 edge = p+Orbit(angle,r*.74f);
                Streak(m,edge,p+Orbit(angle+PI*.75f,r*.74f),2,c,a*.79f);
                for(int j=0;j<3;j++)
                {
                    Vector2 d = Orbit(angle+PI*.5f,r*.089f);
                    Vector2 mid = p+Orbit(angle,r*(.8f+.064f*j));
                    if ((i & (1<<j))==0) Streak(m,mid-d,mid+d,3,Amber,a);
                    else for(int side=-1;side<=1;side+=2)
                        Streak(m,mid+d*side*.22f,mid+d*side,3,Amber,a);
                }
                if ((k=="flag" && i%2==0) || (k=="anchor" && i==0))
                    Flag(m,k=="anchor"?p:p+Orbit(i*PI/4+.62f,r*.88f),s+i,c,a);
                if (k is "wall" or "fortress" or "seal")
                {
                    Vector2 far = p+Orbit(angle+PI/4,r*.74f);
                    float h = k=="wall"?105:58;
                    Quad(m,edge,far,far+Up*h,edge+Up*h,Alpha(c,.37f*a),Alpha(c,.37f*a),Alpha(c,.04f*a),Alpha(c,.04f*a));
                    Beam(m,edge,edge+Up*h,c,5,a);
                    Streak(m,edge+Up*h,far+Up*h,2,c,a);
                }
            }
            if (water)
                for(int j=0;j<3;j++)
                    Ribbon(m,p,r*.87f,4*s+j*Turn/3,Ice,1.8f,52,a);
        }

        private static void Ribbon(VertexHelper m, Vector2 p, float r, float angle, Color c, float arc, float rise, float a)
        {
            Vector2 prev = p+Orbit(angle,r);
            for(int i=1;i<=20;i++)
            {
                float t=i/20f;
                Vector2 next=p+Orbit(angle+t*arc,r)+Up*(t*rise);
                Streak(m,prev,next,1+8*t,c,a*t);
                Streak(m,prev,next,1.4f,Pearl,a*t);
                prev=next;
            }
        }
        private static void Wheel(VertexHelper m, Vector2 p, float r, float rot, float a)
        {
            Fan(m,p,Vector2.one*r*1.65f,Alpha(Amber,.37f*a));
            for (int i=0;i<12;i++)
            {
                float t = rot + i*PI/6;
                Vector2 v = p+Unit(t)*r;
                Vector2 next = p+Unit(t+PI/6)*r;
                Quad(m,v,next,p+Unit(t+.35f)*r*.61f,p+Unit(t)*r*.61f,
                    Alpha(Amber,a),Alpha(Pearl,a),Alpha(Ink,a),Alpha(Flame,a));
                Streak(m,v,next,3,Amber,a);
                if (i%2==0) Petal(m,v,Unit(t+1.26f)*r*.78f,r*.16f,Amber,a);
            }
        }

        private static void Forge(VertexHelper m, Art e, float s, float r, float a)
        {
            string k = e.Skill.kind;
            Vector2 p = e.To+Chest;
            if (k is "beam" or "redirect")
            {
                Vector2 to = Vector2.Lerp(e.From+Chest,p,Clamp01((s-.13f)*6));
                Beam(m,e.From+Chest,to,Amber,17,a);
                Bolt(m,e.From+Chest,to,Ice,s,.85f*a);
                Wheel(m,to,25,s*18,a);
                return;
            }
            if (k=="cauldron")
            {
                p += new Vector2(-76,10+Sin(s*4)*6);
                Color bronze = Alpha(new Color(.42f,.2f,.09f),a);
                for(int i=-1;i<=1;i++)
                {
                    Vector2 foot = p + new Vector2(26*i,-29);
                    Beam(m,foot,foot+new Vector2(i*6,-19),Amber,5,a);
                }
                for(int i=-1;i<=1;i+=2)
                {
                    Vector2 side = Vector2.right*i;
                    Quad(m,p-Up*32,p+side*33-Up*26,p+side*46+Up*18,p+Up*20,bronze,Alpha(Ink,a),Alpha(Amber,a),bronze);
                    Beam(m,p+side*38+Up*13,p+side*54+Up*42,Amber,5,a);
                    Beam(m,p+side*54+Up*42,p+side*28+Up*37,Amber,4,a);
                }
                Ring(m,p+Up*19,47,10,Amber,a,0);
                Fan(m,p+Up*24,new Vector2(64,42),Alpha(Ice,.8f*a));
                for(int i=0;i<3;i++)
                {
                    Vector2 d=p+Up*63+Orbit(2*s+i*Turn/3,58);
                    if(s>=(i+1)*2) Bolt(m,p+Up*19,d,Ice,s,a);
                    Petal(m,d-Up*11,Up*22,9,s>=(i+1)*2?Ice:Amber,a);
                }
                return;
            }
            if (k is "chain" or "burst")
            {
                for(int i=0;i<7;i++)
                {
                    Vector2 v=Orbit(i*Turn/7,r,.76f);
                    if(k=="chain") Bolt(m,p+v,p,Ice,s+i,a);
                    else Petal(m,p+v*.32f,v*.75f,13,Amber,a);
                }
            }
            else
            {
                int count=k=="modes"?2:k=="sigil"?1:3;
                for (int i=0;i<count;i++)
                {
                    Vector2 offset = Orbit(i*Turn/count+s*4, k=="recall"?110*Max(0,1-s):68,.77f);
                    Wheel(m,p+offset,count==1?34:20,s*6,a);
                    if(k=="sigil") Bolt(m,p,p+offset,Ice,s,a);
                }
            }
        }

        private static void Beast(VertexHelper m, Art e, float s, float r, float a)
        {
            Vector2 p=e.To;
            string k=e.Skill.kind;
            if (k=="tracks")
            {
                for(int i=0;i<9;i++)
                {
                    Vector2 mid = Vector2.Lerp(e.From,p,i/8f)+Up*(i%2==0?9:-9);
                    float pulse = a*(.5f+.45f*Sin(7*s-i));
                    Fan(m,mid,new Vector2(10,7),Alpha(Amber,pulse));
                    for (int j=-1;j<=1;j++) Fan(m,mid+new Vector2(8,5*j),Vector2.one*3,Alpha(Pearl,pulse));
                }
                return;
            }
            if (e.Beast=="Tiger" && k!="menagerie")
            {
                if(s<.41f) Ribbon(m,e.From,49,8*s,Amber,3,72,a);
                float cut = Clamp01((s-.30f)*6);
                for(int i=-1;i<=1;i++)
                {
                    Vector2 start = p+Chest+new Vector2(i*19-56,62);
                    Beam(m,start,start+new Vector2(101,-126)*cut,Amber,10,a*Clamp01(1.56f-s*1.7f));
                    if(k=="pincer") Beam(m,start+Vector2.right*93,start+Vector2.right*93+new Vector2(-104,-130)*cut,Flame,8,a);
                }
            }
            else if (e.Beast=="Turtle")
            {
                Dome(m,p,Min(k=="deflect"?156:88,r),s,Jade,a);
                Ribbon(m,p,r*.64f,s*4,Ice,4,18,a);
            }
            else
            {
                for(int i=0;i<22;i++)
                {
                    float t=Repeat(i*.37f+s,1);
                    Vector2 v = Vector2.Lerp(e.From,p,Clamp01(i/16f))+Orbit(i*2.4f+s,47)+Up*(125-98*t);
                    Petal(m,v,Unit(i+s*4)*23,4,k=="tame"?Jade:Pearl,a*Sin(t*PI));
                }
                Ribbon(m,p,r*.58f,3*s,Jade,4,35,a);
            }
        }

        private static void Mist(VertexHelper m, Art e, float s, float a)
        {
            string k=e.Skill.kind;
            bool transit=k is "swap" or "teleport" or "retreat" or "stealth_dash";
            bool decoy = k=="shadow" || k=="teleport";
            float radius=k=="veil_ring"?155:decoy?76:54;
            if (decoy) a *= .62f;
            for(int i=0;i<34;i++)
            {
                float t=Repeat(i*.382f+s*.88f,1);
                Vector2 p=transit?Vector2.Lerp(e.From,e.To,i/33f):e.To;
                Vector2 offset=Orbit(i*2.4f+s*2,radius*(k=="erase"?1-t:.5f+t*.54f));
                Vector2 d=p+offset+Up*(t*(decoy?56:122));
                float fade=Sin(PI*t)*a;
                Fan(m,d,new Vector2(42,33),Alpha(Ink,.79f*fade));
                Petal(m,d,Unit(i+4*t)*18,3,Violet,.86f*fade);
            }
            for(int i=0;i<3;i++) Ribbon(m,e.To,radius,s*5+i*Turn/3,Violet,2.24f,decoy?42:92,a);
            if(transit)
                for(int i=0;i<5;i++)
                {
                    Vector2 offset=Up*(24+i*16);
                    Streak(m,e.From+offset,e.To+offset,6,Violet,a*Max(0,1-s*2));
                }
        }

        private static void Charm(VertexHelper m, Vector2 p, float angle, float size, float a, int variant)
        {
            Vector2 y=Unit(angle)*size, x=new Vector2(y.y,-y.x)*.42f;
            Color top=Alpha(new Color(1,.95f,.65f),a), bottom=Alpha(Amber,a);
            Quad(m,p-x-y,p+x-y,p+x+y,p-x+y,bottom,bottom,top,top);
            Color seal=Alpha(new Color(.66f,.055f,.04f),a);
            Vector2 q=p+y*.75f;
            for (int i=1;i<9;i++)
            {
                Vector2 next=p+y*(.75f-i*.18f)+x*(.57f*Sin(variant+i*2.37f));
                Quad(m,q-x*.13f,q+x*.13f,next+x*.13f,next-x*.13f,seal,seal,seal,seal);
                q=next;
            }
            Streak(m,p-.7f*x+.55f*y,p+.7f*x+.55f*y,2,seal,a);
            Streak(m,p-.5f*x-.59f*y,p+.5f*x-.59f*y,2,seal,a);
        }

        private static void Script(VertexHelper m, Art e, float s, float r, float a)
        {
            string k=e.Skill.kind;
            int n=k=="marks"?3:k is "mark" or "seal"?1:k=="domain"?12:6;
            bool blast=k is "ignite" or "sacred";
            bool wide=blast || k=="domain";
            Vector2 p=e.To;
            if (k=="domain") Ring(m,p,r,r*.48f,Amber,a,-s);
            if (k=="seal") Beam(m,e.From+Chest,p+Chest,Flame,6,a);
            if (blast) Fan(m,p+Chest,Vector2.one*141,Alpha(Flame,.74f*a));
            float span=wide?r*.9f:n==1?0:82;
            for(int i=0;i<n;i++)
            {
                float angle=i*Turn/n+s*(k=="cleanse_enemy"?-3:1.85f);
                Vector2 d=p+Up*(n==1?93:47)+Orbit(angle,span)+Up*(12*Sin(s*4+i));
                if (blast) d+=Up*(s*s*76);
                if (e.Skill.mode=="Debuff" && e.From!=Vector2.zero) d=Vector2.Lerp(e.From+Chest,d,Clamp01(s*4));
                Fan(m,d,new Vector2(36,49),Alpha(Amber,a*.57f));
                Charm(m,d,PI*.5f+(blast?angle:Sin(angle)*.33f),n==1?29:19,a,i);
                if (n>1) Streak(m,d,p+Chest,2,Amber,a*.5f);
                if (k=="domain") Beam(m,d,d-Up*65,Flame,6,a*.65f);
            }
        }

        private static void Dome(VertexHelper m, Vector2 p, float r, float s, Color c, float a)
        {
            float height = Min(r, 157);
            for(int i=0;i<10;i++)
            {
                float t=i*Turn/10+s*.34f;
                Vector2 foot=p+Orbit(t,r), next=p+Orbit(t+Turn/10,r);
                Vector2 high=p+Orbit(t,r*.74f)+Up*height, far=p+Orbit(t+Turn/10,r*.74f)+Up*height;
                Vector2 peak=p+Up*1.58f*height;
                Quad(m,foot,next,far,high,Alpha(c,.16f*a),Alpha(c,.02f*a),Alpha(c,.10f*a),Alpha(c,.035f*a));
                Streak(m,foot,high,2,c,.49f*a);
                Streak(m,high,far,2,c,.75f*a);
                Streak(m,high,peak,2,c,.45f*a);
                Streak(m,foot,next,3,c,.75f*a);
            }
        }

        private void Guard(VertexHelper m, Art e, float s, float r, float a)
        {
            string k=e.Skill.kind;
            Vector2 p=e.To;
            if(k is "link" or "intercept")
            {
                Vector2 from=(k=="link"?owner:e.From)+Chest;
                Beam(m,from,p+Chest,Amber,8,a);
                for(int j=0;j<6;j++) Petal(m,Vector2.Lerp(from,p+Chest,Repeat(s+j/6f,1))-Up*7,Up*14,5,Amber,a);
                Dome(m,p,79,s,Amber,a);
                return;
            }
            bool hit=k is "stomp" or "shock" or "taunt";
            if (k is "shell" or "shield" or "stance") {p=owner; r=Min(83,r);}
            if (!hit) Dome(m,p,r,s,Amber,a);
            else Ring(m,p,r,.48f*r,Amber,a,s);
            int count = k=="fortress"?14:k=="stomp"?7:10;
            for(int i=0;i<count;i++)
            {
                float angle=k=="stomp"?Atan2(guarded.y-Chest.y-p.y,guarded.x-p.x)+(i-3)*.22f:i*Turn/count;
                Vector2 v=k=="stomp"?Unit(angle)*r:Orbit(angle,r);
                Vector2 foot=p+v;
                if (hit)
                {
                    Vector2 mid=p+v*.56f+Unit(i*4)*22;
                    Beam(m,p,mid,Amber,6,a);
                    Beam(m,mid,foot,Amber,5,a);
                }
                if(k is "shield" or "ward_party") {Petal(m,foot,Up*39,9,Amber,a);continue;}
                float h=(k=="fortress"?106:k=="shell"?52:68)*(.73f+.26f*Sin(i*22))*Clamp01((s-i*.012f)*6)*a;
                Vector2 top=foot+Up*h, side=new Vector2(Min(18,r*.14f),3);
                Color rock=Alpha(new Color(.20f,.18f,.20f),a), face=Alpha(new Color(.53f,.38f,.25f),a);
                Quad(m,foot-side,foot,top,top-side,rock,rock,face,rock);
                Quad(m,foot,foot+side,top+side,top,face,rock,rock,face);
                Petal(m,top-Up*5,Up*22,side.x,Amber,a);
                Streak(m,foot,top,3,Amber,a);
            }
        }
    }
}

