using PhamNhanVanDao.Core;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.UI
{
    internal sealed partial class CultivationEffects
    {
        // The small soul at the end of the previous breakthrough and the growing body share one portrait.
        private RawImage projection;
        private Material spiritMaterial;
        private Sprite foreground;
        private float ViewHeight => 166/Max(.01f,relativeHeight);
        private float ViewAspect => rectTransform.rect.width/Max(1,rectTransform.rect.height);
        private float Presence => session.Manifesting ?
            1-session.Rite.Ramp(7.24f,8.02f)+session.Rite.Giant : 1;
        private float ApotheosisPulse => Max(session.Rite.Strike(Cultivation.BodyFormed,4),session.Recoil);
        private float SpiritPower => session.Manifesting ? 1 : Clamp01((session.Strikes+
            (session.Impact ? 0 : session.BoltProgress))/6f);
        private float ReturnShot => session.Rite.Ramp(25.65f,26.72f);
        private Vector2 SpiritCenter
        {
            get
            {
                float y=Lerp(210,285,Unfold)+6*Sin(time*2.1f);
                if(session.Manifesting)
                {
                    var r=session.Rite;
                    y=Lerp(y,ViewHeight*(.218f-.052f*session.BodyGrowth),r.Ramp(0,Cultivation.SpiritRisen));
                    if(r.Time>10) y=ViewHeight*Lerp(-.12f,.296f-.092f*ReturnShot,r.Giant);
                }
                return Vector2.up*(y-83);
            }
        }
        private float SpiritHeight => !session.Manifesting ? 90+40*SpiritPower :
            Triumph<10 ? Lerp(130,ViewHeight*.523f,session.BodyGrowth) :
            ViewHeight*(.92f-.256f*ReturnShot)*Lerp(.38f,1,session.Rite.Giant);

        private void PlaceProjection(bool infant,bool evolving,float k)
        {
            if (!infant && !evolving)
            {
                if (projection) projection.enabled=false;
                return;
            }
            if (!projection)
            {
                // Share the portrait and dye shader with the inventory.
                var front=Resources.Load<Texture2D>("SkillTrial/HeroFront");
                var shader=Resources.Load<Shader>("SkillTrial/AirborneHero");
                var panel=UiKit.Rect("Pháp thân bản mệnh",transform.parent,anchor,Vector2.one*.5f,Vector2.zero,Vector2.zero);
                panel.SetSiblingIndex(transform.GetSiblingIndex());
                projection=panel.gameObject.AddComponent<RawImage>();
                projection.texture=front;
                projection.raycastTarget=false;
                spiritMaterial=new Material(shader);
                spiritMaterial.EnableKeyword("HERO_SPIRIT");
                spiritMaterial.SetFloat("_Preview",1);
                spiritMaterial.SetFloat("_Lift",0);
                projection.material=spiritMaterial;
            }
            if (foreground!=spirits[0].sprite)
            {
                foreground=spirits[0].sprite;
                MaskPlayer(spiritMaterial,foreground);
            }
            float h=infant ? (24+99*SpiritBirth)*(1-.66f*Return) : SpiritHeight;
            float w=h*projection.texture.width/projection.texture.height;
            Vector2 middle=Vector2.up*83+(infant ? LotusSoul : SpiritCenter);
            var rect=projection.rectTransform;
            rect.anchorMin=rect.anchorMax=anchor;
            rect.anchoredPosition=middle*k;
            rect.sizeDelta=new Vector2(w,h)*k;
            projection.enabled=infant || Presence>.002f;
            projection.color=Alpha(Color.white,infant ? SpiritBirth*Unfold*(1-Return*Return) : Unfold*Presence);
            spiritMaterial.SetFloat("_Robe",session.Player.bag.robe);
            spiritMaterial.SetFloat("_Vision",infant ? 0 : 1);
            spiritMaterial.SetVector("_SpiritRect",new Vector4(middle.x-.5f*w,middle.y-.5f*h,w,h));
            spiritMaterial.SetVector("_SpiritLight",new Vector4(infant ? 0 : SpiritPower,time,ApotheosisPulse,
                evolving && session.Manifesting ? session.CrestAge : -10));
        }

        private void Incarnation()
        {
            float save=opacity;
            var r=session.Rite;
            float height=rectTransform.rect.height;
            Vector2 center=heart+SpiritCenter*unit;
            float h=SpiritHeight*unit;
            float growth=session.BodyGrowth;
            var light=Color.Lerp(Brass,Starlight,SpiritPower);
            opacity=Unfold*Presence;
            if (opacity>0)
            {
                if(growth<1)
                {
                    // Filament joining the small soul to the seated body throughout the trial.
                    opacity*=1-growth;
                    Streak(heart,center,8*unit,Alpha(light,.34f));
                    Streak(heart,center,1.65f,Ivory);
                    for (int i=0;i<15;i++)
                    {
                        float u=Repeat(time*.56f+i*.618f,1);
                        Vector2 at=Vector2.Lerp(heart,center,u);
                        Spark(at+Vector2.right*Sin(time*6+i)*12*unit,4*unit*Sin(PI*u),light);
                    }
                    Glow(center,.92f*SpiritHeight,1,light,.43f);
                    Ring(center,h*.562f,1,1.4f,Alpha(Ivory,.79f));
                }
                if(growth>0)
                {
                    opacity=Unfold*Presence*growth;
                    Vector2 halo=center+Vector2.up*(h*.15f);
                    float radius=h*.314f;
                    HaloBand(halo,radius*.82f,radius,Alpha(light,0),Alpha(light,.21f));
                    HaloBand(halo,radius,radius*1.36f,Alpha(light,.21f),Alpha(light,0));
                    HaloBand(halo,radius-2,radius,Ice,Ivory);
                    HaloBand(halo,radius*1.057f-1,radius*1.057f,Starlight,Ice);
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        CelestialSilk(center,h,sign,1);
                        if (r.Mirror>0)
                        {
                            float original=opacity;
                            opacity*=.26f*r.Mirror;
                            CelestialSilk(2*feet-center,h,sign,-1);
                            opacity=original;
                        }
                    }
                    var crown=center+Vector2.up*h*.382f;
                    Glow(crown,SpiritHeight*.097f,1,Ice,.37f+.44f*ApotheosisPulse);
                    Spark(crown,h*(.02f+.027f*ApotheosisPulse),Ivory);
                }
            }
            if (session.Manifesting)
            {
                opacity=Unfold;
                if (r.Array>0) EightSigns(height);
                if (r.Time>20 && r.Time<28.72f) HeavenlyFissures(height);
                opacity=Unfold;
                StarRain(height);
            }
            opacity=save;
        }

        private void CelestialSilk(Vector2 center,float h,int side,int flip)
        {
            // Two long ribbons unfurl from each shoulder and curl back in the updraft.
            Vector2 P(float x,float y) => center + new Vector2(x*side,y*flip)*h;
            float breath=Sin(time*2.27f+side*.27f)*.037f;
            float f=h/unit;
            float spread=.77f+.23f*session.Rite.Ramp(3.46f,5.42f);
            for (int row=0;row<2;row++)
            {
                float y=row==0 ? .038f : -.13f;
                float d=row==0 ? .63f : .48f;
                float width=(row==0 ? .031f : .019f)*f;
                var end=P(d*spread,y+breath);
                var inward=P((d-.164f)*spread,y+.083f+breath);
                Silk(P(.149f,-.062f-row*.058f),P(.36f,-.164f+breath),
                    P(.34f,y+.208f-breath),end,width,Starlight,24);
                Silk(end,P((d+.136f)*spread,y-.154f+breath),P(d*spread,y+.31f+breath),inward,
                    width*.89f,Ice,24);
                Silk(inward,P((d-.25f)*spread,y+.01f+breath),P((d-.082f)*spread,y-.03f+breath),
                    P((d-.122f)*spread,y+.063f+breath),width*.54f,Starlight);
                Spark(inward,h*.013f,Color.white);
            }
            for(int i=0;i<22;i++)
            {
                float u=Repeat(Noise(i+425)+time*.135f,1);
                var p=P(.21f+u*.415f,.093f*Sin(9*u+time*1.6f)+Noise(i+127)*.27f-.15f);
                Spark(p,h*.006f*Sin(u*PI),i%3==0?Ivory:Ice);
            }
        }

        private void EightSigns(float height)
        {
            var r=session.Rite;
            float before=opacity;
            for(int i=0;i<8;i++)
            {
                var pos=Seat(i,out float h,out float a);
                if(a<=.002f)continue;
                opacity=before*a;
                var tint=Aspects[i];
                var s=feet+pos*unit;
                var basePoint=s-Vector2.up*h*.307f*unit;
                float radius=h*.403f*unit;
                var chest=s-Vector2.up*radius*.08f;
                Glow(chest,h*.65f,1,tint,.25f);
                Ring(basePoint,radius*1.18f,.31f,2,tint);
                Ring(basePoint,radius*.98f,.31f,1,Ivory);
                HaloBand(chest,radius*.78f,radius,Alpha(tint,0),Alpha(tint,.32f));
                HaloBand(chest,radius-1.5f,radius,tint,Ivory);
                Vector2 ray=Vector2.Lerp(heart,basePoint,.14f);
                Streak(ray,basePoint,1.47f,Alpha(tint,.65f));
                for(int j=0;j<5;j++)
                {
                    float u=Repeat(time*(.45f+r.Return(i))+j*.2f+i*.115f,1);
                    var p=Vector2.Lerp(basePoint,ray,u);
                    Spark(p,Sin(PI*u)*height*.005f,tint);
                }
                for (int j=0;j<11;j++)
                {
                    float angle=-.41f+j*(PI+.82f)/10;
                    var axis=Point(angle,radius);
                    var p=chest+axis;
                    float beat=.89f+.11f*Sin(time*3+j*1.4f);
                    // Each seat carries its own crest: flames, sun, clouds, crescent, ice, blades, silk, pearls.
                    switch(i)
                    {
                        case 0:
                            Silk(p-axis*.24f,p+axis*.61f,p+Vector2.Perpendicular(axis)*.37f,
                                p+axis*(.57f*beat),h*.048f,tint,10);
                            break;
                        case 1:
                            Jewel(p+axis*.26f,axis*(j%2==0?.48f:.32f)*beat,h*.045f,tint);
                            break;
                        case 2:
                            Spark(p+axis*.25f,radius*(j%2==0?.24f:.09f)*beat,tint);
                            Ring(p+axis*.23f,radius*.121f,1,1,Ice);
                            break;
                        case 3:
                            if (j==0) HaloBand(chest+Vector2.up*.17f*radius,radius*1.15f,radius*1.33f,Alpha(tint,0),Ivory);
                            Spark(p+axis*.34f,radius*.075f*beat,Ice);
                            break;
                        case 4:
                            Jewel(p+axis*.23f,axis*(.49f+.26f*Sin(angle))*beat,h*.031f,tint);
                            Streak(p+axis*.36f,p+axis*.96f,1.1f,Ice);
                            break;
                        case 5:
                            if(j==5)break;
                            Silk(chest+axis*.67f,p,p+axis*.45f,
                                p+axis*.42f+Vector2.up*radius*.56f*beat,h*.048f,tint,10);
                            break;
                        case 6:
                            if(j==5)for(int side=-1;side<=1;side+=2)CelestialSilk(s,h*unit,side,1);
                            break;
                        default:
                            if(j%2==1)break;
                            var pearl=p+axis*.38f*beat;
                            Glow(pearl,h*.148f,1,tint,.82f);
                            Ring(pearl,radius*.18f,1,1.3f,Ivory);
                            Spark(pearl,radius*.11f,Ivory);
                            break;
                    }
                }
            }
            opacity=before;
        }

        private void HeavenlyFissures(float height)
        {
            var r=session.Rite;
            float show=r.Window(20.82f,22.61f,28.06f,28.72f);
            if(show<=0)return;
            float before=opacity;
            float impact=r.Ramp(23.53f,24.99f);
            float radius=height*r.Radius(ViewAspect);
            for(int k=0;k<8;k++)
            {
                // Pull the upper forks back before the face rises. The two flanks stay open to the sky.
                float withdraw=k==0 || k==4 ? 0 : r.Ramp(22.27f,24.56f);
                if (withdraw>=1) continue;
                opacity=before*show*(1-withdraw);
                float angle=k*PI*.25f+.053f;
                var dir=Point(angle,1);
                var normal=Vector2.Perpendicular(dir);
                float advance=r.Ramp(20.75f+.15f*(k%3),22.68f+.14f*(k%3));
                var origin=heart+dir*height*1.19f;
                var end=heart+dir*height*(.86f*(1-advance)+.161f+.52f*withdraw);
                end=Vector2.Lerp(end,feet+dir*radius*(1.03f+withdraw),impact);
                Vector2 last=origin;
                float w=height*(.0035f+.001f*Sin(k+time*2));
                Vector2 prev=normal*w;
                for(int j=1;j<=23;j++)
                {
                    float f=j/23f;
                    var p=Vector2.Lerp(origin,end,f)+normal*((Noise(j+k*72)-.5f)*height*.082f*Sin(PI*f));
                    var lip=normal*w*(.3f+Noise(j+81*k)-.21f*f);
                    Fracture(last,p,prev,lip);
                    if(j%4==0)
                    {
                        var b=p+dir*.056f*height+normal*(Noise(j*2+k)-.5f)*height*.17f;
                        Streak(p,b,1.45f,Ice);
                        Streak(b,b+dir*.04f*height,1.1f,Starlight);
                    }
                    last=p;
                    prev=lip;
                }
                Spark(end,height*.008f,Ivory);
                if (impact<1) Streak(end,Vector2.Lerp(heart,end,.66f),1.4f,Alpha(Ice,.69f*(1-impact)));
            }
            if(impact>0)
            {
                opacity=before*show*impact;
                Vector2 last=default,outer=default;
                const int segments=97;
                for(int i=0;i<=segments;i++)
                {
                    float angle=i*Turn/segments;
                    float offset=Noise(i%segments+303);
                    var lip=Point(angle,height*(.0035f+.005f*offset),.62f);
                    var p=feet+Point(angle,radius*(1.039f+.058f*Sin(angle*7)+.064f*offset),.504f);
                    opacity=before*show*impact*(1-SmoothStep(0,1,(Sin(angle)-.5f)*2.38f));
                    if(i>0)Fracture(last,p,outer,lip);
                    if(i%6==0)Spark(p,height*.007f,Ivory);
                    last=p;
                    outer=lip;
                }
            }
            opacity=before;
        }

        private void Fracture(Vector2 a,Vector2 b,Vector2 start,Vector2 end)
        {
            // Use the same section at both ends of adjacent quads to avoid breaks at corners.
            Streak(a,b,(start.magnitude+end.magnitude)*4+5,Alpha(Starlight,.19f));
            Vector2 da=start.normalized*1.65f,db=end.normalized*1.65f;
            Quad(a-start-da,a+start+da,b+end+db,b-end-db,Ice,Starlight,Ice,Starlight);
            Quad(a-start,a+start,b+end,b-end,Void,Void,Void,Void);
            Spark((a+b)*.5f,1.45f,Ice);
        }

        private void StarRain(float height)
        {
            var r=session.Rite;
            float early=r.Window(.6f,1.37f,2.37f,3.5f);
            float rise=r.Window(8,8.63f,11.1f,11.86f);
            float burst=r.Ramp(27.96f,29.86f);
            if (early>0 || burst>0 || rise>0)
            for(int i=0;i<153;i++)
            {
                float seed=Noise(i+78);
                float u=Repeat(Noise(i+75)+time*.33f,1);
                if(rise>0)
                {
                    float x=Noise(i+326)-.5f;
                    var q=rectTransform.rect.center+new Vector2(x,.56f*x+.41f*u)*height;
                    var c=Alpha(i%3==0 ? Ivory : Ice,rise*Sin(PI*u));
                    Streak(q,q+Vector2.up*.054f*height*seed,1.3f,c);
                    Spark(q,height*.008f*seed,c);
                }
                else
                {
                    float a=Turn*Noise(421+i);
                    float flight=burst>0 ? Pow(burst,.44f) : 1.14f-early;
                    var at=feet+Point(a,(.044f+flight*seed*1.16f)*height,.76f);
                    var tint=Alpha(i%2==0 ? Ice : Ivory,burst>0 ? 1-burst : early);
                    Spark(at,height*(.002f+.004f*seed),tint);
                    Streak(at,at+Point(a,.026f*height*(1-burst)),1.1f,tint);
                }
            }
        }

        private void HaloBand(Vector2 origin,float inner,float outer,Color low,Color high)
        {
            const int steps=108;
            Vector2 previous=Point(-PI*.25f,1);
            float last=0;
            for(int i=1;i<=steps;i++)
            {
                Vector2 next=Point(PI*(1.5f*i/steps-.25f),1);
                float fade=SmoothStep(0,1,Min(i,steps-i)/8f);
                Quad(origin+previous*inner,origin+next*inner,origin+next*outer,origin+previous*outer,
                    Alpha(low,last*low.a),Alpha(low,fade*low.a),Alpha(high,fade*high.a),Alpha(high,last*high.a));
                previous=next;
                last=fade;
            }
        }
    }
}
