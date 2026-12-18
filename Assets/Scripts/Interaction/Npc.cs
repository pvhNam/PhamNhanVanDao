using System;
using System.Collections.Generic;
using PhamNhanVanDao.Player;
using PhamNhanVanDao.World;
using UnityEngine;

namespace PhamNhanVanDao.Interaction
{
    /// <summary>
    /// Người trong tông môn: đứng một chỗ (có va chạm ở chân), quay mặt về phía người chơi khi lại gần, bấm E để nói
    /// chuyện. Đối tượng này nằm trên mặt bằng như nhân vật chính; hình (<see cref="SpriteRenderer"/> con) được dựng đứng
    /// vào cảnh Thanh Huyền Tông theo độ cao mặt đất, bị nhà cửa đứng trước che đúng, tối đi trong bóng râm. Ở scene
    /// phẳng (không có <see cref="TongMonView"/>) hình đứng ngay tại chỗ.
    /// Lời thoại nằm trong một <see cref="DialogueData"/>. Hệ thống nhiệm vụ đặt <see cref="Script"/> để thay lời một lần
    /// trò chuyện (giao việc, nghe báo tin) và <see cref="VerbFor"/> để đổi chữ trên lời nhắc; <see cref="Talked"/> báo
    /// người chơi đã nói chuyện xong với ai (theo <see cref="Id"/>).
    /// </summary>
    public sealed class Npc : Interactable
    {
        public enum Facing { Down, Up, Left, Right }

        [Tooltip("Mã cố định để nhiệm vụ, lưu game nhận ra NPC này (không dấu, không khoảng trắng).")]
        [SerializeField] private string id = "npc";
        [SerializeField] private string displayName = "Đệ tử";
        [SerializeField] private string verb = "Trò chuyện";
        [SerializeField] private DialogueData dialogue;
        [Header("Hình")]
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Sprite down;
        [SerializeField] private Sprite up;
        [SerializeField] private Sprite left;
        [SerializeField] private Sprite right;
        [Tooltip("Hướng nhìn khi không có ai ở gần.")]
        [SerializeField] private Facing facing = Facing.Down;
        [Tooltip("Người chơi tới gần chừng này thì quay mặt về phía họ.")]
        [SerializeField, Min(0f)] private float noticeRange = 3.5f;
        [Tooltip("Màu hình khi đứng trong bóng râm lúc ban ngày (như nhân vật chính).")]
        [SerializeField] private Color shadeTint = new Color(0.62f, 0.66f, 0.78f);

        /// <summary>Người chơi vừa nói chuyện xong với một NPC.</summary>
        public static event Action<Npc> Talked;

        /// <summary>Lời nói thay lời thoại thường cho một lần trò chuyện, và việc làm khi nói xong.</summary>
        internal sealed class Talk
        {
            public IReadOnlyList<DialogueData.Line> Lines;
            public Action Done;
        }

        /// <summary>Hỏi NPC có lời riêng cho lần nói chuyện này không (nhiệm vụ đặt vào). Trả null là nói lời thường.</summary>
        internal static Func<Npc, Talk> Script;

        /// <summary>Chữ trên lời nhắc thay cho <see cref="Verb"/> thường (ví dụ "Nhận nhiệm vụ"). Trả null là chữ thường.</summary>
        internal static Func<Npc, string> VerbFor;

        // Project tắt nạp lại domain khi bấm Play: bỏ người nghe và lời thay của lần chơi trước.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearStatics()
        {
            Talked = null;
            Script = null;
            VerbFor = null;
        }

        private Transform player;
        private DayNightCycle sky;
        private Vector3 headAnchor;
        private float sunlight = 1f;
        private bool inScene;

        public string Id => id;
        /// <summary>Hướng NPC nhìn khi đứng yên: chỗ người chơi đứng nói chuyện là phía trước mặt.</summary>
        internal Facing Rest => facing;
        internal Sprite Portrait => down;
        internal SpriteRenderer Image => body;
        public override string Title => displayName;
        public override string Verb => VerbFor?.Invoke(this) ?? verb;
        public override Vector3 PromptAnchor => headAnchor;
        public override bool CanInteract => base.CanInteract && !IsTalking && dialogue != null;

        /// <summary>Lời thoại lần nói chuyện tới (nhiệm vụ có thể đổi).</summary>
        public DialogueData Dialogue
        {
            get => dialogue;
            set => dialogue = value;
        }

        public bool IsTalking { get; private set; }

        public void Configure(string npcId, string name, DialogueData lines, SpriteRenderer image,
            Sprite faceDown, Sprite faceUp, Sprite faceLeft, Sprite faceRight, Facing rest)
        {
            id = npcId;
            displayName = name;
            dialogue = lines;
            body = image;
            down = faceDown;
            up = faceUp;
            left = faceLeft;
            right = faceRight;
            facing = rest;
            Turn(rest);
        }

        private void Start()
        {
            sky = FindAnyObjectByType<DayNightCycle>();
            var hero = FindAnyObjectByType<PlayerController>();
            player = hero != null ? hero.transform : null;
            Place();
            Turn(facing);
        }

        /// <summary>Đặt hình vào cảnh (gọi lại nếu dời NPC đi chỗ khác).</summary>
        public void Place()
        {
            if (body == null)
                return;
            Vector2 plan = transform.position;
            inScene = TongMonView.Active != null;
            Vector3 ground = inScene ? TongMonView.GroundPoint(plan) : (Vector3)plan;
            PlaceImage(body.transform, ground, inScene);
            if (inScene)
                sunlight = Mathf.InverseLerp(0.25f, 0.85f, TongMonView.SunAt(plan));
            headAnchor = ground + Vector3.up * (TongMonView.CharacterHeight + .10f);
        }

        // Dùng chung cho NPC gốc và các bản sao đứng ở đài bái sư, các phong.
        internal void PlaceImage(Transform image, Vector3 ground, bool project)
        {
            var idle = down ? down : body.sprite;
            // Đài sen của Trưởng Lão nằm dưới tâm chân. Tính cả bệ, bỏ quầng sáng.
            bool pedestal = idle && idle.texture.name == "TruongLao_Color";
            const float seatedPixels = 117f, basePixel = 15f;
            var scale = TongMonView.StandingScale(idle, pedestal ? seatedPixels : 0f);
            float lift = pedestal ? (idle.pivot.y - basePixel) * scale.y / idle.pixelsPerUnit : 0f;
            if (project)
            {
                TongMonView.Stand(image, ground + Vector3.up * lift, scale);
            }
            else
            {
                image.localPosition = Vector3.up * lift;
                image.localScale = scale;
            }
        }

        private void LateUpdate()
        {
            if (player != null && !IsTalking)
            {
                Vector2 toPlayer = (Vector2)player.position - Position;
                Turn(toPlayer.magnitude <= noticeRange ? FacingOf(toPlayer) : facing);
            }
            if (body != null && inScene)
            {
                float night = sky != null ? sky.Darkness : 0f;
                body.color = Color.Lerp(shadeTint, Color.white, Mathf.Lerp(sunlight, 1f, night));
            }
        }

        public override void Interact(PlayerInteractor who)
        {
            DialogueBox box = DialogueBox.Instance;
            if (box == null)
            {
                Debug.LogWarning("Scene chưa có hộp thoại (DialogueBox trên Canvas).", this);
                return;
            }
            Talk talk = Script?.Invoke(this);
            IsTalking = true;
            Turn(FacingOf((Vector2)who.transform.position - Position));
            box.Show(talk != null ? talk.Lines : dialogue != null ? dialogue.Lines : null, displayName, who.Player, () =>
            {
                IsTalking = false;
                talk?.Done?.Invoke();
                Talked?.Invoke(this);
            });
        }

        private void Turn(Facing to)
        {
            if (body == null)
                return;
            Sprite sprite = to switch
            {
                Facing.Up => up,
                Facing.Left => left,
                Facing.Right => right,
                _ => down,
            };
            if (sprite != null && body.sprite != sprite)
                body.sprite = sprite;
        }

        private static Facing FacingOf(Vector2 direction) =>
            Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
                ? (direction.x > 0f ? Facing.Right : Facing.Left)
                : (direction.y > 0f ? Facing.Up : Facing.Down);
    }
}
