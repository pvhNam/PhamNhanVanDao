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
                Clip("CP27-2",Ground,session.Path.Major ? 520 : 296,session.TimeInPhase/Cultivation.ChannelSeconds,
                    session.Path.Major ? .85f : .49f,RealmColor(session.Path.To));
            if (session.Path.Major && Unfold>0)
            {
                RealmSprites();
                if(session.Phase==CultivationPhase.Thunder) StrikeSprites();
            }
            else if(session.Phase==CultivationPhase.Success && !session.Path.Major)
                Clip("CP09-2",Ground,229,Triumph/session.ResultSeconds,.68f);
            if (!session.Path.Major || Unfold<=0 || session.Path.To is Realm.LuyenKhi or Realm.NguyenAnh or Realm.HoaThan)
            {
                // The pad and the seated robe share the character's feet even while the camera is moving.
                float span=247+34*session.BodyGrowth;
                float visible=session.Manifesting ? 1-session.Rite.Window(.3f,1.7f,28.85f,30.25f) : 1;
                DrawTile("RealmLotus",new(0,0,1,1),Ground,new(span,span*.5f),0,visible);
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
            bool foregroundArt=false, Material special=null)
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
            image.material=special ? special : foregroundArt ? null : pixelMaterial;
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
            float age=session.CrestAge;
            float fade=a*(1-Return);
            switch(session.Path.To)
            {
                case Realm.LuyenKhi:
                    Clip("CP03-1",Ground,235+116*Arrival,Repeat(time/3.4f,1),a*.77f);
                    if (!won) break;
                    Clip("CP18-2",Ground,378,(age+.61f)/2.96f,.59f*fade);
                    Clip("CP16-2",new(-164+33*Sin(t*2),-28+40*t),136,t/3.62f,fade);
                    Clip("CP16-2",new(164+36*Cos(t),-42+54*t),124,(t-.58f)/3.26f,.8f*fade,default,true);
                    break;
                case Realm.TrucCo:
                    Clip("CP07-1",new(0,-122),498,Repeat(time/4.8f,1),a*.6f,Azure);
                    for(int s=-1;s<=1;s+=2)
                    for(int i=0;i<3;i++)
                    {
                        float rise=PillarRise(i);
                        float size=(i==1 ? 285 : 181-17*i)*(.28f+.72f*rise);
                        var foot=new Vector2(s*(142+84*i),-85-15*i);
                        // Buried sockets stay still while the three pairs grow from the rock.
                        DrawTile("RealmRelics",TrialVisuals.Tile(1,new(2,2)),foot+Vector2.up*(size*.39f),
                            Vector2.one*size,0,a*(.48f+.52f*rise));
                        if (!won)continue;
                        Strip("Zuujis/ground_arcs",foot,138,(t-.46f*i)/1.32f,a*.68f,Azure);
                        Clip("CP49-1",foot+Vector2.up*(size*.75f),95,Repeat(time/3.6f,1),fade*rise);
                    }
                    break;
                case Realm.KetDan:
                    for(int i=0;i<3;i++)
                    {
                        Clip("CP17-1",Ember(i,0)+Vector2.down*36,134,Repeat(time/2+i*.32f,1),
                            a*(1-FireGather*FireGather),i==0?Fire:i==1?Sun:Brass);
                    }
                    if(won)
                    {
                        Strip("Zuujis/fiery_bloom",GoldenSeat,236,(age+.24f)/1.41f,.72f*fade);
                        Clip("CP42-1",GoldenSeat,205,t/session.ResultSeconds,fade*.62f*Arrival);
                    }
                    Pearl(GoldenSeat,GoldRadius,fade);
                    break;
                case Realm.NguyenAnh:
                    if(won)
                    {
                        Strip("Zuujis/crystal_detonation",LotusSoul,264,age/1.08f,fade*.81f,Brass);
                        DrawTile("RealmLotus",new(0,0,1,1),LotusSoul-Vector2.up*59,new(148,74),0,fade*SpiritBirth);
                    }
                    Pearl(LotusSoul,ShellRadius,a);
                    break;
                case Realm.HoaThan:
                    SpiritSprites(a);
                    break;
                case Realm.LuyenHu:
                    if(won)
                        Strip("Zuujis/static_cage",new(0,76),212,(age+.62f)/1.41f,.36f*fade,Amethyst);
                    break;
                case Realm.HopThe:
                    for(int s=-1;s<=1;s+=2)
                    {
                        var source=TwinSoul(s)+Vector2.down*96;
                        Clip("CP17-1",source,166,Repeat(time/2.63f+.18f*s,1),a*(1-Merge),s<0?Azure:Fire);
                    }
                    if(!won)break;
                    for(int i=0;i<2;i++)
                    {
                        // Offset the two strokes. Increase cadence as the spiral tightens.
                        float cycle=(i==0 ? .78f*t : .73f*t+.37f)+.29f*Merge;
                        int frame=FloorToInt(Repeat(cycle,1)*64)%64;
                        var tile=TrialVisuals.Tile(frame,new(8,8));
                        var tangent=FishAt(i,t+.012f)-FishAt(i,t-.012f);
                        float bearing=Vector2.SignedAngle(Vector2.up,tangent);
                        var size=Vector2.one*((238-22*Merge)*(1-.27f*Return));
                        DrawTile(i==0 ? "KoiFire" : "KoiIce",tile,FishAt(i,t),size,bearing,
                            fade*SmoothStep(0,1,t/.78f));
                    }
                    Strip("Zuujis/moon_seal",Vector2.zero,299,(age+.38f)/2.64f,.46f*fade);
                    break;
                case Realm.DaiThua:
                    MyriadCourt(a);
                    break;
                case Realm.ChanTien:
                    DrawTile("RealmHeavenGate",new(0,.013f,1,.987f),GateSeat,new Vector2(890,494),
                        0,a*(.29f+.71f*Arrival)*(1-Return));
                    if(!won)break;
                    for(int s=-1;s<=1;s+=2)
                    {
                        var p=GateSeat+new Vector2(s*288,-172);
                        Clip("CP09-2",p,170,Repeat(time/4f+s*.117f,1),fade*.7f);
                        Strip("Zuujis/star_burst",p+Vector2.up*212,181,(age+(s<0?.35f:.06f))/2.29f,fade*.74f,Brass);
                    }
                    break;
            }
        }

        private void SpiritSprites(float a)
        {
            var r=session.Rite;
            float h=SpiritHeight;
            var p=SpiritCenter;
            var glint=Color.Lerp(Brass,Ice,SpiritPower);
            float infant=1-session.BodyGrowth;
            float show=Unfold*Presence;
            if (infant>0)
            {
                Clip("CP17-1",p-Vector2.up*58,215,Repeat(time/2.28f,1),show*infant,glint);
                DrawTile("RealmLotus",new(0,0,1,1),p-Vector2.up*(h*.32f),new(98,49),0,show*infant);
            }
            if (!session.Manifesting)return;
            Awakening(UltimateSequence.Gale,Ground,552,Triumph/2.12f,a);
            Strip("Zuujis/crystal_detonation",Vector2.zero,ViewHeight*.74f,(Triumph-1.39f)/1.13f,a*.73f,Ice);
            if (show>0 && session.BodyGrowth>0)
            {
                DrawTile("MyriadSeal",new Rect(0,0,1,1),p+Vector2.up*(h*.13f),
                    Vector2.one*(h*.775f),-time*6,.32f*show*session.BodyGrowth,Ice);
                Strip("Zuujis/star_burst",p+Vector2.up*h*.24f,h*.68f,(Triumph-4.98f)/1.27f,show*.59f,Ice);
            }
            if (r.Array>0)
            {
                for(int i=0;i<8;i++)
                {
                    var seat=Seat(i,out float height,out float alpha);
                    if (alpha<=0) continue;
                    Strip("Zuujis/star_burst",seat-Vector2.up*83,height*1.6f,
                        (Triumph-12.36f-i*.47f)/.93f,alpha,Aspects[i]);
                }
                Clip("CP46-1",Ground,283,Repeat(time*.26f,1),r.CloseUp*.8f,Ice);
                Awakening(UltimateSequence.Lotus,Ground,ViewHeight*.76f,(session.CrestAge+.16f)/2.82f,a*.86f);
                Strip("Zuujis/ground_arcs",Ground,ViewHeight*.88f,session.CrestAge/1.16f,a*.88f,Ice);
            }
            float script=r.Window(20.5f,21.61f,24.31f,24.94f);
            if(script>0 && pixelMaterial)
            {
                if (!glyphMaterial)
                {
                    glyphMaterial=new Material(pixelMaterial);
                    glyphMaterial.SetFloat("_Glyph",1);
                }
                // Isolate individual handwritten characters from the scroll atlas; no opaque strips.
                for(int i=0;i<33;i++)
                {
                    float u=Repeat(Noise(126+i)+time*(.31f+.19f*Noise(74+i)),1);
                    float angle=i*2.4f+4.2f*u;
                    float radius=ViewHeight*(.121f+.32f*(1-u));
                    var pos=Point(angle,radius,.47f)+Vector2.up*(ViewHeight*(.54f*u-.18f)-83);
                    var uv=new Rect((i%4*64+9)/256f,1-(i%3*368+77+i%6*49.6f)/1472f,46/256f,46/1472f);
                    var size=Vector2.one*(ViewHeight*(.038f+Noise(i+8)*.033f));
                    DrawTile("ScriptureWall",uv,pos,size,22*Sin(angle),script*Sqrt(Sin(u*PI)),
                        i%3==0 ? Brass : Ice,special:glyphMaterial);
                }
            }
        }

        private void MyriadCourt(float a)
        {
            float age=session.CrestAge;
            float salute=session.Revelation ? SmoothStep(0,1,InverseLerp(-.82f,.14f,age)) : 0;
            float halo=(.24f+.32f*Arrival)*(1-Return);
            DrawTile("MyriadSeal",new Rect(0,0,1,1),Vector2.zero,Vector2.one*(271+77*Arrival),time*5,a*halo,Brass);
            // Each rank lifts by the hilt, bows to the central blade and returns along the same path.
            for(int side=-1;side<=1;side+=2)
            for(int i=0;i<6;i++)
            {
                float f=i/5f;
                float lift=SmoothStep(0,1,(Triumph-f*1.27f)/1.23f);
                float bow=session.Revelation ? SmoothStep(0,1,(age+1.63f-.78f*f)/.85f) : 0;
                float leave=SmoothStep(0,1,(Return-.32f*f)/.68f);
                float theta=90+side*Lerp(-13*f,14+7*f,bow*(1-leave));
                Vector2 axis=Point(theta*Deg2Rad,1);
                float length=(i%2==0?167:128)*(.65f+.35f*lift);
                Vector2 hand=new(side*(143+56*i),-112+lift*(184-91*f*f)-143*leave+4*Sin(time*2+i));
                var tile=TrialVisuals.Tile(i%2==0?2:1,new(1,3));
                DrawTile("MyriadJian",tile,hand+axis*length*.5f,new(length,length*.25f),theta,
                    a*(.24f+.76f*lift)*(1-leave));
            }
            float main=136+94*salute+Sin(time*2.5f)*5;
            DrawTile("MyriadJian",TrialVisuals.Tile(2,new(1,3)),new(0,91+main*.5f),
                new(main,main*.25f),90,a*(1-Return*Return));
            if(session.Revelation)
                Strip("Zuujis/star_burst",new(0,93+main*.79f),140,(age+.17f)/1.27f,a*(1-Return),Brass);
        }
    }
}
