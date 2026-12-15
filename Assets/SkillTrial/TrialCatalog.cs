using System;
using System.Collections.Generic;
using UnityEngine;

namespace PhamNhanVanDao.SkillTrial
{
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

        public bool IsWeapon => mode is "Cone" or "Counter" or "Projectile" or "Combo" or "FocusCone" or "Assassin" or "Boomerang" or "DebuffHit";
    }

    internal sealed class TrialState
    {
        public const float MaxHealth = 100f;
        public const float MaxTargetHealth = 240f;
        public const float MaxQi = 100f;
        public const float Power = 32f;
        public const float PixelsPerMetre = 77f;

        private readonly Dictionary<string, float> readyAt = new();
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
            readyAt.Clear();
            Qi = MaxQi;
            Health = 78f;
            AllyHealth = 55f;
            TargetHealth = MaxTargetHealth;
            Shield = ShieldUntil = GuardUntil = DodgeUntil = CounterUntil = StealthUntil = 0f;
            PoisonUntil = TargetSlowUntil = TargetMarkUntil = TargetPowerUntil = TargetWeakenUntil = TargetDefenceUntil = 0f;
            AllyShield = AllyShieldUntil = EmpowerUntil = Absorbed = 0f;
            LastDash = -1000f;
        }

        public void SetOpponentHealth(float hp) => TargetHealth = Mathf.Clamp(hp,1,MaxTargetHealth);

        /// <summary>Trận nhiệm vụ: vào trận với khí huyết, linh lực thật của nhân vật (cùng thang 100) thay vì số của sân tập.</summary>
        public void Carry(float health, float qi)
        {
            Health = Mathf.Clamp(health, 1f, MaxHealth);
            Qi = Mathf.Clamp(qi, 0f, MaxQi);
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

        public void RecoverQi(float amount) => Qi = Mathf.Clamp(Qi + amount, 0f, MaxQi);

        /// <summary>Trừ linh lực cho việc không phải chiêu (né bằng Shift). Thiếu thì không trừ, trả về false.</summary>
        public bool TrySpendQi(float amount)
        {
            if (Qi < amount) return false;
            Qi -= amount;
            return true;
        }

        public float OutgoingDamage(float coefficient, float now) =>
            Power * coefficient / 100f * (EmpowerUntil > now ? 1.12f : 1f);

        public float HurtTarget(float coefficient, float now)
        {
            float hit = OutgoingDamage(coefficient, now);
            if (TargetPowerUntil > now)
                hit *= 0.78f;
            if (TargetMarkUntil > now && hit > 0f)
            {
                hit += Power * 0.45f;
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
            float done = Mathf.Min(MaxHealth - before, amount);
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

        public float Incoming(float amount, float now)
        {
            if (now < DodgeUntil || now < StealthUntil)
            {
                CounterUntil = now + 1.5f;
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

