using PhamNhanVanDao.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PhamNhanVanDao.Interaction
{
    /// <summary>
    /// Gắn lên nhân vật chính: tìm thứ tương tác được (<see cref="Interactable"/>) gần nhất trong tầm, hiện lời nhắc
    /// "[E] ..." trên nó và bấm E (tay cầm: nút trên) thì tương tác. Không tìm khi nhân vật đang bị khoá
    /// (mở bản đồ, đang nói chuyện).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [Tooltip("Lấy hành động Player/Interact (E, nút trên tay cầm); thiếu thì dùng E và nút trên.")]
        [SerializeField] private InputActionAsset inputActions;

        private PlayerController player;
        private PlayerSpriteAnimation look;
        private InputAction interact;

        public PlayerController Player => player;

        /// <summary>Thứ lời nhắc E đang chỉ vào, hoặc null.</summary>
        public Interactable Target { get; private set; }

        public void Configure(InputActionAsset actions)
        {
            inputActions = actions;
        }

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            look = GetComponentInChildren<PlayerSpriteAnimation>(true);
            InputAction found = inputActions != null ? inputActions.FindAction("Player/Interact", throwIfNotFound: false) : null;
            if (found != null)
            {
                interact = found.Clone();
            }
            else
            {
                interact = new InputAction("Tương tác", InputActionType.Button);
                interact.AddBinding("<Keyboard>/e");
                interact.AddBinding("<Gamepad>/buttonNorth");
            }
        }

        private void OnEnable()
        {
            interact.Enable();
        }

        private void OnDisable()
        {
            interact.Disable();
            Target = null;
            if (DialogueBox.Instance != null)
                DialogueBox.Instance.SetPrompt(null);
        }

        private void OnDestroy()
        {
            interact?.Dispose();
        }

        private void Update()
        {
            // phím E vừa đóng hộp thoại thì không mở lại ngay trong cùng khung hình
            bool free = player.enabled && !DialogueBox.IsOpen && Time.frameCount != DialogueBox.ClosedFrame;
            Target = free ? FindNearest() : null;
            if (DialogueBox.Instance != null)
                DialogueBox.Instance.SetPrompt(Target != null && Target.HasOwnPrompt ? null : Target);
            // bấm là được (hành động Interact trong InputSystem_Actions có kiểu giữ, nhưng ở đây không cần giữ)
            if (Target != null && interact.WasPressedThisFrame())
            {
                Interactable target = Target;
                Face(target.Position);
                target.Interact(this);
            }
        }

        /// <summary>Quay mặt nhân vật về phía một điểm trên mặt bằng.</summary>
        public void Face(Vector2 point)
        {
            if (look != null)
                look.Face(point - (Vector2)transform.position);
        }

        private Interactable FindNearest()
        {
            Vector2 feet = transform.position;
            Interactable best = null;
            float bestDistance = float.MaxValue;
            foreach (Interactable candidate in Interactable.All)
            {
                if (!candidate.CanInteract)
                    continue;
                float d = Vector2.Distance(feet, candidate.Position);
                if (d <= candidate.Range && d < bestDistance)
                {
                    best = candidate;
                    bestDistance = d;
                }
            }
            return best;
        }
    }
}
