using System.Collections.Generic;
using PhamNhanVanDao.World;
using UnityEngine;

namespace PhamNhanVanDao.Enemies
{
    /// <summary>
    /// Tinh anh có mai (Hồ Quy). Ngoài cú mổ còn ba đòn: giậm hai chân trước tạo một vòng sóng lan ra (nhảy qua thì né được), thụt
    /// vào mai xoay tròn lao tới và nảy lại khi đụng vật chắn (lúc đó đánh vào mai gần như không ăn thua, hết xoay thì đứng ngẩn),
    /// và đuôi rắn quật ai vòng ra sau lưng.
    /// </summary>
    internal sealed partial class Enemy
    {
        private const float WaveBirth = 1.3f, WaveThick = 0.35f, WaveBreak = 0.35f, WaveRise = 0.25f;
        private const float StompRest = 0.9f, UntuckSeconds = 0.4f, DizzySeconds = 1.3f, LashSeconds = 0.55f;
        // mai rộng hơn thân các loài khác nên dò vật chắn bằng vòng to hơn
        private const float ShellGirth = 0.6f, SpinTurn = 55f, SpinHitGap = 0.8f;

        private readonly List<SpriteRenderer> crests = new();
        private Vector2 waveFrom, spinWay;
        private float waveBorn = float.NegativeInfinity, waveReady, spinReady, tailReady, spinHitReady, nextSpray;
        private bool waveSpent = true;

        /// <summary>Đang ở trong mai: đòn đánh vào chỉ còn một phần.</summary>
        private bool InShell => mood is Mood.Tuck or Mood.Spin;

        /// <summary>Vừa hiện nguyên hình: mổ vài cú đã rồi mới giậm sóng, xoay mai.</summary>
        private void Limber()
        {
            waveReady = Mathf.Max(waveReady, Time.time + 2.5f);
            spinReady = Mathf.Max(spinReady, Time.time + 6f);
        }

        /// <summary>Vành sóng đang ở cách chỗ giậm bao xa: dựng lên một nhịp rồi mới lan ra, đủ để người vừa thoát vòng đỏ kịp nhảy.</summary>
        private float WaveRadius => WaveBirth + kind.waveSpeed * Mathf.Max(0f, Time.time - waveBorn - WaveRise);

        private void EndMove()
        {
            pack.EndTurn(this);
            Enter(Mood.Hunt);
        }

        // ------------------------------------------------------------------ giậm sóng

        private bool TryWave(Vector2 to)
        {
            float distance = to.magnitude;
            if (kind.waveRange.y <= 0f || Time.time < waveReady || distance < kind.waveRange.x || distance > kind.waveRange.y || !Clear(to) ||
                !pack.TakeTurn(this))
                return false;
            Enter(Mood.Stomp, kind.waveWindup);
            return true;
        }

        private void AimWave(float dt)
        {
            Face(pack.Target - feet, dt);
            if (Time.time < until)
                return;
            waveReady = Time.time + kind.waveCooldown;
            waveFrom = StompAt;
            waveBorn = Time.time;
            waveSpent = false;
            Thump(waveFrom, 0.9f);
            Enter(Mood.Stomped, StompRest);
        }

        /// <summary>Chỗ hai chân trước giậm xuống.</summary>
        private Vector2 StompAt => feet + heading * 0.7f;

        /// <summary>Sóng lan tới đâu: vành sóng chạm người chơi lúc chân còn trên đất thì trúng, mỗi vòng sóng một lần.</summary>
        private void RollWave()
        {
            if (waveSpent)
                return;
            float radius = WaveRadius;
            var hero = pack.Hero;
            if (radius > kind.waveReach || hero == null)
            {
                waveSpent = true;
                return;
            }
            Vector2 to = (Vector2)hero.transform.position - waveFrom;
            float distance = to.magnitude;
            // lúc vừa giậm thì ai đứng ngay dưới chân nó cũng trúng
            bool under = distance <= WaveBirth && Time.time - waveBorn < 0.05f;
            if (!under && (radius <= WaveBirth || Mathf.Abs(distance - radius) > WaveThick) || !pack.Visible || pack.HeroAltitude >= JumpClear)
                return;
            // nép sau tảng đá, gốc cây thì sóng vỡ trước khi tới
            if (distance > 0.05f && Blocked(waveFrom, to / distance, distance, out _, SightRadius))
                return;
            waveSpent = true;
            Wound(hero, kind.waveDamage, false);
        }

        private void DrawWave()
        {
            if (kind.waveRange.y <= 0f)
                return;
            float age = Time.time - waveBorn, life = WaveRise + (kind.waveReach - WaveBirth) / kind.waveSpeed;
            int count = 0;
            if (age < life + WaveBreak)
            {
                float radius = Mathf.Min(WaveRadius, kind.waveReach);
                float level = TongMonView.HeightAt(waveFrom);
                // các ngọn sóng gối lên nhau thành một vành liền, vòng càng rộng thì gối càng ít
                count = Mathf.RoundToInt(2f * Mathf.PI * radius / Mathf.Lerp(0.34f, 0.48f, radius / kind.waveReach));
                while (crests.Count < count)
                    crests.Add(NewSprite("Sóng", null, body.sharedMaterial));
                for (int i = 0; i < count; i++)
                {
                    float a = 2f * Mathf.PI * i / count;
                    Vector2 at = waveFrom + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                    float ground = TongMonView.HeightAt(at);
                    crests[i].enabled = ground - level < 0.9f;
                    if (!crests[i].enabled)
                        continue;
                    int frame = age < life ? ((int)(age * 12f) + i) & 3 : 4 + Mathf.Min(2, (int)((age - life) / WaveBreak * 3f));
                    // ra tới mặt hồ thì sóng chạy trên mặt nước, không chìm theo đáy
                    Prop(crests[i], sheet.Get(EnemySheet.Wave, 0, frame), at, Mathf.Max(ground, level - 0.35f));
                }
            }
            for (int i = count; i < crests.Count; i++)
                crests[i].enabled = false;
        }

        // ------------------------------------------------------------------ xoay mai

        private bool TrySpin(Vector2 to)
        {
            float distance = to.magnitude;
            if (!kind.Shelled || Time.time < spinReady || distance < kind.spinRange.x || distance > kind.spinRange.y || !Clear(to) || !pack.TakeTurn(this))
                return false;
            Enter(Mood.Tuck, kind.spinWindup);
            return true;
        }

        private void AimSpin(float dt)
        {
            Vector2 to = pack.Target - feet;
            Face(to, dt);
            if (Time.time < until)
                return;
            spinWay = to.sqrMagnitude > 0.01f ? to.normalized : heading;
            spinHitReady = nextSpray = 0f;
            Enter(Mood.Spin, kind.spinSeconds);
        }

        private void SpinAlong(float dt)
        {
            Vector2 to = pack.Target - feet;
            // lượn dần theo người chơi; ra quá xa ổ thì lượn về
            Vector2 want = (feet - home).magnitude > kind.leash * 0.6f ? home - feet : to;
            float now = Mathf.Atan2(spinWay.y, spinWay.x) * Mathf.Rad2Deg, aim = Mathf.Atan2(want.y, want.x) * Mathf.Rad2Deg;
            float a = Mathf.MoveTowardsAngle(now, aim, SpinTurn * dt) * Mathf.Deg2Rad;
            spinWay = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            float step = kind.spinSpeed * (Time.time < SlowUntil ? SlowPace : 1f) * dt;
            bool bump = Blocked(feet, spinWay, step + Skin, out var wall, ShellGirth);
            // mai đang chờm sẵn lên vật chắn thì hướng dội lại không đáng tin: dò lại bằng vòng thân
            if (bump && wall.distance < 1e-3f)
                bump = Blocked(feet, spinWay, step + Skin, out wall);
            if (bump)
            {
                spinWay = (spinWay - 2f * Vector2.Dot(spinWay, wall.normal) * wall.normal).normalized;
                Thump(feet - wall.normal * ShellGirth, 0.5f);
            }
            feet = Slide(feet, spinWay * step);
            if (Time.time >= nextSpray)
            {
                nextSpray = Time.time + 0.45f;
                Puff(feet - spinWay * 0.95f);       // bụi tung ở phía sau đà lao, không đè lên mai
            }
            var hero = pack.Hero;
            if (hero != null && Time.time >= spinHitReady && pack.Visible && pack.HeroAltitude < JumpClear &&
                ((Vector2)hero.transform.position - feet).magnitude <= kind.spinRadius)
            {
                spinHitReady = Time.time + SpinHitGap;
                Wound(hero, kind.spinDamage, false);
            }
            if (Time.time < until)
                return;
            spinReady = Time.time + kind.spinCooldown;
            heading = to.sqrMagnitude > 0.01f ? to.normalized : heading;
            Enter(Mood.Untuck, UntuckSeconds + DizzySeconds);
        }

        // ------------------------------------------------------------------ đuôi quật

        private bool TryLash(Vector2 to)
        {
            float distance = to.magnitude;
            // chỉ quật ai ở hẳn phía sau (trong 70 độ quanh đuôi)
            if (!kind.Lashes || Time.time < tailReady || distance > kind.tailReach + kind.tailRadius * 0.5f || Vector2.Dot(heading, to) > -0.34f * distance ||
                !pack.TakeTurn(this))
                return false;
            goal = feet - heading * Mathf.Clamp(distance, 1.5f, kind.tailReach);
            Enter(Mood.Lash, kind.tailWindup);
            return true;
        }

        private void AimTail(float dt)
        {
            Vector2 to = pack.Target - feet;
            if (Age < kind.tailWindup * 0.6f && pack.Visible)
            {
                // xoay chậm cho đuôi hướng theo người chơi, rồi khoá chỗ quật
                Face(-to, dt * 0.35f);
                goal = feet - heading * Mathf.Clamp(to.magnitude, 1.5f, kind.tailReach);
            }
            if (Time.time < until)
                return;
            tailReady = Time.time + kind.tailCooldown;
            Enter(Mood.Lashed, LashSeconds);
            Thump(goal, 0.3f);
            var hero = pack.Hero;
            if (hero != null && pack.Visible && pack.HeroAltitude < JumpClear && ((Vector2)hero.transform.position - goal).magnitude <= kind.tailRadius &&
                Clear((Vector2)hero.transform.position - feet))
                Wound(hero, kind.tailDamage);
        }

        // ------------------------------------------------------------------ hình

        /// <summary>Vòng đỏ của ba đòn trên. Trả về false nếu lúc này không phải đòn nào trong đó.</summary>
        private bool WarnShell()
        {
            if (mood is not (Mood.Stomp or Mood.Tuck or Mood.Spin or Mood.Lash))
                return false;
            warnRing.enabled = warnFill.enabled = true;
            switch (mood)
            {
                case Mood.Stomp:
                    DrawRing(warnRing, warnFill, StompAt, WaveBirth, Mathf.Clamp01(Age / kind.waveWindup));
                    break;
                case Mood.Lash:
                    DrawRing(warnRing, warnFill, goal, kind.tailRadius, Mathf.Clamp01(Age / kind.tailWindup));
                    break;
                default:
                    DrawRing(warnRing, warnFill, feet, kind.spinRadius, mood == Mood.Spin ? 1f : Mathf.Clamp01(Age / kind.spinWindup));
                    break;
            }
            return true;
        }

        /// <summary>Khung hình lúc giậm sóng, ở trong mai, quật đuôi; null nếu đang làm việc khác.</summary>
        private EnemySheet.Cell? ShellFrame()
        {
            int tucks = Mathf.Max(1, sheet.Count(EnemySheet.Tuck));
            switch (mood)
            {
                // giậm: 0–2 chồm lên, 3 giậm xuống, 4 ghì
                case Mood.Stomp:
                    return sheet.Get(EnemySheet.Spit, facing, Mathf.Min(2, (int)(Age / kind.waveWindup * 4f)));
                case Mood.Stomped when Age < 0.6f:
                    return sheet.Get(EnemySheet.Spit, facing, Age < 0.18f ? 3 : 4);
                case Mood.Tuck when Age < kind.spinWindup * 0.5f:
                    return sheet.Get(EnemySheet.Tuck, facing, Mathf.Min(tucks - 1, (int)(Age / (kind.spinWindup * 0.5f) * tucks)));
                case Mood.Tuck:
                case Mood.Spin:
                    // mỗi hướng hai khung lệch nhau nửa ô: lần lượt 16 góc là thấy mai quay. Lấy đà thì quay chậm rồi nhanh dần
                    float turned = mood == Mood.Spin ? Age * 34f : Mathf.Pow(Age - kind.spinWindup * 0.5f, 2f) * 40f;
                    int k = (int)turned & 15;
                    return sheet.Get(EnemySheet.Shell, k >> 1, k & 1);
                case Mood.Untuck when Age < UntuckSeconds:
                    return sheet.Get(EnemySheet.Tuck, facing, Mathf.Clamp(tucks - 1 - (int)(Age / UntuckSeconds * tucks), 0, tucks - 1));
                // quật: 0–1 cuộn đuôi lên, 2–3 quất ra, 4 thu về
                case Mood.Lash:
                    return sheet.Get(EnemySheet.Lash, facing, Age < kind.tailWindup * 0.4f ? 0 : 1);
                case Mood.Lashed:
                    return sheet.Get(EnemySheet.Lash, facing, Age < 0.07f ? 2 : Age < 0.36f ? 3 : 4);
            }
            return null;
        }
    }
}
