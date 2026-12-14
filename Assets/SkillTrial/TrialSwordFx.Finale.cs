using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.SkillTrial
{
    internal sealed partial class TrialSwordFx
    {
        private ArtForm finalArt;
        private float strike, build;
        private Vector2 impact, caster;
        private Color fire;
        private string artId;

        public void ClearFinale() => finalArt = ArtForm.None;

        public void Finale(ArtForm style, Vector2 start, Vector2 target, Color c, float peak, float lead, string id)
        {
            finalArt = style;
            caster = start;
            impact = target;
            fire = c;
            strike = peak;
            build = lead;
            artId = id;
        }

        private void DrawFinale(VertexHelper m)
        {
            if (finalArt == ArtForm.None || m.currentVertCount > 38000) return;
            float t = now - strike;
            float q = Clamp01(1+t/Min(.76f,build));
            float u = Max(0,t);
            float strength = SmoothStep(0,1,q*2)*(1-SmoothStep(0,1,u/1.34f));
            if (strength <= 0) return;
            Vector2 p = impact + Chest;
            if (t < 0)
            {
                for(int i=0;i<61;i++)
                {
                    float a = i*2.4f + q*1.3f;
                    float f = Repeat(q+i*.618f,1);
                    Vector2 d = Orbit(a,280*(1-f),.67f);
                    Vector2 v = Vector2.Lerp(caster+Chest,p,q) + d;
                    Streak(m,v,v+d.normalized*(10+22*f),2,fire,Sin(PI*f)*strength);
                }
            }
            switch (finalArt)
            {
                case ArtForm.Sword: Heaven(m,p,t,q,strength); break;
                case ArtForm.Phoenix: Phoenix(m,p,t,q,strength); break;
                case ArtForm.Lotus: Lotus(m,t,q,strength); break;
                case ArtForm.Thunder: Thunder(m,p,t,q,strength); break;
                case ArtForm.Forge: Furnace(m,p,t,q,strength); break;
                case ArtForm.Tiger:
                case ArtForm.Eclipse: Rend(m,p,t,q,strength); break;
                case ArtForm.Seal: Mandala(m,p,t,q,strength); break;
                case ArtForm.Sanctuary:
                case ArtForm.Quake: Earth(m,t,q,strength); break;
            }
            if(t < 0) return;
            // Analytic trajectories keep the density independent of frame rate.
            for(int i=0;i<116;i++)
            {
                float age = u - .14f*Repeat(.4271f*i,1);
                if (age<0) continue;
                float speed=Repeat(Sin(i*43.22f)*73,1);
                float life=.46f+.88f*speed;
                float f=Clamp01(age/life);
                Vector2 v=Orbit(i*2.4f,120+speed*420,.71f)+Up*156;
                Vector2 g=Up*(finalArt==ArtForm.Lotus?24:258);
                Vector2 head=p+v*age-g*(age*age);
                Vector2 tail=head-(v-g*(age*2))*(.011f+.063f*Pow(1-f,3));
                Color color=i%4==0?Amber:fire;
                Streak(m,tail,head,2.4f,color,1-f);
                if (i%3==0) Fan(m,head,Vector2.one*3.5f,Alpha(Pearl,1-f));
            }
        }

        // Tapered cubic ribbons with a hot spine and wide falloff.
        private static void Silk(VertexHelper m, Vector2 p, Vector2 a, Vector2 b, Vector2 end,
            float width, Color tint, float intensity, int steps = 26)
        {
            Vector2 prev=p, lastSide=Vector2.zero;
            for(int j=1;j<=steps;j++)
            {
                float t=j/(float)steps, v=1-t;
                Vector2 pos=p*(v*v*v)+a*(3*v*v*t)+b*(3*v*t*t)+end*(t*t*t);
                Vector2 side=Vector2.Perpendicular((pos-prev).normalized)*width*Sin(PI*t);
                Color edge0=Alpha(tint,0), mid=Alpha(tint,intensity);
                Quad(m,prev-lastSide,prev,pos,pos-side,edge0,mid,mid,edge0);
                Quad(m,prev,prev+lastSide,pos+side,pos,mid,edge0,edge0,mid);
                Streak(m,prev,pos,1.7f,Pearl,intensity*Sin(t*PI));
                lastSide=side;
                prev=pos;
            }
        }

        private void Heaven(VertexHelper m, Vector2 p, float t, float q, float a)
        {
            if(t<0) return;
            for(int i=0;i<3;i++)
            {
                float radius=72+161*Clamp01(t*2.6f);
                Ribbon(m,impact+Up*(19+i*33+t*81),radius,8*t+i*Turn/3,fire,3.7f,35,a*(1-i*.2f));
            }
        }

        private void Phoenix(VertexHelper m, Vector2 p, float t, float q, float a)
        {
            Vector2 body=p+Up*(72+65*Max(t,0)+26*Sin(t*6));
            float span=(.27f+.73f*q)*268;
            float wing=Sin(t*7.7f+1);
            for(int i=-1;i<=1;i+=2)
            {
                Vector2 x=Vector2.right*i*span;
                Vector2 elbow=body+x*.42f+Up*(46+wing*37);
                Silk(m,body,elbow,elbow+x*.34f-Up*44,body+x+Up*(92*wing),20,Amber,a);
                for(int j=0;j<10;j++)
                {
                    float f=j/10f;
                    Vector2 end=body+x*(1.24f-f*.85f)+Up*(123*wing-191*f);
                    Vector2 start=Vector2.Lerp(elbow,body,f*.84f);
                    Silk(m,start,start+x*.29f-Up*31,end-x*.12f-Up*43,end,17-j*.8f,
                        Color.Lerp(Amber,Flame,f),a*(1-.43f*f),16);
                }
                Silk(m,body,body+x*.37f-Up*68,impact-x*.56f,impact+x*.74f-Up*63,13,Flame,a);
            }
            Silk(m,body-Up*56,body+Up*60,body+new Vector2(25,43),body+new Vector2(44,31),22,Amber,a);
            Fan(m,body,new Vector2(53,83),Alpha(Amber,a*.6f));
        }

        private void Lotus(VertexHelper m, float t, float q, float a)
        {
            for(int i=0;i<16;i++)
            {
                float angle=i*Turn/16+t*.58f;
                Vector2 d=Orbit(angle,(i%2==0?210:142)*q,.4f);
                Vector2 tip=impact+d+Up*((i%2==0?95:145)+20*Sin(angle*4+t*6));
                Silk(m,impact,impact+d*.65f,tip-Up*94,tip,25,fire,a*.75f);
                Petal(m,tip,Up*31,6,Amber,a);
            }
            for(int i=0;i<4;i++)
                Ribbon(m,impact+Up*(Max(0,t)*115),142,t*4+i*PI/2,fire,2.8f,114,a);
        }

        private void Thunder(VertexHelper m, Vector2 p, float t, float q, float a)
        {
            float u = Max(t,0);
            float y = 139+14*Cos(t*6);
            Vector2 halo=p+Up*y;
            Ring(m,halo,q*218,q*39,fire,a,t);
            Ring(m,halo,q*163,q*27,Amber,a,-t);
            for(int i=0;i<8;i++)
            {
                Vector2 v=halo+Orbit(t*2+i*PI/4,q*187,.18f);
                Petal(m,v-Up*19,Up*38,7,Amber,a);
                if (t<0) Streak(m,v,halo,2,fire,a);
                else if(i%2==0) Bolt(m,v,impact+Orbit(i*PI/4,160*u),fire,t+i,a*.66f);
            }
            if(t<-.09f) return;
            for(int j=0;j<3;j++)
            {
                Vector2 source=p+new Vector2(37*Sin(t*18+j),342);
                Bolt(m,source,impact,fire,t+j,Clamp01(1.3f-u*2)*a);
            }
            Fan(m,halo,new Vector2(180,60),Alpha(fire,a*.56f));
        }

        private void Furnace(VertexHelper m, Vector2 p, float t, float q, float a)
        {
            float radius=112+q*87+Max(0,t)*71;
            float spin=t*2.8f+q*1.6f;
            for(int i=0;i<8;i++)
            {
                Vector2 d=Orbit(i*PI/4+spin,radius,.66f);
                Wheel(m,p+d,32,spin*3+i,a);
                if (t<0) Streak(m,p,p+d,4,Amber,a);
                else Bolt(m,p+d,p+Orbit(i*PI/4+spin+PI/4,radius,.66f),fire,t+i,a);
            }
            for(int i=0;i<2;i++)
                Ribbon(m,p-Up*60,radius,spin*2+i*PI,Amber,4.2f,154,a);
        }

        private void Rend(VertexHelper m, Vector2 p, float t, float q, float a)
        {
            bool eclipse=finalArt==ArtForm.Eclipse;
            if(eclipse)
            {
                float radius=86+62*q+Max(t,0)*73;
                Fan(m,p,Vector2.one*radius,Alpha(Ink,.69f*a));
                for(int i=0;i<3;i++)
                    Ribbon(m,p-Up*70,radius,t*6+i*Turn/3,fire,3.4f,142,a);
            }
            if(t<-.13f) return;
            for(int i=-1;i<=1;i++)
            {
                float travel=Clamp01((t+.13f-i*.034f)*5.9f);
                Vector2 d=eclipse ? new Vector2(401,105+i*96) : new Vector2(172,-197);
                Vector2 delta=eclipse ? Vector2.zero : new Vector2(i*56,0);
                Vector2 start=p-d+delta;
                Vector2 end=start+2*d*travel;
                Vector2 bend=Vector2.Perpendicular(d.normalized)*(-66+44*travel);
                float fade=a*Clamp01((.69f-t)*2.1f);
                Silk(m,start,start+d*.5f+bend,end-d*.61f+bend,end,34,fire,fade);
                Beam(m,start,end,fire,6,fade);
                Fan(m,end,Vector2.one*35,Alpha(fire,fade));
            }
        }

        private void Mandala(VertexHelper m, Vector2 p, float t, float q, float a)
        {
            float r=161*q+76*Max(0,t);
            Ring(m,p,r,r*.88f,Amber,a,t);
            Ring(m,p,r*.91f,r*.8f,fire,a,-t);
            for(int i=0;i<12;i++)
            {
                float angle=i*PI/6+t*1.68f;
                Vector2 v=p+Orbit(angle,r,.88f);
                Streak(m,v,p+Orbit(angle+PI*2/3,r,.88f),2,fire,a);
                Charm(m,v,angle,24,a,i);
                if(t>=0) Petal(m,v,Orbit(angle,86,.88f),9,Amber,a);
            }
            float scale=1+Pow(1-q,3);
            for(int i=0;i<4;i++)
            {
                float angle=i*PI/2+PI/4;
                Beam(m,p+Unit(angle)*81*scale,p+Unit(angle+PI/2)*81*scale,Amber,8,a);
            }
            if(t<.42f) Charm(m,p,PI/2,48*scale,a*Clamp01(2-t*5),4);
        }

        private void Earth(VertexHelper m, float t, float q, float a)
        {
            bool ward=finalArt==ArtForm.Sanctuary;
            for(int i=0;i<25;i++)
            {
                float angle=i*2.4f;
                float f=Repeat(i*.618f,1);
                Vector2 delta=Orbit(angle,ward?285:132+134*f);
                Vector2 foot=impact+delta;
                float height=ward?101+56*Sin(i*7):39+86*f;
                float age=Clamp01((t+.09f-f*.21f)*2.6f);
                if(t<0)
                {
                    Streak(m,foot,foot+Up*(height*q),4,Amber,a);
                    continue;
                }
                Vector2 top=foot+Up*(height*age);
                if(ward) Beam(m,foot,top,Amber,6,a);
                else
                {
                    Vector2 side=Vector2.right*(8+16*f);
                    top+=delta*.27f*age;
                    Vector2 ridge=top+Up*34*age;
                    Color stone=Alpha(new Color(.24f,.15f,.13f),a);
                    Quad(m,foot-side,foot,ridge,top-side,stone,stone,Alpha(Amber,a),stone);
                    Quad(m,foot,foot+side,top+side,ridge,stone,Alpha(Ink,a),stone,Alpha(Amber,a));
                    Streak(m,foot,ridge,3,Amber,a);
                }
                Petal(m,top,Up*(39+34*f),6,Amber,a);
            }
            if (ward && t>=0)
                Ring(m,impact+Up*(88+111*t),261,96,Amber,a,t);
        }
    }
}

