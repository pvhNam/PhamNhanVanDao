using UnityEngine;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.SkillTrial
{
    internal sealed partial class ThanhQuang
    {
        // Must match tile() in Tools/PixelPhong.mjs. Top left is reserved for
        // the dragon and common strokes. Seven wide shots have their own rows.
        private void SchoolFrame(int index,int frame,Vector2 centre,Vector2 right,
            float width,float height,float strength=1,Color? tint=null)
        {
            if(index is <0 or >=100 or 29 or 44 or 49 || opacity*strength<.002f)return;
            int x,y,size;
            int row=index switch {24=>0,26=>1,27=>2,59=>3,89=>4,90=>5,94=>6,_=>-1};
            if(row>=0)
            {
                size=256;
                x=2048+(frame%8)*size;
                y=(row*2+frame/8)*size;
            }
            else if(index is >=60 and <70 or >=90)
            {
                size=224;
                int slot=(index-(index>=90?80:60))*16+frame;
                x=4096+slot%18*size;
                y=slot/18*size;
            }
            else
            {
                size=160;
                int skip=(index>29?1:0)+(index>44?1:0)+(index>49?1:0)+(index>69?10:0);
                int slot=(index-skip)*16+frame;
                x=slot%50*size;
                y=4096+slot/50*size;
            }
            TileUV(x,y,size,centre,right,width,height,Alpha(tint??Color.white,strength));
        }

        // First six drawings gather force. Pose 6 lands on contact. Allocate
        // the remaining poses to recovery, regardless of cast speed or range.
        private void SchoolMotion(string id,float impact,float[] beats,string petKind)
        {
            if(id is "CP23-1" or "CP23-2" or "CP27-1" or "CP28-1" or "CP28-2" or
                "CP13-1" or "CP14-1" or "CP14-2" or "CP30-2" or "CP46-1" or "CP48-1")
                return; // These have their own anchor and timing.
            int index=salt-2;
            float lead=impact>0?Clamp01(age/impact):1;
            float tail=InverseLerp(impact,span,age);
            int frame=Min(15,FloorToInt(lead*6+tail*10));
            float size=2.84f, level=.85f, face=1;
            float strike=Sin(PI*Clamp01(tail*2.7f));
            Vector2 anchor=at,right=Right;
            layer=back;
            switch(id)
            {
                case "CP01-1": case "CP01-2": level=.68f+.64f*lead;break;
                case "CP02-1": case "CP02-2": case "CP36-2": case "CP38-1":
                    anchor=Vector2.Lerp(foot,at,Ramp(age/(impact+.12f))); level=.62f;
                    right=axis; size=3.18f; break;
                case "CP03-1": case "CP06-1": case "CP06-2":
                    size=3.24f;face=Side;break;
                case "CP03-2": level=.79f;size=3.16f;break;
                case "CP04-1": case "CP04-2": level=.56f;size=3.61f;break;
                case "CP07-1": case "CP07-2":level=1.57f+.44f*lead;break;
                case "CP08-1": case "CP09-2":level=1.38f;break;
                case "CP10-2": size=4.72f;level=.61f;break;
                case "CP11-1":size=3.72f;face=Side;level=1.04f;break;
                case "CP11-2":anchor=Vector2.Lerp(caster,at,Ramp(lead));size=3.05f;break;
                case "CP12-1":
                    anchor=foot+axis*Min(.76f,Vector2.Distance(foot,at)*.26f);
                    right=axis;level=.65f;size=2.26f;layer=front;break;
                case "CP12-2":case "CP26-2":
                    right=axis;level=.65f;layer=flight>.28f?front:back;
                    float range=Vector2.Distance(foot,at);
                    size=Min(Max(1.14f,range*1.14f),id=="CP12-2"?2.34f:3.06f);
                    size*=.44f+.56f*lead;
                    // The hilt leaves the hand and the tip reaches the hit point.
                    float tip=id=="CP12-2"?0:size*.36f;
                    anchor=Vector2.Lerp(foot+axis*Min(.95f,range*.35f),at-axis*tip,flight);
                    if(id=="CP12-2")size+=1.47f*Ease(tail);
                    // Recede into the contact point instead of leaving a full blade in the air.
                    if(id!="CP12-2")
                    {
                        float recoil=Ramp(tail)*.7f;
                        size*=1-recoil;
                        anchor+=axis*(tip*recoil);
                    }
                    break;
                case "CP13-2":size=4.02f;face=Side;break;
                case "CP15-1":
                    anchor=Vector2.Lerp(foot,at,Ramp(age/(impact+.12f)));right=axis;level=.18f;size=3.49f;break;
                case "CP16-1":level=.81f;size=4.25f;break;
                case "CP17-1": case "CP19-2": case "CP26-1":
                    level=1.64f+.28f*load;size=2.57f;break;
                case "CP17-2":
                    level=1.19f+1.23f*lead-.86f*tail;size=4.96f;face=Side;break;
                case "CP18-1":level=.91f;size=3.76f;break;
                case "CP18-2":case "CP20-1":case "CP20-2":size=4.21f;level=1.21f;break;
                case "CP21-1":case "CP22-1":level=1.01f;size=4.22f;break;
                case "CP22-2":case "CP37-2":case "CP40-2":
                    anchor=Vector2.Lerp(foot,at,Ramp(lead));size=3.41f;break;
                case "CP24-1":case "CP25-1":
                    level=1.23f;size=id=="CP25-1"?5.71f:4.82f;break;
                case "CP24-2":level=.74f;size=2.74f;break;
                case "CP27-2":level=.76f;size=3.97f;break;
                case "CP29-1":level=1.52f;size=4.31f;break;
                case "CP29-2":level=.68f;size=2.62f;break;
                case "CP30-1":size=3.5f;level=1.3f;break;
                case "CP31-1":
                    level=.03f;right=Normal(axis);anchor=Vector2.Lerp(foot,at,Ramp(lead));break;
                case "CP31-2":size=2.41f;level=1.87f;break;
                case "CP32-1":case "CP32-2":
                    anchor=Vector2.Lerp(foot,at,Ramp(lead));face=Side;size=3.52f;
                    level=1.56f+1.14f*Sin(lead*PI)+.52f*tail;break;
                case "CP33-1":
                    size=3.79f;face=Side;
                    float leap=Ramp((lead-.24f)/.76f);
                    anchor=Vector2.Lerp(foot,at,leap)-axis*(1.19f*leap+.41f*tail);
                    level=.68f+.99f*Sin(PI*leap)+.17f*leap;
                    break;
                case "CP33-2":size=3.88f;level=1.76f-.61f*tail;break;
                case "CP34-1":case "CP34-2":size=3.9f;level=1.49f;break;
                case "CP35-1":anchor=caster;size=3.76f;level=1.11f;break;
                case "CP35-2":
                    // In the trial the burst follows the active contract.
                    if(petKind=="Crane")index=63;
                    else if(petKind=="Turtle")index=67;
                    size=4.94f;level=2.14f-.63f*tail;break;
                case "CP36-1":case "CP39-2":size=3.95f;break;
                case "CP37-1":case "CP40-1":size=3.27f;level=1.02f;break;
                case "CP38-2":anchor=foot;level=.16f;size=2.19f;right=Normal(axis);break;
                case "CP39-1":size=3.9f;level=.66f;break;
                case "CP46-2":anchor=Vector2.Lerp(foot,at,Ramp(lead));size=3.93f;level=1.27f;break;
                case "CP47-1":level=1.17f;size=4.52f;break;
                case "CP47-2":case "CP49-2":size=4.95f;level=1.21f;break;
                case "CP48-2":level=2.18f-.49f*tail;size=3.82f;break;
                case "CP49-1":size=3.81f;level=1.28f;break;
                case "CP50-1":case "CP50-2":size=5.31f;level=1.56f;break;
            }
            size*=.57f+.43f*Ease(lead)+.08f*strike;
            float room=RoomAbove(anchor);
            size=Min(size,room*1.76f);
            level=Min(level,room-size*.44f);
            // Keep the separating fragments readable through pose 15. The preceding
            // strokes have a shorter falloff, so do not multiply their fade a second time.
            float saved=opacity;
            opacity=Ramp(age/.065f)*(1-Ramp((tail-.76f)/.24f));
            SchoolFrame(index,frame,anchor+Up*level,right,face*size,size,.94f);
            opacity=saved;
            layer=front;
        }

        // Long-lived fields retain a low, readable edge cue once the hit has cleared.
        private void FieldArt(string id,Vector2 centre,float radius,float time)
        {
            int index=id switch
            {
                "CP07-2"=>13, "CP16-1"=>30, "CP17-2"=>33, "CP18-2"=>35,
                "CP20-1"=>38, "CP20-2"=>39, "CP21-1"=>40, "CP24-1"=>46,
                "CP24-2"=>47, "CP25-1"=>48, "CP29-1"=>56, "CP34-2"=>67,
                "CP50-1"=>98, "CP50-2"=>99, _=>-1
            };
            if(index<0)return;
            layer=back;
            int pose=6+RoundToInt(PingPong(time*9f,7));
            float width=Min(radius*.81f,1.95f);
            Vector2 pos=centre+Up*(radius*.47f+.2f+.09f*Sin(time*3.2f));
            SchoolFrame(index,pose,pos,Right,width,width,.97f);
            layer=front;
        }

        // Matching registration with Tools/PixelKiem.mjs. Use a separate quad
        // for each blade, so trajectories stay smooth between painted keys.
        private void SpiritBlade(int kind,Vector2 tip,Vector2 travel,float length,float strength)
        {
            if(strength<.005f || length<.01f)return;
            Vector2 along=travel.normalized;
            float scale=length*(256f/234);
            int size=kind==0?512:256;
            TileUV(kind==0?2048:2560+(kind-1)*256,3584,size,
                tip-along*(scale*118f/256),Normal(along),scale,scale,Alpha(Color.white,strength));
        }

        private static int Key(float lead,float tail)=>Min(15,FloorToInt(6*lead+10*tail));

        private void CrescentVolley(float travel)
        {
            // The seal stays in front of the hand. Each crescent leaves its
            // centre on a separate beat and travels in the attack direction.
            float distance=Vector2.Distance(source,toward);
            Vector2 mouth=source+axis*Min(.76f,distance*.26f);
            Vector2 vertical=Normal(axis);
            float spread=Clamp((span-age+dt)*.14f,.04f,.082f);
            layer=front;
            for(int i=0;i<5;i++)
            {
                float elapsed=dt-i*spread;
                float u=1+elapsed/Max(.11f,travel);
                if(u<=0 || elapsed>.13f)continue;
                float f=Clamp01(u),fade=Ramp(f*4)*(1-Ramp(elapsed/.13f));
                Vector2 p=Vector2.Lerp(mouth,toward,f)+axis*(Max(0,elapsed)*3.7f);
                float r=(.69f+.27f*f-.039f*i)*Ramp(f*5);
                for(int j=0;j<=28;j++)
                {
                    float a=PI*(j/28f-.5f);
                    path[j]=p+vertical*(r*Sin(a))+axis*(r*1.34f*(Cos(a)-1));
                }
                Stroke(29,.092f,Alpha(hue,.45f*fade),Alpha(light,.67f*fade),1);
                Stroke(29,.029f,Alpha(light,.88f*fade),Alpha(Pearl,fade),1);
                if(i%2==0)
                    Ray(p-axis*r,p,.016f,light,.66f*fade);
            }
        }

        private void LightningRods(float lead)
        {
            float key=6*lead+10*after;
            float radius=(12+28*Ease((Floor(key)+1)/7))*.068f;
            float saved=opacity;
            int tick=FloorToInt(age*19);
            layer=back;
            SchoolFrame(45,Key(lead,after),at,Right,6.8f,6.8f,.43f);
            for(int i=0;i<7;i++)
            {
                float a=.52f-i*Tau/7;
                float show=Ramp((key-.58f*i)*.62f);
                if(show<=0)continue;
                Vector2 p=at+Oval(a,radius,.53f);
                Vector2 grip=p+Up*1.33f;
                layer=p.y<at.y?front:back;
                opacity=saved*show;
                SpiritBlade(2,p+Up*((1-show)*1.5f),-Up,1.83f,1);
                float flash=1-Ramp(Abs(key-6-i*.88f)*.69f);
                Bolt(grip,at+Oval(a-Tau/7,radius,.53f)+Up*1.33f,
                    .023f,(.61f+.39f*flash)*Ramp((key-.58f*i-.4f)*.54f),20*i+tick,false);
                if(flash<=0)continue;
                Vector2 sky=p+Up*(RoomAbove(p)+.29f)+Right*(.66f*Cos(a));
                Bolt(sky,grip,.063f,flash,i*171+tick);
                Bolt(grip,p,.047f,flash,167+i*17+tick,false);
                Glint(grip,.37f*flash,Pearl);
                Arc(p,.29f+.37f*(1-flash),.45f,a,Tau,.032f,flash);
                Glow(p,.92f,.49f,Alpha(Gold,flash));
            }
            opacity=saved;layer=front;
        }

        private void ThunderCage(float radius)
        {
            // Four sides fall in succession, then spark across the ground.
            float k=age/Max(.001f,age-dt);
            int tick=FloorToInt(age*19);
            for(int i=0;i<4;i++)
            {
                float a=.53f+i*PI*.5f;
                Vector2 p=at+Oval(a,radius*1.19f,.62f);
                Vector2 edge=at+Oval(a+PI*.5f,radius*1.19f,.62f);
                float descend=Ramp((k-.16f*i)*2.35f);
                if(descend<=.001f)continue;
                Vector2 sky=p+Up*(RoomAbove(p)+.29f);
                layer=p.y<at.y?front:back;
                Vector2 footpoint=Vector2.Lerp(sky,p,descend);
                float intensity=1-Ramp((after-i*.09f)*2.89f);
                Bolt(sky,footpoint,.058f,intensity,tick+i*43);
                Bolt(footpoint,Vector2.Lerp(p,edge,descend),.028f,descend,tick+11*i);
                Glow(footpoint,.64f,.34f,Alpha(light,.94f*intensity));
            }
            layer=front;
        }

        private void OrbitingPearls(float lead)
        {
            float radius=1.18f*Ease(lead+.08f);
            Vector2 root=caster+Up*.74f;
            for(int i=0;i<3;i++)
            {
                float a=i*Tau/3+age*3.6f;
                Vector2 p=root+Oval(a,radius,.81f);
                layer=p.y<root.y?front:back;
                float size=.84f-.073f*Sin(a);
                SchoolFrame(52,Key(lead,after),p,Right,size,size);
                Arc(root,radius,.81f,a-.76f,.76f,.025f,.81f);
                if(after<.41f)
                    Bolt(p,root+Oval(a+Tau/3,radius,.81f),.014f,.49f,FloorToInt(age*21)+i*51,false);
            }
            layer=front;
        }

        private void SkyArray(float r,float lead)
        {
            layer=back;
            float radius=1.43f*r;
            float open=Ease(lead*1.44f);
            for(int i=0;i<3;i++)
                Arc(at,(radius-i*.14f)*open,.55f,i*2+age,Tau,.014f,.77f);
            for(int j=0;j<24;j++)
            {
                float delay=(j%3)*.126f+.015f*(j/3);
                float t=dt-delay;
                if(t<-.19f || t>.42f)continue;
                float a=j*2.39996f;
                Vector2 p=at+Oval(a,radius*Sqrt((j+.25f)/25f),.55f);
                float v=1-Clamp01(-t/.19f);
                float height=Min(1.69f,RoomAbove(p)*.68f);
                Vector2 tip=p+Up*((1-v*v)*(RoomAbove(p)-height));
                layer=p.y<at.y?front:back;
                float fade=Ramp(v*3)*(1-Ramp((t-.12f)/.29f));
                SpiritBlade(j%3==1?2:1,tip,-Up,height,fade);
                Ray(tip,tip+Up*(height+.42f),.052f,light,fade*.55f);
                if(t<0)continue;
                Arc(p,.24f+.35f*Ease(t*5),.49f,a,Tau,.018f,fade);
                if(j%6==0)Bolt(tip+Up*(RoomAbove(tip)+.29f),tip,.031f,fade*.83f,j*171+FloorToInt(age*18));
                Glow(p,.71f,.31f,Alpha(Gold,.82f*fade));
            }
            layer=front;
        }

        private void SwordFlower(float impact,float[] beats)
        {
            Slashes(2,.43f,3.84f,1.33f,beats);
            float strike=Min(span-.15f,beats is {Length:>=3}?beats[2]:impact+.44f);
            float start=Max(0,strike-.175f);
            if(age<start)return;
            float wind=InverseLerp(start,strike,age);
            float tail=InverseLerp(strike,Min(span,strike+.268f),age);
            if(tail>=1)return;
            opacity=Ramp(wind*4)*(1-Ramp((tail-.57f)/.43f));
            Vector2 p=caster+Up*.68f;
            float size=Min(8.12f,RoomAbove(p)*2.06f);
            float reach=size*(.11f+.29f*Ease(wind)+.093f*Ease(tail*2));
            layer=back;
            SchoolFrame(24,Key(wind,tail),p,Right,size,size);
            Glow(p,size*.27f,size*.27f,Alpha(hue,.67f*Sin(PI*Clamp01((age-strike+.06f)*5))));
            for(int j=0;j<8;j++)
            {
                Vector2 ray=Dir((j+.5f)*PI/4-.06f*tail);
                Vector2 tip=p+ray*reach;
                // The hilt clears the character before the petal opens.
                float length=reach*(.56f-.16f*Ease(tail));
                SpiritBlade(3,tip,ray,length,1-Ramp((tail-.4f)/.48f));
                Glint(tip,.085f+.13f*Sin(PI*tail),light);
            }
            layer=front;
        }

        // Hold the sword in the ground for a beat. A new cast can interrupt
        // this purely visual tail without delaying input, recovery or damage.
        internal const float SwordHold=1.47f;

        internal void PlantedSword(Vector2 root,float time)
        {
            if(time<0 || time>=SwordHold)return;
            Colour(Tint("CP14-1"));
            FallingSword(root,1,time/SwordHold);
        }

        private void FallingSword(Vector2 root,float wind,float tail)
        {
            float room=Min(6.48f,RoomAbove(root)*.94f);
            float descend=Ramp((wind-.26f)/.74f);
            float wave=Ease(tail*3);
            Vector2 tip=root+Up*(room*.78f*(1-descend));
            float len=room*(.074f+.926f*descend);
            float visible=Ramp(wind*5)*(1-Ramp((tail-.76f)/.24f));
            layer=back;
            opacity=visible;
            SchoolFrame(26,Key(wind,tail),root,Right,5.39f,5.39f);
            float gate=1-Ramp(tail*3.9f);
            Vector2 crown=root+Up*room;
            if(gate>.002f)
            {
                Arc(crown,1.28f*Ease(2*wind),.25f,wind*4,Tau,.042f,gate);
                Arc(crown,1.58f*Ease(2*wind),.25f,wind*4+1,4.57f,.03f,gate);
                Glow(crown,1.47f,.48f,Alpha(light,gate*.84f));
            }
            // Counterweighted silk is attached at the pommel even during the plunge.
            float phase=(wind+tail*3.3f)*4;
            for(int j=0;j<2;j++)
            {
                for(int i=0;i<31;i++)
                {
                    float u=i/30f;
                    path[i]=tip+Up*(len*.972f)+new Vector2(
                        u*len*(.32f+j*.06f),u*len*(-.137f+.063f*Sin(phase+9*u-j*.9f)));
                }
                Stroke(31,.054f+j*.013f,Alpha(hue,.67f),Alpha(light,.92f),.86f);
            }
            SpiritBlade(0,tip,-Up,len,1);
            // A glint climbs the bevel while the crystal fragments break loose.
            Vector2 jewel=tip+Up*(len*.73f);
            Glint(jewel,.15f+.1f*Cos(phase*2),light);
            Glint(tip+Up*(len*(.07f+.59f*wave)),.25f*(1-tail),Pearl);
            if(tail>0)
            {
                layer=front;
                float burst=Sin(PI*Clamp01(tail*5));
                Arc(root,.29f+2.58f*wave,.4f,-PI,PI,.045f,.88f*(1-wave));
                Glow(root,1.6f,.49f,Alpha(Pearl,.89f*burst));
            }
            layer=front;
        }

        // Local image coordinates for the twelve ice blooms in PixelKiem.mjs.
        private static readonly Vector2[] IceSites={
            new(0,0),new(-46,55),new(80,-37),new(-76,-43),new(43,21),new(18,-64),
            new(-94,30),new(6,78),new(90,38),new(-44,-9),new(-30,-69),new(53,-22)
        };

        private void FrostRain()
        {
            float lead=Clamp01(age/Max(.001f,age-dt));
            float key=lead*6+after*10;
            opacity=Ramp(age/.065f)*(1-Ramp((after-.71f)/.29f));
            const float size=9.44f;
            layer=back;
            SchoolFrame(27,Key(lead,after),at,Right,size,size);
            // Stagger the descent. The first blade reaches the actual target.
            for(int j=0;j<IceSites.Length;j++)
            {
                float a=j*2.39996f;
                Vector2 p=at+IceSites[j]*(size/256);
                float t=key-6-j*.48f;
                if(t< -3.1f)continue;
                layer=p.y<at.y?front:back;
                float launch=Clamp01(1+t/3.1f);
                float length=Min(1.54f+.27f*Hash(j+9),RoomAbove(p)*.8f);
                Vector2 up=new Vector2(-.15f+.052f*Cos(a),1).normalized;
                Vector2 tip=p+up*((1-launch*launch)*Min(3.42f,RoomAbove(p)-length));
                float fade=Ramp(launch*2.4f);
                if(t<0)Ray(tip,tip+up*(length+.64f),.064f,hue,fade*.59f);
                SpiritBlade(1,tip,-up,length,fade);
                if(t>=0)
                {
                    float puff=Clamp01(t*.53f);
                    Arc(p,.05f+.78f*Ease(puff),.39f,a+puff*4,5.8f,.032f,1-puff);
                    if(puff<1)Glint(p,.43f*(1-puff),light);
                }
            }
            layer=front;
        }

        private void SwordInflow()
        {
            float lead=Clamp01(age/Max(.001f,age-dt));
            float rush=Ramp((lead-.52f)/.48f);
            opacity=Ramp(age/.06f)*(1-Ramp((after-.68f)/.32f));
            Vector2 centre=at+Up*.66f;
            layer=back;
            SchoolFrame(59,Key(lead,after),at,Right,6.64f,6.64f);
            for(int j=0;j<10;j++)
            {
                float a=PI*.5f-j*Tau/10;
                float born=Ramp((lead-j*.035f)*6.6f);
                if(born<.001f)continue;
                Vector2 offset=Oval(a,4.49f,.54f);
                float distance=offset.magnitude;
                Vector2 unit=offset/distance;
                Vector2 side=Normal(unit)*(j%2==0?.19f:-.11f);
                float blade=Min(1.65f,distance*.49f)*(.46f+.54f*born);
                float progress=Lerp(blade/distance,1,rush);
                layer=offset.y<-.02f?front:back;
                Vector2 tip=centre;
                if(lead<1)
                {
                    Vector2 p=centre+offset;
                    Vector2 next=centre+Oval(a-Tau/10,4.49f,.54f);
                    float spark=Ramp((lead-j*.035f-.048f)*8)*(1-rush);
                    if(spark>0)Bolt(p,next,.013f,.86f*spark,123+j*57,false);
                }
                for(int z=0;z<=32;z++)
                {
                    float u=progress*z/32;
                    path[z]=centre+offset*(1-u)+side*(Sin(u*PI)*(1+.31f*Sin(u*19+j)));
                    if(z==32)tip=path[z];
                }
                float trace=born*(1-Ramp(after*1.92f));
                Stroke(33,.068f,Alpha(hue,.36f*trace),Alpha(Gold,.83f*trace),.83f);
                Stroke(33,.028f,Alpha(light,.65f*trace),Alpha(Pearl,trace),.58f);
                if(after<.24f)
                {
                    float f=1-Ramp(after/.24f);
                    SpiritBlade(2,tip,tip-(centre+offset),blade*f,born*f);
                    Glint(tip,.13f*born*f,light);
                }
            }
            layer=front;
            if(after>0)Glow(centre,1.64f,.87f,Alpha(Pearl,1-Ramp(after*4.6f)));
        }


        private void GuardArt(bool swords,Vector2 root,int frame,float open)
        {
            layer=back;
            if(!swords)
            {
                SchoolFrame(94,frame,root+Up*.33f,Right,4.68f,4.68f);
                // Preserve the red feathers against a cool, moving rim.
                for(int i=0;i<=48;i++)path[i]=root+Oval(i*Tau/48,1.48f*open,.43f);
                Stroke(49,.036f,Alpha(Rgb(0x3695fb),.73f),Rgb(0xb7f4ff));
            }
            else SchoolFrame(90,frame,root,Right,4.31f,4.31f);
            for(int j=0;j<6;j++)
            {
                float a=age*2.02f+Tau*j/6;
                float ring=(swords?1.43f:1.69f)*open;
                Vector2 tip=root+Oval(a,ring,.46f)+Up*(.16f+.115f*Sin(4*age+j));
                bool near=Sin(a)<0;
                layer=near?front:back;
                // Pull the near hilts apart and soften a passing blade in front of the face.
                float f=near?.14f+.86f*Ramp(Abs(tip.x-root.x)/.56f):1;
                Vector2 up=new Vector2((near?.115f:-.09f)*Cos(a),1).normalized;
                float len=((swords?1.64f:1.38f)+.13f*Cos(a*2))*open;
                SpiritBlade(1,tip,-up,len,f);
                Glint(tip+up*(len*.73f),.109f*f,light);
            }
            layer=front;
        }

        private void PhoenixWake()
        {
            for(int j=0;j<14;j++)
            {
                float u=(dt+.19f-.14f*Hash(j+117))/.55f;
                if(u<=0||u>=1)continue;
                float side=(j%2==0?-1:1), h=Hash(j);
                Vector2 p=at+Right*(side*(1.29f+h+u*.56f))+
                    Up*(2.41f-.89f*h-1.67f*u*u+.15f*Sin(u*7+j));
                Vector2 d=new Vector2(side*(.11f+.49f*u),1-u*2.27f);
                Gem(p,d*.29f,.09f,Alpha(hue,.29f),Gold);
                Glow(p,.32f,.28f,Alpha(hue,.42f*Sin(PI*u)));
            }
        }

        private void CraneTrail()
        {
            float t=Clamp01(age/Max(.001f,age-dt));
            layer=back;
            for(int i=0;i<14;i++)
            {
                float u=i/13f, f=t*u;
                path[i]=Vector2.Lerp(foot,at,Ramp(f))+Up*(1.56f+1.14f*Sin(f*PI)-.4f*(1-u));
                if(i%3==0)Gem(path[i],Dir(2.13f*i+age)*.13f,.042f,Alpha(hue,.19f),Pearl);
            }
            Stroke(14,.048f,Alpha(hue,.44f),light,1,true);
            layer=front;
        }

        private void Talons(float angle,float elapsed,int count)
        {
            Vector2 d=Dir(angle),normal=Normal(d);
            for(int j=0;j<count;j++)
            {
                float t=(elapsed+.042f-j*.016f)/.26f;
                if(t<=0||t>=1)continue;
                Vector2 pivot=toward+normal*((j-(count-1)*.5f)*.19f);
                for(int i=0;i<=12;i++)
                {
                    float u=Clamp01(t*2.27f-1+i/12f);
                    path[i]=pivot+d*((u-.5f)*2.66f)+normal*(Sin(PI*u)*.29f);
                }
                float fade=1-Ramp(t);
                Stroke(13,.063f,Alpha(hue,fade*.75f),Alpha(Pearl,fade),1);
                Glint(path[12],.18f*fade);
            }
        }

        private void Roar()
        {
            for(int j=0;j<3;j++)
            {
                float t=(dt-.071f*j)/.32f;
                if(t<=0||t>=1)continue;
                Vector2 p=at+Up*(1.5f-.81f*t);
                float r=.42f+2.67f*Ease(t);
                Arc(p,r,.51f,.24f+2*t,4.24f,.046f,1-t);
                Arc(p,r*.93f,.51f,4.63f+2*t,1.51f,.027f,1-t);
            }
        }

    }
}
