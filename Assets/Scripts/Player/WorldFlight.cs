using PhamNhanVanDao.World;
using UnityEngine;

namespace PhamNhanVanDao.Player
{
    /// <summary>
    /// Ngự kiếm ở thế giới mở (lưới <c>_Fly.bytes</c> của vùng, Tools/Blender/the_gioi_bay.py). Vật gì thấp hơn chân người
    /// đang bay thì bay qua được: đá, rào, lều, tường cọc, nóc nhà, tán cây, sông hồ, bờ dốc. Vật cao hơn (tháp, tường
    /// thành, cổ thụ lớn) thì vẫn chặn, người lượn men theo. Độ cao bay tính theo mặt đất hay mặt nước bên dưới, lên xuống
    /// dần theo sườn. Tắt ngự kiếm ở chỗ không đáp được thì giữ độ cao, lướt tới chỗ đáp gần nhất rồi mới hạ.
    /// Tông môn có luật riêng ở <see cref="WallCrossing"/>. <see cref="HeroActions"/> giữ nhịp cất cánh, hạ cánh.
    /// </summary>
    internal sealed class WorldFlight
    {
        private const float Spare = 0.1f;               // chân phải cao hơn đỉnh vật chừng này thì mới qua
        private const float Over = 0.25f, Hop = 0.9f;   // nóc nhà cao hơn chân một chút: tự nhích lên cho cao hơn nóc
        private const float Stride = 0.2f;              // dò từng đoạn, ngắn hơn một ô lưới
        private const float LookSeconds = 0.35f, LookLeast = 0.6f;
        private const float RiseTime = 0.14f, SinkTime = 0.3f, Steepest = 18f;
        private const float GlideSpeed = 10f, StepUp = 0.6f;
        private const float Cell = 0.25f;               // ô lưới dữ liệu của thế giới (CELL trong the_gioi_dat.py)
        private const int Farthest = 280, Detour = 48;  // tính bằng ô: tìm chỗ đáp xa nhất, chịu đi xa thêm để khỏi đâm vật cao
        // bị chặn thì thử lượn sang bên (độ)
        private static readonly float[] Turns = { 25f, 50f, 75f };

        private readonly Rigidbody2D body;
        private readonly BoxCollider2D feet;
        private readonly Vector2 slim, half;            // khung chân lúc bay, và khung rộng hơn chút để chắc chỗ đáp
        private readonly ContactFilter2D solid = new() { useTriggers = false };
        private readonly Collider2D[] nearby = new Collider2D[16];
        private readonly float height;
        private Vector2 landing, heading;
        private float rise, side = 1f;
        private bool wasTrigger, routed;

        /// <summary>Đang bay, thân không chạm tường va chạm.</summary>
        public bool Active { get; private set; }

        /// <summary>Đã tắt ngự kiếm mà bên dưới không đáp được: giữ độ cao, đang lướt tới chỗ đáp.</summary>
        public bool Holding { get; private set; }

        /// <summary>Mặt tựa của độ cao bay (m): đất, mặt nước bên dưới, đã làm mượt.</summary>
        public float Floor { get; private set; }

        /// <param name="flightHeight">Độ cao bay bình thường trên mặt tựa (m).</param>
        public WorldFlight(TongMonView view, float flightHeight)
        {
            body = view.GetComponent<Rigidbody2D>();
            feet = view.GetComponent<BoxCollider2D>();
            slim = feet.size * 0.5f - Vector2.one * 0.02f;
            half = feet.size * 0.5f + Vector2.one * 0.04f;
            height = flightHeight;
        }

        /// <summary>
        /// Mỗi khung hình: nâng, hạ mặt tựa theo chỗ sắp bay tới, xem đã hạ cánh được chưa. <paramref name="altitude"/> là
        /// độ cao trên <see cref="Floor"/>.
        /// </summary>
        public void Tick(Vector2 at, bool flying, float altitude, float dt)
        {
            Holding = Active && !flying && !CanLand(body.position);
            if (!Active || dt <= 0f)
                return;
            float legs = flying ? height : altitude;    // chân sẽ ở cao chừng này trên mặt tựa
            // chỗ đang đứng, đúng chỗ của bước vật lý sắp tới, rồi dò xa dần
            float goal = Mathf.Max(Need(at, legs, !flying), Need(at + heading * Time.fixedDeltaTime, legs, !flying));
            float far = Mathf.Max(LookLeast, heading.magnitude * LookSeconds);
            if (heading.sqrMagnitude > 0.01f)
                for (float d = Cell; d <= far; d += Cell)
                    goal = Mathf.Max(goal, Need(at + heading.normalized * d, legs, !flying));
            // đang lơ lửng ngay trên một nóc nhà cao: không được chìm xuống qua nóc, kể cả khi phía trước không bay tới được
            if (WorldGround.FlightAt(at, slim, out FlightCells here) && here.Top <= Floor + altitude + Over)
                goal = Mathf.Max(goal, here.Top + Over - altitude);
            if (goal > float.MinValue)
                Floor = Mathf.SmoothDamp(Floor, goal, ref rise, goal > Floor ? RiseTime : SinkTime, Steepest, dt);
        }

        /// <summary>Bỏ giữa chừng (ngất, dịch chuyển): không để người kẹt lại trên mặt nước hay trong tảng đá.</summary>
        public void Cancel()
        {
            if (Active && !CanLand(body.position) && FindLanding(body.position, 0f))
                body.position = landing;
            Stop();
        }

        /// <summary>Vận tốc của bước vật lý này; <paramref name="altitude"/> là độ cao trên <see cref="Floor"/>.</summary>
        public Vector2 Move(Vector2 want, bool flying, float altitude)
        {
            Vector2 from = body.position;
            if (!Active)
            {
                if (!flying || !WorldGround.HasFlight)
                    return want;
                Active = true;
                routed = false;
                rise = 0f;
                Floor = WorldGround.HeightAt(from);
                wasTrigger = feet.isTrigger;
                feet.isTrigger = true;
            }
            float dt = Time.fixedDeltaTime;
            if (!flying)
            {
                if (CanLand(from))
                {
                    Stop();
                    return want;
                }
                if (!routed || !CanLand(landing))
                    routed = FindLanding(from, altitude);
                heading = routed ? Vector2.ClampMagnitude((landing - from) / dt, GlideSpeed) : Vector2.zero;
                // vật phía trước còn cao hơn chân: đứng chờ Tick nâng lên khỏi nóc rồi mới lướt tiếp
                bool rising = WorldGround.FlightAt(from + heading * dt, slim, out FlightCells next) &&
                    next.Top > Floor + altitude && !float.IsPositiveInfinity(next.Top);
                return rising ? Vector2.zero : heading;
            }
            routed = false;
            heading = want;
            Vector2 delta = want * dt;
            return delta.sqrMagnitude < 1e-8f ? Vector2.zero : (Steer(from, delta, altitude) - from) / dt;
        }

        private void Stop()
        {
            if (Active && feet)
                feet.isTrigger = wasTrigger;
            Active = Holding = routed = false;
            heading = Vector2.zero;
        }

        // đi thẳng, vướng vật cao thì lượn men theo nó như đi bộ men tường
        private Vector2 Steer(Vector2 from, Vector2 delta, float altitude)
        {
            // đang lọt trong một vật cao (không nên có): cho ra, miễn là không vào chỗ cao hơn hay ra ngoài vùng bay
            if (!Open(from, altitude))
                return WorldGround.FlightAt(from, slim, out FlightCells here) &&
                    WorldGround.FlightAt(from + delta, slim, out FlightCells there) && !float.IsPositiveInfinity(there.Top) &&
                    there.Top <= Mathf.Max(here.Top, Floor + altitude) ? from + delta : from;
            Vector2 to = Sweep(from, delta, altitude, out float left);
            if (left <= 0f)
                return to;
            foreach (float turn in Turns)
                for (int i = 0; i < 2; i++, side = -side)
                {
                    Vector2 way = Quaternion.Euler(0f, 0f, turn * side) * delta * (left * Mathf.Cos(turn * Mathf.Deg2Rad));
                    Vector2 end = Sweep(to, way, altitude, out float short_);
                    if (short_ <= 0f)
                        return end;
                }
            return to;
        }

        // đi tới đâu còn trống thì dừng ở đó; left: phần chưa đi được
        private Vector2 Sweep(Vector2 from, Vector2 delta, float altitude, out float left)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(delta.magnitude / Stride));
            Vector2 at = from;
            for (int n = 1; n <= steps; n++)
            {
                Vector2 next = from + delta * ((float)n / steps);
                if (!Open(next, altitude))
                {
                    left = 1f - (float)(n - 1) / steps;
                    return at;
                }
                at = next;
            }
            left = 0f;
            return at;
        }

        private bool Open(Vector2 at, float altitude)
        {
            if (!WorldGround.FlightAt(at, slim, out FlightCells cells))
                return false;
            float foot = Floor + altitude;
            // vừa rời đất thì bậc thềm, dốc đi bộ vẫn bước lên được
            return cells.Top <= foot - Spare && cells.Surface <= foot + Mathf.Max(0f, StepUp - altitude);
        }

        // mặt tựa cần có để bay qua chỗ này; vật cao quá thì không nhích theo, trừ khi đang ở trên cao hơn nó rồi (vừa bay ra
        // khỏi vách núi) thì giữ độ cao cho tới khi qua hẳn. climb: đang tự lướt đi tìm chỗ đáp, vật cao mấy cũng vượt lên trên
        private float Need(Vector2 at, float legs, bool climb)
        {
            if (!WorldGround.FlightAt(at, slim, out FlightCells cells))
                return float.MinValue;
            float over = cells.Top + Over - legs;
            bool lifted = climb ? !float.IsPositiveInfinity(over) : over <= Mathf.Max(cells.Surface + Hop, Floor + Spare);
            return lifted ? Mathf.Max(cells.Surface, over) : cells.Surface;
        }

        private bool CanLand(Vector2 at)
        {
            if (!WorldGround.FlightAt(at, half, out FlightCells cells) || !cells.Land)
                return false;
            int count = Physics2D.OverlapBox(at, 2f * half, 0f, solid, nearby);
            for (int i = 0; i < count; i++)
                if (nearby[i].attachedRigidbody != body)
                    return false;
            return count < nearby.Length;
        }

        // Tìm theo từng vành quanh người: chỗ đáp gần nhất mà đường thẳng tới đó không đâm vật cao. Phải đi quá xa thì thôi,
        // lấy chỗ gần nhất, lướt vượt lên trên vật cao; cắt qua chỗ cấm bay (ngoài mép thế giới) chỉ khi không còn chỗ nào khác.
        private bool FindLanding(Vector2 from, float altitude)
        {
            float clear = float.MaxValue, any = float.MaxValue, last = float.MaxValue;
            Vector2 nearest = from, desperate = from;
            for (int r = 1; r <= Farthest && r < clear && r < any + Detour; r++)
                for (int i = -r; i < r; i++)
                {
                    float distance = Mathf.Sqrt(r * r + i * i);
                    if (distance >= clear)
                        continue;
                    Vector2 offset = new Vector2(i, r) * Cell;
                    for (int k = 0; k < 4; k++, offset = new Vector2(offset.y, -offset.x))
                    {
                        Vector2 point = from + offset;
                        if (!WorldGround.FlightAt(point, Vector2.zero, out FlightCells cells) || !cells.Land || !CanLand(point))
                            continue;
                        bool straight = Straight(from, point, altitude, out bool barred);
                        if (barred && distance < last)
                        {
                            last = distance;
                            desperate = point;
                        }
                        if (!barred && distance < any)
                        {
                            any = distance;
                            nearest = point;
                        }
                        if (!straight)
                            continue;
                        clear = distance;
                        landing = point;
                        break;
                    }
                }
            if (clear == float.MaxValue)
                landing = any < float.MaxValue ? nearest : desperate;
            return any < float.MaxValue || last < float.MaxValue;
        }

        // barred: đường thẳng đó cắt qua chỗ cấm bay
        private bool Straight(Vector2 from, Vector2 to, float altitude, out bool barred)
        {
            bool open = true;
            barred = false;
            int steps = Mathf.CeilToInt((to - from).magnitude / Cell);
            for (int n = 1; n <= steps; n++)
            {
                if (!WorldGround.FlightAt(Vector2.Lerp(from, to, (float)n / steps), slim, out FlightCells cells) ||
                    float.IsPositiveInfinity(cells.Top))
                {
                    barred = true;
                    return false;
                }
                open &= cells.Top <= Mathf.Max(Floor, cells.Surface) + altitude - Spare;
            }
            return open;
        }
    }
}
