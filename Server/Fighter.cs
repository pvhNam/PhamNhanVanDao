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
    long seen, hitAt, nextAttack, shieldUntil;
    int flameCast, extinguished, lotusFires;
    public int CollectedFires { get; set; }
    public int Realm { get; set; }
    NineLotus.Cast? lotusCast;
    int lotusCounter, lotusBacklash;
    void Backlash(NineLotus.Cast source,Fighter target,long now)
    {
        if(hp<=0 || !source.TakeBacklash(target.Realm))return;
        // The duelling bar is integral. Round the loss down so 1 HP survives.
        TakeHit(hp/2,now);
        lotusBacklash++;
    }
    public bool CanHitPost(PostAction hit)
    {
        if(hit.kind!=PostAction.Skill)return true;
        if(hit.source==NineLotus.Id && NineLotus.CountOf(CollectedFires)<NineLotus.Count)return false;
        return hit.cast==0 || hit.cast>extinguished;
    }
    sealed class LotusField(Vector2 center,int mask,long now,int groundArena,NineLotus.Cast source)
    {
        internal readonly Vector2 Center=center;
        internal readonly int Mask=mask, Arena=groundArena;
        internal readonly NineLotus.Cast Source=source;
        internal int Pulses;
        internal float Seconds(long time)=>(time-now)*.001f;
    }
    readonly List<LotusField> fields=new(2);

    LotusGroundState[] GroundStatus(long now)
    {
        if(fields.Count==0)return Array.Empty<LotusGroundState>();
        return fields.Where(f=>f.Arena==arena && f.Seconds(now)<NineLotus.BurnSeconds)
            .Select(f=>new LotusGroundState{x=f.Center.X,y=f.Center.Y,petals=f.Mask,cast=f.Source.Serial,seconds=f.Seconds(now)}).ToArray();
    }

    // Resolve damage from the server's saved point and fire mask, including
    // when the caster moves or starts another skill. Never trust a client tick.
    void AdvanceFields(IEnumerable<Fighter> players,long now,TrainingGround? training)
    {
        for(int i=fields.Count-1;i>=0;i--)
        {
            var f=fields[i];
            float seconds=f.Seconds(now);
            int due=NineLotus.PulseCount(seconds);
            while(f.Pulses<due)
            {
                f.Pulses++;
                int amount=NineLotus.BurnDamage(f.Mask);
                training?.Burn(f.Center,amount,now);
                if(f.Arena==0)continue;
                foreach(var other in players)
                {
                    if(other==this || other.arena!=f.Arena || other.hp<=0 || other.Pose is not {} target ||
                       now<other.shieldUntil || now-other.seen>1000 || target.Lift>.95f)continue;
                    if(Vector2.DistanceSquared(f.Center,new Vector2(target.X,target.Y))>
                       NineLotus.FieldRadius*NineLotus.FieldRadius)continue;
                    int guard=TreasureStats.Sum(target.Gear.weapon,target.Gear.relic).Guard;
                    other.TakeHit(Math.Max(1,(int)MathF.Round(amount*(1-guard*.01f))),now);
                    Backlash(f.Source,other,now);
                }
            }
            if(seconds>=NineLotus.BurnSeconds)fields.RemoveAt(i);
        }
    }
    long flameUntil, flameBegan, clashAt;
    Vector2 origin, goal, clashPoint, clashDir;
    int clashId, winner, loser;
    float strike;
    float FireAge(long now) => (now-flameBegan)*(.001f*FlameGrade.Tempo);
    ArenaSkill? flame;

    int ActiveFire(long now) => hp>0 && arena>0 && now<flameUntil ? flame?.FireCode ?? 0 : 0;

    public void FireAction(PostAction action, ArenaSkill art, long now)
    {
        if (art.FireCode==0 || action.cast<=0) return;
        if (action.kind==PostAction.Quench)
        {
            if (action.cast==flameCast && flame==art)
            {
                if(art.Id==NineLotus.Id && action.beat==NineLotus.Contacts.Length &&
                   hp>0 && action.cast>extinguished && now>=flameUntil-150 && now<=flameUntil+1000)
                    fields.Add(new LotusField(goal,lotusFires,now,arena,lotusCast!));
                flame=null;
            }
            return;
        }
        if (action.kind!=PostAction.Ignite || (arena==0 && art.Id!=NineLotus.Id) || hp<=0 || Pose==null ||
            action.cast<=flameCast || ActiveFire(now)!=0) return;
        Vector2 start=new(Pose.X,Pose.Y),end=new(action.x,action.y);
        float distance=Vector2.Distance(start,end);
        if(!float.IsFinite(distance) || distance>art.Range+.35f ||
            art.Contacts==null || art.Waves==null || art.Contacts.Length==0)return;
        int petals=art.Id==NineLotus.Id?NineLotus.Best(CollectedFires):0;
        if(art.Id==NineLotus.Id && NineLotus.Strength(petals)==0)return;
        lotusFires=petals;
        lotusCast=art.Id==NineLotus.Id?new NineLotus.Cast(Realm,action.cast):null;
        origin=start;
        goal=end;
        flameBegan=now;
        strike=art.Contacts[0];
        for(int beat=0;beat<art.Waves.Length;beat++)
            if(art.Waves[beat].Hits(distance,distance,0,0)){strike=art.Contacts[beat];break;}
        flame=art;
        flameCast=action.cast;
        flameUntil=now+(long)Math.Ceiling(1000*art.Span/FlameGrade.Tempo);
        shieldUntil=0;
    }

    // Called under the world lock, before handling damage. Process the earliest
    // crossing first: a lost seed must not burn a third one farther downrange.
    public static void ResolveFlames(IEnumerable<Fighter> online,long now,TrainingGround? training=null)
    {
        foreach(var caster in online)
            if(caster.fields.Count!=0)caster.AdvanceFields(online,now,training);
        List<Fighter>? live=null;
        foreach(var f in online)
        {
            int code=f.ActiveFire(now);
            if(code!=0 && now-f.seen<1000 && f.FireAge(now)>=FlameFlight.Release+FlameFlight.Delay(code))
                (live??=new()).Add(f);
        }
        if(live==null || live.Count<2)return;
        while(true)
        {
            Fighter? strong=null,weak=null;
            float first=-1;
            Vector2 where=default;
            for(int i=0;i<live.Count;i++)
            for(int j=i+1;j<live.Count;j++)
            {
                var a=live[i];
                var b=live[j];
                int ca=a.ActiveFire(now),cb=b.ActiveFire(now);
                if(a.arena!=b.arena || ca==0 || cb==0 || Math.Abs(a.Pose!.Lift-b.Pose!.Lift)>.95f)continue;
                int result=FlameGrade.Clash(ca,cb);
                if(!FlameFlight.Intersect(a.origin,a.goal,ca,a.FireAge(now),
                    b.origin,b.goal,cb,b.FireAge(now),out float ago,out var point) || ago<=first)continue;
                first=ago;
                where=point;
                strong=result>0?a:b;
                weak=result>0?b:a;
            }
            if(strong==null || weak==null)return;
            long when=now-(long)Math.Round(first*1000/FlameGrade.Tempo);
            var travel=Vector2.Normalize(strong.goal-strong.origin);
            strong.RecordClash(when,where,travel,strong.ActiveFire(now),weak.ActiveFire(now));
            weak.RecordClash(when,where,travel,strong.ActiveFire(now),weak.ActiveFire(now));
            if(FlameGrade.Clash(strong.ActiveFire(now),weak.ActiveFire(now))==0)
            {
                strong.extinguished=strong.flameCast;
                strong.flame=null;
            }
            weak.extinguished=weak.flameCast;
            weak.flame=null;
        }
    }

    void RecordClash(long time,Vector2 point,Vector2 direction,int high,int low)
    {
        clashId++;
        clashAt=time;
        clashPoint=point;
        clashDir=direction;
        winner=high;
        loser=low;
    }
    readonly Dictionary<(string target, string skill), (int cast, int beat, long time)> contacts = new();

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
        lotusGround=GroundStatus(now),lotusCounter=lotusCounter,lotusBacklash=lotusBacklash,
        activeFire=ActiveFire(now), lotusFires=lotusFires, extinguishedCast=extinguished,fireCast=flameCast,
        fireX=origin.X,fireY=origin.Y,fireToX=goal.X,fireToY=goal.Y,
        fireAge=flame==null?0:FireAge(now),fireStrike=strike,
        clashId=winner>0 && now-clashAt<750?clashId:0,clashAge=(now-clashAt)*(.001f*FlameGrade.Tempo),
        clashWinner=winner,clashLoser=loser,clashX=clashPoint.X,clashY=clashPoint.Y,
        clashDirX=clashDir.X,clashDirY=clashDir.Y,
        protectedSpawn = now < shieldUntil
    };

    public void Update(Pose? pose, IEnumerable<Fighter> players, long now)
    {
        seen = now;
        Pose = pose;
        int previousArena=arena;
        arena = pose == null ? 0 : Arena(pose.X, pose.Y);
        if(previousArena!=arena || hp==0){flame=null;winner=0;}
        if(pose==null){flameCast=extinguished=0;fields.Clear();}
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
            other.Pose is not { } to) return;
        // The caster levitates up to 1.243 m during the rain. Its blades strike the ground.
        float maxLift = skill.Myriad ? 2f : skill.Id == EmperorDamage.Id &&
            hit.beat < EmperorDamage.Slam && from.Lift > to.Lift ? 1.25f : .95f;
        if (Math.Abs(from.Lift - to.Lift) > maxLift) return;

        var key = (other.Name, skill.Id);
        contacts.TryGetValue(key, out var last);
        if (hit.cast <= 0 || hit.cast < last.cast || hit.beat < 0 ||
            (hit.cast == last.cast && hit.beat <= last.beat) ||
            (hit.cast > last.cast && last.cast > 0 && now - last.time < 200)) return;
        var power = skill.PowerAt(hit, from, to, lotusFires);
        if (power <= 0) return;
        // Bind damage to the surviving flight and to the original aim.
        // Do not award damage for a replay or a pre-emptive body hit.
        if(skill.FireCode!=0 && (hit.cast<=extinguished || hit.cast!=flameCast || flame!=skill ||
            ActiveFire(now)==0 || Vector2.DistanceSquared(goal,new Vector2(hit.x,hit.y))>.0025f ||
            skill.Contacts==null || hit.beat>=skill.Contacts.Length ||
            FireAge(now)+.055f<skill.Contacts[hit.beat]))return;
        contacts[key] = (hit.cast, hit.beat, now);
        // Consume this validated contact before blocking it, so a replay
        // cannot apply the same strike after the lotus has faded.
        if(other.ActiveFire(now)==NineLotus.Code && other.lotusCast!.Counters(Realm,skill.Id))
        {
            other.lotusCounter++;
            return;
        }
        shieldUntil = 0;
        var stats = TreasureStats.Sum(from.Gear.weapon, from.Gear.relic);
        int guard = TreasureStats.Sum(to.Gear.weapon, to.Gear.relic).Guard;
        float amount = power * (1 + stats.Power * .01f) * (1 - guard * .01f);
        if (hit.empowered) amount *= 1.12f;
        if (hit.marked) amount *= 1.18f;
        other.TakeHit(Math.Max(1, (int)MathF.Round(amount)), now);
        if(skill.Id==NineLotus.Id)Backlash(lotusCast!,other,now);
    }
}

// Sát thương PvP lấy từ danh mục Unity đóng gói cùng server, không đọc hit.damage.
sealed record ArenaSkill(string Id, string Mode, float Power, float BonusPower, float Range, float Radius, float Duration)
{
    public bool Myriad => Id == "VK01-1";
    public FlameWave[]? Waves { get; init; }
    public float[]? Contacts { get; init; }
    public int Fire { get; init; }
    public float Span { get; init; }
    public int FireCode => Id==NineLotus.Id ? NineLotus.Code : Mode=="DiHoa" && Fire is >=0 and <15 ? Fire+1 : 0;

    public static Dictionary<string, ArenaSkill> Load()
    {
        using var stream = typeof(ArenaSkill).Assembly.GetManifestResourceStream("skills.json")!;
        using var catalog = JsonDocument.Parse(stream);
        var skills = catalog.RootElement.GetProperty("skills").Deserialize<ArenaSkill[]>(JsonSerializerOptions.Web)!;
        using var flames = typeof(ArenaSkill).Assembly.GetManifestResourceStream("flames.json")!;
        using var book = JsonDocument.Parse(flames);
        var arts = book.RootElement.GetProperty("skills").Deserialize<ArenaSkill[]>(
            new JsonSerializerOptions(JsonSerializerDefaults.Web) { IncludeFields = true })!;
        var lotus=new ArenaSkill(NineLotus.Id,"KimLien",1,0,NineLotus.Range,NineLotus.Radius,0)
            { Contacts=NineLotus.Contacts, Waves=NineLotus.Waves, Span=NineLotus.Span };
        return skills.Concat(arts).Append(lotus).Where(s => s.Power > 0 && s.Mode is not ("Restore" or "Enhance" or "Debuff"))
            .ToDictionary(s => s.Id);
    }

    public float PowerAt(PostAction hit, Pose from, Pose to,int petals=0)
    {
        Vector2 start = new(from.X, from.Y), end = new(to.X, to.Y), center = new(hit.x, hit.y);
        float distance = Vector2.Distance(start, end);
        const float tolerance = .35f;
        if (FireCode!=0)
        {
            var length = Vector2.Distance(start, center);
            if (Waves == null || (uint)hit.beat >= Waves.Length || length > Range + tolerance ||
                distance > Range + Radius + tolerance) return 0;
            var aim = length > .001f ? (center - start) / length : new Vector2(hit.aimX,hit.aimY);
            if (aim.LengthSquared() is < .95f or > 1.05f) return 0;
            var p = end-start;
            return Waves[hit.beat].Hits(length,Vector2.Dot(p,aim),p.Y*aim.X-p.X*aim.Y,tolerance)
                ? Id==NineLotus.Id ? NineLotus.Damage(petals,hit.beat) : Power : 0;
        }
        if (Myriad)
        {
            if (distance > Range + tolerance || hit.beat >= 350) return 0;
            // Cùng tỉ lệ với TrialRelics.PowerShare cho 337 kiếm bạc, 12 hộ kiếm và kiếm cuối.
            return Power * (hit.beat < 337 ? .7f / 337 : hit.beat < 349 ? .15f / 12 : .15f);
        }
        if (Id == EmperorDamage.Id)
        {
            if (hit.beat < 0 || hit.beat >= EmperorDamage.Slam + (int)Duration + 2 ||
                Vector2.Distance(start, center) > Range + tolerance) return 0;
            float reach = Radius + .75f;
            if (hit.beat < EmperorDamage.Slam)
            {
                var contact = EmperorDamage.AtBeat(hit.beat);
                center += new Vector2(contact.X, contact.Y);
                reach = contact.Radius;
            }
            return Vector2.Distance(end, center) <= reach + tolerance
                ? EmperorDamage.PowerAt(Power, hit.beat) : 0;
        }
        bool paired = WeaponForm.For(from.Gear.weapon).Paired && Id != "CP15-2" &&
            Mode is "Cone" or "Counter" or "Projectile" or "FocusCone" or "Assassin" or "DebuffHit";
        int hits = Mode switch { "Combo" => 3, "Boomerang" => 2, "DamageZone" => (int)Duration + 2, _ => paired ? 2 : 1 };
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
        float power = Id == "CP28-2" ? 65 : Power;
        if (hit.bonus) power = Mode == "MarkBurst" ? power * 1.5f : Math.Max(power, BonusPower);
        return paired ? power * .5f : power;
    }
}
