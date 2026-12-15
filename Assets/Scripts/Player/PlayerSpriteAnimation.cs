using UnityEngine;

namespace PhamNhanVanDao.Player
{
    [DefaultExecutionOrder(-10)] // chọn khung hình trước khi TongMonView đặt kiếm ở LateUpdate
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

        // Điểm nắm trên Hero_Locomotion, đo theo pixel từ góc dưới trái mỗi ô 160 x 144.
        // Mỗi hàng lần lượt là tư thế đứng và ba khung bước chân.
        private static readonly Vector2[,] Grips =
        {
            { new(85, 47), new(74, 56), new(65, 54), new(51, 58) },
            { new(43, 48), new(40, 60), new(46, 57), new(36, 59) },
            { new(66, 46), new(42, 63), new(46, 67), new(40, 64) },
            { new(67, 47), new(89, 63), new(84, 62), new(89, 67) }
        };

        internal Vector3 Grip
        {
            get
            {
                var current = spriteRenderer.sprite;
                int row = Mathf.Abs(Heading.x) > Mathf.Abs(Heading.y)
                    ? (Heading.x > 0 ? 3 : 2) : (Heading.y > 0 ? 1 : 0);
                int column = 0;
                for (int i = 0; i < Mathf.Min(3, facing.walk.Length); i++)
                    if (current == facing.walk[i]) { column = i + 1; break; }
                return transform.TransformPoint((Grips[row, column] - current.pivot) / current.pixelsPerUnit);
            }
        }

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
                if (action.Attacking)
                {
                    float t = action.StrikePhase;
                    pose = action.Combat.Move switch
                    {
                        0 => t < .24f ? 1 : t < .62f ? 0 : 2,
                        1 => t < .23f ? 2 : t < .64f ? 1 : 0,
                        _ => t < .26f ? -1 : t < .68f ? 2 : 1
                    };
                }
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
