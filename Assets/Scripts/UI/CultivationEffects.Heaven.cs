using UnityEngine;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.UI
{
    internal sealed partial class CultivationEffects
    {

        // The Big Dipper traces the two lips of the opening, then folds into the centre.
        private static readonly Vector2[] Dipper =
        {
            new(-150,128), new(-96,151), new(-47,138), new(-12,96),
            new(39,46), new(119,63), new(111,128)
        };
        private void Rift()
        {
            if (!session.Revelation) return;
            float open=Arrival*(1-Return);
            Vector2 prev=default,corner=default;
            for(int i=0;i<Dipper.Length;i++)
            {
                float lit=SmoothStep(0,1,(Triumph-i*.39f)/.62f)*(1-Return);
                Vector2 target=Dipper[i];
                var at=At(target.x*(.62f+.38f*open),target.y*(.64f+.36f*open)+48+8*Sin(time));
                if(i>0)Streak(prev,Vector2.Lerp(prev,at,lit),1.6f,Alpha(Ice,.57f*lit));
                if(i==3)corner=at;
                if(i==6)Streak(at,corner,1.6f,Alpha(Ice,.49f*lit));
                prev=at;
                Glow(at,30*lit,1,Amethyst,.73f*lit);
                Spark(at,(9+4*Sin(3*time+i))*lit*unit,Alpha(Ivory,lit));
            }
            for(int i=0;i<42;i++)
            {
                float u=Repeat(time*.22f+Noise(i+17),1);
                float angle=Noise(i+83)*Turn+u*.74f;
                float d=Sin(PI*u)*open;
                var p=At(0,76)+Point(angle,unit*(215+186*(1-u)),.84f);
                Jewel(p,Point(angle+.58f,unit*11*d),4*d,i%2==0?Amethyst:Ice);
            }
        }

        // Use one clock for the sprites, direction of travel and the trail they leave behind.
        private Vector2 FishAt(int i,float seconds)
        {
            float merge=FusionAt(seconds);
            float angle=i*PI-seconds*1.13f-.92f*merge;
            float radius=(306-141*merge)*(1-.33f*session.HomecomingAt(seconds));
            return Point(angle,radius,.76f+.18f*merge);
        }

        private void FishWake(int i,Color tone)
        {
            float t=Triumph;
            const int steps=23;
            Vector2 center=heart+FishAt(i,t)*unit, left=center, right=center;
            for(int j=1;j<=steps;j++)
            {
                float u=(float)j/steps;
                var p=heart+FishAt(i,t-u*Min(t,1.56f))*unit;
                var normal=Vector2.Perpendicular(p-center).normalized;
                float taper=Sin(PI*u);
                var side=normal*(unit*12*taper);
                Color line=Alpha(tone,.81f*taper);
                Color soft=Alpha(tone,0);
                Quad(left,p-side,p,center,soft,soft,line,line);
                Quad(center,p,p+side,right,line,line,soft,soft);
                Streak(center,p,1.75f,Alpha(Ivory,taper*.87f));
                if(j%3==1)
                    Spark(p+normal*(unit*18*Sin(t*2+j)),4*unit*taper,tone);
                center=p;
                left=p-side;
                right=p+side;
            }
        }

        private void Duality()
        {
            float old=opacity;
            for(int i=0;i<2;i++)
            {
                Color tone=i==0 ? Fire : Azure;
                Glow(heart+TwinSoul(1-i*2)*unit,139,1,tone,.46f*(1-Merge));
                if (!session.Revelation) continue;
                opacity=old*SmoothStep(0,1,Triumph/.86f)*(1-Return);
                FishWake(i,tone);
                opacity=old;
            }
            if (Merge<=0)return;
            float r=unit*(94+117*(1-Merge));
            Ring(heart,r,1,1.4f,Alpha(Ivory,.79f*Merge*(1-Return)));
            Glow(feet,131,.21f,Ice,.43f*Merge);
        }

        private void SwordCourt()
        {
            if (!session.Revelation)return;
            for(int i=0;i<28;i++)
            {
                float u=Repeat(Noise(i+65)+time*.28f,1);
                float x=(i%2==0 ? 1 : -1)*(88+296*Noise(i+32));
                var at=At(x,-139+u*366);
                float power=Sin(PI*u)*Arrival*(1-Return);
                Streak(at,at+Vector2.down*unit*20,1.2f,Alpha(Brass,power*.58f));
                Spark(at,power*5*unit,Ivory);
            }
        }

        private Vector2 GateSeat => new(0,Lerp(-44,81,Arrival)-26*session.AscensionLift);
        private void HeavenGate()
        {
            if (!session.Revelation)return;
            float old=opacity;
            opacity*=Arrival*(1-Return);
            float baseline=GateSeat.y-166;
            var cloud=new Color32(157,220,232,255);
            for(int sign=-1;sign<=1;sign+=2)
            {
                for(int i=0;i<11;i++)
                {
                    float t=Repeat(Noise(i)+time*.17f,1);
                    var p=At(sign*(66+114*Noise(i+197)),baseline+217*t);
                    Spark(p,unit*Sin(t*PI)*(4+6*Noise(i+35)),Ivory);
                }
                for(int i=0;i<16;i++)
                {
                    float t=Repeat(time*.057f+i*.618f,1);
                    var p=At(sign*(158+381*t),baseline-81+78*Noise(i)+Sin(i+time)*14);
                    Glow(p,98+52*Noise(i+24),.31f,cloud,.31f*Sin(t*PI));
                }
                // Light travels up the six painted treads, then through the opening.
                for(int i=0;i<6;i++)
                {
                    float u=Clamp01((session.CrestAge+1.46f-i*.21f)/.87f);
                    if(u<=0 || u>=1)continue;
                    float y=GateSeat.y-239+12.55f*i;
                    float x=sign*(218-8*i)*SmoothStep(0,1,u*1.76f);
                    float glow=Sin(PI*u);
                    Streak(At(0,y),At(x,y),5*unit,Alpha(Ivory,.74f*glow));
                    Glow(At(x,y),31,.57f,Brass,glow);
                    Spark(At(x,y),10*unit*glow,Ivory);
                }
            }
            var crown=At(0,GateSeat.y+207);
            Glow(crown,53,1,Brass,.51f);
            Spark(crown,(12+4*Sin(time*3))*unit,Color.white);
            opacity=old;
        }
    }
}
