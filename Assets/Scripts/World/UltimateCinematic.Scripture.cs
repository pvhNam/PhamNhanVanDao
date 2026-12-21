using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.SkillTrial
{
    internal sealed partial class UltimateCinematic
    {
        private CanvasGroup invocation;
        private Image veil;
        private RawImage firmament, wheel, master, hands, sutra, gleam, calligraphy;
        private readonly RawImage[] slips=new RawImage[16];
        private Text peak, technique;
        private RectTransform ribbon;

        private static RawImage Illustration(Transform parent, string label, Texture texture)
        {
            var image=Layer<RawImage>(parent,label);
            image.texture=texture;
            image.rectTransform.anchorMin=image.rectTransform.anchorMax=new Vector2(.5f,.5f);
            return image;
        }

        private static void Place(RawImage image,float x,float y,float w,float h,float degrees=0)
        {
            var r=image.rectTransform;
            r.anchoredPosition=new Vector2(x,y);
            r.sizeDelta=new Vector2(w,h);
            r.localRotation=Quaternion.Euler(0,0,degrees);
        }

        private void CreateInvocation()
        {
            veil=Layer<Image>(canvas,"Màn mực");
            var field=Layer<Image>(canvas,"Trận phong • Khai thiên thư");
            field.color=new Color(.008f,.025f,.085f);
            ribbon=field.rectTransform;
            ribbon.anchorMin=ribbon.anchorMax=new Vector2(.5f,.5f);
            ribbon.gameObject.AddComponent<RectMask2D>();
            invocation=ribbon.gameObject.AddComponent<CanvasGroup>();
            invocation.blocksRaycasts=false;
            firmament=Illustration(ribbon,"Tinh hải",Art("ScriptureSky"));
            firmament.color=new Color(.53f,.79f,.97f,.82f);
            var pages=Art("ScriptureWall");
            for(int j=0;j<slips.Length;j++)
            {
                var slip=slips[j]=Illustration(ribbon,"Thiên tự",pages);
                slip.uvRect=TrialVisuals.Tile(15-j,new Vector2Int(4,4));
                slip.color=new Color(.36f,.82f,.99f,.24f);
            }
            wheel=Illustration(ribbon,"Tiên thiên bát quái",Art("ScriptureWheel"));
            master=Illustration(ribbon,"Đệ tử kết ấn",face.texture);
            hands=Illustration(ribbon,"Thủ quyết",Art("ScriptureMudra"));
            calligraphy=Illustration(ribbon,"Vòng mực",Art("ScriptureSumi"));
            sutra=Illustration(ribbon,"Bát Môn Thiên Thư",Art(HeavenScroll.Roll));
            gleam=Illustration(ribbon,"Điểm nhãn",Art("ScriptureSpark"));
            peak=Caption(ribbon,"Phong",50,1520);
            peak.rectTransform.localScale=Vector3.one*.5f;
            peak.text="T R Ậ N   P H O N G     ·     T U Y Ệ T   K Ỹ";
            peak.color=new Color(.64f,1,.97f);
            technique=Caption(ribbon,"Chiêu cuối",122,1672);
            technique.text="BẾ MÔN HOÁN THẾ";
            for(int sign=-1;sign<=1;sign+=2)
            {
                var rule=Illustration(ribbon,"Viền vàng",Texture2D.whiteTexture);
                rule.color=Amber;
                rule.rectTransform.anchorMin=new Vector2(0,sign>0?1:0);
                rule.rectTransform.anchorMax=new Vector2(1,sign>0?1:0);
                rule.rectTransform.anchoredPosition=new Vector2(0,-sign*4);
                rule.rectTransform.sizeDelta=new Vector2(0,3);
            }
        }

        private void CloseInvocation()
        {
            if(!invocation || !invocation.gameObject.activeSelf) return;
            invocation.gameObject.SetActive(false);
            veil.enabled=false;
        }

        // The book springs out of the hand seal, with the close-up framed on
        // the same eyes as the inventory. Keep character proportions on wide screens.
        private void Invocation(float t)
        {
            if(!invocation) CreateInvocation();
            if(!invocation.gameObject.activeSelf) invocation.gameObject.SetActive(true);
            float enter=SmoothStep(0,1,t/.16f);
            float exit=SmoothStep(0,1,(t-.81f)/.19f);
            float focus=SmoothStep(0,1,t/.71f);
            float spark=Exp(-Abs(t-.48f)*20);
            float scale=Min(canvas.rect.width/1440,canvas.rect.height/810);
            float width=Max(canvas.rect.width/scale,1440);
            float height=compact?442:510;
            float travel=1-enter-exit;
            veil.enabled=true;
            veil.color=new Color(.005f,.013f,.054f,.86f*enter*(1-exit));
            ribbon.localScale=Vector3.one*scale;
            ribbon.sizeDelta=new Vector2(width,Max(1,height*enter*(1-exit)));
            invocation.alpha=Min(1,enter*2)*(1-exit);
            Place(firmament,0,8+37*focus,width,width*.5625f);
            for(int j=0;j<slips.Length;j++)
            {
                float wave=j*2.39f+3.8f*t;
                Place(slips[j],(j-7.5f)*99-51*travel,83*Sin(wave),92,740,4);
            }
            float x=320+465*travel-31*focus;
            float size=455+263*focus+69*spark;
            Place(wheel,x,0,size,size,-122*focus-18*t);
            float zoom=.61f+.16f*focus+.058f*spark;
            Place(master,x,73-222*zoom,1060*zoom,1484*zoom);
            float gather=SmoothStep(0,1,t/.5f);
            Place(hands,x,-201+72*gather,418,259);
            hands.uvRect=TrialVisuals.Tile(Clamp((int)(25*t),0,24),Grid);
            float left=-346-375*travel;
            float open=SmoothStep(0,1,(t-.18f)/.37f);
            Place(calligraphy,left,-28,638,638,63*t);
            calligraphy.uvRect=TrialVisuals.Tile(Clamp((int)(25*t),0,24),Grid);
            calligraphy.color=new Color(.31f,.96f,.99f,.62f);
            Place(sutra,left,-89+18*Sin(PI*t),Max(2,385*open),186,4*Cos(7*t));
            sutra.uvRect=TrialVisuals.Tile(Clamp((int)(16*t),0,15),new Vector2Int(4,4));
            float glint=40+205*spark;
            Place(gleam,x,-26,glint,glint,-137*t);
            peak.rectTransform.anchoredPosition=new Vector2(left,158);
            technique.rectTransform.anchoredPosition=new Vector2(left-110*(1-enter),86);
            technique.rectTransform.localScale=Vector3.one*(.5f+.025f*spark);
            technique.color=Color.Lerp(new Color(1,.87f,.49f),Color.white,spark);
        }
    }
}
