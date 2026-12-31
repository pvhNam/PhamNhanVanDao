using PhamNhanVanDao.Player;
using PhamNhanVanDao.SkillTrial;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Góc nhìn Thanh Huyền Tông (nền render sẵn <see cref="TongMonBackdrop"/>). Nhân vật và va chạm đi trên mặt bằng
    /// (x đông, y bắc); hình nhân vật được đặt lên màn hình theo đúng phép chiếu của camera Blender (chúc 30°, nhìn về bắc)
    /// ở độ cao mặt đất dưới chân, nên lên bậc thang, qua cầu là nhân vật cao lên theo. Hình đứng nghiêng như người thật
    /// trong cảnh để nhà, tường, cây đứng trước che đúng; vật nào che hình nhân vật thì cả vật đó mờ đi (đứng cạnh thì
    /// không). Camera theo nhân vật, lăn chuột
    /// (hoặc phím + −) để kéo gần, đẩy xa. Các thứ khác (truyền tống trận, khói, cá, đom đóm) dùng các hàm tĩnh ở đây
    /// để đứng vào cảnh. Độ cao và nắng hỏi <see cref="WorldGround"/>, nên dùng được cả ở tông môn (một nền) lẫn thế giới
    /// mở (nhiều vùng nạp dần, <see cref="WorldStreamer"/>).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerController))]
    public sealed class TongMonView : MonoBehaviour
    {
        public const float Elevation = 30f;
        // Người rơm cao 31 pixel ở mật độ 22 pixel/đơn vị, tính từ chân đến đỉnh đầu.
        internal const float CharacterHeight = 31f / 22f;
        internal const float ChestHeight = CharacterHeight * .48f;
        private static readonly float Sin = Mathf.Sin(Elevation * Mathf.Deg2Rad);
        internal static readonly float Cos = Mathf.Cos(Elevation * Mathf.Deg2Rad);
        private const float CameraBack = 500f;
        // hình nhân vật nhích về phía camera chừng này (độ sâu) để cỏ, mép lát sát chân không cắt bàn chân
        private const float FeetBias = 0.18f;

        [SerializeField] private TongMonBackdrop backdrop;
        [SerializeField] private Camera view;
        [Header("Camera")]
        [SerializeField, Min(1f)] private float zoom = 6f;
        [SerializeField] private Vector2 zoomRange = new Vector2(4f, 13f);
        [Tooltip("Camera nhìn cao hơn bàn chân chừng này (đơn vị màn hình).")]
        [SerializeField] private float lookAbove = 0.9f;
        [SerializeField, Min(0.01f)] private float follow = 10f;
        [Header("Nhân vật trong cảnh")]
        [Tooltip("Phần bề ngang hình nhân vật dùng để xét vật che (bỏ viền trong suốt hai bên của sprite).")]
        [SerializeField, Range(0.2f, 1f)] private float coverWidth = 0.6f;
        [Tooltip("Màu nhân vật khi đứng trong bóng râm lúc ban ngày.")]
        [SerializeField] private Color shadeTint = new Color(0.62f, 0.66f, 0.78f);

        private Transform sprite;
        private PlayerController player;
        private HeroActionView effects;
        internal Core.WeaponPose Gear => effects?.Pose ?? default;
        private Material groundedMaterial, airborneMaterial, dressedMaterial, standingMaterial;
        private bool ownsMaterials;
        private SpriteRenderer body;
        private int? savedOrder;
        private int shadowOrder;
        private PlayerSpriteAnimation heroAnimation;
        private Color bodyColor = Color.white;
        private Transform shadow;
        private SpriteRenderer shadowRenderer;
        private Vector3 shadowScale;
        private Color shadowColor;
        private DayNightCycle sky;
        private InputAction scrollAction;
        private InputAction keyZoomAction;
        private float targetZoom;
        // mức phóng theo nấc: mỗi điểm vẽ to bằng pixelSize điểm màn hình (HinhPixel)
        private int pixelSize, pixelScreen;
        private float wheel, keyRepeat;
        // chỗ camera trước khi làm tròn về điểm màn hình
        private Vector2 cameraAt;
        private Vector2 lastFeet;
        private float sun = 1f;
        private float height;
        private float airFloor;
        private float meditationFocus;
        private bool placed;

        /// <summary>Độ cao dưới chân đổi quá mức này trong một khung thì đặt ngay, không trượt (m).</summary>
        private const float MaxStep = 1.5f;

        /// <summary>Góc nhìn đang chạy, hoặc null ở bản đồ khác.</summary>
        public static TongMonView Active { get; private set; }

        /// <summary>Khung mặt đất trong cảnh: x đông, y lên trời, z bắc.</summary>
        public static Quaternion GroundRotation => Quaternion.Euler(-Elevation, 0f, 0f);

        /// <summary>Hướng từ cảnh về phía camera.</summary>
        public static Vector3 TowardCamera => Vector3.back;

        /// <summary>Sprite quay mặt về camera (song song màn hình).</summary>
        public static Quaternion FacingCamera => Quaternion.identity;

        /// <summary>Điểm cảnh của một điểm mặt bằng ở độ cao cho trước.</summary>
        public static Vector3 ToView(Vector2 plan, float z) =>
            new Vector3(plan.x, plan.y * Sin + z * Cos, plan.y * Cos - z * Sin);

        /// <summary>Độ cao mặt đất dưới một điểm mặt bằng (0 khi không có nền nào đang nạp).</summary>
        public static float HeightAt(Vector2 plan) => Active != null ? WorldGround.HeightAt(plan) : 0f;

        /// <summary>Mặt đất dưới một điểm mặt bằng, trong cảnh.</summary>
        public static Vector3 GroundPoint(Vector2 plan) => ToView(plan, HeightAt(plan));

        // Đo dáng đứng từ chân đến đỉnh đầu, trừ viền 3 px của lưới sprite.
        // Hình có bệ hoặc hiệu ứng mờ ngoài thân dùng chiều cao đã đo riêng.
        internal static Vector3 StandingScale(Sprite idle, float visiblePixels = 0f)
        {
            if (!idle) return Vector3.one;
            if (visiblePixels <= 0f)
            {
                float top = 0f;
                foreach (var vertex in idle.vertices) top = Mathf.Max(top, vertex.y);
                visiblePixels = Mathf.Round(top * idle.pixelsPerUnit) - 3f;
                if (visiblePixels <= 0f) return Vector3.one;
            }
            float scale = CharacterHeight * idle.pixelsPerUnit / visiblePixels;
            return new Vector3(scale, scale, 1f);
        }

        /// <summary>Độ rọi nắng 0..1 ở một điểm mặt bằng (1 khi không có nền nào đang nạp).</summary>
        public static float SunAt(Vector2 plan) => Active != null ? WorldGround.SunAt(plan) : 1f;

        /// <summary>
        /// Dựng một hình người đứng (sprite có chân ở tâm xoay) vào cảnh tại điểm mặt đất <paramref name="ground"/>:
        /// nghiêng ra sau 30° rồi giãn lại cho đúng cỡ trên màn hình, nhích về phía camera để mép lát sát chân không cắt
        /// bàn chân. Nhà, tường, cây đứng trước che hình đúng như che nhân vật chính.
        /// </summary>
        public static void Stand(Transform sprite, Vector3 ground, Vector3 scale)
        {
            sprite.SetPositionAndRotation(ground + new Vector3(0f, 0f, -FeetBias), GroundRotation);
            sprite.localScale = new Vector3(scale.x, scale.y / Cos, scale.z);
        }

        /// <summary>Hình nhân vật trong cảnh.</summary>
        public Transform Hero => sprite;

        /// <summary>Vật liệu sprite nhận sáng của nhân vật lúc đứng thường: hình khác đứng vào cảnh dùng chung thì ban đêm
        /// tối cùng nhân vật.</summary>
        internal Material SpriteMaterial => standingMaterial;

        /// <summary>Nền đặt sẵn trong scene (tông môn); null ở thế giới mở, nơi các vùng nạp dần.</summary>
        public TongMonBackdrop Backdrop => backdrop;

        /// <summary>Độ sâu đứng trước mọi thứ trong ảnh nền (tông môn hoặc các vùng đang nạp của thế giới).</summary>
        internal float ForegroundDepth => backdrop != null ? backdrop.ForegroundDepth : WorldGround.ForegroundDepth;

        public Camera View => view;

        public void Configure(TongMonBackdrop scenery, Camera camera)
        {
            backdrop = scenery;
            view = camera;
        }

        private void Awake()
        {
            heroAnimation = GetComponentInChildren<PlayerSpriteAnimation>(true);
            // thế giới mở không có nền sẵn trong scene: các vùng nạp sau (WorldStreamer)
            if (view == null || heroAnimation == null)
            {
                Debug.LogError("Góc nhìn nền render sẵn: thiếu camera hoặc hình nhân vật.", this);
                enabled = false;
                return;
            }
            Active = this;
            player = GetComponent<PlayerController>();
            sprite = heroAnimation.transform;
            body = sprite.GetComponent<SpriteRenderer>();
            bodyColor = body.color;
            // đứng sau bờ dốc, tảng đá: phần thân bị che hiện thành bóng mờ, không mất hút
            HinhXuyen.Attach(body);
            groundedMaterial = standingMaterial = body.sharedMaterial;
            TakeSun();
            dressedMaterial = new Material(Resources.Load<Shader>("SkillTrial/AirborneHero"));
            dressedMaterial.SetFloat("_Lift", 0);
            airborneMaterial = new Material(Resources.Load<Shader>("SkillTrial/AirborneHero"));
            Transform found = transform.Find("Shadow");
            if (found != null && found.TryGetComponent(out shadowRenderer))
            {
                shadow = found;
                shadow.gameObject.SetActive(true);
                shadowRenderer.sprite = AmbienceSprites.SoftDot;
                shadowScale = new Vector3(.91f * CharacterHeight, .36f * CharacterHeight, 1);
                shadowColor = new Color(.045f,.063f,.10f,.72f);
            }
            if (view.TryGetComponent(out FollowCamera2D oldFollow))
                oldFollow.enabled = false;
            sky = FindAnyObjectByType<DayNightCycle>();

            view.orthographic = true;
            view.nearClipPlane = 1f;
            view.farClipPlane = CameraBack * 2f;
            view.transform.rotation = Quaternion.identity;
            zoom = Mathf.Clamp(zoom, zoomRange.x, zoomRange.y);
            targetZoom = zoom;
            if (HinhPixel.On)
            {
                StepZoom(0f, 0f);
                zoom = targetZoom;
            }
            view.orthographicSize = zoom;

            scrollAction = new InputAction("Lăn chuột phóng to", InputActionType.Value, "<Mouse>/scroll/y");
            keyZoomAction = new InputAction("Phím phóng to", InputActionType.Value);
            keyZoomAction.AddCompositeBinding("1DAxis")
                .With("Positive", "<Keyboard>/equals")
                .With("Negative", "<Keyboard>/minus");
            keyZoomAction.AddCompositeBinding("1DAxis")
                .With("Positive", "<Keyboard>/numpadPlus")
                .With("Negative", "<Keyboard>/numpadMinus");
        }

        /// <summary>
        /// Thế giới mở: nhân vật và các hình đứng trong cảnh nhận nắng, bóng, phối màu theo giờ như nền, và đổ bóng
        /// (<see cref="WorldSun"/>). Ở vùng chưa có lớp ánh sáng thì vật liệu này ra đúng màu của vật liệu cũ.
        /// </summary>
        private void TakeSun()
        {
            if (backdrop != null)
                return;
            var shader = Resources.Load<Shader>("SunSprite");
            if (shader == null || !shader.isSupported)
                return;
            ownsMaterials = true;
            standingMaterial = new Material(shader) { name = "Hình trong nắng" };
            groundedMaterial = new Material(shader) { name = "Nhân vật trong nắng" };
            // hình nhân vật có bóng vẽ sẵn dưới chân (đục chừng 0,6): chỗ có bóng thật thì bỏ, và không tính là thân
            groundedMaterial.SetFloat("_PaintedShadow", 1f);
            WorldSun.Cast(body, WorldSun.PaintedCut, own: true);
        }

        /// <summary>Thanh kiếm cưỡi lúc ngự kiếm dài chừng này mét (HeroActionView).</summary>
        private const float SwordLength = 2.15f;
        /// <summary>Cỏ rẽ ra quanh chân nhân vật trong chừng này mét.</summary>
        private const float FootSpread = 1.05f;

        private void OnEnable()
        {
            scrollAction?.Enable();
            keyZoomAction?.Enable();
        }

        private void OnDisable()
        {
            effects?.ClearLight();
            SetScrollLayer(false);
            scrollAction?.Disable();
            keyZoomAction?.Disable();
        }

        private void SetScrollLayer(bool active)
        {
            if(active==savedOrder.HasValue || !body)return;
            if(active)
            {
                savedOrder=body.sortingOrder;
                if(shadowRenderer) shadowOrder=shadowRenderer.sortingOrder;
            }
            body.sortingOrder=active ? SectSkillView.ScrollOrder+7 : savedOrder.Value;
            if(shadowRenderer) shadowRenderer.sortingOrder=active ? SectSkillView.ScrollOrder+1 : shadowOrder;
            if(!active)savedOrder=null;
        }

        private void OnDestroy()
        {
            effects?.Dispose();
            if (ownsMaterials)
            {
                Destroy(groundedMaterial);
                Destroy(standingMaterial);
            }
            if (airborneMaterial) Destroy(airborneMaterial);
            if (dressedMaterial) Destroy(dressedMaterial);
            scrollAction?.Dispose();
            keyZoomAction?.Dispose();
            if (Active == this)
                Active = null;
            WorldLook.ForgetHero();
        }

        private void LateUpdate()
        {
            Vector2 feet = transform.position;
            // vừa dịch chuyển (truyền tống trận): đặt ngay, không trượt camera qua cả bản đồ
            if ((feet - lastFeet).sqrMagnitude > 9f)
            {
                placed = false;
                WorldLook.SnapFades();
            }
            lastFeet = feet;
            var action = player.Actions;
            // ngự kiếm ngoài thế giới: độ cao bay tính từ mặt tựa của WorldFlight, đã làm mượt sẵn; mặt đất ở dưới thì cao
            // thấp thế nào cũng được (vách, bờ sông), chỉ còn để đặt bóng
            bool soaring = action.Soaring;
            float ground = soaring ? WorldGround.SurfaceAt(feet) : WorldGround.HeightAt(feet);
            // độ cao dưới chân đổi quá xa trong một khung: nền vùng chỗ tới vừa nạp xong (trước đó chưa có nền, độ cao
            // tạm là 0). Đặt ngay như lúc dịch chuyển; trượt dần thì lên núi cao (Huyền Tinh ~35 m) nhân vật trượt cả
            // chục mét trên màn hình, bị nền che suốt đoạn đó. Bậc thang, dốc đi bộ không đổi tới mức này mỗi khung.
            if (placed && !soaring && Mathf.Abs(ground - height) > MaxStep)
            {
                placed = false;
                WorldLook.SnapFades();
            }
            // lên xuống bậc thang mượt, không giật theo từng ô lưới
            // nhảy qua bờ bậc: độ cao cú nhảy đã trừ sẵn mặt đất dưới chân, trượt dần nữa là lệch
            height = placed && !action.OverStep && !soaring ? Mathf.MoveTowards(height, ground, Time.deltaTime * 12f) : ground;
            var combat=action.Combat;
            var session = action.Meditation;
            meditationFocus = Mathf.MoveTowards(meditationFocus, session == null ? 0f : 1f, Time.deltaTime * 2.2f);
            float lift = action.Altitude+combat.VisualLift;
            if (session != null)
                lift += meditationFocus * (.32f + .072f * Mathf.Sin(session.Elapsed * 2.45f) +
                    session.AscensionLift - (session.Guarded ? .035f : .20f) * session.Flash * session.Flash);
            // Mép tầng nằm thấp hơn chân tường. Nâng người dần trước khi vượt đỉnh rồi hạ theo địa hình.
            float support = soaring ? action.SoarFloor : action.OverWall ? Mathf.Max(height, action.WallBase) : height;
            if (placed && (soaring || action.Altitude > 0 && !action.OverStep))
                airFloor = Mathf.MoveTowards(airFloor, support, Time.deltaTime * 18f);
            else
                airFloor = soaring ? support : height;
            float feetHeight = airFloor + lift;
            int outfit = session != null ? session.Player.bag.robe : action.Bag.robe;
            Material poseMaterial = lift > 0 ? airborneMaterial : outfit == 0 ? groundedMaterial : dressedMaterial;
            if (poseMaterial != groundedMaterial && poseMaterial.GetFloat("_Robe") != outfit)
                poseMaterial.SetFloat("_Robe", outfit);
            if (body.sharedMaterial != poseMaterial) body.sharedMaterial = poseMaterial;
            if (shadowRenderer) shadowRenderer.enabled = lift > 0;
            Vector3 floor = ToView(feet, height);
            Vector3 onScreen = ToView(feet, feetHeight);
            bool scripture=combat.Skill?.id==HeavenScroll.Id;
            bool seated=combat.Skill?.IsLotus==true;
            SetScrollLayer(scripture);
            if(scripture) onScreen.x+=HeavenScroll.Body(combat.Age).Shift*Mathf.Sign(combat.Aim.x);
            // Tông môn: lúc bay cao, vẽ cả người và kiếm ở trước mái. Bóng vẫn nằm ở độ sâu mặt đất. Thế giới mở thì giữ độ
            // sâu thật: vật thấp tự nằm dưới chân, tán cây, tháp cao hơn người mới che (và mờ đi).
            bool high = backdrop != null && action.Riding && action.Altitude >= WallCrossing.Clearance;
            if (ownsMaterials)
            {
                if (lift < 0.25f)
                    WorldSun.Tread(floor, FootSpread);
                // thanh kiếm hiện dần lúc cất cánh như trong HeroActionView
                Vector2 way = action.Facing;
                float blade = action.Riding ? SwordLength * Mathf.Lerp(1.25f, 1f, Mathf.Abs(way.x)) * Mathf.Clamp01(.1f + lift * 2f) : 0f;
                WorldSun.Stand(body, feet, feetHeight, Mathf.Max(0f, feetHeight - ground), way, blade);
            }
            if (high)
                onScreen.z = ForegroundDepth;

            // hình đứng thẳng trong cảnh: nghiêng ra sau 30° rồi giãn lại để trên màn hình vẫn đúng cỡ
            Stand(sprite, onScreen, heroAnimation.StandingScale);
            // The attack sheet already contains the reach of each pose. Keep
            // only a small weight shift here so the feet stay over the ground.
            if (scripture)
                sprite.rotation*=Quaternion.Euler(0,0,-HeavenScroll.Body(combat.Age).Lean*Mathf.Sign(combat.Aim.x));
            else if (combat.Casting && !combat.Myriad && !seated)
            {
                float lean = combat.Pose(0) * .75f + combat.Pose(9) * .23f;
                sprite.rotation *= Quaternion.Euler(0, 0, -lean * combat.Aim.x);
                sprite.localScale = Vector3.Scale(sprite.localScale,
                    new Vector3(1 + .006f * combat.Pose(2), 1 - .007f * combat.Pose(1), 1));
                sprite.position += ToView(combat.Aim * (combat.Pose(0) * .008f), 0);
            }
            else if (action.Attacking && !combat.Myriad && !seated)
            {
                float t = action.StrikePhase;
                float lean = .32f * WeaponLook.Lean(combat.Form.Style, t, combat.Move);
                sprite.rotation *= Quaternion.Euler(0, 0, -lean * action.Facing.x);
            }
            if (action.Landing > 0) sprite.localScale *= 1 - .1f * action.Landing;
            combat.SyncPosts();
            effects ??= new HeroActionView(transform, action);
            effects.Draw(onScreen, floor, player.Velocity.magnitude, body, sky ? sky.Darkness : 0f,
                ToView(feet, feetHeight));
            if (shadow != null)
            {
                // bóng nằm trên mặt đất
                shadow.SetPositionAndRotation(ToView(feet, height + 0.03f) + new Vector3(0f, 0f, -0.02f),
                    GroundRotation * Quaternion.Euler(90f, 0f, 0f));
                shadow.localScale = new Vector3(shadowScale.x, shadowScale.y / Sin, shadowScale.z)
                    * Mathf.Lerp(1f, .7f, lift / 2.5f);
            }
            // khung hình nhân vật trên màn hình: vật nào nằm trước và đè lên khung này thì cả vật mờ đi
            Bounds image = body.bounds;
            float half = image.extents.x * coverWidth;
            WorldLook.TrackHero(onScreen + new Vector3(0f, 0f, -FeetBias), Rect.MinMaxRect(image.center.x - half,
                image.min.y, image.center.x + half, image.max.y - image.size.y * 0.08f), feetHeight);
            Shade(feet);
            if (session != null) body.color = Color.Lerp(bodyColor, session.Guarded ? new Color(.7f,1,1) : new Color(1,.46f,.36f), session.Flash);
            if(combat.HiddenTime>Time.time) body.color *= new Color(.76f,.75f,1,.43f);
            float followLift = Mathf.Lerp(.22f, .62f, Mathf.InverseLerp(1.5f, 4.1f, action.Altitude));
            // ngoài thế giới camera theo mặt tựa đã làm mượt, không giật theo vách đất bay ngang qua
            Vector3 rest = backdrop != null ? floor : ToView(feet, airFloor);
            MoveCamera(Vector3.Lerp(rest, onScreen, followLift), onScreen.y);
            if (session != null && session.Impact)
                view.transform.position += new Vector3(Mathf.Sin(Time.time * 85f), Mathf.Cos(Time.time * 104f), 0)
                    * (session.Guarded ? .033f : .069f) * (1 + 1.4f * session.Path.Intensity)
                    * (session.LastWave ? 1.3f : 1) * session.Flash * session.Flash * session.ImpactStrength;
            if (session != null && session.Recoil > 0)
            {
                float beat = session.CrestAge;
                view.transform.position += new Vector3(.098f*Mathf.Sin(77*beat), .155f*Mathf.Cos(62*beat), 0) * session.Recoil;
            }
            if(combat.Skill?.id==CrimsonArts.Prison)
                view.transform.position+=(Vector3)BloodStorm.Recoil(combat.Age-combat.Skill.contacts[^1],combat.Quake,combat.Age);
            else if(combat.Quake>0)
                view.transform.position+= new Vector3(Mathf.Sin(Time.time*139),Mathf.Cos(Time.time*107),0)*(.105f*combat.Quake);
            if(combat.Casting)
                view.transform.position+=(Vector3)ThanhQuang.Recoil(combat.Skill.id,combat.Age,combat.Length,combat.Arrival);
            placed = true;
        }

        /// <summary>Tối đi trong bóng nhà, bóng cây lúc ban ngày; bóng dưới chân nhạt đi khi đã đứng trong râm.</summary>
        private void Shade(Vector2 feet)
        {
            float lit = Mathf.Max(Mathf.InverseLerp(.25f, .85f, WorldGround.SunAt(feet)),
                Mathf.InverseLerp(2f, WallCrossing.Clearance, player.Actions.Altitude));
            // vừa dịch chuyển thì đặt ngay độ tối theo chỗ mới
            sun = placed ? Mathf.MoveTowards(sun, lit, Time.deltaTime * 2.5f) : lit;
            float night = sky != null ? sky.Darkness : 0f;
            // chỗ có nắng và bóng thật (WorldSun.Figure.cs) thì không tự tô tối, đốm bóng dưới chân cũng thôi
            float real = ownsMaterials ? WorldSun.WeightAt(ToView(feet, height)) : 0f;
            float k = Mathf.Lerp(Mathf.Lerp(sun, 1f, night), 1f, real);
            body.color = bodyColor * Color.Lerp(shadeTint, Color.white, k);
            if (shadowRenderer != null)
            {
                Color c = shadowColor;
                c.a *= Mathf.Lerp(1,.68f,player.Actions.Altitude / 2.5f) * Mathf.Lerp(0.45f, 1f, sun) * Mathf.Lerp(1f, 0.5f, night);
                c.a *= 1f - real;
                shadowRenderer.color = c;
            }
        }

        private void MoveCamera(Vector3 hero, float feetY)
        {
            // một nấc con lăn: ±120 (Windows) hoặc ±1 (đã chuẩn hoá); phím giữ thì phóng liên tục
            float scroll = player.enabled ? scrollAction.ReadValue<float>() : 0;
            if (Mathf.Abs(scroll) > 10f)
                scroll /= 120f;
            float keys = player.Actions.Meditation == null ? keyZoomAction.ReadValue<float>() : 0;
            if (Keyboard.current != null && Keyboard.current.f6Key.wasPressedThisFrame)
            {
                HinhPixel.Toggle();
                pixelScreen = 0;
            }
            if (Mathf.Abs(scroll) > 0.01f || Mathf.Abs(keys) > 0.1f)
                CanhDinh.Dismiss();
            if (HinhPixel.On)
                StepZoom(scroll, keys);
            else
                targetZoom = Mathf.Clamp(targetZoom - scroll * 0.9f - keys * Time.deltaTime * 6f, zoomRange.x, zoomRange.y);
            zoom = Mathf.Lerp(zoom, targetZoom, 1f - Mathf.Exp(-Time.deltaTime * 10f));
            if (HinhPixel.On)
                zoom = Mathf.MoveTowards(zoom, targetZoom, Time.deltaTime * 0.5f);
            float halfH = zoom;
            var cast = player.Actions.Combat;
            if (cast.Skill?.IsLotus==true)
            {
                // Keep the whole orbit in frame, then follow the seed to the lock.
                float t=cast.Age;
                float open=Mathf.SmoothStep(0,1,Mathf.Min(t/.83f,(NineLotus.Span-t)/.78f));
                float travel=Mathf.SmoothStep(0,1,(t-NineLotus.Release+.44f)/.94f);
                var target=GroundPoint(cast.Goal);
                float centerY=Mathf.Lerp(feetY+.41f,target.y+1f,.51f*travel);
                float reach=Mathf.Abs(target.x-hero.x)*.5f;
                float wide=Mathf.Max(4.68f+Mathf.Abs(target.y-feetY)*.5f,(reach+4.85f)/view.aspect);
                float close=Mathf.Max(4.32f,3.58f/view.aspect);
                hero.x=Mathf.Lerp(hero.x,target.x,.5f*travel*open);
                hero.y=Mathf.Lerp(hero.y,centerY-lookAbove,open);
                halfH=Mathf.Lerp(zoom,Mathf.Max(zoom,Mathf.Lerp(close,wide,travel)),open);
            }
            else if (cast.Myriad)
            {
                // Hold the eye line above the rising caster, then pan toward the
                // actual last target as the great sword falls. Preserve wheel zoom.
                float age=cast.Age;
                float open=Mathf.SmoothStep(0,1,age/.48f)*(1-Mathf.SmoothStep(0,1,(age-1.05f)/.64f));
                float land=Mathf.SmoothStep(0,1,(age-TrialRelics.Finish)/.65f);
                float release=Mathf.SmoothStep(0,1,(age-1.08f)/.7f)*(1-land);
                float close=Mathf.SmoothStep(0,1,(age-TrialRelics.Launch(TrialRelics.Last))/.52f)*(1-land);
                var target=cast.Launched==TrialRelics.Count ? cast.Targets[TrialRelics.Last].Ground : GroundPoint(cast.Goal);
                var delta=target-hero;
                hero.x+=Mathf.Clamp(delta.x,-9,9)*(.29f*release+.19f*close);
                hero.y+=1.68f*open+(.46f+Mathf.Clamp(delta.y,-4,4)*.28f)*release+.69f*close;
                halfH+=Mathf.Max(0,5.8f-zoom)*Mathf.Max(open,release)+.44f*release-.36f*close;
            }
            else if(cast.Skill?.id==ThanhQuang.EmperorId)
            {
                // Follow the hand-off from the dragon to the sword. Stay wide
                // enough to keep both feet and pommel visible at maximum range.
                float t=cast.Age;
                float open=Mathf.SmoothStep(0,1,Mathf.Min(t/.74f,(cast.Length-t)/.72f));
                float travel=Mathf.SmoothStep(0,1,(t-3.33f)/1.84f);
                float close=ThanhQuang.EmperorClose(t),shock=ThanhQuang.EmperorShock(t);
                var delta=GroundPoint(cast.Goal)-hero;
                float focus=.23f+.39f*travel+.12f*close;
                float fit=Mathf.Max(5.68f+.46f*Mathf.Abs(delta.y),
                    (.62f*Mathf.Abs(delta.x)+5.47f)/view.aspect);
                halfH=Mathf.Lerp(zoom,fit+.61f*travel-.71f*close+1.18f*shock,open);
                hero+=open*(delta*focus+Vector3.up*(1.04f+.66f*travel+.22f*close-1.24f*shock));
            }
            else if (cast.Skill?.id==CrimsonArts.Ward)
            {
                // Hold the frame on the seal during fast changes of direction.
                hero=GroundPoint(cast.Start);
                float open=Mathf.SmoothStep(0,1,Mathf.Min(cast.Age,cast.Length-cast.Age)/.32f);
                halfH=Mathf.Lerp(zoom,Mathf.Max(zoom,4.45f,5.2f/view.aspect),open);
            }
            else if (cast.Skill?.id==HeavenScroll.Id)
            {
                float t=cast.Age;
                float open=Mathf.SmoothStep(0,1,Mathf.Min(t/.58f,(cast.Length-t)/.51f));
                float close=HeavenScroll.CloseUp(t),strike=HeavenScroll.StrikeZoom(t);
                var delta=GroundPoint(cast.Goal)-hero;
                float fit=Mathf.Max(4.38f+Mathf.Abs(delta.y)*.52f,
                    (.52f*Mathf.Abs(delta.x)+cast.Skill.radius+1.56f)/view.aspect);
                float detail=Mathf.Max(3.1f,3.23f/view.aspect);
                float framing=Mathf.Lerp(fit,detail,close);
                halfH=Mathf.Lerp(zoom,framing*(1-.085f*strike),open);
                float page=1-Mathf.SmoothStep(0,1,(t-1.02f)/.48f);
                var subject=new Vector3((.31f+page*1.02f)*Mathf.Sign(cast.Aim.x),.86f);
                float sea=Mathf.SmoothStep(0,1,(t-2.59f)/.57f)*(1-Mathf.SmoothStep(0,1,(t-HeavenScroll.Impact-.08f)/.51f));
                var field=delta*(.49f+.055f*strike+.16f*sea)+Vector3.up*(.87f+.56f*sea);
                hero+=Vector3.Lerp(field,subject,close)*open;
            }
            else if (cast.Skill?.id is CrimsonArts.Triad or CrimsonArts.Prison)
            {
                float open=Mathf.SmoothStep(0,1,Mathf.Min(cast.Age/.55f,(cast.Length-cast.Age)/.48f));
                var delta=GroundPoint(cast.Goal)-hero;
                float fit=Mathf.Max(4.8f+Mathf.Abs(delta.y)*.48f,
                    (.54f*Mathf.Abs(delta.x)+cast.Skill.radius+1.25f)/view.aspect);
                float distance=Mathf.Max(zoom,fit);
                float focus=.47f, lift=.52f;
                if(cast.Skill.id==CrimsonArts.Prison)
                {
                    // Settle on the last sword's point of contact, then pull
                    // back with the expanding seal. Leave the user's zoom intact.
                    float dt=cast.Age-cast.Skill.contacts[^1];
                    float reveal=BloodStorm.Reveal(dt),shock=BloodStorm.Blast(dt);
                    float lockOn=Mathf.SmoothStep(0,1,(dt+2.94f)/1.74f)*(1-Mathf.SmoothStep(0,1,(dt-.88f)/.93f));
                    float opening=1-Mathf.SmoothStep(0,1,(cast.Age-cast.Skill.contacts[0])/.52f);
                    focus+=.35f*lockOn+.14f*opening;
                    float contact=BloodStorm.ContactFrame(dt);
                    lift+=lockOn*.91f+reveal*2.56f+.62f*shock+.65f*contact;
                    distance=Mathf.Lerp(distance,Mathf.Max(4.25f,5.36f/view.aspect),lockOn)+2.73f*reveal+1.64f*shock+.89f*contact;
                    distance*=1-.12f*opening;
                }
                hero+=open*(delta*focus+Vector3.up*lift);
                halfH=Mathf.Lerp(zoom,distance,open);
            }
            else if (cast.Manifesting)
            {
                float open = cast.Mountain.Presence;
                float attack = cast.PalmStrike ? Mathf.SmoothStep(0,1,Mathf.Min(cast.CastPhase,1-cast.CastPhase)*5) : 0;
                Vector3 delta = attack>0 ? GroundPoint(cast.Goal)-hero : Vector3.zero;
                hero.x += Mathf.Clamp(delta.x,-6,6) * .34f * open * attack;
                hero.y += (1.34f + Mathf.Clamp(delta.y,0,3) * .18f * attack) * open;
                halfH = Mathf.Lerp(zoom, Mathf.Max(6f+(cast.Mountain.Ultimate ? 1.45f*attack : 0), zoom), open);
            }
            // Leave the front stairs above the action bar while exploring the dais.
            float lead = lookAbove;
            if (!cast.Casting && !cast.Manifesting)
            {
                if (backdrop != null)
                    lead -= 1.06f * backdrop.CourtFocus(player.transform.position);
                // The south gate crest projects to v = -20.04. Reveal the three
                // roofs on approach, retaining both wheel zoom and combat framing.
                Vector2 feet = player.transform.position;
                float gate = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-48, -57, feet.y))
                           * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(16, 6, Mathf.Abs(feet.x)));
                if (gate > 0 && backdrop != null)
                {
                    float rise = -19f - feetY;
                    float fit = Mathf.Max(7.6f, rise / 1.54f, 10.1f / view.aspect);
                    halfH = Mathf.Min(zoomRange.y, halfH + gate * (fit - 6f));
                    lead = Mathf.Lerp(lead, Mathf.Min(halfH * .55f, rise - fit + .65f), gate);
                }
            }
            if (meditationFocus > 0)
            {
                float focus = Mathf.SmoothStep(0, 1, meditationFocus);
                var meditation = player.Actions.Meditation;
                float size = 3.45f, lookUp = .56f;
                if (meditation != null)
                {
                    float power = meditation.Path.Intensity;
                    // On impact pull out into a wide shot, push toward the focal point, then release.
                    float wide = meditation.Finale;
                    if (meditation.SpiritTrial && (meditation.Manifesting || meditation.WatchingStorm ||
                        meditation.Phase == Core.CultivationPhase.Thunder))
                    {
                        var rite = meditation.Rite;
                        // Widen to show all eight seats, then follow their light back into the player's body.
                        float far = rite.Window(0, 1.51f, 2.81f, 4.28f);
                        float pull = rite.Window(25.65f, 26.72f, 28.77f, 29.94f);
                        float ceremony = meditation.Manifesting ? wide : 1f;
                        size = Mathf.Lerp(size, 5.72f + 3.4f*far + 3.43f*rite.Mirror + 4.48f*rite.Array
                            - 6.75f*rite.CloseUp + 3.1f*pull, ceremony);
                        lookUp = Mathf.Lerp(lookUp, 1.08f + .56f*rite.Mirror + .2f*rite.Array
                            + 2.16f*rite.Giant + 1.01f*pull, ceremony);
                    }
                    else if (meditation.Revelation)
                    {
                        // Follow the ascending pearl or opening gate in one continuous camera move.
                        float rise = Mathf.SmoothStep(0,1,meditation.TimeInPhase/meditation.CrestTime);
                        float frame = wide*(1-meditation.Homecoming);
                        float overhead = meditation.Path.To switch
                        {
                            Core.Realm.KetDan => .51f, Core.Realm.NguyenAnh => .64f,
                            Core.Realm.LuyenHu => .43f, Core.Realm.ChanTien => .72f,
                            _ => .14f + .21f*power
                        };
                        size += frame*(.16f+.36f*power + rise*(.38f*power-.21f));
                        lookUp += frame*overhead*rise;
                    }
                    else size += wide*(.16f+.36f*power);
                }
                halfH = Mathf.Lerp(halfH, size, focus);
                lead = Mathf.Lerp(lead, lookUp, focus);
            }
            var goal = new Vector2(hero.x, hero.y + lead);
            if (backdrop == null)
                CanhDinh.Frame(player.transform.position, cast.Casting || cast.Manifesting || player.Actions.Attacking,
                    meditationFocus > 0f, view, zoomRange, ref goal, ref halfH);
            view.orthographicSize = halfH;
            float halfW = halfH * view.aspect;
            // không cho camera ra ngoài phần nền đang nạp (thế giới mở: hợp của các vùng)
            if (WorldGround.TryBounds(out Rect r))
                goal = new Vector2(Clamp(goal.x, r.xMin, r.xMax, halfW), Clamp(goal.y, r.yMin, r.yMax, halfH));
            Vector2 at = placed
                ? Vector2.Lerp(cameraAt, goal, 1f - Mathf.Exp(-Time.deltaTime * follow))
                : goal;
            // Khi phóng sát, giữ cả đầu lẫn chân trong khung lúc vượt vách giữa hai tầng.
            float low = feetY + CharacterHeight - halfH * .82f;
            float high = feetY + halfH * .72f;
            at.y = Clamp(Mathf.Clamp(at.y, low, high), r.yMin, r.yMax, halfH);
            cameraAt = at;
            // Camera dừng đúng điểm màn hình: cảnh, người, quái cùng dời một lượt, điểm vẽ không nhấp nháy khi đi.
            if (HinhPixel.On)
            {
                float point = 2f * halfH / Mathf.Max(1, view.pixelHeight);
                at = new Vector2(Mathf.Round(at.x / point) * point, Mathf.Round(at.y / point) * point);
            }
            view.transform.SetPositionAndRotation(new Vector3(at.x, at.y, -CameraBack), Quaternion.identity);
        }

        /// <summary>
        /// Phóng gần, đẩy xa theo nấc: mỗi nấc con lăn làm điểm vẽ to thêm hay nhỏ đi đúng một điểm màn hình (1080p có
        /// bốn nấc). Mức lẻ ở giữa thì điểm to điểm nhỏ xen nhau.
        /// </summary>
        private void StepZoom(float scroll, float keys)
        {
            int tall = Mathf.Max(1, view.pixelHeight), steps = 0;
            // bàn di chuột gửi nhiều mẩu nhỏ: gom đủ một nấc mới đổi
            wheel = scroll * wheel < 0f ? scroll : wheel + scroll;
            if (Mathf.Abs(wheel) >= 0.99f)
            {
                steps = Mathf.RoundToInt(wheel);
                wheel = 0f;
            }
            keyRepeat = Mathf.Abs(keys) < 0.1f ? 0f : keyRepeat - Time.deltaTime;
            if (Mathf.Abs(keys) >= 0.1f && keyRepeat <= 0f)
            {
                steps += keys > 0f ? 1 : -1;
                keyRepeat = 0.28f;
            }
            if (steps == 0 && tall == pixelScreen)
                return;
            // đổi cỡ cửa sổ thì giữ tầm nhìn gần như cũ, tìm lại nấc hợp với cỡ mới
            float wanted = steps == 0 ? targetZoom : HinhPixel.ZoomFor(Mathf.Max(1, pixelSize + steps), tall);
            pixelScreen = tall;
            pixelSize = HinhPixel.SizeFor(wanted, zoomRange, tall);
            targetZoom = HinhPixel.ZoomFor(pixelSize, tall);
        }

        private static float Clamp(float centre, float min, float max, float extent) =>
            extent * 2f >= max - min ? (min + max) * 0.5f : Mathf.Clamp(centre, min + extent, max - extent);
    }
}
