using PhamNhanVanDao.SkillTrial;
using UnityEngine;
using UnityEngine.UI;

namespace PhamNhanVanDao.World
{
    // Draw the projected mesh of the equipped relic, with its original UVs, in the canvas.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class BagIcon : MaskableGraphic
    {
        private Mesh model;
        private Texture2D skin;
        private string kind;
        public override Texture mainTexture => skin ? skin : Texture2D.whiteTexture;

        public void Show(string item)
        {
            kind = item;
            useLegacyMeshGeneration = false;
            raycastTarget = false;
            if (System.Array.IndexOf(Player.HeroBag.Models,item)>=0)
            {
                model = TrialRelics.LoadMesh(item);
                skin = Resources.Load<Texture2D>("SkillTrial/Relics/" + item);
            }
            SetAllDirty();
        }

        protected override void OnDestroy()
        {
            if (model) Destroy(model);
            base.OnDestroy();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            Vector2 pos = rect.center;
            float w = rect.width;
            if (model)
            {
                var xyz = model.vertices;
                var uv = model.uv;
                var tri = model.triangles;
                for (int i = 0; i < xyz.Length; ++i)
                {
                    float u = xyz[i].x * 1.64f, v = .5f - xyz[i].y;
                    vh.AddVert(pos + new Vector2(v+u,v-u) * (w*.87f), Color.white, uv[i]);
                }
                for (int i=0; i<tri.Length; i+=3) vh.AddTriangle(tri[i],tri[i+1],tri[i+2]);
                return;
            }

            Color amber = new Color32(239,173,82,255), cream = new Color32(255,238,185,255);
            Color jade = new Color32(67,214,180,255), teal = new Color32(14,122,122,255);
            void Shape(Color c, params Vector2[] points)
            {
                int start=vh.currentVertCount;
                foreach (var p in points) vh.AddVert(pos+p*(w/100),c,Vector2.zero);
                for(int j=2;j<points.Length;j++) vh.AddTriangle(start,start+j-1,start+j);
            }
            void Bar(Color c,float x,float y,float a,float b)
                => Shape(c,new(x,y),new(x+a,y),new(x+a,y+b),new(x,y+b));
            void Gem(float s)
            {
                Shape(jade,new(0,s),new(s*.7f,0),new(0,-s),new(-s*.7f,0));
                Shape(teal,new(0,-s),new(s*.7f,0),new(0,s*.32f),new(-s*.7f,0));
                Shape(cream,new(0,s),new(-s*.7f,0),new(0,s*.32f));
            }
            if (kind=="pill")
            {
                Bar(amber,-9,26,18,13);
                Bar(cream,-15,22,30,6);
                Shape(teal,new(-11,22),new(-29,-5),new(-22,-32),new(22,-32),new(29,-5),new(11,22));
                Shape(jade,new(-11,22),new(-29,-5),new(-15,-25),new(6,-22),new(11,22));
                Bar(amber,-14,14,28,5);
                Bar(amber,-22,-34,44,5);
                Shape(cream,new(0,10),new(12,-6),new(0,-21),new(-12,-6));
                Shape(amber,new(0,4),new(7,-6),new(0,-15),new(-7,-6));
                Bar(cream,-16,-7,3,10);
            }
            else if (kind=="jade") Gem(39);
            else if (kind=="herb")
            {
                // linh thảo: thân mảnh, ba lá hai màu, nụ vàng trên ngọn
                Color leaf = new Color32(126,205,96,255), vein = new Color32(46,128,74,255);
                void Leaf(Vector2 from, Vector2 tip, float width)
                {
                    Vector2 mid = (from + tip) * .5f, side = new Vector2(-(tip - from).y, (tip - from).x).normalized * width;
                    Shape(vein, from, mid + side, tip, mid - side);
                    Shape(leaf, from, mid + side, tip);
                }
                Shape(vein, new(-2,-36), new(3,-36), new(2,30), new(-1,30));
                Leaf(new(0,-18), new(-31,6), 10);
                Leaf(new(1,-6), new(31,16), 10);
                Leaf(new(0,6), new(-20,32), 8);
                Shape(amber, new(1,40), new(8,31), new(1,22), new(-6,31));
                Shape(cream, new(1,40), new(-6,31), new(1,31));
            }
            else if (kind=="stone")
            {
                // linh thạch: ba khối tinh thể lục giác mọc trên đá
                Color glow = new Color32(132,226,255,255), deep = new Color32(38,116,190,255);
                Color rock = new Color32(122,108,96,255);
                void Crystal(float x, float bottom, float top, float half)
                {
                    Shape(deep, new(x,top), new(x+half,top-half*1.3f), new(x+half,bottom), new(x,bottom-half*.6f),
                        new(x-half,bottom), new(x-half,top-half*1.3f));
                    Shape(glow, new(x,top), new(x,bottom-half*.6f), new(x-half,bottom), new(x-half,top-half*1.3f));
                }
                Crystal(-19, -24, 14, 9);
                Crystal(20, -24, 18, 9);
                Crystal(0, -26, 40, 12);
                Shape(rock, new(-38,-26), new(38,-26), new(30,-38), new(-30,-38));
            }
            else if (kind=="leap" || kind=="flight" || kind=="swift")
            {
                if(kind=="flight") {jade=new Color32(117,202,255,255);teal=new Color32(51,78,193,255);}
                if(kind=="swift") {jade=new Color32(255,119,90,255);teal=new Color32(185,52,55,255);}
                Bar(amber,-2,-35,4,70);
                Bar(cream,-7,27,14,6);
                for(int n=-1;n<=1;n++) Bar(jade,5*n-1,-39,3,14);
                Shape(amber,new(0,30),new(22,0),new(0,-30),new(-22,0));
                Gem(25);
            }
            else
            {
                Bar(cream,-27,-31,54,62);
                Bar(amber,-36,-36,72,7);
                Bar(amber,-36,29,72,7);
                for(int i=0;i<3;i++) Bar(teal,-18,17-i*9,34-i*6,3);
                Bar(new Color32(190,67,43,255),6,-21,13,13);
            }
        }
    }
}
