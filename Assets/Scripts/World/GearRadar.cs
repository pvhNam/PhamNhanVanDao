using UnityEngine;
using UnityEngine.UI;
namespace PhamNhanVanDao.World
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class GearRadar : MaskableGraphic
    {
        private readonly float[] amounts=new float[6];
        public void Show(TreasureStats sum,Color c)
        {
            raycastTarget=false;
            amounts[0]=sum.Power/30f; amounts[1]=sum.Guard/16f; amounts[2]=sum.Focus/17f;
            amounts[3]=sum.Run/22f; amounts[4]=sum.Flight/28f; amounts[5]=sum.Reach/30f;
            color=c;
            useLegacyMeshGeneration=false;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Vector2 centre=rectTransform.rect.center;
            Vector2 P(int i,float size)
            {
                float a=i*Mathf.PI/3;
                return centre+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*size*rectTransform.rect.width*.47f;
            }
            void Tri(Vector2 a,Vector2 b,Vector2 c,Color col)
            {
                int n=vh.currentVertCount;
                vh.AddVert(a,col,Vector2.zero);vh.AddVert(b,col,Vector2.zero);vh.AddVert(c,col,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2);
            }
            void Line(Vector2 a,Vector2 b,Color c,float size)
            {
                Vector2 v=Vector2.Perpendicular(b-a).normalized*size;
                Tri(a+v,a-v,b+v,c);Tri(a-v,b-v,b+v,c);
            }
            for(int i=0;i<6;i++)
            {
                int j=(i+1)%6;
                Color grid=new Color(.9f,.79f,.52f,.29f);
                for(int n=1;n<=4;n++) Line(P(i,n*.25f),P(j,n*.25f),grid,n==4?.84f:.46f);
                Line(centre,P(i,1),grid,.45f);
                Vector2 p=P(i,.16f+.84f*amounts[i]),q=P(j,.16f+.84f*amounts[j]);
                Color fill=color;fill.a=.34f;
                Tri(centre,p,q,fill);Line(p,q,color,.87f);
                Line(p+Vector2.up*3,p-Vector2.up*3,SectPeaks.Gold,2.6f);
            }
        }
    }
}
