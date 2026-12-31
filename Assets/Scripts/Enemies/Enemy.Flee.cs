using PhamNhanVanDao.World;
using UnityEngine;

namespace PhamNhanVanDao.Enemies
{
    /// <summary>
    /// Loài hiền (Linh Thố): gặm cỏ quanh ổ, thấy người chơi lại gần hay bị đánh thì chồm lên ngó một nhịp rồi bỏ chạy, vừa chạy
    /// vừa đổi hướng, lâu lâu phải chậm lại thở. Thoát đủ xa thì thôi, nhảy về ổ. Bị đuổi lâu mà chưa bắt được thì chui xuống hang,
    /// một lúc sau mới hiện lại ở ổ.
    /// </summary>
    internal sealed partial class Enemy
    {
        private const float BurrowSeconds = 0.3f, CalmSeconds = 1.6f;
        // chạy một hơi, rồi chậm lại thở: người đi bộ cũng có lúc đuổi kịp
        private const float SprintSeconds = 2.9f, BreathSeconds = 0.8f, BreathPace = 0.55f;
        // nhìn xa chừng này mét khi chọn hướng chạy
        private const float LookAhead = 4.5f;

        private Vector2 escape;
        private float fleeSince, lastFled = float.NegativeInfinity, safeSince, nextTurn, zigzag = 1f;

        /// <summary>Đã chui hẳn xuống hang, không còn thấy hình.</summary>
        private bool Burrowed => mood == Mood.Hide && Age > BurrowSeconds;

        /// <summary>Giật mình: ngó người chơi <paramref name="delay"/> giây rồi chạy.</summary>
        internal void Bolt(float delay)
        {
            if (!Alive || mood is Mood.Startle or Mood.Flee or Mood.Hide or Mood.Hurt)
                return;
            // vừa chạy thoát lại bị đuổi tiếp thì tính chung một lần
            if (Time.time - lastFled > 4f)
                fleeSince = Time.time;
            Enter(Mood.Startle, delay);
        }

        /// <summary>Trúng đòn thì hoảng, tìm hang chậm hơn: người chơi còn kịp đuổi tiếp.</summary>
        private void Falter()
        {
            if (kind.Timid)
                fleeSince = Mathf.Max(fleeSince, Time.time - kind.fleeSeconds * 0.6f);
        }

        private void RunAway(float dt)
        {
            Vector2 from = feet - pack.Target;
            float distance = from.magnitude;
            if (Time.time - lastFled > 1f)
                safeSince = Time.time;
            lastFled = Time.time;
            if (pack.Visible && distance < kind.flee + 4f)
                safeSince = Time.time;
            else if (Time.time - safeSince > CalmSeconds)
            {
                Enter(Mood.GoHome);
                return;
            }
            if (Time.time - fleeSince > kind.fleeSeconds && distance > 1.8f)
            {
                Puff(feet);
                Enter(Mood.Hide, kind.hideSeconds);
                return;
            }
            if (Time.time >= nextTurn || stuck > 0.2f)
            {
                stuck = 0f;
                escape = PickEscape(distance > 0.05f ? from / distance : heading);
                nextTurn = Time.time + Random.Range(0.45f, 0.9f);
            }
            bool panting = Mathf.Repeat(Time.time - fleeSince, SprintSeconds + BreathSeconds) > SprintSeconds;
            Go(feet + escape * LookAhead, kind.runSpeed * (panting ? BreathPace : 1f), dt);
        }

        /// <summary>
        /// Hướng chạy: xa người chơi, còn trống phía trước, gần giống hướng đang chạy. Ra xa ổ quá nửa <see cref="EnemyDefinition.leash"/>
        /// thì vòng dần về, nên không chạy tuột khỏi bãi cỏ. Mỗi lần đổi hướng lại lệch sang một bên.
        /// </summary>
        private Vector2 PickEscape(Vector2 away)
        {
            Vector2 back = home - feet;
            float far = back.magnitude / kind.leash;
            if (far > 0.01f)
                back.Normalize();
            float best = float.NegativeInfinity, start = Random.Range(0f, 30f);
            Vector2 choice = away;
            for (int i = 0; i < 12; i++)
            {
                float a = (start + i * 30f) * Mathf.Deg2Rad;
                var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float free = Blocked(feet, way, LookAhead, out var wall) ? wall.distance : LookAhead;
                float score = 1.6f * Vector2.Dot(way, away) + 1.1f * free / LookAhead + 0.35f * Vector2.Dot(way, escape) +
                              2.8f * Mathf.Max(0f, far - 0.5f) * Vector2.Dot(way, back) - (free < 1f ? 1.5f : 0f);
                if (score <= best)
                    continue;
                best = score;
                choice = way;
            }
            zigzag = -zigzag;
            Vector2 bent = Quaternion.Euler(0f, 0f, zigzag * Random.Range(12f, 34f)) * choice;
            return Blocked(feet, bent, 1.2f, out _) ? choice : bent;
        }

        private void StayHidden()
        {
            if (Time.time < until || Time.time < nextLook)
                return;
            nextLook = Time.time + 0.5f;
            // không chui lên ngay trước mặt người chơi
            if (pack.Hero == null || ((Vector2)pack.Hero.transform.position - home).sqrMagnitude > 81f)
                Appear();
        }

        /// <summary>Nhảy cóc: lúc đi thong thả thì chỉ tiến khi chân rời đất (khung 1–5 của hình), chạm đất thì gần như đứng lại.</summary>
        private float Hop(float pace) =>
            !kind.Timid || pace > kind.walkSpeed * 1.6f ? 1f : stride is > 0.14f and < 0.66f ? 1.6f : 0.35f;

        /// <summary>Khung hình riêng của loài hiền: chồm lên ngó, gặm cỏ; null nếu đang làm việc khác.</summary>
        private EnemySheet.Cell? MeekFrame()
        {
            if (!kind.Timid)
                return null;
            if (mood == Mood.Startle)
                return sheet.Get(EnemySheet.Alarm, facing, Age < 0.08f ? 0 : 1);
            // cứ bốn lần nghỉ thì ba lần gặm cỏ, một lần đứng ngóng
            int n = sheet.Count(EnemySheet.Graze);
            if (mood == Mood.Rest && speed < 0.15f && n > 0 && ((int)(since * 10f) & 3) != 0)
                return sheet.Get(EnemySheet.Graze, facing, (int)Mathf.Repeat(Time.time * 7f + (id.GetHashCode() & 0xff) * 0.37f, n));
            return null;
        }
    }
}
