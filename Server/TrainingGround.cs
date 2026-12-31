using System.Numerics;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.SkillTrial;
using PhamNhanVanDao.World;

sealed class TrainingGround(IReadOnlyDictionary<string, ArenaSkill> skills)
{
    public TrainingGround() : this(ArenaSkill.Load()) { }
    readonly long[] fireUntil=new long[3+PostState.TrainingSites.Length];
    readonly PostState[] posts = [Fresh(-13, -24, 1), Fresh(-10, 3, 1), default,
        .. PostState.TrainingSites.Select(site => Fresh(site.x, site.y, 1))];
    readonly long[] hitAt = new long[3 + PostState.TrainingSites.Length];
    public int Count => posts.Length;

    static PostState Fresh(float x, float y, int generation, int capacity = PostState.MaxHp) =>
        new() { x = x, y = y, generation = generation, placed = true, hp = capacity, capacity = capacity };

    // A field hits a shared post once per server tick, independent of the
    // number of clients looking at it. It never adds a second five-second mark.
    public void Burn(Vector2 center,int damage,long now)
    {
        lock(posts)
        {
            for(int i=0;i<posts.Length;i++)
            {
                ref var post=ref posts[i];
                if(!post.placed || post.hp<=0 || Vector2.DistanceSquared(center,new Vector2(post.x,post.y))>
                    NineLotus.FieldRadius*NineLotus.FieldRadius)continue;
                post.caption="Thiêu đốt";
                post.source=NineLotus.Id;
                post.damage=Math.Min(post.hp,damage);
                post.hp-=post.damage;
                post.move=0;
                post.serial++;
                post.knockX=post.knockY=post.age=0;
                hitAt[i]=now;
            }
        }
    }

    public PostState[] Update(Pose player, PostAction[] actions, long[] lastHits, bool extended, Action<int>? learned=null)
    {
        lock (posts)
        {
            long now = Environment.TickCount64;
            for (int i = 0; i < posts.Length; i++)
            {
                ref var p = ref posts[i];
                if (!p.placed || p.serial == 0) continue;
                p.age = (now - hitAt[i]) * .001f;
                p.fireMs=(int)Math.Max(0,fireUntil[i]-now);
                if(p.fireMs==0)p.fireCode=0;
                if (p.age >= (p.hp == 0 ? 2 : 6))
                    p = Fresh(p.x, p.y, p.generation + 1, p.capacity);
            }
            foreach (var action in actions)
                if (string.IsNullOrEmpty(action.target) && (uint)action.index < posts.Length)
                    Apply(player, action, now, lastHits, learned);
            return extended ? (PostState[])posts.Clone() : posts[..3];
        }
    }

    void Apply(Pose player, PostAction action, long now, long[] lastHits, Action<int>? learned)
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
            for (int j = 0; j < posts.Length; j++)
                if (j != i && Vector2.DistanceSquared(point, new(posts[j].x, posts[j].y)) < 1.5f) return;
            post = Fresh(point.X, point.Y, post.generation + 1, action.sturdy ? PostState.SturdyHp : PostState.MaxHp);
            return;
        }
        if (!post.placed) return;
        if (i == 2 && action.kind == PostAction.Remove && delta.LengthSquared() <= 16)
        {
            post = new PostState { generation = post.generation + 1 };
            return;
        }
        if (post.hp == 0) return;
        if (action.kind == PostAction.Skill)
        {
            // Chỉ áp dụng cho bia tập. Không dùng sát thương do client gửi cho PvP.
            if (action.source is not { Length: > 0 and <= 24 } || !skills.TryGetValue(action.source, out var skill) ||
                (uint)action.move >= (skill.FireCode != 0 ? 3 : skill.Contacts?.Length ?? 3) || delta.LengthSquared() > 18 * 18 ||
                action.damage < 0 || action.damage > (skill.Id == PhamNhanVanDao.SkillTrial.HeavenScroll.Id && action.move == 2 ? 5000 : 3000) ||
                action.caption is not { Length: > 0 and <= 80 } ||
                action.caption.Any(c => char.IsControl(c) || c is '<' or '>') ||
                Math.Abs(action.x) > 1.01f || Math.Abs(action.y) > 1.01f) return;
            if (skill.FireCode is >0 and <NineLotus.Code)
            {
                if(action.damage>0)learned?.Invoke(skill.FireCode);
                post.fireCode=skill.FireCode;
                post.fireMs=FlameGrade.LifetimeMs;
                fireUntil[i]=now+post.fireMs;
            }
            post.source = action.source;
            post.caption = action.caption;
            post.damage = Math.Min(post.hp, action.damage);
            delta = new(action.x, action.y);
        }
        else
        {
            var form = WeaponForm.For(player.Gear.weapon);
            if (action.kind != PostAction.Strike || action.move is < 0 or > 2 || now - lastHits[i] < (form.Paired ? 45 : 220) ||
                (!form.Ranged && player.Lift > 1.5f)) return;
            var stats = TreasureStats.Sum(player.Gear.weapon, player.Gear.relic);
            float reach = (form.Reach + (action.move == 2 ? .4f : 0)) * (1 + stats.Reach * .01f);
            Vector2 origin = new(action.x, action.y);
            if (Vector2.Distance(origin, feet) > 1f) return;
            delta = new Vector2(post.x, post.y) - origin;
            if (delta.LengthSquared() < .0001f || delta.Length() > reach + .321f) return;
            int power = action.move switch { 0 => 42, 1 => 50, _ => 72 };
            post.source = string.Empty;
            post.caption = form.Name(action.move);
            post.damage = Math.Min(post.hp, (int)MathF.Round(power * (form.Paired ? .61f : 1) * (1 + stats.Power * .01f)));
            lastHits[i] = now;
        }
        post.hp -= post.damage;
        post.serial++;
        post.move = action.move;
        var knock = delta == Vector2.Zero ? Vector2.Zero : Vector2.Normalize(delta);
        post.knockX = knock.X;
        post.knockY = knock.Y;
        post.age = 0;
        hitAt[i] = now;
    }
}
