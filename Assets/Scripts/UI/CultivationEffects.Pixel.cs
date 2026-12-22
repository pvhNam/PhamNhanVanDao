using System.Collections.Generic;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.SkillTrial;
using PhamNhanVanDao.World;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.UI
{
    internal sealed partial class CultivationEffects
    {
        // Free-running effects use Elapsed. Contact, release and ascension sample the simulation clock.
        // There is no combat cast, timer or delayed callback that can outlive the selected trial.
        private readonly List<RawImage> pixels = new();
        private readonly Dictionary<string,Texture2D> atlases = new();
        private RectTransform pixelStage;
        private Material pixelMaterial;
        private int activePixels;
        private static readonly Vector2 Ground = new(0,-86);

        private static void MaskPlayer(Material material,Sprite body)
        {
            if (!body || !material) return;
            var sheet=body.texture;
            Vector2 pivot=body.rect.position+body.pivot;
            float factor=body.pixelsPerUnit*TongMonView.CharacterHeight/(166f*TongMonView.StandingScale(body).x);
            material.SetTexture("_BodyMask",sheet);
            material.SetVector("_BodyUV",new Vector4(pivot.x/sheet.width,pivot.y/sheet.height,
                factor/sheet.width,factor/sheet.height));
        }

        public void ResetPixelEffects()
        {
            for(int i=0;i<activePixels;i++)
            {
                pixels[i].enabled=false;
                pixels[i].texture=null;
            }
            activePixels=0;
            atlases.Clear();
        }

        private void PlayPixelEffects()
        {
            if(!pixelStage)
            {
                pixelStage=UiKit.Rect("Thiên kiếp · PixelFX",transform.parent,anchor,Vector2.one*.5f,Vector2.zero,Vector2.zero);
                pixelStage.SetSiblingIndex(transform.GetSiblingIndex());
                var shader=Resources.Load<Shader>("SkillTrial/RealmVfx");
                if(shader && shader.isSupported) pixelMaterial=new Material(shader);
                MaskPlayer(pixelMaterial,spirits[0].sprite);
            }
            pixelStage.anchorMin=pixelStage.anchorMax=anchor;
            if(pixelMaterial)
                pixelMaterial.SetVector("_Hero",new Vector4(anchor.x,anchor.y,relativeHeight,0));
            int previous=activePixels;
            activePixels=0;
            if(session.Phase==CultivationPhase.Gathering || !session.Path.Major)
            {
                float spin=session.Phase==CultivationPhase.Channel ? session.TimeInPhase/Cultivation.ChannelSeconds : 0;
                float diameter=318+11*Sin(time*2.45f)+27*session.Fill-40*spin;
                DrawTile("ScriptureWheel",new(0,0,1,1),Vector2.zero,new(diameter,diameter),
                    -time*9-75*spin*spin,.91f);
                Clip("CP07-1",Ground,488,Repeat(time/4,1),.85f,Turquoise);
            }
            if (session.Phase==CultivationPhase.Channel)
                Clip("CP27-2",Ground,520,session.TimeInPhase/Cultivation.ChannelSeconds,.85f,RealmColor(session.Path.To));
            if (session.Path.Major && Unfold>0)
            {
                RealmSprites();
                if(session.Phase==CultivationPhase.Thunder) StrikeSprites();
            }
            else if(session.Phase==CultivationPhase.Success && !session.Path.Major)
                Clip("CP09-2",Ground,275,Triumph/session.ResultSeconds,1);
            if (!session.Path.Major || Unfold<=0 || session.Path.To is Realm.LuyenKhi or Realm.NguyenAnh or Realm.HoaThan)
            {
                // The pad and the seated robe share the character's feet even while the camera is moving.
                float span=247+34*session.BodyGrowth;
                DrawTile("RealmLotus",new(0,0,1,1),Ground,new(span,span*.5f),0,1);
            }
            for(int i=activePixels;i<previous;i++)
            {
                pixels[i].enabled=false;
                pixels[i].texture=null;
            }
        }

        // The authored contact point (x,y) is measured from the top left of each PixelFX frame.
        private void Clip(string skill,Vector2 at,float width,float phase,float alpha,Color dye=default,
            bool mirror=false,float angle=0)
        {
            if(phase<0 || phase>=1 || alpha<=.002f) return;
            var clip=SectArts.Clips[skill];
            var grid=new Vector2Int(clip.grid,clip.grid);
            var tile=TrialVisuals.Tile((int)(phase*grid.x*grid.y),grid);
            float k=width/clip.w;
            var offset=new Vector2((clip.w*.5f-clip.x)*(mirror?-k:k),(clip.y-clip.h*.5f)*k);
            if(mirror) tile=new Rect(tile.xMax,tile.y,-tile.width,tile.height);
            DrawTile(clip.name,tile,at+(Vector2)(Quaternion.Euler(0,0,angle)*offset),new(width,clip.h*k),angle,alpha,dye);
        }

        private Texture2D Atlas(string key)
        {
            if(!atlases.TryGetValue(key,out var texture))
            {
                texture=Resources.Load<Texture2D>("SkillTrial/PixelFX/"+key);
                atlases.Add(key,texture);
                if(!texture) Debug.LogError("Thiếu hoạt ảnh đột phá " + key);
            }
            return texture;
        }

        private void DrawTile(string key,Rect uv,Vector2 middle,Vector2 size,float angle,float alpha,Color dye=default,
            bool foregroundArt=false)
        {
            if(alpha<=.002f || size.x<1) return;
            var texture=Atlas(key);
            if(!texture) return;
            if(activePixels==pixels.Count)
            {
                var item=UiKit.Rect("Linh khí",pixelStage,Vector2.one*.5f,Vector2.one*.5f,Vector2.zero,Vector2.zero);
                var raw=item.gameObject.AddComponent<RawImage>();
                raw.raycastTarget=false;
                pixels.Add(raw);
            }
            var image=pixels[activePixels++];
            image.material=foregroundArt ? null : pixelMaterial;
            image.texture=texture;
            image.color=Alpha(dye.a>0 ? dye : Color.white,Clamp01(alpha));
            image.uvRect=uv;
            var rect=image.rectTransform;
            rect.anchoredPosition=middle+Vector2.up*83;
            rect.sizeDelta=size;
            rect.localRotation=Quaternion.Euler(0,0,angle);
            image.enabled=true;
        }

        private void Pearl(Vector2 center,float radius,float alpha)
        {
            // In the first cell the pearl fills 68% of the width. It must pass over the player's chest.
            var uv=TrialVisuals.Tile(0,new(2,2));
            DrawTile("RealmRelics",uv,center+Vector2.up*(radius*.052f),Vector2.one*(radius*2.96f),0,
                alpha,foregroundArt:true);
        }

        private void Awakening(string name,Vector2 basePoint,float width,float progress,float alpha)
        {
            if(progress<0 || progress>=1) return;
            const int n=UltimateSequence.Grid;
            var uv=TrialVisuals.Tile((int)(progress*n*n),new(n,n));
            var center=basePoint+Vector2.up*((UltimateSequence.Feet/256f-.5f)*width);
            DrawTile(name,uv,center,Vector2.one*width,0,alpha*SmoothStep(0,1,(1-progress)*5));
        }

        // Zuujis sheets are horizontal strips, each frame is square.
        private void Strip(string key,Vector2 center,float width,float phase,float alpha,Color dye=default,float angle=0)
        {
            if(phase<0 || phase>=1 || alpha<=.002f) return;
            var sheet=Atlas(key);
            if(!sheet)return;
            int count=sheet.width/sheet.height;
            var uv=TrialVisuals.Tile((int)(phase*count),new(count,1));
            DrawTile(key,uv,center,Vector2.one*width,angle,alpha,dye);
        }

        private void StrikeSprites()
        {
            float force=session.Path.Intensity;
            float tier=session.LastWave ? 1 : .68f;
            float contact=session.Guarded ? 110 : 62;
            float charge=session.BoltProgress;
            float age=1-session.Flash;
            var tint=Color.Lerp(RealmColor(session.Path.To),Ice,.37f);
            float hand=session.CurrentWave%2==0 ? 1 : -1;
            if(session.Guarded)
            {
                float shield=session.Impact ? .49f+age*.51f : .19f+.3f*InverseLerp(session.GuardFrom,1,charge);
                Clip("CP46-1",new(0,-86),294,shield,.94f);
            }
            if(!session.Impact)
            {
                Clip("CP23-2",new(0,contact),262+force*75,.185f*charge,charge,tint,hand<0);
                return;
            }
            // Frame 11 of lightning-strike is the first complete flash. Align it with HP loss/parry.
            Clip("CP23-2",new(0,contact),276+force*104,.225f+.66f*age,1,tint,hand<0);
            Clip("CP30-2",Ground,390+force*354,age*.92f,.84f,tint);
            if(force>.18f || session.LastWave)
                Strip("Zuujis/ground_arcs",new(0,-58),198+force*118,age,tier*.8f,tint);
            if(force>.3f)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    float aftershock=age-(s==hand ? 0 : .11f);
                    float x=s*(164+162*force+31*Sin(session.CurrentWave+s));
                    var ground=new Vector2(x,-92);
                    // The high-resolution bolt reaches the ground first. A shorter fork rebounds underneath.
                    Clip("CP23-2",ground,343+force*38,.22f+aftershock*.72f,
                        tier*(1-age)*.84f,tint,s>0,s*(9+force*12));
                    float size=143+force*91;
                    Strip("Zuujis/sky_strike",ground+Vector2.up*size*.38f,size,
                        (aftershock-.08f)*1.37f,.62f*tier,tint);
                }
            }
        }

        private void RealmSprites()
        {
            float t=Triumph;
            bool won=session.Phase==CultivationPhase.Success;
            float a=Unfold*(won ? 1 : session.Phase==CultivationPhase.Thunder ? .53f : .73f);
            float rise=SmoothStep(0,1,t/1.06f);
            float blast=won ? session.Opening : 0;
            float age=session.CrestAge;
            switch(session.Path.To)
            {
                case Realm.LuyenKhi:
                    Clip("CP03-1",new(0,-109),327+rise*84,Repeat(time/2.4f,1),a);
                    if(won)
                    {
                        Strip("Zuujis/wind_twister",new(0,6),286+132*rise,t/1.16f,.57f*a);
                        Clip("CP18-2",Ground,523+147*blast,(t-.58f)/2.55f,.85f*a);
                        Clip("CP16-2",new(-205+50*Sin(t),-21+45*t),187,t/3.23f,a);
                        Clip("CP16-2",new(172+86*Sin(age),-116+108*t),135,(t-.64f)/2.57f,.81f*a,default,true);
                    }
                    break;
                case Realm.TrucCo:
                    Clip("CP07-1",new(0,-124),649,Repeat(time/3.7f,1),a,Azure);
                    for(int s=-1;s<=1;s+=2)
                    {
                        if(won) Strip("Zuujis/earth_heave",new(s*218,-28),368,(age+.36f)/1.38f,.9f*a,Azure);
                        for(int i=0;i<3;i++)
                        {
                            float lift=SmoothStep(0,1,(Unfold-.19f*i)*2);
                            // Each pair is driven into the rock in sequence, from the altar outward.
                            float fall=won ? SmoothStep(0,1,(age+.35f-.112f*i)/.23f) : 0;
                            float size=(i==1?238:154)*(1+.46f*rise);
                            float y=-94-(1-lift)*117+6*Sin(time*1.9f+i)+rise*(132-22*i)*(1-fall);
                            var p=new Vector2(s*((124+i*87)*(1+.23f*fall)),y);
                            DrawTile("RealmRelics",TrialVisuals.Tile(1,new(2,2)),p+Vector2.up*size*.39f,
                                Vector2.one*size,0,lift*a);
                            if(won) Strip("Zuujis/ground_arcs",p,182,(age+.17f-.112f*i)/.82f,a,Azure);
                            if(i==1) Clip("CP49-1",p+Vector2.up*(size*.76f),112,Repeat(time/3,1),a*lift);
                        }
                        if(won) Clip("CP12-2",new(s*68,-118),354,t/3.8f,a,default,s<0);
                    }
                    break;
                case Realm.KetDan:
                    var sun=new Vector2(0,124+29*rise+5*Sin(time*2.6f));
                    float gather=SmoothStep(0,1,(t-.55f)/1.56f);
                    for(int i=0;i<3;i++)
                    {
                        float angle=Turn*i/3+time*1.63f;
                        Vector2 pos=Vector2.Lerp(Point(angle,248,.4f)+Vector2.down*21,sun,gather);
                        Clip("CP17-1",pos,169,Repeat(time/2+i*.32f,1),a*(1-gather*gather),i==0?Fire:i==1?Sun:Brass);
                    }
                    if(won)
                    {
                        Clip("CP30-1",Ground,622,Repeat(t/3.45f,1),a);
                        if(blast>0)
                            Strip("Zuujis/fiery_bloom",Ground,554,(age-.06f)/1.51f,blast*a*.75f);
                        Strip("Zuujis/fiery_bloom",sun,489,(t-1.87f)/1.24f,a);
                        Clip("CP42-1",sun,275,t/session.ResultSeconds,a*(.5f+.5f*gather));
                    }
                    Pearl(sun,GoldRadius,Unfold);
                    break;
                case Realm.NguyenAnh:
                    if(won)
                    {
                        Clip("CP19-1",new(0,-96),509,t/5.74f,a);
                        Strip("Zuujis/crystal_detonation",LotusSoul,413,(t-Cultivation.CoreBreak)/.97f,a,Brass);
                        Clip("CP32-2",LotusSoul,397,(t-Cultivation.CoreBreak)/2.92f,.81f*a,Rose);
                        DrawTile("RealmLotus",new(0,0,1,1),LotusSoul-Vector2.up*53,new(141,70.5f),0,a*SpiritBirth);
                    }
                    Pearl(LotusSoul,ShellRadius,Unfold);
                    break;
                case Realm.HoaThan:
                    SpiritSprites(a);
                    break;
                case Realm.LuyenHu:
                    for(int s=-1;s<=1;s+=2)
                    {
                        var p=VoidCenter(s);
                        float w=(368+153*rise+blast*149)*(.62f+.38f*Unfold);
                        Clip("CP40-2",p-Vector2.up*(w*.32f),w,Repeat(time/3.9f,1),a,default,s<0);
                        if(won) Clip("CP35-2",p+Vector2.down*52,366,(t-(s<0?0:.72f))/2.65f,a,default,s>0);
                    }
                    if(won) Strip("Zuujis/static_cage",Vector2.zero,284,(t-1.68f)/1.38f,.73f*a);
                    break;
                case Realm.HopThe:
                    float merge=SmoothStep(0,1,(t-1.48f)/.97f);
                    for(int s=-1;s<=1;s+=2)
                    {
                        var source=TwinSoul(s)+Vector2.down*103;
                        Clip("CP17-1",source,265,Repeat(time/2.63f+.18f*s,1),a*(1-merge),s<0?Azure:Fire);
                    }
                    if(!won)break;
                    Clip("CP23-1",Ground,740,Repeat(time/2.85f,1),a*(1-merge*.72f));
                    // The two fish trace opposite sides of the same orbit before the spirits reunite.
                    for(int i=0;i<2;i++)
                    {
                        float orbit=i*PI-t*1.49f-.77f*merge;
                        var pos=Point(orbit,311-235*merge,.63f);
                        var tile=TrialVisuals.Tile(2+i,new(2,2));
                        DrawTile("RealmRelics",tile,pos,Vector2.one*(169-48*merge),orbit*Rad2Deg-180,
                            a*(1-merge)*SmoothStep(0,1,t/.44f));
                    }
                    Strip("Zuujis/moon_seal",Vector2.zero,508,(t-1.96f)/2.17f,.78f*a);
                    Clip("CP10-2",new(0,-81),759,(t-2.19f)/1.74f,a,Brass);
                    break;
                case Realm.DaiThua:
                    MyriadCourt(a);
                    break;
                case Realm.ChanTien:
                    if(won) Clip("CP42-2",new(0,-138),512+314*blast,t/5.9f,a);
                    float reveal=won ? .54f+.46f*rise : .54f;
                    float gate=1+.27f*blast;
                    var top=new Vector2(0,53-(1-Unfold)*95-14*session.AscensionLift+33*blast);
                    DrawTile("RealmHeavenGate",new(0,.013f,1,.987f),top,new Vector2(825,458)*gate,0,Unfold*reveal);
                    if(!won)break;
                    for(int s=-1;s<=1;s+=2)
                    {
                        var p=new Vector2(s*369*gate,-126-session.AscensionLift*64);
                        Clip("CP09-2",p,278,Repeat(time/3f+s*.117f,1),a);
                        Strip("Zuujis/star_burst",p+Vector2.up*227,410,(age+(s<0?.31f:.16f))/2.29f,a,Brass);
                    }
                    break;
            }
        }

        private void SpiritSprites(float a)
        {
            float t=Triumph;
            float growth=session.BodyGrowth;
            float height=SpiritHeight;
            var p=SpiritCenter;
            var crown=p+Vector2.up*(height*.142f);
            float show=a*Presence;
            Clip("CP17-1",p-Vector2.up*48,182,Repeat(time/2.28f,1),show*(1-growth));
            DrawTile("RealmLotus",new(0,0,1,1),p-Vector2.up*(height*.48f),new(109,54.5f),0,
                show*(1-SmoothStep(0,1,growth*3)));
            if(!session.Manifesting)return;
            Awakening(UltimateSequence.Gale,Ground,503,t/2.24f,show);
            float open=SmoothStep(0,1,growth*3);
            if(open<=0)return;
            // The seal radiates behind the player's portrait as the camera pulls back.
            float diameter=height*.81f;
            DrawTile("MyriadSeal",new Rect(0,0,1,1),crown,Vector2.one*diameter,-time*7,.42f*open*show);
            for(int sign=-1;sign<=1;sign+=2)
            {
                var shoulder=new Vector2(sign*(.34f*height+76),-95);
                Clip("CP17-1",shoulder,101+growth*218,Repeat(time*.38f+sign*.21f,1),.76f*show*open);
                var scatter=shoulder+Vector2.up*(.31f*height+16);
                Clip("CP32-2",scatter,280+185*growth,(t-2.61f-.26f*sign)/3.75f,
                    .81f*open*show,Turquoise,sign<0);
            }
            Awakening(UltimateSequence.Lotus,Ground,436+growth*632,(t-3.39f)/4.2f,open*show*.82f);
        }

        private void MyriadCourt(float a)
        {
            float t=Triumph;
            float age=session.CrestAge;
            float bowOut=session.Revelation ? session.Opening : 0;
            float fold=SmoothStep(0,1,(t-1.08f)/.91f)*(1-bowOut);
            var center=new Vector2(0,4);
            if(t>0)
            {
                for(int s=-1;s<=1;s+=2)
                    Clip("CP15-2",new(s*317,-119),361,(t-(s<0?0:.22f))/3.52f,.69f*a,Brass,s<0);
                // The outer ranks turn edge-on, then launch past the inner court in staggered pairs.
                for(int s=-1;s<=1;s+=2)
                for(int i=0;i<11;i++)
                {
                    float u=(age-.035f*i)/.98f;
                    if (u<0 || u>1) continue;
                    float angle=PI*.5f-s*(.21f+i*.199f);
                    var wing=Point(angle,1);
                    float reach=235+791*u*u;
                    float blade=142+75*u;
                    Vector2 pos=Vector2.Scale(wing,new Vector2(reach,reach*.87f));
                    DrawTile("MyriadJian",TrialVisuals.Tile(1,new(1,3)),pos,
                        new(blade,blade*.25f),angle*Rad2Deg,Sin(PI*u)*a);
                }
            }
            DrawTile("MyriadSeal",new Rect(0,0,1,1),center,Vector2.one*(385+135*bowOut-89*fold),time*12+51*bowOut,.82f*a,Brass);
            // Actual three sword skins, with the handle at the inner end of each radius.
            for(int side=-1;side<=1;side+=2)
            for(int i=0;i<9;i++)
            {
                float f=i/8f;
                float bow=SmoothStep(0,1,(t-.58f+.46f*f)/.74f);
                float appear=SmoothStep(0,1,Unfold*1.67f-f*.64f);
                float angle=PI*.5f-side*(.32f+f*1.65f+.23f*bow+.04f*Sin(time*1.7f)-.16f*fold);
                var d=Point(angle,1);
                float length=(114+32*f+(i%2==0?38:0)+6*Sin(time*2.6f+i))*appear;
                length*=1+.25f*bowOut;
                Vector2 pivot=center+Vector2.Scale(d,new Vector2(171+72*bow,104))*(1-.34f*fold+.29f*bowOut);
                Vector2 axis=Point(angle-.21f*bow*side,1);
                DrawTile("MyriadJian",TrialVisuals.Tile(i%2==0?2:1,new(1,3)),pivot+axis*(length*.5f),
                    new(length,length*.25f),(angle-.21f*bow*side)*Rad2Deg,a);
            }
            var main=158+Sin(time*2.5f)*9+83*bowOut;
            DrawTile("MyriadJian",TrialVisuals.Tile(2,new(1,3)),new(0,94+main*.5f),new(main,main*.25f),90,a);
        }
    }
}
