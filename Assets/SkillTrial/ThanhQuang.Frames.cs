using UnityEngine;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.SkillTrial
{
    internal sealed partial class ThanhQuang
    {
        // Tools/PixelThanhQuang.mjs and PixelPhong.mjs. One sheet, one submission on each side
        // of the actors, no Sprite or GameObject allocations during a cast.
        private const float AtlasSize=8192;
        private enum StrokeArt { Lightning, Fault, Fire, Crescent, Spark, Storm, Tide, Lotus, Wing, Dust, Sword }

        // Positions use a right-handed plane. Atlas cells start at the top left.
        private void Paint(StrokeArt type,float phase,Vector2 pos,Vector2 right,float width,float height,Color tint)
        {
            if(phase<0 || phase>1 || tint.a*opacity<.004f || Abs(width)<.005f || Abs(height)<.005f)return;
            int frame=Min(15,FloorToInt(phase*16));
            int x=frame*128, y=640+(int)type*128;
            TileUV(x,y,128,pos,right,width,height,tint);
        }

        private void TileUV(int x,int y,int size,Vector2 pos,Vector2 right,float width,float height,Color tint)
        {
            float l=x/AtlasSize,r=(x+size)/AtlasSize;
            float top=1-y/AtlasSize,bottom=1-(y+size)/AtlasSize;
            Vector2 dx=right*(width*.5f),dy=Normal(right)*(height*.5f);
            var pen=layer.Pen;
            int k=pen.currentVertCount;
            tint.a*=opacity;
            layer.Vertex(pos-dx-dy,tint,new Vector2(l,bottom));
            layer.Vertex(pos-dx+dy,tint,new Vector2(l,top));
            layer.Vertex(pos+dx+dy,tint,new Vector2(r,top));
            layer.Vertex(pos+dx-dy,tint,new Vector2(r,bottom));
            pen.AddTriangle(k,k+1,k+2);pen.AddTriangle(k,k+2,k+3);
        }

        private void Cloud(Vector2 p,float radius,float fade)
        {
            layer=back;
            Glow(p,radius*1.31f,radius*.72f,Alpha(Night,.82f*fade));
            Paint(StrokeArt.Storm,Repeat(age*.73f,1),p,Right,radius*2.18f,radius*1.13f,Alpha(Pearl,fade));
            layer=front;
        }

        private void WaterBreak(Vector2 p,float t,float r)
        {
            Paint(StrokeArt.Tide,t,p+Up*(r*.206f),Right,r,r,Alpha(Pearl,.88f));
        }

        private void Thunderfall(Vector2 p,float t,float height,float energy,int seed)
        {
            if(t<0 || t>=1)return;
            float flash=(1-t)*(1-t)*energy;
            Paint(StrokeArt.Lightning,t,p+Up*(height*.236f),Right,.73f*height,height,Alpha(Color.white,energy));
            Glow(p+Up*.42f,height*.55f,height*.54f,Alpha(hue,flash*.81f));
            Bolt(p+Up*(height*1.12f),p,.085f,flash,salt+seed*13+FloorToInt(age*22));
            Arc(p,height*.46f*Ease(t*1.4f),.46f,0,Tau,.044f,flash);
        }

        private static Vector2 Curve(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float u)
        {
            float v=1-u;
            return a*(v*v*v)+b*(3*u*v*v)+c*(3*v*u*u)+d*(u*u*u);
        }

        // Keep the jaw and antlers rigid on the head bone. Each successive
        // joint behind the shoulders follows an older tangent of the flight.
        private void DragonPose(Vector2 nose,Vector2 facing,float width,float side,float turn,int frame,float alpha)
        {
            float left=(frame%8)*256/AtlasSize;
            float top=1-(frame/8)*160/AtlasSize;
            Vector2 edge=nose+facing*(width*.078f);
            Vector2 tangent=facing;
            Color tint=Alpha(Color.white,opacity*alpha);
            const int joints=16;
            const float step=.64f/joints;
            var pen=layer.Pen;
            for(int j=-1;j<=joints;j++)
            {
                float u=j<0?1:.64f-j*step;
                if(j==0)edge-=facing*(width*.36f);
                if(j>0)
                {
                    float bend=turn*j/joints;
                    var next=facing*Cos(bend)+Normal(facing)*Sin(bend);
                    edge-=(tangent+next)*(.5f*width*step);
                    tangent=next;
                }
                Vector2 v=Normal(tangent)*(width*.3125f*side);
                float x=left+u*256/AtlasSize;
                int k=pen.currentVertCount;
                layer.Vertex(edge+v,tint,new Vector2(x,top));
                layer.Vertex(edge-v,tint,new Vector2(x,top-160/AtlasSize));
                if(j<0)continue;
                pen.AddTriangle(k-2,k-1,k);
                pen.AddTriangle(k,k-1,k+1);
            }
        }

        // The nose reaches the exact contact point even on a banked dive.
        private void Soar(Vector2 start,Vector2 c1,Vector2 c2,Vector2 end,
            float u,float side,float size,float alpha,int index)
        {
            if(u<=0 || u>=1)return;
            float stride=u+.078f*Sin(u*Tau);
            Vector2 nose=Curve(start,c1,c2,end,stride);
            Vector2 facing=(Curve(start,c1,c2,end,stride+.02f)-Curve(start,c1,c2,end,stride-.02f)).normalized;
            float fade=Ramp(u*9)*alpha;
            float width=size*(.14f+.86f*Ease(u*2.15f));
            Vector2 body=nose-facing*(width*.422f);
            Glow(body,width*.65f,width*.34f,Alpha(hue,.6f*fade));
            // The trail traces past positions of the head. It terminates inside
            // the mane, never over the creature's eye or snout.
            for(int k=0;k<=16;k++)
                path[k]=Curve(start,c1,c2,end,Max(0,stride-.43f+k*.025f));
            Stroke(17,width*.048f,Alpha(hue,.61f*fade),Alpha(light,.82f*fade),.94f,true);
            Vector2 past=path[7]-path[0];
            float turn=Clamp(Vector2.SignedAngle(facing,past)*Deg2Rad,-1.16f,1.16f);
            int frame=FloorToInt(Repeat(.97f*u+index*.19f,1)*32);
            DragonPose(nose,facing,width,side,turn,Min(31,frame),fade);
        }

        private void DragonStorm(float radius)
        {
            float phase=age/span;
            Vector2 pool=at;
            float fit=Clamp(RoomAbove(pool)/6.98f,.48f,1);
            float darkness=Ramp(phase*6)*(1-Ramp((phase-.69f)/.3f));
            layer=back;
            Glow(pool+Up,19,12,Alpha(Night,darkness*.84f));
            Cloud(pool,radius*1.08f,darkness*.8f);
            float offset=Clamp(Abs(at.x-caster.x)*.81f,1.1f,3.67f);
            Vector2 origin=pool-Right*(Side*offset);
            if(phase<.28f)WaterBreak(origin,phase/.28f,2.6f);
            // The first white dragon breaks the surface alone. Nine more
            // alternate flanks, dive into separate sectors and ignite on contact.
            for(int i=9;i>=0;i--)
            {
                bool lead=i==0;
                float side=(lead || i%2==1?1:-1)*Side;
                float start=lead?.026f:.225f+.06f*(i-1);
                float duration=lead?.566f:i<3?.329f:.217f;
                float u=(phase-start)/duration;
                if(u<=0)continue;
                int pair=(i-1)/2;
                float extent=radius*(.92f+.09f*Sin(pair*3.8f));
                Vector2 launch=lead?origin:pool+Right*side*(1.57f+.14f*pair);
                Vector2 land=lead?pool:pool+new Vector2(side*extent*Cos(pair*.69f-1.17f),
                    radius*.47f*Sin(pair*.69f-1.17f));
                float rise=(lead?4.69f:i<3?3.56f:2.46f+Hash(i+13)*1.46f)*fit;
                Vector2 lift=launch+new Vector2(side*(lead?-.87f:2.66f+pair*.09f),rise);
                Vector2 crest=land+new Vector2(side*(lead?1.58f:.13f+Hash(i)*.83f),rise);
                if(u<1)
                {
                    layer=front;
                    float size=lead?5.68f:i<3?3.31f:2.52f;
                    Soar(launch,lift,crest,land,u,lead?side:-side,size*fit,lead?1:.94f,i);
                }
                else
                {
                    float t=(phase-start-duration)/.177f;
                    if(t>=1)continue;
                    layer=lead?back:front;
                    Thunderfall(land,t,lead?5.4f:2.98f,lead?1:.84f,i);
                    WaterBreak(land,t,lead?3.12f:1.59f);
                    if(lead)
                    {
                        layer=front;
                        Paint(StrokeArt.Spark,t,land+Up*.55f,Right,4.27f,3.61f,Alpha(light,.77f));
                    }
                }
            }
            layer=front;
        }

        private void Dragons(float r,float height,int count,bool attack=false)
        {
            float phase=age/span;
            float fit=Clamp(RoomAbove(at)/(height*1.8f+.8f),.54f,1);
            height*=fit;
            for(int i=0;i<count;i++)
            {
                float side=i==0?Side:-Side;
                float u=attack?age/Max(.05f,age-dt):(phase-i*.125f)/.81f;
                var start=attack?source:at-Right*(r*side);
                var end=attack?toward:at+Right*(r*side);
                var lift=start+new Vector2((attack?.64f:-.88f)*side,(attack?1.19f:1.49f)*height);
                var crest=end+new Vector2((attack?-.74f:1.4f)*side,1.27f*height);
                layer=attack || i==0 && u<.76f?front:back;
                Soar(start,lift,crest,end,u,side,1.53f*fit+height*.93f,1,i);
                WaterBreak(start,u*3.8f,r+1.3f);
                WaterBreak(end,(u-1)*4,r+1.8f);
            }
            layer=front;
        }

        // Local contrast and an outward pressure wave at the strong beats.
        // These affect only the picture, never simulation speed or damage.
        internal static float Force(string id) => id switch
        {
            "CP14-1" or "CP23-2" or "CP45-2" or "CP49-2" => 1,
            "CP17-2" or "CP29-2" or "CP30-2" or "CP35-2" or "CP47-2" => .77f,
            "CP10-2" or "CP14-2" or "CP25-1" or "CP42-2" or "CP43-2" => .53f,
            _ => 0
        };

        internal static Vector2 Recoil(string id,float time,float length,float impact)
        {
            if(id==EmperorId)return EmperorRecoil(time);
            float t=time-impact, power=Force(id);
            if(id=="CP23-1")
            {
                t=time-.592f*length;
                power=.84f;
            }
            if(power<=0 || t<0 || t>.29f)return Vector2.zero;
            return new Vector2(.087f*Sin(98*t+1),.153f*Cos(81*t))*(power*Exp(-12*t));
        }

        private void Pressure(float weight,float t,float r)
        {
            if(weight<=0 || t<-.38f || t>.5f)return;
            layer=back;
            float k=weight*Ramp((t+.38f)/.28f)*(1-Ramp((t-.03f)/.47f));
            Glow(at+Up,20,13,Alpha(Night,.65f*k));
            Glow(at+Up*1.2f,6.4f+r,5.3f,Alpha(Night,.83f*k));
            Glow(at,3.4f+r,1.78f,Alpha(Night,.67f*k));
            if(t>=0)
            {
                float w=(r+1)*2.4f;
                Paint(StrokeArt.Dust,t*2,at+Up*.17f,Right,w,.64f*w,Alpha(light,.71f*weight*(1-Ramp((t-.26f)/.21f))));
                Glow(at+Up*.46f,r*1.4f,2.6f,Alpha(light,.86f*k*(1-Ramp(t/.105f))));
            }
            layer=front;
        }
    }
}
