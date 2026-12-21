using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.World
{
    internal sealed partial class HeroActionView
    {
        private readonly SectSkillView arts;
        private readonly SpriteRenderer[] props=new SpriteRenderer[2];
        private readonly SpriteRenderer[] shots=new SpriteRenderer[2];
        private readonly SpriteRenderer[] motes=new SpriteRenderer[4];
        private Sprite pixel;
        private readonly List<SpriteRenderer> strokes = new();
        private int usedStrokes;
        private readonly Vector3[] missileStart = new Vector3[2];
        private readonly Vector3[] tipHistory=new Vector3[12];
        private readonly float[] tipTimes=new float[12];
        private int trailCast=-1, tipCount;

        private void SetupHands()
        {
            props[0]=Light("Binh khí · phải");
            props[1]=Light("Binh khí · trái");
            var white = Texture2D.whiteTexture;
            pixel = Sprite.Create(white, new Rect(0,0,white.width,white.height), new Vector2(.5f,.5f), white.width);
            foreach(var prop in props)
            {
                prop.sortingOrder=9;
                prop.sharedMaterial=WeaponLook.PixelMaterial;
            }
        }

        private void HideHands()
        {
            for (int i=0; i<usedStrokes; i++) strokes[i].enabled=false;
            usedStrokes=0;
            foreach(var prop in props) prop.enabled=false;
            foreach(var shot in shots) if(shot) shot.enabled=false;
            foreach(var mote in motes) if(mote) mote.enabled=false;
        }

        private void DisposeHands() => Object.Destroy(pixel);

        private void Line(Vector3 a,Vector3 b,float width,Color color,int order=9)
        {
            if(usedStrokes==strokes.Count) strokes.Add(Light("Nét động tác"));
            var renderer=strokes[usedStrokes++];
            renderer.sprite=pixel;
            renderer.sortingOrder=order;
            var d=b-a;
            d.z=0;
            Beam(renderer,(a+b)*.5f,Quaternion.Euler(0,0,Atan2(d.y,d.x)*Rad2Deg),
                d.magnitude+width*.38f,width,color,color.a);
        }

        private static Vector3 Polar(float degrees) =>
            new Vector3(Cos(degrees*Deg2Rad), Sin(degrees*Deg2Rad),0);

        private static float Window(float t, float center, float span) =>
            SmoothStep(1,0,Abs(t-center)/span);

        private static Vector3 Project(Vector2 v) => new Vector3(v.x,v.y*.5f,0);

        // In a side view the visible fist can be behind the other one. Use
        // the character's facing so the prop clears the hair and shoulders.
        private (float angle,float outward) Guard(int hand)
        {
            float outward=hand==0 ? state.GuardSide : -state.GuardSide;
            if(weapon.Form.Style==HandStyle.Shot) outward=Sign(state.Grip.x-state.OtherGrip.x);
            float tilt=weapon.Rest;
            if(Abs(state.Facing.x)>.924f &&
                weapon.Form.Style is HandStyle.Sword or HandStyle.Saber or HandStyle.Heavy or HandStyle.Axe)
            {
                outward=Sign(state.Facing.x);
                tilt=Min(tilt,38);
            }
            return (90-outward*(90-tilt),outward);
        }

        // Guard height, preparation and follow-through. Negative keys are the
        // three alternate flying swords; positives are the stable inventory IDs.
        private (float height,float draw,float finish) SwordPose => (heldItem>0 ? heldItem : -equipped) switch
        {
            -1 => (.90f, 17, -9),  // Băng Tâm
            -2 => (.36f, -23, 19), // Tử Tinh
            -3 => (.14f, 32, -22), // Hắc Long
            1 => (.78f, -14, 8),   // Trúc Kiếm
            3 => (.48f, 11, -18),  // Thiết Kiếm
            10 => (1.08f, 21, 7),
            21 => (.28f, -31, 23),
            28 => (.96f, 6, -29),
            29 => (.67f, 30, -34),
            30 => (.08f, -38, 30),
            _ => (.58f, 0, 0)
        };

        // Hands are already drawn by the locomotion sprite. Changes to a cast's wrist
        // track rotate the prop at that pixel, never translate a second arm over it.
        private void DrawEquipped(Vector3 feet)
        {
            var c=state.Combat;
            var style=weapon.Form.Style;
            var dir=Project(state.Facing);
            float side=state.Facing.x<0?-1:1;
            float axis=Atan2(dir.y,dir.x)*Rad2Deg;
            var aura=weapon.Tint;
            if(style==HandStyle.Scroll)
            {
                bool launch=c.Active && (!c.Casting || c.HandLaunch);
                float beat=!c.Active ? -1 : c.Casting ? (c.Age-c.Release)*1.5f : c.Phase-SectCombat.FirePhase(0);
                float pulse=ScrollWeapon.Pulse(beat);
                var gesture=ScrollWeapon.Gesture(side,c.Casting?0:c.Move,beat,Time.time);
                var center=feet+(Vector3)gesture.offset+Vector3.back*1.28f;
                float width=ScrollWeapon.Width(pulse);
                props[0].sprite=ScrollWeapon.Page(ScrollWeapon.Cell(Time.time));
                Beam(props[0],center,Quaternion.Euler(0,0,gesture.angle),
                    width,width,Color.white,1);
                Beam(shine,center,Quaternion.identity,width,width*.74f,aura,.18f+.23f*pulse);
                if(launch) Missile(0,center,dir,aura);
                return;
            }
            bool melee=!weapon.Form.Ranged && style!=HandStyle.Lash;
            for(int i=0;i<(weapon.Form.Paired?2:1);i++)
            {
                Vector3 hand=i==0?state.Grip:state.OtherGrip;
                if(i==1) props[i].sortingOrder=state.OtherHandOrder;
                hand.z=feet.z-1.25f;
                if(style==HandStyle.Twin)
                {
                    EmberHand(i,hand,side,c.Casting?-c.Pose(6):0);
                    continue;
                }
                float phase=c.Phase-weapon.Beat(i);
                if(c.Casting)
                {
                    phase=(c.Frame-8)*.05f;
                    if(c.PairGap>0) phase=(c.Age-c.Release-i*c.PairGap)*1.5f;
                }
                bool lash=style==HandStyle.Lash && c.Active && phase>-.40f && phase<.43f;
                if(lash)
                {
                    Lash(feet,hand,dir,side,phase+.47f,aura);
                    continue;
                }
                bool launch=c.Active && weapon.Form.Ranged && (!c.Casting || c.HandLaunch);
                if(launch)
                {
                    Missile(i,hand,dir,aura);
                    if(style is HandStyle.Arrows or HandStyle.Needle && phase>=0 &&
                        (c.Casting?c.Age<c.Arrival+i*c.PairGap+.08f:c.Phase<.91f)) continue;
                }
                float drive=c.Active?Window(phase,0,.16f):0;
                var (rest,outward)=Guard(i);
                float bearing=rest;
                float size=weapon.Height*(1-weapon.Palm/256f);
                bool solid=c.Active && melee && (!c.Casting || c.Skill.IsWeapon && !c.Projectile && !c.SelfCast);
                if(c.Active)
                {
                    float weight=SmoothStep(0,1,Min((phase+.34f)/.13f,(.38f-phase)/.16f));
                    float swing=weapon.Swing(phase,i,c.Casting?0:c.Move);
                    bool upright=style is HandStyle.Censer or HandStyle.Lyre or HandStyle.Chime;
                    float basis=upright?(side==1?0:180):axis;
                    if(c.Casting)
                    {
                        float wrist=i==0 ? c.Pose(4)-7-(c.Pose(5)+18)*.6f : c.Pose(7)+6-(c.Pose(8)+14)*.6f;
                        float arc=Clamp(-c.Pose(6)-28+wrist,-105,105);
                        swing+=arc*(melee?.55f:.18f)*(1-drive);
                        if(c.Skill.mode=="Combo" && c.Age>=c.Release && c.Age<c.Release+.44f)
                            swing=-87*Sin((c.Age-c.Release)*PI/.22f);
                    }
                    else if(solid && style!=HandStyle.Gloves)
                    {
                        // Match the collision sweep in the projected plane. Retain each
                        // item's anticipation and recovery outside the contact window.
                        var sample=Project(Quaternion.Euler(0,0,c.Bearing(c.Phase))*c.Aim);
                        float path=Atan2(sample.y,sample.x)*Rad2Deg;
                        float contact=Window(phase,0,.23f);
                        swing=LerpAngle(swing,side*DeltaAngle(axis,path),contact);
                    }
                    bearing=LerpAngle(rest,basis+side*swing,weight);
                    if(c.Casting && c.Skill.id=="CP13-2" && melee)
                        bearing-=side*360*SmoothStep(0,1,(c.Frame-8)/5);
                    if(solid && style!=HandStyle.Gloves)
                    {
                        var delta=TongMonView.GroundPoint(c.Casting?c.Goal:c.BasicTo)+Vector3.up*.68f-hand;
                        delta.z=0;
                        float contact=Window(phase,0,.089f);
                        if(delta.sqrMagnitude>.01f)
                        {
                            bearing=LerpAngle(bearing,Atan2(delta.y,delta.x)*Rad2Deg,contact);
                        }
                    }
                    if(style==HandStyle.Chime) bearing+=side*Sin(phase*32)*drive*(heldItem==26?24:6);
                    if(style==HandStyle.Lyre) bearing+=side*Sin(phase*49)*drive*6;
                }
                Vector3 shaft=Polar(bearing)*size;
                var flex=c.Active?weapon.Flex(phase):Vector2.one;
                if((c.Active?side:outward)<0) flex.x=-flex.x;
                if(style==HandStyle.Gloves && i==1) flex.x=-flex.x;
                Hold(i,hand,shaft,flex);
                if(solid && i==0 && c.Casting) Sweep(hand,shaft,aura);
                if(drive>.01f)
                    Beam(i==0?shine:glint,hand+shaft*.77f,Quaternion.identity,.69f,.69f,aura,drive*.52f);
            }
        }

        private void EmberHand(int index,Vector3 grip,float facing,float turn)
        {
            var c=state.Combat;
            bool right=index==0;
            props[index].sprite=TwinEmber.Model;
            props[index].flipX=false;
            float sign=right ? 1:-1;
            float guard=90-sign*state.GuardSide*31;
            float angle=guard;
            float length=weapon.Height*(1-TwinEmber.Grip/256f);
            float hit=0;
            float fireArc=0;
            if(c.Active)
            {
                // Keep separate winding, crossing and recoil on the same clock as each impact.
                bool triple=c.Casting && c.Skill.mode=="Combo";
                float phase=c.Casting ? (c.Age-c.Release-index*c.PairGap)*1.25f : c.Phase-SectCombat.TwinPhase(index);
                if(triple)
                {
                    float stroke=right && c.Age>c.Release+.22f ? .44f : index*.22f;
                    phase=(c.Age-c.Release-stroke)*1.45f;
                }
                hit=Window(phase,0,.135f);
                bool reverse=!c.Casting && c.Move==1;
                bool thrust=!c.Casting && c.Move==2;
                float sweep=reverse ? -sign:sign;
                float arc=thrust ? .26f:1;
                fireArc=facing*sweep*arc*Window(phase,0,.163f);
                Vector3 goal=TongMonView.GroundPoint(c.Casting?c.Goal:c.BasicTo)+Vector3.up*.68f;
                Vector3 towards=goal-grip;
                towards.z=0;
                float strike=Atan2(towards.y,towards.x)*Rad2Deg;
                float posture=c.Casting ? (turn-31)*.42f*facing : 0;
                float prep=strike+facing*(sweep*arc*83+posture);
                float finish=strike-facing*(sweep*arc*72-posture*.5f);
                float rest=guard+posture;
                if(c.SelfCast || (c.Casting && !c.Skill.IsWeapon))
                {
                    fireArc=0;
                    angle=rest-sign*facing*30*hit;
                }
                else
                {
                    if(phase<-.16f) angle=LerpAngle(rest,prep,SmoothStep(0,1,(phase+.36f)/.20f));
                    else if(phase<0) angle=LerpAngle(prep,strike,SmoothStep(0,1,(phase+.16f)/.16f));
                    else if(phase<.17f) angle=LerpAngle(strike,finish,SmoothStep(0,1,phase/.17f));
                    else angle=LerpAngle(finish,rest,SmoothStep(0,1,(phase-.17f)/.22f));
                }
            }
            else
            {
                // Both points clear the face even while the walk frames swap hands.
                angle=guard+2.1f*Sin(3*Time.time+sign);
            }
            var tip=Polar(angle)*length;
            var at=grip;
            at.z+=1.74f*Min(0,tip.y);
            Beam(props[index],at,Quaternion.Euler(0,0,angle-90),length,length,Color.white,1);
            Sparkles(index,at,tip);
            Beam(right?shine:flare,at+tip*.68f,Quaternion.identity,.68f,.68f,
                new Color(1,.22f,.024f),.25f+hit*.52f);
            if(c.Active)
            {
                var spark=edge[index];
                Beam(spark,at+tip*.91f,Quaternion.identity,.28f,.28f,new Color(1,.72f,.24f),hit*.96f);
                if(Abs(fireArc)>.02f)
                {
                    Vector3 a=at+tip*.90f;
                    for(int n=0;n<5;n++)
                    {
                        float f=(n+1)*.2f;
                        Vector3 b=at+Polar(angle+fireArc*f*49)*length*(.90f-.08f*f);
                        Vector3 segment=b-a;
                        Beam(edge[2+5*index+n],(a+b)*.5f,Quaternion.FromToRotation(Vector3.up,segment),
                            .19f-.15f*f,segment.magnitude*2.65f,new Color(1,.75f-.59f*f,.07f),(.9f-.62f*f)*Abs(fireArc));
                        a=b;
                    }
                }
            }
        }

        // Fade the actual path of the tip over the last 110 ms. This also follows
        // pose changes mid-combo and never draws a segment between different casts.
        private void Sweep(Vector3 wrist,Vector3 shaft,Color tint)
        {
            var c=state.Combat;
            if(trailCast!=c.CastSerial) {tipCount=0;trailCast=c.CastSerial;}
            Vector3 tip=wrist+shaft;
            tip.z+=1.74f*Min(0,shaft.y);
            Vector3 next=tip;
            for(int i=0;i<tipCount;i++)
            {
                int slot=tipCount-i-1;
                float age=c.Age-tipTimes[slot];
                if(age>.11f) break;
                float strength=1-age/.11f;
                Vector3 prior=tipHistory[slot];
                Vector3 delta=next-prior; delta.z=0;
                if(delta.sqrMagnitude>.0003f)
                    Beam(edge[i],(next+prior)*.5f,Quaternion.FromToRotation(Vector3.up,delta),
                         .07f+.14f*strength,delta.magnitude*2.45f,Color.Lerp(tint,Color.white,.39f),strength*.72f);
                next=prior;
            }
            if(tipCount==tipHistory.Length)
            {
                System.Array.Copy(tipHistory,1,tipHistory,0,--tipCount);
                System.Array.Copy(tipTimes,1,tipTimes,0,tipCount);
            }
            tipHistory[tipCount]=tip;
            tipTimes[tipCount++]=c.Age;
        }

        private void Hold(int index,Vector3 wrist,Vector3 shaft,Vector2 flex)
        {
            var prop=props[index];
            prop.sprite=weapon.Model;
            float scale=shaft.magnitude/(1-weapon.Palm/256f);
            float angle=Atan2(shaft.y,shaft.x)*Rad2Deg-90;
            wrist.z+=1.74f*Min(0,shaft.y);
            Beam(prop,wrist,Quaternion.Euler(0,0,angle),scale*weapon.WidthScale*flex.x,scale*flex.y,Color.white,1);
            Sparkles(index,wrist,shaft);
        }

        private void Sparkles(int hand,Vector3 palm,Vector3 blade)
        {
            if(!weapon.Ornament) return;
            for(int i=0;i<2;i++)
            {
                int slot=2*hand+i;
                var part=motes[slot];
                if(!part) part=motes[slot]=Light("Điểm sáng");
                part.sprite=weapon.Ornament;
                part.sortingOrder=10;
                var uv=weapon.Glimmer(Time.time+.33f*hand,i,out var tint,out float tilt);
                var p=palm+blade*uv.x+new Vector3(-blade.y,blade.x,0)*uv.y;
                float size=i==0?.063f:.045f;
                Beam(part,p,Quaternion.Euler(0,0,tilt),size,size,tint,tint.a);
            }
        }

        // Connect a real melee impact to its target with a brief tapered spark.
        // The held sprite stays at a constant size, including at maximum reach.
        private void DrawContact()
        {
            foreach(var target in state.Combat.Posts)
            {
                if(!target.Placed || target.Age>=.085f || target.Source!=null ||
                    target.Caption!=state.Combat.Form.Name(state.Combat.Move)) continue;
                int i=weapon.Form.Paired && state.Combat.Phase>.49f?1:0;
                var prop=props[i];
                if(!prop.enabled) continue;
                var tip=prop.transform.TransformPoint(0,prop.sprite.bounds.max.y,0);
                var goal=target.Ground+Vector3.up*.68f;
                goal.z=tip.z;
                var gap=goal-tip;
                if(gap.sqrMagnitude<.013f || gap.sqrMagnitude>4) continue;
                float f=target.Age/.085f;
                var cross=new Vector3(-gap.y,gap.x,0).normalized*(i==0?.085f:-.085f);
                var start=Vector3.Lerp(tip,goal,f);
                for(int j=1;j<=5;j++)
                {
                    float u=Lerp(f,1,j*.2f);
                    var end=tip+gap*u+cross*Sin(PI*u)*(1-f);
                    var color=Color.Lerp(weapon.Tint,Color.white,u*.73f);
                    color.a=.88f*(1-f);
                    Line(start,end,(.023f+.06f*u)*(1-f),color,8);
                    start=end;
                }
            }
        }

        private void Lash(Vector3 feet, Vector3 grip, Vector3 dir,float side,float phase,Color tint)
        {
            float power=Window(phase,.47f,.35f);
            float wind=Window(phase,.23f,.22f);
            var normal=new Vector3(-dir.y,dir.x,0).normalized*side;
            float sign=state.Combat.Move==1 && !state.Combat.Casting ? -1 : 1;
            var last=grip;
            var start=grip+dir*(.22f-.28f*wind)+normal*(.16f*(1-power)+.22f*wind);
            var ink=new Color32(51,22,55,255);
            Line(last,start,.091f,ink);
            Line(last,start,.049f,new Color32(252,186,88,255),10);
            last=start;
            var c=state.Combat;
            Vector3 end=c.Casting ? (c.SelfCast ? feet+dir*1.20f : TongMonView.GroundPoint(c.Goal))
                : (c.Active?TongMonView.GroundPoint(c.BasicTo):feet);
            end+=Vector3.up*.68f;
            for(int k=1;k<=26;k++)
            {
                float f=k/26f;
                float rope=.70f*Sin(f*PI*1.5f);
                float wave=Sin((f*(heldItem==17?1.52f:.86f)-phase*2.2f)*2*PI)*(.24f+.83f*wind)*f*sign;
                var slack=start+dir*(rope-.76f*wind*f)+normal*(wave-.63f*f+wind*.91f*f);
                var taut=Vector3.Lerp(start,end,f)+normal*(.13f*Sin(f*(heldItem==17?4:2)*PI)*sign);
                var p=Vector3.Lerp(slack,taut,power);
                p.z=grip.z+1.74f*Min(0,p.y-grip.y);
                float width=Lerp(.054f,.024f,f);
                Line(last,p,width+.028f,ink);
                Line(last,p,width,Color.Lerp(tint,Color.white,.3f+power*.5f),10);
                last=p;
            }
            Beam(glint,last,Quaternion.identity,.19f+.28f*power,.19f+.28f*power,tint,.9f);
        }

        private void Missile(int i,Vector3 hand,Vector3 dir,Color tint)
        {
            var c=state.Combat;
            float f=c.Casting ? InverseLerp(c.Release,c.Arrival,c.Age-i*c.PairGap) : c.Travel(i);
            if(f<=0){missileStart[i]=hand;return;}
            if(f>=1) return;
            var origin=missileStart[i];
            if(Vector2.Distance(hand,origin)>1.5f) origin=hand;
            var path=TongMonView.GroundPoint(c.Casting ? c.Goal : c.BasicTo)+Vector3.up*.68f-origin;
            path.z=0;
            var pos=origin+path*f;
            if(c.Form.Paired) pos.y+=(i==0?1:-1)*Min(.28f,path.magnitude*.12f)*Sin(PI*f);
            pos.z=hand.z+1.74f*Min(0,pos.y-hand.y);
            if (c.Form.Style != HandStyle.Scroll)
                arts.Light.Flight(pos, c.Casting ? c.Goal : c.BasicTo, f, tint, c.Casting);
            var tangent=path.normalized;
            var cross=new Vector3(-tangent.y,tangent.x,0);
            float angle=Atan2(dir.y,dir.x)*Rad2Deg;
            switch(c.Form.Style)
            {
                case HandStyle.Scroll:
                    if(!shots[i])
                    {
                        shots[i]=Light("Bút pháp");
                        shots[i].sharedMaterial=WeaponLook.PixelMaterial;
                        shots[i].sortingOrder=10;
                    }
                    int move=c.Casting ? 0 : c.Move;
                    shots[i].sprite=ScrollWeapon.Shot(move,f);
                    float span=ScrollWeapon.Stroke(move,f).width;
                    var flight=ScrollWeapon.Flight(move,f,origin,origin+path);
                    Vector3 tip=new Vector3(flight.point.x,flight.point.y,pos.z);
                    arts.Light.Flight(tip, c.Casting ? c.Goal : c.BasicTo, f, tint, c.Casting);
                    Beam(shots[i],tip,Quaternion.Euler(0,0,flight.angle),span,span,Color.white,1);
                    if(move==0) Line(tip,tip-tangent*Min(path.magnitude*f,.72f),.023f,tint);
                    break;
                case HandStyle.Shot:
                case HandStyle.Arrows:
                case HandStyle.Needle:
                    var flying=c.Form.Style==HandStyle.Shot ? WeaponLook.Get(37):weapon;
                    if(!flying.Flight) break;
                    if(!shots[i])
                    {
                        shots[i]=Light("Linh khí xuất thủ");
                        shots[i].sharedMaterial=WeaponLook.PixelMaterial;
                        shots[i].sortingOrder=10;
                    }
                    shots[i].sprite=flying.Flight;
                    float length=flying.Height;
                    float reach=length*(1-flying.Palm/256f);
                    Vector3 point=pos-tangent*(reach*f);
                    Beam(shots[i],point,Quaternion.Euler(0,0,Atan2(tangent.y,tangent.x)*Rad2Deg-90),
                        length,length,Color.white,1);
                    break;
                case HandStyle.Fan:
                    for(int j=-6;j<6;j++)
                    {
                        Vector3 Gust(float k) => pos+(cross*k-tangent*(k*k*.081f))*(.067f+.105f*f);
                        Line(Gust(j),Gust(j+1),.062f-Abs(j)*.008f,tint);
                    }
                    break;
                case HandStyle.Lyre:
                    for(int j=0;j<3;j++)
                    {
                        edge[j].sprite=AmbienceSprites.Ripple;
                        Beam(edge[j],pos-tangent*(.28f*j),Quaternion.Euler(0,0,angle),.24f,.76f+f-j*.19f,tint,1-j*.19f);
                    }
                    break;
                case HandStyle.Banner:
                    flare.sprite=AmbienceSprites.Ring;
                    Beam(flare,pos,Quaternion.Euler(0,0,360*f),1,1,tint,.93f);
                    break;
                case HandStyle.Censer:
                    Beam(shine,pos,Quaternion.identity,.64f,.64f,tint,.86f);
                    flare.sprite=AmbienceSprites.Ripple;
                    Beam(flare,pos,Quaternion.identity,.51f+f,.51f+f,Color.white,.93f);
                    break;
                case HandStyle.Chime:
                    flare.sprite=AmbienceSprites.Ripple;
                    Beam(flare,pos,Quaternion.Euler(0,0,angle),.38f,1+f,tint,.91f);
                    break;
            }
        }

    }
}
