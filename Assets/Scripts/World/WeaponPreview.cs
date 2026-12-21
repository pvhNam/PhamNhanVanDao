using PhamNhanVanDao.Player;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.World
{
    // Unscaled, local animation. It never changes gear, enters combat or spends qi.
    internal sealed class WeaponPreview : MonoBehaviour
    {
        RawImage hero;
        WeaponLook look;
        readonly RawImage[] props=new RawImage[2];
        readonly Image[] aura=new Image[2];
        readonly Image[] sparks=new Image[4];
        RectTransform[] cord;
        Image ripple;
        RawImage bolt;
        float? began;
        // HeroFront.png is a single portrait. The grip points are relative to
        // its full transparent canvas, in bottom-left normalized coordinates.
        static readonly Vector2 MainPalm=new(322f/1060f,1-987f/1484f);
        static readonly Vector2 OtherPalm=new(738f/1060f,1-987f/1484f);

        T Layer<T>(string label) where T : Graphic
        {
            var rt=(RectTransform)new GameObject(label,typeof(RectTransform)).transform;
            rt.SetParent(transform,false);
            rt.anchorMin=rt.anchorMax=new Vector2(0,1);
            var layer=rt.gameObject.AddComponent<T>();
            layer.raycastTarget=false;
            return layer;
        }

        internal void Setup(RawImage body,WeaponLook weapon)
        {
            hero=body; look=weapon;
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
            if(look.Form.Style==HandStyle.Scroll)
            {
                bolt=Layer<RawImage>("Điểm Bút");
                bolt.texture=look.Flight.texture;
                bolt.material=WeaponLook.PixelMaterial;
                bolt.rectTransform.sizeDelta=new Vector2(87,20);
            }
            if(look.Form.Style==HandStyle.Shot)
            {
                bolt=Layer<RawImage>("Linh tiễn");
                bolt.texture=WeaponLook.Get(37).Flight.texture;
                bolt.material=WeaponLook.PixelMaterial;
                bolt.rectTransform.sizeDelta=new Vector2(98,98);
                bolt.rectTransform.localRotation=Quaternion.Euler(0,0,90);
            }
            ripple=Layer<Image>("Dư âm");
            ripple.sprite=AmbienceSprites.Ring;
            Sample(0);
        }

        internal void Replay() => began=Time.unscaledTime;
        void Update()
        {
            if(look==null) return;
            float duration=look.Form.Style==HandStyle.Scroll ? ComboTime : 1.13f;
            float t=began.HasValue ? (Time.unscaledTime-began.Value)/(duration*look.Form.Speed) : 0;
            if(t>=1) { began=null; t=0; }
            Sample(t);
        }

        static float ComboTime=>SectCombat.BasicDuration(0)+SectCombat.BasicDuration(1)+SectCombat.BasicDuration(2);
        static Vector2 Axis(float a) => new(Cos(a*Deg2Rad),Sin(a*Deg2Rad));
        internal void Sample(float t)
        {
            bool active=t>0 && t<1;
            var style=look.Form.Style;
            int move=0;
            if(style==HandStyle.Scroll && active)
            {
                float clock=t*ComboTime;
                while(move<2 && clock>=SectCombat.BasicDuration(move))
                {
                    clock-=SectCombat.BasicDuration(move);
                    move++;
                }
                t=clock/SectCombat.BasicDuration(move);
            }
            // Keep the same frontal portrait throughout the equipment preview.
            var pose=WeaponLook.BasicPose(style,t,0);
            var body=hero.rectTransform;
            float lean=active ? .24f*WeaponLook.Lean(style,t,move) : 0;
            var turn=Quaternion.Euler(0,0,lean);
            body.localRotation=turn;
            ripple.enabled=false;
            if(bolt) bolt.enabled=false;
            if(style==HandStyle.Scroll)
            {
                float time=Time.unscaledTime, elapsed=t-SectCombat.FirePhase(0);
                float pulse=active?ScrollWeapon.Pulse(elapsed):0;
                var gesture=ScrollWeapon.Gesture(1,move,active ? elapsed : -1,time);
                var scroll=props[0];
                scroll.uvRect=ScrollWeapon.UV(ScrollWeapon.Cell(time));
                float height=look.PreviewHeight*(1+.19f*pulse);
                var pos=new Vector2(380-20*pulse,-187+ScrollWeapon.Hover(time,pulse)*118)
                    +(gesture.offset-ScrollWeapon.Offset(1,pulse,time))*65;
                scroll.rectTransform.anchoredPosition=pos;
                scroll.rectTransform.sizeDelta=new Vector2(height*2,height);
                scroll.rectTransform.localRotation=Quaternion.Euler(0,0,gesture.angle);
                var glow=aura[0];
                glow.rectTransform.anchoredPosition=pos;
                glow.rectTransform.sizeDelta=new Vector2(230,150);
                glow.color=new Color(look.Tint.r,look.Tint.g,look.Tint.b,.27f+.3f*pulse);
                if(elapsed>0 && elapsed<.48f)
                {
                    float u=elapsed/.48f;
                    var shot=ScrollWeapon.Shot(move,u);
                    var rect=shot.rect;
                    float size=ScrollWeapon.Stroke(move,u).width*64;
                    var track=ScrollWeapon.Flight(move,u,new Vector2(367,-169)/64,new Vector2(454,-72)/64);
                    bolt.enabled=true;
                    bolt.texture=shot.texture;
                    bolt.uvRect=new Rect(rect.x/shot.texture.width,rect.y/shot.texture.height,
                        rect.width/shot.texture.width,rect.height/shot.texture.height);
                    bolt.rectTransform.sizeDelta=new Vector2(size,size*rect.height/rect.width);
                    bolt.rectTransform.anchoredPosition=track.point*64;
                    bolt.rectTransform.localRotation=Quaternion.Euler(0,0,track.angle);
                    bolt.color=new Color(1,1,1,Clamp01(2*Sin(PI*u)));
                }
                return;
            }
            for(int i=0;i<(look.Form.Paired?2:1);i++)
            {
                var socket=Rect.NormalizedToPoint(body.rect,i==0 ? MainPalm : OtherPalm);
                var palm=body.anchoredPosition+(Vector2)(turn*socket);
                float phase=t-look.Beat(i);
                float hit=SmoothStep(1,0,Abs(phase)/.16f);
                // The main hand is on the viewer's left. Mirror
                // the second arc outwards and stagger it using its own release beat.
                float side=i==0 ? -1 : 1;
                float angle=active ? look.Swing(phase,0,0) : look.Rest;
                if(style==HandStyle.Chime) angle+=Sin(phase*32)*hit*(look.Key==26?24:6);
                if(style==HandStyle.Lyre) angle+=Sin(phase*49)*hit*6;
                // Keep the wider silhouettes inside the stage and above the name.
                (float lower,float upper)=look.Key switch
                {
                    16 => (13,63),
                    20 or 22 or 33 => (-15,65),
                    _ => (-25,72)
                };
                angle=Clamp(DeltaAngle(0,angle),lower,pose==BattlePose.Lunge ? 37 : upper);
                if(side<0) angle=180-angle;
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
                        angle=side<0 ? 173 : 7;
                        dir=Axis(angle);
                        float room=side<0 ? palm.x-27 : 470-palm.x;
                        palm+=dir*(flight*Max(0,room-reach));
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
                float width=height*look.WidthScale*look.Held.width/look.Held.height;
                float slice=lash?.145f:1;
                rt.sizeDelta=new Vector2(width*flex.x*slice,height*flex.y*crop);
                prop.uvRect=new Rect(.5f-side*slice*.5f,0,side*slice,crop);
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
                        bolt.rectTransform.anchoredPosition=new Vector2(Lerp(palm.x-42,54,f),palm.y+10);
                        bolt.color=new Color(1,1,1,1-SmoothStep(0,1,(f-.61f)/.39f));
                    }
                    else if(style is not (HandStyle.Arrows or HandStyle.Needle))
                    {
                        ripple.enabled=true;
                        float r=33+f*89;
                        ripple.rectTransform.sizeDelta=new Vector2(look.Form.Ranged?r*.46f:r,r);
                        ripple.rectTransform.anchoredPosition=new Vector2(
                            Max(62,palm.x-(look.Form.Ranged?48+f*170:reach*.86f)),Max(-252,palm.y));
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
                var free=start+new Vector2(-81*Sin(f*PI*1.5f)+74*f*wind,(wave*(20+60*wind)+96*wind-34)*f);
                var end=Vector2.Lerp(start,new Vector2(33,-192),f)+Vector2.up*(wave*12);
                var point=Vector2.Lerp(free,end,power);
                point.y=Clamp(point.y,-306,-42);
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
