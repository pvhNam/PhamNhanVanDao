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
        private float Ascent => SmoothStep(0,1,InverseLerp(.19f,Cultivation.SpiritRisen,Triumph));
        private float Presence => SmoothStep(0,1,(session.ResultSeconds-Triumph-1.86f)/.65f);
        private float ApotheosisPulse => Clamp01(1-Abs(Triumph-Cultivation.BodyFormed)/.53f);
        private Vector2 SpiritCenter
        {
            get
            {
                float ascent=Ascent;
                float grow=session.BodyGrowth;
                // Pause over the head before spreading out behind the player.
                float x=-93*(1-ascent)+4*Sin(time*2.2f)*(1-grow);
                float y=Lerp(56,161,ascent)+4*Sin(time*2.5f)+154*grow;
                return new Vector2(x,y);
            }
        }
        private float SpiritHeight => 71+Ascent*19+session.BodyGrowth*1355;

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
            float h=infant ? 24+89*SpiritBirth : SpiritHeight;
            float w=h*projection.texture.width/projection.texture.height;
            Vector2 middle=Vector2.up*83+(infant ? LotusSoul : SpiritCenter);
            var rect=projection.rectTransform;
            rect.anchorMin=rect.anchorMax=anchor;
            rect.anchoredPosition=middle*k;
            rect.sizeDelta=new Vector2(w,h)*k;
            projection.enabled=true;
            projection.color=Alpha(Color.white,infant ? SpiritBirth*Unfold : Unfold*Presence);
            spiritMaterial.SetFloat("_Robe",session.Player.bag.robe);
            spiritMaterial.SetVector("_SpiritRect",new Vector4(middle.x-.5f*w,middle.y-.5f*h,w,h));
            spiritMaterial.SetVector("_SpiritLight",new Vector4(session.BodyGrowth,time,ApotheosisPulse,
                evolving && session.Manifesting ? session.CrestAge : -10));
        }

        private void Incarnation()
        {
            float rise=Ascent, growth=session.BodyGrowth;
            Vector2 center=heart+SpiritCenter*unit;
            float h=SpiritHeight;
            float pulse=ApotheosisPulse;
            var light=Color.Lerp(Rose,Turquoise,rise);
            float k=opacity;
            opacity=k*(1-SmoothStep(0,1,growth*3));
            if(opacity>0)
            {
                // Pin the motes to the moving soul before the crown opens.
                float r=h*.64f;
                Ring(center,r*unit,1,1.4f,Brass);
                for(int i=0;i<18;i++)
                {
                    float a=Turn*i/18+time;
                    Spark(center+Point(a,r*unit),(i%3==0?5:2)*unit,light);
                }
            }
            opacity=k*Presence;
            for(int i=0;i<52;i++)
            {
                float u=Repeat(Noise(137+i)+time*(.15f+.14f*Noise(i)),1);
                float x=(i%2==0?1:-1)*(107+Noise(i+57)*191+growth*(191+328*Noise(64+i)));
                Vector2 p=At(x+23*Sin(u*Turn+i),-128+(307+growth*494)*u);
                float a=Sin(u*PI);
                Streak(p,p+Vector2.up*(15+54*growth)*a*unit,1.3f,Alpha(light,a*.7f));
                if (i%3==0) Spark(p,(6+4*growth)*a*unit,Ivory);
            }
            if(growth>0)
            {
                opacity*=SmoothStep(0,1,growth*3);
                // The crown follows the head as the spirit expands.
                Vector2 halo=center+Vector2.up*(h*.142f*unit);
                float r=h*.342f*unit;
                // The lower arc disappears behind the shoulders, leaving the seated character visible.
                HaloBand(halo,r*.82f,r,Alpha(Turquoise,0),Alpha(Turquoise,.14f));
                HaloBand(halo,r,r*1.36f,Alpha(Turquoise,.14f),Alpha(Turquoise,0));
                HaloBand(halo,r-2.4f,r,Brass,Brass);
                HaloBand(halo,r*1.035f-1.2f,r*1.035f,Ivory,Ivory);
                var crown=center+Vector2.up*h*.386f*unit;
                Glow(crown,78*growth,1,Jade,.31f+.5f*pulse);
                Spark(crown,(11+22*pulse)*unit*growth,Ivory);
            }
            opacity=k;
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
