using UnityEngine;
using PhamNhanVanDao.World;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.SkillTrial
{
    // Projected metres in both scenes. Only the three gameplay contacts deal damage.
    internal static class HeavenScroll
    {
        internal const string Id="CP25-2", Opener="CP25-1";
        internal const string Roll="ScriptureRoll";
        internal const float RadiusScale=.51f, Impact=5.76f;
        internal static float Power(TrialSkill s,int beat) => s.power*(beat==2 ? .7f : beat==1 ? .2f : .1f);
        internal static float Shock(int beat) => beat==2 ? 2.06f : beat==1 ? .88f : .43f;
        static float Ramp(float a,float b,float t) => SmoothStep(0,1,InverseLerp(a,b,t));
        static float Window(float t,float a,float b,float c,float d) => Ramp(a,b,t)*(1-Ramp(c,d,t));
        static float Heading(Vector2 v) => Atan2(v.y,v.x)*Rad2Deg;
        static Vector2 Unit(float angle) => new(Cos(angle),Sin(angle));

        // Height is in projected metres. The anchor and its shadow stay on the floor.
        internal struct Binding
        {
            public bool Held { get; private set; }
            public float Lift { get; private set; }
            float captured, startHeight;

            public void Catch(float t,float height)
            {
                if(Held || t>=Impact) return;
                Held=true;
                captured=t;
                Lift=startHeight=Max(0,height);
            }

            public void Track(float t)
            {
                if(!Held) return;
                float pull=Ramp(0,.52f,t-captured);
                float height=Lerp(startHeight,1.65f+.09f*Sin(t*5),pull);
                float drop=InverseLerp(Impact-.38f,Impact,t);
                Lift=(height+.31f*Ramp(Impact-.92f,Impact-.39f,t))*(1-drop*drop*drop);
            }

            public void Draw(CrimsonArts.Paint paint,Vector2 anchor,float t)
            {
                if(!Held) return;
                float alpha=Window(t,captured,captured+.19f,Impact-.14f,Impact);
                Vector2 hub=anchor+Vector2.up*(Lift+.68f);
                paint("ScriptureSeal",4,Repeat(t*.93f,1),hub,1.98f,0,.8f*alpha,false);
                for(int j=0;j<2;j++)
                {
                    float side=j==0 ? -1 : 1;
                    Vector2 pin=anchor+new Vector2(.76f*side,.08f);
                    Vector2 cuff=hub-Vector2.right*(side*.62f);
                    Beam(paint,pin,cuff,.86f*alpha);
                    paint("ScriptureSpark",1,0,Vector2.Lerp(pin,cuff,Repeat(t*1.65f+j*.5f,1)),.26f,t*95,alpha,true);
                    paint("ScriptureSpark",1,0,pin,.44f,-t*90,alpha,true);
                }
                for(int j=0;j<6;j++)
                {
                    Vector2 v=Unit(j*PI/3+t*2.7f);
                    Vector2 p=hub+new Vector2(v.x*.73f,v.y*.24f+v.x*.16f);
                    paint("ScriptureSigns",3,(j+.5f)/9,p,.39f,-12*v.x,alpha,v.y<0);
                }
            }
        }

        // Position the body relative to the planted feet. Articulated frames on
        // the two actor sheets are sampled from this same take. Repeated keys
        // catch a pose at impact without pausing physics or the combat clock.
        static readonly (float time,Vector4 pose)[] Track={
            // time    travel, elevation, torso angle, casting cel
            (0,    new(0,    0,    0,  0)),
            (.19f, new(-.13f,0,    9, 11)),
            (.44f, new(.04f, .33f,-4,  6)),
            (.78f, new(.12f, .85f,-6,  4)),
            (1.13f,new(-.16f,1.1f,-9,  3)),
            (1.31f,new(-.23f,.98f,-12, 5)),
            (1.51f,new(.35f, .66f, 13, 8)),
            (1.57f,new(.35f, .66f, 13, 8)),
            (1.76f,new(.1f,  .89f,  4,11)),
            (2.03f,new(-.23f,1.2f, -4, 7)),
            (2.26f,new(-.28f,1.02f, 1,10)),
            (2.51f,new(.12f, 1.43f,-11,4)),
            (2.58f,new(.12f, 1.43f,-11,4)),
            (2.81f,new(-.12f,1.27f,-4, 8)),
            (3.11f,new(-.31f,.96f,  6,12)),
            (3.46f,new(-.17f,1.15f,-4, 6)),
            (3.82f,new(-.09f,1.53f,-9, 4)),
            (4.18f,new(.11f, 1.72f,-4, 7)),
            (4.66f,new(.22f, 1.27f, 6, 9)),
            (5.04f,new(-.12f,1.54f,-7, 6)),
            (Impact-.41f,new(-.42f,1.73f,-12,3)),
            (Impact-.20f,new(-.34f,1.65f,-15,5)),
            (Impact-.06f,new(.28f, .92f,  7, 8)),
            (Impact,     new(.47f, .68f, 19,11)),
            (Impact+.07f,new(.47f, .68f, 19,11)),
            (Impact+.31f,new(-.08f,.94f,  3, 9)),
            (Impact+.61f,new(-.05f,0,    10,12)),
            (Impact+.88f,new(0,    0,     0,15))
        };

        // Shape-preserving Hermite interpolation. Velocity carries through a
        // passing pose and reaches zero exactly at a reversal or held frame.
        static Vector4 Velocity(int i)
        {
            if(i==0 || i==Track.Length-1) return Vector4.zero;
            var (time,p)=Track[i];
            var a=(p-Track[i-1].pose)/(time-Track[i-1].time);
            var b=(Track[i+1].pose-p)/(Track[i+1].time-time);
            for(int k=0;k<4;k++) a[k]=a[k]*b[k]>0 ? 2*a[k]*b[k]/(a[k]+b[k]) : 0;
            return a;
        }

        internal static (float Shift,float Lift,float Lean,float Frame) Body(float t)
        {
            int i=1;
            while(i<Track.Length-1 && Track[i].time<t) i++;
            float dt=Track[i].time-Track[i-1].time;
            float u=Clamp01((t-Track[i-1].time)/dt);
            Vector4 v=Vector4.Lerp(Track[i-1].pose,Track[i].pose,u*u*(3-2*u))+
                dt*u*(1-u)*((1-u)*Velocity(i-1)-u*Velocity(i));
            return (v.x,v.y,v.z,v.w);
        }

        internal static Vector2 Turn(Vector2 aim,float t)
        {
            // Draw the sleeve across the body to call the tablets, then face the locked area again.
            float turn=Window(t,1.6f,1.99f,2.08f,2.47f)+.52f*Window(t,.03f,.28f,.79f,1.3f)
                +.58f*Window(t,2.62f,2.9f,3.03f,3.34f)+.46f*Window(t,3.33f,3.81f,4.02f,4.68f);
            float arc=aim.y>.71f ? 112 : 83;
            float a=Atan2(aim.y,aim.x)-Sign(aim.x)*arc*Deg2Rad*turn;
            return Unit(a);
        }

        internal static float CloseUp(float t) => Window(t,.02f,.63f,.98f,1.51f)
            +.62f*Window(t,1.6f,1.92f,2.06f,2.48f);
        internal static float StrikeZoom(float t) => Window(t,Impact-.29f,Impact-.01f,Impact+.07f,Impact+.5f);
        // Retain the animated poses of the 3.48 s take and speed up only the
        // time between the ink wipe and impact. The shockwave plays normally.
        static float FlightTime(float dt) => dt<0 ? dt*(3.48f/(Impact-2.68f)) : dt;
        internal static float Breach(float dt) => Window(FlightTime(dt),-3.45f,-3.13f,-.09f,.18f);

        static void Beam(CrimsonArts.Paint paint,Vector2 a,Vector2 b,float alpha)
        {
            Vector2 v=b-a;
            if(v.sqrMagnitude>.0064f && alpha>.01f)
                paint("ScriptureLink",1,0,(a+b)*.5f,v.magnitude,Heading(v),alpha,false);
        }

        internal static void Contact(CrimsonArts.Paint paint,Vector2 foot,float age,int beat)
        {
            float u=age/(beat==2?.37f:.24f);
            if(u<0 || u>1) return;
            var at=foot+Vector2.up*(beat==1?.39f:.76f);
            paint("ScriptureFlash",4,u,at,1.93f+.61f*beat,beat*67,1-u*u,true);
            if(beat==2)paint("ScriptureSpark",1,0,at,2.3f*(1-u),45*u,1-u,true);
        }

        internal static void Draw(TrialSkill s,float t,Vector2 hero,Vector2 center,float facing,bool equipped,
            Vector2 viewCenter,float viewWidth,CrimsonArts.Paint paint,float creatureWidth=0)
        {
            float first=s.contacts[0],ink=s.contacts[1],last=s.contacts[2];
            float fade=Window(t,0,.49f,last+.34f,s.span);
            Vector2 chest=hero+Vector2.up*.82f;
            Vector2 heart=center+Vector2.up*.75f;
            float pulse=0;
            foreach(float h in s.contacts) pulse=Max(pulse,Window(t,h-.19f,h,h+.03f,h+.32f));
            // The ink blot masks the passage to the lake. Keep this layer anchored
            // to the viewport so a far cast or wheel zoom cannot reveal its edges.
            float lake=Ramp(ink-.03f,ink+.39f,t);
            paint("UltimateShade",1,0,viewCenter,viewWidth,0,fade*(.77f+.13f*pulse)*(1-lake),false);
            paint("ScriptureSky",1,0,viewCenter,viewWidth,0,lake*fade,false);
            float radius=s.radius;
            float open=Ramp(.56f,first-.13f,t);
            paint(s.fx,4,Repeat(t*.63f+.18f*lake,1),center,radius*320/138*Lerp(.2f,1,open),
                0,(.56f+.42f*pulse)*fade,false);
            if(t<first+.11f || (equipped && t>last+.25f))
                Unfurl(t,first,last,s.span,hero,heart,facing,equipped,paint);
            if(t>first-.24f && t<ink+.12f)
                Tablets(t,first,ink,chest,heart,facing,paint);

            float blot=t-ink+.053f;
            if(blot>0 && blot<.73f)
            {
                float u=blot/.73f;
                paint("ScriptureInk",5,u,heart+Vector2.up*1.37f,9.3f,0,1-Ramp(.59f,1,u),false);
                paint("ScriptureSumi",5,.28f+.72f*u,heart,2+4.75f*Ramp(0,.8f,u),-130*u*facing,
                    .83f*(1-Ramp(.14f,.71f,u)),false);
            }
            if(t>ink+.13f)
                BreakHeaven(FlightTime(t-last),center,heart,facing,viewCenter,creatureWidth>0?creatureWidth:viewWidth,paint);
            for(int j=0;j<16;j++)
            {
                float u=Repeat(j*.381966f+t*(.43f+.027f*(j%5)),1);
                Vector2 pos=Vector2.Lerp(chest,heart,open)+Unit(j*2.39996f+t*.53f)*((.62f+u*.93f)*radius);
                pos.y=heart.y+(pos.y-heart.y)*.47f+3.07f*u;
                paint("ScriptureSpark",1,0,pos,j%3==0?.53f:.31f,j*31,fade*Sin(PI*u),j%3==1);
            }
        }

        static void Unfurl(float t,float first,float last,float span,Vector2 hero,Vector2 heart,
            float side,bool equipped,CrimsonArts.Paint paint)
        {
            Vector2 rest=hero+ScrollWeapon.Offset(side,0,Time.time);
            float open=Ramp(0,.61f,t);
            float close=Ramp(first-.34f,first+.095f,t);
            float gather=Ramp(last+.25f,span-.04f,t);
            float show=(equipped?1:open)*(1-close)+Ramp(last+.25f,last+.43f,t);
            float width=Lerp(ScrollWeapon.Width(0),4.46f+.19f*Sin(7*t),open);
            float tilt=Lerp(ScrollWeapon.Tilt(Time.time,0),5*Sin(4.5f*t)+5,open);
            var page=Vector2.Lerp(rest,hero+new Vector2(1.99f*side,.42f+.09f*Sin(t*8)),open);
            if(t>last)
            {
                page=Vector2.Lerp(heart,rest,gather)+Vector2.up*(1.48f*Sin(PI*gather));
                width=Lerp(2.4f,ScrollWeapon.Width(0),gather);
                tilt=Lerp(-31,ScrollWeapon.Tilt(Time.time,0),gather)+43*Sin(PI*gather);
            }
            float cycle=Repeat((equipped?Time.time:t)*.85f+.53f*open*(1-gather),1);
            if(show>.01f)
                paint(Roll,4,cycle,page,width*(t>last?1:1-.47f*close),side*tilt,show,t>last || open<.15f);
            if(t>first) return;

            // Tips point down during the invocation. Outer bamboo pens peel away
            // first. Each tail is a sample of its own curved path, not a laser.
            for(int i=-6;i<=6;i++)
            {
                float lane=i/6f;
                float rise=Ramp(.21f+.029f*(i+6),.54f+.026f*(i+6),t);
                float start=first-.60f+.21f*(1-Abs(lane))+.04f*Sin(2.1f*i);
                float f=InverseLerp(start,first-.012f*Abs(i),t);
                float showPen=rise*(1-Ramp(.88f,1,f));
                if(showPen<.01f)continue;
                var a=page+new Vector2(side*1.78f*lane,
                    rise*(1.75f+.5f*Abs(lane)+.14f*Sin(7*t+3*lane))+.24f);
                var b=heart+new Vector2(.38f*lane,.16f*Sin(i*3));
                var bend=new Vector2(side*(.48f*lane-.3f),.63f+1.07f*Abs(lane));
                float u=f*(.29f+.71f*f);
                Vector2 tip=Vector2.Lerp(a,b,u)+bend*(4*u*(1-u));
                Vector2 tangent=b-a+bend*(4-8*u);
                float turn=LerpAngle(-90+side*lane*11,Heading(tangent),Ramp(0,.38f,f));
                float length=1.34f+.26f*Sin(i*2.91f)+.4f*u;
                float tail=Max(0,u-.18f);
                var previous=Vector2.Lerp(a,b,tail)+bend*(4*tail*(1-tail));
                if(f>.16f)Beam(paint,previous,tip,.91f*showPen);
                var point=tip-Unit(turn*Deg2Rad)*(.45f*length*Ramp(.46f,1,f));
                paint("ScriptureQuill",1,0,point,length,turn,showPen,f>.13f);
            }
        }

        static void Tablets(float t,float first,float ink,Vector2 chest,Vector2 heart,
            float side,CrimsonArts.Paint paint)
        {
            float u=InverseLerp(first-.24f,ink+.12f,t);
            float expand=Ramp(.03f,.43f,u);
            var hub=chest+Vector2.up*.12f;
            paint("ScriptureSumi",5,u,hub,2.1f+3.4f*expand,-side*152*u,
                Window(u,0,.24f,.7f,.96f),false);
            for(int j=0;j<8;j++)
            {
                float lag=((j*5)%8)/7f;
                float open=Ramp(first-.18f+.14f*lag,first+.28f+.11f*lag,t);
                float fly=InverseLerp(ink-.51f+.21f*lag,ink-.032f*lag,t);
                float alpha=open*(1-Ramp(.87f,1,fly));
                if(alpha<.01f)continue;
                float spin=side*(1.8f*(1-expand)-.57f*u-.28f*fly);
                float angle=(j+.5f)*PI*.25f+spin;
                var ray=Unit(angle);
                var orbit=Vector2.Scale(ray,new Vector2(2.62f,1.77f));
                var home=hub+orbit*(open+.072f*Sin(open*PI)+.042f*Sin(t*7+j));
                var bend=new Vector2(-ray.y*side,ray.x*side)*.89f+Vector2.up*.38f;
                float f=fly*fly;
                Vector2 pos=Vector2.Lerp(home,heart,f)+bend*(4*f*(1-f));
                float tilt=side*((1-open)*56-8*ray.x+fly*fly*128);
                float scale=(1.05f+.72f*open)*(1-.59f*f);
                float cell=(j+.11f)/9;
                if(fly>.14f)
                {
                    var trail=pos-(heart-home+bend*(4-8*f)).normalized*(.13f+.52f*f);
                    paint("ScriptureSigns",3,cell,trail,scale,tilt-14*side,alpha*.26f,false);
                    Beam(paint,trail,pos,alpha);
                }
                paint("ScriptureSigns",3,cell,pos,scale,tilt,alpha,fly>.31f);
            }
        }

        // Launch relative to the lake, then follow the seal only on the dive.
        // All times are relative to the last damage contact, in clip seconds.
        static void Kun(float dt,Vector2 heart,float side,Vector2 view,float width,CrimsonArts.Paint paint)
        {
            if(dt< -3.47f || dt>=.13f)return;
            const float water=-.108f, liftOff=-2.16f;
            if(dt<liftOff)
            {
                // Match the water plane projected into each local cell in PixelKun.
                float u=InverseLerp(-3.36f,liftOff,dt);
                float climb=u*(1.2f-.2f*u);
                float level=-178+320*climb;
                float pitch=54-42*SmoothStep(0,1,u);
                float scale=width*(.32f+.212f*climb);
                var pos=view+new Vector2(side*width*(-.466f+.306f*climb),water*width+level*scale/400f);
                float frame=(RoundToInt(u*24)+.5f)/25;
                paint("ScriptureBreach",5,frame,pos,scale,pitch*side,Ramp(-3.36f,-3.19f,dt),false);
            }
            if(dt< -1.64f)
            {
                float wave=InverseLerp(-3.47f,-1.64f,dt);
                float w=.54f*width;
                var surface=view+new Vector2(-side*.334f*width,water*width+w*58f/384);
                paint("ScriptureSurf",5,wave,surface,w,0,Window(dt,-3.47f,-3.28f,-2.11f,-1.64f),false);
            }
            if(dt<liftOff)return;

            // Continue the last breach pose through one rolling swell. Tail and
            // flippers lag the head in the sprite cycle. Pitch leads the dive.
            float glide=dt-liftOff;
            float phase=glide*(2*PI/1.46f);
            float advance=Clamp01(glide/1.65f);
            float dive=InverseLerp(-.64f,0,dt);
            float plunge=dive*dive*dive;
            float size=width*(.532f+.16f*SmoothStep(0,1,advance)-.24f*dive*dive);
            var body=view+new Vector2(side*(-.16f+.205f*advance),.081f+.035f*Sin(phase))*width;
            float slope=Clamp(Heading(new Vector2((heart.x-body.x)*side,Min(-.01f,heart.y-body.y))),-85,-28);
            float turn=Ramp(-.64f,-.046f,dt);
            float angle=Lerp(12*Cos(phase),slope,turn);
            Vector2 forward=new Vector2(side*Cos(angle*Deg2Rad),Sin(angle*Deg2Rad));
            Vector2 impact=heart-forward*(size*.44f);
            body=Vector2.Lerp(body,impact,plunge)+Vector2.up*(width*.074f*Sin(dive*PI));
            float swim=Repeat(glide*1.02f+.4f*dive*dive,1);
            float visible=1-Ramp(.005f,.13f,dt);
            var normal=new Vector2(-forward.y*side,forward.x*side);
            for(int j=0;j<19;j++)
            {
                float u=Repeat(.618f*j+dt*(.96f+.05f*(j%5)),1);
                var pos=body-forward*size*(.26f+.27f*u)+normal*size*(.122f*Sin(7.42f*j+u))
                    -Vector2.up*(size*.22f*u*u);
                paint("ScriptureSpark",1,0,pos,.18f+.43f*(1-u),-128*u,visible*Sin(u*PI)*Ramp(0,.28f,glide),false);
            }
            paint("ScriptureKun",5,swim,body,size,angle*side,visible,dt>-.58f);
            if(dt>-.18f)
                paint("ScriptureFlash",4,.37f*turn,body+forward*(size*.44f),2.5f,0,
                    visible*Ramp(-.18f,0,dt),true);
        }

        static void BreakHeaven(float dt,Vector2 center,Vector2 heart,float side,Vector2 view,float width,
            CrimsonArts.Paint paint)
        {
            // The page opens from the centre. A slip keeps its own calligraphy
            // during the entire shot, including when it breaks away.
            if(dt<.63f)
            {
                float spread=Ramp(-1.63f,-.72f,dt);
                for(int j=0;j<16;j++)
                {
                    float lane=(j-7.5f)/7.5f,edge=Abs(lane);
                    float age=dt+1.66f-.38f*edge;
                    float rise=Ramp(0,.5f,age);
                    float fall=Max(0,dt-.064f*edge);
                    float show=rise*(1-Ramp(.17f+.09f*edge,.52f+.11f*edge,fall));
                    if(show<.01f)continue;
                    float w=(.96f+.039f*side*lane)*(.34f+.66f*rise);
                    float x=lane*6.1f*(.37f+.63f*spread);
                    float y=.04f+rise*(2.45f-.39f*lane*lane+.25f*lane*side+.083f*Sin(7*dt+j*.38f));
                    float angle=side*1.7f-4*lane+side*63*(1-rise);
                    if(fall>0)
                    {
                        float k=Sin(19.1f*j+1);
                        x+=(lane*8+3*k)*fall;
                        y+=fall*(4+6*Cos(j*8.47f)-18*fall);
                        angle+=fall*(lane*245+369*k);
                        w*=1-.72f*Ramp(0,.34f,fall);
                    }
                    var p=center+new Vector2(x+(view.x-center.x)*.82f,y);
                    paint("ScriptureWall",4,(15-j+.5f)/16,p,w,angle,show,false);
                    float trail=Repeat(age*1.64f+j*.058f,1);
                    var up=Unit((90+angle)*Deg2Rad);
                    paint("ScriptureSpark",1,0,p+up*w*2.62f,.41f+.63f*trail,angle,show,false);
                    if(j%2==0 && fall<=0)
                        paint("ScriptureSpark",1,0,p+up*w*(2.25f-4.5f*trail),.53f,angle,.75f*show,false);
                }
            }
            Kun(dt,heart,side,view,width,paint);
            if(dt<0)return;

            float shock=Clamp01(dt/.87f);
            const float size=12.5f;
            paint("ScriptureRift",6,shock,center+Vector2.up*(.46f+54f/320*size),size,0,
                1-Ramp(.65f,1,shock),dt<.074f);
            float wave=Clamp01(dt/.79f);
            paint("ScriptureTide",5,wave,center+Vector2.up*.08f,16.5f,0,
                1-Ramp(.53f,1,wave),dt<.145f);
        }
    }
}
