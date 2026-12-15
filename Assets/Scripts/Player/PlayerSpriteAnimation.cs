using UnityEngine;

namespace PhamNhanVanDao.Player
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PlayerSpriteAnimation : MonoBehaviour
    {
        [System.Serializable]
        private struct DirectionSprites
        {
            public Sprite idle;
            public Sprite[] walk;
        }

        [SerializeField] private PlayerController player;
        [SerializeField] private DirectionSprites down;
        [SerializeField] private DirectionSprites up;
        [SerializeField] private DirectionSprites left;
        [SerializeField] private DirectionSprites right;
        [SerializeField] private DirectionSprites upLeft;
        [SerializeField] private DirectionSprites upRight;
        [SerializeField] private DirectionSprites downLeft;
        [SerializeField] private DirectionSprites downRight;
        [SerializeField, Min(1f)] private float framesPerSecond = 7f;

        private SpriteRenderer spriteRenderer;
        private DirectionSprites facing;
        private float walkTime;
        internal Sprite Portrait => down.idle;
        internal Vector2 Heading { get; private set; } = Vector2.down;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            facing = down;
        }

        /// <summary>Quay mặt về một hướng trên mặt bằng (khi nói chuyện với ai đó); giữ nguyên tới lần đi tiếp theo.</summary>
        public void Face(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f)
                return;
            Heading = direction.normalized;
            // Each facing spans 45 degrees, including on analog sticks.
            const float diagonalThreshold = 0.38268343f; // sin(22.5°)
            if (Mathf.Abs(Heading.x) > diagonalThreshold && Mathf.Abs(Heading.y) > diagonalThreshold)
            {
                DirectionSprites diagonal = Heading.y > 0f
                    ? (Heading.x > 0f ? upRight : upLeft)
                    : (Heading.x > 0f ? downRight : downLeft);
                if (diagonal.idle != null)
                {
                    facing = diagonal;
                    return;
                }
            }

            facing = Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
                ? (direction.x > 0f ? right : left)
                : (direction.y > 0f ? up : down);
        }

        private void LateUpdate()
        {
            Vector2 input = player.MoveInput;
            var action = player.Actions;
            if (action != null && action.Attacking) Face(action.Facing);
            else if (input.sqrMagnitude > .01f) Face(input);

            if (action != null && (action.Attacking || action.Jumping || action.Riding))
            {
                int pose = -1;
                if (action.Attacking) pose = action.StrikePhase < .18f ? 2 : action.StrikePhase < .71f ? 0 : 1;
                else if (action.Jumping) pose = action.JumpPhase < .33f ? 0 : action.JumpPhase < .75f ? 2 : 1;
                spriteRenderer.sprite = pose >= 0 && pose < facing.walk.Length ? facing.walk[pose] : facing.idle;
                walkTime = 0;
                return;
            }

            if (player.Velocity.sqrMagnitude < 0.01f || facing.walk.Length == 0)
            {
                walkTime = 0f;
                spriteRenderer.sprite = facing.idle;
                return;
            }

            // khinh công: the legs move faster too
            float frameTime = 1f / (framesPerSecond * (player.IsSprinting ? 1.7f : 1f));
            walkTime = (walkTime + Time.deltaTime) % (frameTime * facing.walk.Length);
            int frame = Mathf.Min((int)(walkTime / frameTime), facing.walk.Length - 1);
            spriteRenderer.sprite = facing.walk[frame];
        }
    }
}
