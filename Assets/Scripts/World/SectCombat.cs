using System.Collections.Generic;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.Player;
using PhamNhanVanDao.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace PhamNhanVanDao.World
{
    // Chỉ mộc nhân đăng ký ở đây nhận đòn. NPC, linh thú và tiến độ đấu trong cốt truyện độc lập.
    internal sealed class SectCombat
    {
        internal sealed class Post
        {
            public const int MaxHp = PostState.MaxHp;
            public int Generation { get; private set; }
            public Vector2 Feet { get; private set; }
            public Vector3 Ground { get; private set; }
            public bool Placed { get; private set; }
            public int Hp { get; private set; }
            public int Damage { get; private set; }
            public int Move { get; private set; }
            public Vector2 Knock { get; private set; }
            public float Age => Time.time - hitTime;
            private float hitTime;

            public void Sync(PostState state)
            {
                Generation = state.generation;
                if (!state.placed) { Hide(); return; }
                var point = new Vector2(state.x, state.y);
                if (!Placed || Feet != point) Place(point);
                Hp = state.hp;
                Damage = state.damage;
                Move = state.move;
                Knock = new Vector2(state.knockX, state.knockY);
                hitTime = Damage == 0 ? float.NegativeInfinity : Time.time - state.age;
            }

            public void Place(Vector2 point)
            {
                Feet = point;
                Ground = TongMonView.GroundPoint(point);
                Placed = true;
                Recover();
            }

            public void Hide() => Placed = false;
            public void Recover()
            {
                Hp = MaxHp;
                Damage = 0;
                hitTime = float.NegativeInfinity;
            }

            public void Hit(int move, int damage, Vector2 direction)
            {
                Move = move;
                Damage = Mathf.Min(Hp, damage);
                Hp -= Damage;
                Knock = direction;
                hitTime = Time.time;
            }
        }

        private readonly TongMonView view;
        private readonly PlayerSpriteAnimation look;
        private readonly HeroBag bag;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[8];
        private readonly ContactFilter2D solid = new() { useTriggers = false };
        private readonly List<RaycastResult> uiHits = new();
        public readonly Post[] Posts = { new(), new(), new() };
        internal OnlineLink Network;
        private PostState[] applied;

        public void SyncPosts()
        {
            var posts = Network?.World?.posts;
            if (posts == null || posts.Length != Posts.Length || posts == applied) return;
            for (int i = 0; i < posts.Length; i++) Posts[i].Sync(posts[i]);
            applied = posts;
        }

        private void Send(int kind, int index, Vector2 point) =>
            Network.Actions.Enqueue(new PostAction { kind = kind, index = index, generation = Posts[index].Generation,
                move = Move, x = point.x, y = point.y });
        private Post Portable => Posts[2];
        private bool ready, queued;
        private int contacts;
        private float remaining, nextUntil, pause, stepSpeed, armedUntil;
        private Vector2 buffered;
        public bool Active => remaining > 0;
        public bool Armed => Active || Time.time < armedUntil;
        public int Move { get; private set; }
        public int Swing { get; private set; }
        public bool Down => Network?.World?.fight.down > 0;
        public Vector2 Aim { get; private set; }
        private float Duration => Move switch { 0 => .36f, 1 => .4f, _ => .52f };
        public float Phase => Active ? 1 - remaining / Duration : 0;
        public float Reach => (Move == 2 ? 2.05f : 1.65f) * (1 + bag.ReachBonus * .01f);
        // Góc quét trên mặt bằng. Hình kiếm và thời điểm chạm cùng dùng đường này.
        private static float Arc(int move, float x) => (move == 0 ? 78f : -58f) * (x < 0 ? -1 : 1);
        public static float Bearing(int move, float x, float t)
        {
            if (move == 2) return 0;
            float wind = Mathf.SmoothStep(.46f, 1, t / .20f);
            float recover = Mathf.SmoothStep(1, .28f, (t - .60f) / .40f);
            return Arc(move, x) * Mathf.Clamp((.40f - t) / .20f, -1, 1) * wind * recover;
        }

        public static float Extension(int move, float phase) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(move == 2 ? .23f : .14f, .40f, phase))
            * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(move == 2 ? .51f : .62f, .95f, phase)));
        public Vector2 StepVelocity => pause > 0 ? Vector2.zero :
            Aim * (stepSpeed * Mathf.Sin(Mathf.InverseLerp(.18f, .59f, Phase) * Mathf.PI));

        public SectCombat(TongMonView map, PlayerSpriteAnimation sprite, HeroBag equipment)
        {
            view = map;
            look = sprite;
            bag = equipment;
        }

        public void Cancel()
        {
            remaining = pause = nextUntil = armedUntil = 0;
            queued = false;
        }

        public void Tick(Vector2 input, float altitude, float dt)
        {
            if (Network != null) SyncPosts();
            else if (!ready)
            {
                Posts[0].Place(new Vector2(-13f, -24f)); // sân Ngoại Môn
                Posts[1].Place(new Vector2(-10f, 3f));  // sân Nội Môn
                ready = true;
            }
            Vector2 feet = view.transform.position;
            foreach (var post in Posts)
            {
                if (post.Placed && (post.Feet - feet).sqrMagnitude < 9)
                    armedUntil = Mathf.Max(armedUntil, Time.time + .5f);
                if (Network == null && post.Placed && post.Hp < Post.MaxHp && post.Age >= (post.Hp == 0 ? 2f : 6f))
                    post.Recover();
            }

            var keys = Keyboard.current;
            if (keys?.tKey.wasPressedThisFrame == true && !Active)
            {
                TogglePost(feet, input);
                return;
            }

            var mouse = Mouse.current;
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame && !OverUI(mouse.position.ReadValue());
            bool press = keys?.kKey.wasPressedThisFrame == true;
            if (click || press)
            {
                buffered = click ? CursorAim(mouse.position.ReadValue(), feet) :
                    input.sqrMagnitude > .01f ? input.normalized : look.Heading;
                queued = true;
            }

            if (Active)
            {
                float frozen = Mathf.Min(pause, dt);
                pause -= frozen;
                float from = Phase;
                remaining = Mathf.Max(0, remaining - (dt - frozen));
                float to = 1 - remaining / Duration;
                if (from < .60f && to > .20f && to > from)
                    Strike(feet, altitude, from, to);
                if (Active) return;
                nextUntil = Time.time + .42f;
            }

            if (!queued && keys?.kKey.isPressed != true) return;
            Aim = queued ? buffered : input.sqrMagnitude > .01f ? input.normalized : look.Heading;
            Move = Time.time < nextUntil ? (Move + 1) % 3 : 0;
            Swing++;
            look.Face(Aim);
            armedUntil = Time.time + Duration + 5f;
            remaining = Duration;
            pause = 0;
            queued = false;
            contacts = 0;

            // Dừng chân trước bia khi giữ K, không lao xuyên qua sau vài đòn.
            float step = Move == 2 ? .68f : .28f;
            foreach (var post in Posts)
            {
                if (!post.Placed) continue;
                Vector2 delta = post.Feet - feet;
                if (Vector2.Dot(delta.normalized, Aim) > .5f)
                    step = Mathf.Min(step, Mathf.Max(0, delta.magnitude - 1.28f));
            }
            var world = Network?.World;
            if (world?.fight.arena > 0 && world.players != null)
                foreach (var actor in world.players)
                {
                    if (actor.fight.arena != world.fight.arena || actor.fight.down > 0) continue;
                    Vector2 delta = new Vector2(actor.pose.x, actor.pose.y) - feet;
                    if (Vector2.Dot(delta.normalized, Aim) > .5f)
                        step = Mathf.Min(step, Mathf.Max(0, delta.magnitude - 1.1f));
                }
            stepSpeed = step * Mathf.PI / (2 * .41f * Duration);
        }

        private void Strike(Vector2 feet, float altitude, float from, float to)
        {
            int power = Move switch { 0 => 42, 1 => 50, _ => 72 };
            float arc = Arc(Move, Aim.x);
            for (int i = 0; i < Posts.Length; i++)
            {
                var post = Posts[i];
                if (!post.Placed || post.Hp == 0 || (contacts & (1 << i)) != 0) continue;
                Vector2 delta = post.Feet - feet;
                if (delta.magnitude > Reach + .32f || Vector2.Dot(delta, Aim) <= 0) continue;
                float angle = Vector2.SignedAngle(Aim, delta);
                if (Move == 2 ? Mathf.Abs(Mathf.Sin(angle * Mathf.Deg2Rad) * delta.magnitude) > .37f :
                    Mathf.Abs(angle) > Mathf.Abs(arc) - 4) continue;
                // Quét cả khoảng giữa hai khung hình để không hụt đòn khi tụt FPS.
                float contact = Move == 2 ? .40f : .40f - .20f * angle / arc;
                if (contact <= from || contact > to) continue;
                float height = TongMonView.HeightAt(feet) + altitude;
                if (Mathf.Abs(height - TongMonView.HeightAt(post.Feet)) > .95f || !Clear(feet, delta, .05f))
                    continue;
                if (Network != null) Send(PostAction.Strike, i, feet);
                else post.Hit(Move, Mathf.RoundToInt(power * (1 + bag.PowerBonus * .01f)), delta.normalized);
                contacts |= 1 << i;
                remaining = Duration * (1 - contact);
                pause = Move == 2 ? .065f : .035f;
            }
        }

        private void TogglePost(Vector2 feet, Vector2 input)
        {
            if (Portable.Placed && (Portable.Feet - feet).sqrMagnitude < 16)
            {
                if (Network != null) Send(PostAction.Remove, 2, feet);
                else Portable.Hide();
                return;
            }
            Vector2 forward = input.sqrMagnitude > .01f ? input.normalized :
                look.Heading.x < 0 ? Vector2.left : Vector2.right;
            float height = TongMonView.HeightAt(feet);
            for (int i = 0; i < 8; i++)
            {
                float angle = ((i + 1) / 2) * (i % 2 == 0 ? -45 : 45);
                Vector2 delta = Quaternion.Euler(0, 0, angle) * forward * 1.7f;
                Vector2 point = feet + delta;
                if (Mathf.Abs(TongMonView.HeightAt(point) - height) > .32f || !Clear(feet, delta, .36f)) continue;
                if ((Posts[0].Feet - point).sqrMagnitude < 1.5f || (Posts[1].Feet - point).sqrMagnitude < 1.5f) continue;
                if (Network != null) Send(PostAction.Place, 2, point);
                else Portable.Place(point);
                look.Face(delta);
                armedUntil = Time.time + .5f;
                return;
            }
            if (GameHud.Instance) GameHud.Instance.Announce("Hãy ra chỗ bằng phẳng, thoáng hơn để đặt mộc nhân.");
        }

        private bool Clear(Vector2 feet, Vector2 delta, float radius)
        {
            int count = Physics2D.CircleCast(feet, radius, delta.normalized, solid, hits, delta.magnitude);
            for (int i = 0; i < count; i++)
                if (!hits[i].transform.IsChildOf(view.transform)) return false;
            return count < hits.Length;
        }

        private Vector2 CursorAim(Vector2 screen, Vector2 feet)
        {
            // Bấm vào đầu hoặc chân bia vẫn ngắm đúng tâm, cả trên nền cao thấp khác nhau.
            Vector2 point = view.View.ScreenToWorldPoint(screen);
            var world = Network?.World;
            if (world?.fight.arena > 0 && world.players != null)
                foreach (var actor in world.players)
                {
                    if (actor.fight.arena != world.fight.arena || actor.fight.down > 0) continue;
                    var p = actor.pose;
                    Vector2 target = new(p.x, p.y);
                    Vector2 offset = point - (Vector2)TongMonView.ToView(target, TongMonView.HeightAt(target) + p.lift);
                    if (Mathf.Abs(offset.x) <= .55f && offset.y >= -.08f && offset.y < 1.65f && target != feet)
                        return (target - feet).normalized;
                }
            foreach (var post in Posts)
            {
                if (!post.Placed) continue;
                Vector2 offset = point - (Vector2)post.Ground;
                if (Mathf.Abs(offset.x) <= .55f && offset.y >= -.08f && offset.y < 1.5f)
                    return (post.Feet - feet).normalized;
            }
            Vector2 direction = point - (Vector2)view.Hero.position - Vector2.up * .45f;
            direction.y /= Mathf.Sin(TongMonView.Elevation * Mathf.Deg2Rad);
            return direction.sqrMagnitude > .01f ? direction.normalized : look.Heading;
        }

        private bool OverUI(Vector2 screen)
        {
            var system = EventSystem.current;
            if (!system) return false;
            system.RaycastAll(new PointerEventData(system) { position = screen }, uiHits);
            return uiHits.Count != 0;
        }
    }
}
