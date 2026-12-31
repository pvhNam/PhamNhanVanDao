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
        public readonly bool Sword, Heaven, Summon, Scripture, Blood, Emperor;
        public readonly float Age, Last;
        public readonly TrialSkill Fire;
        public UltimateSequence(bool sword, MountainForm mountain, bool palm, float castAge, TrialSkill scroll=null)
        {
            Fire = scroll?.IsFlame==true && scroll.Grade>1 ? scroll : null;
            Sword = sword;
            Heaven = palm && mountain.Ultimate;
            Scripture = scroll?.id==HeavenScroll.Id;
            Blood = scroll?.id==CrimsonArts.Prison;
            Emperor = !sword && scroll?.id==ThanhQuang.EmperorId;
            Summon = Fire==null && !sword && !Scripture && !Blood && !Emperor && mountain.Opening;
            Age = Summon ? mountain.Age : castAge;
            Last = Emperor ? ThanhQuang.EmperorFall : Blood ? scroll.contacts[^1] : Scripture ? scroll.contacts[2] : sword ? TrialRelics.Finish : MountainArt.Impact;
        }

        // Close the cut-in before the first sword is released. The ground animation
        // continues through release, and is deliberately absent from ordinary palms.
        public float Portrait => Fire!=null ? Age/(Fire.Grade>=3?.86f:.66f) :
            Emperor ? Age/1.18f : Blood ? Age/CrimsonArts.IntroEnd : Scripture ? Age/1.12f : Sword ? Age / (TrialRelics.Launch(0) - .12f) : Summon ? Age / 1.24f : 1;
        public float Rise => Sword ? Age / 1.8f : Summon ? Age / 1.66f : 1;
        public float Contact => Age - Last;
        private float Lead => Emperor ? -.98f : Blood ? -.64f : Sword ? -.76f : -1.6f;
        public bool Finishing => (Emperor || Blood || Scripture || Sword || Heaven) && Contact >= Lead && Contact < .54f;
        public bool Visible => Rise < 1 || Portrait < 1 || Finishing ||
            (Fire?.IsLotus==true && (Age>=NineLotus.Release-.16f && Age<NineLotus.Release+.32f ||
                                     Age>=NineLotus.Bloom-.26f && Age<NineLotus.Echo+.36f));
        public int Frame => Clamp(FloorToInt(Portrait * 25), 0, 24);
        public float Charge => SmoothStep(0,1,InverseLerp(Lead, -.06f, Contact));
        public float Shock => Exp(-9 * Max(0,Contact));
    }

    internal sealed partial class UltimateCinematic
    {
        private readonly bool compact;
        public UltimateCinematic(bool compact=false) => this.compact=compact;

        private RectTransform canvas;
        private RawImage shade, pressure, scroll, face, edge, ignition;
        private Texture2D fireIntro;
        private int introFire=-1;
        private Image flash;
        private Text school, title, finisher;
        private CanvasGroup panel;
        private Texture2D jade, gold;
        private RawImage eclipse, edict;
        private Text edictSchool, edictTitle;
        private Material eclipseMaterial, edictMaterial;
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
            ignition=Layer<RawImage>(rect,"Hỏa chủng");
            var pivot=ignition.rectTransform;
            pivot.anchorMin=pivot.anchorMax=pivot.pivot=new Vector2(.5f,.5f);
            pivot.anchoredPosition=new Vector2(340,-13);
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
            ignition.enabled=cue.Fire!=null && !cue.Fire.IsLotus;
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
            if(cue.Fire!=null)
            {
                bool sacred=cue.Fire.Grade>=3;
                school.text=cue.Fire.IsLotus?"BẢO MỆNH     ◆     CỬU HỎA":sacred?"DỊ HỎA     ◆     THÁNH GIAI":"DỊ HỎA     ◆     THIÊN GIAI";
                title.text=cue.Fire.name.ToUpperInvariant();
                if(introFire!=cue.Fire.FireCode)
                {
                    introFire=cue.Fire.FireCode;
                    fireIntro=Art(cue.Fire.IsLotus?"DiHoaLotusIntro":TrialSkill.FlameSeal(cue.Fire.fire)+"Intro");
                    if(!cue.Fire.IsLotus)ignition.texture=Art("DiHoaLoop"+cue.Fire.fire);
                }
                scroll.texture=fireIntro;
                int tile=(int)Repeat(cue.Age*75,120);
                ignition.uvRect=new Rect(tile%15/15f,(7-tile/15)/8f,1/15f,.125f);
                float ri=sacred?1+.4f*Exp(-Abs(cue.Age-.64f)*29):1;
                ignition.rectTransform.sizeDelta=Vector2.one*401*ri;
                ignition.rectTransform.anchoredPosition=new Vector2(340+184*Pow(1-Clamp01(cue.Frame/8f),2),-13);
                ignition.color=new Color(1,1,1,enter);
                rect.localScale*=sacred?1+.092f*Exp(-Abs(cue.Age-.63f)*19):.72f;
                // A short upper banner leaves the duel in the centre visible.
                rect.anchoredPosition+=Vector2.up*scale*(sacred?41:20);
            }
            title.fontSize=cue.Fire==null?49:Min(49,1050/Max(1,title.text.Length));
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

        // The upper third stays clear of the calligraphy being drawn at the caster's feet.
        private void DrawEdict(float phase)
        {
            if(!edict)
            {
                var shader=Resources.Load<Shader>("SkillTrial/ImperialEdict");
                edict=Layer<RawImage>(canvas,"Huyền Văn • Long ấn");
                edict.texture=Art("BloodGaze");
                if(shader && shader.isSupported)
                {
                    edictMaterial=new Material(shader);
                    edictMaterial.SetTexture("_DragonTex",Art("ImperialDragon"));
                    edictMaterial.SetTexture("_WheelTex",Art("ScriptureWheel"));
                    edict.material=edictMaterial;
                }
                else edict.uvRect=new Rect(0,.32f,1,.37f);

                edictSchool=Caption(edict.rectTransform,"Phong",26,560);
                edictTitle=Caption(edict.rectTransform,"Tuyệt kỹ",52,620);
                edictSchool.text="HUYỀN VĂN PHONG";
                edictTitle.text="ĐẾ KIẾM XUẤT THẾ";
            }
            edict.gameObject.SetActive(true);
            var r=edict.rectTransform;
            var a=shade.rectTransform.anchorMin;
            var b=shade.rectTransform.anchorMax;
            float scale=Min(canvas.rect.width*(b.x-a.x)/1440,canvas.rect.height*(b.y-a.y)/810);
            r.pivot=new Vector2(.5f,1);
            r.anchorMin=r.anchorMax=new Vector2((a.x+b.x)*.5f,b.y);
            r.anchoredPosition=new Vector2(0,-24*scale);
            r.sizeDelta=new Vector2(1440,300);
            r.localScale=Vector3.one*scale;
            float enter=SmoothStep(0,1,(phase-.08f)/.19f);
            float fade=enter*(1-SmoothStep(0,1,(phase-.77f)/.14f));
            if(edictMaterial) edictMaterial.SetFloat(PhaseId,Clamp01(phase));
            else edict.color=new Color(.34f,.26f,.29f,fade);
            edictSchool.rectTransform.anchoredPosition=new Vector2(50*(1-enter),48);
            edictSchool.color=new Color(1,.74f,.32f,fade);
            edictTitle.rectTransform.anchoredPosition=new Vector2(-78*(1-enter),-10);
            edictTitle.rectTransform.localScale=Vector3.one*(1+.075f*Exp(-Abs(phase-.44f)*22));
            edictTitle.color=new Color(1,.95f,.78f,fade);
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
            if(compact) FrameImpact(cue.Emperor || (cue.Finishing && (cue.Blood || cue.Scripture)) ? court : null);

            Color accent = cue.Emperor ? new Color(1,.66f,.19f) : cue.Scripture ? new Color(.51f,.97f,1) : cue.Sword ? Mint : Amber;
            if(cue.Fire!=null)accent=cue.Fire.FlameTint;
            bool standard=!cue.Blood && !cue.Scripture && !cue.Emperor && cue.Portrait<1;
            scroll.gameObject.SetActive(standard);
            if(standard) Portrait(cue,accent);
            if(cue.Emperor && cue.Portrait<1) DrawEdict(cue.Portrait);
            else if(edict && edict.gameObject.activeSelf) edict.gameObject.SetActive(false);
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
            if(cue.Fire!=null)
            {
                bool sacred=cue.Fire.Grade>=3;
                float since=cue.Age-(cue.Fire.IsLotus?NineLotus.Release:FlameFlight.Release);
                float gather=SmoothStep(0,1,cue.Age/.51f);
                float shock=since>=0?Exp(-since*16):0;
                burst=since<0?1-gather:Clamp01(since/.22f);
                darkness=(sacred?.72f:.23f)*gather*(1-SmoothStep(0,1,(cue.Portrait-.65f)/.35f));
                intensity=sacred?(since<0?.24f*gather:.79f*(1-burst)):.072f*Sin(PI*cue.Portrait);
                light=sacred?.31f*shock:0;
                if(cue.Fire.IsLotus && since<0)intensity*=SmoothStep(0,1,(since+.16f)/.16f);
                if(cue.Fire.IsLotus && cue.Age>=NineLotus.Bloom-.26f)
                {
                    float dt=cue.Age-NineLotus.Bloom;
                    float pull=SmoothStep(0,1,(dt+.26f)/.26f);
                    float rebound=cue.Age<NineLotus.Echo?0:Exp(-13*(cue.Age-NineLotus.Echo));
                    burst=dt<0?1-pull:Clamp01(dt/.59f);
                    darkness=dt<0?.57f*pull:.31f*Exp(-8*dt);
                    intensity=dt<0?.41f*pull:.91f*(1-burst)+.22f*rebound;
                    light=dt<0?0:.44f*Exp(-15*dt)+.16f*rebound;
                }
            }
            else if(cue.Emperor)
            {
                float grip=SmoothStep(0,1,(cue.Contact+.48f)/.44f);
                float impact=cue.Contact>=0 ? cue.Shock : 0;
                float open=SmoothStep(0,1,cue.Portrait/.14f)*(1-SmoothStep(0,1,(cue.Portrait-.72f)/.27f));
                burst=cue.Contact<0 ? 1-grip : cue.Contact/.54f;
                darkness=.7f*open+(cue.Contact<0?.86f*cue.Charge:.81f*impact);
                intensity=cue.Contact<0 ? .29f*grip : .82f*(1-burst)*(1-burst);
                light=.28f*impact;
            }
            else if(cue.Finishing)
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
            if(edictMaterial) Object.Destroy(edictMaterial);
            if(eclipseMaterial) Object.Destroy(eclipseMaterial);
            if(canvas) Object.Destroy(canvas.gameObject);
        }
    }
}
