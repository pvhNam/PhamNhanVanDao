using UnityEngine;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.SkillTrial
{
    internal sealed partial class ThanhQuang
    {
        // Launch a tapered ribbon with a tangible travelling tip. Release all
        // motion from a world anchor, never from a screen-space particle emitter.
        private void SilkTrail(Vector2 a,Vector2 b,float bend,float height,float progress,
            float width,float fade,int blade=-1)
        {
            if(progress<=0 || fade<.002f)return;
            Vector2 d=b-a;
            Vector2 v=Normal(d.normalized)*bend;
            Vector2 p=a+d*.31f+v+Up*height;
            Vector2 q=a+d*.68f+v*.74f-Up*(.31f*height);
            for(int j=0;j<=22;j++)
            {
                float u=progress*(.19f+.81f*j/22);
                path[j]=Curve(a,p,q,b,u);
            }
            Stroke(23,width,Alpha(hue,.72f*fade),Alpha(light,fade),1,true);
            Stroke(23,width*.24f,Alpha(light,.67f*fade),Alpha(Pearl,fade),.92f,true);
            var tip=path[22];
            Vector2 along=(tip-path[21]).normalized;
            if(blade>=0)SpiritBlade(blade,tip,along,.72f+4*width,fade);
            else Gem(tip,along*width*4.6f,width*1.21f,Alpha(hue,fade),Alpha(Pearl,fade));
        }

        private void Bamboo(int count,float spread,float lift,bool reverse=false)
        {
            float f=1-Ramp(after*2.37f);
            if(f<=0)return;
            layer=back;
            for(int i=0;i<count;i++)
            {
                float v=i/(count-1f)-.5f;
                float u=Ramp((load-.17f*Abs(v))/(1-.17f*Abs(v)));
                var end=toward+Normal(axis)*v*spread;
                Vector2 start=source-axis*.34f+Up*.2f;
                SilkTrail(start,end,v*lift,lift*(reverse?-1:1)*(.3f+.7f*Abs(v)),u,
                    .038f+.022f*(1-Abs(v)*2),f,-1);
            }
            layer=front;
            // Fragments spin free at the leading edge, not the caster's feet.
            for(int i=0;i<count*3;i++)
            {
                float k=Clamp01(after*1.34f-.23f*Hash(i));
                if(k<=0||k>=1)continue;
                float side=Hash(i+salt)-.5f;
                var center=toward+(axis*(reverse?-1:1)*(1+Hash(i*35))+Normal(axis)*(side*spread*1.47f))*Ease(k);
                float roll=i*2.4f+age*9;
                var p=center+Up*(Sin(PI*k)*lift*.62f-.44f*k);
                Gem(p,Dir(roll)*(.073f+.111f*(1-k)),.047f*Abs(Cos(roll)),hue,light);
            }
        }

        // Leaves, elixir droplets and wisps spiral upward from an ellipse or
        // condense into the palm. Size and depth follow the helix.
        private void Currents(int count,float width,float height,float spin,bool inward=false)
        {
            float phase=age/span;
            float power=Ramp(phase*7)*(1-Ramp((phase-.62f)/.38f));
            height=Min(height,RoomAbove(at)*.94f);
            for(int j=0;j<count;j++)
            {
                float a=Tau*j/count+phase*spin;
                float t=Clamp01(phase*1.19f-.16f*Hash(j+salt));
                if(inward)t=1-t;
                for(int z=0;z<=19;z++)
                {
                    float u=Clamp01(t+(inward?1:-1)*.46f*(1-z/19f));
                    float rad=width*(.12f+.88f*Sin(u*PI));
                    path[z]=at+Oval(a+spin*.77f*u,rad,.36f)+Up*(.14f+u*height);
                }
                var tip=path[19];
                float frontDepth=Sin(a+spin*.77f*t);
                layer=frontDepth<0&&Abs(tip.x-at.x)>.41f?front:back;
                float w=.035f+.013f*(1-frontDepth);
                Stroke(20,w,Alpha(hue,.52f*power),Alpha(light,power),.92f,true);
                Glint(tip,.161f*power,light);
            }
            layer=front;
        }

        private void Gates(int count,float radius,float height,bool dropping,float twist)
        {
            height=Min(RoomAbove(at)*.77f,height);
            for(int i=0;i<count;i++)
            {
                float a=i*Tau/count+twist*(load+after*.4f);
                float k=Ramp((load-.28f*Hash(i+salt))/.72f);
                float end=1-Ramp((after-.27f-.19f*Hash(71+i))*2.4f);
                Vector2 root=at+Oval(a,radius*(dropping?1:.37f+.63f*k));
                Vector2 crown=root+Up*(height*(dropping?1.21f-.54f*k:k));
                root+=Up*(dropping?(1-k)*height:0);
                layer=Sin(a)<0 && Abs(root.x-at.x)>.51f?front:back;
                float brightness=(.7f-.28f*Sin(a))*k*end;
                Vector2 margin=Right*(.3f*brightness);
                Quad(root-margin,crown-margin,crown+margin,root+margin,
                    Alpha(hue,.1f*brightness),Alpha(hue,.56f*brightness),
                    Alpha(light,.41f*brightness),Alpha(hue,.1f*brightness));
                Ray(root,crown,.04f,hue,brightness);
                Gem(crown,Up*.19f*brightness,.12f*brightness,Alpha(hue,end),Alpha(light,end));
                if(i%2==0)Glint(crown,brightness*.25f,Gold);
            }
            layer=front;
        }

        private void PhoenixFeathers()
        {
            var throat=at+Up*Min(2.53f,RoomAbove(at)*.64f);
            for(int j=0;j<14;j++)
            {
                float x=j/13f*2-1;
                var root=throat+Right*(1.83f*x)+Up*(1.03f*Abs(x));
                float u=Ramp((dt+.27f-.28f*Abs(x))/.37f);
                layer=x>0?back:front;
                SilkTrail(root,at+Oval(j*2.4f,.72f+Abs(x)*1.75f),
                    .76f*x,.88f,u,.062f,1-Ramp((u-.67f)*3.02f));
            }
            layer=back;
            if(dt>=0)Paint(StrokeArt.Fire,after,at+Up*.94f,Right,6.33f,3.96f,Alpha(Pearl,.78f));
            layer=front;
        }

        private void ShadowStep(int count,float spread,float spin,bool returnToStart)
        {
            float fade=1-Ramp(after*1.8f);
            Vector2 from=returnToStart?toward:source;
            Vector2 end=returnToStart?source:toward;
            if((end-from).sqrMagnitude<.11f)
                from-=axis*1.89f;
            for(int i=0;i<count;i++)
            {
                float v=i/(count-1f)-.5f;
                float t=Ramp((age/span-.14f*Hash(i+salt))*1.89f);
                layer=back;
                float h=spread*(.5f+Abs(v))*Sin(i*2.33f+spin);
                SilkTrail(from,end,v*spread,h,t,.066f,fade);
                Vector2 p=Vector2.Lerp(from,end,t)+Up*(Sin(t*PI)*h);
                Paint(StrokeArt.Crescent,age/span,p,axis,.96f+Abs(v),Sign(spin)*1.51f,Alpha(hue,fade*.69f));
            }
            layer=front;
        }

        private void SwordFan(int n,int kind,float spread,float bend)
        {
            for(int j=0;j<n;j++)
            {
                float v=j/(n-1f)-.5f;
                float delay=Abs(v)*.58f;
                float t=Ramp(((kind==1?flight:load)-delay)/(1-delay));
                layer=v<0?front:back;
                var begin=source-axis*(.86f+Abs(v))+Normal(axis)*v*spread;
                var finish=toward+Normal(axis)*(v*spread*.29f);
                SilkTrail(begin,finish,bend*v,bend*Abs(v),t,.035f,1-Ramp(after*2.96f),kind);
            }
            layer=front;
        }

        private void StoneWave(int count,float radius,float height,float delta)
        {
            if(dt<delta)return;
            float k=Clamp01((dt-delta)/.55f);
            if(k>=1)return;
            for(int j=0;j<count;j++)
            {
                float a=Tau*j/count;
                float rise=height*(.52f+.48f*Hash(j+salt))*Sin(PI*k);
                Vector2 p=at+Oval(a,radius*Ease(k),.47f);
                layer=Sin(a)>0?back:front;
                Vector2 peak=p+Up*rise+Oval(a,.41f*rise);
                Vector2 edge=Right*(rise*.14f);
                Quad(p-edge,peak-edge*.4f,peak,p,Coal,Gold,light,Night);
                Quad(p,peak,peak+edge*.46f,p+edge,Night,Gold,hue,Coal);
                if(j%2==0)Glint(peak,.14f*rise,Gold);
            }
            layer=front;
        }

        private void ElectricCoil(int count,float radius,float power)
        {
            layer=back;
            float strength=power*(1-Ramp(after*1.82f));
            if(strength>.01f)
            {
                for(int i=0;i<count;i++)
                {
                    float a=i*Tau/count+age*3.4f;
                    var end=at+Oval(a,radius*(1-.6f*load))+Up*(.75f+.71f*Cos(a));
                    Bolt(end,toward,.031f,strength,31*i+FloorToInt(age*18),i%2==0);
                    Glow(end,.3f,.31f,Alpha(light,strength));
                }
            }
            layer=front;
        }

        // Live hit confirmations only. These use the receiving actor's current
        // location and the contact clock, even on a delayed field pulse.
        private bool ImpactArt(string id,Vector2 p,float k)
        {
            float fade=1-k;
            switch(id)
            {
                case "CP03-1": case "CP03-2": case "CP06-1": case "CP06-2":
                case "CP11-1": case "CP11-2": case "CP13-2": case "CP15-1":
                case "CP39-1": case "CP44-2":
                    float angle=id switch
                    {
                        "CP03-1"=>.19f,"CP03-2"=>1.35f,"CP06-1"=>-.59f,"CP06-2"=>.92f,
                        "CP11-1"=>-.89f,"CP11-2"=>1.88f,"CP13-2"=>.58f,
                        "CP15-1"=>-.17f,"CP39-1"=>-.74f,_=>1.56f
                    };
                    int cuts=id=="CP13-2"?3:id is "CP39-1" or "CP44-2"?2:1;
                    for(int i=0;i<cuts;i++)
                    {
                        Vector2 dir=Dir(angle+i*(cuts==2?1.52f:.52f));
                        Vector2 reach=dir*(.47f+1.18f*Ease(k));
                        Ray(p-reach,p+reach,.095f*fade,hue);
                        Gem(p,reach,.043f*fade,Alpha(light,0),Pearl);
                    }
                    break;
                case "CP12-2":
                    for(int i=0;i<6;i++)
                    {
                        Vector2 d=Dir(i*Tau/6);
                        Gem(p+d*(.48f+.6f*k),d*.38f,.096f*fade,hue,light);
                    }
                    break;
                case EmperorId:
                    Brand(14,p+Up*(.61f+.24f*Ease(k)),Right,.42f,fade);
                    Glow(p,.78f,.57f,Alpha(Ember,.58f*fade));
                    for(int i=0;i<9;i++)
                    {
                        var d=Dir(i*Tau/9+.27f);
                        float spark=Sin(PI*k);
                        Gem(p+d*(.16f+.8f*Ease(k)),d*(.11f*spark),.026f*spark,Alpha(Cinder,0),Alpha(Silk,fade));
                    }
                    break;
                case "CP17-2": case "CP43-2":
                    Paint(StrokeArt.Fire,k,p,Right,2.55f,2.83f,Alpha(Pearl,.93f));
                    Glow(p,1.33f,1.13f,Alpha(Ember,.88f*fade));
                    break;
                case "CP26-2": case "CP29-1": case "CP10-2":
                    for(int i=0;i<3;i++)
                    {
                        var d=Dir(i*2.09f+.78f);
                        Bolt(p+d*.14f,p+d*(.49f+fade),.031f,fade,salt+i+FloorToInt(6*k),false);
                    }
                    break;
                case "CP33-1": case "CP33-2": case "CP35-2":
                    var rake=Dir(id=="CP33-1"?.87f:id=="CP33-2"?2.22f:1.41f);
                    for(int i=-1;i<=1;i++)
                    {
                        var scratch=p+Normal(rake)*(.214f*i);
                        Ray(scratch-rake*(.19f+.68f*Ease(k)),scratch+rake*.71f,.072f,hue);
                    }
                    break;
                case "CP42-2": case "CP47-2": case "CP49-2":
                    var ground=p-Up*.57f;
                    float r=.21f+(id=="CP49-2"?1.53f:.94f)*Ease(k);
                    Arc(ground,r,.48f,0,Tau,.075f,fade);
                    Shards(ground,id=="CP49-2"?16:8,r,1.71f,k);
                    break;
                case "CP28-1": case "CP28-2":
                    Arc(p,.51f+.39f*k,.82f,id=="CP28-1"?k*6:-k*7,4.51f,.101f);
                    break;
                default:return false;
            }
            Glint(p,.56f*fade,light);
            Shards(p,8,.9f,.82f,k);
            return true;
        }
    }
}
