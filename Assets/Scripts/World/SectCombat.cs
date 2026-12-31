using System.Collections.Generic;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.Player;
using PhamNhanVanDao.SkillTrial;
using PhamNhanVanDao.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace PhamNhanVanDao.World
{
    // Đối thủ PvP chỉ làm mục tiêu cho chiêu thức, không tạo thêm hình nhân trên bản đồ.
    internal sealed partial class SectCombat
    {
        internal sealed partial class Post
        {
            public const int MaxHp = PostState.MaxHp;
            public int Generation { get; private set; }
            public Vector2 Feet { get; private set; }
            public Vector3 Ground { get; private set; }
            public bool Placed { get; private set; }
            public int Hp { get; private set; }
            public int Damage { get; private set; }
            public int BurstHits { get; private set; }
            public int BurstDamage { get; private set; }
            public int Move { get; private set; }
            public Vector2 Knock { get; private set; }
            public string Caption { get; private set; }
            public string Source { get; private set; }
            public int Serial { get; private set; }
            public float StandAfter { get; set; } = 2f;
            public int Capacity { get; private set; } = MaxHp;
            public float MarkUntil, SlowUntil, WeakenUntil, BrokenUntil;
            public float Age => Time.time - hitTime;
            private float hitTime;

            public string Opponent { get; private set; }
            private int fireCode;
            private float fireUntil;
            internal int FireCode => Time.time<fireUntil && Placed && Hp>0 ? fireCode : 0;
            internal float FireFade => Mathf.Clamp01((fireUntil-Time.time)*3);
            internal DuelState Flight { get; private set; }
            internal bool ShowingFirePose { get; private set; }
            private float flightSnapshot;
            internal float SnapshotAge=>Time.time-flightSnapshot;
            internal float FlightAge=>Flight.fireAge+SnapshotAge*FlameGrade.Tempo;

            internal void SetFire(int code,int duration=FlameGrade.LifetimeMs)
            {
                fireCode=code;
                fireUntil=Time.time+duration*.001f;
            }

            public void Follow(OnlineLink.Avatar actor)
            {
                Opponent = actor.name;
                Feet = new Vector2(actor.pose.x, actor.pose.y);
                Ground = TongMonView.GroundPoint(Feet);
                Hp = actor.fight.hp;
                Placed = Hp > 0 && !actor.fight.protectedSpawn;
                Flight=actor.fight;
                var skill = actor.pose.skill;
                ShowingFirePose = skill?.serial == Flight.fireCast && !string.IsNullOrEmpty(skill.id) &&
                    SectArts.ById.TryGetValue(skill.id, out var art) && art.IsFlame;
                flightSnapshot=Time.time;
            }

            public void Sync(PostState state)
            {
                bool reset = Generation != state.generation;
                Generation = state.generation;
                if (!state.placed) { Hide(); return; }
                var point = new Vector2(state.x, state.y);
                if (reset || !Placed || Feet != point) Place(point, state.capacity > 0 ? state.capacity : MaxHp);
                if (Hp != state.hp || Serial != state.serial)
                {
                    TrackBurst(state.source,state.move,state.caption,state.serial-Serial,Hp-state.hp);
                    Serial = state.serial;
                    Source = string.IsNullOrEmpty(state.source) ? null : state.source;
                    Caption = state.caption;
                }
                Hp = state.hp;
                SetFire(state.fireCode,state.fireMs);
                Damage = state.damage;
                Move = state.move;
                Knock = new Vector2(state.knockX, state.knockY);
                hitTime = Damage == 0 && Source == null ? float.NegativeInfinity : Time.time - state.age;
            }

            public HeavenScroll.Binding Seal;
            public bool Flying { get; private set; }
            private float groundedUntil;
            public float AirHeight => Seal.Held ? Seal.Lift :
                Flying && Placed && Hp>0 ? (1.61f+.15f*Mathf.Sin(3*Time.time))*
                    Mathf.SmoothStep(0,1,(Time.time-groundedUntil)/.62f) : 0;

            // A short launch from a previous blow is also a valid air catch.
            public float LaunchHeight
            {
                get
                {
                    if(Seal.Held || Damage<=0 || (Hp<=0 && !Foe)) return 0;
                    if(Source==null)
                        return !Foe && Move==1 && Age<.26f ? .18f*Mathf.Sin(Age*Mathf.PI/.26f) : 0;
                    var motion=SkillMotion.For(Source,Move,Source==TrialRelics.Myriad && Move!=2);
                    if(motion.Lift<=0 || Age>=motion.Span) return 0;
                    return motion.Lift*.011f*Mathf.Sin(Mathf.PI*Age/motion.Span);
                }
            }

            public void Slam()
            {
                Seal=default;
                groundedUntil=Time.time+1.45f;
            }

            public void Place(Vector2 point, int capacity=MaxHp,bool flying=false)
            {
                Flying=flying;
                Capacity=capacity;
                Feet = point;
                Ground = TongMonView.GroundPoint(point);
                Placed = true;
                Recover();
            }

            public void Hide() { Placed=false; Seal=default; }
            public void Recover()
            {
                Seal=default;
                groundedUntil=float.NegativeInfinity;
                Hp = Capacity;
                StandAfter = 2f;
                MarkUntil = SlowUntil = WeakenUntil = BrokenUntil = 0;
                fireCode=0;
                fireUntil=float.NegativeInfinity;
                Flight=default;
                Damage = 0;
                BurstHits=BurstDamage=0;
                hitTime = float.NegativeInfinity;
            }

            // Keep the individual hit intact. Only the floating label totals a flurry.
            private void TrackBurst(string skill,int move,string caption,int hits,int damage)
            {
                bool burst=skill==EmperorDamage.Id && move==2 && hits>0 && damage>0;
                if(!burst || Source!=skill || Move!=move || Caption!=caption || Age>.6f)
                    BurstHits=BurstDamage=0;
                if(!burst) return;
                BurstHits+=hits;
                BurstDamage+=damage;
            }

            public void Hit(int move, int damage, Vector2 direction, string caption, string skill=null)
            {
                TrackBurst(skill,move,caption,1,Mathf.Min(Hp,damage));
                Serial++;
                Caption=caption;
                Source=skill;
                Move = move;
                Damage = Mathf.Min(Hp, damage);
                Hp -= Damage;
                if(Hp==0) Seal=default;
                Knock = direction;
                hitTime = Time.time;
                if (Foe) StrikeFoe(move, damage, direction, skill);
            }
        }

        private readonly TongMonView view;
        private readonly PlayerSpriteAnimation look;
        private readonly HeroBag bag;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[8];
        private readonly ContactFilter2D solid = new() { useTriggers = false };
        private readonly List<RaycastResult> uiHits = new();

        internal OnlineLink Network;
        private PostState[] applied;

        public void SyncPosts()
        {
            var world = Network?.World;
            var posts = world?.posts;
            if (posts == null || posts == applied || posts.Length > Posts.Length) return;
            if (!ready) SetUpYards();
            for (int i = 0; i < posts.Length; i++) Posts[i].Sync(posts[i]);
            if (Network.Welcome.skillPvp) SyncOpponents(world);
            applied = posts;
        }

        private bool Shared(int index) => Network != null && index < FirstFoe && (index < FirstYardPost || Network.Welcome.extended);

        private void Send(int kind, int index, Vector2 point, bool sturdy = false) =>
            Network.Actions.Enqueue(new PostAction { kind = kind, index = index, generation = Posts[index].Generation,
                move = Move, x = point.x, y = point.y, sturdy = sturdy });

        private void SkillHit(Post post, int move, int amount, Vector2 direction, string caption, string skill,
            int beat, bool bonus = false)
        {
            if (post.Opponent != null)
            {
                if (amount <= 0 || !post.Placed) return;
                bool field = Field?.id == skill && (skill != EmperorDamage.Id || beat >= EmperorDamage.Slam);
                Vector2 center = field ? FieldPoint : Goal;
                Network.Actions.Enqueue(new PostAction
                {
                    kind = PostAction.Skill, source = skill, target = post.Opponent,
                    cast = field ? fieldCast : CastSerial, beat = beat,
                    aimX = Aim.x, aimY = Aim.y, x = center.x, y = center.y,
                    bonus = bonus, marked = post.MarkUntil > Time.time, empowered = EmpowerTime > Time.time
                });
                return;
            }
            int index = System.Array.IndexOf(Posts, post);
            if (!Shared(index)) post.Hit(move, amount, direction, caption, skill);
            else if (Network.Welcome.extended)
                Network.Actions.Enqueue(new PostAction { kind = PostAction.Skill, index = index, generation = post.Generation,
                    move = move, x = direction.x, y = direction.y, damage = amount, caption = caption, source = skill,
                    cast = Skill?.IsFlame==true && Skill.id==skill ? CastSerial : 0, beat = beat });
        }

        // Giữ hai bia ban đầu và ô đặt bằng T, sau đó đến các cọc trên nền hai sân.
        private const int FirstYardPost = 3;
        public readonly Post[] Posts = new Post[FirstYardPost + TongMonBackdrop.TrainingSites.Length + FoeSlots];
        public Post NearbyPost { get; private set; }
        private readonly HashSet<Collider2D> yardBases = new();
        private Post Portable => Posts[2];
        private bool ready, queued;
        private readonly int[] contacts;
        private float remaining, nextUntil, pause, stepSpeed, armedUntil;
        private Vector2 buffered;
        public bool Active => Casting || remaining > 0;
        public bool Armed => Active || Time.time < armedUntil;
        public int Move { get; private set; }
        public int Swing { get; private set; }
        public bool Down => Network?.World?.fight.down > 0;
        public Vector2 Aim { get; private set; }
        public WeaponForm Form { get; private set; }
        internal static float BasicDuration(int move) => move switch { 0 => .36f, 1 => .4f, _ => .52f };
        internal static int BasicPower(int move) => move switch { 0 => 42, 1 => 50, _ => 72 };
        private float Duration => BasicDuration(Move) * Form.Speed;
        public float Phase => Casting ? CastPhase : Active ? 1 - remaining / Duration : 0;
        public float Reach => (Form.Reach + (Move == 2 ? .4f : 0)) * (1 + bag.ReachBonus * .01f);
        // Góc quét trên mặt bằng. Hình kiếm và thời điểm chạm cùng dùng đường này.
        private static float Arc(int move, float x) => (move == 0 ? 78f : -58f) * (x < 0 ? -1 : 1);
        public float Bearing(float t) => Bearing(Move, Aim.x, t);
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
            for (int i = 0; i < Posts.Length; i++) Posts[i] = new Post();
            contacts = new int[Posts.Length];
            Form=WeaponForm.For(bag.weapon);
            LoadSkills();
        }

        public void Cancel()
        {
            remaining = pause = nextUntil = armedUntil = 0;
            queued = false;
            StopCast();
        }

        private void SetUpYards()
        {
            Posts[0].Place(new Vector2(-13f, -24f)); // sân Ngoại Môn
            Posts[1].Place(new Vector2(-10f, 3f));   // sân Nội Môn
            var nearby = new Collider2D[8];
            for (int i = 0; i < TongMonBackdrop.TrainingSites.Length; i++)
            {
                Vector2 feet = TongMonBackdrop.TrainingSites[i];
                Posts[FirstYardPost + i].Place(feet);
                // Đế cọc vẫn chặn bước chân. Chỉ bỏ qua đúng khung đế khi xét đường trúng đòn.
                int count = Physics2D.OverlapCircle(feet, .35f, solid, nearby);
                for (int j = 0; j < count; j++)
                {
                    if (nearby[j] is not EdgeCollider2D edge || edge.pointCount != 5) continue;
                    Bounds b = edge.bounds;
                    if (((Vector2)b.center - feet).sqrMagnitude < .0001f && b.size.x < .6f && b.size.y < .6f)
                        yardBases.Add(edge);
                }
            }
            ready = true;
        }

        public void Tick(Vector2 input, float altitude, float dt)
        {
            if (!ready) SetUpYards();
            SyncPosts();
            Vector2 feet = view.transform.position;
            SyncFoes(feet);
            NearbyPost = null;
            float nearest = 3f * 3f;
            for (int i = 0; i < Posts.Length; i++)
            {
                var post = Posts[i];
                if (!post.Placed) continue;
                float distance = (post.Feet - feet).sqrMagnitude;
                if (distance < nearest)
                {
                    nearest = distance;
                    NearbyPost = post;
                }
                if (!post.Foe && !Shared(i) && !post.Seal.Held && post.Hp < post.Capacity &&
                    post.Age >= (post.Hp == 0 ? post.StandAfter : 6f))
                    post.Recover();
            }
            if (NearbyPost != null) armedUntil = Mathf.Max(armedUntil, Time.time + .5f);

            var keys = Keyboard.current;
            if (!Active) Form = WeaponForm.For(bag.weapon);
            if (keys?.tKey.wasPressedThisFrame == true && !Active)
            {
                TogglePost(feet, input, keys.shiftKey.isPressed, keys.altKey.isPressed);
                return;
            }
            if (TickSkills(feet, input, dt, keys)) return;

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
                if (to > from)
                    Strike(feet, altitude, from, to);
                if (Active) return;
                nextUntil = Time.time + .42f;
            }

            if (!queued && keys?.kKey.isPressed != true) return;
            if(Manifesting)
            {
                Begin(Mountain.Art,feet,queued ? buffered : input,true);
                return;
            }
            Aim = queued ? buffered : input.sqrMagnitude > .01f ? input.normalized : look.Heading;
            Move = Time.time < nextUntil ? (Move + 1) % 3 : 0;
            Swing++;
            look.Face(Aim);
            armedUntil = Time.time + Duration + 5f;
            Say(Form.Name(Move),Duration+.32f);
            remaining = Duration;
            pause = 0;
            queued = false;
            System.Array.Clear(contacts, 0, contacts.Length);
            basicOrigin = feet;
            BasicTo = feet + Aim * Reach;
            if (Form.Style == HandStyle.Twin)
            {
                var closest=FindTarget(feet,Reach+.32f,Aim);
                if (closest!=null && Vector2.Angle(closest.Feet-feet,Aim)<=55) BasicTo=closest.Feet;
            }
            if (Form.Ranged || Form.Style == HandStyle.Lash)
            {
                // End the visible arc on the last reachable dummy in the actual attack lane.
                BasicTo = FreePoint(feet, Aim, Reach);
                float far = 0;
                foreach (var post in Posts)
                {
                    var offset = post.Feet - feet;
                    float distance = offset.magnitude;
                    if (distance <= far || Vector2.Dot(offset,Aim) <= 0 ||
                        !InSight(post,feet,Reach+.32f) ||
                        Mathf.Abs(Vector2.Dot(offset, Vector2.Perpendicular(Aim))) > Lane + post.Girth) continue;
                    BasicTo = post.Feet;
                    far = distance;
                }
            }

            // Dừng chân trước bia khi giữ K, không lao xuyên qua sau vài đòn.
            float step = Form.Ranged || Form.Style==HandStyle.Lash ? 0 : Move == 2 ? .68f : .28f;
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

        private Vector2 basicOrigin;
        public Vector2 BasicTo { get; private set; }
        private float Lane => Form.Lane;
        public static float FirePhase(int beat) => .34f+beat*.17f;
        public static float TwinPhase(int beat) => .36f+.22f*beat;
        private float HitPhase(int beat,float distance) => FirePhase(beat)+.47f*Mathf.Clamp01(distance/Reach);
        public float Travel(int beat) => Mathf.InverseLerp(FirePhase(beat),HitPhase(beat,(BasicTo-basicOrigin).magnitude),Phase);
        private void Strike(Vector2 feet, float altitude, float from, float to)
        {
            float arc = Arc(Move, Aim.x);
            var style=Form.Style;
            int beats=Form.Paired ? 2 : 1;
            float power = BasicPower(Move) * (Form.Paired ? .61f : 1);
            for(int beat=0;beat<beats;beat++)
            for (int i = 0; i < Posts.Length; i++)
            {
                var post = Posts[i];
                int bit = 1 << beat;
                if (!post.Placed || post.Hp == 0 || (contacts[i] & bit) != 0) continue;
                Vector2 origin=Form.Ranged ? basicOrigin : feet;
                Vector2 delta = post.Feet - origin;
                float distance = delta.magnitude, slack = post.Slack(distance);
                bool close = post.Hugging(distance);
                if (distance > Reach + .32f + post.Girth || (!close && Vector2.Dot(delta, Aim) <= 0)) continue;
                float angle = close ? 0 : Vector2.SignedAngle(Aim, delta);
                float across = close ? 0 : Mathf.Abs(Vector2.Dot(delta,Vector2.Perpendicular(Aim)));
                float contact;
                if(Form.Ranged)
                {
                    if(across > Lane + post.Girth) continue;
                    contact=HitPhase(beat,distance);
                }
                else if (style==HandStyle.Lash)
                {
                    if(across>Lane + post.Girth) continue;
                    contact=.47f;
                }
                else if (Form.Paired)
                {
                    if(Mathf.Abs(angle)>55 + slack) continue;
                    contact=TwinPhase(beat);
                }
                else
                {
                    if (Move == 2 ? across > .37f + post.Girth : Mathf.Abs(angle) > Mathf.Abs(arc) - 4 + slack) continue;
                    contact = Move == 2 ? .40f : .40f - .20f * Mathf.Clamp(angle / arc, -1, 1);
                }
                // Quái chạy ngược về phía đòn làm nhịp chạm lùi lại giữa hai khung hình: nới một chút để không lọt.
                if (post.Foe && contact > from - .06f && contact <= to) contact = Mathf.Max(contact, from + .0001f);
                if (contact <= from || contact > to) continue;
                float height = TongMonView.HeightAt(origin) + altitude;
                if ((!Form.Ranged && Mathf.Abs(height - TongMonView.HeightAt(post.Feet) - post.AirHeight) > .95f) || !Clear(origin, delta, .05f, forAttack: true))
                    continue;
                if (Shared(i)) Send(PostAction.Strike, i, origin);
                else post.Hit(Move, Damage(power,post), delta.normalized, Form.Name(Move),
                    style == HandStyle.Scroll ? ScrollWeapon.Source : null);
                contacts[i] |= bit;
                if(!Form.Ranged)
                {
                    remaining = Duration * (1 - contact);
                    pause = Move == 2 ? .065f : .035f;
                }
            }
        }

        private void TogglePost(Vector2 feet, Vector2 input, bool sturdy,bool flying=false)
        {
            if (flying && Network != null)
            {
                Say("Bia bay chỉ có khi chơi ngoại tuyến. Dùng Shift + T để đặt bia bền.");
                return;
            }
            if (!sturdy && !flying && Portable.Placed && (Portable.Feet - feet).sqrMagnitude < 16)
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
                Vector2 delta = Quaternion.Euler(0, 0, angle) * forward * (flying?3f:1.7f);
                Vector2 point = feet + delta;
                if (Mathf.Abs(TongMonView.HeightAt(point) - height) > .32f || !Clear(feet, delta, .36f)) continue;
                bool occupied = false;
                foreach (Post post in Posts)
                    if (post != Portable && post.Placed && (post.Feet - point).sqrMagnitude < 1.5f)
                    {
                        occupied = true;
                        break;
                    }
                if (occupied) continue;
                if (Network != null) Send(PostAction.Place, 2, point, sturdy);
                else Portable.Place(point, sturdy || flying ? PostState.SturdyHp : Post.MaxHp, flying);
                look.Face(delta);
                armedUntil = Time.time + .5f;
                return;
            }
            if (GameHud.Instance) GameHud.Instance.Announce("Hãy ra chỗ bằng phẳng, thoáng hơn để đặt người rơm.");
        }

        private bool Clear(Vector2 feet, Vector2 delta, float radius, bool forAttack = false)
        {
            int count = Physics2D.CircleCast(feet, radius, delta.normalized, solid, hits, delta.magnitude);
            for (int i = 0; i < count; i++)
            {
                if (forAttack && (yardBases.Contains(hits[i].collider) || (view.Backdrop != null && view.Backdrop.IsRailing(hits[i].collider)))) continue;
                if (!hits[i].transform.IsChildOf(view.transform)) return false;
            }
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
                Vector2 offset = point - (Vector2)SectCombatView.PresentedFeet(post);
                if (Mathf.Abs(offset.x) <= .55f + post.Girth && offset.y >= -.08f && offset.y < 1.5f)
                    return (post.Feet - feet).normalized;
            }
            Vector2 direction = point - (Vector2)view.Hero.position - Vector2.up * TongMonView.ChestHeight;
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
