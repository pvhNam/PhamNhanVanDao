using PhamNhanVanDao.Player;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.World
{
    // Unscaled, local animation. It never changes gear, enters combat or spends qi.
    internal sealed class WeaponPreview : MonoBehaviour
    {
        PlayerSpriteAnimation frames;
        RawImage hero;
        WeaponLook look;
        readonly RawImage[] props=new RawImage[2];
        readonly Image[] aura=new Image[2];
        readonly Image[] sparks=new Image[4];
        RectTransform[] cord;
        Image ripple;
        RawImage bolt;
        float began;
        const float BodySize=266;
        const float Floor=321;

        T Layer<T>(string label) where T : Graphic
        {
            var rt=(RectTransform)new GameObject(label,typeof(RectTransform)).transform;
            rt.SetParent(transform,false);
            rt.anchorMin=rt.anchorMax=new Vector2(0,1);
            var layer=rt.gameObject.AddComponent<T>();
            layer.raycastTarget=false;
            return layer;
        }

        internal void Setup(PlayerSpriteAnimation source,RawImage body,WeaponLook weapon)
        {
            frames=source; hero=body; look=weapon;
            hero.rectTransform.pivot=new Vector2(.5f,0);
            for(int i=0;i<(look.Form.Paired?2:1);i++)
            {
                var glow=aura[i]=Layer<Image>("Linh quang");
                glow.sprite=AmbienceSprites.SoftDot;
                glow.transform.SetSiblingIndex(hero.transform.GetSiblingIndex());
                var prop=props[i]=Layer<RawImage>("Binh khí "+i);
                prop.texture=look.Held;
                prop.material=WeaponLook.PixelMaterial;
                if(look.Ornament)
                {
                    for(int j=0;j<2;j++)
                    {
                        var spark=sparks[i*2+j]=Layer<Image>("Điểm sáng");
                        spark.sprite=look.Ornament;
                        spark.rectTransform.sizeDelta=Vector2.one*(j==0?11:8);
                    }
                }
            }
            if(look.Form.Style==HandStyle.Lash)
            {
                cord=new RectTransform[48];
                for(int i=0;i<cord.Length;i++)
                {
                    var part=Layer<Image>("Dải lụa");
                    part.color=i<24?new Color32(49,23,58,255):Color.Lerp(look.Tint,Color.white,.46f);
                    cord[i]=part.rectTransform;
                }
            }
            if(look.Form.Style==HandStyle.Shot)
            {
                bolt=Layer<RawImage>("Linh tiễn");
                bolt.texture=WeaponLook.Get(37).Flight.texture;
                bolt.material=WeaponLook.PixelMaterial;
                bolt.rectTransform.sizeDelta=new Vector2(98,98);
                bolt.rectTransform.localRotation=Quaternion.Euler(0,0,-90);
            }
            ripple=Layer<Image>("Dư âm");
            ripple.sprite=AmbienceSprites.Ring;
            began=Time.unscaledTime+1.25f;
            Sample(0);
        }

        internal void Replay() => began=Time.unscaledTime;
        void Update()
        {
            if(look==null) return;
            float clock=Time.unscaledTime-began;
            float t=clock<0?0:Repeat(clock,4.25f)/(1.13f*look.Form.Speed);
            Sample(t<1?t:0);
        }

        static Vector2 Axis(float a) => new(Cos(a*Deg2Rad),Sin(a*Deg2Rad));
        internal void Sample(float t)
        {
            bool active=t>0 && t<1;
            var style=look.Form.Style;
            int row=active?3:0;
            int column=active?WeaponLook.Step(style,t,0):0;
            Sprite frame=frames.PreviewFrame(row,column);
            var tex=frame.texture;
            var rect=frame.rect;
            float span=rect.height*.89f;
            hero.texture=tex;
            hero.uvRect=new Rect((rect.x+frame.pivot.x-span*.5f)/tex.width,
                (rect.y+rect.height*.075f)/tex.height,span/tex.width,span/tex.height);
            float lean=active?WeaponLook.Lean(style,t,0):0;
            var turn=Quaternion.Euler(0,0,-lean);
            float drive=SmoothStep(1,0,Abs(t-look.Beat(0))/.23f);
            float step=SmoothStep(0,1,Min(t/.15f,(1-t)/.19f));
            var basePoint=new Vector2(246-step*(look.Form.Ranged?81:68)+drive*12,-Floor+step*5);
            hero.rectTransform.localRotation=turn;
            hero.rectTransform.anchoredPosition=basePoint;
            ripple.enabled=false;
            if(bolt) bolt.enabled=false;
            for(int i=0;i<(look.Form.Paired?2:1);i++)
            {
                var pixel=PlayerSpriteAnimation.Palm(row,column,i==1);
                var palm=basePoint+(Vector2)(turn*((pixel-new Vector2(frame.pivot.x,rect.height*.075f))*(BodySize/span)));
                float phase=t-look.Beat(i);
                float hit=SmoothStep(1,0,Abs(phase)/.16f);
                float angle=active?look.Swing(phase,i,0):i==0?look.Rest:180-look.Rest;
                if(style==HandStyle.Chime) angle+=Sin(phase*32)*hit*(look.Key==26?24:6);
                if(style==HandStyle.Lyre) angle+=Sin(phase*49)*hit*6;
                // Keep the follow-through inside the raised dais.
                angle=DeltaAngle(0,angle);
                if(angle < -90) angle+=360;
                angle=Clamp(angle,-24,202);
                var dir=Axis(angle);
                var prop=props[i];
                prop.texture=look.Flight && active && phase>0 && phase<.41f ? look.Flight.texture : look.Held;
                var rt=prop.rectTransform;
                var flex=active?look.Flex(phase):Vector2.one;
                float height=look.PreviewHeight;
                float reach=height*(1-look.Palm/256f)*flex.y;
                float flight=0;
                if(active && style is HandStyle.Needle or HandStyle.Arrows)
                {
                    flight=InverseLerp(0,.31f,phase);
                    if(flight>0 && phase<.41f)
                    {
                        angle=i==0?7:-7;
                        dir=Axis(angle);
                        palm+=dir*(flight*Max(45,470-palm.x-reach));
                    }
                    prop.color=new Color(1,1,1,1-SmoothStep(0,1,(phase-.23f)/.08f)+SmoothStep(0,1,(phase-.41f)/.10f));
                }
                bool lash=cord!=null && phase>-.4f && phase<.43f;
                if(cord!=null)
                {
                    if(lash) DrawCord(palm+dir*(height*(74-look.Palm)/256f),phase);
                    else foreach(var p in cord) p.gameObject.SetActive(false);
                }
                float crop=lash?74/256f:1;
                rt.pivot=new Vector2(.5f,look.Palm/(256f*crop));
                rt.anchoredPosition=palm;
                rt.localRotation=Quaternion.Euler(0,0,angle-90);
                float width=height*look.Held.width/look.Held.height;
                float slice=lash?.145f:1;
                rt.sizeDelta=new Vector2(width*flex.x*slice,height*flex.y*crop);
                bool flip=i==1 && style==HandStyle.Gloves;
                prop.uvRect=new Rect(flip?1:(1-slice)*.5f,0,flip?-1:slice,crop);
                var glow=aura[i];
                glow.rectTransform.anchoredPosition=palm+dir*(lash?24:reach*.67f);
                glow.rectTransform.sizeDelta=Vector2.one*(.63f*height+hit*53);
                var tint=look.Tint;
                tint.a=(.23f+.31f*hit)*prop.color.a;
                glow.color=tint;
                if(look.Ornament)
                {
                    for(int j=0;j<2;j++)
                    {
                        var spark=sparks[i*2+j];
                        var uv=look.Glimmer(Time.unscaledTime+i*.33f,j,out Color col,out float tilt);
                        col.a*=prop.color.a*(lash?0:1);
                        spark.color=col;
                        spark.rectTransform.anchoredPosition=palm+(dir*uv.x+Vector2.Perpendicular(dir)*uv.y)*reach;
                        spark.rectTransform.localRotation=Quaternion.Euler(0,0,tilt);
                    }
                }
                if(active && i==0 && phase>0 && phase<.40f)
                {
                    float f=phase/.40f;
                    if(bolt)
                    {
                        bolt.enabled=true;
                        bolt.rectTransform.anchoredPosition=palm+new Vector2(50+f*158,10);
                        bolt.color=new Color(1,1,1,1-SmoothStep(0,1,(f-.61f)/.39f));
                    }
                    else if(style is not (HandStyle.Arrows or HandStyle.Needle))
                    {
                        ripple.enabled=true;
                        float r=33+f*89;
                        ripple.rectTransform.sizeDelta=new Vector2(look.Form.Ranged?r*.46f:r,r);
                        ripple.rectTransform.anchoredPosition=new Vector2(
                            Min(441,palm.x+(look.Form.Ranged?48+f*170:reach*.86f)),Max(-264,palm.y));
                        tint.a=.82f*(1-f);
                        ripple.color=tint;
                    }
                }
            }
        }

        void DrawCord(Vector2 start,float phase)
        {
            float power=SmoothStep(1,0,Abs(phase)/.34f);
            float wind=SmoothStep(1,0,Abs(phase+.22f)/.21f);
            var last=start;
            for(int j=0;j<24;j++)
            {
                float f=(j+1)/24f;
                float wave=Sin((f*(look.Key==17?1.52f:.86f)-phase*2.2f)*2*PI);
                var free=start+new Vector2(81*Sin(f*PI*1.5f)-74*f*wind,(wave*(20+60*wind)+96*wind-34)*f);
                var end=Vector2.Lerp(start,new Vector2(464,-192),f)+Vector2.up*(wave*12);
                var point=Vector2.Lerp(free,end,power);
                var d=point-last;
                for(int n=0;n<=1;n++)
                {
                    var segment=cord[j+n*24];
                    segment.gameObject.SetActive(true);
                    segment.anchoredPosition=(point+last)*.5f;
                    segment.localRotation=Quaternion.Euler(0,0,Atan2(d.y,d.x)*Rad2Deg);
                    segment.sizeDelta=new Vector2(d.magnitude+2,10-4*f-n*4);
                }
                last=point;
            }
        }
    }
}
