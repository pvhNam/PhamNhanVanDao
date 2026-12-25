using System.Numerics;
using System.Text.Json;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.SkillTrial;
using PhamNhanVanDao.World;

// Chỉ truy cập khi giữ khóa online. Máu đấu tập không ghi vào bản lưu.
sealed class Fighter(string name)
{
    public string Name => name;
    public Pose? Pose { get; private set; }
    int arena, hp = DuelState.MaxHp, damage, lastSwing;
    long seen, hitAt, nextAttack, shieldUntil, brokenUntil;
    readonly Dictionary<(string target, string skill), (int cast, int beat, long time, double accrued)> contacts = new();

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
        if (pose == null) { lastSwing = 0; contacts.Clear(); return; }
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
        var form = WeaponForm.For(gear.weapon);
        float reach = (form.Reach + (gear.move == 2 ? .4f : 0)) * (1 + stats.Reach * .01f) + .32f;
        int power = gear.move switch { 0 => 20, 1 => 24, _ => 34 };
        foreach (var other in players)
        {
            if (other == this || other.arena != arena || other.Pose is not { } target ||
                other.hp == 0 || now < other.shieldUntil || now - other.seen > 1000 ||
                Math.Abs(target.Lift - pose.Lift) > .95f) continue;
            Vector2 delta = new(target.X - pose.X, target.Y - pose.Y);
            float forward = Vector2.Dot(aim, delta);
            if (forward <= 0 || delta.LengthSquared() > reach * reach) continue;
            float across = Math.Abs(aim.X * delta.Y - aim.Y * delta.X);
            if (form.Ranged || form.Style == HandStyle.Lash)
            {
                if (across > form.Lane) continue;
            }
            else if (form.Paired || gear.move != 2)
            {
                float arc = form.Paired ? 55 : gear.move == 0 ? 74 : 54;
                if (forward < delta.Length() * MathF.Cos(arc * MathF.PI / 180)) continue;
            }
            else if (across > .37f) continue;
            int guard = TreasureStats.Sum(target.Gear.weapon, target.Gear.relic).Guard;
            int amount = (int)MathF.Round(power * (1 + stats.Power * .01f) * (1 - guard * .01f));
            other.TakeHit(amount, now);
        }
    }

    void TakeHit(int amount, long now)
    {
        damage = Math.Min(hp, amount);
        hp -= damage;
        hitAt = now;
    }

    public void HitSkill(Fighter other, ArenaSkill skill, PostAction hit, long now)
    {
        if (other == this || arena == 0 || other.arena != arena || hp == 0 || other.hp == 0 ||
            now < other.shieldUntil || now - other.seen > 1000 || Pose is not { } from ||
            other.Pose is not { } to || Math.Abs(from.Lift - to.Lift) > skill.LiftLimit) return;

        var key = (other.Name, skill.Id);
        contacts.TryGetValue(key, out var last);
        if (hit.cast <= 0 || hit.cast < last.cast || hit.beat < 0 ||
            (hit.cast == last.cast && (hit.beat <= last.beat || skill.Mode == "SlowZone")) ||
            (hit.cast > last.cast && last.cast > 0 && now - last.time < 200)) return;
        var power = skill.PowerAt(hit, from, to, out bool paired);
        if (power <= 0) return;
        shieldUntil = 0;
        var stats = TreasureStats.Sum(from.Gear.weapon, from.Gear.relic);
        int guard = TreasureStats.Sum(to.Gear.weapon, to.Gear.relic).Guard;
        float amount = power * (1 + stats.Power * .01f) * (1 - guard * .01f);
        if (hit.empowered) amount *= 1.12f;
        if (hit.marked) amount *= 1.18f;
        if (skill.Mode == "Crimson" && now < other.brokenUntil) amount *= CrimsonArts.PierceBonus;
        // Cộng phần lẻ riêng cho mỗi đối thủ. Một kiếm nhỏ có thể gây ít hơn 1 HP.
        double before = last.cast == hit.cast ? last.accrued : 0;
        double after = Math.Min(ArenaSkill.MaxDamage, before + skill.DamageAt(hit.beat, amount, paired));
        contacts[key] = (hit.cast, hit.beat, now, after);
        int dealt = (int)Math.Round(after) - (int)Math.Round(before);
        if (dealt > 0) other.TakeHit(dealt, now);
        if (skill.Id == CrimsonArts.Fang && hit.beat == skill.Contacts!.Length - 1)
            other.brokenUntil = now + (long)(skill.Duration * 1000);
    }
}

// Sát thương PvP lấy từ danh mục Unity đóng gói cùng server, không đọc hit.damage.
sealed record ArenaSkill(string Id, string Mode, float Power, float BonusPower, float Range, float Radius,
    float Duration, float[]? Contacts)
{
    // Độ cao gửi lên bao gồm cả lúc người thi triển bay lên theo hoạt ảnh.
    public float LiftLimit => Id is "VK01-1" or HeavenScroll.Id or CrimsonArts.Prison ? 2 : .95f;

    public const int MaxDamage = DuelState.MaxHp * 7 / 10;
    float BasePower => Id == "CP28-2" ? 65 : Power;

    // Các chiêu này ghi sức mạnh từng nhịp trong danh mục. Chiêu khác ghi tổng cả lần dùng.
    int Repeats => Mode switch
    {
        "Combo" => 3, "Boomerang" => 2, "DamageZone" => Math.Max(1, (int)Duration), _ => 1
    };

    // 240 sát thương gốc sau các hệ số tương ứng một nửa trần PvP.
    int CastDamage(double power)
    {
        double full = power * Repeats;
        return (int)Math.Round(MaxDamage * full / (240 + full));
    }

    public static Dictionary<string, ArenaSkill> Load(out HashSet<string> effectIds)
    {
        using var stream = typeof(ArenaSkill).Assembly.GetManifestResourceStream("skills.json")!;
        using var catalog = JsonDocument.Parse(stream);
        var skills = catalog.RootElement.GetProperty("skills").Deserialize<ArenaSkill[]>(JsonSerializerOptions.Web)!;
        effectIds = skills.Select(s => s.Id).ToHashSet();
        var attacks = skills.Where(s => s.BasePower > 0 && s.Mode is not ("Restore" or "Enhance" or "Debuff"))
            .ToDictionary(s => s.Id);
        foreach (var s in attacks.Values)
        {
            int beats = s.Repeats;
            if (s.Id == "VK01-1") beats = 350;
            else if (s.Mode == "Crimson" || s.Id == HeavenScroll.Id) beats = s.Contacts?.Length ?? 0;
            double sum = Enumerable.Range(0, beats).Sum(i => s.DamageAt(i, s.BasePower, false));
            if (beats == 0 || Math.Round(sum) != s.CastDamage(s.BasePower))
                throw new InvalidDataException($"Sai phân bổ sát thương của {s.Id}");
        }
        return attacks;
    }

    public double DamageAt(int beat, float amount, bool paired)
    {
        int total = CastDamage(amount);
        if (Id == HeavenScroll.Id) return HeavenScroll.Power(total, beat);
        if (Mode == "Crimson") return CrimsonArts.Portion(Id, Contacts!.Length, beat, total);
        // Cùng tỉ lệ với TrialRelics.PowerShare cho 337 kiếm bạc, 12 hộ kiếm và kiếm cuối.
        if (Id == "VK01-1") return total * (beat < 337 ? .7 / 337 : beat < 349 ? .15 / 12 : .15);
        return (double)total / (paired ? 2 : Repeats);
    }

    public float PowerAt(PostAction hit, Pose from, Pose to, out bool paired)
    {
        paired = false;
        Vector2 start = new(from.X, from.Y), end = new(to.X, to.Y), center = new(hit.x, hit.y);
        float distance = Vector2.Distance(start, end);
        const float tolerance = .35f;
        if (Mode == "Crimson" || Id == HeavenScroll.Id)
        {
            if ((uint)hit.beat >= Contacts!.Length) return 0;
            if (Id == CrimsonArts.Fang) return distance <= Range + tolerance ? Power : 0;
            if (Vector2.Distance(start, center) > Range + tolerance ||
                Vector2.Distance(end, center) > Radius + tolerance) return 0;
            return Power;
        }
        if (Id == "VK01-1")
            return distance <= Range + tolerance && hit.beat < 350 ? Power : 0;
        paired = WeaponForm.For(from.Gear.weapon).Paired && Id != "CP15-2" &&
            Mode is "Cone" or "Counter" or "Projectile" or "FocusCone" or "Assassin" or "DebuffHit";
        // Phong Môn có thể trúng lần đầu khi đối thủ bước vào ở nhịp sau.
        int hits = Mode is "DamageZone" or "SlowZone" ? (int)Duration + 2 : paired ? 2 : Repeats;
        if (hit.beat >= hits) return 0;
        if (Mode is "Cone" or "Combo" or "FocusCone" or "Counter" or "Assassin")
        {
            Vector2 aim = new(hit.aimX, hit.aimY);
            if (aim.LengthSquared() is < .95f or > 1.05f || distance > Range + tolerance ||
                Vector2.Dot(aim, end - start) < .45f * distance) return 0;
        }
        else if (Id is "CP10-2" or "CP47-2" or "CP49-2")
        {
            if (distance > Range + tolerance) return 0;
        }
        else
        {
            float radius = Mode switch
            {
                "DamageZone" or "SlowZone" or "Detonate" => Radius + .75f,
                "Area" or "SummonBurst" => Id == "PT01-1" && hit.bonus ? 4.5f : Radius,
                _ => .68f
            };
            if (Vector2.Distance(start, center) > Range + tolerance ||
                Vector2.Distance(end, center) > radius + tolerance) return 0;
        }
        float power = BasePower;
        if (hit.bonus) power = Mode == "MarkBurst" ? power * 1.5f : Math.Max(power, BonusPower);
        return power;
    }
}
