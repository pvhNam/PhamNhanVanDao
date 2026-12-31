using System.Collections.Generic;
using PhamNhanVanDao.SkillTrial;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.Player;
using UnityEngine;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.World
{
    // World-space PixelFX. The clip origin, target and damage all live on the same map clock.
    internal sealed partial class SectSkillView : System.IDisposable
    {
        private readonly Transform owner;
        private readonly SectCombat c;
        private readonly bool remote;
        internal readonly SkillRadiance Light;
        private readonly ThanhQuang ink;
        private Vector2 swordRoot;
        private float swordImpact=float.NegativeInfinity;
        private readonly List<SpriteRenderer> pool=new();
        private readonly List<Sprite> allocated=new();
        private readonly Dictionary<string,(Texture2D atlas,Sprite[] cells)> clips=new();
        private int used, serial;
        private bool crimsonSound;
        private readonly Sprite seal, disc;
        private readonly Sprite[] swords=new Sprite[3];
        private readonly AudioSource sound;
        private readonly UltimateCinematic cinematic = new();
        private readonly BloodStorm storm = new();
        private SpriteRenderer stormLayer;
        private readonly SectClip lotus = Awakening(UltimateSequence.Lotus);
        private readonly SectClip gale = Awakening(UltimateSequence.Gale);
        private readonly SectClip rupture = new()
        {
            name="MyriadRupture",grid=4,w=256,h=256,x=128,y=128
        };
        private static SectClip Awakening(string name) => new()
        {
            name=name,grid=UltimateSequence.Grid,w=256,h=256,x=128,y=UltimateSequence.Feet
        };
        private readonly SectClip avatar = new()
        {
            name=MountainArt.Body, grid=MountainArt.Grid, w=MountainArt.CellSize, h=MountainArt.CellSize,
            x=MountainArt.CellSize/2, y=MountainArt.Feet
        };
        private bool charging;
        private int formSerial;
        private float avatarOffset;
        private readonly SectClip heaven = new()
        {
            name=MountainArt.Heaven, grid=MountainArt.Grid, w=MountainArt.CellSize, h=MountainArt.CellSize,
            x=MountainArt.CellSize/2, y=MountainArt.Seal
        };
        private Vector3 gate;

        public SectSkillView(Transform root,SectCombat combat,bool remote=false)
        {
            this.remote=remote;
            owner=root;
            c=combat;
            Light=new SkillRadiance(root);
            ink=new ThanhQuang(root);
            seal=Art("MyriadSeal");
            disc=Art("HaloDisc");
            var atlas=Texture("MyriadJian");
            for(int i=0;i<3;i++)
                swords[i]=Make(atlas,new Rect(0,32*(2-i),128,32),new Vector2(1,.5f),128);
            sound=new GameObject("Âm chiêu thức").AddComponent<AudioSource>();
            sound.transform.SetParent(root,false);
            sound.playOnAwake=false;
            sound.pitch=SkillTempo.Rate;
            sound.spatialBlend=0;
            sound.volume=.28f;
            sound.mute=remote;
        }

        private static Texture2D Texture(string name) => Resources.Load<Texture2D>("SkillTrial/PixelFX/"+name);
        private Sprite Make(Texture2D tex, Rect rect, Vector2 pivot,float ppu)
        {
            var s=Sprite.Create(tex,rect,pivot,ppu,0,SpriteMeshType.FullRect);
            allocated.Add(s);
            return s;
        }
        private Sprite Art(string name)
        {
            var tex=Texture(name);
            return Make(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),tex.width);
        }

        private SpriteRenderer Show(Sprite sprite,Vector3 at,float w,float h,Color tint,int order=11,float angle=0,bool emit=true)
        {
            if(used==pool.Count)
            {
                var r=new GameObject("Linh quang").AddComponent<SpriteRenderer>();
                r.transform.SetParent(owner,false);
                pool.Add(r);
            }
            var part=pool[used++];
            if(part.HasPropertyBlock())part.SetPropertyBlock(null);
            Light.Shade(part,emit);
            part.enabled=true;
            part.sprite=sprite;
            part.sortingOrder=order;
            part.color=tint;
            part.transform.SetPositionAndRotation(at+Vector3.back*.88f,Quaternion.Euler(0,0,angle));
            part.transform.localScale=new Vector3(w,h,1);
            return part;
        }

        // A wide circle parallel to the camera cuts into the floor along its
        // southern edge. Lay both axes on the actual 30 degree ground plane.
        private void GroundSeal(Sprite art,Vector3 at,float diameter,Color color,int order)
        {
            var part=Show(art,at,diameter,diameter,color,order);
            part.transform.rotation=Quaternion.Euler(90f-TongMonView.Elevation,0,0);
        }

        private Sprite Cell(SectClip clip, float age, int rows=0)
        {
            int n=clip.grid;
            if(rows==0)rows=n;
            int cell=Clamp(FloorToInt(age*n*rows),0,n*rows-1);
            if(!clips.TryGetValue(clip.name,out var sheet))
            {
                sheet=(Texture(clip.name),new Sprite[n*rows]);
                clips.Add(clip.name,sheet);
            }
            var sprites=sheet.cells;
            if(!sprites[cell])
            {
                var tex=sheet.atlas;
                int w=tex.width/n,h=tex.height/rows;
                var rect=new Rect(cell%n*w,(rows-1-cell/n)*h,w,h);
                var pivot=new Vector2(clip.x/(float)clip.w,1-clip.y/(float)clip.h);
                sprites[cell]=Make(tex,rect,pivot,w);
            }
            return sprites[cell];
        }

        internal Gesture DrawRemote(OnlineLink.Avatar actor,Vector3 hero,Vector3 floor)
        {
            c.ShowRemote(actor.pose.skill,actor.pose.gear,actor.fight);
            Draw(hero,floor);
            return CombatArt.Cast(c);
        }

        public void Draw(Vector3 hero,Vector3 floor)
        {
            int last=used;
            used=0;
            ink.Clear();
            if(!c.Casting)ink.PlantedSword(swordRoot,SkillTempo.Clock-swordImpact);
            else if(c.Skill?.id!="CP14-1" || c.Age<c.Arrival)swordImpact=float.NegativeInfinity;
            var rupture=storm.At(c.Skill,c.Age);
            if(rupture)
            {
                if(!stormLayer)
                {
                    stormLayer=new GameObject("Huyết Ngục • Địa chấn").AddComponent<SpriteRenderer>();
                    stormLayer.transform.SetParent(owner,false);
                    var tex=Texture2D.whiteTexture;
                    stormLayer.sprite=Make(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.34f),tex.width);
                    stormLayer.sharedMaterial=rupture;
                    stormLayer.sortingOrder=-2;
                    stormLayer.transform.localScale=Vector3.one*BloodStorm.Span;
                }
                Vector3 point=TongMonView.GroundPoint(c.Goal);
                point.z=TongMonView.Active.ForegroundDepth-.88f;
                stormLayer.transform.position=point;
            }
            if(stormLayer) stormLayer.enabled=rupture;
            var cue=new UltimateSequence(c.Myriad,c.Mountain,c.PalmStrike,c.Age,c.Skill);
            if(!remote) cinematic.Draw(owner,cue);
            if(cue.Rise<1)
            {
                float span=cue.Sword?7.1f:8.75f;
                floor.z=TongMonView.Active.ForegroundDepth;
                Show(Cell(cue.Sword?gale:lotus,cue.Rise),floor,span,span,Color.white,-3);
            }
            if(charging && (!c.PalmStrike || serial!=c.CastSerial))
            {
                sound.Stop();
                charging=false;
            }
            if(c.Manifesting) Guardian(hero);
            if(c.GuardTime>Time.time && (c.GuardSource?.id is "CP46-1" or "CP48-1") &&
                (!c.Casting || ThanhQuang.Supports(c.Skill.id)))
            {
                float remaining=SkillTempo.FromSeconds(c.GuardTime-Time.time);
                if(c.Skill!=c.GuardSource)
                    ink.Ward(c.GuardSource.id,hero,SkillTempo.Clock-wardStart,remaining);
                else wardStart=SkillTempo.Clock-c.Age;
            }
            else if(c.GuardTime>Time.time)
                Show(disc,hero+Vector3.up*.44f,1.67f,1.67f,Light.Tone(c.GuardSource,new Color(.56f,.93f,1,.7f)),6,Time.time*47);
            if(c.MarkId!=null)
                GroundSeal(seal,TongMonView.GroundPoint(c.MarkPoint),1.27f,
                    Light.Tone(SectArts.ById[c.MarkId],new Color(.7f,1,1,.83f)),3);
            if(ThanhQuang.Supports(c.Field?.id))
                ink.Field(c.Field,TongMonView.GroundPoint(c.FieldPoint),c.Radius,SkillTempo.Clock);
            else if(c.Field!=null)
            {
                Color col=Light.Tone(c.Field,SectArts.Tint(c.Field.group));
                col.a=.76f;
                var center=TongMonView.GroundPoint(c.FieldPoint);
                GroundSeal(AmbienceSprites.Ring,center,2*c.Radius,col,3);
                GroundSeal(disc,center,1.2f,col,4);
            }
            if(crimsonSound && (!c.Casting || serial!=c.CastSerial))
            {
                sound.Stop();
                crimsonSound=false;
            }
            if(!c.Casting && !c.Manifesting && c.Armed && c.Form.Style!=HandStyle.Scroll &&
                System.Array.TrueForAll(c.Slots,s=>s?.Crimson==true))
                CrimsonArts.Blades(hero,DrawCrimson);
            if(c.Casting)
            {
                if(serial!=c.CastSerial)
                {
                    serial=c.CastSerial;
                    crimsonSound=c.Skill.Crimson || c.Skill.id==HeavenScroll.Id;
                    charging=c.PalmStrike;
                    if(!remote && (!charging || c.Mountain.Ultimate))
                    {
                        var audio=Resources.Load<AudioClip>(c.Skill.ResonancePath);
                        if(audio) sound.PlayOneShot(audio);
                    }
                    gate=TongMonView.GroundPoint(c.Start)+new Vector3(c.Aim.x<0?.76f:-.76f,
                        1.49f+TongMonView.ChestHeight,-.2f);
                }
                if(c.Myriad) Volley();
                else if(c.Skill.IsFlame) DrawFlame(hero);
                else if(c.Skill.id==HeavenScroll.Id)
                {
                    var camera=TongMonView.Active.View;
                    float width=camera.orthographicSize*2.18f*Max(camera.aspect,16f/9);
                    HeavenScroll.Draw(c.Skill,c.Age,hero,TongMonView.GroundPoint(c.Goal),c.Aim.x<0?-1:1,
                        c.Form.Style==HandStyle.Scroll,remote?TongMonView.GroundPoint(c.Goal):camera.transform.position,
                        remote?14f:width,DrawCrimson,remote?12f:
                        camera.orthographicSize*2.18f*Min(camera.aspect,16f/9));
                    foreach(var post in c.Posts)
                    {
                        if(!post.Placed) continue;
                        post.Seal.Draw(DrawCrimson,post.Ground,c.Age);
                        if(post.Source==HeavenScroll.Id)
                            HeavenScroll.Contact(DrawCrimson,SectCombatView.PresentedFeet(post),SkillTempo.FromSeconds(post.Age),post.Move);
                    }
                }
                else if(c.Skill.Crimson)
                {
                    CrimsonArts.Draw(c.Skill,c.Age,hero,TongMonView.GroundPoint(c.Goal),c.Aim.x<0?-1:1,DrawCrimson,rupture);
                    if(c.Skill.id==CrimsonArts.Ward)
                        c.Rush.Draw(c.Age,TongMonView.GroundPoint(c.Rush.From),hero,
                            TongMonView.GroundPoint(c.Rush.Target),DrawCrimson);
                    foreach(var post in c.Posts)
                        if(post.Placed && post.Source==c.Skill.id)
                            CrimsonArts.Contact(c.Skill,post.Move,post.Age,SectCombatView.PresentedFeet(post),DrawCrimson);
                }
                else if(c.PalmStrike) Palm();
                else Technique(c.Skill.id==ThanhQuang.EmperorId ? floor : hero);
            }
            foreach(var post in c.Posts)
            {
                if(!post.Placed || post.Age>.4f || !ThanhQuang.Supports(post.Source))continue;
                ink.Contact(post.Source,SectCombatView.PresentedFeet(post),SkillTempo.FromSeconds(post.Age));
            }
            DrawFireMarks();
            DrawLotusResponse(hero);
            ink.Submit(TongMonView.Active.ForegroundDepth-.88f);
            for(int i=used;i<last;i++) pool[i].enabled=false;
        }

        private float wardStart;
        private readonly Dictionary<string,SectClip> crimsonSheets=new();
        // Keep the lake in front of the village and its bystanders, but behind
        // the participants. Do not hide or deactivate any world objects.
        internal const int ScrollOrder=24;
        private void DrawCrimson(string key,int grid,float phase,Vector2 point,float size,float angle,float opacity,bool front)
        {
            if(remote && key is "UltimateShade" or "ScriptureSky" or "ScriptureWall" or "CrimsonDusk") return;
            if(!crimsonSheets.TryGetValue(key,out var sheet))
                crimsonSheets[key]=sheet=new SectClip {name=key,grid=grid,w=2,h=2,x=1,y=1};
            var at=new Vector3(point.x,point.y,TongMonView.Active.ForegroundDepth);
            int order=front?12:key switch
            {
                "UltimateShade" => -6,
                "ScriptureSky" => -5,
                "CrimsonDusk" or "ScriptureWall" => -4,
                "ScriptureSeal" or "ScriptureSumi" => -3,
                _ => -2
            };
            if(key=="CrimsonSteel") order++;
            if(c.Skill?.id==CrimsonArts.Prison && key==c.Skill.fx) order=-3;
            if(!remote && c.Skill?.id==HeavenScroll.Id) order+=ScrollOrder;
            float width=(key is "ScriptureKun" or "ScriptureBreach") && c.Aim.x<0 ? -size : size;
            bool emit=c.Casting && key is not ("UltimateShade" or "ScriptureSky" or "ScriptureWall" or "CrimsonDusk");
            Show(Cell(sheet,phase),at,width,size,new Color(1,1,1,opacity),order,angle,emit);
        }

        private void Guardian(Vector3 hero)
        {
            var form=c.Mountain;
            if(formSerial!=form.Serial)
            {
                formSerial=form.Serial;
                avatarOffset=0;
                var bell=Resources.Load<AudioClip>("SkillTrial/Resonance/"+MountainArt.Id);
                if(bell) sound.PlayOneShot(bell);
            }
            float phase=c.PalmStrike ? c.CastPhase : 0;
            float dx=c.Goal.x-c.Start.x;
            float offset=c.PalmStrike ? -Sign(dx)*Clamp(3.6f-Abs(dx),0,1.55f) : 0;
            avatarOffset=MoveTowards(avatarOffset,offset,Time.deltaTime*5);
            hero.z=TongMonView.Active.ForegroundDepth;
            float size=7.4f*form.AvatarScale+(c.PalmStrike && form.Ultimate ? .82f*Sin(PI*phase) : 0);
            var body=Cell(avatar,(form.AvatarCell(phase)+.5f)/(MountainArt.Grid*MountainArt.Grid));
            Show(body,hero+new Vector3(avatarOffset,.23f,0),size,size,new Color(1,1,1,Min(1,form.Remaining*3)),-2);
            Show(disc,hero+Vector3.up*.55f,1.88f,1.88f,new Color(1,.78f,.32f,.48f*form.Presence),-1,Time.time*42);
        }

        private void Palm()
        {
            if(charging && c.Beat>0)
            {
                charging=false;
                var impact=Resources.Load<AudioClip>(c.Mountain.ImpactSound);
                if(impact) sound.PlayOneShot(impact);
            }
            float width=MountainArt.PalmWidth(c.Mountain.Radius);
            Vector3 sealPoint=TongMonView.GroundPoint(c.Goal);
            // The disc spans several map tiles. Draw in front of their depth texture,
            // but keep actors above the indicator until the downward strike.
            sealPoint.z=TongMonView.Active.ForegroundDepth;
            bool strike=MountainArt.InFront(c.CastPhase);
            var sheet=c.Mountain.Ultimate ? heaven : SectArts.Clips[c.Skill.id];
            Show(Cell(sheet,c.CastPhase),sealPoint,width,width,Color.white,strike?11:-1);
        }

        private void Technique(Vector3 hero)
        {
            var skill=c.Skill;
            if(ThanhQuang.Supports(skill.id))
            {
                Vector3 goal=c.SelfCast && !c.IsDash ? hero : TongMonView.GroundPoint(c.Goal);
                // Ground seals stay on the floor. Only directed hits track the
                // current height of a foe, including its knock-up animation.
                if(!c.SelfCast && !c.IsDash && (skill.IsWeapon || skill.mode=="SummonAttack"))
                    foreach(var post in c.Posts)
                    {
                        if(!post.Placed || (post.Feet-c.Goal).sqrMagnitude>.0025f)continue;
                        goal=SectCombatView.PresentedFeet(post);
                        break;
                    }
                if(skill.id=="CP14-1" && c.Age>=c.Arrival)
                {
                    // The embedded blade stays on the floor, even if the target recoils.
                    if(float.IsNegativeInfinity(swordImpact))
                    {
                        swordImpact=SkillTempo.Clock-(c.Age-c.Arrival);
                        swordRoot=TongMonView.GroundPoint(c.Goal);
                    }
                    goal=swordRoot;
                }
                ink.Cast(skill,TongMonView.GroundPoint(c.Start),hero,goal,c.Aim,
                    c.Age,c.Release,c.Arrival,c.Length,gap:c.PairGap);
                if(c.Projectile && !c.HandLaunch && c.Age>=c.Release &&
                    c.Age<c.Arrival+(skill.mode=="Boomerang"?.28f:0))
                {
                    float travel=c.Age<=c.Arrival?InverseLerp(c.Release,c.Arrival,c.Age):
                        1-InverseLerp(c.Arrival,c.Arrival+.28f,c.Age);
                    Light.Flight(Vector3.Lerp(hero,goal,travel)+Vector3.up*.66f,c.Goal,travel,
                        Light.Tone(skill,SectArts.Tint(skill.group)),true);
                }
                return;
            }
            var clip=SectArts.Clips[skill.id];
            Color tint=Light.Tone(skill,SectArts.Tint(skill.group));
            float age=c.Age, side=c.Aim.x<0?-1:1;
            float focus=InverseLerp(0,c.Release,age);
            Vector3 target=TongMonView.GroundPoint(c.Goal);
            Vector3 chest=hero+Vector3.up*TongMonView.ChestHeight;
            Vector3 point=target+Vector3.up*.66f;
            if(age<c.Release)
            {
                float span=.4f+.72f*focus;
                Show(AmbienceSprites.Ripple,hero,span,span*.52f,tint,4);
                tint.a=.52f*focus;
                Show(AmbienceSprites.SoftDot,chest+Vector3.right*(.26f*side),.61f,.61f,tint);
            }

            if(skill.id=="CP15-2")
            {
                float plunge=SmoothStep(0,1,InverseLerp(c.Release-.08f,c.Arrival,age));
                for(int i=-4;i<=4;i++)
                {
                    float a=i*.31f;
                    Vector3 start=point+new Vector3(Sin(a)*2.33f,1.1f+Cos(a)*1.7f,0);
                    float size=SmoothStep(0,1,(age-.1f*Abs(i))/.28f)*(1-InverseLerp(c.Arrival,c.Arrival+.14f,age));
                    Blade(Vector3.Lerp(start,point,plunge),point-start,size*1.47f,0);
                }
            }
            else if(c.Projectile && (remote || !c.HandLaunch) && age>=c.Release && age<c.Arrival+(skill.mode=="Boomerang"?.28f:0))
            {
                float f=age<=c.Arrival?InverseLerp(c.Release,c.Arrival,age):1-InverseLerp(c.Arrival,c.Arrival+.28f,age);
                Vector3 flight=Vector3.Lerp(chest,point,f), line=point-chest;
                Light.Flight(flight,c.Goal,f,tint,true);
                if(skill.mode=="Boomerang")
                    Show(disc,flight,.86f,.86f,tint,12,age*740);
                else if(skill.group=="sword") Blade(flight,line,1.34f,skill.id=="CP14-2"?2:0);
                else Show(AmbienceSprites.SoftDot,flight,.84f,.84f,tint,12);
                Show(AmbienceSprites.SoftDot,flight-line.normalized*.28f,.97f,.19f,tint,10,Angle(line));
            }

            bool melee=clip.family=="melee";
            float begin=c.SelfCast || c.IsDash ? 0 : Max(0,c.Arrival-(melee?.094f:.16f));
            if(age<begin) return;
            float progress=InverseLerp(begin,c.Length,age);
            float width=Clamp(clip.w*.022f,1.6f,4.5f);
            if(skill.mode.EndsWith("Zone") || skill.mode=="Area")
                width=Clamp(skill.radius*1.64f,3,6);
            Vector3 origin=c.SelfCast ? hero : target;
            if(melee)
            {
                var offset=skill.id switch{"CP06-2"=>70,"CP03-2"=>17,"CP14-1"=>29,"CP11-1"=>34,_=>37};
                origin.x-=side*offset*width/clip.w;
            }
            Show(Cell(clip,progress),origin,side*width,width,Color.white,10);
        }

        private static float Angle(Vector3 dir) => Atan2(dir.y,dir.x)*Rad2Deg;
        private void Blade(Vector3 tip,Vector3 dir,float length,int variant)
        {
            if(length>.01f) Show(swords[variant],tip,length,length*.78f,Color.white,12,Angle(dir));
        }

        private void Volley()
        {
            float age=c.Age;
            float power=SmoothStep(0,1,age/.92f)*(1-InverseLerp(8.94f,9.52f,age));
            if(power>0)
            {
                Show(seal,gate,4.08f*power,4.08f*power,new Color(.84f,1,.98f,.96f),4,-age*13);
                for(int i=0;i<TrialRelics.HaloCount;i++)
                {
                    float a=TrialRelics.HaloAngle(age)+i*PI*2/TrialRelics.HaloCount;
                    Vector3 dir=new Vector3(Cos(a),Sin(a),0);
                    float length=i%2==0?1.23f:.96f;
                    Show(swords[0], gate+dir*((1.14f+length)*power),length*power,length*.72f*power,Color.white,5,Angle(dir));
                }
            }
            Vector3 stream=Vector3.zero;
            for(int i=c.Landed;i<c.Launched;i++)
            {
                bool final=i==TrialRelics.Last, red=i>=TrialRelics.SilverCount;
                float f=InverseLerp(TrialRelics.Launch(i),TrialRelics.Arrival(i),age);
                Vector3 end=c.Targets[i].Ground+Vector3.up*.67f;
                Vector3 start=final?end+Vector3.up*5.45f:gate+(Vector3)c.Exits[i];
                var direction=end-start;
                Vector3 tip=Vector3.Lerp(start,end,final?f*f:f);
                stream+=tip;
                float size=final?3.62f:red?1.21f:.76f+(i%4)*.06f;
                Blade(tip,direction,size*SmoothStep(0,1,f/.18f),final?2:red?1:0);
            }
            if(Light.Night)
            {
                var last=c.Launched==TrialRelics.Count ? c.Targets[TrialRelics.Last].Ground : Vector3.zero;
                Light.Volley(gate,power,stream,c.Launched-c.Landed,c.Landed>=TrialRelics.SilverCount,last,age-TrialRelics.Finish);
            }
            if(c.Landed>0 && age-TrialRelics.Arrival(c.Landed-1)<.16f)
            {
                var p=c.Targets[c.Landed-1];
                Show(Cell(SectArts.Clips[c.Skill.id],(age-TrialRelics.Arrival(c.Landed-1))/.16f),
                    p.Ground,1.6f,1.6f,Color.white);
            }
            if(c.Landed==TrialRelics.Count)
            {
                var at=c.Targets[TrialRelics.Last].Ground;
                float t=InverseLerp(TrialRelics.Finish,TrialRelics.LandedAt,age);
                Blade(at,Vector3.down,3.62f*(1-InverseLerp(.54f,1,t)),2);
                float r=1+6*t;
                Show(AmbienceSprites.Ripple,at,r,r*.55f,new Color(1,.83f,.32f,1-t),11);
                at.z=TongMonView.Active.ForegroundDepth;
                Show(Cell(rupture,t),at,8.5f,8.5f,Color.white,14);
            }
        }

        public void Dispose()
        {
            if(flameMaterial) Object.Destroy(flameMaterial);
            if(loopSprite) Object.Destroy(loopSprite);
            ink.Dispose();
            Light.Dispose();
            if(stormLayer) Object.Destroy(stormLayer.gameObject);
            storm.Dispose();
            cinematic.Dispose();
            foreach(var sprite in allocated) Object.Destroy(sprite);
        }
    }
}
