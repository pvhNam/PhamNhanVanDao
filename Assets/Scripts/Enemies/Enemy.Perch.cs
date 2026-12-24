using PhamNhanVanDao.World;
using UnityEngine;

namespace PhamNhanVanDao.Enemies
{
    /// <summary>
    /// Loài nấp trên cao (Độc Chu): treo mình trong tán cây ngay trên ổ, người chơi đi tới gần thì buông tơ rơi xuống. Bỏ đuổi
    /// thì chạy về ổ, leo tơ lên nấp lại. Lúc nấp chỉ thấy bóng mờ dưới đất và một sợi tơ lấp loáng.
    /// </summary>
    internal sealed partial class Enemy
    {
        // thấp hơn chừng này mét thì chiêu thức với tới
        private const float Reach = 1.2f;
        private const float DropSeconds = 0.5f, LandSeconds = 0.22f, ClimbSpeed = 4.2f, FallSpeed = 9f;

        private SpriteRenderer silk;
        private float aloft, dropFrom;

        /// <summary>Đang ở trên tán cây, chưa thấy hình.</summary>
        private bool Hidden => mood == Mood.Lurk || mood == Mood.Drop && Time.time < until && aloft > kind.perch * 0.95f;

        /// <summary>Buông mình xuống sau <paramref name="delay"/> giây.</summary>
        private void LetGo(float delay)
        {
            dropFrom = aloft;
            Enter(Mood.Drop, delay);
        }

        private void SlideDown()
        {
            float t = Time.time - until;
            if (t < 0f)
                return;
            float fallen = Mathf.Clamp01(t / DropSeconds);
            aloft = dropFrom * (1f - fallen * fallen);
            Face(pack.Target - feet, Time.deltaTime);
            if (t >= DropSeconds + LandSeconds)
                Enter(pack.Alerted ? Mood.Hunt : Mood.GoHome);
        }

        private void ClimbUp(float dt)
        {
            aloft = Mathf.MoveTowards(aloft, kind.perch, ClimbSpeed * dt);
            if (aloft >= kind.perch)
                Enter(Mood.Lurk);
        }

        /// <summary>Khung hình khi đang ở trên sợi tơ; null nếu đang ở dưới đất.</summary>
        private int? HangFrame()
        {
            if (mood is not (Mood.Lurk or Mood.Drop or Mood.Climb))
                return null;
            if (mood == Mood.Drop && Time.time - until >= DropSeconds)
                return 3;
            // gần đất thì dang chân ra
            return aloft < 1.1f ? 2 : (int)(Time.time * 7f) & 1;
        }

        /// <summary>Sợi tơ từ bụng lên tán cây, tắt dần sau khi chạm đất.</summary>
        private void DrawSilk(Vector3 at)
        {
            if (!kind.Ambushes)
                return;
            bool on = mood is Mood.Lurk or Mood.Drop or Mood.Climb;
            if (silk == null)
            {
                if (!on)
                    return;
                silk = NewSprite("Tơ", AmbienceSprites.Thread, body.sharedMaterial);
            }
            float alpha = on ? 0.75f : 0f;
            if (Hidden)
                alpha = 0.16f + 0.14f * Mathf.Sin(Time.time * 1.7f + home.x);
            else if (mood == Mood.Drop && Time.time - until > DropSeconds)
                alpha *= 1f - Mathf.Clamp01((Time.time - until - DropSeconds) / LandSeconds);
            silk.enabled = alpha > 0.01f;
            if (!silk.enabled)
                return;
            // lúc nấp thì tơ buông lơ lửng xuống gần đất
            Vector3 low = Hidden ? TongMonView.ToView(feet, height + 1.1f) : at + new Vector3(0f, top * 0.85f, 0f);
            Vector3 high = TongMonView.ToView(feet, height + kind.perch + 1.2f);
            // dựng nghiêng như hình nhân vật để đầu trên có đúng độ sâu của ngọn cây, không bị cây phía sau che
            TongMonView.Stand(silk.transform, (low + high) * 0.5f + new Vector3(0f, 0f, 0.02f),
                new Vector3(0.4f, Mathf.Max(0.1f, high.y - low.y), 1f));
            silk.sortingOrder = body.sortingOrder - 1;
            Color ink = body.color;
            ink.a = alpha;
            silk.color = ink;
        }
    }
}
