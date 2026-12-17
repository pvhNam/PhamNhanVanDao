using System.Numerics;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.World;

sealed class TrainingGround
{
    readonly PostState[] posts = { Fresh(-13, -24, 1), Fresh(-10, 3, 1), default };
    readonly long[] hitAt = new long[3];

    static PostState Fresh(float x, float y, int generation) =>
        new() { x = x, y = y, generation = generation, placed = true, hp = PostState.MaxHp };

    public PostState[] Update(Pose player, PostAction action, long[] lastHits)
    {
        lock (posts)
        {
            long now = Environment.TickCount64;
            for (int i = 0; i < posts.Length; i++)
            {
                ref var p = ref posts[i];
                if (!p.placed || p.damage == 0) continue;
                p.age = (now - hitAt[i]) * .001f;
                if (p.age >= (p.hp == 0 ? 2 : 6))
                    p = Fresh(p.x, p.y, p.generation + 1);
            }
            if (action.kind != 0 && (uint)action.index < posts.Length)
                Apply(player, action, now, lastHits);
            return (PostState[])posts.Clone();
        }
    }

    void Apply(Pose player, PostAction action, long now, long[] lastHits)
    {
        int i = action.index;
        ref var post = ref posts[i];
        // Bỏ đòn gửi trễ nếu bia đã hồi sinh hoặc được đặt lại ở vị trí khác.
        if (post.generation != action.generation) return;
        Vector2 feet = new(player.X, player.Y);
        Vector2 delta = new Vector2(post.x, post.y) - feet;
        if (i == 2 && action.kind == PostAction.Place)
        {
            Vector2 point = new(action.x, action.y);
            if (Vector2.Distance(point, feet) > 2.5f) return;
            for (int j = 0; j < 2; j++)
                if (Vector2.DistanceSquared(point, new(posts[j].x, posts[j].y)) < 1.5f) return;
            post = Fresh(point.X, point.Y, post.generation + 1);
            return;
        }
        if (!post.placed) return;
        if (i == 2 && action.kind == PostAction.Remove && delta.LengthSquared() <= 16)
        {
            post = new PostState { generation = post.generation + 1 };
            return;
        }
        if (action.kind != PostAction.Strike || post.hp == 0 || action.move is < 0 or > 2 ||
            now - lastHits[i] < 220 || player.Lift > 1.5f) return;

        var stats = TreasureStats.Sum(player.Gear.weapon, player.Gear.relic);
        float reach = (action.move == 2 ? 2.05f : 1.65f) * (1 + stats.Reach * .01f);
        // Kiểm tra lại tầm tại điểm tiếp xúc, cho phép sai lệch giữa hai lần gửi vị trí.
        Vector2 origin = new(action.x, action.y);
        if (Vector2.Distance(origin, feet) > 1f) return;
        delta = new Vector2(post.x, post.y) - origin;
        if (delta.LengthSquared() < .0001f || delta.Length() > reach + .321f) return;

        int power = action.move switch { 0 => 42, 1 => 50, _ => 72 };
        post.damage = Math.Min(post.hp, (int)MathF.Round(power * (1 + stats.Power * .01f)));
        post.hp -= post.damage;
        post.move = action.move;
        var knock = Vector2.Normalize(delta);
        post.knockX = knock.X;
        post.knockY = knock.Y;
        post.age = 0;
        lastHits[i] = hitAt[i] = now;
    }
}
