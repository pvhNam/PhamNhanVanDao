using PhamNhanVanDao.Core;
using PhamNhanVanDao.Interaction;
using PhamNhanVanDao.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PhamNhanVanDao.Player
{
    // Movement stays on the collision plane. Only TongMonView projects the elevation.
    internal sealed class HeroActions
    {
        private const float JumpDuration = .74f, FlightHeight = 2.35f;
        // ngự kiếm: cất cánh tốn 1 linh lực, rồi cứ FlightQiSeconds giây trên không lại tốn 1; hạ xuống thì không tốn
        private const float FlightQiCost = 1f, FlightQiSeconds = 2f;
        private readonly PlayerSpriteAnimation look;
        private float jump, flightTime, landTime, flightBill;
        private bool riding;
        private int resumed;
        public readonly HeroBag Bag = SaveGame.Player.bag;
        public readonly SectCombat Combat;

        public float Altitude { get; private set; }
        public bool Flying { get; private set; }
        public bool Riding => riding;
        public bool Jumping => jump > 0;
        public bool Attacking => Combat.Active;
        public Vector2 Facing => Attacking ? Combat.Aim : look.Heading;
        public Vector3 Grip => look.Grip;
        public Vector3 OtherGrip => look.OtherGrip;
        public float JumpPhase => Jumping ? 1 - jump / JumpDuration : 0;
        public float StrikePhase => Combat.Phase;
        public float Landing => Mathf.Clamp01(landTime / .27f);
        public float Extension => Combat.Extension;

        public HeroActions(TongMonView camera, PlayerSpriteAnimation sprite)
        {
            look = sprite;
            Combat = new SectCombat(camera, sprite, Bag);
            Bag.EndBoost(); // túi đồ dùng chung qua các scene, còn hiệu lực đan dược hết khi rời cảnh
        }

        public void Resume() => resumed = Time.frameCount;
        public void Reset()
        {
            Combat.ResetPractice();
            Altitude = jump = flightTime = landTime = 0;
            Flying = riding = false;
        }

        public void Tick(Vector2 input)
        {
            if (Time.frameCount == resumed || DialogueBox.IsOpen || DialogueBox.ClosedFrame == Time.frameCount) return;
            var keys = Keyboard.current;
            if (keys != null && (keys.tabKey.wasPressedThisFrame || keys.jKey.wasPressedThisFrame ||
                keys.pKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame || keys.mKey.wasPressedThisFrame ||
                keys.bKey.wasPressedThisFrame)) return;

            float dt = Time.deltaTime;
            landTime = Mathf.Max(0, landTime - dt);
            Bag.Tick(dt);
            if (keys?.fKey.wasPressedThisFrame == true && (Flying || SaveGame.Player.TrySpendQi(FlightQiCost)))
            {
                Flying = !Flying;
                riding = true;
                jump = flightTime = 0;
                flightBill = FlightQiSeconds;
            }
            else if (keys?.spaceKey.wasPressedThisFrame == true && !riding && !Jumping)
                jump = JumpDuration;

            if (riding)
            {
                flightTime += dt;
                if (Flying && (flightBill -= dt) <= 0)
                {
                    flightBill += FlightQiSeconds;
                    if (!SaveGame.Player.TrySpendQi(FlightQiCost)) Flying = false;     // hết linh lực: kiếm tự hạ xuống
                }
                float target = Flying ? FlightHeight + .08f * Mathf.Sin(3.6f * flightTime) : 0;
                Altitude = Mathf.MoveTowards(Altitude, target, dt * (Flying ? 5.5f : 6.5f));
                if (!Flying && Altitude == 0) Land();
            }
            else if (Jumping)
            {
                jump = Mathf.Max(0, jump - dt);
                float t = JumpPhase;
                Altitude = 4 * (Bag.charm == 1 ? 2.05f : 1.5f) * t * (1 - t);
                if (!Jumping) Land();
            }

            Combat.Tick(input, Altitude, dt);
        }

        private void Land()
        {
            riding = false;
            landTime = .27f;
        }

        public Vector2 Velocity(Vector2 movement, float speed, float sprint)
        {
            if (Combat.Casting) return Vector2.zero;
            if (Attacking)
            {
                float t = StrikePhase;
                if (t < .18f) return Vector2.zero;
                if (t < .59f) return Combat.StepVelocity;
                movement *= Mathf.InverseLerp(.59f, 1, t);
            }
            float factor = Flying ? 2.25f + .65f * (sprint - 1) : sprint;
            if (Time.time < Combat.HasteTime) factor *= 1.18f;
            if (Flying) factor *= 1 + Bag.Stats.Flight * .01f;
            if (!riding && !Jumping) factor *= 1 + Bag.Stats.Run * .01f;
            if (Flying && Bag.charm == 2) factor *= 1.2f;
            if (!riding && !Jumping && Bag.charm == 3) factor *= 1.15f;
            return movement * (speed * factor * (Bag.Boost > 0 ? 1.25f : 1));
        }
    }

    // Lưu trong PlayerState (SaveGame.Player.bag), không tự đọc hay ghi tệp.
    [System.Serializable]
    internal sealed class HeroBag
    {
        public int pills = 3;
        public int sword, robe, charm;
        public int weapon, relic;
        public TreasureStats Stats => TreasureStats.Sum(weapon,relic);
        public int PowerBonus => Stats.Power;
        public int GuardBonus => Stats.Guard;
        public int FocusBonus => Stats.Focus;
        public int ReachBonus => Stats.Reach;
        public static readonly string[] Models = { "KimVan", "BangTam", "TuTinh", "HacLong" };
        public float Boost { get; private set; }

        public static HeroBag Load() => SaveGame.Player.bag;

        internal void Validate()
        {
            pills = Mathf.Max(0, pills);
            sword = Mathf.Clamp(sword, 0, Models.Length - 1);
            robe = Mathf.Clamp(robe, 0, 4);
            charm = Mathf.Clamp(charm, 0, 3);
            if (weapon < 0 || weapon > TreasureCatalog.Weapons.Length) weapon = 0;
            if (relic < 0 || relic > TreasureCatalog.Relics.Length) relic = 0;
        }

        internal void EndBoost() => Boost = 0;

        public void EquipSword(int index) { sword = index; weapon = 0; Save(); }
        public void EquipWeapon(int id) { weapon = id; Save(); }
        public void ToggleRelic(int id) { relic = id == relic ? 0 : id; Save(); }
        public void Wear(int index) { robe = index; Save(); }
        public void ChangeCharm(int index) { charm = charm == index ? 0 : index; Save(); }

        public void Tick(float dt) => Boost = Mathf.Max(0, Boost - dt);
        public void Drink()
        {
            if (pills <= 0 || Boost > 0) return;
            --pills;
            Boost = 60;
            Save();
        }

        private static void Save() => SaveGame.Save();
    }
}
