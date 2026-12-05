using UnityEngine;
using UnityEngine.InputSystem;

namespace PhamNhanVanDao.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField, Min(0f)] private float moveSpeed = 4.5f;

        private InputAction moveAction;
        private Rigidbody2D body;

        public Vector2 MoveInput { get; private set; }
        public Vector2 Velocity => body.linearVelocity;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            moveAction = inputActions.FindAction("Player/Move", throwIfNotFound: true).Clone();
        }

        private void OnEnable()
        {
            moveAction.Enable();
        }

        private void OnDisable()
        {
            moveAction.Disable();
            MoveInput = Vector2.zero;
            body.linearVelocity = Vector2.zero;
        }

        private void FixedUpdate()
        {
            MoveInput = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
            body.linearVelocity = MoveInput * moveSpeed;
        }

        private void OnDestroy()
        {
            moveAction?.Dispose();
        }
    }
}
