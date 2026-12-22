using PhamNhanVanDao.Core;
using UnityEngine;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.UI
{
    internal sealed partial class CultivationEffects
    {
        private float CoreStrain => SmoothStep(0,1,InverseLerp(Cultivation.CoreAtApex,Cultivation.CoreBreak,Triumph));
        private float ShellRadius => (15+session.Blocked+29*CoreRise+CoreStrain*Sin(25*time)*1.4f)*
            (1-SmoothStep(0,1,(Triumph-Cultivation.CoreBreak)/.13f));

        // The orbit, cracks, fragments, newborn sprite and floating lotus all share one moving centre.
        private void NascentSoul()
        {
            float rise=CoreRise;
            float born=SpiritBirth;
            float strain=CoreStrain;
            float elapsed=Triumph-Cultivation.CoreBreak;
            float release=Clamp01(elapsed/.86f);
            Vector2 p=heart+LotusSoul*scale;
            if (session.Birth)
            {
                if (rise>0 && born<1)
                {
                    float old=opacity;
                    opacity*=1-born;
                    float pulse=Sin(rise*PI);
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        Color filament=Color.Lerp(Sun,Rose,born);
                        float x=sign*(52+86*rise);
                        Silk(At(0,-46),At(x,-38),At(x,LotusSoul.y-18),p,7+pulse*8,filament);
                        for(int i=0;i<22;i++)
                        {
                            float f=Repeat(Noise(i+17)+time*(.46f+.33f*Noise(i)),1);
                            float offset=Sin(f*PI)*x*(.52f+.46f*Noise(i+77));
                            Vector2 at=Vector2.Lerp(At(0,-46),p,f)+Vector2.right*offset*scale;
                            if(Abs(at.x-heart.x)<47*unit && at.y<heart.y+66*unit)continue;
                            Spark(at,scale*Sin(f*PI)*(i%3==0?6:3),i%2==0 ? Ivory : filament);
                        }
                    }
                    opacity=old;
                }
            }
            if (elapsed<.13f)
            {
                float shell=scale*ShellRadius;
                CoreOrb(p,shell);
                if (strain>0)
                {
                    Glow(p,114*strain,1,Rose,.53f*strain);
                    for(int i=0;i<7;i++)
                    {
                        float a=i*Turn/7+.32f;
                        Vector2 start=p+Point(a,shell);
                        Vector2 bend=p+Point(a+.21f,shell*.6f);
                        Vector2 end=p+Point(a-.09f,shell*.16f);
                        float crack=Clamp01(strain*1.55f-Noise(i)*.46f);
                        var mid=Vector2.Lerp(start,bend,crack*2);
                        var tip=Vector2.Lerp(mid,end,crack*2-1);
                        Streak(start,mid,4.4f,Fire);
                        Streak(mid,tip,3.6f,Fire);
                        Streak(start,mid,2.7f,Color.white);
                        Streak(mid,tip,1.9f,Color.white);
                    }
                }
            }
            if (elapsed<0) return;
            if (release<1)
            {
                float speed=1-Pow(1-release,3);
                float flash=1-SmoothStep(0,1,elapsed/.5f);
                Glow(p,133+94*release,.76f,Ivory,flash);
                Spark(p,77*flash*unit,Alpha(Color.white,flash));
                Ring(p,(34+177*speed)*scale,.74f,4*(1-release),Alpha(Ivory,1-release));
                for(int i=0;i<26;i++)
                {
                    float angle=Turn*(i+Noise(i+7)*.73f)/26;
                    float dist=37+(73+123*Noise(i+84))*speed;
                    Vector2 at=p+Point(angle,dist*unit,.72f)-Vector2.up*77*scale*release*release;
                    if(Abs(at.x-heart.x)<49*unit && at.y<heart.y+87*unit)continue;
                    Jewel(at,Point(angle+elapsed*(i%2==0?6:-6),unit*(5+9*Noise(i))*(1-release)),
                        5*(1-release),i%3==0 ? Rose : Sun);
                }
            }
            if (born<=0) return;
            Band(p,41*scale,81*scale,1,Alpha(Rose,0),Alpha(Rose,.38f*born),48);
            Band(p,81*scale,144*scale,1,Alpha(Rose,.38f*born),Alpha(Rose,0),48);
            Ring(p,(37+41*born)*scale,1,1.8f,Alpha(Brass,born));
            for(int i=0;i<32;i++)
            {
                float a=Turn*i/32+time*.68f;
                Spark(p+Point(a,83*scale),(i%4==0?5:2)*born,Ivory);
            }
        }
    }
}
