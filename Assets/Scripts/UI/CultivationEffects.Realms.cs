using PhamNhanVanDao.Core;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.UI
{
    internal sealed partial class CultivationEffects
    {
        private static readonly Color Jade = new Color32(77,255,177,255), Azure = new Color32(65,226,255,255);
        private static readonly Color Fire = new Color32(255,76,43,255), Sun = new Color32(255,178,40,255);
        private static readonly Color Rose = new Color32(255,123,191,255), Void = new Color32(6,5,26,255);
        private static readonly Color Amethyst = new Color32(174,103,255,255), Turquoise = new Color32(40,242,224,255);

        private static Color RealmColor(Realm realm) => realm switch
        {
            Realm.LuyenKhi => Jade, Realm.TrucCo => Azure, Realm.KetDan => Sun,
            Realm.NguyenAnh => Rose, Realm.HoaThan => Turquoise, Realm.LuyenHu => Amethyst,
            Realm.HopThe => Ice, Realm.DaiThua => Fire, Realm.ChanTien => new Color32(255,215,114,255),
            _ => CultivationScreen.Mint
        };

        private float opacity, scale;
        private float Unfold => session.Phase switch
        {
            CultivationPhase.Channel => SmoothStep(0,1,session.TimeInPhase/1.15f),
            CultivationPhase.Thunder => 1,
            CultivationPhase.Success => SmoothStep(0,1,(session.ResultSeconds-session.TimeInPhase)/(session.Manifesting ? .65f : 1.38f)),
            _ => 0
        };
        private float Triumph => session.Phase==CultivationPhase.Success ? session.TimeInPhase : 0;
        private float Arrival => session.Revelation ? SmoothStep(0,1,Triumph/session.CrestTime) : 0;
        private float Return => session.Homecoming;
        private float Merge => FusionAt(Triumph);
        private float FusionAt(float seconds) => SmoothStep(0,1,InverseLerp(-1.54f,0,seconds-session.CrestTime));
        private Vector2 At(float x,float y) => heart+new Vector2(x,y)*scale;
        private float CoreRise => SmoothStep(0,1,InverseLerp(Cultivation.CoreLiftStart,Cultivation.CoreAtApex,Triumph));
        private float SpiritBirth => SmoothStep(0,1,InverseLerp(Cultivation.CoreBreak,Cultivation.SpiritFormed,Triumph));
        // The golden pearl returns along the right of the face. It follows that path back out at birth.
        private Vector2 LotusSoul => new(104*Sin(PI*CoreRise)+8*Sin((Triumph-Cultivation.CoreBreak)*1.86f)*SpiritBirth,
            Lerp(-40,172,CoreRise)+6*Sin((Triumph-Cultivation.CoreBreak)*2.64f)*SpiritBirth-42*Return);
        private Vector2 GoldenSeat => new(104*Sin(PI*Return),Lerp(128+42*Arrival+5*Sin(time*2.2f),-37,Return));
        private Vector2 TwinSoul(int sign)
        {
            return new Vector2(sign*(208+21*Cos(time*1.53f)),sign*Sin(time*1.53f)*48)*(1-Merge);
        }

        private readonly Image[] spirits = new Image[2];
        private readonly RawImage[] cranes = new RawImage[6];
        public void SetHero(Sprite portrait, Texture map)
        {
            sectTexture = map;
            HideReflections();
            MaskPlayer(mirrorMaterial,portrait);
            if (projection) projection.enabled=false;
            ResetPixelEffects();
            MaskPlayer(pixelMaterial,portrait);
            MaskPlayer(skyMaterial,portrait);
            for(int i=0;i<spirits.Length;i++)
            {
                if (!spirits[i])
                {
                    var r = UiKit.Rect("Nguyên thần",transform,anchor,Vector2.one*.5f,Vector2.zero,Vector2.zero);
                    spirits[i] = UiKit.Paint(r, Color.white);
                    spirits[i].preserveAspect=true;
                }
                spirits[i].sprite=portrait;
                spirits[i].enabled=false;
            }
        }

        // Configure child graphics before the layout pass, never inside OnPopulateMesh.
        private void PlaceSpirits()
        {
            float open=Unfold;
            Realm realm=session.Path.To;
            bool evolving=open>0 && session.Path.Major && realm==Realm.HoaThan;
            bool infant=open>0 && session.Birth && SpiritBirth>0;
            bool twin=open>0 && session.Path.Major && realm==Realm.HopThe;
            float k = rectTransform.rect.height*relativeHeight/166;
            if (pixelStage) pixelStage.localScale=new Vector3(k,k,1);
            PlaceProjection(infant,evolving,k);
            PlaceReflections(evolving,k);
            for(int i=0;i<spirits.Length;i++)
            {
                Image body=spirits[i];
                if (!body) continue;
                int sign=i*2-1;
                float fade=twin ? 1-SmoothStep(0,1,InverseLerp(.53f,1,Merge)) : 1;
                body.enabled=body.sprite && (twin && fade>0);
                if(!body.enabled)continue;
                Color tint=i==0 ? Azure : new Color(1,.52f,.36f);
                body.color=Alpha(tint,open*fade*.81f);
                var r=body.rectTransform;
                r.anchorMin=r.anchorMax=anchor;
                r.anchoredPosition=(Vector2.up*83+TwinSoul(sign))*k;
                r.sizeDelta=Vector2.one*(183*k*open);
            }
            bool fly=realm==Realm.ChanTien && session.Revelation && session.CrestAge> -1.36f && open>0;
            for(int i=0;i<cranes.Length;i++)
            {
                var bird=cranes[i];
                if(!fly) { if(bird)bird.enabled=false; continue; }
                if(!bird)
                {
                    var rt=UiKit.Rect("Tiên hạc",transform,anchor,Vector2.one*.5f,Vector2.zero,Vector2.zero);
                    bird=cranes[i]=rt.gameObject.AddComponent<RawImage>();
                    bird.texture=Resources.Load<Texture2D>("SkillTrial/PixelFX/Crane");
                    bird.raycastTarget=false;
                }
                int sign=i%2==0 ? -1 : 1;
                int row=i/2;
                float age=Clamp01((session.CrestAge+1.36f-row*.44f)/3.61f);
                bird.enabled=bird.texture && age>0 && age<1;
                if(!bird.enabled)continue;
                int frame=(int)(time*11+i*1.4f)%8;
                bird.uvRect=new Rect(frame/8f,0,1/8f,1);
                bird.color=Alpha(Color.white,SmoothStep(0,1,age*5)*SmoothStep(0,1,(1-age)*3)*open);
                var r=bird.rectTransform;
                r.localScale=new Vector3(sign,1,1);
                r.anchorMin=r.anchorMax=anchor;
                r.sizeDelta=Vector2.one*((108-11*row)*(1+age*.51f)*k);
                float height=26+279*SmoothStep(0,1,(age-.17f)/.76f)-row*41+12*Sin(age*Turn+i);
                r.anchoredPosition=new Vector2(sign*(112+643*age),83+height)*k;
            }
        }

        private void DrawRealm(Color element)
        {
            scale=unit;
            switch(session.Path.To)
            {
                case Realm.LuyenKhi: OpenMeridians(); break;
                case Realm.TrucCo: JadeFoundation(); break;
                case Realm.KetDan: GoldenCore(); break;
                case Realm.NguyenAnh: NascentSoul(); break;
                case Realm.HoaThan: Incarnation(); break;
                case Realm.LuyenHu: Rift(); break;
                case Realm.HopThe: Duality(); break;
                case Realm.DaiThua: SwordCourt(); break;
                case Realm.ChanTien: HeavenGate(); break;
            }
            // The base follows the feet even during the final ascension.
            if(session.Path.To is Realm.LuyenKhi or Realm.NguyenAnh or Realm.HoaThan) return;
            Vector2 p=feet-Vector2.up*7*unit;
            Glow(p,140,.26f,element,.47f);
            if (session.Path.To is Realm.TrucCo or Realm.HopThe or Realm.ChanTien) return;
            Ring(p,94*unit,.18f,1.5f,Alpha(Ivory,.72f));
        }

        private void Glow(Vector2 p,float radius,float aspect,Color tone,float alpha) =>
            Band(p,0,Max(0,radius)*scale,aspect,Alpha(tone,alpha),Alpha(tone,0),28);

        // A tapered silk stroke with a bright lip, a shaded back and transparent wake.
        private void Silk(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float width,Color tone,int count=20)
        {
            Vector2 low=a,high=a,middle=a;
            for(int j=1;j<=count;j++)
            {
                float t=(float)j/count, v=1-t;
                Vector2 p=a*(v*v*v)+b*(3*v*v*t)+c*(3*t*t*v)+d*(t*t*t);
                Vector2 perp=Vector2.Perpendicular((p-middle).normalized)*(Sin(t*PI)*width*scale);
                Vector2 l=p-perp,h=p+perp;
                var edge=Color.Lerp(tone,Ivory,.49f);
                Quad(low,l,p,middle,Alpha(tone,0),Alpha(tone,0),tone,tone);
                Quad(middle,p,h,high,edge,edge,Alpha(tone,.11f),Alpha(tone,.11f));
                Streak(middle,p,1.35f,Alpha(Ivory,.9f));
                low=l; high=h; middle=p;
            }
        }

        private void Jewel(Vector2 p,Vector2 axis,float halfWidth,Color color)
        {
            Vector2 v=Vector2.Perpendicular(axis.normalized)*halfWidth*scale;
            var shadow=Color.Lerp(Void,color,.31f);
            Quad(p-axis,p-v,p+axis,p,shadow,color,Ivory,color);
            Quad(p-axis,p,p+axis,p+v,shadow,color,color,shadow);
            Streak(p-v,p+axis,1.6f,Ivory);
            Streak(p+v,p-axis,1.2f,color);
            Streak(p-axis,p+axis,1,Alpha(Ivory,.58f));
        }

        // A gust carries leaves inward. As the channels open, the same leaves ride the updraft.
        private void OpenMeridians()
        {
            float clear=1-Return;
            for(int i=0;i<24;i++)
            {
                float f=Repeat(Noise(i+28)+time*(.17f+.05f*Noise(i)),1);
                float a=Noise(i)*Turn+f*3.7f;
                float x=Cos(a)*(124+(1-Arrival)*147+81*f);
                float y=-120+f*(218+127*Arrival)+18*Sin(3*a);
                if (Abs(x)<64 && y<94) continue;
                float lit=Sin(f*PI)*clear;
                Vector2 p=At(x,y);
                if (i%3==0) Spark(p,lit*6*scale,Ivory);
                else
                {
                    Vector2 axis=Point(a+time,scale*(6+9*Noise(73+i))*lit);
                    Vector2 v=Vector2.Perpendicular(axis)*(.32f+.22f*Sin(a*2));
                    Quad(p-axis,p+v,p+axis,p,new Color(.2f,.63f,.39f),Jade,Ivory,Jade);
                    Quad(p-axis,p,p+axis,p-v,Jade,Alpha(Ivory,.84f),Jade,new Color(.1f,.58f,.32f));
                }
            }
            if(!session.Revelation) return;
            for(int i=0;i<3;i++)
            {
                float u=Clamp01((Triumph-.34f*i)/2.12f);
                int sign=i%2==0 ? 1 : -1;
                float x=sign*(117+33*Sin(u*PI));
                float y=Lerp(-112,123,u);
                float old=opacity;
                opacity*=.47f*Sin(u*PI);
                Silk(At(.67f*x,y),At(x*1.75f,y+59),At(x*.58f,y+106),At(x,y+163),5,Jade);
                opacity=old;
            }
        }

        private float PillarRise(int row) => session.Revelation ?
            SmoothStep(0,1,(Triumph-row*.46f)/(session.CrestTime-.92f))*(1-Return) : 0;

        private void JadeFoundation()
        {
            var foot=At(0,-108);
            for(int i=0;i<3;i++)
            {
                float lift=PillarRise(i);
                Vector2 p=foot+Vector2.down*i*13*unit;
                float r=(138+76*i)*unit;
                Band(p,r*.86f,r,.18f,Alpha(Azure,0),Alpha(Azure,.14f+.27f*lift),8);
                Band(p,r-2,r,.18f,Alpha(Ice,.44f+.54f*lift),Alpha(Azure,.82f),8);
                for(int side=-1;side<=1;side+=2)
                {
                    float latched=SmoothStep(0,1,(lift-.52f)*2.08f);
                    if(latched<=0)continue;
                    var at=At(side*(142+84*i),-85-15*i);
                    Glow(at,67,.25f,Azure,latched*.68f);
                    Ring(at,(39+24*latched)*unit,.19f,1.5f,Alpha(Ice,latched));
                }
            }
        }

        private float GoldRadius => (15+38*Arrival+1.5f*Sin(time*3.4f))*(1-.91f*Return);
        private float FireGather => session.Revelation ? SmoothStep(0,1,InverseLerp(-2.12f,0,session.CrestAge)) : 0;
        private Vector2 Ember(int i,float trail)
        {
            float u=Clamp01(FireGather-trail*.095f);
            float a=i*Turn/3+time*1.53f+u*2.81f-trail*.76f;
            return Vector2.Lerp(new Vector2(0,16),GoldenSeat,u)+Point(a,233*(1-u),.57f);
        }

        private void GoldenCore()
        {
            var sun=heart+GoldenSeat*scale;
            float old=opacity;
            opacity*=1-Return;
            CoreOrb(sun,GoldRadius*scale);
            if (session.Revelation && FireGather<1)
            {
                opacity*=.76f*(1-FireGather*FireGather);
                for(int i=0;i<3;i++)
                {
                    Vector2 Tail(float f) => heart+Ember(i,f)*scale;
                    Silk(Tail(1),Tail(.67f),Tail(.33f),Tail(0),9,i==0?Fire:i==1?Sun:Brass);
                }
            }
            opacity=old;
        }

        private void CoreOrb(Vector2 sun,float r)
        {
            if (r<.01f) return;
            Band(sun,r*.99f,r*2.25f,1,Alpha(Sun,.69f),Alpha(Fire,0),48);
            for(int i=0;i<36;i++)
            {
                var dir=Point(Turn*i/36+.27f*time,1);
                Streak(sun+dir*r*1.15f,sun+dir*r*(1.26f+.62f*Noise(i)),i%3==0?2:1,Alpha(Brass,.84f));
            }
            Ring(sun,r*1.14f,1,2,Ivory);
            Spark(sun+new Vector2(-.43f,.62f)*r,r*.22f,Color.white);
            for(int i=0;i<3;i++)
            {
                float a=i*Turn/3+time*2;
                var p=sun+Point(a,r*1.14f);
                Spark(p,r*.17f,Ivory);
            }
        }

    }
}
