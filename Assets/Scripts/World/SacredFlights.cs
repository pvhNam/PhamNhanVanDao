using UnityEngine;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.World
{
    // A route is independent of the player and continues during observation.
    internal sealed class SacredFlights
    {
        readonly Transform[] roots=new Transform[3];
        readonly Guardian[] rigs=new Guardian[3];
        readonly System.Collections.Generic.Dictionary<string,Material> palette=new();
        readonly CelestialWisp[] wisps=new CelestialWisp[3];
        readonly SpriteRenderer[] shadows=new SpriteRenderer[3];

        float clock;
        public int Watching { get; set; } = -1;
        private bool closeUp;
        private float zoom=1;
        public bool CloseUp { get=>closeUp; set {closeUp=value;Iris=false;zoom=1;} }
        public bool Iris { get; private set; }
        public void NextLens()
        {
            if(Watching==1 && CloseUp && !Iris) {Iris=true;zoom=1;}
            else CloseUp=!CloseUp;
        }

        public SacredFlights(Transform parent)
        {

            for(int i=0;i<3;i++)
            {
                var root=roots[i]=new GameObject(SacredBeast.All[i].Name).transform;
                root.SetParent(parent,false);
                rigs[i]=i switch{0=>new CloudQilin(root,palette),1=>new CloudDragon(root,palette),_=>new FireBird(root,palette)};
                wisps[i]=i switch {
                    0=>new CelestialWisp(parent,rigs[i].Bone("Neck"),1.45f,new Color(1,.85f,.35f)),
                    1=>new CelestialWisp(parent,rigs[i].Bone("Jaw"),3.25f,new Color(.36f,1,.96f)),
                    _=>new CelestialWisp(parent,rigs[i].Bone("Fan"),1.85f,new Color(1,.24f,.016f))
                };
                var shadow=shadows[i]=new GameObject("Bóng • "+root.name).AddComponent<SpriteRenderer>();
                shadow.transform.SetParent(parent,false);
                shadow.sprite=AmbienceSprites.SoftDot;
                shadow.sortingOrder=1;
                shadow.color=new Color(.036f,.044f,.10f,.41f);
            }
        }

        private static Vector3 Flight(int i,float t)
        {
            // x east, y north, z elevation. Western loop of the outer court,
            // wide orbit above the shrine and a second loop over the east.
            if(i==0)
            {
                float a=t*.203f-.28f;
                float takeoff=SmoothStep(0,1,InverseLerp(.80f,.18f,Cos(a)));
                return new Vector3(21*Sin(a)-3, -36-18*Cos(a), .11f+takeoff*(11.5f+1.1f*Sin(t*1.5f)));
            }
            if(i==1)
            {
                float a=t*.164f+.19f;
                return new Vector3(26*Sin(a),5-16*Cos(a),26.6f+2.6f*Sin(.5f*t+.8f));
            }
            float p=t*.254f+5.78f;
            return new Vector3(19+16*Sin(p),-20-13*Cos(p),13+2*Sin(t*.71f));
        }

        public void Advance(Vector3 hero)
        {
            clock+=Time.deltaTime;
            for(int i=0;i<3;i++)
            {
                Transform rig=roots[i];
                float scale=i==1?7.84f:i==0?3.26f:5.95f;
                Vector3 f=Flight(i,clock), v=(Flight(i,clock+.06f)-Flight(i,clock-.06f))/.12f;
                float yaw=-Atan2(v.y,v.x)*Rad2Deg;
                float bank=i==2?8+11*Sin(clock*.63f):i==1?7*Sin(clock*.7f):0;
                float pitch=i==0?Clamp(v.z*1.45f,-18,18):v.z*2;
                Vector3 pivot=TongMonView.ToView(f,f.z);
                rig.SetPositionAndRotation(pivot,TongMonView.GroundRotation*Quaternion.Euler(bank,yaw,pitch));
                rig.localScale=Vector3.one*scale;
                float lift=Clamp01((f.z-.14f)/3f);
                rigs[i].Visible(Watching<0||Watching==i);
                rigs[i].Pose(clock,clock*6.3f,lift);
                wisps[i].Update(clock+i*.6f,!Iris && (Watching<0||Watching==i));
                float ground=TongMonView.HeightAt(f);
                Vector3 foot=TongMonView.ToView(f,ground+.04f);
                float width=i==0?4.9f:i==1?41:7;
                var shadow=shadows[i];
                shadow.enabled=Watching<0||Watching==i;
                shadow.transform.SetPositionAndRotation(foot+Vector3.back*.075f,TongMonView.GroundRotation*Quaternion.Euler(0,yaw,0)*Quaternion.Euler(90,0,0));
                shadow.transform.localScale=new Vector3(width,width*.58f,1);
                shadow.color=new Color(.025f,.038f,.08f,Lerp(.46f,.16f,lift));
            }
            // Fade only the part of a passing guardian directly over the hero.
            foreach(var surface in palette.Values) surface.SetVector("_Hero",new Vector4(hero.x,hero.y+.42f,0,Watching<0?1:0));
        }

        public void Observe(Camera camera)
        {
            int i=Watching;
            float wheel=UnityEngine.InputSystem.Mouse.current?.scroll.ReadValue().y??0;
            if(wheel!=0) zoom=Clamp(zoom*Exp(-.115f*Sign(wheel)),Iris ? .68f : .54f,Iris ? 1.48f : 1.16f);
            if(Iris)
            {
                ((CloudDragon)rigs[i]).FrameIris(camera,clock,zoom);
                return;
            }
            Vector3 aim=roots[i].position;
            float size;
            if(i==1)
            {
                var dragon=(CloudDragon)rigs[i];
                if(CloseUp)
                {
                    Vector3 eye=dragon.Eye;
                    Vector3 nose=dragon.Nose;
                    aim=Vector3.Lerp(eye,nose,.31f*SmoothStep(0,1,InverseLerp(.2f,1,zoom)));
                    size=7.15f;
                }
                else size=Max(19,48/camera.aspect);
            }
            else
            {
                if(i==0)aim.y+=2.84f;
                size=CloseUp?4.52f:7.5f;
            }
            camera.orthographicSize=size*zoom;
            camera.transform.SetPositionAndRotation(new Vector3(aim.x,aim.y,-500),Quaternion.identity);
        }

        public void Dispose()
        {
            foreach(var surface in palette.Values) if(surface) Object.Destroy(surface);
            palette.Clear();
        }
    }
}
