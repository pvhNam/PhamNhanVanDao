using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.World
{
    internal sealed class CloudDragon : Guardian
    {
        static readonly string[] spine={"Hips","Spine1","Spine2","Spine3","Spine4","Spine5","Chest","Neck1","Neck2","Neck3","Neck4","Head"};
        static readonly string[] tail={"Tail1","Tail2","Tail3","Tail4","Tail5","Tail6","Tail7"};
        static readonly string[] feet={"Fore_Thigh_L","Fore_Thigh_R","Hind_Thigh_L","Hind_Thigh_R"};
        static readonly string[] shins={"Fore_Shin_L","Fore_Shin_R","Hind_Shin_L","Hind_Shin_R"};
        readonly Transform eye,other,head;
        readonly Vector3 gaze;
        public CloudDragon(Transform root, Dictionary<string,Material> palette) : base(root,"BachLong",palette)
        {
            head=Bone("Head");
            var a=Bone("GazeL");var b=Bone("GazeR");
            eye=a.position.z<b.position.z?a:b;
            other=eye==a?b:a;
            gaze=eye.localScale;
        }
        public Vector3 Eye=>Vector3.Lerp(eye.position,other.position,.5f);
        public Vector3 Nose=>Eye+(Eye-head.position)*.97f;
        public void FrameIris(Camera camera,float t,float zoom)
        {
            var lateral=(other.position-eye.position).normalized;
            var muzzle=(Eye-head.position).normalized;
            var up=Vector3.Cross(lateral,muzzle).normalized;
            var angle=Quaternion.LookRotation(lateral,up)*Quaternion.Euler(4+3*Sin(.83f*t),-13+5*Sin(t),2*Sin(t*.77f));
            var target=eye.position+muzzle*(.47f+.09f*Sin(.97f*t))-up*.30f;
            camera.orthographicSize=1.16f*zoom;
            camera.transform.SetPositionAndRotation(target-angle*Vector3.forward*3.35f,angle);
        }
        public override void Pose(float t,float phase,float lift)
        {
            // Successive joints bend by the difference in tangent angle, so
            // the curve runs from the head to the tail without winding up.
            float u=1.45f*t;
            for(int i=0;i<spine.Length;i++)
            {
                float p=u+i*.563f;
                float yaw=i==0?13*Sin(p):13*(Sin(p)-Sin(p-.563f));
                float bend=i==0?9*Cos(p):9*(Cos(p)-Cos(p-.563f));
                Turn(spine[i],bend+(i==11?-6+4*Sin(t*2.2f):0),yaw,2*Sin(p*.78f));
            }
            for(int i=0;i<tail.Length;i++)
            {
                float p=u-(i+1)*.563f;
                Turn(tail[i],11*(Cos(p)-Cos(p+.563f)),18*(Sin(p)-Sin(p+.563f)));
            }
            for(int i=0;i<4;i++)
            {
                Turn(feet[i],-34+14*Sin(t*1.96f+2*i),0,8*Cos(t+i));
                Turn(shins[i],18+10*Sin(t*1.96f+2*i-.71f));
            }
            Turn("Jaw",11+7*Cos(t*2.35f));
            float blink=SmoothStep(.035f,1,Clamp01(Abs(Repeat(t,5.8f)-2.42f)*8));
            eye.localScale=other.localScale=new Vector3(gaze.x,gaze.y*blink,gaze.z);
        }
    }

    internal sealed class CloudQilin : Guardian
    {
        static readonly string[] legs={"Leg0","Leg1","Leg2","Leg3"},knees={"Knee0","Knee1","Knee2","Knee3"},feet={"Foot0","Foot1","Foot2","Foot3"};
        public CloudQilin(Transform root,Dictionary<string,Material> palette) : base(root,"KyLan",palette){}
        public override void Pose(float t,float a,float lift)
        {

            Turn("Body",2*Sin(2*a)+lift*4,0,2.8f*Sin(a));
            Turn("Neck",-6*lift+4*Sin(a+.37f));
            Turn("Head",4*Cos(a)-4*lift,10*Sin(.84f*t));
            Turn("Jaw",19+3*Sin(t*2));
            for(int i=0;i<4;i++)
            {
                bool front=i<2;
                float p=a+(i==1||i==2?PI:0)+(front?0:.36f);
                float swing=Sin(p),tuck=Max(0,Cos(p));
                float thigh=swing*(17+9*lift)+(front?24:-14)*lift;
                float knee=(front?-1:1)*(36+18*lift)*tuck;
                Turn(legs[i],thigh);
                Turn(knees[i],knee);
                Turn(feet[i],-thigh-knee-19*tuck-20*lift);
            }
            Turn("Plume",-15-12*lift+8*Sin(3*t),16*Cos(t*2));
            Turn("PlumeEnd",-15+14*Sin(3*t-.86f),13*Cos(t*2-.86f));
        }
    }

    internal sealed class FireBird : Guardian
    {
        static readonly string[] wings={"Wing0","Wing1"},arms={"Elbow0","Elbow1"},tips={"Primaries0","Primaries1"};
        public FireBird(Transform root,Dictionary<string,Material> palette) : base(root,"PhuongHoang",palette){}
        public override void Pose(float t,float phase,float lift)
        {
            float flap=t*5.2f;
            float beat=.12f+.88f*SmoothStep(0,1,InverseLerp(-.56f,.14f,Sin(t*1.16f)));
            Turn("Body",7+3*Sin(t*1.81f));
            Turn("Head",16+6*Cos(flap-.86f)*beat,16*Sin(t*.92f));
            for(int j=0;j<2;j++)
            {
                int s=j==0?-1:1;
                Turn(wings[j],0,0,s*(8+beat*37*Sin(flap)));
                Turn(arms[j],0,7*s*Cos(flap)*beat,s*(7+beat*24*Sin(flap-1.28f)));
                Turn(tips[j],0,s*12*Sin(flap)*beat,s*(-9+beat*23*Sin(flap-2.13f)));
            }
            Turn("Train",-16+9*Sin(t*2.9f),7*Sin(2*t));
            Turn("Streamers",8*Sin(t*2.9f-.64f),8*Sin(2*t-.86f));
            Turn("Fan",12*Sin(t*2.9f-1.4f),11*Sin(2*t-1.69f));
        }
    }
}

