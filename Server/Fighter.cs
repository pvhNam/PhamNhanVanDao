using System.Numerics;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.World;

// Chỉ truy cập khi giữ khóa online. Máu đấu tập không ghi vào bản lưu.
sealed class Fighter(string name)
{
    public string Name => name;
    public Pose? Pose { get; private set; }
    int arena, hp = DuelState.MaxHp, damage, lastSwing;
    long seen, hitAt, nextAttack, shieldUntil;

    // Khớp hai mặt sân vát góc trong Tools/Blender/tong_mon_layout.py.
    static int Arena(float x, float y)
    {
        bool Inside(float left, float bottom, float right, float top, float corner)
        {
            float dx = Math.Min(x - left, right - x), dy = Math.Min(y - bottom, top - y);
            return dx >= 0 && dy >= 0 && dx + dy >= corner;
        }
        if (Inside(-35, -33, -9.5f, -18.5f, 1.5f)) return 1;
        return Inside(-25, -5, -8, 9, 1) ? 2 : 0;
    }

    public DuelState Status(long now) => new()
    {
        arena = arena, hp = hp, damage = now - hitAt < 400 ? damage : 0,
        down = hp == 0 ? Math.Max(1, (int)((hitAt + 3999 - now) / 1000)) : 0,
        protectedSpawn = now < shieldUntil
    };

    public void Update(Pose? pose, IEnumerable<Fighter> players, long now)
    {
        seen = now;
        Pose = pose;
        arena = pose == null ? 0 : Arena(pose.X, pose.Y);
        if (hp == 0 && now - hitAt >= 3000)
        {
            hp = DuelState.MaxHp;
            shieldUntil = now + 2000;
        }
        if (arena == 0 && now - hitAt >= 6000) hp = DuelState.MaxHp;
        if (pose == null) { lastSwing = 0; return; }
        var gear = pose.Gear;
        if (!gear.attacking || gear.swing <= lastSwing) return;
        if (arena == 0 || hp == 0) { lastSwing = gear.swing; return; }
        if (gear.phase < .35f) return;
        lastSwing = gear.swing;
        Vector2 aim = new(gear.aimX, gear.aimY);
        if (!gear.armed || now < nextAttack || aim.LengthSquared() is < .95f or > 1.05f) return;
        nextAttack = now + 300;
        shieldUntil = 0;
        aim = Vector2.Normalize(aim);
        var stats = TreasureStats.Sum(gear.weapon, gear.relic);
        float reach = (gear.move == 2 ? 2.05f : 1.65f) * (1 + stats.Reach * .01f) + .32f;
        int power = gear.move switch { 0 => 20, 1 => 24, _ => 34 };
        foreach (var other in players)
        {
            if (other == this || other.arena != arena || other.Pose is not { } target ||
                other.hp == 0 || now < other.shieldUntil || now - other.seen > 1000 ||
                Math.Abs(target.Lift - pose.Lift) > .95f) continue;
            Vector2 delta = new(target.X - pose.X, target.Y - pose.Y);
            float forward = Vector2.Dot(aim, delta);
            if (forward <= 0 || delta.LengthSquared() > reach * reach) continue;
            // Hai đường quét 74°/54° và đòn đâm hẹp như SectCombat.Strike.
            if (gear.move == 2 ? Math.Abs(aim.X * delta.Y - aim.Y * delta.X) > .37f :
                forward < delta.Length() * MathF.Cos((gear.move == 0 ? 74 : 54) * MathF.PI / 180)) continue;
            int guard = TreasureStats.Sum(target.Gear.weapon, target.Gear.relic).Guard;
            int amount = (int)MathF.Round(power * (1 + stats.Power * .01f) * (1 - guard * .01f));
            other.damage = Math.Min(other.hp, amount);
            other.hp -= other.damage;
            other.hitAt = now;
        }
    }
}
