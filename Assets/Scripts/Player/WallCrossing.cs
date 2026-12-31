using System.Collections.Generic;
using PhamNhanVanDao.World;
using UnityEngine;

namespace PhamNhanVanDao.Player
{
    // Chỉ ở tông môn. Nhảy đôi chỉ vượt dải tường đã đánh dấu. Ngự kiếm bay tự do trong biên bản đồ. Thế giới mở: WorldFlight.
    internal sealed class WallCrossing
    {
        public const float Clearance = 3.45f;
        private const float MaxCrossing = 7f;
        private readonly TongMonBackdrop map;
        private readonly Rigidbody2D body;
        private readonly BoxCollider2D feet;
        private readonly Vector2 half;
        private readonly ContactFilter2D solid = new() { useTriggers = false };
        private readonly Collider2D[] nearby = new Collider2D[16];
        private readonly List<EdgeCollider2D> bypassed = new();
        private Vector2 landing;
        private bool inFlight, wasTrigger, returning;
        public bool Active { get; private set; }
        /// <summary>Đang bay tự do trên cao, chưa hạ xuống.</summary>
        public bool Free => inFlight;
        public float BaseHeight { get; private set; }

        public WallCrossing(TongMonView view)
        {
            map = view.Backdrop;
            body = view.GetComponent<Rigidbody2D>();
            feet = view.GetComponent<BoxCollider2D>();
            half = feet.size * .5f + Vector2.one * .04f;
        }

        public void Reset()
        {
            foreach (var edge in bypassed)
                if (edge && feet) Physics2D.IgnoreCollision(feet, edge, false);
            bypassed.Clear();
            if (inFlight && feet) feet.isTrigger = wasTrigger;
            Active = inFlight = returning = false;
            BaseHeight = 0;
        }

        private bool ClearFooting(Vector2 point)
        {
            int count = Physics2D.OverlapBox(point, 2 * half, 0, solid, nearby);
            for (int i = 0; i < count; i++)
                if (nearby[i].attachedRigidbody != body) return false;
            return count < nearby.Length;
        }

        // Ngự kiếm chỉ đáp xuống chỗ trên đầu không có mái: hạ xuống giữa hiên nhà là đi xuyên mái.
        private bool OpenSky(Vector2 point) => !map.RoofedAt(point, half) && ClearFooting(point);

        // Tìm đất đáp có đủ chỗ đứng. Không tìm xuyên qua vùng cấm, kể cả khi hai mép chung collider.
        private bool FindBank(Vector2 from, Vector2 dir, float limit, out Vector2 bank)
        {
            bank = from;
            bool crossed = Active;
            for (float d = .1f; d <= limit; d += .1f)
            {
                bank = from + dir * d;
                int cell = map.WallAt(bank, half);
                if (cell == 255) break;
                if (cell != 0) crossed = true;
                else if (crossed && ClearFooting(bank)) return true;
            }
            return false;
        }

        private void NearestBank(Vector2 from)
        {
            float best = MaxCrossing;
            for (int i = 0; i < 16; i++)
            {
                float angle = i * Mathf.PI / 8;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                if (!FindBank(from, dir, best, out var bank)) continue;
                best = (bank - from).magnitude;
                landing = bank;
            }
        }

        private Vector2 Fly(Vector2 from, Vector2 velocity, bool flying, float dt)
        {
            if (!inFlight)
            {
                Reset(); // Có thể bật ngự kiếm giữa cú nhảy đôi.
                wasTrigger = feet.isTrigger;
                feet.isTrigger = true;
                inFlight = true;
            }

            if (flying)
            {
                returning = false;
                Vector2 next = map.ClampFlight(from + velocity * dt, half);
                int cell = map.WallAt(next, half);
                Active = cell != 0 || !OpenSky(next);
                BaseHeight = cell is > 0 and < 255 ? (cell - 1) * .1f : 0;
                return (next - from) / dt;
            }

            // Tắt F hoặc hết linh lực: duy trì độ cao cho đến khi cả hai chân ra chỗ trống.
            if (map.WallAt(from, half) == 0 && OpenSky(from))
            {
                Reset();
                return velocity;
            }

            Active = true;
            if (!returning || !ClearFooting(landing))
                returning = map.FindLanding(from, half, OpenSky, out landing);
            return returning ? Vector2.ClampMagnitude((landing - from) / dt, 10f) : Vector2.zero;
        }

        public Vector2 Move(Vector2 velocity, bool doubleJump, bool flying, float altitude)
        {
            Vector2 from = body.position;
            float dt = Time.fixedDeltaTime;
            if (inFlight || (flying && altitude >= Clearance && map.HasFlightGrid))
                return Fly(from, velocity, flying, dt);

            if (Active && map.WallAt(from, half) == 0) Reset();
            if (!Active)
            {
                if (!doubleJump || altitude < Clearance || velocity.sqrMagnitude < .001f)
                    return velocity;
                int next = map.WallAt(from + velocity * dt, half);
                if (next == 0 || next == 255) return velocity;
                if (!FindBank(from, velocity.normalized, MaxCrossing, out landing)) return velocity;
                Active = true;
            }

            // Chỉ nhảy đôi mới cần tìm bờ đối diện trước khi vượt tường.
            if (!ClearFooting(landing)) NearestBank(from);
            velocity = Vector2.ClampMagnitude((landing - from) / dt, Mathf.Max(7.5f, velocity.magnitude));

            Vector2 delta = velocity * dt;
            int wall = 0;
            int steps = Mathf.Max(1, Mathf.CeilToInt(delta.magnitude / .15f));
            for (int n = 1; n <= steps; n++)
            {
                wall = map.WallAt(from + delta * ((float)n / steps), half);
                if (wall == 255)
                {
                    NearestBank(from);
                    return Vector2.zero;
                }
                if (wall > 0) BaseHeight = (wall - 1) * .1f;
            }

            Vector2 size = 2 * half + new Vector2(Mathf.Abs(delta.x), Mathf.Abs(delta.y));
            int count = Physics2D.OverlapBox(from + .5f * delta, size, 0, solid, nearby);
            for (int i = 0; i < count; i++)
            {
                if (nearby[i] is not EdgeCollider2D edge || Physics2D.GetIgnoreCollision(feet, edge) ||
                    edge.gameObject.name != TongMonBackdrop.CollisionName) continue;
                Physics2D.IgnoreCollision(feet, edge, true);
                if (!bypassed.Contains(edge)) bypassed.Add(edge);
            }
            return velocity;
        }
    }
}
