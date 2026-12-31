using UnityEngine;
using PhamNhanVanDao.World;
using PhamNhanVanDao.SkillTrial;

namespace PhamNhanVanDao.Player
{
    internal enum BattlePose { Ready, High, Strike, Low, Lunge }

    [DefaultExecutionOrder(-10)] // chọn khung hình trước khi TongMonView đặt kiếm ở LateUpdate
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PlayerSpriteAnimation : MonoBehaviour
    {
        [System.Serializable]
        private struct AttackFrame
        {
            public Sprite sprite;
            public Vector2 grip; // Pixel từ góc dưới trái của khung hình.
        }

        [System.Serializable]
        private struct DirectionSprites
        {
            public Sprite idle;
            public Sprite[] walk;
            public AttackFrame high, strike, low, lunge;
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
        internal enum Row { Down, Up, Left, Right, UpLeft, UpRight, DownLeft, DownRight }
        private Row row;
        private readonly Vector3[] standingScales = new Vector3[(int)Row.DownRight + 1];
        private bool flatMap;
        internal Vector3 StandingScale => standingScales[(int)row];
        private BodyFrame current;
        private float walkTime;
        internal Sprite NetworkFrame { get; private set; }
        internal static Vector2 ProfileGrip(int step) => Hands[(int)Row.Right,step];
        internal Sprite Portrait => down.idle;
        internal void CollectFrames(System.Collections.Generic.Dictionary<string, (Sprite sprite, Row row)> frames)
        {
            int index = 0;
            void Add(Sprite sprite) { if (sprite) frames[sprite.name] = (sprite,(Row)index); }
            LotusRider.Register(Add);
            foreach (var dir in new[] { down, up, left, right, upLeft, upRight, downLeft, downRight })
            {
                Add(dir.idle);
                foreach (var sprite in dir.walk) Add(sprite);
                Add(dir.high.sprite);
                Add(dir.strike.sprite);
                Add(dir.low.sprite);
                Add(dir.lunge.sprite);
                index++;
            }
        }
        internal Vector2 Heading { get; private set; } = Vector2.down;

        // Keep the sprite and its two hand sockets together. World positions are
        // evaluated only after TongMonView has applied lift, tilt and scale.
        internal readonly struct BodyFrame
        {
            public readonly Sprite Sprite;
            public readonly Vector2 Main, Other;
            public BodyFrame(Sprite sprite, Vector2 main, Vector2 other)
            {
                Sprite = sprite;
                Main = main;
                Other = other;
            }
        }

        // Rows follow Row. Each entry stores both hands (xy, zw) measured from
        // the lower left of the idle frame, then the three running frames.
        private static readonly Vector4[,] Hands =
        {
            { new(43,47,85,47), new(38,63,74,56), new(45,55,83,58), new(51,58,86,64) },
            { new(85,48,43,48), new(85,68,40,60), new(85,55,46,57), new(85,69,37,60) },
            { new(66,46,48,49), new(42,63,80,49), new(46,67,78,51), new(40,64,68,50) },
            { new(67,47,84,49), new(89,63,51,52), new(84,62,57,51), new(89,67,62,53) },
            { new(44,47,83,55), new(38,72,86,62), new(47,59,84,52), new(42,74,86,62) },
            { new(84,47,45,55), new(90,72,42,62), new(81,59,44,52), new(86,74,42,62) },
            { new(77,43,46,53), new(87,58,44,64), new(84,54,47,58), new(93,66,52,62) },
            { new(51,43,82,53), new(41,58,84,64), new(44,54,81,58), new(35,66,76,62) }
        };

        // Hero_Attack already stores the striking fist in the scene. The other
        // hand stays at the far sleeve when the torso hides it.
        private static readonly Vector2[,] AttackOffHand =
        {
            { new(92,53), new(94,63), new(105,61), new(114,65) },
            { new(52,52), new(51,53), new(47,42), new(51,50) },
            { new(46,59), new(60,50), new(61,44), new(50,47) },
            { new(98,59), new(84,50), new(83,44), new(94,47) },
            { new(52,60), new(51,49), new(57,44), new(54,45) },
            { new(92,60), new(93,49), new(87,44), new(90,45) },
            { new(48,55), new(45,62), new(52,42), new(53,46) },
            { new(96,55), new(99,62), new(92,42), new(91,46) }
        };

        private static BodyFrame Frame(in DirectionSprites track, Row direction, BattlePose pose, int step = 0)
        {
            var attack = pose switch
            {
                BattlePose.High => track.high,
                BattlePose.Strike => track.strike,
                BattlePose.Low => track.low,
                BattlePose.Lunge => track.lunge,
                _ => default
            };
            if (attack.sprite)
                return new BodyFrame(attack.sprite, attack.grip, AttackOffHand[(int)direction, (int)pose - 1]);

            if (step > 0 && (step > track.walk.Length || !track.walk[step - 1])) step = 0;
            var hands = Hands[(int)direction, Mathf.Min(step, 3)];
            return new BodyFrame(step == 0 ? track.idle : track.walk[step - 1],
                new Vector2(hands.x, hands.y), new Vector2(hands.z, hands.w));
        }

        internal BodyFrame FrontFrame(BattlePose pose) => Frame(down, Row.Down, pose);
        internal Vector3 Grip => GripAt(current.Main);
        internal Vector3 OtherGrip => GripAt(current.Other);
        internal float GuardSide { get; private set; }
        internal int OtherHandOrder { get; private set; }
        private Vector3 GripAt(Vector2 pixel) =>
            transform.TransformPoint((pixel - current.Sprite.pivot) / current.Sprite.pixelsPerUnit);

        private void Show(BattlePose pose = BattlePose.Ready, int step = 0, Gesture gesture = Gesture.None)
        {
            // Cache one reference per direction. A swing must not resize the actor.
            ref var scale = ref standingScales[(int)row];
            if (scale.x == 0f)
            {
                // Hai cặp hình chéo đối xứng nhưng viền lưới lệch một pixel.
                int height = row switch
                {
                    Row.UpLeft or Row.UpRight => 107,
                    Row.DownLeft or Row.DownRight => 109,
                    _ => 0
                };
                scale = TongMonView.StandingScale(facing.idle, height);
            }
            if (flatMap) transform.localScale = scale;
            current = Frame(facing, row, pose, step);
            // Preserve the scene sprite name for clients without the combat sheet.
            NetworkFrame = current.Sprite;
            if (gesture != Gesture.None) current = CombatArt.Frame(row, gesture);
            spriteRenderer.sprite = current.Sprite;
            // The fists cross mid-swing. Always recover towards the original side.
            var rest = Hands[(int)row, Mathf.Min(step, 3)];
            GuardSide = Mathf.Sign(rest.x - rest.z);
            bool hidden = row == Row.Up || (row is Row.Left or Row.Right or Row.UpLeft or Row.UpRight &&
                pose is BattlePose.Strike or BattlePose.Lunge or BattlePose.Low);
            OtherHandOrder = spriteRenderer.sortingOrder + (hidden ? -1 : 2);
        }

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            flatMap = !player || !player.TryGetComponent<TongMonView>(out _);
            facing = down;
            Show();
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
                (Row direction, DirectionSprites sprites) diagonal = Heading.y > 0f
                    ? (Heading.x > 0f ? (Row.UpRight, upRight) : (Row.UpLeft, upLeft))
                    : (Heading.x > 0f ? (Row.DownRight, downRight) : (Row.DownLeft, downLeft));
                if (diagonal.sprites.idle != null)
                {
                    (row, facing) = diagonal;
                    return;
                }
            }

            (row, facing) = Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
                ? (direction.x > 0f ? (Row.Right, right) : (Row.Left, left))
                : (direction.y > 0f ? (Row.Up, up) : (Row.Down, down));
        }

        private void LateUpdate()
        {
            Vector2 input = player.MoveInput;
            var action = player.Actions;
            if (action != null && (action.Attacking || (action.Combat.Manifesting && action.Combat.Mountain.Age < 1.5f)))
            {
                var cast=action.Combat;
                if(cast.Skill?.IsLotus==true)
                {
                    // No weapon grip during the hand seal. Keep the same feet
                    // pivot and costume as down_idle throughout the ascent.
                    Face(Vector2.down);
                    Show();
                    var seat=LotusRider.Frame(cast.Age);
                    current=new BodyFrame(seat,new Vector2(56,33),new Vector2(72,33));
                    NetworkFrame = seat;
                    spriteRenderer.sprite=seat;
                    walkTime=0;
                    return;
                }
                Face(cast.Skill?.id==HeavenScroll.Id ? HeavenScroll.Turn(cast.Aim,cast.Age) : action.Facing);
                var gesture = cast.Casting || !cast.Active ? CombatArt.Cast(cast) :
                    CombatArt.Swing(cast.Form.Style,cast.Move,cast.Phase);
                Show(WeaponLook.PoseFor(cast),gesture:gesture);
                walkTime = 0;
                return;
            }
            if (input.sqrMagnitude > .01f) Face(input);
            if (action != null && (action.Jumping || action.Riding))
            {
                Show(step: !action.Jumping ? 0 : action.JumpPhase < .33f ? 1 : action.JumpPhase < .75f ? 3 : 2);
                walkTime = 0;
                return;
            }

            if (player.Velocity.sqrMagnitude < 0.01f || facing.walk.Length == 0)
            {
                walkTime = 0f;
                Show();
                return;
            }

            // khinh công: the legs move faster too
            float frameTime = 1f / (framesPerSecond * (player.IsSprinting ? 1.7f : 1f));
            walkTime = (walkTime + Time.deltaTime) % (frameTime * facing.walk.Length);
            int frame = Mathf.Min((int)(walkTime / frameTime), facing.walk.Length - 1);
            Show(step: frame + 1);
        }
    }
}
