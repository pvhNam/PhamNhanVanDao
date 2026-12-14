using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.SkillTrial
{
    internal sealed partial class TrialSwordFx
    {
        // Secondary motion follows the cast, independently of persistent fields and marks.
        private Art stroke;
        private static readonly Color Spring = new(.62f,1,.27f);
        private static readonly Color Rose = new(1,.39f,.64f);
        private static readonly Color GoldLight = new(1,.85f,.31f);
        public void Stroke(TrialSkill skill,Vector2 start,Vector2 target,float time)
        {
            stroke=new Art {Skill=skill,From=start,To=target,At=time,End=time+(skill.kind=="combo"?1.69f:1.24f)};
        }

        private void DrawStroke(VertexHelper m)
        {
            if(stroke.Skill==null || now>=stroke.End || m.currentVertCount>39200) return;
            string id=stroke.Skill.id;
            float t=(now-stroke.At)/(stroke.End-stroke.At);
            float a=Clamp01(t*7)*Clamp01((1-t)*2.3f);
            float open=1-Pow(1-Clamp01(t*2.6f),3);
            Vector2 p=stroke.To, b=p+Chest, start=stroke.From+Chest;
            Vector2 axis=(b-start).sqrMagnitude<1?Vector2.right:(b-start).normalized;
            Vector2 side=Vector2.Perpendicular(axis);
            Vector2 x=Vector2.right;
            // Basic cultivation and footwork.
            switch(id)
            {
                case "CP01-1":
                    for(int i=0;i<7;i++)
                    {
                        Vector2 d=Orbit(i*Turn/7+t,180*(1-t),.78f);
                        Silk(m,b+d,b+d+Vector2.Perpendicular(d),b-d*.3f,b,8,Jade,a,17);
                    }
                    break;
                case "CP01-2":
                    for(int i=0;i<8;i++) Pulse(m,b+Up*(i-4)*14,8+4*Sin(t*11+i),Ice,a);
                    Streak(m,p,b+Up*72,3,Ice,a);
                    break;
                case "CP02-1":
                    for(int i=0;i<5;i++) Silk(m,start+side*i*7,start+axis*31-Up*75,b-axis*53+Up*93,b-side*i*5,10,Ice,a*(1-.15f*i),18);
                    break;
                case "CP02-2":
                    for(int i=0;i<5;i++) CrescentMoon(m,Vector2.Lerp(start,b,Clamp01(t*2-i*.14f)),27+i*6,PI*.5f+t,Jade,a);
                    break;
                case "CP03-1": Shower(m,start,b,t,Spring,a,21,false);break;
                case "CP03-2": Bamboo(m,b-Chest,open,t,3,a);break;
                case "CP04-1":
                    for(int i=-1;i<=1;i++) Silk(m,p+x*i*98,p+Up*154-x*i*47,b+Up*117+98*i*x,b,15,Ice,a);
                    break;
                case "CP04-2": Braid(m,p,Up*155,33,t,Jade,GoldLight,a);break;
                case "CP05-1": Flower(m,p+Up*6,85*open,6,t,Spring,a);break;
                case "CP05-2": Shower(m,p+Up*155,p-Up*17,t,Rose,a,32,true);break;
                case "CP06-1": Silk(m,start-Up*70,start+Up*207,b+Up*112,b-Up*54,27,Spring,a); break;
                case "CP06-2":
                    for(int i=0;i<3;i++) Petal(m,Vector2.Lerp(b,start,t)+side*(i-1)*23,-axis*115,12,Jade,a);
                    break;
                case "CP07-1": Eye(m,b+Up*86,86*open,t,Violet,a);break;
                case "CP07-2":
                    for(int i=0;i<4;i++)
                    {
                        Vector2 v=p+Orbit(i*PI/2+t,102)+Up*(t*120);
                        Pulse(m,v,20,Amber,a);
                        Beam(m,v-Up*16,v-Up*48,Flame,3,a);
                    }
                    break;
                case "CP08-1": Flower(m,b,51*open,8,-t,Amber,a);break;
                case "CP08-2": Pillars(m,p,open,6,72,128,Amber,a); break;
                case "CP09-1":
                    for(int i=0;i<18;i++) Pulse(m,b+Orbit(i*2.4f+t*4,165*Repeat(i*.49f-t,1),.9f),7,Ice,a);
                    break;
                case "CP09-2": Facets(m,b,78,6,t*.7f,Ice,a);break;
                case "CP10-1":
                    for(int i=0;i<2;i++) CrescentMoon(m,b,105*(1-.84f*t),i*PI+t*6,i==0?Ice:Flame,a);
                    Pulse(m,b,42*t,GoldLight,a);
                    break;
                case "CP10-2":
                    for(int i=0;i<3;i++) Ring(m,p,210*Clamp01(2*t-i*.31f),92*Clamp01(2*t-i*.31f),Jade,a,t);
                    break;

                case "CP11-1": Bamboo(m,p,open,t,8,a); Shower(m,start,b+Up*27,t,Jade,a,19,false);break;
                case "CP11-2":
                    CrescentMoon(m,start,117*open,PI-t*5,Amber,a);
                    Beam(m,start,Vector2.Lerp(start,b,Clamp01((t-.15f)*7)),Amber,11,a);
                    break;
                case "CP12-1": Braid(m,start,b-start,29,t*2,Pearl,Ice,a);break;
                case "CP12-2":
                    for(int i=0;i<9;i++)
                    {
                        float h=Clamp01((t-.28f-i*.031f)*6);
                        Vector2 v=Vector2.Lerp(start,b,(i+1)/10f)-Chest;
                        Petal(m,v,new Vector2(i*7-26,64+43*Sin(i*4))*h,16,Ice,a);
                    }
                    break;
                case "CP13-1":
                    for(int i=0;i<3;i++)
                    {
                        float u=Clamp01((t-i*.23f)*3);
                        CrescentMoon(m,b,121*u,2.1f*i-u*2,Spring,Sin(PI*u)*a);
                        Flower(m,b+Orbit(i*Turn/3,111),43*u,5,t,Rose,Sin(PI*u)*a);
                    }
                    break;
                case "CP13-2":
                    for(int i=-5;i<=5;i++) Petal(m,start+(axis+side*i*.17f)*212*t,axis*87+side*i*13,7,i%2==0?Amber:Flame,a);
                    break;
                case "CP14-2":
                    for(int i=-1;i<=1;i+=2) Silk(m,start-Chest,start+side*i*156,b+side*i*188,b-Chest,21,Ice,a);
                    break;
                case "CP15-1":
                    for(int i=0;i<6;i++) Flower(m,Vector2.Lerp(start,b,i/5f)-Chest,34*Clamp01(5*t-i*.36f),4,t+PI/4,Ice,a);
                    break;

                case "CP16-1": Shower(m,p,p+Up*143,t,Spring,a,29,true);break;
                case "CP16-2": CrescentMoon(m,b,127*(1-t),t*7,Spring,a); Flower(m,b,50*t,3,t,Jade,a);break;
                case "CP17-1":
                    for(int i=0;i<3;i++) Pulse(m,b+Orbit(i*Turn/3+t*5,68,.81f),23,Flame,a);
                    break;
                case "CP18-1": Pulse(m,p+Up*(172-149*open),29,Ice,a); Ring(m,p,114*t,56*t,Pearl,a,t);break;
                case "CP18-2":
                    for(int i=0;i<9;i++) Flower(m,p+Orbit(i*Turn/9+t,173),28*open,5,i+t,Ice,a);
                    break;
                case "CP19-1":
                    Silk(m,p,p+x*76,b-x*63,b+Up*25,14,Amber,a);
                    for(int i=-1;i<=1;i++) CrescentMoon(m,b+new Vector2(i*37,30-31*Abs(i)),47*open,.32f+i*.3f,Rose,a);
                    break;
                case "CP19-2": ClockFace(m,b,t,a);break;
                case "CP20-2":
                    Braid(m,p,Up*174,57,t*1.7f,Jade,Ice,a);
                    Pulse(m,b+Up*114,27*open,Pearl,a);
                    break;

                case "CP21-1": Facets(m,p,135*open,4,-t,Violet,a);break;
                case "CP21-2": Eye(m,p,144*open,t,GoldLight,a);break;
                case "CP22-1": Pulse(m,p+Up*119,23,GoldLight,a); Beam(m,p,p+Up*171,Violet,4,a);break;
                case "CP22-2":
                    for(int i=0;i<7;i++) Facets(m,Vector2.Lerp(start,b,i/6f),52*open,4,t*3+i*.21f,Ice,a);
                    break;
                case "CP23-1": Braid(m,p,Up*147,100,t,Ice,Jade,a);break;
                case "CP24-1": Pillars(m,p,open,8,171,148,new Color(.86f,.58f,.35f),a);break;
                case "CP24-2":
                    for(int i=-1;i<=1;i+=2)
                    {
                        Vector2 v=b+i*x*(194-132*open);
                        Beam(m,v-Up*81,v+Up*81,Flame,12,a);
                        Charm(m,v,PI/2,47,a,i+3);
                    }
                    break;
                case "CP25-1": Facets(m,b,151,8,t*.56f,GoldLight,a);break;
                case "CP25-2": Flower(m,p,197*(1-t),8,-3*t,Flame,a); Bolt(m,b+Up*214,p,Violet,t,a);break;

                case "CP26-1": Facets(m,b,89,5,t*3,Ice,a);break;
                case "CP26-2":
                    for(int i=1;i<=4;i++) Ring(m,Vector2.Lerp(start,b,i*.21f),19,64,Amber,Clamp01(t*9-i)*a,t);
                    break;
                case "CP27-1":
                    for(int i=0;i<4;i++) Charm(m,b+Orbit(i*PI*.5f+t*3,99,.82f),i*PI/2+t*3,21,a,i);
                    break;
                case "CP27-2": Spiral(m,b,157*(1-t),-t*7,Ice,a);break;
                case "CP28-1": if(Disc.HasValue) CrescentMoon(m,Disc.Value,65,t*9,Amber,a);break;
                case "CP28-2":
                    Silk(m,start,start+Up*(160*open),b+Up*99,b,12,Amber,a);
                    Pulse(m,b,27,Ice,a);
                    break;
                case "CP29-1":
                    for(int i=0;i<3;i++) Bolt(m,p+new Vector2(-198+i*107,245),p+new Vector2(-76,83),Ice,t+i,a);
                    break;
                case "CP30-1":
                    for(int i=0;i<2;i++) Facets(m,b+Orbit(t*4+i*PI,94),54,3,t*6+i*PI,i==0?Ice:Flame,a);
                    break;

                case "CP31-1":
                    Eye(m,b+Up*69,47,t,Amber,a);
                    break;
                case "CP31-2":
                    for(int i=0;i<4;i++) Flower(m,Vector2.Lerp(start,b,Repeat(t+i*.25f,1)),21,4,-4*t,Jade,a);
                    break;
                case "CP32-1":
                    for(int i=-1;i<=1;i+=2)
                    {
                        Vector2 w=b+Up*76;
                        Silk(m,w,w+x*72*i+Up*75,w+x*103*i,w+x*162*i+Up*44,19,Pearl,a);
                    }
                    break;
                case "CP32-2": Braid(m,start,b-start,23,-t*2,Ice,Pearl,a);break;
                case "CP33-1": CrescentMoon(m,Vector2.Lerp(start,b,Clamp01(t*3)),101*open,t*4,Flame,a); break;
                case "CP33-2":
                    for(int i=-1;i<=1;i+=2) Silk(m,start,start+Up*177*i,b+Up*123*i,b,19,Amber,a);
                    break;
                case "CP34-1":
                    for(int i=0;i<6;i++) Facets(m,b+Orbit(i*PI/3,42*open,1),23*open,6,0,Jade,a);
                    break;
                case "CP34-2":
                    for(int i=0;i<3;i++) Ring(m,p,154*open,67*open+i*15,Jade,a*.72f,t+i);
                    Shower(m,p+Up*115,p,t,Ice,a,22,true);
                    break;
                case "CP35-1":
                    for(int i=0;i<3;i++) Facets(m,b+Orbit(i*Turn/3+4*t,92,.88f),41, i+4,t,i==0?Amber:i==1?Ice:Jade,a);
                    break;
                case "CP36-1": CrescentMoon(m,b,115*(1-.83f*t),7*t,Violet,a);break;
                case "CP36-2": Shower(m,start,b,t,Violet,a,33,false);break;
                case "CP37-1": Eye(m,b+Up*80,45,t,Violet,a); Braid(m,start,b-start,32,t,Ink,Violet,a*.55f);break;
                case "CP37-2":
                    Facets(m,start,124*(1-t),4,t*5,Violet,a);
                    Facets(m,b,115*t,4,-5*t,Ice,a);
                    break;
                case "CP38-1":
                    for(int i=0;i<6;i++) CrescentMoon(m,Vector2.Lerp(start,b,i/5f),46,PI*.25f*i+t*6,Violet,a);
                    break;
                case "CP38-2":
                    for(int i=0;i<5;i++)
                    {
                        Vector2 d=Orbit(i*Turn/5+t,81+t*105,.76f);
                        Petal(m,b+d,d*.58f,18,Ink,a);
                        Pulse(m,b+d,6,Violet,a);
                    }
                    break;
                case "CP39-2":
                    for(int i=0;i<8;i++) Eye(m,p+Orbit(i*PI/4+t,163)+Up*48,24,t+i,Violet,a);
                    break;
                case "CP40-1":
                    ClockFace(m,b,t,a);
                    Spiral(m,b,111,t*5,Violet,a);
                    break;
                case "CP40-2": Silk(m,start,start+Up*256,b+Up*167,b,46,Violet,a);break;

                case "CP41-1": Eye(m,b+Up*92,77*open,2*t,Flame,a);break;
                case "CP41-2": Facets(m,b,127*(1-t),4,PI/4,Flame,a);break;
                case "CP42-1":
                    for(int i=0;i<5;i++) Silk(m,b,p+Orbit(i*1.26f,140),p+Orbit(i*1.26f,83)+Up*168,b+Up*142,8,Rose,a);
                    break;
                case "CP42-2": Pillars(m,p,open,12,158,72,Flame,a);break;
                case "CP43-1": Facets(m,b,94*open,3,t*2,Amber,a);break;
                case "CP44-1":
                    for(int i=0;i<6;i++) Petal(m,b+Unit(i*PI/3+t)*107*(1-t),-Unit(i*PI/3+t)*77,8,Violet,a);
                    break;
                case "CP44-2":
                    for(int i=-1;i<=1;i+=2)
                    {
                        Vector2 d=new Vector2(77,83*i)*open;
                        for(int j=-5;j<=5;j++) Facets(m,b+d*(j*.21f),12,4,t*3,Flame,a);
                    }
                    break;
                case "CP45-1":
                    for(int i=0;i<6;i++)
                    {
                        Vector2 v=b+Orbit(i*PI/3+1.85f*t*1.24f,67);
                        Pulse(m,v+Up*34,17,Amber,a*Clamp01(t*10-i));
                    }
                    Facets(m,b,121*open,6,t,Amber,a);
                    break;
                case "CP45-2": Spiral(m,p,217*open,3*t,Flame,a); Eye(m,b+Up*129,86,t,Amber,a);break;

                case "CP46-1": Facets(m,b,75,4,PI*.25f,Amber,a); Pulse(m,b,28,Amber,a);break;
                case "CP46-2": Shower(m,start,b,t,GoldLight,a,23,false);break;
                case "CP47-1":
                    for(int i=0;i<5;i++) Beam(m,p+x*(i-2)*31,p+x*(i-2)*31+Up*148*(1-t),GoldLight,8,a);
                    break;
                case "CP47-2":
                    for(int i=-3;i<=3;i++) Petal(m,b-Chest,axis*211*open+side*37*i,13,Amber,a);
                    break;
                case "CP48-1": Braid(m,start,b-start,32,t,Ice,Amber,a);break;
                case "CP48-2":
                    for(int i=0;i<3;i++) CrescentMoon(m,b,135*t+40*i,PI/2,Flame,a);
                    break;
                case "CP49-1": Spiral(m,b,98,t*4,Amber,a); Facets(m,b,76,8,-t*2,Amber,a);break;
                case "CP50-2":
                    for(int i=0;i<6;i++) Flower(m,p+Orbit(i*PI/3,156),48,4,t,GoldLight,a);
                    break;
            }
        }

        private static void Pulse(VertexHelper m, Vector2 p,float size,Color c,float a)
        {
            Fan(m,p,Vector2.one*(2*size),Alpha(c,.51f*a));
            Petal(m,p-Up*size,Up*size*2,size*.49f,c,a);
            Streak(m,p-Vector2.right*size,p+Vector2.right*size,2,Pearl,a);
        }

        private static void CrescentMoon(VertexHelper m, Vector2 p,float r,float angle,Color c,float a)
        {
            Vector2 y=Unit(angle)*r,x=Vector2.Perpendicular(y);
            Silk(m,p-x,p-x+y*1.48f,p+x+y*1.48f,p+x,r*.23f,c,a);
        }

        private static void Shower(VertexHelper m,Vector2 from,Vector2 to,float t,Color c,float a,int count,bool vertical)
        {
            Vector2 side=vertical ? Vector2.right:Vector2.Perpendicular((to-from).normalized);
            for(int i=0;i<count;i++)
            {
                float u=Repeat(i*.618f+t*1.37f,1);
                Vector2 p=Vector2.Lerp(from,to,u)+side*((vertical?151:78)*Sin(i*13.77f+1.2f*u));
                Petal(m,p,Unit(i+5*u)*(14+11*Sin(u*PI)),5,c,a*Sin(u*PI));
            }
        }

        private static void Eye(VertexHelper m,Vector2 p,float w,float t,Color c,float a)
        {
            for(int i=-1;i<=1;i+=2) CrescentMoon(m,p,w*.76f,i*PI/2,c,a*.85f);
            Pulse(m,p+Vector2.right*Sin(7*t)*w*.26f,.33f*w,c,a);
        }

        private static void Bamboo(VertexHelper m,Vector2 p,float u,float t,int count,float a)
        {
            for(int i=0;i<count;i++)
            {
                Vector2 foot=p+Orbit(i*2.4f,122);
                Vector2 stem=new Vector2(31*Sin(i+3*t),124+75*Sin(i*3.8f));
                Streak(m,foot,foot+stem*u,6,Jade,a);
                for(int j=1;j<=4;j++)
                    Petal(m,foot+stem*(j*u/5),new Vector2((j%2==0?1:-1)*42,26*Sin(t*6+j))*u,6,Spring,a);
            }
        }

        private static void Flower(VertexHelper m,Vector2 p,float r,int n,float t,Color c,float a)
        {
            for(int i=0;i<n;i++)
            {
                Vector2 d=Unit(i*Turn/n+t)*r;
                Vector2 h=Vector2.Perpendicular(d)*.53f;
                Silk(m,p,p+h+d*.25f,p+d-h,p+d,r*.19f,c,a,12);
            }
            Pulse(m,p,r*.23f,GoldLight,a);
        }

        private static void Facets(VertexHelper m,Vector2 p,float r,int n,float t,Color c,float a)
        {
            for(int i=0;i<n;i++)
            {
                Vector2 from=p+Unit(i*Turn/n+t)*r;
                Vector2 to=p+Unit((i+1)*Turn/n+t)*r;
                Beam(m,from,to,c,4,a);
                Petal(m,from,(p-from)*.28f,4,c,a);
            }
        }

        private static void Pillars(VertexHelper m,Vector2 p,float u,int n,float r,float h,Color c,float a)
        {
            for(int i=0;i<n;i++)
            {
                Vector2 v=p+Orbit(i*Turn/n,r);
                Beam(m,v,v+Up*h*u,c,11,a);
                Petal(m,v+Up*h*u,Up*31,9,c,a);
                Streak(m,v+Up*h*u,p+Orbit((i+1)*Turn/n,r)+Up*h*u,2,c,a);
            }
        }

        private static void Spiral(VertexHelper m,Vector2 p,float r,float t,Color c,float a)
        {
            Vector2 prev=p;
            for(int i=1;i<=86;i++)
            {
                Vector2 pos=p+Unit(i*.16f+t)*r*i/86;
                Streak(m,prev,pos,5,c,a);
                prev=pos;
            }
        }

        private static void Braid(VertexHelper m,Vector2 from,Vector2 axis,float r,float t,Color c,Color d,float a)
        {
            Vector2 side=Vector2.Perpendicular(axis.normalized);
            for(int i=-1;i<=1;i+=2)
            {
                Vector2 prev=from;
                for(int j=1;j<=46;j++)
                {
                    float u=j/46f;
                    Vector2 pos=from+axis*u+side*(i*r*Sin(u*Turn*2-t*8)*Sin(u*PI));
                    Beam(m,prev,pos,i==1?c:d,5,a);
                    prev=pos;
                }
            }
        }

        private static void ClockFace(VertexHelper m,Vector2 p,float t,float a)
        {
            Ring(m,p,95,95,Amber,a,t);
            for(int i=0;i<12;i++) Petal(m,p+Unit(i*PI/6)*93,-Unit(i*PI/6)*18,4,Amber,a);
            Beam(m,p,p+Unit(-5*t)*67,GoldLight,6,a);
            Beam(m,p,p+Unit(-18*t)*85,Ice,3,a);
        }
    }
}

