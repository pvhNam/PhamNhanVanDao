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
        [SerializeField, Min(1f)] private float framesPerSecond = 7f;

        private SpriteRenderer spriteRenderer;
        private DirectionSprites facing;
        private float walkTime;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            facing = down;
        }

        private void LateUpdate()
        {
            Vector2 input = player.MoveInput;
            if (input.sqrMagnitude > 0.01f)
            {
                facing = Mathf.Abs(input.x) > Mathf.Abs(input.y)
                    ? (input.x > 0f ? right : left)
                    : (input.y > 0f ? up : down);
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
