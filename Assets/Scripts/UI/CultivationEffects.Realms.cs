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

        private float opacity, scale, flourish;
        private float Unfold => session.Phase switch
        {
            CultivationPhase.Channel => SmoothStep(0,1,session.TimeInPhase/1.15f),
            CultivationPhase.Thunder => 1,
            CultivationPhase.Success => SmoothStep(0,1,(session.ResultSeconds-session.TimeInPhase)/.65f),
            _ => 0
        };
        private float Triumph => session.Phase==CultivationPhase.Success ? session.TimeInPhase : 0;
        private Vector2 At(float x,float y) => heart+new Vector2(x,y)*scale;
        private float CoreRise => SmoothStep(0,1,InverseLerp(Cultivation.CoreLiftStart,Cultivation.CoreAtApex,Triumph));
        private float SpiritBirth => SmoothStep(0,1,InverseLerp(Cultivation.CoreBreak,Cultivation.SpiritFormed,Triumph));
        private Vector2 LotusSoul => new(8*Sin((Triumph-Cultivation.CoreBreak)*1.86f)*SpiritBirth,
            Lerp(-40,147,CoreRise)+8*Sin((Triumph-Cultivation.CoreBreak)*2.64f)*SpiritBirth);
        private Vector2 TwinSoul(int sign)
        {
            float merge = SmoothStep(0,1,(Triumph-.84f)/1.72f);
            return new Vector2(sign*(213+23*Cos(time*1.76f))*(1-merge),sign*Sin(time*1.76f)*46*(1-merge));
        }

        private readonly Image[] spirits = new Image[2];
        private readonly RawImage[] cranes = new RawImage[6];
        public void SetHero(Sprite portrait)
        {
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
            for(int i=0;i<spirits.Length;i++)
            {
                Image body=spirits[i];
                if (!body) continue;
                int sign=i*2-1;
                float fade=twin ? 1-SmoothStep(0,1,(Triumph-1.5f)/.88f) : 1;
                body.enabled=body.sprite && (twin && fade>0);
                if(!body.enabled)continue;
                Color tint=i==0 ? Azure : new Color(1,.52f,.36f);
                body.color=Alpha(tint,open*fade*.81f);
                var r=body.rectTransform;
                r.anchorMin=r.anchorMax=anchor;
                r.anchoredPosition=(Vector2.up*83+TwinSoul(sign))*k;
                r.sizeDelta=Vector2.one*(183*k*open);
            }
            bool fly=realm==Realm.ChanTien && Triumph>.2f && open>0 && session.Path.Major;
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
                float age=Clamp01((Triumph-.2f-row*.38f)/3.25f);
                bird.enabled=bird.texture && age>0 && age<1;
                if(!bird.enabled)continue;
                int frame=(int)(time*11+i*1.4f)%8;
                bird.uvRect=new Rect(frame/8f,0,1/8f,1);
                bird.color=Alpha(Color.white,Sin(age*PI)*open);
                var r=bird.rectTransform;
                r.localScale=new Vector3(-sign,1,1);
                r.anchorMin=r.anchorMax=anchor;
                r.sizeDelta=Vector2.one*((112-20*row)*k);
                r.anchoredPosition=new Vector2(sign*(640-520*age),118+153*age-row*63+33*Sin(age*Turn))*k;
            }
        }

        private void DrawRealm(Color element)
        {
            scale=unit;
            flourish=SmoothStep(0,1,Triumph/1.06f);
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
            Glow(p,140,.26f,element,.63f);
            Ring(p,107*unit,.22f,1.8f,Ivory);
            for(int i=0;i<24;i++)
            {
                Vector2 d=Point(i*Turn/24+time*.43f,unit,.22f);
                Streak(p+d*110,p+d*(i%3==0 ? 129 : 116),2,element);
            }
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

        private void OpenMeridians()
        {
            for(int i=0;i<30;i++)
            {
                float f=Repeat(Noise(i+28)+time*.33f,1);
                float a=Noise(i)*Turn+f*2;
                var p=heart+Point(a,(89+244*(1-f))*scale,.71f);
                Spark(p,Sin(f*PI)*5*scale,Alpha(Jade,Sin(f*PI)));
            }
        }

        private void JadeFoundation()
        {
            float k=Unfold;
            float rise=(1-k)*110;
            for(int i=0;i<3;i++)
            {
                Vector2 baseAt=At(0,-147+i*19-rise);
                float r=(298-27*i+flourish*24)*scale;
                Band(baseAt,r*.82f,r,.15f,Alpha(Azure,0),Alpha(Azure,.29f),8);
                Band(baseAt,r-2,r,.15f,Alpha(Ivory,.7f),Azure,8);
            }
        }

        private float GoldRadius => 26+31*SmoothStep(0,1,Triumph/1.8f)+2*Sin(time*4)+
            (session.Revelation ? session.Recoil*38 : 0);
        private void GoldenCore()
        {
            var sun=At(0,124+29*flourish+5*Sin(time*2.6f));
            CoreOrb(sun,GoldRadius*scale);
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
