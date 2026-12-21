using UnityEngine;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.UI
{
    internal sealed partial class CultivationEffects
    {

        private Vector2 VoidCenter(int s)
        {
            float rise=SmoothStep(0,1,Triumph/1.06f);
            float pinch=SmoothStep(0,1,(Triumph-.92f)/.98f);
            float open=session.Revelation ? session.Opening : 0;
            return new Vector2(s*(232+56*rise-169*pinch+237*open),s*(38*Sin(time*1.47f)+64*open));
        }

        private void Rift()
        {
            // Expanding fractures reveal a star field between two counter-rotating singularities.
            for(int i=0;i<106;i++)
            {
                float f=Repeat(Noise(i+991)+time*.23f,1);
                Vector2 p=heart+Point(Noise(i+207)*Turn,(116+521*f)*unit,.48f);
                Spark(p,(i%5==0 ? 5 : 2)*unit,Alpha(i%2==0 ? Ice : Amethyst,Sin(f*PI)));
            }
            for(int s=-1;s<=1;s+=2)
            {
                var center=heart+VoidCenter(s)*unit;
                float radius=unit*(55+22*flourish+4*Sin(time*3.7f))*Unfold;
                Glow(center,196,1,Amethyst,.61f);
                for(int i=0;i<12;i++)
                {
                    float t=Repeat(Noise(382+i)+time*.43f,1);
                    float angle=s*t*3+Noise(i+3)*Turn;
                    var p=center+Point(angle,(2.26f-1.26f*t)*radius);
                    Jewel(p,Point(angle+.97f,unit*12*Sin(t*PI)),6*Sin(t*PI),i%2==0 ? Amethyst : Ice);
                }
            }
        }

        private void Duality()
        {
            float fusion=SmoothStep(0,1,(Triumph-.83f)/1.78f);
            for(int sign=-1;sign<=1;sign+=2)
            {
                Color tone=sign<0 ? Azure : Fire;
                Vector2 p=heart+TwinSoul(sign)*unit;
                Glow(p,165,1,tone,.54f*(1-fusion));
                if(fusion>=1) continue;
                for(int i=0;i<4;i++)
                {
                    float u=Repeat(i*.25f+time*.47f,1);
                    float offset=sign*(94+54*Sin(u*PI));
                    var at=p+new Vector2(offset*(1-fusion),u*202-101)*unit;
                    Spark(at,9*(1-fusion),tone);
                }
            }
            if (fusion>0)
            {
                float r=132+119*(1-fusion);
                Ring(heart,r*unit,.92f,3,Alpha(Brass,fusion));
                Ring(heart,(r+8)*unit,.92f,1.5f,Alpha(Ivory,fusion));
                for(int i=0;i<32;i++)
                {
                    var p=heart+Point(i*Turn/32+time*.67f,r*unit,.92f);
                    Spark(p,(i%4==0 ? 10 : 3)*fusion,Brass);
                }
            }
        }

        private void SwordCourt()
        {
            // Warm reflected light underneath the actual blades of Vạn Kiếm Quy Tông.
            Band(heart,83*unit,226*unit,.88f,Alpha(Fire,0),Alpha(Fire,.16f),48);
            Band(heart,226*unit,456*unit,.88f,Alpha(Fire,.16f),Alpha(Fire,0),48);
            for(int i=0;i<43;i++)
            {
                float age=Repeat(Noise(i+65)+time*.51f,1);
                float x=(i%2==0 ? 1 : -1)*(86+409*Noise(i+32));
                var at=At(x,-215+age*432);
                Spark(at,Sin(PI*age)*4*unit,Brass);
            }
        }

        private void HeavenGate()
        {
            float open=SmoothStep(0,1,Triumph/1.73f);
            float baseline=-90-14*session.AscensionLift;
            var cloud=new Color32(137,207,233,255);
            Band(heart,96*unit,159*unit,1,Alpha(Sun,0),Alpha(Sun,.26f*open),48);
            Band(heart,159*unit,327*unit,1,Alpha(Sun,.26f*open),Alpha(Sun,0),48);
            for(int sign=-1;sign<=1;sign+=2)
            {
                for(int i=0;i<14;i++)
                {
                    float t=Repeat(Noise(i)+time*.18f,1);
                    var p=At(sign*(56+97*Noise(i+197)),baseline+194*t);
                    Streak(p,p+Vector2.up*29*unit,1.5f,Alpha(Ivory,open*Sin(t*PI)));
                    Spark(p,6*open*Sin(t*PI),Ivory);
                }
                for(int i=0;i<16;i++)
                {
                    float t=Repeat(time*.067f+i*.618f,1);
                    var p=At(sign*(198+376*t),baseline-20+52*Noise(i)+Sin(i+time)*9);
                    Glow(p,90+48*Noise(i+24),.35f,cloud,.37f*Sin(t*PI));
                }
            }
            var crown=At(0,247-session.AscensionLift*14+(session.Revelation?85*session.Opening:0));
            Glow(crown,50,1,Brass,.52f*open);
            Spark(crown,(5+9*open)*unit,Color.white);
        }
    }
}
