using PhamNhanVanDao.World;
using UnityEngine;

namespace PhamNhanVanDao.Player
{
    /// <summary>
    /// Nhảy qua bờ bậc ở thế giới mở (sườn ruộng bậc thang chặn đi bộ, lưới <c>_Bank.bytes</c> của vùng). Đang nhảy mà
    /// chạm bờ bậc thì người bay tiếp qua sườn, rơi theo đúng cú nhảy đang có rồi đáp xuống bậc bên kia. Xuống bậc thì nhảy
    /// thường là đủ; lên bậc thì chân phải cao hơn mặt bậc trên (nhảy đôi). Chỗ có đá, cây, nước, kết giới thì không qua
    /// được như cũ. Mép đài truyền tống trận cũng qua theo cách này, và đi bộ từ trên đài ra thì tự nhún xuống
    /// (<see cref="AtLedge"/>). <see cref="HeroActions"/> giữ nhịp nhảy, lớp này giữ phần mặt bằng.
    /// </summary>
    internal sealed class StepJump
    {
        private const float Probe = 0.1f, Touch = 0.16f, Widest = 5f, Deepest = 6f;
        private const float Slowest = 3f, Fastest = 9f;
        private const float Step = 0.35f;       // hai bên lệch nhau ít hơn thế thì không phải bậc: trượt dọc bờ như thường
        private const float LedgeDrop = 1.6f;   // mép đài cao tới chừng này thì tự nhún xuống
        private const float LedgeRim = 0.15f;   // mép đài cao hơn chân quá chừng này thì đang đứng dưới đất, không phải trên đài
        private const int LedgeTurns = 3;       // qua mép đài: chỉ thẳng tới hoặc lệch 25° mỗi bên (ba hướng đầu của Turns)
        private const int Passable = TongMonBackdrop.Bank | TongMonBackdrop.Ledge;
        // thử lần lượt các hướng này quanh hướng đang bấm (độ): chạy chéo dọc bờ vẫn qua được
        private static readonly float[] Turns = { 0f, 25f, -25f, 50f, -50f, 70f, -70f };

        private readonly Rigidbody2D body;
        private readonly BoxCollider2D feet;
        private readonly Vector2 half;
        private readonly ContactFilter2D solid = new() { useTriggers = false };
        private readonly Collider2D[] nearby = new Collider2D[16];
        private Vector2 landing;
        private bool ghost, wasTrigger;     // ghost: đang bay qua sườn, thân không chạm tường va chạm

        /// <summary>Từ lúc rời bậc bên này tới lúc chân chạm đất bậc bên kia.</summary>
        public bool Active { get; private set; }

        /// <summary>Đã qua khỏi sườn bậc (còn đang rơi thì đi lại bình thường).</summary>
        public bool Across { get; private set; }

        /// <summary>Chân đang ở chỗ đứng được: rơi chạm đất ở đây thì đáp luôn, khỏi bay nốt tới chỗ đã chọn.</summary>
        public bool Grounded => Across || Standing(body.position);

        /// <summary>Độ cao mặt đất mà nhịp nhảy đang tính từ đó (m).</summary>
        public float Base { get; private set; }

        public StepJump(TongMonView view)
        {
            body = view.GetComponent<Rigidbody2D>();
            feet = view.GetComponent<BoxCollider2D>();
            half = feet.size * 0.5f + Vector2.one * 0.04f;
        }

        /// <summary>Chân đã chạm đất.</summary>
        public void Finish()
        {
            Solid();
            Active = Across = false;
        }

        /// <summary>Bỏ cú nhảy giữa chừng (ngất, dịch chuyển): không để người kẹt lại trong sườn bậc.</summary>
        public void Cancel()
        {
            if (ghost)
                body.position = landing;
            Finish();
        }

        /// <summary>Bấm nhảy lần nữa giữa chừng: nhịp nhảy mới tính từ mặt đất ngay dưới chân.</summary>
        public void Rebase(Vector2 at) => Base = WorldGround.HeightAt(at);

        /// <summary>
        /// Vận tốc của bước vật lý này. <paramref name="fallTime"/> cho biết còn bao nhiêu giây nữa thì chân rơi tới một
        /// độ cao tính từ <see cref="Base"/>.
        /// </summary>
        public Vector2 Move(Vector2 want, bool jumping, float altitude, System.Func<float, float> fallTime)
        {
            if (!jumping)
                return want;
            if ((!Active || Across) && !Begin(want, altitude, fallTime))
                return want;
            Vector2 way = landing - body.position;
            float left = way.magnitude, dt = Time.fixedDeltaTime;
            if (left < 0.03f)
            {
                Across = true;
                Solid();
                return want;
            }
            float seconds = Mathf.Max(fallTime(WorldGround.HeightAt(landing) - Base), dt);
            return way / left * Mathf.Min(Mathf.Clamp(left / seconds, Slowest, Fastest), left / dt);
        }

        /// <summary>
        /// Đang đi bộ trên đài truyền tống trận mà chân sắp ra khỏi mép cao hơn đất bên ngoài: nhún xuống được, và
        /// <paramref name="drop"/> là hụt xuống bao nhiêu mét. Từ dưới đất đi vào thì không: phải bấm nhảy.
        /// </summary>
        public bool AtLedge(Vector2 want, out float drop)
        {
            drop = 0f;
            float speed = want.magnitude;
            if (Active || speed < 0.5f)
                return false;
            Vector2 from = body.position, dir = want / speed;
            if ((WorldGround.BanksAt(from + dir * Touch, half) & TongMonBackdrop.Ledge) == 0)
                return false;
            for (int i = 0; i < LedgeTurns; i++)
            {
                Vector2 way = Quaternion.Euler(0f, 0f, Turns[i]) * dir;
                if (!Cross(from, way, out float far, out float top))
                    continue;
                float ground = WorldGround.HeightAt(from);
                drop = ground - WorldGround.HeightAt(from + way * far);
                if (drop >= Step && drop <= LedgeDrop && top <= ground + LedgeRim)
                    return true;
            }
            return false;
        }

        private bool Begin(Vector2 want, float altitude, System.Func<float, float> fallTime)
        {
            float speed = want.magnitude;
            if (speed < 0.5f)
                return false;
            Vector2 from = body.position, dir = want / speed;
            int touch = WorldGround.BanksAt(from + dir * Touch, half);
            if ((touch & Passable) == 0)
                return false;
            float ground = WorldGround.HeightAt(from), foot = Active ? Base : ground, best = float.MaxValue;
            bool ledge = (touch & TongMonBackdrop.Ledge) != 0;
            for (int i = 0; i < (ledge ? LedgeTurns : Turns.Length); i++)
            {
                float turn = Turns[i];
                Vector2 way = Quaternion.Euler(0f, 0f, turn) * dir;
                if (!Cross(from, way, out float far, out float top))
                    continue;
                float cost = far * (1f + Mathf.Abs(turn) / 60f);
                if (cost >= best)
                    continue;
                float rise = WorldGround.HeightAt(from + way * far) - ground;
                if (Mathf.Abs(rise) < Step || rise > altitude - 0.05f || rise < -Deepest)
                {
                    // nhảy lên đài mà chân chưa đủ cao thì chờ, đừng vòng qua góc đài rồi rơi xuống chỗ khác
                    if (ledge && i == 0 && rise >= Step)
                        return false;
                    continue;
                }
                // từ dưới đất băng qua một góc đài rồi lại xuống đất: không phải lên đài
                if (ledge && rise < 0f && top > ground + LedgeRim)
                    continue;
                // rơi tới mặt bậc kia trước khi kịp sang tới nơi: chân sẽ lún vào sườn
                if (fallTime(ground + rise - foot) < far / Fastest - 0.05f)
                    continue;
                best = cost;
                // còn đà thì đáp xa thêm, tới đâu trống thì thôi
                float reach = speed * fallTime(ground + rise - foot);
                while (far + Probe <= reach && Standing(from + way * (far + Probe)))
                    far += Probe;
                landing = from + way * far;
            }
            if (best == float.MaxValue)
                return false;
            Base = foot;
            wasTrigger = feet.isTrigger;
            feet.isTrigger = ghost = Active = true;
            Across = false;
            return true;
        }

        // đi thẳng qua sườn bậc tới chỗ đứng được đầu tiên; gặp chỗ chặn hẳn hay sườn rộng quá thì thôi. top: chỗ cao nhất đi qua
        private bool Cross(Vector2 from, Vector2 way, out float far, out float top)
        {
            bool bank = false;
            top = float.MinValue;
            for (far = Probe; far <= Widest; far += Probe)
            {
                Vector2 at = from + way * far;
                int cells = WorldGround.BanksAt(at, half * 0.6f);
                if ((cells & TongMonBackdrop.Blocked) != 0)
                    return false;
                bank |= (cells & Passable) != 0;
                top = Mathf.Max(top, WorldGround.HeightAt(at));
                if (bank && Standing(at))
                    return true;
            }
            return false;
        }

        private bool Standing(Vector2 at)
        {
            if (WorldGround.BanksAt(at, half) != 0)
                return false;
            int count = Physics2D.OverlapBox(at, 2f * half, 0f, solid, nearby);
            for (int i = 0; i < count; i++)
                if (nearby[i].attachedRigidbody != body)
                    return false;
            return count < nearby.Length;
        }

        private void Solid()
        {
            if (ghost && feet)
                feet.isTrigger = wasTrigger;
            ghost = false;
        }
    }
}
