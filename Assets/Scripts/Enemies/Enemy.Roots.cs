using System.Collections.Generic;
using PhamNhanVanDao.World;
using UnityEngine;

namespace PhamNhanVanDao.Enemies
{
    /// <summary>
    /// Loài tinh anh giả làm cây (Thụ Yêu): đứng im, nhắm mắt lẫn vào rừng tới khi người chơi lại gần hoặc đánh nó. Ở xa thì
    /// cắm tay xuống đất gọi rễ đâm lên từng chỗ một theo chân người chơi, mỗi chỗ có vòng đỏ báo trước; đòn nặng làm nó
    /// khựng thì những chỗ chưa kịp đâm lên thôi luôn.
    /// </summary>
    internal sealed partial class Enemy
    {
        private const float UnveilSeconds = 1f, SettleSeconds = 1.1f, Drag = 0.3f;
        // từng khung của chùm rễ: đất nứt (trước khi đâm lên), nhú, vọt quá đà, đứng, rút, mất
        private const float CrackSeconds = 0.22f;
        private static readonly float[] RootBeats = { 0.05f, 0.13f, 0.6f, 0.74f, 0.9f };
        private const float DustSeconds = 0.5f;

        /// <summary>Một chỗ rễ đâm lên: vòng báo, chùm rễ và lúc nào thì đâm.</summary>
        private sealed class RootSpot
        {
            public SpriteRenderer ring, fill, spikes;
            public Vector2 at;
            public float due = float.NegativeInfinity;
            public bool pending;
        }

        private readonly List<RootSpot> rootSpots = new();
        private SpriteRenderer dust;
        private Vector2 dustAt;
        private int rootsLeft;
        private float rootsReady, nextRoot, dustBorn = float.NegativeInfinity, veil = 1f;

        /// <summary>Còn chừng này phần lực đẩy của đòn: rễ bám đất nên tinh anh gần như không nhúc nhích.</summary>
        private float Give => kind.Steady ? 0.12f : 1f;

        // ------------------------------------------------------------------ giả làm cây

        /// <summary>Về tới ổ: quay mặt về phía nam như lúc đầu rồi thu mình thành cây.</summary>
        private void SettleDown(float dt)
        {
            if (Vector2.Angle(heading, Vector2.down) > 4f)
            {
                Face(Vector2.down, dt);
                until = Time.time + SettleSeconds;
            }
            else if (Time.time >= until)
                Enter(Mood.Feign);
        }

        /// <summary>Khung hình lúc đang giả làm cây, hiện nguyên hình hay thu mình lại; null nếu không phải những lúc đó.</summary>
        private EnemySheet.Cell? DisguiseFrame()
        {
            int n = sheet.Count(EnemySheet.Unveil);
            switch (mood)
            {
                case Mood.Feign:
                    // lá khẽ rung như cây thật, lâu lâu hé mắt một thoáng
                    float t = Mathf.Repeat(Time.time + (id.GetHashCode() & 0xff) * 0.1f, 9f);
                    facing = 0;
                    return sheet.Get(EnemySheet.Feign, 0, t < 0.35f ? 2 : (int)(t * 0.9f) & 1);
                case Mood.Unveil:
                    facing = 0;
                    return sheet.Get(EnemySheet.Unveil, 0, Mathf.Min(n - 1, (int)(Age / UnveilSeconds * n)));
                case Mood.Settle when until - Time.time < SettleSeconds - 0.02f:
                    facing = 0;
                    return sheet.Get(EnemySheet.Unveil, 0, Mathf.Clamp((int)((until - Time.time) / SettleSeconds * n), 0, n - 1));
            }
            return null;
        }

        /// <summary>Thân cao mà che mất người chơi đứng phía sau thì mờ đi như cây thật trong cảnh.</summary>
        private float Veil()
        {
            bool covers = false;
            // Hồ Quy thấp hơn cây nhưng mai rộng, vẫn che kín người đứng sau
            if (top > (kind.Shelled ? 1.1f : 2f) && pack.Hero != null && Alive)
            {
                Vector2 d = (Vector2)pack.Hero.transform.position - feet;
                covers = d.y > 0.3f && d.y * 0.5f < top - 0.2f && Mathf.Abs(d.x) < 1.6f;
            }
            return veil = Mathf.MoveTowards(veil, covers ? 0.45f : 1f, 3f * Time.deltaTime);
        }

        // ------------------------------------------------------------------ gọi rễ

        private bool TryRoots(Vector2 to)
        {
            float distance = to.magnitude;
            if (!kind.Roots || Time.time < rootsReady || distance > kind.rootRange.y)
                return false;
            // người chơi nép sau tảng đá thì tay không với tới, nhưng rễ luồn dưới đất được
            if (distance < kind.rootRange.x && Clear(to) || !pack.TakeTurn(this))
                return false;
            Enter(Mood.Delve, kind.rootWindup);
            return true;
        }

        private void AimRoots(float dt)
        {
            Face(pack.Target - feet, dt);
            if (Time.time < until)
                return;
            rootsLeft = kind.rootCount + (hp < kind.hp * 0.5f ? 2 : 0);
            nextRoot = Time.time + 0.1f;
            Enter(Mood.Rooted);
            Thump(feet + heading * kind.muzzle, 0.45f);
        }

        /// <summary>Hai tay còn ghì dưới đất: cứ một nhịp lại nhắm một chỗ. Chỗ đầu ngay dưới chân, các chỗ sau
        /// đón đầu, nên chạy thẳng thì trúng, đổi hướng thì né được.</summary>
        private void SendRoots()
        {
            if (rootsLeft > 0)
            {
                if (Time.time < nextRoot)
                    return;
                bool first = Age < 0.2f;
                nextRoot = Time.time + kind.rootGap;
                rootsLeft--;
                if (pack.Visible)
                    Plant(pack.Target + (first ? Vector2.zero : pack.HeroVelocity * (kind.rootFuse * 0.9f)));
                if (rootsLeft == 0)
                    until = Time.time + kind.rootFuse + 0.35f;
                return;
            }
            if (Time.time < until)
                return;
            rootsReady = Time.time + kind.rootCooldown;
            pack.EndTurn(this);
            Enter(Mood.Hunt);
        }

        private void Plant(Vector2 at)
        {
            RootSpot spot = null;
            foreach (var old in rootSpots)
                if (!old.pending && Time.time > old.due + RootBeats[^1])
                    spot = old;
            if (spot == null)
            {
                spot = new RootSpot
                {
                    fill = NewSprite("Rễ • nền", AmbienceSprites.SoftDot, warnRing.sharedMaterial),
                    ring = NewSprite("Rễ • viền", AmbienceSprites.Ripple, warnRing.sharedMaterial),
                    spikes = NewSprite("Rễ", null, body.sharedMaterial)
                };
                spot.fill.enabled = spot.ring.enabled = spot.spikes.enabled = false;
                rootSpots.Add(spot);
            }
            spot.at = at;
            spot.due = Time.time + kind.rootFuse;
            spot.pending = true;
        }

        /// <summary>Tới giờ thì rễ đâm lên: người chơi còn đứng trong vòng, chân chạm đất thì trúng.</summary>
        private void GrowRoots()
        {
            foreach (var spot in rootSpots)
            {
                if (!spot.pending || Time.time < spot.due)
                    continue;
                spot.pending = false;
                var hero = pack.Hero;
                if (hero == null)
                    continue;
                float distance = ((Vector2)hero.transform.position - spot.at).magnitude;
                hero.Actions.Combat.Jolt(0.35f * Mathf.InverseLerp(9f, 2f, distance));
                if (pack.Visible && pack.HeroAltitude < JumpClear && distance <= kind.rootRadius)
                    Wound(hero, kind.rootDamage);
            }
        }

        /// <summary>Bị đánh khựng, bỏ đuổi hay chết: những chỗ rễ chưa đâm lên thì thôi.</summary>
        private void Uproot()
        {
            if (mood is Mood.Delve or Mood.Rooted)
                rootsReady = Time.time + kind.rootCooldown * 0.6f;
            rootsLeft = 0;
            foreach (var spot in rootSpots)
                if (spot.pending)
                {
                    spot.pending = false;
                    spot.due = float.NegativeInfinity;
                }
        }

        /// <summary>Đòn nặng nện xuống đất: bụi toé quanh chỗ nện, người chơi đứng gần thì thấy đất rung.</summary>
        private void Thump(Vector2 at, float strength)
        {
            Puff(at);
            if (pack.Hero != null)
                pack.Hero.Actions.Combat.Jolt(strength * Mathf.InverseLerp(11f, 3f, ((Vector2)pack.Hero.transform.position - at).magnitude));
        }

        /// <summary>Bụi đất tung lên ở một chỗ.</summary>
        private void Puff(Vector2 at)
        {
            dustAt = at;
            dustBorn = Time.time;
        }

        private void DrawRoots()
        {
            if (!kind.Steady)
                return;
            foreach (var spot in rootSpots)
            {
                float age = Time.time - spot.due;
                spot.ring.enabled = spot.fill.enabled = spot.pending;
                if (spot.pending)
                    DrawRing(spot.ring, spot.fill, spot.at, kind.rootRadius, 1f + age / kind.rootFuse);
                spot.spikes.enabled = age > -CrackSeconds && age < RootBeats[^1];
                if (!spot.spikes.enabled)
                    continue;
                int beat = 0;
                while (age > 0f && beat < RootBeats.Length && age >= RootBeats[beat])
                    beat++;
                Prop(spot.spikes, sheet.Get(EnemySheet.Roots, 0, age <= 0f ? 0 : beat + 1), spot.at);
            }
        }

        private void DrawDust()
        {
            float since = Time.time - dustBorn;
            if (dust == null)
            {
                if (since > DustSeconds)
                    return;
                dust = NewSprite("Bụi", null, body.sharedMaterial);
            }
            dust.enabled = since < DustSeconds;
            if (dust.enabled)
                Prop(dust, sheet.Get(EnemySheet.Dust, 0, (int)(since / DustSeconds * Mathf.Max(1, sheet.Count(EnemySheet.Dust)))), dustAt);
        }

        /// <summary>Dựng một hình phụ đứng trên đất, trước hay sau nhân vật tuỳ chỗ đứng.</summary>
        private void Prop(SpriteRenderer image, in EnemySheet.Cell cell, Vector2 at) => Prop(image, cell, at, TongMonView.HeightAt(at));

        private void Prop(SpriteRenderer image, in EnemySheet.Cell cell, Vector2 at, float ground)
        {
            image.sprite = cell.Sprite;
            TongMonView.Stand(image.transform, TongMonView.ToView(at, ground), Vector3.one);
            image.transform.position += new Vector3(0f, 0f, -2.31f * cell.Below);
            bool front = pack.Hero == null || at.y < pack.Hero.transform.position.y;
            image.sortingOrder = order + (front ? 4 : -1) + StageOrder;
            Color ink = Color.Lerp(ShadeTint, Color.white, Mathf.Lerp(sunNow, 1f, sky != null ? sky.Darkness : 0f));
            image.color = ink;
        }
    }
}
