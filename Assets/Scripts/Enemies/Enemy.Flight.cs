using UnityEngine;

namespace PhamNhanVanDao.Enemies
{
    /// <summary>
    /// Loài bay (Độc Phong): lơ lửng trên mặt đất, cánh vỗ không ngừng. Vây người chơi thì bay giật cục: vọt tới một chỗ, lượn một
    /// nhịp rồi vọt sang chỗ khác. Muốn chích thì bốc lên cao, chìa ngòi rồi bổ xuống giữa vòng đỏ. Chết thì rơi xuống đất.
    /// </summary>
    internal sealed partial class Enemy
    {
        // mỗi giây đổi bao nhiêu khung cánh
        private const float FlapRate = 22f;
        private const float RiseBeforeSting = 0.3f, StingHeight = 0.04f;

        private Vector2 dart;
        private float nextDart, altitude;

        /// <summary>Bay giật cục quanh người chơi, mặt luôn hướng về người chơi.</summary>
        private void Swarm(Vector2 to, float dt)
        {
            if (Time.time >= nextDart)
            {
                // từ phía mình đang đứng lệch sang một bên, để không bay xuyên qua người chơi
                float a = Mathf.Atan2(-to.y, -to.x) + Random.Range(-75f, 75f) * Mathf.Deg2Rad;
                dart = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(1.8f, 3f);
                nextDart = Time.time + Random.Range(0.65f, 1.3f);
            }
            Vector2 spot = pack.Target + dart;
            float far = (spot - feet).magnitude;
            // vọt nhanh lúc đầu, chậm dần khi tới nơi
            if (far > 0.12f)
                Go(spot, Mathf.Lerp(0.8f, kind.runSpeed, far / 1.5f), dt, to.magnitude > 6f);
            if (to.magnitude <= 6f)
                Face(to, dt);
        }

        /// <summary>Đang cách đất bao nhiêu, chưa kể phần đã có sẵn trong hình.</summary>
        private float Altitude()
        {
            float dt = Time.deltaTime, seed = (id.GetHashCode() & 0xff) * 0.1f;
            if (mood == Mood.Dead)
                return altitude = Mathf.MoveTowards(altitude, 0f, 1.8f * dt);
            float want = kind.hover + 0.07f * Mathf.Sin(Time.time * 4.3f + seed) + 0.03f * Mathf.Sin(Time.time * 11f + seed * 3f);
            float quick = 7f;
            if (mood == Mood.Windup)
                want = kind.hover + RiseBeforeSting;
            else if (mood == Mood.Leap || mood == Mood.Recover && Age < kind.recover * 0.45f)
            {
                want = StingHeight;
                quick = 18f;
            }
            return altitude = Mathf.Lerp(altitude, want, 1f - Mathf.Exp(-quick * dt));
        }

        /// <summary>
        /// Khung hình của loài bay. Đứng và bay là vòng vỗ cánh; chích và trúng đòn thì mỗi dáng có hai khung, cánh giơ và cánh hạ.
        /// Null nếu là loài đi dưới đất, hoặc đang ngã.
        /// </summary>
        private EnemySheet.Cell? FlightFrame()
        {
            if (!kind.Flies || mood == Mood.Dead)
                return null;
            int flap = (int)(Time.time * FlapRate) + (id.GetHashCode() & 7), pose;
            switch (mood)
            {
                // chích: 0–2 dựng người chìa ngòi, 3–4 lao, 5–6 ghì ngòi, 7–8 lùi ra
                case Mood.Windup:
                    pose = Mathf.Min(2, (int)(Age / kind.windup * 4f));
                    break;
                case Mood.Leap:
                    pose = Age < LeapSeconds * 0.5f ? 3 : 4;
                    break;
                case Mood.Recover:
                    int rest = Mathf.Max(1, sheet.Count(EnemySheet.Bite) / 2 - 5);
                    pose = 5 + Mathf.Min(rest - 1, (int)(Age / kind.recover * rest));
                    break;
                case Mood.Hurt when Lift > 0.1f || Age < HurtSeconds + 0.1f:
                    pose = Lift > 0.1f ? 1 : Mathf.Min(2, (int)(Age / HurtSeconds * 3f));
                    return sheet.Get(EnemySheet.Hurt, facing, pose * 2 + (flap & 1));
                default:
                    string clip = speed > kind.runSpeed * 0.45f ? EnemySheet.Run : EnemySheet.Idle;
                    return sheet.Get(clip, facing, flap % Mathf.Max(1, sheet.Count(clip)));
            }
            return sheet.Get(EnemySheet.Bite, facing, pose * 2 + (flap & 1));
        }
    }
}
