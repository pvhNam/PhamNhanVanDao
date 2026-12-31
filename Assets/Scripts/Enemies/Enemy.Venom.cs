using PhamNhanVanDao.World;
using UnityEngine;

namespace PhamNhanVanDao.Enemies
{
    /// <summary>
    /// Phun nọc từ xa: thu mình, bụng phồng lên (vòng đỏ hiện ở chỗ nhắm), rồi phun một giọt nọc bay vòng cung. Vòng đỏ còn
    /// đó tới lúc giọt nọc rơi xuống; ai còn đứng trong vòng thì trúng, mất khí huyết và nhiễm độc. Giọt nọc đã phun thì vẫn
    /// bay tiếp dù con phun bị đánh ngã.
    /// </summary>
    internal sealed partial class Enemy
    {
        private const float SpatSeconds = 0.5f, MouthHeight = 0.4f, SplashSeconds = 0.4f, PuddleSeconds = 1.1f;

        private SpriteRenderer glob, globGlow, splash;
        private Vector2 venomFrom, venomTo;
        private float venomHeight, venomBorn, venomFlight, spitReady, splashBorn = float.NegativeInfinity;
        private bool venomFlying;

        private bool TrySpit(Vector2 to)
        {
            float distance = to.magnitude;
            if (!kind.Spits || Time.time < spitReady || distance < kind.spitRange.x || distance > kind.spitRange.y || !Clear(to) ||
                !pack.TakeTurn(this))
                return false;
            goal = pack.Target;
            Enter(Mood.Spit, kind.spitWindup);
            return true;
        }

        private void AimSpit(float dt)
        {
            // nọc bay một lúc mới tới nên đón đầu xa hơn cú cắn
            Track(kind.spitWindup, 0.45f, dt);
            if (Time.time < until)
                return;
            spitReady = Time.time + kind.spitCooldown;
            venomFrom = feet + heading * kind.muzzle;
            venomTo = goal;
            venomHeight = TongMonView.HeightAt(feet) + MouthHeight;
            venomFlight = 0.3f + 0.05f * (venomTo - venomFrom).magnitude;
            venomBorn = Time.time;
            venomFlying = true;
            Enter(Mood.Spat);
        }

        /// <summary>Nọc tới nơi thì toé ra: người chơi còn đứng trong vòng, chân chạm đất thì trúng.</summary>
        private void FlyVenom()
        {
            if (!venomFlying || Time.time < venomBorn + venomFlight)
                return;
            venomFlying = false;
            splashBorn = Time.time;
            var hero = pack.Hero;
            if (hero != null && pack.Visible && pack.HeroAltitude < JumpClear &&
                ((Vector2)hero.transform.position - venomTo).magnitude <= kind.spitRadius)
                Wound(hero, kind.spitDamage, technique:true);
        }

        private void DrawVenom()
        {
            if (!kind.Spits)
                return;
            if (glob == null)
            {
                glob = NewSprite("Nọc", null, body.sharedMaterial);
                globGlow = NewSprite("Nọc • sáng", AmbienceSprites.SoftDot, warnRing.sharedMaterial);
                splash = NewSprite("Vũng nọc", null, body.sharedMaterial);
                globGlow.color = new Color(0.45f, 0.9f, 0.15f, 0.55f);
                globGlow.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
            }
            glob.enabled = globGlow.enabled = venomFlying;
            if (venomFlying)
            {
                float t = Mathf.Clamp01((Time.time - venomBorn) / venomFlight);
                float arc = 0.3f + 0.07f * (venomTo - venomFrom).magnitude;
                float high = Mathf.Lerp(venomHeight, TongMonView.HeightAt(venomTo) + 0.1f, t) + 4f * arc * t * (1f - t);
                Vector3 at = TongMonView.ToView(Vector2.Lerp(venomFrom, venomTo, t), high) + new Vector3(0f, 0f, -0.4f);
                glob.sprite = sheet.Get(EnemySheet.Venom, 0, (int)(Time.time * 14f) % Mathf.Max(1, sheet.Count(EnemySheet.Venom))).Sprite;
                glob.transform.SetPositionAndRotation(at, TongMonView.FacingCamera);
                globGlow.transform.SetPositionAndRotation(at, TongMonView.FacingCamera);
                glob.sortingOrder = order + 5;
                globGlow.sortingOrder = order + 4;
            }
            float age = Time.time - splashBorn;
            splash.enabled = age < SplashSeconds + PuddleSeconds;
            if (!splash.enabled)
                return;
            int n = Mathf.Max(1, sheet.Count(EnemySheet.Splash));
            splash.sprite = sheet.Get(EnemySheet.Splash, 0, Mathf.Min(n - 1, (int)(age / SplashSeconds * (n - 1)))).Sprite;
            // hình vẽ nhìn từ camera: kéo về phía camera cho nửa gần không chìm xuống đất
            splash.transform.SetPositionAndRotation(TongMonView.GroundPoint(venomTo) + new Vector3(0f, 0f, -0.8f), TongMonView.FacingCamera);
            splash.sortingOrder = order - 2;
            WorldSun.Flatten(TongMonView.GroundPoint(venomTo), kind.spitRadius);
            Color ink = body.color;
            ink.a = 1f - Mathf.Clamp01((age - SplashSeconds) / PuddleSeconds);
            splash.color = ink;
        }
    }
}
