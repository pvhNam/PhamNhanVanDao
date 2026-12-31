using System;
using System.Collections.Generic;
using UnityEngine;

namespace PhamNhanVanDao.SkillTrial
{
    // Choreography is authored in clip seconds. Keep game time (cooldowns,
    // immunity and walking) separate from frames, sound and contact events.
    internal static class SkillTempo
    {
        internal const float Rate = FlameGrade.Tempo;
        internal static float Clock => Time.time * Rate;
        internal static float FromSeconds(float seconds) => seconds * Rate;
        internal static float ToSeconds(float clipTime) => clipTime / Rate;
    }

    // Both scenes sample the same pair of 20 fps sheets. Frame 32 is first contact.
    internal static class MountainArt
    {
        public const string Id = "PT01-1", Body = "MountainAvatar", Palm = "MountainPalm";
        public const string Heaven = "MountainHeaven", Thunder = "SkillTrial/Resonance/PT01-Thunder";
        public const string ImpactSound = "SkillTrial/Resonance/PT01-Hit";
        public const int Grid = 7, CellSize = 256, Feet = 224, Seal = 196;
        public const float Duration = Grid * Grid / 20f, Impact = 32 / 20f;
        public static float PalmWidth(float radius) => radius * CellSize / 104f;
        public static bool InFront(float phase) => phase>=.59f && phase<.80f;
    }

    // The form runs on game time, independently of each palm and of the skill cooldown.
    // A palm already released can finish after expiry, but it cannot extend immunity.
    internal sealed class MountainForm
    {
        public TrialSkill Art { get; private set; }
        private float started, until;
        private bool struck;
        public float Age => SkillTempo.FromSeconds(Time.time-started);
        public bool Opening => Active && !struck;
        // The avatar rises out of the lotus as its portrait clears the play field.
        public float AvatarScale => .43f + .11f*Mathf.SmoothStep(0,1,Age/.55f)
            + .46f*Mathf.SmoothStep(0,1,(Age-.92f)/.55f);
        public float Remaining => Mathf.Max(0,until-Time.time);
        public bool Active => ProtectedAt(Time.time);
        public bool ProtectedAt(float time) => Art!=null && time>=started && time<until;
        public bool Used { get; private set; }
        public bool Ultimate { get; private set; }
        public int Serial { get; private set; }
        public float Lead => Ultimate ? MountainArt.Impact : .64f;
        public float Length => Ultimate ? MountainArt.Duration : .98f;
        public float Radius => Ultimate ? 4.5f : Art.radius;
        public float Power => Ultimate ? Art.bonusPower : Art.power;
        public string AttackName => Ultimate ? "Thiên Thủ Trấn Sơn" : "Trấn Sơn Chưởng";
        public string ImpactSound => Ultimate ? MountainArt.Thunder : MountainArt.ImpactSound;
        public float Presence => Mathf.SmoothStep(0,1,Mathf.Min((Time.time-started)/.46f,Remaining/.42f));

        public void Summon(TrialSkill art)
        {
            Art=art;
            started=Time.time;
            until=started+art.duration;
            Used=Ultimate=struck=false;
            Serial++;
        }

        internal void ShowRemote(TrialSkill art,float age,float remaining,bool ultimate)
        {
            if(Art==null || age+.5f<Age) Serial++;
            Art=art;
            started=Time.time-SkillTempo.ToSeconds(age);
            until=Time.time+remaining;
            Ultimate=ultimate;
        }

        public bool BeginPalm(bool ultimate)
        {
            if(!Active || (ultimate && Used)) return false;
            struck=true;
            Ultimate=ultimate;
            Used|=ultimate;
            return true;
        }

        public void Reset()
        {
            Art=null;
            until=0;
            Used=Ultimate=false;
        }

        public int AvatarCell(float attackPhase)
        {
            float age=Age;
            float idle=18+Mathf.PingPong(age*6,7);
            float frame=Mathf.Min(idle,age*32);
            if(attackPhase>0)
            {
                float progress=attackPhase*49;
                float down=Mathf.SmoothStep(0,1,(progress-21)/11);
                float up=Mathf.SmoothStep(0,1,(progress-33)/15);
                frame=Mathf.Lerp(frame,32,down*(1-up));
            }
            return Mathf.FloorToInt(frame);
        }
    }

    [Serializable]
    internal sealed class TrialCatalog
    {
        public TrialSkill[] skills = Array.Empty<TrialSkill>();
    }

    [Serializable]
    internal sealed class TrialSkill
    {
        public string id, name, school, group, realm, manual, target, description, mode, fx, kind;
        public int qi, cd, power, bonusPower, health, duration;
        public float range, radius;
        public float span;
        public float[] contacts;
        public int fire,gesture;
        public float scale;
        public bool IsLotus => id==NineLotus.Id;
        public int FireCode => IsLotus?NineLotus.Code:IsFlame?fire+1:0;
        public int Grade => FlameGrade.Tier(FireCode);
        // Tier sets the choreography. The index selects the matching heat ramp.
        public static string FlameSeal(int index)
        {
            if(index is <5 or >14)return null;
            int member=index%FlameGrade.PerTier;
            return (index<10?"DiHoaHeaven":"DiHoaSacred")+(member==0?"":member.ToString());
        }
        public FlameWave[] waves;
        public bool IsFlame => mode=="DiHoa";
        public Color FlameTint
        {
            get
            {
                if (flameTint.a==0 && !ColorUtility.TryParseHtmlString("#"+fx,out flameTint))
                    flameTint=Color.white;
                return flameTint;
            }
        }
        private Color flameTint;
        public bool Crimson => mode=="Crimson";
        public string ResonancePath => "SkillTrial/Resonance/"+(id==CrimsonArts.Prison ? "BloodEclipse" : id);

        public bool IsWeapon => mode is "Cone" or "Counter" or "Projectile" or "Combo" or "FocusCone" or "Assassin" or "Boomerang" or "DebuffHit";
    }

    internal sealed class TrialState
    {
        public const float MaxHealth = 100f;
        public const float MaxTargetHealth = 240f;
        public const float MaxQi = 100f;
        public const float Power = 32f;
        public float HealthLimit { get; private set; } = MaxHealth;
        public float QiLimit { get; private set; } = MaxQi;
        private float attack = Power;
        public const float PixelsPerMetre = 77f;

        private readonly Dictionary<string, float> readyAt = new();
        public readonly MountainForm Mountain = new();
        private float costFactor = 1f, damageTakenFactor = 1f;
        public float Qi { get; private set; }
        public float Health { get; private set; }
        public float TargetHealth { get; private set; }
        public float AllyHealth { get; set; }
        public float Shield { get; private set; }
        public float ShieldUntil { get; private set; }
        public float GuardUntil { get; set; }
        public float AllyShield { get; set; }
        public float AllyShieldUntil { get; set; }
        public float DodgeUntil { get; set; }
        public float CounterUntil { get; set; }
        public float StealthUntil { get; set; }
        public float PoisonUntil { get; set; }
        public float TargetSlowUntil { get; set; }
        public float TargetMarkUntil { get; set; }
        public float TargetDefenceUntil { get; set; }
        public float TargetWeakenUntil { get; set; }
        public float EmpowerUntil { get; set; }
        public float TargetPowerUntil { get; set; }
        public float LastDash { get; set; }
        public float Absorbed { get; private set; }

        // Read the saved equipment once per arena visit. Retrying a fight must
        // neither clear the bonuses nor apply them to the catalog a second time.
        public void SetBonuses(int focus, int guard)
        {
            costFactor = 1f - focus / 100f;
            damageTakenFactor = 1f - guard / 100f;
        }

        public float Cost(TrialSkill skill, bool free) => free ? 0f : skill.qi * costFactor;

        public void Reset()
        {
            Mountain.Reset();
            readyAt.Clear();
            Qi = QiLimit = MaxQi;
            HealthLimit = MaxHealth;
            attack = Power;
            Health = 78f;
            AllyHealth = 55f;
            TargetHealth = MaxTargetHealth;
            Shield = ShieldUntil = GuardUntil = DodgeUntil = CounterUntil = StealthUntil = 0f;
            PoisonUntil = TargetSlowUntil = TargetMarkUntil = TargetPowerUntil = TargetWeakenUntil = TargetDefenceUntil = 0f;
            AllyShield = AllyShieldUntil = EmpowerUntil = Absorbed = 0f;
            LastDash = -1000f;
        }

        public void SetOpponentHealth(float hp) => TargetHealth = Mathf.Clamp(hp,1,MaxTargetHealth);

        /// <summary>Trận nhiệm vụ mang theo thể chất đã tu luyện. Sân thử tự do vẫn dùng chỉ số mặc định.</summary>
        public void Carry(float health, float qi, float hpLimit = MaxHealth, float qiLimit = MaxQi, float powerFactor = 1f)
        {
            HealthLimit = hpLimit;
            QiLimit = qiLimit;
            attack = Power * powerFactor;
            Health = Mathf.Clamp(health, 1f, HealthLimit);
            Qi = Mathf.Clamp(qi, 0f, QiLimit);
        }

        public float Remaining(TrialSkill skill, float now) =>
            readyAt.TryGetValue(skill.id, out float ready) ? Mathf.Max(0f, ready - now) : 0f;

        public bool TrySpend(TrialSkill skill, float now, bool free, out string reason)
        {
            if (!free && Remaining(skill, now) > 0f)
            {
                reason = "Chiêu đang hồi.";
                return false;
            }
            float cost = Cost(skill, free);
            if (!free && Qi < cost)
            {
                reason = "Thiếu linh lực. Bấm R để làm mới sân thử.";
                return false;
            }
            if (!free)
            {
                Qi -= cost;
                readyAt[skill.id] = now + skill.cd;
            }
            reason = string.Empty;
            return true;
        }

        public void RecoverQi(float amount) => Qi = Mathf.Clamp(Qi + amount, 0f, QiLimit);

        /// <summary>Trừ linh lực cho việc không phải chiêu (né bằng Shift). Thiếu thì không trừ, trả về false.</summary>
        public bool TrySpendQi(float amount)
        {
            if (Qi < amount) return false;
            Qi -= amount;
            return true;
        }

        public float OutgoingDamage(float coefficient, float now) =>
            attack * coefficient / 100f * (EmpowerUntil > now ? 1.12f : 1f);

        public float HurtTarget(float coefficient, float now)
        {
            float hit = OutgoingDamage(coefficient, now);
            if (TargetPowerUntil > now)
                hit *= 0.78f;
            if (TargetMarkUntil > now && hit > 0f)
            {
                hit += attack * 0.45f;
                TargetMarkUntil = 0f;
            }
            if (now < TargetDefenceUntil) hit *= 1.10f;
            hit = Mathf.Min(TargetHealth, hit);
            TargetHealth -= hit;
            return hit;
        }

        public float Heal(float amount, bool ally)
        {
            float before = ally ? AllyHealth : Health;
            float done = Mathf.Min((ally ? MaxHealth : HealthLimit) - before, amount);
            if (ally)
                AllyHealth += done;
            else
                Health += done;
            return done;
        }

        public void AddShield(float amount, float until)
        {
            Shield = amount;
            ShieldUntil = until;
            Absorbed = 0f;
        }

        public float Incoming(float amount, float now, float? worldTime = null)
        {
            if (Mountain.ProtectedAt(worldTime ?? now)) return 0;
            if (now < DodgeUntil || now < StealthUntil)
            {
                CounterUntil = now + SkillTempo.FromSeconds(1.5f);
                return 0;
            }
            amount *= damageTakenFactor;
            if (now < GuardUntil)
                amount *= 0.70f;
            if (now < ShieldUntil)
            {
                float taken = Mathf.Min(amount, Shield);
                amount -= taken;
                Shield -= taken;
                Absorbed += taken;
            }
            float actual = Mathf.Min(amount, Health);
            Health -= actual;
            return actual;
        }
    }
}

