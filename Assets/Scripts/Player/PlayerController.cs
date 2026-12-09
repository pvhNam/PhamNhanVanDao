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

        private InputAction moveAction;
        private InputAction sprintAction;
        private Rigidbody2D body;

        public Vector2 MoveInput { get; private set; }
        public Vector2 Velocity => body.linearVelocity;

        /// <summary>Running with khinh công right now (the key is held and the player is moving).</summary>
        public bool IsSprinting { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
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
            moveAction.Enable();
            sprintAction.Enable();
        }

        private void OnDisable()
        {
            moveAction.Disable();
            sprintAction.Disable();
            MoveInput = Vector2.zero;
            IsSprinting = false;
            body.linearVelocity = Vector2.zero;
        }

        private void FixedUpdate()
        {
            MoveInput = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
            IsSprinting = sprintAction.IsPressed() && MoveInput.sqrMagnitude > 0.01f;
            body.linearVelocity = MoveInput * (moveSpeed * (IsSprinting ? khinhCongMultiplier : 1f));
        }

        /// <summary>Put the player down somewhere else at once (a teleport array).</summary>
        public void TeleportTo(Vector2 position)
        {
            body.linearVelocity = Vector2.zero;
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
