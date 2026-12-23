using PhamNhanVanDao.Core;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.UI
{
    // PixelFX, the player's spirit and the foreground details follow the same projected feet.
    [AddComponentMenu("")]
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed partial class CultivationEffects : MaskableGraphic
    {
        public override Texture mainTexture => Texture2D.whiteTexture;

        protected override void Awake()
        {
            useLegacyMeshGeneration = false;
            base.Awake();
        }
        private const float Turn = PI * 2;
        private static readonly Color Ivory = new Color32(255,245,199,255), Brass = new Color32(255,195,96,255);
        private static readonly Color Violet = new Color32(162,129,255,255), Ice = new Color32(169,221,255,255);
        private VertexHelper mesh;
        private Cultivation session;
        private Vector2 anchor, feet, heart;
        private float relativeHeight, unit, time;

        public void Show(Cultivation current,Vector2 position,float height)
        {
            session = current;
            anchor = position;
            relativeHeight = height;
            time = current.Elapsed;
            PrepareSky();
            PlayPixelEffects();
            PlaceSpirits();
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (session == null) return;
            mesh = vh;
            var c = session;
            bool storm = c.Phase == CultivationPhase.Thunder;
            bool channel = c.Phase == CultivationPhase.Channel;
            bool ascended = c.Phase == CultivationPhase.Success;
            float flow = channel ? c.TimeInPhase / Cultivation.ChannelSeconds : 0;
            float pressure = storm ? c.BoltProgress : 0;
            float flash = c.Flash * c.Flash * c.ImpactStrength;
            bool ritual = c.Path.Major && (channel || storm || ascended);
            Color element = RealmColor(c.Path.To);
            Color glow = ritual ? element : ascended ? Brass : CultivationScreen.Mint;
            Color sky = ritual ? Color.Lerp(new Color(.012f,.022f,.056f),element,storm ? .055f : .088f)
                : new Color(.012f,.057f,.092f);
            opacity = 1;
            var rect = rectTransform.rect;
            // CanvasScaler can resize after LateUpdate. Project into the final canvas, including on resize.
            feet = Rect.NormalizedToPoint(rect,anchor);
            unit = rect.height * relativeHeight / 166f;
            heart = feet + Vector2.up * (83*unit);
            float edge = rect.size.magnitude;
            float fade = SmoothStep(0,1,time*2.3f);
            // Clear window for the hero, deepening ink towards the horizon.
            if (!canopy || !canopy.enabled)
            {
                Band(heart,68*unit,215*unit,1,Alpha(sky,0),Alpha(sky,(storm ? .79f : .53f)*fade),72);
                Band(heart,215*unit,580,1,Alpha(sky,(storm ? .79f : .53f)*fade),Alpha(sky,(storm ? .94f : .83f)*fade),72);
                Band(heart,580,edge,1,Alpha(sky,(storm ? .94f : .83f)*fade),Alpha(sky,.96f*fade),72);
            }
            if (storm) StormFront(rect,pressure,flash,element);

            float radius = unit*(147 + 5*Sin(time*2.45f) + 12*c.Fill - flow*19 + 11*flash);
            if (ritual)
            {
                opacity = Unfold * (storm ? .59f + .19f*c.Strikes/c.Path.Bolts : 1);
                DrawRealm(element);
                opacity = 1;
            }
            else
            {
                Band(heart,.48f*radius,radius,1,Alpha(glow,0),Alpha(glow,.14f),80);
                Band(heart,radius,1.53f*radius,1,Alpha(glow,.14f),Alpha(glow,0),80);
                if (!ascended) Motes(radius,channel,glow);
            }
            if (c.Manifesting) opacity=1-c.Rite.Panorama;
            FoldedRobe(c.Player.bag.robe);
            opacity=1;
            if (storm)
            {
                Thunder(rect,pressure,flash,element);
            }
            if (ascended && !c.Path.Major)
            {
                float t = Clamp01(c.TimeInPhase/c.ResultSeconds);
                float pulse = SmoothStep(0,1,t*1.9f);
                Ring(feet,(53+156*pulse)*unit,.23f,2,Alpha(element,1-pulse));
                int count=c.Path.NextStage;
                for(int i=0;i<count;i++)
                {
                    float a=PI*.5f+(i-(count-1)*.5f)*.28f;
                    float light=SmoothStep(0,1,(t-i*.04f)*7)*SmoothStep(0,1,(1-t)*4);
                    Vector2 at=heart+Point(a,(107+24*light)*unit);
                    Spark(at,(i==count-1?14:7)*unit*light,i==count-1?Ivory:element);
                }
            }
            mesh = null;
        }


        private void Motes(float r,bool surge,Color glow)
        {
            for (int i=0; i<97; i++)
            {
                float age = Repeat(time*(.19f+.24f*Noise(i)) + Noise(115+i),1);
                float a = Turn*Noise(31+i)+age*1.7f;
                float orbit = (surge ? 2.34f : 1.98f)-age*1.35f;
                Vector2 p = heart+Point(a,r*orbit);
                float k = Sin(age*PI);
                Color c=Alpha(i%3==0 ? Ivory : glow,k);
                if (i%5==0) Spark(p,3+4*k,c);
                else Streak(p,p+Point(a-.47f,(surge?26:11)*k),1+2*Noise(i+14),c);
            }
            for (int i=0;i<24;i++)
            {
                float x = (Noise(i+214)-.5f)*2.2f;
                float y = Repeat(time*.27f+Noise(i+170),1);
                Vector2 p = feet+new Vector2(r*x,r*y*1.5f);
                if (Abs(x) < .35f) continue;
                Streak(p,p+Vector2.up*(12+Noise(i)*47),1.4f,Alpha(glow,.42f*Sin(y*PI)));
            }
        }


        // Pixel folds, from the middle seam out to each knee. Keep the equipped robe colour.
        private static readonly string[] Folds =
        {
            "        ##        ###",
            "       #oo#      #occ#",
            "      #occo#    #chcco#",
            "    g#occccogggochccoo#",
            "  chgocchhccccchcccooo#",
            "  ccggooccccoooococggo#",
            "cccoogggooooogggooogo#",
            "hcoco#oogggggccggggc#",
            "gcggo#dbbooocccccco#",
            "ggggo#dbbbboooooo##",
            "ccoogodbdddbbbb##",
            "ccggodbddddd###",
            "ggooddddd###",
            "oo#######",
            "##"
        };
        private void FoldedRobe(int robe)
        {
            Color cloth = robe switch
            {
                1 => new Color32(194,42,27,255), 2 => new Color32(17,145,95,255),
                3 => new Color32(145,72,202,255), 4 => new Color32(209,216,219,255),
                _ => new Color32(37,79,132,255)
            };
            Color shadow = new Color32(14,15,27,255);
            float px = unit*2.1f;
            for (int i=0;i<Folds.Length;i++)
            {
                string row = Folds[i];
                for (int from=0; from<row.Length;)
                {
                    char c=row[from];
                    int to=from+1;
                    while(to<row.Length && row[to]==c) to++;
                    if (c!=' ')
                    {
                        Color tint = c switch
                        {
                            'c'=>cloth, 'o'=>Color.Lerp(shadow,cloth,.52f), 'g'=>Brass,
                            'h'=>Color.Lerp(cloth,Color.white,.25f), 'b'=>new Color32(54,57,85,255),
                            'd'=>new Color32(29,27,47,255), _=>shadow
                        };
                        for(int side=-1;side<=1;side+=2)
                        {
                            Vector2 p=feet+new Vector2(from*side,16-i)*px;
                            Vector2 q=feet+new Vector2(to*side,16-i)*px;
                            Quad(p,q,q-Vector2.up*px,p-Vector2.up*px,tint,tint,tint,tint);
                        }
                    }
                    from=to;
                }
            }
        }


        private static float Noise(int i) => Repeat(Sin(i*42.131f+13.4f)*7919,1);
        private static Color Alpha(Color c,float a) { c.a = a; return c; }
        private static Vector2 Point(float a,float r,float aspect=1) => new(Cos(a)*r,Sin(a)*r*aspect);
        private void Spark(Vector2 p,float r,Color tint)
        {
            Quad(p+Vector2.up*r,p+Vector2.left*r*.48f,p-Vector2.up*r,p+Vector2.right*r*.48f,tint,tint,tint,tint);
            Streak(p-Vector2.right*r,p+Vector2.right*r,1.6f,tint);
        }
        private void Ring(Vector2 p,float radius,float aspect,float width,Color tint) =>
            Band(p,radius-width,radius,aspect,tint,tint,100);

        private void Band(Vector2 p,float inner,float outer,float aspect,Color inside,Color outside,int segments)
        {
            Vector2 prev = Vector2.right;
            for (int i=1; i<=segments; i++)
            {
                Vector2 dir=Point(Turn*i/segments,1,aspect);
                Quad(p+prev*inner,p+dir*inner,p+dir*outer,p+prev*outer,inside,inside,outside,outside);
                prev=dir;
            }
        }
        private void Streak(Vector2 p,Vector2 q,float width,Color tint)
        {
            Vector2 offset = Vector2.Perpendicular(q-p).normalized*(width*.5f);
            Quad(p-offset,p+offset,q+offset,q-offset,tint,tint,tint,tint);
        }

        private void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color ca,Color cb,Color cc,Color cd)
        {
            int start=mesh.currentVertCount;
            ca.a *= opacity;
            cb.a *= opacity;
            cc.a *= opacity;
            cd.a *= opacity;
            mesh.AddVert(a,ca,Vector2.zero);
            mesh.AddVert(b,cb,Vector2.zero);
            mesh.AddVert(c,cc,Vector2.zero);
            mesh.AddVert(d,cd,Vector2.zero);
            mesh.AddTriangle(start,start+1,start+2);
            mesh.AddTriangle(start,start+2,start+3);
        }
    }
}
