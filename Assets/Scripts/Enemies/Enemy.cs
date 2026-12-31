using System.Collections.Generic;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.Items;
using PhamNhanVanDao.Player;
using PhamNhanVanDao.UI;
using PhamNhanVanDao.World;
using UnityEngine;

namespace PhamNhanVanDao.Enemies
{
    /// <summary>
    /// Một con quái ngoài thế giới. Lang thang quanh ổ, thấy người chơi thì cùng bầy vây lại, thu mình (vòng đỏ hiện dưới
    /// đất) rồi lao cắn; người chơi chạy xa thì về ổ và hồi máu. Hết máu thì rơi đồ, tính cho nhiệm vụ, một lúc sau sống
    /// lại ở ổ. Đi lại trên mặt bằng, tự dò va chạm nên không đẩy và không chặn nhân vật.
    /// <para>Chiêu thức muốn đánh quái: tìm bằng <see cref="Within"/> (hoặc <see cref="All"/>) rồi gọi
    /// <see cref="TakeHit"/>. Phần hình nằm ở <c>Enemy.Look.cs</c>, nấp trên cao và thả tơ ở <c>Enemy.Perch.cs</c>, phun nọc ở
    /// <c>Enemy.Venom.cs</c>, giả làm cây và gọi rễ ở <c>Enemy.Roots.cs</c>, loài hiền bỏ chạy ở <c>Enemy.Flee.cs</c>, loài bay ở
    /// <c>Enemy.Flight.cs</c>, nổ bào tử ở <c>Enemy.Spores.cs</c>, doạ trước khi đánh ở <c>Enemy.Threat.cs</c>, loài có mai (giậm sóng, xoay
    /// mai, quật đuôi) ở <c>Enemy.Shell.cs</c>.</para>
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed partial class Enemy : MonoBehaviour
    {
        private enum Mood
        {
            Rest, Stroll, Lurk, Drop, Climb, Feign, Unveil, Settle, Startle, Hunt, Windup, Leap, Recover, Spit, Spat, Delve, Rooted,
            Threaten, Stomp, Stomped, Tuck, Spin, Untuck, Lash, Lashed, Hurt, GoHome, Flee, Hide, Dead, Gone
        }

        private const float LeapSeconds = 0.2f, SlowPace = 0.7f, WeakBite = 0.85f;
        /// <summary>Dáng trúng đòn kéo dài chừng này giây, chưa kể choáng thêm.</summary>
        internal const float HurtSeconds = 0.3f;
        private const float FallSeconds = 0.8f, LieSeconds = 3f, FadeSeconds = 0.9f;
        // bán kính dò va chạm: nhỏ hơn thân để lọt mọi lối người chơi đi được
        private const float BodyRadius = 0.24f, SightRadius = 0.12f, Skin = 0.02f;
        // người chơi nhảy cao hơn chừng này thì cú cắn trượt dưới chân
        private const float JumpClear = 0.5f;

        private static readonly List<Enemy> all = new();
        private static readonly RaycastHit2D[] hits = new RaycastHit2D[8];
        private static readonly ContactFilter2D solid = new() { useTriggers = false };

        private EnemyDefinition kind;
        private EnemyPack pack;
        private string id;
        private Vector2 home, feet, heading, goal, push, leapFrom, leapTo;
        private Mood mood;
        private int tally;
        private float since, until, hp, tallyDue, biteReady, poiseUntil, stuck, detour, detourUntil, nextLook, speed;

        /// <summary>Mọi con quái đang có trong cảnh, kể cả con đang chờ sống lại (xem <see cref="Alive"/>).</summary>
        internal static IReadOnlyList<Enemy> All => all;

        internal EnemyDefinition Kind => kind;
        internal string Id => id;
        internal Vector2 Position => feet;
        /// <summary>Nửa bề ngang thân, để tính trúng đòn.</summary>
        internal float Radius => kind.radius;
        internal bool Alive => mood < Mood.Dead;
        /// <summary>Còn sống và ở dưới tầm với: nhắm được, đánh được. Đang nấp trên tán cây, đã chui xuống hang thì không.</summary>
        internal bool Exposed => Alive && aloft < Reach && mood != Mood.Hide;
        internal float Health => Mathf.Clamp01(hp / kind.hp);
        internal int Hp => Alive ? Mathf.Max(1, Mathf.CeilToInt(hp)) : 0;
        internal int MaxHp => Mathf.CeilToInt(kind.hp);

        // Bộ chiến đấu ghi mỗi khung hình khi con này ở gần người chơi (SectCombat.Foes).
        /// <summary>Chậm chân, cắn nhẹ hơn, chịu thêm sát thương tới lúc nào.</summary>
        internal float SlowUntil, WeakUntil, MarkUntil;
        /// <summary>Đang bị chiêu hất hay nhấc lên cao chừng nào (đơn vị trên màn hình).</summary>
        internal float Lift;
        /// <summary>Cộng vào thứ tự vẽ khi chiêu có cảnh nền riêng che cả bản đồ.</summary>
        internal int StageOrder;
        /// <summary>Hiệu ứng đang chịu, để ghi cạnh tên; null nếu không có.</summary>
        internal string Status => Time.time < SlowUntil ? "Trói chân" : Time.time < WeakUntil ? "Suy yếu" :
            Time.time < MarkUntil ? "Đã ghi dấu" : null;
        /// <summary>Đang giao chiến hoặc còn vết thương: hiện thanh máu.</summary>
        internal bool Engaged => Exposed && (hp < kind.hp || mood is not (Mood.Rest or Mood.Stroll or Mood.Feign or Mood.Settle) &&
            !(kind.Timid && mood is Mood.GoHome or Mood.Startle));

        private float Age => Time.time - since;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => all.Clear();

        /// <summary>Gom vào <paramref name="into"/> các con đánh được có thân chạm vòng tròn trên mặt bằng.</summary>
        internal static void Within(Vector2 centre, float radius, List<Enemy> into)
        {
            into.Clear();
            foreach (var enemy in all)
                if (enemy.Exposed && (enemy.feet - centre).magnitude <= radius + enemy.Radius)
                    into.Add(enemy);
        }

        internal void Configure(EnemyDefinition definition, EnemyPack owner, string key, Vector2 spot, Material lit,
            Material glow, int order)
        {
            kind = definition;
            pack = owner;
            id = key;
            home = spot;
            BuildLook(lit, glow, order);
            if (SaveGame.Current.world.SecondsLeft(id, WorldState.Now) > 0)
            {
                feet = home;
                Enter(Mood.Gone);
            }
            else Appear();
        }

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        private void Enter(Mood next, float seconds = 0f)
        {
            mood = next;
            since = Time.time;
            until = since + seconds;
            speed = 0f;
        }

        private void Appear()
        {
            hp = kind.hp;
            feet = home;
            push = Vector2.zero;
            heading = Random.insideUnitCircle.normalized;
            if (heading == Vector2.zero)
                heading = Vector2.down;
            FadeIn();
            if (kind.Ambushes)
            {
                aloft = kind.perch;
                Enter(Mood.Lurk);
                return;
            }
            if (kind.Disguised)
            {
                heading = Vector2.down;
                Enter(Mood.Feign);
                return;
            }
            Enter(Mood.Rest, Random.Range(0.5f, 4f));
        }

        // ------------------------------------------------------------------ bầy gọi

        /// <summary>Cả bầy báo động: ngẩng đầu nhìn người chơi, <paramref name="delay"/> giây sau thì đuổi.</summary>
        internal void Wake(float delay)
        {
            if (!Alive || mood is Mood.Hurt or Mood.Drop)
                return;
            if (mood is Mood.Lurk or Mood.Climb)
                LetGo(delay);
            else if (mood is Mood.Feign or Mood.Settle)
                Enter(Mood.Unveil, UnveilSeconds);
            else Enter(Mood.Startle, delay);
        }

        /// <summary>Bỏ đuổi, chạy về ổ và hồi máu.</summary>
        internal void Retreat()
        {
            if (!Alive || mood is Mood.Lurk or Mood.Climb or Mood.Feign or Mood.Settle)
                return;
            Uproot();
            // chưa kịp thả mình xuống thì thôi, nấp tiếp
            Enter(mood == Mood.Drop && Time.time < until ? Mood.Climb : Mood.GoHome);
        }

        /// <summary>Trận của chiêu khoá tại chỗ: không đi, không cắn được trong chừng ấy giây. Gọi lại mỗi khung để giữ tiếp.</summary>
        internal void Hold(float seconds)
        {
            // tinh anh không bị khoá: nó vốn chậm, không chạy khỏi trận được
            if (!Exposed || kind.Steady)
                return;
            if (mood != Mood.Hurt)
            {
                pack.EndTurn(this);
                Enter(Mood.Hurt, seconds);
            }
            else until = Mathf.Max(until, Time.time + seconds);
        }

        // ------------------------------------------------------------------ mỗi khung hình

        private void Update()
        {
            if (TongMonView.Active == null)
                return;
            float dt = Time.deltaTime;
            if (tally > 0 && Time.time >= tallyDue)
                ShowTally(false);
            Vector2 before = feet;
            FlyVenom();
            GrowRoots();
            DriftSpores();
            RollWave();
            // bị đánh văng khỏi sợi tơ thì rơi xuống đất
            if (mood is not (Mood.Lurk or Mood.Drop or Mood.Climb))
                aloft = Mathf.MoveTowards(aloft, 0f, FallSpeed * dt);
            switch (mood)
            {
                case Mood.Lurk:
                    Watch();
                    break;
                case Mood.Drop:
                    SlideDown();
                    break;
                case Mood.Climb:
                    ClimbUp(dt);
                    break;
                case Mood.Feign:
                    Watch();
                    break;
                case Mood.Unveil:
                    if (Time.time < until)
                        break;
                    Limber();
                    Enter(pack.Alerted ? Mood.Hunt : Mood.GoHome);
                    break;
                case Mood.Settle:
                    SettleDown(dt);
                    break;
                case Mood.Rest:
                    Watch();
                    if (mood == Mood.Rest && Time.time >= until)
                        PickStroll();
                    break;
                case Mood.Stroll:
                    Watch();
                    if (mood == Mood.Stroll && (Arrived(goal, 0.25f) || Age > 9f || stuck > 0.4f))
                        Enter(Mood.Rest, Random.Range(1.5f, 5f));
                    else if (mood == Mood.Stroll)
                        Go(goal, kind.walkSpeed, dt);
                    break;
                case Mood.Startle:
                    Face(pack.Target - feet, dt);
                    if (Time.time >= until)
                        Enter(kind.Timid ? Mood.Flee : Mood.Hunt);
                    break;
                case Mood.Flee:
                    RunAway(dt);
                    break;
                case Mood.Hide:
                    StayHidden();
                    break;
                case Mood.Hunt:
                    Hunt(dt);
                    break;
                case Mood.Windup:
                    Windup(dt);
                    break;
                case Mood.Leap:
                    float t = Mathf.Clamp01(Age / LeapSeconds);
                    // vướng góc đá giữa chừng thì hụt lại, không dồn bước để đuổi cho kịp
                    feet = Slide(feet, Vector2.ClampMagnitude(Vector2.Lerp(leapFrom, leapTo, t) - feet, (leapTo - leapFrom).magnitude / LeapSeconds * dt * 1.5f));
                    if (t >= 1f)
                        Snap();
                    break;
                case Mood.Recover:
                    if (Age >= kind.recover)
                    {
                        pack.EndTurn(this);
                        Enter(Mood.Hunt);
                    }
                    break;
                case Mood.Spit:
                    AimSpit(dt);
                    break;
                case Mood.Spat:
                    if (Age >= SpatSeconds)
                    {
                        pack.EndTurn(this);
                        Enter(Mood.Hunt);
                    }
                    break;
                case Mood.Delve:
                    AimRoots(dt);
                    break;
                case Mood.Rooted:
                    SendRoots();
                    break;
                case Mood.Threaten:
                    Threaten(dt);
                    break;
                case Mood.Stomp:
                    AimWave(dt);
                    break;
                case Mood.Stomped:
                    if (Time.time >= until)
                        EndMove();
                    break;
                case Mood.Tuck:
                    AimSpin(dt);
                    break;
                case Mood.Spin:
                    SpinAlong(dt);
                    break;
                case Mood.Untuck:
                    if (Time.time >= until)
                        EndMove();
                    break;
                case Mood.Lash:
                    AimTail(dt);
                    break;
                case Mood.Lashed:
                    if (Time.time >= until)
                        EndMove();
                    break;
                case Mood.Hurt:
                    if (Time.time >= until)
                        Enter(kind.Timid ? Mood.Flee : pack.Alerted ? Mood.Hunt : Mood.GoHome);
                    break;
                case Mood.GoHome:
                    GoHome(dt);
                    if (kind.Timid && mood == Mood.GoHome)
                        Watch();
                    break;
                case Mood.Dead:
                    if (Age > FallSeconds + LieSeconds + FadeSeconds)
                        Enter(Mood.Gone);
                    break;
                case Mood.Gone:
                    WaitForReturn();
                    return;
            }
            if (push.sqrMagnitude > 1e-5f)
            {
                Vector2 step = push * (1f - Mathf.Exp(-14f * dt));
                push -= step;
                feet = Slide(feet, step);
            }
            if (mood is Mood.Hunt or Mood.Startle or Mood.Rest or Mood.Stroll or Mood.GoHome or Mood.Flee)
                KeepApart(dt);
            // tốc độ thật (đã trừ chỗ bị chặn) để chân chạy đúng nhịp
            float moved = dt > 0f ? (feet - before).magnitude / dt : 0f;
            speed = Mathf.Lerp(speed, moved, 1f - Mathf.Exp(-12f * dt));
        }

        /// <summary>Để ý xung quanh: thấy người chơi thì báo cả bầy.</summary>
        private void Watch()
        {
            if (Time.time < nextLook)
                return;
            nextLook = Time.time + 0.15f;
            if (!pack.Visible)
                return;
            Vector2 to = pack.Target - feet;
            float distance = to.magnitude;
            float eyes = kind.Timid ? kind.flee : kind.sight;
            float reach = mood == Mood.Lurk ? kind.ambush : mood == Mood.Feign ? kind.disguise : Vector2.Dot(heading, to) > -0.3f * distance ? eyes : eyes * 0.6f;
            if (distance >= reach || distance >= 2.5f && !Clear(to))
                return;
            if (kind.Threatens && distance > kind.threat)
                Enter(Mood.Threaten, kind.threatSeconds);
            else pack.Rouse(this);
        }

        private void PickStroll()
        {
            for (int i = 0; i < 6; i++)
            {
                Vector2 to = home + Random.insideUnitCircle * kind.roam;
                Vector2 way = to - feet;
                if (way.sqrMagnitude < 1f || Mathf.Abs(TongMonView.HeightAt(to) - TongMonView.HeightAt(feet)) > 1.2f || !Clear(way, BodyRadius))
                    continue;
                goal = to;
                stuck = 0f;
                Enter(Mood.Stroll);
                return;
            }
            Enter(Mood.Rest, Random.Range(1f, 3f));
        }

        private void Hunt(float dt)
        {
            Vector2 to = pack.Target - feet;
            if (TryLash(to) || TrySpin(to) || TryWave(to))
                return;
            if (Time.time >= biteReady && to.magnitude < kind.lunge && Clear(to) && pack.TakeTurn(this))
            {
                goal = pack.Target;
                Enter(Mood.Windup, kind.windup);
                return;
            }
            if (TrySpit(to) || TryRoots(to))
                return;
            if (kind.Flies)
            {
                Swarm(to, dt);
                return;
            }
            Vector2 slot = pack.SlotFor(this);
            float far = (slot - feet).magnitude;
            // tinh anh đánh một mình: đứng nấp sau góc đá thì không ai đánh thay, phải vòng ra
            if (kind.Steady && far < 0.9f && !Clear(to))
            {
                slot = pack.Target;
                far = to.magnitude;
            }
            // tới chỗ thì đứng rình, mặt hướng về người chơi; lệch nhiều mới chạy tiếp
            if (far < (speed > 0.5f ? 0.35f : 0.9f))
            {
                Face(to, dt);
                return;
            }
            Go(slot, to.magnitude > 5f ? kind.runSpeed : Mathf.Lerp(kind.runSpeed * 0.5f, kind.runSpeed, far / 3f), dt);
        }

        /// <summary>
        /// Lúc đầu còn nhắm theo và đón đầu người chơi, sau đó khoá chỗ đánh. Đứng yên hay đi thẳng đều trúng; thấy vòng đỏ
        /// dừng lại thì đổi hướng, khinh công hoặc nhảy là né được.
        /// </summary>
        private void Track(float seconds, float lead, float dt)
        {
            if (Age < seconds * 0.6f && pack.Visible)
                goal = Vector2.MoveTowards(goal, pack.Target + pack.HeroVelocity * lead, 12f * dt);
            Face(goal - feet, dt);
        }

        private void Windup(float dt)
        {
            Track(kind.windup, 0.3f, dt);
            // phồng mình nổ tại chỗ: vòng đỏ quanh chân nó
            if (kind.Bursts)
                goal = feet;
            // đứng một chỗ mà giáng tay: vòng đỏ nằm đúng tầm hai tay
            if (kind.Steady)
                goal = feet + heading * Mathf.Clamp((goal - feet).magnitude, kind.muzzle, kind.muzzle + Drag);
            if (Time.time < until)
                return;
            Vector2 to = goal - feet;
            float distance = to.magnitude;
            if (distance > 0.05f)
                heading = to / distance;
            leapFrom = feet;
            leapTo = feet + heading * Mathf.Clamp(distance - kind.muzzle, 0f, kind.Steady ? Drag : kind.lunge);
            Enter(Mood.Leap);
        }

        /// <summary>Hàm khép lại ở giữa vòng đỏ: người chơi còn đứng trong vòng, chân chạm đất thì trúng.</summary>
        private void Snap()
        {
            biteReady = Time.time + kind.cooldown;
            Enter(Mood.Recover);
            if (kind.Steady)
                Thump(goal, 0.9f);
            if (kind.Bursts)
                LeaveCloud();
            var hero = pack.Hero;
            if (hero != null && pack.Visible && pack.HeroAltitude < JumpClear &&
                ((Vector2)hero.transform.position - goal).magnitude <= kind.biteRadius &&
                Clear((Vector2)hero.transform.position - feet))
                Wound(hero, kind.damage, !kind.Lashes);
        }

        /// <summary>Kim Liên khắc chế chiêu thức. Chỉ vết thương có độc và xuyên hộ thể mới gây nhiễm độc.</summary>
        private void Wound(PlayerController hero, float damage, bool venom = true, bool technique = false)
        {
            if (technique && hero.Actions.Combat.CounterLotus(kind.realm)) return;
            var health = HeroHealth.Of(hero);
            if (health.Hurt(damage * (Time.time < WeakUntil ? WeakBite : 1f), kind.title) > 0 && venom && kind.poisonSeconds > 0f)
                health.Poison(kind.poisonPerSecond, kind.poisonSeconds, kind.title);
        }

        private void GoHome(float dt)
        {
            hp = Mathf.Min(kind.hp, hp + kind.hp * 0.3f * dt);
            if (Arrived(home, 0.5f))
            {
                hp = kind.hp;
                if (kind.Ambushes)
                    Enter(Mood.Climb);
                else if (kind.Disguised)
                    Enter(Mood.Settle, SettleSeconds);
                else Enter(Mood.Rest, Random.Range(1.5f, 4f));
                return;
            }
            // loài hiền thì thong thả nhảy về
            float pace = kind.Timid ? kind.walkSpeed * 1.4f : kind.runSpeed;
            if (Age > Mathf.Max(14f, 1.6f * kind.leash / pace))
            {
                // kẹt đâu đó quá lâu: hiện lại ở ổ
                Appear();
                return;
            }
            Go(home, pace, dt);
        }

        private void WaitForReturn()
        {
            if (Time.time < nextLook)
                return;
            nextLook = Time.time + 0.5f;
            var world = SaveGame.Current.world;
            long now = WorldState.Now, left = world.SecondsLeft(id, now);
            if (left > kind.respawnSeconds)     // đồng hồ máy bị chỉnh lùi: không bắt chờ lâu hơn một lần
                world.Wait(id, kind.respawnSeconds, now);
            // không hiện ra ngay trước mặt người chơi
            else if (left <= 0 && !pack.Alerted &&
                     (pack.Hero == null || ((Vector2)pack.Hero.transform.position - home).sqrMagnitude > 81f))
                Appear();
        }

        // ------------------------------------------------------------------ nhận đòn

        /// <summary>
        /// Nhận một cú đánh. Trả về false nếu con này đã chết. Bị đánh khi đang yên thì cả bầy nổi giận; đòn nặng
        /// (<see cref="HitInfo.HeavyStun"/>) luôn làm nó khựng và mất lượt cắn, đòn nhẹ thì cách một nhịp mới khựng lại. Tinh anh chỉ khựng vì đòn nặng, và lâu lâu
        /// mới khựng một lần (<see cref="EnemyDefinition.steady"/>).
        /// </summary>
        internal bool TakeHit(in HitInfo hit)
        {
            if (!Alive || mood == Mood.Hide)
                return false;
            // chiêu chỉ đẩy lùi thì không có sát thương
            int amount = hit.Damage > 0f ? Mathf.Max(1, Mathf.RoundToInt(hit.Damage * (InShell ? kind.shellGuard : 1f))) : 0;
            bool heavy = hit.Stun >= HitInfo.HeavyStun;
            hp -= amount;
            if (amount > 0)
            {
                Flash();
                // chiêu nhiều kiếm trúng cả chục nhát mỗi giây: gộp lại, mỗi nhịp ngắn hiện một số
                tally += amount;
                if (heavy || hp <= 0f || Time.time >= tallyDue)
                    ShowTally(heavy);
            }
            if (hp <= 0f)
            {
                push = hit.Push * Give;
                Die();
                return true;
            }
            pack.Rouse(this);
            Falter();
            bool ripe = Time.time >= poiseUntil && mood != Mood.Leap && !InShell;
            if (kind.Steady ? heavy && ripe : heavy || mood == Mood.Hurt || ripe)
            {
                pack.EndTurn(this);
                Uproot();
                push = hit.Push * Give;
                poiseUntil = Time.time + (kind.Steady ? kind.steady : 1.1f);
                // đang khựng mà trúng tiếp thì khựng thêm, không rút ngắn lần choáng dài hơn trước đó
                float end = Time.time + HurtSeconds + (kind.Steady ? Mathf.Min(hit.Stun, 0.9f) : hit.Stun);
                if (mood == Mood.Hurt)
                    end = Mathf.Max(end, until);
                if (mood != Mood.Hurt || Age > 0.18f)
                    Enter(Mood.Hurt);
                until = end;
            }
            else push = hit.Push * (0.35f * Give);
            return true;
        }

        private void ShowTally(bool heavy)
        {
            if (GameHud.Instance != null)
                GameHud.Instance.PopNumber(HeadAnchor, tally, heavy, false);
            tally = 0;
            tallyDue = Time.time + 0.15f;
        }

        private void Die()
        {
            hp = 0f;
            pack.EndTurn(this);
            Uproot();
            waveSpent = true;       // vòng sóng còn lan nốt cho đẹp nhưng không làm đau nữa
            Enter(Mood.Dead);
            if (kind.Bursts)
                LeaveCloud();       // ngã xuống thì mũ vỡ ra: đánh gần xong phải lùi lại
            // đặt giờ sống lại trước: mỗi lần nhận đồ đều ghi bản lưu, tắt game ngay lúc này vẫn nhớ
            SaveGame.Current.world.Wait(id, kind.respawnSeconds, WorldState.Now);
            bool saved = false;
            foreach (var drop in kind.drops)
                if (Random.value < drop.chance)
                    saved |= ItemBook.Give(drop.itemId, Random.Range(drop.min, Mathf.Max(drop.min, drop.max) + 1)) > 0;
            if (!saved)
                SaveGame.Save();
            GameEvents.RaiseEnemyDefeated(kind.id);
        }

        // ------------------------------------------------------------------ đi lại

        private bool Arrived(Vector2 point, float within) => (point - feet).sqrMagnitude < within * within;

        private void Face(Vector2 to, float dt)
        {
            if (to.sqrMagnitude < 0.01f)
                return;
            float now = Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg, want = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
            float a = Mathf.MoveTowardsAngle(now, want, kind.turnSpeed * dt) * Mathf.Deg2Rad;
            heading = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        /// <summary>
        /// Chạy về một chỗ, mặt quay theo hướng đi (trừ khi <paramref name="turn"/> là false). Bị chặn thì trượt dọc vật chắn; kẹt
        /// nửa giây thì vòng sang một bên một lúc.
        /// </summary>
        private void Go(Vector2 to, float pace, float dt, bool turn = true)
        {
            Vector2 way = to - feet;
            float distance = way.magnitude;
            if (distance < 1e-3f || dt <= 0f)
                return;
            way /= distance;
            if (Time.time < SlowUntil)
                pace *= SlowPace;
            pace *= Hop(pace);
            if (Time.time < detourUntil)
                way = Quaternion.Euler(0f, 0f, detour) * way;
            float step = Mathf.Min(pace * dt, distance);
            Vector2 next = Slide(feet, way * step);
            stuck = (next - feet).magnitude < step * 0.3f ? stuck + dt : Mathf.Max(0f, stuck - 2f * dt);
            if (stuck > 0.5f)
            {
                stuck = 0f;
                detour = detour > 0f ? -80f : 80f;
                detourUntil = Time.time + 0.8f;
            }
            Vector2 went = next - feet;
            if (turn)
                Face(went.sqrMagnitude > step * step * 0.1f ? went * 100f : way, dt);
            feet = next;
        }

        /// <summary>Dịch một đoạn trên mặt bằng, gặp vật chắn thì trượt dọc theo nó. Bỏ qua nhân vật.</summary>
        private Vector2 Slide(Vector2 from, Vector2 delta)
        {
            for (int pass = 0; pass < 3 && delta.sqrMagnitude > 1e-9f; pass++)
            {
                float length = delta.magnitude;
                Vector2 way = delta / length;
                if (!Blocked(from, way, length + Skin, out var wall))
                    return from + delta;
                float free = Mathf.Clamp(wall.distance - Skin, 0f, length);
                from += way * free;
                Vector2 rest = way * (length - free);
                delta = rest - wall.normal * Vector2.Dot(rest, wall.normal);
            }
            return from;
        }

        private bool Blocked(Vector2 from, Vector2 way, float length, out RaycastHit2D nearest, float girth = BodyRadius)
        {
            nearest = default;
            int count = Physics2D.CircleCast(from, girth, way, solid, hits, length);
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                // đang chạm tường mà đi ra thì không tính là bị chặn
                if (Vector2.Dot(hits[i].normal, way) > -1e-3f || IsHero(hits[i].transform))
                    continue;
                if (found && hits[i].distance >= nearest.distance)
                    continue;
                nearest = hits[i];
                found = true;
            }
            return found;
        }

        private bool IsHero(Transform other) => pack.Hero != null && other.IsChildOf(pack.Hero.transform);

        /// <summary>
        /// Không có vật chắn trên đoạn thẳng từ chỗ đứng. Dò bằng vòng nhỏ hơn thân: người chơi áp lưng vào vách chỉ cách vách 0,15 m,
        /// dò cả bề rộng thân thì lúc nào cũng vướng vách và không con nào đánh tới. Tinh anh thân to: đã sát bên thì góc đá không che nổi.
        /// </summary>
        private bool Clear(Vector2 to, float girth = SightRadius)
        {
            float length = to.magnitude;
            return length < (kind.Steady ? kind.radius + 0.4f : 0.05f) || !Blocked(feet, to / length, length, out _, girth);
        }

        /// <summary>Không đứng chồng lên con khác hay lên người chơi.</summary>
        private void KeepApart(float dt)
        {
            Vector2 away = Vector2.zero;
            foreach (var other in pack.Members)
                if (other != this && other.Exposed)
                    away += Apart(other.feet, kind.Flies ? 0.7f : 1f);
            if (pack.Hero != null)
                away += Apart(pack.Hero.transform.position, Mathf.Max(0.8f, kind.radius + 0.35f));
            if (away != Vector2.zero)
                feet = Slide(feet, Vector2.ClampMagnitude(away * (5f * dt), 3f * dt));
        }

        private Vector2 Apart(Vector2 other, float room)
        {
            Vector2 d = feet - other;
            float distance = d.magnitude;
            if (distance >= room)
                return Vector2.zero;
            return (distance > 0.01f ? d / distance : Random.insideUnitCircle.normalized) * (room - distance);
        }
    }
}
