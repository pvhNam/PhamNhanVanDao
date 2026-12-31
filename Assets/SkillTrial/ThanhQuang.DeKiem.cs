using UnityEngine;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.SkillTrial
{
    internal sealed partial class ThanhQuang
    {
        // One timeline in clip seconds. The breath and sword ring are choreography,
        // never extra skill requests, cooldowns or independently cast seals.
        internal const string EmperorId = EmperorDamage.Id;
        internal const float SealIgnition = 1.12f;
        // 60 poses per second at SkillTempo .8. The entry leads into one
        // full, 68-frame orbit. The jaw settles at pose 106 before ignition.
        private const float ColumnsStart=.82f, DragonRise=EmperorDamage.DragonRise;
        private const int DragonFrames=172, DragonCell=192, EntryCels=EmperorDamage.EntryCels;
        private const float DragonGrid=224, DragonRate=EmperorDamage.DragonRate;
        private const float DragonEnd=DragonRise+DragonFrames/DragonRate;
        private const float Exhale=EmperorDamage.Exhale, BreathContact=EmperorDamage.BreathContact;
        private const float BreathStop=EmperorDamage.BreathStop;
        private const float BladeRing=DragonEnd-.17f, VortexStart=DragonEnd+.10f;
        private const float RainStart=EmperorDamage.RainStart, BladeReveal=RainStart+.4f;
        // Start the cloud break earlier and spend the saved time on a slow descent.
        internal const float EmperorFall = EmperorDamage.Fall;
        private const float Descent=EmperorFall-BladeReveal;
        internal const float EmperorTail = 1.76f;
        internal static float RuneRecovery(string id) => id switch
        {
            EmperorId => EmperorTail, "CP43-2" => .84f, _ => 0
        };

        // Seal, lift, direct the breath, lift the storm, then press the sword down.
        internal static float EmperorFrame(float t)
        {
            if(t<ColumnsStart)return 4*Ramp(t/ColumnsStart);
            if(t<DragonRise)return 4+2*Ramp((t-ColumnsStart)/(DragonRise-ColumnsStart));
            if(t<Exhale)return 6-3*Ramp((t-DragonRise)/(Exhale-DragonRise));
            if(t<BreathContact)return 3+5*Ramp((t-Exhale)/(BreathContact-Exhale));
            if(t<BladeRing)return 8+3*Ramp((t-BreathContact)/(BladeRing-BreathContact));
            if(t<VortexStart+.38f)return 11-7*Ramp((t-BladeRing)/(VortexStart+.38f-BladeRing));
            if(t<RainStart)return 4+6*Ramp((t-VortexStart-.38f)/(RainStart-VortexStart-.38f));
            if(t<BladeReveal)return 10-7*Ramp((t-RainStart)/(BladeReveal-RainStart));
            if(t<EmperorFall)return 3+2*Ramp((t-BladeReveal)/1.03f)+3*Ramp((t-EmperorFall+.61f)/.59f);
            return 8+4*Ease((t-EmperorFall)/.23f)+3*Ramp((t-EmperorFall-.41f)/1.33f);
        }

        private static readonly Color Coal=Rgb(0x220d1a), Ember=Rgb(0xff3709),
                                      Cinder=Rgb(0xff8e21), Silk=Rgb(0xffedaa);

        // PixelDeKiem.mjs packs the glyphs, swords and 172 dragon cels into one sheet.

        private void Brand(int index,Vector2 p,Vector2 right,float width,float power,float height=1)
        {
            if(power*opacity<.01f || width<.01f)return;
            TileUV((index&15)*128,3584,128,p,right,width,width*height,Alpha(Color.white,power));
        }

        private void FlameSword(Vector2 tip,Vector2 along,float length,float power,float width=1,Color? tint=null)
        {
            if(length<.02f || power*opacity<.005f)return;
            var d=along.sqrMagnitude<.0001f ? -Up : along.normalized;
            float scale=length*1.094f;
            TileUV(3840,3584,256,tip-d*(scale*.461f),Normal(d),scale*width,scale,Alpha(tint??Color.white,power));
        }

        // Letter columns revolve as a broken cylinder. The back panels are behind
        // the actor, the nearer ones are in front and below the face.
        private void FireCourt(Vector2 p,float r,float turn,float rise,float power,int panels)
        {
            if(power<.01f)return;
            layer=back;
            Glow(p,r*1.43f,r*.74f,Alpha(Coal,.95f*power));
            Glow(p,r,.51f*r,Alpha(Ember,.66f*power));
            Arc(p,r,.46f,-turn,Tau,.025f,power);
            Arc(p,r*.72f,.46f,turn,Tau,.034f,power);
            for(int i=0;i<12;i++)
            {
                float a=Tau*i/12-turn*.42f;
                Vector2 basePt=p+Oval(a,r*.857f,.46f);
                Brand(i,basePt,new Vector2(-Sin(a),Cos(a)*.46f).normalized,r*.117f,power,.78f);
                if(i%2==0)Glint(p+Oval(a,r,.46f),power*.123f,Gold);
            }
            for(int i=0;i<panels;i++)
            {
                float a=turn+Tau*i/panels;
                Vector2 q=p+Oval(a,r*.666f,.46f);
                float f=power*(.64f+.34f*Sin(i*3.7f+6*age));
                layer=Sin(a)>.0f?back:front;
                float height=rise*(1-.23f*Max(0,-Sin(a)));
                float size=Min(r*.066f,height*.225f);
                // Foreshorten lettering towards the two nearly edge-on columns.
                float face=.28f+.72f*Abs(Sin(a));
                if(i%(panels/3)==0)continue;
                Glow(q+Up*height*.48f,size*1.42f,height*.81f,Alpha(Ember,f*.85f));
                for(int j=0;j<4;j++)
                    Brand(3*i+j,q+Up*(height*(.14f+j*.23f)),Right,size*face,power,1/face);
                float flicker=.18f+.125f*Sin(i*5.8f+age*17);
                Gem(q+Up*height,Up*(height*flicker),size*.37f,Alpha(Ember,0),Alpha(Cinder,f));
            }
            layer=front;
        }

        // All offsets are visual only. The feet, aim and area of effect keep
        // their game coordinates, even during the recoil.
        internal static float EmperorLift(float t)
        {
            float suspend=Ramp((t-3.05f)/1.03f)*(1-Ramp((t-EmperorFall+.26f)/.37f));
            return suspend*(.82f+.093f*Sin(5*t)+.33f*Ramp((t-4.4f)/1.18f));
        }

        internal static float EmperorClose(float t) =>
            Ramp((t-4.83f)/1.33f)*(1-Ramp((t-EmperorFall+.075f)/.26f));

        internal static float EmperorShock(float t) =>
            Ramp((t-EmperorFall)/.132f)*(1-Ramp((t-EmperorFall-.25f)/.83f));

        internal static Vector2 EmperorRecoil(float t)
        {
            float u=t-EmperorFall;
            if(u<0)
            {
                float exhale=t-BreathContact;
                float ripple=exhale>=0 ? .049f*Exp(-exhale*8):0;
                float rumble=.038f*EmperorClose(t)*(1-Ramp((u+.28f)/.12f));
                return new Vector2(Sin(68*t),Cos(53*t))*(rumble+ripple);
            }
            float hit=Exp(-u*6.8f);
            float echo=u<.29f?0:.109f*Exp(-8*(u-.29f));
            return new Vector2(.169f*Sin(74*u+.8f)*hit+echo*Sin(55*u),
                .341f*Cos(54*u)*hit+echo*Cos(44*u));
        }

        private void EmperorRite(float lead)
        {
            float t=lead*EmperorFall;
            if(t<DragonEnd)DragonCourt(t);
            if(t>=BladeRing)SwordCyclone(t);
            if(t>BladeReveal-.46f)StormClouds(RoomAbove(at),false);
            if(t>BladeReveal)
            {
                float call=Ramp((t-BladeReveal)/.31f);
                ImperialBlade(RoomAbove(at),call,1-Ramp((after-.55f)/.45f));
            }
            layer=front;
        }

        // Both renderers use the same repeating turbulence tile.
        // The UV offset advects flames along the mesh, independently of its shape.
        private void HeatVertex(Vector2 p,Color color,float u,float v,int column,int row,int stride)
        {
            var pen=layer.Pen;
            int k=pen.currentVertCount;
            layer.Vertex(p,Alpha(color,opacity),new Vector2((1540+248*u)/AtlasSize,1-(2052+248*v)/AtlasSize));
            if(column==0 || row==0)return;
            pen.AddTriangle(k-stride-1,k-1,k);
            pen.AddTriangle(k-stride-1,k,k-stride);
        }

        private void EmberPool(Vector2 p,float size,float strength,float spin)
        {
            if(strength<.01f)return;
            Glow(p,size*1.18f,size*.59f,Alpha(Ember,.91f*strength));
            // One polar UV period closes at the seam. The core turns faster.
            const int slices=48;
            for(int j=0;j<=12;j++)
            {
                float r=j/12f;
                float v=Repeat(age*.41f,1)+r;
                for(int k=0;k<=slices;k++)
                {
                    float u=k/(float)slices;
                    float angle=Tau*u+spin+3.74f*r+.23f*Sin(13*r-age*8);
                    float scallop=1+.035f*Sin(6*angle+age*3)*r;
                    var point=p+Oval(angle,size*r*scallop,.416f);
                    float alpha=strength*(1-Ramp((r-.61f)/.39f))*Ramp(r*8);
                    HeatVertex(point,Alpha(Color.white,alpha),u,v,k,j,slices+1);
                }
            }
        }

        private void HeatColumn(Vector2 bottom,float height,float lower,float upper,float bend,float force)
        {
            if(force<.006f)return;
            float yScroll=Repeat(age*.68f,1);
            float xScroll=Repeat(age*.73f,1);
            for(int j=0;j<=20;j++)
            {
                float f=j/20f;
                float wave=Sin(f*PI);
                float taper=f*(.37f+.63f*f);
                float width=Lerp(lower,upper,taper)*(1+wave*.081f*Sin(f*14-age*12));
                float phase=f*8-8*age;
                float x=bend*wave+.069f*wave*Sin(phase);
                float power=force*Ramp(f*8)*(1-Ramp((f-.83f)*5.89f));
                var centre=bottom+new Vector2(x,height*f);
                for(int i=0;i<=14;i++)
                {
                    float lateral=i/7f-1;
                    float u=.5f+lateral*.4f+.088f*Sin(phase);
                    float v=.5f-f*.44f+.046f*lateral*lateral+.027f*Sin(lateral*4+age*7);
                    var p=centre+new Vector2(lateral*width,height*(v-.5f+.44f*f)*wave);
                    float alpha=power*(1-Ramp(Abs(lateral)*1.08f));
                    HeatVertex(p,Alpha(Cinder,alpha),xScroll+u,yScroll+v,i,j,15);
                }
            }
        }

        // Draw each glyph in its original slot. Once inked the slots accelerate
        // together, without restarting the reveal when they pass the seam.
        private static float SealTurn(float t)
        {
            float dt=Max(0,t-.74f);
            const float windup=.48f;
            return Tau*.16f*(dt<windup ? dt*dt/(2*windup) : dt-windup*.5f);
        }
        private const float ScrollSpeed=.88f;

        // Two pen tips meet on the left. The inscription advances in screen
        // space, so its reading order is independent of the target's side.
        private const int SealLetters=48, InnerLetters=32;
        private void TraceSeal(float t,float radius,float power)
        {
            float pen=Ramp(t/.39f);
            float curtain=Ramp((t-ColumnsStart)/.31f);
            layer=back;
            if(pen>=1)
            {
                Arc(caster,radius,.416f,0,Tau,.041f,power);
                Arc(caster,radius*1.46f,.416f,0,Tau,.024f,power*(1-.85f*curtain));
                if(curtain>0)Arc(caster,radius*1.46f,.416f,PI-.69f,PI+1.38f,.024f,power*curtain);
            }
            else for(int s=-1;s<=1;s+=2)
            {
                float a=s*PI*pen;
                Arc(caster,radius,.416f,0,a,.047f,power);
                Arc(caster,radius*1.46f,.416f,0,a,.026f,power);
                var tip=caster+Oval(a,radius*1.46f,.416f);
                Glint(tip,.21f*(1-pen*pen)*power,Gold);
                Ray(tip,caster+Oval(a,radius,.416f),.035f,Gold,power);
            }
            float spin=SealTurn(t);
            for(int j=0;j<SealLetters;j++)
            {
                float a=Tau*j/SealLetters;
                float lit=Ramp((t-.39f-.33f*(1-Cos(a))*.5f)/.095f);
                if(lit<=0)continue;
                a-=spin;
                var p=caster+Oval(a,radius*1.217f,.416f);
                var tangent=new Vector2(-Sin(a),.416f*Cos(a)).normalized;
                bool accent=j%12==0;
                // The far part of the floor passes behind the upright script.
                // Narrow the letters on the sides along their projected tangent.
                float squash=.62f+.38f*Abs(Sin(a));
                float strength=power*lit*(1-.91f*curtain*Ramp((Sin(a)-.30f)/.34f));
                Brand(j,p,tangent,radius*(accent?.159f:.136f)*lit*squash,strength,.87f/squash);
                if(accent)
                {
                    // Four travelling index marks make the turn visible even
                    // when adjacent characters have similar silhouettes.
                    var rim=caster+Oval(a,radius*1.46f,.416f);
                    Gem(rim,tangent*.15f,.061f,Alpha(Ember,strength),Alpha(Silk,strength));
                    Arc(caster,radius*1.46f,.416f,a,.47f,.042f,strength);
                }
                Glint(p,.21f*Sin(PI*lit)*power,Gold);
            }
            // The inner inscription counter-rotates inside the outer register.
            // It stays on the floor, below the upright script and the actors.
            if(t<=.4f)return;
            float ring=Ramp((t-.4f)/.37f);
            Arc(caster,radius*.692f,.416f,0,Tau*ring,.024f,power*.83f);
            for(int j=0;j<InnerLetters;j++)
            {
                float a=Tau*j/InnerLetters;
                float lit=Ramp((t-.43f-.29f*(1-Cos(a))*.5f)/.107f);
                if(lit<=0)continue;
                a+=spin*.74f;
                var p=caster+Oval(a,radius*.837f,.416f);
                var tangent=new Vector2(-Sin(a),.416f*Cos(a)).normalized;
                float squash=.59f+.41f*Abs(Sin(a));
                // The front scrolls cross the near half of the inner ring.
                // Dim only the covered letters so the two rows never compete.
                float clear=1-curtain*(.91f-.67f*Ramp((Sin(a)-.08f)/.44f));
                Brand(15-j,p,tangent,radius*.133f*squash,power*lit*clear,.95f/squash);
                if(j%4==0)Gem(caster+Oval(a,radius*.692f,.416f),tangent*.10f,.056f,
                    Alpha(Silk,lit*power),Alpha(Cinder,lit*power));
            }
        }

        private void EmperorScript(float t,float power,float radius,float height)
        {
            const int panels=8, columns=5;
            float turn=SealTurn(t)*ScrollSpeed;
            for(int j=0;j<panels*columns;j++)
            {
                int col=j%columns;
                float slot=Tau/panels*(j/columns+col*.184f);
                float start=ColumnsStart+.11f*(1-Cos(slot));
                float drawn=Ramp((t-start)/.26f);
                if(drawn<.006f)continue;
                float a=slot-turn;
                float depth=Sin(a);
                var q=caster+Oval(a,radius,.416f);
                float face=Abs(depth);
                float width=Min(radius*.132f,.51f)*(.19f+.81f*face);
                float h=height*(1-.34f*Max(0,-depth))*(1+.045f*Cos(2*a+t*4));
                float visibility=power*(.20f+.8f*Ramp(face/.46f));
                // Leave a darker field behind the moving gold silhouette.
                if(depth>0)visibility*=1-.43f*Ramp((t-DragonRise)/.32f)*Ramp((face-.42f)/.46f);
                float light=drawn*visibility;
                layer=depth>0 || (q-at).sqrMagnitude<.64f?back:front;
                Glow(q+Up*(h*drawn*.42f),width*.82f,h*drawn*.86f,Alpha(Ember,.55f*light));
                // Ink wash under the text with a fine rule at each edge of a scroll.
                var side=Right*(width*.55f);
                var top=q+Up*(h*drawn);
                var wash=Alpha(Coal,.51f*light);
                var faded=Alpha(Coal,0);
                var low=q+Up*(.13f*h*drawn);
                var high=top-Up*(.135f*h*drawn);
                Quad(q-side,low-side,low+side,q+side,faded,wash,wash,faded);
                Quad(low-side,high-side,high+side,low+side,wash,wash,wash,wash);
                Quad(high-side,top-side,top+side,high+side,wash,faded,faded,wash);
                if(col==0||col==columns-1)
                {
                    var edge=col==0?side:-side;
                    if(depth<0)edge=-edge;
                    Ray(q+edge,top+edge,.017f,Gold,.85f*light);
                    Gem(top+edge,Up*.07f,.038f,Alpha(Silk,light),Alpha(Cinder,light));
                }
                if(col==0)
                {
                    Gem(q,Up*(.12f*drawn),.07f,Alpha(Ember,light),Alpha(Silk,light));
                    Arc(caster,radius,.416f,a,.71f,.039f,light);
                    Glint(q+Up*h*drawn,.13f*light,Gold);
                }
                for(int k=0;k<5;k++)
                {
                    float ink=Ramp((t-start-.042f*k)/.094f);
                    if(ink<=0)continue;
                    float strength=ink*visibility*(.91f+.09f*Sin(t*8+j*3-k));
                    Brand(j*5+4-k,q+Up*(h*(.11f+.196f*k)*(.62f+.38f*ink)),Right,width,strength,h*.192f/width);
                }
                float fire=Min(h*.43f,.4f+.24f*Sin(t*13+j*2.14f)+.12f*Sin(t*7-j));
                // Shorten the flames only where they would cross the caster's face.
                if(depth<0)fire*=.18f+.82f*Ramp((Abs(q.x-caster.x)-.32f)/.77f);
                for(int k=0;k<=6;k++)
                {
                    float u=k/6f;
                    var trailing=Oval(a+.08f*u*u,radius,.416f);
                    path[k]=caster+trailing+new Vector2(.055f*u*Sin(t*13+j-4*u),(h*.95f+fire*u)*drawn);
                }
                Stroke(7,width*.22f,Alpha(Ember,.77f*light),Alpha(Cinder,light),1);
            }
        }

        // PixelKimLong.mjs stores the two banks at different pixel densities.
        // Both use the same 240-unit window in front of the camera.
        private static int DragonSize(int frame)=>frame<EntryCels?160:DragonCell;
        private static void DragonTile(int frame,out int x,out int y)
        {
            if(frame<EntryCels)
            {
                int cell=384+frame;
                x=cell%50*160; y=4096+cell/50*160;
                return;
            }
            frame-=EntryCels;
            int pair=frame/5, sub=frame%5;
            if(sub is 1 or 4)
            {
                int key=2*pair+(sub==4?1:0);
                x=key%8*DragonCell; y=2048+key/8*DragonCell;
                return;
            }
            int extra=3*pair+Max(0,sub-1);
            if(extra<10){x=1536+extra%2*DragonCell; y=2560+extra/2*DragonCell;}
            else if(extra<30){x=(extra-10)%10*DragonCell; y=3712+(extra-10)/10*DragonCell;}
            else if(extra<50){x=8000; y=4096+(extra-30)*DragonCell;}
            else if(extra<64){x=5120+(extra-50)*DragonCell; y=7936;}
            else
            {
                int slot=(extra<80?160:224)+extra%16;
                x=4096+slot%18*224; y=slot/18*224;
            }
        }

        // Each cel is a moving 240-unit crop of the same flight. Restore the
        // origin from windowAt() in PixelKimLong.mjs once, on the cel's tick.
        private static Vector2 DragonWindow(float f)
        {
            f-=EntryCels;
            float sweep=Ramp((f-55)/23);
            float x=-4-22*sweep-12*Cos(Tau*(f+2)/68)*(1-sweep)
                    +5*Ramp((f-51)/10)*(1-Ramp((f-64)/10));
            float y=106-19*sweep+6*Ramp((f-87)/7);
            return new Vector2(x,y);
        }

        private Vector2 DragonPoint(Vector2 point,float f,float unit)
        {
            f-=EntryCels;
            // The open jaw is 39 units forward. Pull back for close targets.
            float reach=Min(Abs(at.x-caster.x)*.35f,39*unit);
            float age=Max(0,f-94);
            float kick=3.8f*Sin(age*.21f)*(1-Ramp(age/24));
            float x=unit*(point.x-kick)+Ramp((f-70)/24)*(reach-39*unit);
            return caster+new Vector2(Side*x,(192-point.y+kick*.5f)*unit);
        }

        // Neck joint 5 every six cels in the uncut flight, plus the last cel.
        private static readonly Vector2[] DragonNeck={
            new(-27.4f,179.1f),new(-61.8f,138.3f),new(-72.3f,104.6f),new(-60.4f,78.1f),
            new(-31.9f,59.2f),new(3.6f,52.3f),new(41.0f,60.8f),new(64.7f,86.4f),
            new(64.8f,117.2f),new(45.1f,141.3f),new(14.0f,152.6f),new(-25.5f,150.2f),
            new(-59.5f,132.8f),new(-75.5f,108.4f),new(-65.7f,73.8f),new(-51.6f,46.0f),
            new(-30.6f,30.7f),new(-3.6f,45.3f),new(1.8f,50.2f),new(1.8f,50.1f),
            new(1.8f,50.1f),new(1.9f,50.1f),new(1.9f,50.0f),new(1.9f,50.1f),
            new(1.9f,50.1f),new(1.9f,50.2f),new(1.3f,49.3f),new(-0.9f,42.8f),
            new(-3.4f,34.2f),new(-4.2f,30.6f)
        };

        private Vector2 DragonCrest(float f,float unit)
        {
            int k=Clamp(FloorToInt(f/6),0,DragonNeck.Length-2);
            float u=(f-6*k)/Min(6,DragonFrames-1-6*k);
            return DragonPoint(Vector2.Lerp(DragonNeck[k],DragonNeck[k+1],u),f,unit);
        }

        private void DragonCourt(float t)
        {
            float room=RoomAbove(caster);
            float lift=Ramp((t-DragonRise)/.8f);
            float clear=1-Ramp((t-Exhale)/(DragonEnd-Exhale));
            float radius=Min(3.83f,room*.9f);
            layer=back;
            Glow(caster+Up,15,10,Alpha(Coal,.93f*Ramp(t/.43f)*clear));
            EmberPool(caster,radius*1.43f,Ramp((t-.61f)/.82f)*clear*(.76f-.37f*lift),t*2.7f);
            if(clear>.005f)
            {
                TraceSeal(t,radius,clear);
                if(t>ColumnsStart)EmperorScript(t,clear,radius,Min(room*.46f,2.74f));
            }
            if(t<DragonRise)return;

            float tick=(t-DragonRise)*DragonRate;
            int frame=Clamp(FloorToInt(tick+.0001f),0,DragonFrames-1);
            float dissolve=Ramp((t-BreathStop)/(DragonEnd-BreathStop));
            float power=Ramp((t-DragonRise+.034f)/.2f)*(1-.98f*dissolve);
            // Snap the half extent and centre together. Rounding opposite
            // corners independently makes the sprite breathe by one grid step.
            float half=Round(Min(5.68f,room*.85f)*(120*DragonGrid/192))/DragonGrid;
            float size=2*half,unit=half/120;
            Vector2 centre=DragonPoint(DragonWindow(frame),frame,unit);
            centre.x=Round(centre.x*DragonGrid)/DragonGrid;
            centre.y=Round(centre.y*DragonGrid)/DragonGrid;
            var crest=DragonCrest(frame,unit);
            var mouth=centre+new Vector2(Side*52,9)*(size/DragonCell);
            layer=back;
            Glow(Vector2.Lerp(crest,centre,.31f),size*.54f,size*.49f,Alpha(Ember,.73f*power));
            // Reconstruct the neck at emission time. The sparks stay in the
            // wake through the bank and float upward while the head moves on.
            for(int i=0;i<43;i++)
            {
                float life=21+17*Hash(i);
                float u=Repeat(tick/life+i*.618f,1);
                float born=tick-life*u;
                if(born<0)continue;
                var wake=DragonCrest(born,unit);
                var p=wake+Oval(i*2.4f+.52f*u,unit*(10+24*Hash(i+44)+16*u),.86f);
                var v=Vector2.ClampMagnitude(wake-crest,2)*.045f+Up*(.12f*u);
                Gem(p+Up*(u*u*unit*23),v,.029f,Alpha(Ember,0),Alpha(Silk,power*Sin(u*PI)));
            }
            DragonTile(frame,out int x,out int y);
            TileUV(x,y,DragonSize(frame),centre,Right,
                Side*size,size,Alpha(Color.white,power));
            if(t>=Exhale)DragonBreath(t,mouth);
        }

        // A broad jet with a luminous turbulent core. Form it along the line
        // between the muzzle and the chosen opponent, including diagonal shots.
        private void DragonBreath(float t,Vector2 mouth)
        {
            float reach=Clamp01((t-Exhale)/(BreathContact-Exhale));
            float power=Ramp((t-Exhale)/.105f)*(1-Ramp((t-BreathStop+.125f)/.125f));
            float hit=Ramp((t-BreathContact+.022f)/.11f)*(1-Ramp((t-BreathStop)/(DragonEnd-BreathStop)));
            var aim=at+Up*.42f;
            if(power>.003f)
            {
                var dir=(aim-mouth).normalized;
                var cross=Normal(dir);
                float scroll=Repeat(t*2.92f,1);
                layer=back;
                Glow(mouth,.63f,.56f,Alpha(Gold,power));
                for(int j=0;j<=28;j++)
                {
                    float u=reach*j/28;
                    float width=.086f+(.24f*u+.85f*u*u)*(1+.11f*Sin(t*31-u*19));
                    var p=Vector2.Lerp(mouth,aim,u)+cross*(Sin(u*PI)*(.08f*Sin(u*14-t*16)+.088f));
                    path[j]=p;
                    for(int k=0;k<=16;k++)
                    {
                        float v=k/8f-1;
                        float noise=.053f*Sin(u*9.4f+v*3-t*12);
                        float alpha=power*(1-Ramp(Abs(v)*1.12f))*(1-Ramp((j-24)/4f));
                        HeatVertex(p+cross*(v*width),Alpha(Color.white,alpha),
                            .5f+v*.399f+noise,scroll+.94f-.86f*u+noise,k,j,17);
                    }
                }
                Stroke(29,.18f,Alpha(Ember,power),Alpha(Gold,power),.46f);
                Stroke(29,.071f,Alpha(Cinder,power),Alpha(Pearl,power),.53f);
                // Detached tongues roll out of the core as it reaches the ground.
                for(int j=0;j<22;j++)
                {
                    float v=Repeat(t*(1.43f+.54f*Hash(j))+j*.618f,1);
                    float u=reach*(.14f+.86f*v);
                    float bank=(j%2==0?1:-1)*(.16f+.76f*Hash(j+28));
                    var p=Vector2.Lerp(mouth,aim,u)+cross*(u*bank*(.65f+.39f*v));
                    float burn=power*Sin(PI*v);
                    var tail=-dir+cross*(bank*.53f);
                    Gem(p,tail*(.33f*burn),.096f*burn,Alpha(Ember,0),Alpha(Gold,burn));
                    Glow(p,.21f,.19f,Alpha(Cinder,.79f*burn));
                }
                for(int j=0;j<8;j++)
                {
                    float s=j%2==0?1:-1;
                    for(int k=0;k<=14;k++)
                    {
                        float u=reach*k/14;
                        float v=u*(.12f*Sin(t*18+j-11*u)+s*(.15f+u*(j+1)*.082f));
                        path[k]=Vector2.Lerp(mouth,aim,u)+cross*v;
                    }
                    Stroke(15,.039f,Alpha(Ember,power),Alpha(j%3==0?Silk:Cinder,power),1);
                }
            }
            if(hit<=.001f)return;
            layer=back;
            EmberPool(at,1.89f*Ease(hit),hit,-age*4);
            Glow(aim,1.88f,1.6f,Alpha(Ember,.86f*hit));
            for(int j=0;j<22;j++)
            {
                float f=Repeat(t*(1.59f+.55f*Hash(123+j))+j*.618f,1);
                var shift=Oval(j*2.4f,.38f+1.21f*Ease(f),.29f);
                var p=at+shift+Up*((.69f+Hash(j))*Sin(f*PI));
                float flare=hit*Sin(PI*f);
                layer=shift.y>0 || Abs(shift.x)<.35f ? back : front;
                Gem(p,(Up+.55f*shift)*(.33f*flare),.064f,Alpha(Ember,0),Alpha(Silk,flare));
            }
            layer=front;
            Glint(aim,.47f*hit*(.75f+.25f*Sin(age*43)),Gold);
        }

        // The vortex is always over the caster. Its rim expands continuously
        // as the blades rise. A released blade samples the rim at launch time.
        private readonly struct Funnel
        {
            internal readonly Vector2 root;
            internal readonly float t,wide,high,rise,lift;
            internal Funnel(Vector2 hero,float room,float clock)
            {
                t=clock;
                lift=EmperorLift(clock);
                rise=Ramp((clock-VortexStart+.06f)/.67f);
                float opening=Ramp((clock-VortexStart+.02f)/1.19f);
                float bottom=Min(room*.41f,lift+1.11f+.29f*rise);
                root=hero+Up*bottom;
                high=Min(4.28f,room-bottom-.11f);
                wide=Min(5.71f,high*1.85f)*(.24f+.76f*opening);
            }
        }

        private Funnel FunnelAt(float t) => new(caster,RoomAbove(caster),t);
        private const int StormBlades=EmperorDamage.Blades;
        private const float RainEnd=RainStart+.71f+.36f;

        // The gold blades rip through the centre of the target. The faster
        // red blades fan out around the feet. Keep a deterministic arrival
        // schedule even when a frame skips the entire impact spark.
        private static float LaunchAt(int i) => EmperorDamage.LaunchAt(i);
        private static float DiveTime(int i) => EmperorDamage.DiveTime(i);
        // Only the centre blades add large recoil. Every blade has its own damage contact.
        internal static float EmperorPressure(float t)
        {
            if(t<BreathContact || t>=EmperorFall)return 0;
            if(t<DragonEnd)
            {
                float e=t-BreathContact;
                return Ramp(e/.068f)*(1-Ramp((t-BreathStop+.06f)/.23f))*(.74f+.19f*Cos(27*e));
            }
            if(t<RainStart)return 0;
            float pulse=0;
            for(int i=0;i<StormBlades;i+=7)
            {
                float u=(t-EmperorDamage.Sword(i).At)/.119f;
                if(u>=0&&u<1)pulse=Max(pulse,Sin(PI*Sqrt(u)));
            }
            return pulse;
        }

        private Vector2 RainPoint(int i)
        {
            var impact=EmperorDamage.Sword(i);
            return at+new Vector2(impact.X,impact.Y)+Up*(i%7==0?.42f:.06f+.26f*Hash(76+i));
        }

        private Vector2 StormPoint(in Funnel now,int i,out float depth,out float climb,out float dive)
        {
            float start=LaunchAt(i);
            float travel=(now.t-start)/DiveTime(i);
            dive=Clamp01(travel);
            var f=travel<=0?now:FunnelAt(start);
            float seed=Hash(421+i),drift=Hash(15*i+2);
            float elapsed=f.t-VortexStart;
            float h=Sqrt((i*73%StormBlades+.5f)/StormBlades);
            float a=i*(Tau/StormBlades)+elapsed*2.71f;
            float lane=(i%5)/4f;
            climb=Ramp((elapsed+.079f-.188f*seed-.079f*lane)/(.413f+.155f*drift));
            float theta=i*2.399963f+elapsed*(4.36f+1.95f*(1-h)+.92f*drift);
            float z=Sin(theta);
            depth=Lerp(Sin(a),z,climb);
            float wave=Sin(2*theta+f.t*3.7f);
            float band=.10f+.66f*h+.032f*wave;
            float radius=f.wide*(.103f+.875f*h)*(.80f+.26f*seed+.038f*wave);
            var tip=f.root+Up*(f.high*band)+Oval(theta,radius,.114f);
            if(climb<1)
            {
                float r=1.66f+.39f*drift;
                var guard=caster+Oval(a,r,.38f)+Up*(1.21f+f.lift*.67f+.26f*seed);
                float current=(lane-.5f)*2.9f+.19f*Sin(elapsed*13+lane*7);
                Vector2 knot=f.root+new Vector2(current,f.high*.42f);
                return Curve(guard,guard+Up*1.08f,knot,tip,climb);
            }
            if(travel<=0)return tip;
            var end=RainPoint(i);
            var turn=new Vector2(-z*.67f,.06f*Cos(theta));
            float bend=Max(.32f,end.y-tip.y+.52f);
            var exit=tip+turn+Up*(bend*.62f);
            var entry=Vector2.Lerp(tip,end,.72f)+Up*bend;
            return Curve(tip,exit,entry,end,dive);
        }

        private void RainStrike(int i,float since)
        {
            if(since>.157f)return;
            float u=Clamp01(since/.157f);
            var p=RainPoint(i);
            float fade=1-u;
            layer=front;
            if(i%7==0)
            {
                Glint(p,.34f*fade,Gold);
                layer=back;
                Arc(at,.17f+Ease(u)*1.26f,.38f,0,Tau,.034f,.77f*fade);
            }
            for(int k=0;k<3;k++)
            {
                var d=Dir(.29f+Hash(214*i+31*k)*2.56f);
                float reach=Ease(u)*(.24f+.46f*Hash(74*i+k));
                Gem(p+d*reach,d*(.17f*fade),.026f,Alpha(Ember,0),Alpha(Silk,fade));
            }
        }

        private void SwordCyclone(float t)
        {
            if(t>RainEnd+.157f)return;
            var now=FunnelAt(t);
            var prev=FunnelAt(t-.012f);
            var wake=FunnelAt(t-.064f);
            float wind=now.rise*(1-Ramp((t-BladeReveal+.07f)/.55f));
            Vector2 chest=caster+Up*(now.lift+.54f);
            layer=back;
            float ember=Ramp((t-BladeRing)/.22f)*(1-Ramp((t-VortexStart-.26f)/.48f));
            Glow(caster+Up,14,9,Alpha(Coal,.82f*ember));
            Glow(chest,3.42f,1.51f,Alpha(Ember,.57f*ember));
            Arc(caster,2.09f,.38f,0,Tau,.044f,.75f*ember);
            if(wind>.001f)
            {
                float r=now.wide;
                float h=now.high;
                var root=now.root;
                Glow(root+Up*(h*.48f),13,9,Alpha(Coal,.92f*wind));
                Glow(root+Up*(h*.41f),r*.84f,h*.71f,Alpha(Ember,.71f*wind));
                HeatColumn(root,h,.19f,1.46f*r,.17f*Sin(t*6),wind*.78f);
                HeatColumn(root,h*.94f,.11f,.85f*r,-.09f,wind*.62f);
                for(int j=0;j<21;j++)
                {
                    float u=Hash(18+j);
                    float ring=Repeat(t*(.41f+.14f*u)+j*.618f,1);
                    float a=Tau*u+t*(5.4f+1.9f*u);
                    float power=wind*Sin(PI*ring);
                    for(int k=0;k<=16;k++)
                    {
                        float s=k/16f;
                        float v=.06f+.73f*ring+.085f*s;
                        path[k]=root+Up*(v*h)+Oval(a+s*(1.51f+u*1.24f),r*(.08f+v)*(.76f+.34f*u),.137f);
                    }
                    Stroke(17,.019f+.026f*u,Alpha(Ember,.8f*power),Alpha(Cinder,.78f*power),1);
                }
            }
            float locked=Ramp((t-RainStart+.16f)/.32f);
            if(locked>.001f)
            {
                float hit=Ramp((t-RainStart-.22f)/.17f)*(1-Ramp((t-RainEnd+.22f)/.34f));
                Glow(at+Up*.39f,1.39f,1.26f,Alpha(Ember,.73f*hit));
                Arc(at,1.46f+.18f*locked,.38f,0,Tau,.032f,locked*.71f*(1-Ramp((t-BladeReveal)/.4f)));
            }
            for(int i=0;i<StormBlades;i++)
            {
                float seed=Hash(i+76);
                float born=Ramp((t-BladeRing-seed*.19f)/.148f);
                if(born<.005f)continue;
                float since=t-EmperorDamage.Sword(i).At;
                if(since>=0){ RainStrike(i,since);continue; }
                Vector2 tip=StormPoint(now,i,out float depth,out float climb,out float dive);
                var prevTip=StormPoint(prev,i,out _,out _,out _);
                float near=(1-depth)*.5f;
                float aim=Ramp(dive*4);
                float angle=((seed-.5f)*.47f+.044f*Sin(13*t+i))*(1-aim);
                var delta=tip-prevTip;
                var velocity=delta.normalized;
                var forward=velocity*Cos(angle)+Normal(velocity)*Sin(angle);
                var heading=Vector2.Lerp(Up,forward,Ramp(climb*1.27f));
                bool signature=i%7==0;
                float length=Lerp(.82f,.45f+.29f*seed+.29f*near,climb);
                float edge=Ramp(delta.magnitude/.12f);
                length*=1-.28f*climb*(1-edge);
                length=Lerp(length,signature?1.53f:.71f+.23f*seed,aim);
                float alpha=born*Lerp(.75f,.34f+.65f*near,climb);
                if(i%3!=0)alpha*=Lerp(.042f,1,Ramp((climb-.39f)*1.72f));
                alpha=Lerp(alpha,signature?1:.70f,aim);
                bool nearActor=(tip-chest).sqrMagnitude<1.25f;
                layer=nearActor || (depth>0 && dive<.28f) || (dive>.8f&&!signature) ? back:front;
                if((i%3==0 || signature) && climb>.01f && alpha>.05f)
                {
                    var from=StormPoint(wake,i,out _,out _,out _);
                    var tangent=Vector2.ClampMagnitude(delta*2.8f,.96f);
                    var start=tip+Vector2.ClampMagnitude(from-tip,1.83f);
                    for(int k=0;k<=6;k++)
                    {
                        float f=k/6f;
                        path[k]=Vector2.Lerp(Vector2.Lerp(start,tip-tangent,f),Vector2.Lerp(tip-tangent,tip,f),f);
                    }
                    float glow=alpha*climb*(.48f+.26f*aim);
                    Stroke(7,.024f,Alpha(Ember,.92f*glow),Alpha(Cinder,glow),1,true);
                }
                Color tint=Color.Lerp(Ember,Silk,.24f+.62f*near*near+.53f*aim);
                FlameSword(tip,heading,length*born,alpha,.63f+.16f*near+.16f*aim,tint);
            }
        }

        // The last orbit of the storm contracts into the ruby. The engraved
        // circle revolves behind the guard and breaks before the blade lands.
        private void ImperialSeal(Vector2 ruby,float length,float strength)
        {
            if(strength<.006f)return;
            float open=Ramp((dt+1.06f)/.39f);
            float close=Ramp((dt+.29f)/.21f);
            float radius=length*(.18f+.167f*open)*(1-.73f*close);
            float ring=strength*open;
            float turn=1.71f*open+.66f*dt+close*1.4f;
            if(ring>.005f)
            {
                Glow(ruby,radius*1.8f,radius*1.8f,Alpha(Ember,.87f*ring));
                Glow(ruby,radius*1.11f,radius*1.11f,Alpha(Coal,.95f*ring));
                Arc(ruby,radius*.71f,1,0,Tau,.025f,ring);
                Arc(ruby,radius,1,0,Tau,.016f,ring);
                for(int j=0;j<24;j++)
                {
                    float a=j*Tau/24+turn;
                    var d=Dir(a);
                    float shine=ring*(.71f+.29f*Cos(3*a+age*7));
                    Brand(j,ruby+d*(radius*.852f),-Normal(d),radius*.18f,shine,1.09f);
                    Gem(ruby+d*(radius*1.06f),d*(radius*(j%4==0?.135f:.055f)),.024f,
                        Alpha(Ember,0),Alpha(Silk,shine));
                    if(j%4==0)
                    {
                        Arc(ruby,radius*1.046f,1,a+.09f,1.39f,.026f,.9f*ring);
                        Glint(ruby+d*radius,.112f*shine,Gold);
                    }
                }
            }
            for(int j=0;j<8;j++)
            {
                float u=Clamp01((dt+1.01f-j*.031f)/.49f);
                if(u<=0 || u>=1)continue;
                for(int k=0;k<=14;k++)
                {
                    float v=Clamp01(u*1.58f+.56f*(k/14f-1));
                    float a=j*Tau/8+3.64f*v+age;
                    path[k]=ruby+Oval(a,(1-v)*(2.41f+.96f*Hash(j)),.56f);
                }
                float pull=Sin(PI*u)*strength;
                Stroke(15,.049f,Alpha(Ember,pull),Alpha(Gold,pull),1,true);
                Glint(path[14],.155f*pull,Silk);
            }
        }

        // Keep the occluding cloud and the first visible row of the blade together.
        private float CloudLine(float available)
        {
            float portion=Clamp01(1+dt/Descent);
            return available*Lerp(.785f,1,Ramp((portion-.18f)/.47f));
        }

        // Two banks close above the marked opponent. The near wisps travel
        // across the emerging blade while the far bank catches the backlight.
        private void StormClouds(float room,bool near)
        {
            float entry=Ramp((dt+Descent+.46f)/.45f);
            float split=Ramp((dt+Descent)/(Descent*.72f));
            float clear=Ramp((dt+.64f)/.42f);
            float force=entry*(near?1-clear:1-Ramp((dt+.32f)/.56f));
            if(force<.004f)return;
            layer=near?front:back;
            float available=Min(7.5f,room-.29f);
            float span=Min(1,available/5.8f);
            var seam=at+Up*(available*.77f);
            float flash=Exp(-Abs(dt+Descent-.21f)*9)*force;
            if(!near)
            {
                Glow(seam,9*span,4*span,Alpha(Coal,.97f*force));
                Glow(seam,4.55f*span,2.2f*span,Alpha(Ember,.96f*force));
                Glow(seam,1.4f*span,4*span,Alpha(Silk,flash));
                for(int i=-3;i<=3;i++)
                {
                    var start=seam+new Vector2(.23f*i,1.18f)*span;
                    var end=seam+new Vector2(.42f*i,-1.4f-.38f*Cos(age*10+i))*span;
                    Ray(start,end,.058f*span,Gold,(.58f+.35f*Cos(13*age+i))*force*(1-split));
                }
            }
            for(int sign=-1;sign<=1;sign+=2)
            {
                int count=near?2:4;
                for(int j=count-1;j>=0;j--)
                {
                    int kind=(j+(sign<0?2:0)+(near?1:0))%3;
                    float drift=Sin(2.85f*age+j*2.36f+sign);
                    float apart=split*(near?1.68f:.93f)+.67f*(1-entry);
                    float x=near?.62f+1.55f*j:1.25f+1.38f*j;
                    float y=near?-.22f-.14f*j:.28f+.31f*Sin(j*1.48f+.46f*sign);
                    float w=near?2.1f+.57f*j:3.88f-.19f*j;
                    var point=seam+new Vector2(sign*(x+apart+.13f*drift),y+.088f*drift+split*.32f)*span;
                    if(near && j==0)
                    {
                        // The inner clouds roll up along the blade. They separate
                        // only once even the pommel has emerged from the cut.
                        w=2.61f+.14f*drift;
                        float lift=CloudLine(available);
                        float roll=.48f+.11f*drift+.067f*sign+2.19f*clear;
                        point=at+Up*lift+new Vector2(sign*roll,.067f*drift+.032f*sign)*span;
                        float shine=Sin(PI*split)*(1-clear);
                        var spark=at+Up*lift+new Vector2(.16f*sign,-.31f)*span;
                        Glow(spark,.86f*span,1.11f*span,Alpha(Cinder,.72f*shine));
                        Glint(spark,.16f*shine*span,Gold);
                    }
                    TileUV(2560+kind*256,3840,256,point,Right,sign*w*span,w*(near?.64f:.73f)*span,
                        Alpha(Color.white,force*(1-j*.103f)));
                }
                if(near || dt>-.32f)continue;
                var edge=seam+new Vector2(sign*(.26f+split*1.26f),.08f)*span;
                var fork=edge+new Vector2(sign*(1.63f+.54f*Sin(11*age+sign)),-.71f)*span;
                Bolt(edge,fork,.047f*span,force*(.4f+.56f*flash),sign*31+FloorToInt(13*age),false);
                Glint(edge,(.13f+.32f*flash)*force*span,Silk);
                for(int j=0;j<10;j++)
                {
                    float u=Repeat(age*1.47f+j*.618f,1);
                    var p=edge+new Vector2(sign*(j*.22f+u*u*.57f),-.31f-u*u*1.56f)*span;
                    Gem(p,Up*(.08f*span),.021f*span,Alpha(Cinder,0),Alpha(Silk,force*Sin(PI*u)));
                }
            }
        }

        // Uncover the sword from the point up at a constant scale. The top of
        // the visible texture stays inside the cloud while the hilt is hidden.
        private void BladeSlice(Vector2 point,float texel,int rows,Color tint)
        {
            const float slim=.254f;
            const float l=3328/AtlasSize,r=(3328+443)/AtlasSize,bottom=1-(3584+443)/AtlasSize;
            float top=bottom+rows/AtlasSize;
            var left=point+new Vector2(-222*slim,-7)*texel;
            var right=left+Right*(443*slim*texel);
            var up=Up*(rows*texel);
            var pen=layer.Pen;
            int k=pen.currentVertCount;
            tint.a*=opacity;
            layer.Vertex(left,tint,new Vector2(l,bottom));
            layer.Vertex(left+up,tint,new Vector2(l,top));
            layer.Vertex(right+up,tint,new Vector2(r,top));
            layer.Vertex(right,tint,new Vector2(r,bottom));
            pen.AddTriangle(k,k+1,k+2);pen.AddTriangle(k,k+2,k+3);
        }

        private void ImperialBlade(float room,float call,float show)
        {
            float loadUp=Ramp((dt+Descent-.27f)/1.13f);
            float portion=Clamp01(1+dt/Descent);
            // A slow arrival gives the silhouette a beat to read. The last
            // hand stroke drives the fall to exactly the same contact tick.
            float fall=Clamp01(1+dt/.68f);
            float plunge=fall*fall*(.78f+.22f*fall);
            float available=Min(7.5f,room-.29f);
            float pierce=Ramp(portion/.73f);
            float hang=Lerp(.765f,.209f,pierce)*(1-plunge);
            float sink=.083f*Ramp(dt*16)*(1-Ramp((dt-.083f)*7));
            var end=at+Up*(hang*available-sink);
            float length=available*.75f;
            float unveiled=Ramp((portion-.42f)/.23f);
            var hilt=end+Up*(length*(318f/430f));
            float tail=1-Ramp((after-.48f)/.5f);
            float gather=unveiled*call*(1-Ramp((dt+.26f)/.18f));
            layer=back;
            float darkness=call*(1-Ramp((dt+.043f)/.22f));
            Glow(at+Up*2,16,10,Alpha(Coal,.95f*darkness));
            Glow(at,4.6f,2.42f,Alpha(Ember,.81f*darkness));
            ImperialSeal(hilt,length,gather);
            if(dt<0)
            {
                // Fire and suspended stones move inward. Their motion reverses on impact.
                float tighten=Ramp((dt+.44f)/.41f);
                float line=loadUp*(1-plunge);
                Ray(at,end,.022f,Gold,.86f*line);
                Glow(at,2.5f,1.15f,Alpha(Cinder,.65f*line));
                for(int j=0;j<42;j++)
                {
                    float u=Repeat(1.62f*age+.618f*j,1);
                    var outer=Oval(j*2.4f+age*.73f,2.1f+Hash(j)*2.85f,.5f);
                    var p=at+outer*((1-u)*(.95f-.69f*tighten))+Up*(hang*available*u*u);
                    float k=Sin(u*PI)*call;
                    Gem(p,(end-p).normalized*(.24f*k),.034f*k,Alpha(Cinder,.1f),Alpha(Silk,k));
                }
                Arc(at,3.16f-2.79f*tighten,.45f,0,Tau,.066f,call);
                for(int s=-1;s<=1;s+=2)
                {
                    var p=at+Right*s*(1.82f-1.67f*tighten);
                    Bolt(end,p,.033f,loadUp*(1-plunge),s*23+FloorToInt(19*age),false);
                }
            }
            else ImperialImpact(available,show);
            layer=back;
            float rush=Ramp((dt+.21f)/.16f)*(1-Ramp(dt/.26f));
            if(rush>.005f)
            {
                for(int s=-3;s<=3;s++)
                {
                    float dx=s*.143f;
                    Vector2 p=end+new Vector2(dx*.24f,.09f+.28f*Abs(s));
                    for(int i=0;i<=12;i++)
                        path[i]=Vector2.Lerp(at+new Vector2(dx*1.71f,available),p,i/12f);
                    Stroke(13,.106f,Alpha(Ember,rush*.47f),Alpha(Abs(s)<2?Silk:Ember,rush),1,true);
                }
            }
            Glow(end+Up*(length*.43f),1.38f,length*.71f,Alpha(Ember,.68f*call*tail));
            // Let the victim's recoil read in front of the planted blade after the flash.
            layer=dt>.058f?back:front;
            float texel=length/430f;
            float ceiling=CloudLine(available);
            int rows=Clamp(CeilToInt((ceiling-(end.y-at.y))/texel)+7,8,443);
            var colour=Color.Lerp(Gold,Color.white,Ramp(portion/.33f));
            BladeSlice(end,texel,rows,Alpha(colour,call*tail));
            StormClouds(room,true);
            float jewel=Exp(-Abs(dt+.69f)*17);
            Glint(hilt,(.067f+.31f*jewel)*unveiled*call*tail,Gold);
            if(dt<0)
            {
                float scan=Ramp((dt+.71f)/.52f);
                var p=Vector2.Lerp(hilt,end,scan);
                float flare=Sin(PI*scan);
                Glint(p,.203f*flare,Silk);
                Gem(p,(Right+Up*.14f)*(.45f*flare),.022f,Alpha(Cinder,0),Alpha(Silk,flare));
                float point=Ramp((dt+.61f)/.38f)*(1-plunge);
                if(point>.001f)Glint(end,.31f*point,Gold);
            }
        }

        // Fragments have a near and a far face, a lit lip and a ballistic
        // landing. Larger pieces fall early, small sparks ride the hot air.
        private void BrokenCourt(float t,float fade)
        {
            for(int j=0;j<68;j++)
            {
                float seed=Hash(170+j);
                float start=.032f+.174f*seed;
                float u=(t-start)/(.38f+.64f*Hash(j+455));
                if(u<=0 || u>=1.23f)continue;
                float angle=2.39996f*j;
                var ground=Oval(angle,.84f+4.81f*Hash(j+327),.59f);
                float height=.41f+2.89f*Hash(j+100);
                float bounce=Clamp01((u-1)/.23f);
                float air=u<=1 ? 4*u*(1-u) : .26f*bounce*(1-bounce);
                var p=at+ground*(.18f+.82f*Ease(u*.88f))+Up*height*air;
                layer=ground.y>0?back:front;
                float size=(.035f+.197f*seed*seed)*Ramp(u*10)*(1-bounce*bounce);
                Vector2 side=Dir(j+(2.2f+4*seed)*u)*size;
                Vector2 up=Normal(side)*(.64f+.64f*Hash(230+j));
                var a=p-side;
                var b=p+up*.84f-side*.36f;
                var c=p+side*.88f+up*.31f;
                var d=p+side*.58f-up*.83f;
                Quad(a,b,c,d,Coal,Coal,Rgb(0x643039),Coal);
                Quad(a,b,c,p+up*.26f,Coal,Ember,Cinder,Coal);
                if(j%3==0)Ray(a,b,size*.103f,Cinder,fade);
            }
            for(int j=0;j<86;j++)
            {
                float u=Clamp01((t-.184f*Hash(j))/(.59f+1.13f*Hash(139+j)));
                if(u<=0||u>=1)continue;
                var drift=Oval(j*2.4f,1.57f+4.68f*Hash(j+90),.55f);
                var p=at+drift*Ease(u*1.43f)+Up*(Sin(u*PI*.85f)*(.85f+3.7f*Hash(j+44)));
                float k=Sin(u*PI)*fade;
                var v=drift*(1-u)+Up*(1.77f*Cos(u*PI));
                Gem(p,v.normalized*(.24f*k),.031f*k,Alpha(Ember,0),j%3==0?Silk:Cinder);
            }
        }

        // Trace seven different paths over the ground. Their leading edges
        // follow the projected floor while the hot gases curl up in screen space.
        private static Vector2 BreakerPoint(int i,float travel)
        {
            float a=i*Tau/7+.05f+.26f*Hash(35+i);
            float bend=(Hash(i+217)-.5f)*.96f;
            return Oval(a+bend*travel*travel,.33f+travel*(3.74f+2.43f*Hash(82+i)),.53f);
        }

        private static float BreakerPhase(int i,float time) =>
            Clamp01((time-.02f-.137f*Hash(i+77))/(.78f+.46f*Hash(38+i)));

        private void Breaker(int i,float time)
        {
            float u=BreakerPhase(i,time);
            if(u<=0 || u>=1)return;
            float force=Ramp(u*9)*(1-Ramp((u-.39f)/.61f));
            float r=Ease(u);
            Vector2 head=at+BreakerPoint(i,r);
            var travel=(head-at-BreakerPoint(i,r-.022f)).normalized;
            var edge=Normal(travel);
            layer=head.y>at.y?back:front;
            Glow(head,1.37f,.59f,Alpha(Ember,.81f*force));
            float reach=Min(1,r*2.33f);
            for(int k=0;k<=22;k++)
            {
                float v=k/22f;
                float s=r*(1-reach*.68f*(1-v));
                path[k]=at+BreakerPoint(i,s);
            }
            Stroke(23,.138f,Alpha(Ember,.94f*force),Alpha(Gold,force),1,true);
            // The crest is tied to the travelling wake. Tips curl back under
            // their own momentum and die away at independent heights.
            for(int j=0;j<4;j++)
            {
                int key=i*11+j;
                float side=(j-1.5f)*.22f;
                float h=(.82f+1.59f*Hash(key+64))*Sin(PI*Pow(u,.69f));
                var basePoint=head+edge*(side*reach)-travel*(.11f*j);
                var peak=basePoint+Up*h+travel*(.38f+reach*.32f);
                var tip=peak-travel*(.33f+.75f*Hash(key+56))+Up*(.32f*Sin(key+u*8));
                for(int k=0;k<=16;k++)
                {
                    float v=k/16f;
                    path[k]=Curve(basePoint,basePoint+travel*.68f,peak,tip,v)
                        +edge*(.13f*v*Sin(8*v-13*time+key));
                }
                float width=.064f+.062f*Hash(key+37);
                Stroke(17,width,Alpha(Ember,force),Alpha(j==2?Silk:Cinder,force),.83f);
                Glint(tip,.087f*force,Gold);
            }
            for(int k=0;k<=20;k++)
            {
                float v=k*.1f-1;
                path[k]=head+reach*(edge*(v*.94f)-travel*(v*v*.43f));
            }
            Stroke(21,.048f,Alpha(Ember,force),Alpha(Silk,force),.89f);
        }

        private void ImperialImpact(float height,float strength)
        {
            // Hold a tight white contact for a few frames. The expanding wave
            // follows it, so the sword actually gets a chance to hit first.
            float t=Max(0,dt-.058f);
            float flash=1-Ramp(t/.196f);
            float fire=1-Ramp((t-.18f)/.74f);
            layer=back;
            Glow(at+Up,14,8,Alpha(Coal,.93f*strength));
            Glow(at,7.1f,4.4f,Alpha(Ember,.96f*strength));
            Fracture(17,4.18f,true);
            layer=back;
            if(fire>.01f)
            {
                var top=at+Up*height;
                for(int i=0;i<=16;i++)path[i]=Vector2.Lerp(top,at,i/16f);
                Stroke(17,1.06f,Alpha(Ember,.47f*fire),Alpha(Cinder,fire),1,true);
                Stroke(17,.23f,Alpha(Cinder,.7f*flash),Alpha(Pearl,flash),1,true);
                for(int s=-1;s<=1;s+=2)
                {
                    for(int j=0;j<4;j++)
                    {
                        float launch=Ease(t*4-j*.11f);
                        float width=s*(.45f+j*.41f)*launch;
                        for(int k=0;k<=22;k++)
                        {
                            float u=k/22f;
                            var offset=width*(u+.21f*Sin(8*u+t*9+j)*Sin(PI*u));
                            path[k]=at+new Vector2(offset,height*u*(1-j*.15f)*(.61f+.39f*launch));
                        }
                        Stroke(23,.183f-j*.028f,Alpha(Ember,fire),Alpha(j==0?Silk:Cinder,fire),1);
                    }
                    // Return stroke along each side of the column.
                    Bolt(at+Right*s*.29f,top+Right*s*1.31f,.037f,fire*.8f,71*s+FloorToInt(t*23));
                }
            }
            if(flash>.005f)
            {
                Glow(at+Up*.24f,4.4f,2.2f,Alpha(Silk,flash));
                Gem(at+Up*.19f,Right*(7.51f*flash),.12f*flash,Alpha(Cinder,0),Pearl);
                Glint(at+Up*.28f,1.42f*flash,Silk);
            }
            float shock=Ease(t/.55f);
            Arc(at,.31f+shock*6.17f,.51f,0,Tau,.093f,1-Ramp(t/.57f));
            if(t>0)
            {
                float echo=Ease((t-.17f)/.66f);
                Arc(at,.36f+echo*5.71f,.48f,0,Tau,.049f,Sin(PI*echo));
                for(int j=0;j<7;j++)Breaker(j,t);
            }
            layer=back;
            // The second pulse breaks through the ground behind the outward fronts.
            for(int i=0;i<12;i++)
            {
                float u=(t-.16f-.24f*Hash(i+567))/.89f;
                if(u<=0||u>=1)continue;
                var d=Oval(i*Tau/12+.19f,1.36f+1.66f*Hash(i+140),.51f);
                var p=at+d*(.54f+.46f*Ease(u*2));
                float h=1.44f+2.64f*Hash(i+345);
                // Vary the angle, height, release time and arc of each eruption.
                float power=Sin(PI*Pow(u,.63f));
                var jet=p+Up*(h*.82f*power)+d*(.69f*u);
                for(int k=0;k<=15;k++)
                {
                    float v=k/15f;
                    path[k]=Vector2.Lerp(p,jet,v)+Right*(.17f*Sin(v*PI)*Sin(8*v-16*t+i));
                }
                Glow(p,1.08f,.59f,Alpha(Ember,.77f*power));
                Stroke(16,.119f,Alpha(Ember,.93f*power),Alpha(Gold,power),.98f);
                Stroke(16,.042f,Alpha(Cinder,.95f*power),Alpha(Pearl,power),.99f);
                if(i%3==0)
                    Glint(jet,.177f*power,Silk);
            }
            BrokenCourt(t,strength);
        }

        private void RuneArt(int index,float lead)
        {
            float scale=Ramp(lead*1.8f)*(1-Ramp((after-.59f)/.41f));
            float drift=age*2.7f;
            float r=Min(2.8f,RoomAbove(at)*.55f);
            layer=back;
            // Each miniature corresponds to a different etched seal. The moving
            // court, flying swords and the open space in the centre stay legible.
            float size=index switch {83=>4.1f,85=>2.7f,88=>4f,89=>5.3f,_=>2.62f};
            size=Min(size,RoomAbove(at)*1.37f)*(.56f+.44f*load);
            float centre=index>=85 && index!=88?.02f:Min(1.14f,RoomAbove(at)*.31f);
            bool grand=index is 85 or 89;
            if(index!=89)
                SchoolFrame(index,Key(lead,after),at+Up*centre,Right,size,size*(grand?.54f:1),grand?.24f:.83f);
            else if(age>RainStart)
                SchoolFrame(index,Key(InverseLerp(RainStart,EmperorFall,age),after),at,Right,
                    size,size*.54f,.41f*Ramp((age-RainStart)/.28f),Cinder);
            switch(index)
            {
                case 80: // Hiện Văn. Pale blades reveal successive gold strokes.
                    for(int i=0;i<5;i++)
                    {
                        float a=i*Tau/5+drift;
                        Vector2 p=toward+Oval(a,1.19f*scale,.52f);
                        layer=Sin(a)>0?back:front;
                        SpiritBlade(3,p,-Up,.86f,scale);
                        Brand(i,p+Up*.97f,Right,.247f,Ramp((lead-.13f*i)*4)*scale);
                    }
                    break;
                case 81: // Áp Văn Định Khí. A fan of five compresses into a brand.
                case 84: // Tam Triện. Three swords weave around the line of aim.
                case 87: // Nghịch Văn. Two counter-rotating ranks close in.
                    int n=index==81?5:index==84?3:12;
                    for(int j=0;j<n;j++)
                    {
                        float track=index==87?flight:lead;
                        float t=Ramp((track-.18f*j/n)/(1-.18f*j/n));
                        float u=j/(n-1f)-.5f;
                        float a=j*Tau/n+drift*(j%2==0?1:-1);
                        Vector2 delta=index==81?Normal(axis)*u*1.63f:index==84?
                            Oval(j*Tau/3+lead*5,1.14f,.87f):Oval(a,1.89f,.87f);
                        var p=Vector2.Lerp(source,toward,t)+delta*(1-t*t)*(.32f+.68f*Ramp(lead*4));
                        var dir=(axis-delta*(t+.1f)).normalized;
                        layer=delta.y>0?back:front;
                        float power=Ramp(lead*5)*(1-Ramp(after*3));
                        FlameSword(p,dir,1.16f+.31f*Sin(t*PI),power);
                        Ray(p-dir*1.63f,p-dir*.67f,.039f,Ember,.73f*power);
                    }
                    Brand(index,toward+Up*.74f,Right,.58f,scale*Ramp(lead*3-2));
                    break;
                case 82: // Chu Sa. Cinnabar splits away from a clean blue centre.
                    for(int j=0;j<8;j++)
                    {
                        float a=j*Tau/8-drift;
                        float f=Ramp((lead-.08f*j)*2.4f);
                        Vector2 p=toward+Oval(a,.53f+Ease(after)*1.54f,.74f);
                        layer=Sin(a)>0?back:front;
                        SpiritBlade(1,p+Up*(.82f*f),Up,.78f,scale*f);
                        Brand(9+j,p,Right,.29f,scale*(1-after));
                    }
                    break;
                case 83: // Golden defensive crown opens outwards.
                    FireCourt(at,1+2*load,drift*.45f,r*.55f,scale,24);
                    for(int i=0;i<8;i++)
                    {
                        float a=i*Tau/8+drift*.55f;
                        var p=toward+Oval(a,1.01f+load+Ease(after*2.1f)*1.58f,.52f);
                        layer=Sin(a)>0?back:front;
                        Brand(i,p,Right,.53f,scale,1.17f);
                        Arc(p,.4f,1,drift,Tau,.036f,scale);
                    }
                    break;
                case 85: // Liên Văn burns the three existing marks, without summoning a dragon.
                    for(int i=0;i<3;i++)
                    {
                        float a=i*Tau/3+drift*.83f;
                        var p=toward+Oval(a,1.86f*(1-load)+.27f+.93f*Ease(after*2),.83f);
                        float glow=scale*Ramp((lead-i*.13f)*4);
                        layer=Sin(a)>0?back:front;
                        Glow(p,.63f,.97f,Alpha(Ember,.76f*glow));
                        Brand(3*i,p,Right,.63f,glow);
                        if(dt>=0)
                            Paint(StrokeArt.Fire,after,p+Up*.58f,Right,1.71f,2.44f,Alpha(Color.white,glow));
                    }
                    if(dt>=0)Shards(toward,24,2.15f,1.41f,after);
                    break;
                case 86: // Reverse seal. Cut the bond and recoil toward the caster.
                    for(int j=-1;j<=1;j+=2)
                    {
                        var d=Dir(Atan2(axis.y,axis.x)+j*.66f);
                        var p=toward+d*(load*2.32f-1.25f-2.41f*Ease(after));
                        FlameSword(p,d,1.59f,scale);
                        Cut(toward,drift*.24f+j*.48f,1.67f,dt,j*3.18f,.74f);
                    }
                    break;
                case 88: // The six book seals unfold one after the other.
                    FireCourt(at,r,drift*.45f,1.2f*scale,scale,18);
                    for(int i=0;i<6;i++)
                    {
                        float a=i*Tau/6+drift*.45f;
                        float f=Ramp((lead-.11f*i)*3)*scale;
                        var p=toward+Oval(a,1.29f+f*.64f,.5f)+Up*(.4f+.86f*f);
                        layer=Sin(a)>0?back:front;
                        Brand(i+10,p,Right,.65f,f);
                        Glint(p-Up*.37f,.16f*f,Gold);
                    }
                    break;
                case 89: EmperorRite(lead);break;
            }
            layer=front;
        }
    }
}
