using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.SkillTrial
{
    // Read the live combat clocks. Nothing queued here can outlive a cancelled cast,
    // hold movement, or trigger a hit. The two scenes only differ in world projection.
    internal readonly struct UltimateSequence
    {
        public const string Lotus = "GoldLotus", Gale = "JadeGale";
        public const int Feet = 204, Grid = 5;
        public readonly bool Sword, Heaven, Summon, Scripture, Blood;
        public readonly float Age, Last;
        public UltimateSequence(bool sword, MountainForm mountain, bool palm, float castAge, TrialSkill scroll=null)
        {
            Sword = sword;
            Heaven = palm && mountain.Ultimate;
            Scripture = scroll?.id==HeavenScroll.Id;
            Blood = scroll?.id==CrimsonArts.Prison;
            Summon = !sword && !Scripture && !Blood && mountain.Opening;
            Age = Summon ? mountain.Age : castAge;
            Last = Blood ? scroll.contacts[^1] : Scripture ? scroll.contacts[2] : sword ? TrialRelics.Finish : MountainArt.Impact;
        }

        // Close the cut-in before the first sword is released. The ground animation
        // continues through release, and is deliberately absent from ordinary palms.
        public float Portrait => Blood ? Age/CrimsonArts.IntroEnd : Scripture ? Age/1.12f : Sword ? Age / (TrialRelics.Launch(0) - .12f) : Summon ? Age / 1.24f : 1;
        public float Rise => Sword ? Age / 1.8f : Summon ? Age / 1.66f : 1;
        public float Contact => Age - Last;
        private float Lead => Blood ? -.64f : Sword ? -.76f : -1.6f;
        public bool Finishing => (Blood || Scripture || Sword || Heaven) && Contact >= Lead && Contact < .54f;
        public bool Visible => Rise < 1 || Portrait < 1 || Finishing;
        public int Frame => Clamp(FloorToInt(Portrait * 25), 0, 24);
        public float Charge => SmoothStep(0,1,InverseLerp(Lead, -.06f, Contact));
        public float Shock => Exp(-9 * Max(0,Contact));
    }

    internal sealed partial class UltimateCinematic
    {
        private readonly bool compact;
        public UltimateCinematic(bool compact=false) => this.compact=compact;

        private RectTransform canvas;
        private RawImage shade, pressure, scroll, face, edge;
        private Image flash;
        private Text school, title, finisher;
        private CanvasGroup panel;
        private Texture2D jade, gold;
        private RawImage eclipse;
        private Material eclipseMaterial;
        private static readonly int PhaseId = Shader.PropertyToID("_Phase");
        private static readonly Color Mint = new(.48f,1,.87f), Amber = new(1,.81f,.36f);
        private static readonly Vector2Int Grid = new(5,5);

        private static T Layer<T>(Transform parent, string name) where T : Graphic
        {
            var image = new GameObject(name,typeof(RectTransform),typeof(T)).GetComponent<T>();
            image.rectTransform.SetParent(parent,false);
            image.raycastTarget = false;
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.sizeDelta = Vector2.zero;
            return image;
        }

        private static Text Caption(Transform parent, string name, int size, int width)
        {
            Text label = Layer<Text>(parent,name);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f,.5f);
            label.rectTransform.sizeDelta = new Vector2(width,size*2);
            var shadow = label.gameObject.AddComponent<Outline>();
            shadow.effectDistance = new Vector2(2,-3);
            shadow.effectColor = new Color(.02f,.025f,.066f,.94f);
            return label;
        }

        private static Texture2D Art(string name) => Resources.Load<Texture2D>("SkillTrial/PixelFX/"+name);

        private void Create(Transform owner)
        {
            var node = new GameObject("Uy thế tuyệt kỹ", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvas = (RectTransform)node.transform;
            canvas.SetParent(owner,false);
            var screen = node.GetComponent<Canvas>();
            screen.renderMode = RenderMode.ScreenSpaceOverlay;
            screen.sortingOrder = 90;
            var scaler = node.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440,810);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            shade = Layer<RawImage>(canvas,"Hội tụ");
            shade.texture = Art("UltimateShade");
            pressure = Layer<RawImage>(canvas,"Sóng xung kích");
            pressure.texture = Art("UltimatePressure");
            flash = Layer<Image>(canvas,"Chớp");
            scroll = Layer<RawImage>(canvas,"Khai chiêu");
            panel = scroll.gameObject.AddComponent<CanvasGroup>();
            panel.blocksRaycasts = false;
            var rect = scroll.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,1);
            rect.sizeDelta = new Vector2(1600,448);
            face = Layer<RawImage>(rect,"Chân dung nhân vật");
            face.texture = Resources.Load<Texture2D>("SkillTrial/HeroFront");
            face.rectTransform.anchorMin = face.rectTransform.anchorMax = new Vector2(.5f,.5f);
            face.rectTransform.anchoredPosition = new Vector2(324,0);
            edge = Layer<RawImage>(rect,"Kiếm quang");
            edge.texture = Art("UltimateEdge");
            jade = Art("UltimateJade");
            gold = Art("UltimateGold");
            school = Caption(rect,"Phong",31,600);
            title = Caption(rect,"Tuyệt kỹ",49,720);
            finisher = Caption(canvas,"Giáng chưởng",35,760);
            finisher.text = "THIÊN THỦ TRẤN SƠN";
            finisher.rectTransform.anchorMin = finisher.rectTransform.anchorMax = new Vector2(.5f,1);
        }

        private void Portrait(UltimateSequence cue, Color accent)
        {
            var rect = scroll.rectTransform;
            float scale = Min(canvas.rect.width*.70f/1600,canvas.rect.height*(compact?.23f:.35f)/448);
            float enter = SmoothStep(0,1,cue.Portrait/.16f);
            float exit = SmoothStep(0,1,(cue.Portrait-.78f)/.22f);
            rect.localScale = Vector3.one*scale;
            rect.anchoredPosition = new Vector2(0,-12+scale*(180*(1-enter)+245*exit));
            panel.alpha = Min(1,enter*1.75f)*(1-exit);
            scroll.texture = cue.Sword ? jade : gold;
            scroll.uvRect = TrialVisuals.Tile(cue.Frame,Grid);
            edge.enabled = face.enabled = cue.Sword;
            if(cue.Sword)
            {
                // Use the inventory portrait itself. The eyes in HeroFront (1060x1484)
                // are at y=520 from the top. Pan the UV window for the close-up.
                float zoom = Lerp(8,17,SmoothStep(0,1,(cue.Frame-5)/5f))/67f;
                float h = 98/zoom;
                face.rectTransform.sizeDelta = new Vector2(1060*zoom*4,392);
                face.uvRect = new Rect(0,1-(520+40/zoom)/1484f,1,h/1484f);
                face.color = Color.Lerp(new Color(.36f,.46f,.58f),Color.white,enter);
                edge.uvRect = scroll.uvRect;
            }
            school.text = cue.Sword ? "K I Ế M   P H O N G" : "T H Ủ   S Ơ N   P H O N G";
            title.text = cue.Sword ? "VẠN KIẾM QUY TÔNG" : "PHÁP TƯỚNG TRẤN SƠN";
            school.color = accent;
            title.color = Color.Lerp(Color.white,accent,.18f);
            school.rectTransform.anchoredPosition = new Vector2(-432 + 95*(1-enter),76);
            title.rectTransform.anchoredPosition = new Vector2(-432 - 210*(1-enter),-5);
            title.rectTransform.localScale = Vector3.one*(1+.072f*Exp(-Abs(cue.Portrait-.48f)*20));
        }

        private void DrawSeal(float phase)
        {
            if(!eclipse)
            {
                var shader=Resources.Load<Shader>("SkillTrial/BloodEclipse");
                if(!shader || !shader.isSupported) return;
                eclipse=Layer<RawImage>(canvas,"Huyết Ảnh • Khai nhãn");
                eclipse.texture=Art("BloodGaze");
                eclipseMaterial=new Material(shader);
                eclipseMaterial.SetTexture("_BladeTex",Art("BloodDragon"));
                eclipseMaterial.SetTexture("_SealTex",Art("BloodMudra"));
                eclipse.material=eclipseMaterial;
            }
            eclipseMaterial.SetFloat(PhaseId,Clamp01(phase));
            eclipse.enabled=true;
        }

        // Keep the shock and flash inside the court when the skill picker is visible.
        private void FrameImpact(RectTransform court)
        {
            Vector2 low=Vector2.zero,high=Vector2.one;
            if(court)
            {
                low=Rect.PointToNormalized(canvas.rect,canvas.InverseTransformPoint(court.TransformPoint(court.rect.min)));
                high=Rect.PointToNormalized(canvas.rect,canvas.InverseTransformPoint(court.TransformPoint(court.rect.max)));
            }
            shade.rectTransform.anchorMin=pressure.rectTransform.anchorMin=flash.rectTransform.anchorMin=low;
            shade.rectTransform.anchorMax=pressure.rectTransform.anchorMax=flash.rectTransform.anchorMax=high;
        }

        public void Draw(Transform owner, UltimateSequence cue,RectTransform court=null)
        {
            if(!cue.Visible)
            {
                if(canvas && canvas.gameObject.activeSelf) canvas.gameObject.SetActive(false);
                return;
            }
            if(!canvas) Create(owner);
            if(!canvas.gameObject.activeSelf) canvas.gameObject.SetActive(true);
            if(compact) FrameImpact(cue.Finishing && (cue.Blood || cue.Scripture) ? court : null);

            Color accent = cue.Scripture ? new Color(.51f,.97f,1) : cue.Sword ? Mint : Amber;
            bool standard=!cue.Blood && !cue.Scripture && cue.Portrait<1;
            scroll.gameObject.SetActive(standard);
            if(standard) Portrait(cue,accent);
            if(cue.Scripture && cue.Portrait<1) Invocation(cue.Portrait);
            else CloseInvocation();

            if(cue.Blood && cue.Portrait<1)
            {
                shade.color=pressure.color=flash.color=Color.clear;
                finisher.enabled=false;
                DrawSeal(cue.Portrait);
                return;
            }
            if(eclipse) eclipse.enabled=false;

            float burst, intensity, darkness, light;
            if(cue.Finishing)
            {
                // Speed lines contract on windup and reverse direction at actual contact.
                bool hit = cue.Contact>=0;
                burst = hit ? cue.Contact/.54f : 1-cue.Charge;
                float pull = cue.Scripture ? SmoothStep(0,1,InverseLerp(-.34f,-.035f,cue.Contact)) : cue.Charge;
                if(cue.Blood) accent = hit ? new Color(1,.78f,.36f) : new Color(1,.075f,.18f);
                intensity = hit ? (cue.Scripture?.98f:cue.Blood?.42f:.68f)*(1-burst) : (cue.Blood?.31f:.29f)*pull;
                darkness = hit ? .87f*cue.Shock : .84f*pull;
                light = hit ? (cue.Blood?.16f:cue.Scripture?.54f:.22f)*cue.Shock : 0;
            }
            else
            {
                float pulse = Max(0,cue.Portrait-.47f);
                burst = Clamp01(pulse*1.78f);
                intensity = cue.Portrait<.47f ? 0 : .33f*(1-burst);
                float rise=cue.Scripture ? cue.Portrait : cue.Rise;
                darkness = .81f*SmoothStep(0,1,rise/.12f)*(1-SmoothStep(0,1,(rise-.62f)/.38f));
                light = .05f*Max(0,1-Abs(cue.Portrait-.51f)*13);
            }
            shade.color = new Color(1,1,1,darkness);
            flash.color = new Color(accent.r,accent.g,accent.b,light);
            pressure.color = new Color(accent.r,accent.g,accent.b,intensity);
            pressure.uvRect = TrialVisuals.Tile(Clamp(FloorToInt(burst*16),0,15),new Vector2Int(4,4));
            finisher.enabled = cue.Heaven && cue.Contact<0;
            if(finisher.enabled)
            {
                finisher.color = new Color(1,.91f,.59f,Clamp01(Min(cue.Age*6,-cue.Contact*4)));
                finisher.rectTransform.anchoredPosition = new Vector2(0,-59-20*cue.Charge);
                finisher.rectTransform.localScale = Vector3.one*(1+.19f*cue.Charge);
            }
        }

        public void Dispose()
        {
            if(eclipseMaterial) Object.Destroy(eclipseMaterial);
            if(canvas) Object.Destroy(canvas.gameObject);
        }
    }
}
