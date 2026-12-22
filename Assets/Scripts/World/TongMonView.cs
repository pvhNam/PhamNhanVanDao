using PhamNhanVanDao.Player;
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
        private static readonly float Sin = Mathf.Sin(Elevation * Mathf.Deg2Rad);
        private static readonly float Cos = Mathf.Cos(Elevation * Mathf.Deg2Rad);
        private const float CameraBack = 500f;
        // hình nhân vật nhích về phía camera chừng này (độ sâu) để cỏ, mép lát sát chân không cắt bàn chân
        private const float FeetBias = 0.18f;

        [SerializeField] private TongMonBackdrop backdrop;
        [SerializeField] private Camera view;
        [Header("Camera")]
        [SerializeField, Min(1f)] private float zoom = 8f;
        [SerializeField] private Vector2 zoomRange = new Vector2(5f, 13f);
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
        private Material groundedMaterial, airborneMaterial, dressedMaterial;
        private SpriteRenderer body;
        private Vector3 spriteScale;
        private Color bodyColor = Color.white;
        private Transform shadow;
        private SpriteRenderer shadowRenderer;
        private Vector3 shadowScale;
        private Color shadowColor;
        private DayNightCycle sky;
        private InputAction scrollAction;
        private InputAction keyZoomAction;
        private float targetZoom;
        private Vector2 lastFeet;
        private float sun = 1f;
        private float height;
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

        /// <summary>Nền đặt sẵn trong scene (tông môn); null ở thế giới mở, nơi các vùng nạp dần.</summary>
        public TongMonBackdrop Backdrop => backdrop;

        public Camera View => view;

        public void Configure(TongMonBackdrop scenery, Camera camera)
        {
            backdrop = scenery;
            view = camera;
        }

        private void Awake()
        {
            var animation = GetComponentInChildren<PlayerSpriteAnimation>(true);
            // thế giới mở không có nền sẵn trong scene: các vùng nạp sau (WorldStreamer)
            if (view == null || animation == null)
            {
                Debug.LogError("Góc nhìn nền render sẵn: thiếu camera hoặc hình nhân vật.", this);
                enabled = false;
                return;
            }
            Active = this;
            player = GetComponent<PlayerController>();
            sprite = animation.transform;
            body = sprite.GetComponent<SpriteRenderer>();
            bodyColor = body.color;
            // đứng sau bờ dốc, tảng đá: phần thân bị che hiện thành bóng mờ, không mất hút
            HinhXuyen.Attach(body);
            groundedMaterial = body.sharedMaterial;
            dressedMaterial = new Material(Resources.Load<Shader>("SkillTrial/AirborneHero"));
            dressedMaterial.SetFloat("_Lift", 0);
            airborneMaterial = new Material(Resources.Load<Shader>("SkillTrial/AirborneHero"));
            spriteScale = sprite.localScale;
            Transform found = transform.Find("Shadow");
            if (found != null && found.TryGetComponent(out shadowRenderer))
            {
                shadow = found;
                shadow.gameObject.SetActive(true);
                shadowRenderer.sprite = AmbienceSprites.SoftDot;
                shadowScale = new Vector3(.91f, .36f, 1);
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

        private void OnEnable()
        {
            scrollAction?.Enable();
            keyZoomAction?.Enable();
        }

        private void OnDisable()
        {
            scrollAction?.Disable();
            keyZoomAction?.Disable();
        }

        private void OnDestroy()
        {
            effects?.Dispose();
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
            float ground = WorldGround.HeightAt(feet);
            // độ cao dưới chân đổi quá xa trong một khung: nền vùng chỗ tới vừa nạp xong (trước đó chưa có nền, độ cao
            // tạm là 0). Đặt ngay như lúc dịch chuyển; trượt dần thì lên núi cao (Huyền Tinh ~35 m) nhân vật trượt cả
            // chục mét trên màn hình, bị nền che suốt đoạn đó. Bậc thang, dốc đi bộ không đổi tới mức này mỗi khung.
            if (placed && Mathf.Abs(ground - height) > MaxStep)
            {
                placed = false;
                WorldLook.SnapFades();
            }
            // lên xuống bậc thang mượt, không giật theo từng ô lưới
            height = placed ? Mathf.MoveTowards(height, ground, Time.deltaTime * 12f) : ground;
            var action = player.Actions;
            float lift = action.Altitude;
            int outfit = action.Bag.robe;
            Material poseMaterial = lift > 0 ? airborneMaterial : outfit == 0 ? groundedMaterial : dressedMaterial;
            if (poseMaterial != groundedMaterial && poseMaterial.GetFloat("_Robe") != outfit)
                poseMaterial.SetFloat("_Robe", outfit);
            if (body.sharedMaterial != poseMaterial) body.sharedMaterial = poseMaterial;
            if (shadowRenderer) shadowRenderer.enabled = lift > 0;
            Vector3 floor = ToView(feet, height);
            Vector3 onScreen = ToView(feet, height + lift);

            // hình đứng thẳng trong cảnh: nghiêng ra sau 30° rồi giãn lại để trên màn hình vẫn đúng cỡ
            Stand(sprite, onScreen, spriteScale);
            float lean = action.Attacking ? action.Extension * action.Facing.x * 17 : 0;
            if (lean != 0) sprite.rotation *= Quaternion.Euler(0,0,-lean);
            if (action.Landing > 0) sprite.localScale *= 1 - .1f * action.Landing;
            effects ??= new HeroActionView(transform, action);
            effects.Draw(onScreen, floor, player.Velocity.magnitude);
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
                image.min.y, image.center.x + half, image.max.y - image.size.y * 0.08f), height + lift);
            Shade(feet);
            MoveCamera(Vector3.Lerp(floor, onScreen, .22f));
            placed = true;
        }

        /// <summary>Tối đi trong bóng nhà, bóng cây lúc ban ngày; bóng dưới chân nhạt đi khi đã đứng trong râm.</summary>
        private void Shade(Vector2 feet)
        {
            float lit = Mathf.InverseLerp(0.25f, 0.85f, WorldGround.SunAt(feet));
            // vừa dịch chuyển thì đặt ngay độ tối theo chỗ mới
            sun = placed ? Mathf.MoveTowards(sun, lit, Time.deltaTime * 2.5f) : lit;
            float night = sky != null ? sky.Darkness : 0f;
            float k = Mathf.Lerp(sun, 1f, night);
            body.color = bodyColor * Color.Lerp(shadeTint, Color.white, k);
            if (shadowRenderer != null)
            {
                Color c = shadowColor;
                c.a *= Mathf.Lerp(1,.68f,player.Actions.Altitude / 2.5f) * Mathf.Lerp(0.45f, 1f, sun) * Mathf.Lerp(1f, 0.5f, night);
                shadowRenderer.color = c;
            }
        }

        private void MoveCamera(Vector3 hero)
        {
            // một nấc con lăn: ±120 (Windows) hoặc ±1 (đã chuẩn hoá); phím giữ thì phóng liên tục
            float scroll = scrollAction.ReadValue<float>();
            if (Mathf.Abs(scroll) > 10f)
                scroll /= 120f;
            float keys = keyZoomAction.ReadValue<float>();
            targetZoom = Mathf.Clamp(targetZoom - scroll * 0.9f - keys * Time.deltaTime * 6f, zoomRange.x, zoomRange.y);
            zoom = Mathf.Lerp(zoom, targetZoom, 1f - Mathf.Exp(-Time.deltaTime * 10f));
            view.orthographicSize = zoom;

            float halfH = zoom, halfW = zoom * view.aspect;
            var goal = new Vector2(hero.x, hero.y + lookAbove);
            // không cho camera ra ngoài phần nền đang nạp (thế giới mở: hợp của các vùng)
            if (WorldGround.TryBounds(out Rect r))
                goal = new Vector2(Clamp(goal.x, r.xMin, r.xMax, halfW), Clamp(goal.y, r.yMin, r.yMax, halfH));
            Vector3 now = view.transform.position;
            Vector2 at = placed
                ? Vector2.Lerp(now, goal, 1f - Mathf.Exp(-Time.deltaTime * follow))
                : goal;
            view.transform.SetPositionAndRotation(new Vector3(at.x, at.y, -CameraBack), Quaternion.identity);
        }

        private static float Clamp(float centre, float min, float max, float extent) =>
            extent * 2f >= max - min ? (min + max) * 0.5f : Mathf.Clamp(centre, min + extent, max - extent);
    }
}
