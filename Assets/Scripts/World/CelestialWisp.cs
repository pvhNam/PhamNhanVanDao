using UnityEngine;

namespace PhamNhanVanDao.World
{
    // Adapted from PixelFX's Wisp, src/fx/critters/wisp.js (MIT).
    // A 3.2 s figure eight, with old positions sampled along the path.
    // The source is attached to the animated bone instead of a fixed canvas.
    internal sealed class CelestialWisp
    {
        const float Period=3.2f;
        readonly Transform socket;
        readonly SpriteRenderer[] motes=new SpriteRenderer[32];
        readonly Color flame;
        readonly float radius;
        readonly Transform parent;
        bool active=true;
        public CelestialWisp(Transform parent,Transform socket,float radius,Color flame)
        {
            this.socket=socket;
            this.parent=new GameObject("Linh quang").transform;
            this.parent.SetParent(parent,false);
            this.radius=radius;
            this.flame=flame;
            for(int j=0;j<motes.Length;j++)
            {
                var s=new GameObject("Hạt sáng").AddComponent<SpriteRenderer>();
                s.transform.SetParent(this.parent,false);
                s.sprite=AmbienceSprites.SoftDot;
                s.sortingOrder=j==0?12:11;
                motes[j]=s;
            }
        }

        Vector3 Path(float t)
        {
            float a=t*(2*Mathf.PI/Period);
            return radius*new Vector3(Mathf.Sin(a),.29f*Mathf.Sin(2*a),-.2f);
        }

        public void Update(float time,bool show)
        {
            if(active!=show){active=show;parent.gameObject.SetActive(show);}
            if(!active) return;
            parent.position=socket.position;
            for(int i=0;i<motes.Length;i++)
            {
                var s=motes[i];
                float life=.3f+.3f*Mathf.Repeat(.618f*i,1);
                float p=i<2?0:Mathf.Repeat(time/life+i*.43f,1);
                float age=life*p;
                float decay=1-p;
                var offset=new Vector3(.23f*Mathf.Cos(i*31),.45f+age*.58f+.19f*Mathf.Sin(i*17),0)*age;
                s.transform.localPosition=Path(time-age)+radius*offset;
                float size=i==0?.19f:i==1?.81f:decay*(.054f+.095f*(i%4)/3);
                s.transform.localScale=Vector3.one*(size*radius);
                Color color=i==0?Color.white:Color.Lerp(flame,Color.white,.48f*decay*decay);
                color.a=i==1?.55f:decay;
                s.color=color;
            }
        }
    }
}

