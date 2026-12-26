using UnityEngine;

namespace PhamNhanVanDao.Enemies
{
    /// <summary>
    /// Loài doạ trước khi đánh (Dược Xà): cuộn mình ngủ ở ổ. Thấy người chơi thì ngóc đầu, xoè cánh doạ; lùi ra thì nó nằm xuống
    /// lại, lại gần thêm, đánh nó, hay lì ra đó quá lâu thì cả bầy lao vào.
    /// </summary>
    internal sealed partial class Enemy
    {
        private void Threaten(float dt)
        {
            Vector2 to = pack.Target - feet;
            float distance = to.magnitude;
            Face(to, dt);
            // lùi xa hơn tầm nhìn một chút mới thôi doạ, để khỏi ngóc lên nằm xuống liên tục ở mép
            if (!pack.Visible || distance > kind.sight + 1f)
                Enter(Mood.Rest, Random.Range(1.5f, 3f));
            else if (distance < kind.threat || Time.time >= until)
                pack.Rouse(this);
        }

        /// <summary>Khung hình lúc cuộn ngủ, lúc ngóc đầu doạ; null nếu đang làm việc khác.</summary>
        private EnemySheet.Cell? ThreatFrame()
        {
            if (!kind.Threatens)
                return null;
            switch (mood)
            {
                case Mood.Rest:
                    return sheet.Get(EnemySheet.Coil, facing, (int)(Time.time * 1.6f + (id.GetHashCode() & 0xff) * 0.37f) % Mathf.Max(1, sheet.Count(EnemySheet.Coil)));
                case Mood.Threaten:
                case Mood.Startle:
                    return sheet.Get(EnemySheet.Alarm, facing, (int)(Age * 9f) % Mathf.Max(1, sheet.Count(EnemySheet.Alarm)));
            }
            return null;
        }
    }
}
