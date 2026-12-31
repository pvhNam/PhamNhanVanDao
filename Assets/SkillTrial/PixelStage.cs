using PhamNhanVanDao.World;
using UnityEngine;
using UnityEngine.UI;

namespace PhamNhanVanDao.SkillTrial
{
    // Everything in the trial is drawn on the same canvas as the effect sheets.
    internal sealed class PixelStage
    {
        public Transform FirstActor => body[0].transform;
        public RawImage HeroImage => body[0];
        private readonly TrialVisuals art;
        private readonly RectTransform root;
        private readonly RawImage[] body = new RawImage[7], shadow = new RawImage[7];
        public readonly HeavenScroll.Binding[] Seals = new HeavenScroll.Binding[3];
        private readonly float[] elevation = new float[7];
        public float RivalHeight(int slot) => elevation[slot==0 ? 1 : slot+2];
        private readonly bool tiger = PeakTraining.Mission == ChapterStep.Tiger;
        public readonly TrialRelics Relics = new TrialRelics();

        public PixelStage(RectTransform root, TrialVisuals art)
        {
            this.root=root;
            this.art=art;
            string[] sprites={"Jade",tiger?"Tiger":"Ember","Mist","Ember","Ember","Crane","Jade"};
            for (int i=0;i<body.Length;i++)
            {
                shadow[i]=Image("Shade",112,32);
                shadow[i].color=new Color(1,1,1,.55f);
            }
            for (int i=0;i<body.Length;i++)
            {
                body[i]=Image(sprites[i],192,128);
                body[i].rectTransform.pivot=new Vector2(.5f,6f/64);
            }
            heroTexture=body[0].texture;
        }

        private RawImage Image(string name,int w,int h)
        {
            var obj=new GameObject("Pixel "+name,typeof(RectTransform),typeof(RawImage));
            var raw=obj.GetComponent<RawImage>();
            raw.transform.SetParent(root,false);
            raw.texture=art.Texture("PixelFX/"+name);
            raw.raycastTarget=false;
            raw.rectTransform.sizeDelta=new Vector2(w,h);
            return raw;
        }

        // Impact pose is local to the affected fighter. The rest of the scene keeps moving.
        private struct Reaction
        {
            public float Start, Span, Force, Side;
            public bool Blocked, Rising, Fatal, Support, Slam;
            public SkillMotion Motion;
        }
        private readonly Reaction[] reactions = new Reaction[5];

        internal float EmperorPressure { get; set; }
        public string LastResponse { get; private set; }
        public void ResetReactions()
        {
            LastResponse=null;
            EmperorPressure=0;
            StopCast();
            System.Array.Clear(lastFoot,0,lastFoot.Length);
            System.Array.Clear(stride,0,stride.Length);
            System.Array.Clear(reactions,0,reactions.Length);
            System.Array.Clear(elevation,0,elevation.Length);
        }

        public void Respond(int index,string source,float side)
        {
            var motion=SkillMotion.For(source);
            var current=reactions[index];
            if(motion.Span==0 || current.Fatal || (!current.Support && Time.time-current.Start<current.Span)) return;
            LastResponse=source;
            reactions[index]=new Reaction { Start=Time.time, Span=motion.Span, Motion=motion,
                Side=Mathf.Sign(side), Support=true };
        }

        public void EndGesture()
        {
            if(reactions[0].Support) reactions[0]=default;
        }

        public void React(int index, Vector2 incoming, float force, float span, bool blocked, bool rising, bool fatal,
            string source=null, SkillMotion motion=default)
        {
            LastResponse=source;
            reactions[index]=new Reaction { Start=Time.time, Span=span, Force=force,
                Motion=motion, Side=Mathf.Sign(incoming.x), Blocked=blocked, Rising=rising, Fatal=fatal,
                Slam=source==CrimsonArts.Prison && motion.Contact==Pose.Lift && motion.Recover==Pose.Kneel };
        }

        private readonly Texture heroTexture;
        private Texture2D hands;
        private Texture2D Hands => hands ? hands : hands=art.Texture("PixelFX/ScriptureHands");
        private Texture2D castSheet;
        private int castRow;
        private float castStart, releaseAt, castEnd;
        private string casting;
        private bool faceLeft;
        private float[] contacts;

        public void StopCast()
        {
            casting=null;
            if(heroTexture) body[0].texture=heroTexture;
        }

        public void Cast(string id,bool left,float lead,float duration,float[] beats)
        {
            if(id==TrialRelics.Myriad)
            {
                StopCast(); // Row 6 floats with the seal, no attack or sword swing.
                return;
            }
            int index=id.StartsWith("HA01-") ? 102+id[5]-'1' :
                id==MountainArt.Id ? 101 : ((id[2]-'0')*10+id[3]-'0'-1)*2+id[5]-'1';
            castSheet=id==HeavenScroll.Id ? Hands : art.Texture("PixelFX/Casting"+index/25);
            castRow=id==HeavenScroll.Id ? 4 : index%25;
            castStart=SkillTempo.Clock;
            releaseAt=lead;
            castEnd=Mathf.Max(duration,lead+.39f);
            contacts=beats;
            faceLeft=left;
            casting=id;
        }

        private int CastFrame(float t,ref float lift)
        {
            if(casting==ThanhQuang.EmperorId)
            {
                lift+=ThanhQuang.EmperorLift(t)*TrialState.PixelsPerMetre;
                return Mathf.RoundToInt(ThanhQuang.EmperorFrame(t));
            }
            if(casting==CrimsonArts.Prison)
                lift+=BloodStorm.Lift(t,contacts[^1])*TrialState.PixelsPerMetre;
            if(casting.StartsWith("HA01-"))
                return Mathf.RoundToInt(CrimsonArts.Frame(t,contacts,castEnd,casting==CrimsonArts.Ward));
            float release=releaseAt;
            float end=castEnd;
            float start=0;
            int row=castRow;
            if(casting=="CP15-2" && t<release-.36f)
            {
                lift+=24*Mathf.SmoothStep(0,1,t/.6f);
                return t<.45f?Mathf.RoundToInt(4*t/.45f):5+Mathf.RoundToInt(Mathf.Sin(t*6));
            }
            else if(casting=="CP15-2")
            {
                lift+=24*(1-Mathf.InverseLerp(release,release+.24f,t));
                if(t<release)return Mathf.RoundToInt(Mathf.Lerp(5,8,Mathf.InverseLerp(release-.36f,release,t)));
            }
            else if(contacts!=null && contacts.Length==3)
            {
                // Three linked attacks, with the transition between each pair at half time.
                int n=t<(contacts[0]+contacts[1])*.5f?0:t<(contacts[1]+contacts[2])*.5f?1:2;
                row=n==0?24:n==1?5:20;
                start=n==0?0:(contacts[n-1]+contacts[n])*.5f;
                release=contacts[n];
                if(n<2)end=(release+contacts[n+1])*.5f;
            }
            if(casting is "CP02-1" or "CP02-2" or "CP15-1" or "CP36-2" or "CP38-1" or "CP46-2")
                lift+=17*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/(release+.13f)));
            int frame=t<release?Mathf.RoundToInt(8*Mathf.InverseLerp(start,release,t)):
                8+Mathf.RoundToInt(7*Mathf.InverseLerp(release,end,t));
            return (row-castRow)*16+frame;
        }

        private static void Position(RawImage raw,Vector2 pos)
        {
            raw.rectTransform.anchoredPosition=new Vector2(Mathf.Round(pos.x),Mathf.Round(pos.y));
        }

        static void DrawHands(RawImage raw,Texture2D sheet,int cell,bool left,Vector2 foot,Color tint,float lean)
        {
            raw.texture=sheet;
            raw.rectTransform.sizeDelta=new Vector2(256,160);
            raw.rectTransform.pivot=new Vector2(left?66/128f:62/128f,9/80f);
            raw.rectTransform.localRotation=Quaternion.Euler(0,0,lean);
            Position(raw,foot);
            raw.color=tint;
            Rect cel=TrialVisuals.Tile(cell,new Vector2Int(16,sheet.height/80));
            raw.uvRect=left?new Rect(cel.xMax,cel.y,-cel.width,cel.height):cel;
        }

        private void Draw(int index,Vector2 foot,int row,float phase,bool left,Color tint,
            float lift=0,bool animal=false,int scrollRow=-1)
        {
            RawImage raw=body[index];
            shadow[index].enabled=raw.enabled=true;
            Position(shadow[index],foot);
            float tilt=row==5?(left?78:-78):0;
            Reaction hit=index<reactions.Length ? reactions[index] : default;
            float age=Time.time-hit.Start;
            if(index==0)
            {
                if(Relics.SideCast && row!=5 && !hit.Fatal)
                {
                    row=6;
                    phase=Loop(.65f);
                    left=false;
                    if(hit.Support) hit=default;
                }
                float elapsed=SkillTempo.Clock-castStart;
                if(casting==MountainArt.Id && row==1 && elapsed<castEnd)
                {
                    // Let the walk cycle drive the legs, keeping the strike's clock intact.
                    raw.texture=heroTexture;
                    raw.rectTransform.sizeDelta=new Vector2(192,128);
                    raw.rectTransform.pivot=new Vector2(.5f,6f/64);
                    raw.rectTransform.localRotation=Quaternion.identity;
                    Position(raw,foot);
                    raw.color=tint;
                    Rect walking=TrialVisuals.Tile(8+(int)(Mathf.Repeat(Time.time*1.65f,1)*8),new Vector2Int(8,heroTexture.height/64));
                    raw.uvRect=left?new Rect(walking.xMax,walking.y,-walking.width,walking.height):walking;
                    return;
                }
                if(casting!=null && elapsed<castEnd && row!=5 && (hit.Support || age>=hit.Span))
                {
                    if(casting==CrimsonArts.Ward) faceLeft=left;
                    int frame;
                    if(casting==HeavenScroll.Id)
                    {
                        var pose=HeavenScroll.Body(elapsed);
                        float side=faceLeft?-1:1;
                        foot.x+=side*pose.Shift*TrialState.PixelsPerMetre;
                        lift+=pose.Lift*TrialState.PixelsPerMetre;
                        tilt=-side*pose.Lean;
                        frame=Mathf.RoundToInt(pose.Frame);
                    }
                    else frame=CastFrame(elapsed,ref lift);
                    DrawHands(raw,castSheet,castRow*16+frame,faceLeft,foot+Vector2.up*lift,tint,tilt);
                    return;
                }
                if(casting!=null && (casting!=CrimsonArts.Ward || elapsed>=castEnd || row==5)) StopCast();
                if(scrollRow>=0 && row!=5 && row!=6 && age>=hit.Span && !hit.Fatal)
                {
                    int cell=scrollRow==0 ? (row==1?8:0)+Mathf.Clamp((int)(phase*8),0,7)
                        : 16*scrollRow+Mathf.Clamp((int)(phase*16),0,15);
                    DrawHands(raw,Hands,cell,left,foot+Vector2.up*lift,tint,0);
                    return;
                }
                raw.texture=heroTexture;
                raw.rectTransform.pivot=new Vector2(.5f,6/64f);
            }
            if(age<hit.Span || hit.Fatal)
            {
                float t=Mathf.Clamp01(age/hit.Span);
                float recoil=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,1,t));
                float arc=4*t*(1-t);
                if(hit.Slam)
                {
                    float u=Mathf.InverseLerp(.075f,.69f,t);
                    float hop=Mathf.InverseLerp(.69f,.90f,t);
                    lift+=(4*u*(1-u)+.60f*hop*(1-hop))*hit.Motion.Lift;
                    row=t<.08f?(int)Pose.Fold:t<.69f?(int)Pose.Lift:hit.Fatal?(int)Pose.Down:(int)Pose.Kneel;
                    phase=.5f;
                    float land=hit.Fatal?84:0;
                    tilt=-hit.Side*Mathf.Lerp(hit.Motion.Tilt*Mathf.SmoothStep(0,1,t/.26f),land,
                        Mathf.SmoothStep(0,1,(t-.51f)/.38f));
                }
                else if(hit.Fatal)
                {
                    row=t<.48f?4:5;
                    phase=.48f;
                    tilt=-hit.Side*Mathf.SmoothStep(12,84,t);
                    lift+=arc*31;
                }
                else if(hit.Motion.Span>0)
                {
                    var m=hit.Motion;
                    // The collision loads the leading foot first. Land before recovering.
                    float split=m.Lift>15?.65f:.53f;
                    bool first=t<split;
                    float local=first?t/split:(t-split)/(1-split);
                    float weight=first && !hit.Support ? 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.32f,1,local))
                        : Mathf.Sin(local*Mathf.PI);
                    float pulse=m.Pulses==0?0:Mathf.Sin(t*m.Pulses*2*Mathf.PI)*(1-t);
                    row=(int)(first?m.Contact:m.Recover);
                    phase=Mathf.Clamp01(.5f*weight+.17f*pulse);
                    float air=Mathf.Clamp01(t/(split+.06f));
                    float strength=hit.Support?1:1.32f;
                    lift+=4*air*(1-air)*m.Lift*strength;
                    if(!hit.Support && m.Lift>10 && air>=1)
                    {
                        row=(int)Pose.Brace;
                        phase=.5f*(1-Mathf.InverseLerp(split+.06f,1,t));
                    }
                    tilt=-hit.Side*strength*(m.Tilt*weight*(first?1:-.32f)+pulse*5);
                    if(!hit.Support)
                        tint=Color.Lerp(Color.white,new Color(1,.56f,.46f),Mathf.Clamp01(1-age/.12f));
                }
                else
                {
                    row=hit.Blocked?3:4;
                    phase=.5f*recoil;
                    tilt=-hit.Side*recoil*hit.Force*21;
                    if(!hit.Blocked)lift+=arc*(hit.Rising?49:hit.Force*hit.Force*17);
                }
                if((hit.Fatal && t<.85f) || (!hit.Fatal && hit.Motion.Span==0))
                    tint=Color.Lerp(Color.white,hit.Blocked?new Color(.48f,.91f,1):new Color(1,.34f,.24f),recoil);
            }
            // Compress on landing and stretch briefly on launch, keeping the feet pinned.
            float squash=0;
            if(!hit.Support && !hit.Fatal && !hit.Blocked && age<hit.Span)
            {
                float progress=age/hit.Span;
                squash=hit.Motion.Lift>10 ? .15f*Mathf.Max(0,1-Mathf.Abs(progress-.71f)*7)
                    : .09f*Mathf.Clamp01(1-age/.12f);
            }
            if(index==1 && EmperorPressure>0 && !animal && !hit.Fatal && row!=(int)Pose.Down)
            {
                row=(int)Pose.Brace;
                phase=.18f+.52f*EmperorPressure;
                squash+=.115f*EmperorPressure;
                tilt+=(left?-1:1)*11*EmperorPressure;
                tint=Color.Lerp(tint,new Color(1,.64f,.36f),.66f*EmperorPressure);
            }
            int rival=index==1?0:index==3 || index==4?index-2:-1;
            if(rival>=0 && Seals[rival].Held)
                lift=Seals[rival].Lift*TrialState.PixelsPerMetre;
            elevation[index]=lift/TrialState.PixelsPerMetre;
            Position(raw,foot+Vector2.up*lift);
            raw.color=tint;
            raw.rectTransform.sizeDelta=new Vector2((animal?128:192)*(1+squash*.54f),128*(1-squash));
            int tile=Mathf.Clamp((int)(phase*8),0,7);
            Rect uv=TrialVisuals.Tile(animal?tile:row*8+tile,new Vector2Int(8,animal?1:raw.texture.height/64));
            raw.uvRect=left?new Rect(uv.xMax,uv.y,-uv.width,uv.height):uv;
            raw.rectTransform.localRotation=Quaternion.Euler(0,0,tilt);
        }

        private static float Loop(float speed)=>Mathf.Repeat(Time.time*speed,1);
        private readonly Vector2[] lastFoot = new Vector2[5];
        private readonly float[] stride = new float[5];
        private void Rival(int index,Vector2 foot,Vector2 player,float hurt,bool dead,bool attack=false)
        {
            int row=dead?5:hurt>0?4:attack?2:0;
            float phase=hurt>0?Mathf.Clamp01(1-hurt/.4f):Loop(attack?1.8f:.62f);
            float travel=lastFoot[index]==default?0:Vector2.Distance(lastFoot[index],foot);
            lastFoot[index]=foot;
            if(row==0 && travel>.01f && travel<32)
            {
                stride[index]=Mathf.Repeat(stride[index]+travel/72,1);
                row=1;
                phase=stride[index];
            }
            Color tint=dead?new Color(.65f,.58f,.75f,.61f):hurt>0?new Color(1,.52f,.55f):Color.white;
            Draw(index,foot,row,phase,player.x<foot.x,tint,0,index==1 && tiger);
        }

        public void Animate(Vector2 player,Vector2 direction,string clip,float phase,Vector2 dummy,
            float hurt,float attack,bool dead,Vector2 ally,bool hidden,bool defeated,int scrollRow=-1)
        {
            int row=Relics.SideCast ? 6 : clip switch
            {
                "Idle"=>0,"Run" or "SwordSlide" or "SwordDash"=>1,
                "SwordWide" or "SwordCounter" or "SwordCombo" or "SwordHeavy" or "SwordThrust" or "SwordUpper"=>2,
                _=>3
            };
            if(clip=="SwordCombo")phase=Mathf.Repeat(phase*3,1);
            Draw(0,player,defeated?5:row,row==6?Loop(.8f):phase,direction.x<0,
                hidden?new Color(.54f,.65f,1,.45f):Color.white,Relics.Elevation,scrollRow:scrollRow);
            Rival(1,dummy,player,hurt,dead,attack>0);
            Draw(2,ally,0,Loop(.51f),false,Color.white);
        }

        public void Flank(int i,bool visible,Vector2 foot,Vector2 player,float hurt,bool dead)
        {
            if(visible) Rival(i+3,foot,player,hurt,dead);
            else body[i+3].enabled=shadow[i+3].enabled=false;
        }

        public void Spirits(string beast,Vector2 foot,Vector2 facing,float elevation,Vector2? mark,Vector2 direction)
        {
            if(beast==null) body[5].enabled=shadow[5].enabled=false;
            else
            {
                body[5].texture=art.Texture("PixelFX/"+beast);
                Draw(5,foot,0,Loop(1.5f),facing.x<0,Color.white,elevation*38+13,true);
            }
            if(mark.HasValue) Draw(6,mark.Value,0,Loop(.62f),direction.x<0,new Color(.57f,.33f,1,.56f));
            else body[6].enabled=shadow[6].enabled=false;
        }
    }
}
