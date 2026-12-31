using UnityEngine;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.SkillTrial
{
    internal sealed partial class ThanhQuang
    {
        private Vector2 caster, foot, at, source, toward, axis;
        private float age, load, flight, dt, after, span;
        private int salt;
        private float Side => axis.x<0?-1:1;

        private void Shards(Vector2 p, int count,float distance,float rise,float t)
        {
            if(t<=0 || t>=1)return;
            float k=Ease(t);
            for(int i=0;i<count;i++)
            {
                float a=i*2.39996f+salt, h=Hash(i*37+salt);
                Vector2 v=Oval(a,distance*(.42f+.58f*h),.53f);
                float up=rise*(.33f+.67f*Hash(salt-i));
                Vector2 pos=p+v*k+Up*(up*t*(1-t)*4);
                Vector2 d=(v*(1-t)+Up*(up*(1-2*t))).normalized;
                float size=(.065f+.135f*h)*(1-t);
                Gem(pos,d*size,Max(.008f,.24f*size),Alpha(hue,1-t),Alpha(i%3==0?Gold:light,1-t*t));
                if(i%4==0)Glow(pos,size*1.55f,size*1.55f,Alpha(hue,.65f));
            }
        }

        private void Orbit(Vector2 p,int n,float r,float height,float turn,bool swords,bool reverse=false)
        {
            for(int i=0;i<n;i++)
            {
                float a=turn+i*Tau/n;
                layer=Sin(a)>0?back:front;
                Vector2 u=p+Oval(a,r,.39f)+Up*(height+.096f*Sin(a*2+age*5));
                float k=.88f-.12f*Sin(a);
                if(swords)
                {
                    Vector2 aim=reverse?Up:-Up;
                    Jian(u+aim*.77f,aim,1.43f*k,k);
                    Glint(u-aim*.19f,.165f);
                }
                else
                {
                    Glow(u,.38f,.38f,Alpha(hue,.64f));
                    Arc(u,.117f,1,a,Tau,.018f,k);
                    Gem(u,Up*.107f,.087f,Pearl,hue);
                    Arc(u,.18f,1,a,PI*.92f,.013f,.8f);
                }
            }
            layer=front;
        }
        private void Glint(Vector2 p,float size) => Glint(p,size,Alpha(hue,.8f));

        private void Seal(Vector2 p,float r,int n,float turn,float power,bool star=false)
        {
            if(power<=.015f || r<=.045f)return;
            layer=back;
            Glow(p,r*1.18f,r*.57f,Alpha(hue,power*.38f));
            Glow(p,r,r*.46f,Alpha(Night,.46f*power));
            Arc(p,r,.49f,turn,Tau,.021f,power);
            Arc(p,r*.86f,.49f,0,Tau,.012f,power*.68f);
            for(int i=0;i<n;i++)
            {
                float a=turn+i*Tau/n;
                Vector2 pt=p+Oval(a,r*.94f);
                if(star)
                {
                    Vector2 b=p+Oval(a+2*Tau/n,r*.81f);
                    Ray(p+Oval(a,r*.81f),b,.012f,hue,power*.68f);
                }
                Arc(p,r*1.053f,.49f,a,4.91f/n,.024f,power);
                Gem(pt,Dir(a)*.091f,.049f,Alpha(light,power),Alpha(Gold,power));
                if(i%2==0)Glow(pt,.25f,.14f,Alpha(hue,power*.53f));
            }
            layer=front;
        }

        private void Bloom(Vector2 p,int n,float r,float turn,float rise=0)
        {
            layer=back;
            for(int i=0;i<n;i++)
            {
                float a=i*Tau/n+turn;
                Vector2 d=Oval(a,r,.56f)+Up*rise;
                Vector2 v=Oval(a+PI*.5f,r*.86f*Sin(PI/n),.59f);
                for(int j=-1;j<=1;j+=2)
                {
                    var edge=p+d*.52f+v*j;
                    Quad(p,edge,p+d,p+d*.37f,Alpha(hue,.2f),Alpha(hue,.52f),light,Alpha(light,.1f));
                    for(int k=0;k<=12;k++)
                    {
                        float f=k/12f;
                        path[k]=p+d*f+v*(j*Sin(f*PI));
                    }
                    Stroke(13,.018f,Alpha(hue,.48f),Alpha(light,.94f),.9f);
                }
                if(i%2==0)Glint(p+d,.13f);
            }
            layer=front;
        }
        private void Spirits(int n,float r,float height,float twist,bool inward=false)
        {
            for(int i=0;i<n;i++)
            {
                float t=Clamp01((age/span-.16f*Hash(salt+3*i))*1.42f);
                float a=i*Tau/n+twist*t;
                float radius=r*(inward?1-t:.36f+.64f*t);
                Vector2 p=at+Oval(a,radius,.42f)+Up*(height*t);
                float size=Sin(t*PI)*(.12f+.09f*Hash(i));
                if(size<.006f)continue;
                layer=Sin(a)>0?back:front;
                Gem(p,Dir(a+t*3)*size,size*.42f,Alpha(hue,.36f),light);
                Glow(p,size*1.52f,size*1.52f,Alpha(hue,.55f));
            }
            layer=front;
        }

        // A fan of strokes follows the weapon, with a thin second edge
        // peeling away from the cutting edge after contact.
        private void Cut(Vector2 center,float bearing,float r,float t,float sweep,float slope)
        {
            if(t<=-.18f||t>.31f)return;
            float a=SmoothStep(-.85f,.9f,(t+.18f)/.32f);
            float fade=Ramp((t+.18f)/.115f)*(1-Ramp((t-.012f)/.298f));
            Vector2 d=Dir(bearing),v=Normal(d);
            float phase=(t+.18f)/.49f;
            Glow(center,1.22f*r,Max(.71f,slope)*r,Alpha(Night,.44f*fade));
            Paint(StrokeArt.Crescent,phase,center-d*r*.4f,d,2.7f*r,
                2.55f*r*slope*Sign(sweep),Alpha(light,fade));
            for(int edge=0;edge<3;edge++)
            {
                for(int j=0;j<=28;j++)
                {
                    float f=j/28f;
                    float angle=sweep*(f-.49f+a*.47f)+.06f*edge;
                    float radius=r*(1-.085f*edge+Max(0,t)*(.8f+edge*.4f));
                    path[j]=center+d*((Cos(angle)-.62f)*radius)+v*(Sin(angle)*radius*slope);
                }
                Stroke(29,edge==0?.091f:.024f,Alpha(hue,fade*(edge==0?.94f:.52f)),Alpha(Pearl,fade),1);
            }
        }
        private void Slashes(int count,float angle,float wide,float r,float[] beats)
        {
            float heading=Atan2(axis.y,axis.x);
            for(int i=0;i<count;i++)
            {
                float t=beats!=null&&i<beats.Length ? age-beats[i] : dt-i*.22f;
                float tilt=(i%2==0?angle:-angle-.24f)*Side;
                Cut(at+Up*.64f,heading+tilt,r,t,i%2==0?wide:-wide,.81f);
                if(t>=0 && t<.29f)Shards(at+Up*.58f,9,r*.82f,.52f,t/.29f);
            }
        }
        private void Waves(int n,float curve,float length)
        {
            // Stagger the wake behind the leading contact. Each crescent
            // travels the complete line and rolls away at the end.
            for(int i=0;i<n;i++)
            {
                float u=Clamp01(flight-i*.12f+Max(0,dt)*3.9f);
                if(u<=0 || u>=1 && dt>.03f+i*.033f)continue;
                Vector2 p=Vector2.Lerp(source,toward,u)+Normal(axis)*(curve*Sin(PI*u));
                float radius=length*(1-i*.075f)*Ramp(u*4);
                float bearing=Atan2(axis.y,axis.x);
                Cut(p-.20f*radius*axis,bearing,radius,(u-.68f)*.19f,2.46f,.86f);
            }
        }
        private void Dash(int n,float amplitude,bool steel)
        {
            float f=Clamp01(age/span*1.49f);
            layer=back;
            Paint(StrokeArt.Dust,age/span,foot,Right,2.4f,1.75f,Alpha(light,.64f));
            layer=front;
            for(int i=0;i<n;i++)
            {
                float k=i-(n-1)*.5f;
                for(int j=0;j<=17;j++)
                {
                    float u=Clamp01((j/17f*.76f)+f-.76f);
                    path[j]=Vector2.Lerp(foot,at,u)+Up*(.54f+.15f*k+amplitude*Sin(PI*u+k)*Sin(PI*u));
                }
                Stroke(18,.044f,Alpha(hue,.56f),light,1,true);
                if(steel)Jian(path[17],axis,1.36f*Ramp(f*4),.92f);
            }
            if(!steel)Shards(foot,14,.97f,.74f,age/span);
        }
        private void Rain(int count,float radius,float height,bool golden=false)
        {
            float saved=opacity;
            for(int i=0;i<count;i++)
            {
                float q=Hash(i*11+salt);
                float r=i==0?0:radius*Sqrt((i+.32f)/count);
                Vector2 b=at+Oval(i*2.4f+salt,r);
                float t=dt-(i==0?0:(q-.36f)*.31f);
                if(t<-.46f||t>=.43f)continue;
                opacity=saved*Ramp((t+.46f)/.18f)*(1-Ramp((t-.1f)/.33f));
                float fall=Clamp01(1+t/.29f);
                Vector2 p=b+Up*(height*(1-fall*fall));
                layer=back;
                Arc(b,.48f+.28f*Max(t,0),.46f,i,Tau,.017f,.78f);
                Glow(b,.72f,.29f,Alpha(hue,.68f));
                layer=front;
                Ray(p,p+Up*(1.2f+1.7f*q),.046f,golden?Gold:hue,.54f);
                Jian(p,-Up,(i==0?2.9f:1.52f+q*.62f),1);
                if(t<0)continue;
                Glint(b,.47f);
                float w=i==0?2.18f:1.04f;
                Paint(StrokeArt.Spark,t/.37f,b+Up*.12f,Dir(i),w,w,Alpha(golden?Gold:light,.88f));
                Shards(b,6,.72f,.58f,t/.36f);
            }
            opacity=saved;
        }
        private void Thunder(int n,float radius,float height,bool link)
        {
            float old=opacity;
            int tick=FloorToInt(age*21);
            Vector2 last=at;
            for(int i=0;i<n;i++)
            {
                float u=i/(float)n;
                Vector2 point=n==1?at:at+Oval(Tau*u+.3f,radius*(i%2==0?1:.83f));
                // Adjacent bolts run around the seal. The centre keeps the original hit time.
                float t=dt+.128f-u*(n>=5?.38f:.21f);
                float power=Ramp((t+.22f)/.17f)*(1-Ramp((t-.035f)/.41f));
                layer=back;Arc(point,.43f,.51f,i,Tau,.019f,load);
                layer=front;
                if(link)Bolt(last+Up*.42f,point+Up*.42f,.027f,power,salt+tick+i*9,false);
                last=point;
                Bolt(point+Up*height,point,.038f,power,31*i+tick+salt);
                Paint(StrokeArt.Lightning,t/.33f,point+Up*(.236f*height),Right,
                    .46f*height,height,Alpha(Color.white,.82f));
                opacity=old*power;
                Glint(point,.52f);
                opacity=old;
            }
            if(dt>=-.14f)
            {
                float k=Ramp((dt+.14f)/.115f)*(1-Ramp(dt/.4f));
                layer=back;
                Thunderfall(at,dt/.442f,height*1.41f,1,n);
                layer=front;
                if(dt<0)Bolt(at+Up*(height*1.44f),at,.06f,k,salt+tick*11);
                if(link)Bolt(last+Up*.42f,at+Up*.42f,.041f,k,77+tick);
            }
        }

        private void Spire(int n,float r,float height,bool blade)
        {
            float h=height*load;
            float phase=age*5;
            for(int i=0;i<n;i++)
            {
                float k=i/(float)n;
                float y=h*k;
                float a=phase+k*PI*2;
                Vector2 p=at+Up*y;
                float rad=r*(1-.51f*k+.073f*Sin(phase*2+k*6));
                layer=back;Arc(p,rad,.34f,0,PI,.033f,.85f);
                layer=front;Arc(p,rad,.34f,PI,PI,.028f,.94f);
                Glint(p+Oval(a,rad,.34f),.16f);
            }
            layer=front;
            if(blade)
            {
                float f=Clamp01(1+dt/.34f);
                f*=f;
                Vector2 p=at+Up*(height*(1-f));
                // Once embedded, the blade is behind the flinching enemy.
                if(dt>=0)layer=back;
                Jian(p,-Up,Min(height*1.24f,RoomAbove(at)*.85f),1);
                if(dt>=0)Paint(StrokeArt.Spark,dt/.42f,p+Up*.22f,Right,4.28f,3.76f,Pearl);
                Glow(p+Up*.55f,.78f,h*.52f,Alpha(light,.36f));
                layer=front;
            }
            else Ray(at,at+Up*h,.11f,hue,.62f);
        }

        private void Wings(int n,float r,float angle,bool flames)
        {
            layer=back;
            float unfurl=(.35f+.65f*load)*(1-.13f*after);
            for(int s=-1;s<=1;s+=2)
            {
                Vector2 root=caster+Up*.65f;
                if(n>=7)
                {
                    float w=r*unfurl*1.42f;
                    Color tint=flames?Rgb(0xffba68):Color.Lerp(hue,Pearl,.7f);
                    Paint(StrokeArt.Wing,Repeat(age*1.3f,1),root+new Vector2(.43f*w*s,.16f*w),Right,
                        s*w,w,Alpha(tint,.97f));
                    Glow(root+new Vector2(.5f*w*s,.19f*w),.53f*w,.41f*w,Alpha(hue,.51f));
                    continue;
                }
                for(int i=0;i<n;i++)
                {
                    float f=i/(float)n;
                    float flap=angle+.22f*Sin(age*7+f*.9f)-1.36f*f;
                    Vector2 tip=root+new Vector2(s*Cos(flap),Sin(flap))*((1-.53f*f)*r*unfurl);
                    for(int j=0;j<15;j++)
                    {
                        float u=j/14f;
                        path[j]=Vector2.Lerp(root,tip,u)+Up*(Sin(PI*u)*(.26f+.25f*f));
                    }
                    Color edge=flames?Gold:Color.Lerp(hue,Pearl,.68f);
                    Stroke(15,.063f,Alpha(hue,.71f),i%2==0?light:edge,1);
                    if(i%3==0)Glint(tip,.135f);
                }
            }
            layer=front;
        }
        private void Gather(int n,float r,float lift,float wind)
        {
            for(int i=0;i<n;i++)
            {
                float a=i*Tau/n+salt;
                for(int j=0;j<=15;j++)
                {
                    float u=Clamp01(load*.96f+j*.026f-.39f);
                    path[j]=caster+Oval(a+wind*u,r*(1-u))+Up*(lift*u);
                }
                if(load<1)Stroke(16,.031f,Alpha(hue,.4f),light,1,true);
            }
            Glow(caster+Up*lift,.68f,.76f,Alpha(hue,load*(1-after)*.75f));
        }
    }
}
