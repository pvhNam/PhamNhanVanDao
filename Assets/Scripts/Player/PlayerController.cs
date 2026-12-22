using PhamNhanVanDao.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PhamNhanVanDao.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField, Min(0f)] private float moveSpeed = 4.5f;
        [Tooltip("Khinh công: hold Shift (or the gamepad's left stick) to run this many times faster.")]
        [SerializeField, Min(1f)] private float khinhCongMultiplier = 1.9f;
        [Tooltip("Linh lực tốn cho mỗi lần dùng khinh công (mỗi lần nhấn giữ Shift mà chạy).")]
        [SerializeField, Min(0f)] private float khinhCongQi = 1f;

        private InputAction moveAction;
        private InputAction sprintAction;
        private Rigidbody2D body;
        // lần giữ Shift này đã trả linh lực, hay đã bị từ chối vì thiếu (thả Shift ra mới thử lại)
        private bool sprintPaid, sprintRefused;
        internal HeroActions Actions { get; private set; }

        public Vector2 MoveInput { get; private set; }
        public Vector2 Velocity => body.linearVelocity;

        /// <summary>Running with khinh công right now (the key is held and the player is moving).</summary>
        public bool IsSprinting { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            if (TryGetComponent<World.TongMonView>(out var view))
                Actions = new HeroActions(view, GetComponentInChildren<PlayerSpriteAnimation>(true));
            moveAction = inputActions.FindAction("Player/Move", throwIfNotFound: true).Clone();
            InputAction sprint = inputActions.FindAction("Player/Sprint", throwIfNotFound: false);
            if (sprint != null)
            {
                sprintAction = sprint.Clone();
            }
            else
            {
                sprintAction = new InputAction("Khinh công", InputActionType.Button);
                sprintAction.AddBinding("<Keyboard>/leftShift");
                sprintAction.AddBinding("<Gamepad>/leftStickPress");
            }

            if (GetComponent<AfterImageTrail>() == null)
                gameObject.AddComponent<AfterImageTrail>();
        }

        private void OnEnable()
        {
            Actions?.Resume();
            moveAction.Enable();
            sprintAction.Enable();
        }

        private void OnDisable()
        {
            Actions?.Combat.Cancel();
            moveAction.Disable();
            sprintAction.Disable();
            MoveInput = Vector2.zero;
            IsSprinting = false;
            body.linearVelocity = Vector2.zero;
        }

        private void Update()
        {
            Actions?.Tick(moveAction.ReadValue<Vector2>());
            // đang ngự kiếm thì linh lực bị kiếm hút dần, không hồi
            if (Actions == null || !Actions.Flying)
                SaveGame.Player.RegenerateQi(Time.deltaTime);
            SaveGame.Player.RegenerateHp(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            MoveInput = Actions?.Combat.Down == true ? Vector2.zero : Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
            bool held = sprintAction.IsPressed(), moving = MoveInput.sqrMagnitude > 0.01f;
            if (!held)
                sprintPaid = sprintRefused = false;
            else if (moving && !sprintPaid && !sprintRefused)
                (sprintPaid, sprintRefused) = SaveGame.Player.TrySpendQi(khinhCongQi) ? (true, false) : (false, true);
            IsSprinting = held && moving && sprintPaid;
            float sprint = IsSprinting ? khinhCongMultiplier : 1f;
            body.linearVelocity = Actions?.Velocity(MoveInput, moveSpeed, sprint) ?? MoveInput * (moveSpeed * sprint);
        }

        /// <summary>Put the player down somewhere else at once (a teleport array).</summary>
        public void TeleportTo(Vector2 position)
        {
            body.linearVelocity = Vector2.zero;
            Actions?.Reset();
            body.position = position;
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            Physics2D.SyncTransforms();
        }

        private void OnDestroy()
        {
            moveAction?.Dispose();
            sprintAction?.Dispose();
        }
    }
}
