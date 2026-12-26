using PhamNhanVanDao.Core;
using PhamNhanVanDao.Interaction;
using PhamNhanVanDao.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PhamNhanVanDao.Player
{
    // Tính độ cao và nhịp nhảy ở đây. WallCrossing (tường tông môn), StepJump (bờ bậc thế giới mở) xử lý bước vật lý trên mặt bằng.
    internal sealed class HeroActions
    {
        private const float JumpDuration = .74f, FlightHeight = 4.8f;
        // ngự kiếm: cất cánh tốn 1 linh lực, rồi cứ FlightQiSeconds giây trên không lại tốn 1; hạ xuống thì không tốn
        private const float FlightQiCost = 1f, FlightQiSeconds = 2f;
        private readonly PlayerSpriteAnimation look;
        private readonly WallCrossing crossing;
        private readonly StepJump step;
        private readonly Transform hero;
        private float jumpDuration, jumpPeak, peakTime, gravity;
        private int jumpCount;
        private float jump, flightTime, landTime, flightBill;
        private bool riding;
        private int resumed;
        public readonly HeroBag Bag = SaveGame.Player.bag;
        public readonly SectCombat Combat;

        public float Altitude { get; private set; }
        public bool Flying { get; private set; }
        public Cultivation Meditation { get; internal set; }
        public bool Riding => riding;
        public bool Jumping => jumpCount != 0;
        public bool DoubleJumping => jumpCount == 2;
        public Vector3 AirStepOrigin { get; private set; }
        public bool OverWall => crossing.Active;
        public float WallBase => crossing.BaseHeight;
        /// <summary>Đang nhảy qua bờ bậc: độ cao tính theo mặt đất thật dưới chân từng khung, không trượt dần.</summary>
        public bool OverStep => step.Active;
        public bool Attacking => Combat.Active;
        public Vector2 Facing => Attacking ? Combat.Aim : look.Heading;
        public Vector3 Grip => look.Grip;
        public Vector3 OtherGrip => look.OtherGrip;
        public float GuardSide => look.GuardSide;
        public int OtherHandOrder => look.OtherHandOrder;
        public float JumpPhase => Jumping ? jump / jumpDuration : 0;
        public float StrikePhase => Combat.Phase;
        public float Landing => Mathf.Clamp01(landTime / .27f);

        public HeroActions(TongMonView camera, PlayerSpriteAnimation sprite)
        {
            look = sprite;
            crossing = new WallCrossing(camera);
            step = new StepJump(camera);
            hero = camera.transform;
            Combat = new SectCombat(camera, sprite, Bag);
            Bag.EndBoost(); // túi đồ dùng chung qua các scene, còn hiệu lực đan dược hết khi rời cảnh
        }

        public void Resume() => resumed = Time.frameCount;
        public void Reset()
        {
            Combat.ResetPractice();
            crossing.Reset();
            step.Cancel();
            jumpCount = 0;
            Altitude = jump = flightTime = landTime = 0;
            Flying = riding = false;
        }

        public void Tick(Vector2 input)
        {
            if (Combat.Down) { Reset(); return; }
            if (Time.frameCount == resumed || DialogueBox.IsOpen || DialogueBox.ClosedFrame == Time.frameCount) return;
            var keys = Keyboard.current;
            if (keys != null && (keys.tabKey.wasPressedThisFrame || keys.jKey.wasPressedThisFrame ||
                keys.pKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame || keys.mKey.wasPressedThisFrame ||
                keys.bKey.wasPressedThisFrame || keys.cKey.wasPressedThisFrame)) return;

            float dt = Time.deltaTime;
            landTime = Mathf.Max(0, landTime - dt);
            Bag.Tick(dt);
            if (!OverStep && keys?.fKey.wasPressedThisFrame == true && (Flying || SaveGame.Player.TrySpendQi(FlightQiCost)))
            {
                Flying = !Flying;
                riding = true;
                jumpCount = 0;
                jump = flightTime = landTime = 0;
                flightBill = FlightQiSeconds;
            }
            else if (keys?.spaceKey.wasPressedThisFrame == true && !riding && jumpCount < 2)
                BeginJump();

            if (riding)
            {
                flightTime += dt;
                if (Flying && (flightBill -= dt) <= 0)
                {
                    flightBill += FlightQiSeconds;
                    if (!SaveGame.Player.TrySpendQi(FlightQiCost)) Flying = false;     // hết linh lực: kiếm tự hạ xuống
                }
                float target = Flying ? FlightHeight + .08f * Mathf.Sin(3.6f * flightTime) :
                    OverWall ? WallCrossing.Clearance : 0;
                Altitude = Mathf.MoveTowards(Altitude, target, dt * (Flying ? 8.5f : 7.5f));
                if (!Flying && Altitude == 0) Land();
            }
            else if (Jumping)
            {
                jump += dt;
                if (OverWall)
                    jump = Mathf.Min(jump, peakTime + Mathf.Sqrt(2 * (jumpPeak - WallCrossing.Clearance) / gravity));
                float t = jump - peakTime;
                float rise = jumpPeak - .5f * gravity * t * t;
                if (OverStep)
                {
                    // rơi tiếp quá mặt bậc cũ cho tới khi chạm đất bậc bên kia
                    float above = step.Base + rise - WorldGround.HeightAt(hero.position);
                    Altitude = Mathf.Max(0, above);
                    if (t > 0 && above <= 0 && step.Grounded) Land();
                }
                else
                {
                    Altitude = Mathf.Max(0, rise);
                    if (jump >= jumpDuration) Land();
                }
            }

            Combat.Tick(input, Altitude, dt);
        }

        private void BeginJump()
        {
            // Cú thứ hai lấy đà từ độ cao hiện tại, kể cả khi bấm sớm hoặc đang rơi.
            jumpCount++;
            if (OverStep) step.Rebase(hero.position);
            if (DoubleJumping) AirStepOrigin = look.transform.position;
            jump = landTime = 0;
            float bonus = Bag.charm == 1 ? .55f : 0;
            jumpPeak = (DoubleJumping ? 4.15f : 1.5f) + bonus;
            // đang rơi xuống bậc dưới thì có thể cao hơn cả đỉnh cú nhảy: vẫn phải nhích lên một chút, không thì căn số âm
            jumpPeak = Mathf.Max(jumpPeak, Altitude + .6f);
            gravity = DoubleJumping ? 25f : 8 * jumpPeak / (JumpDuration * JumpDuration);
            peakTime = Mathf.Sqrt(2 * (jumpPeak - Altitude) / gravity);
            jumpDuration = peakTime + Mathf.Sqrt(2 * jumpPeak / gravity);
        }

        private void Land()
        {
            Altitude = jump = 0;
            jumpCount = 0;
            riding = false;
            landTime = .27f;
            step.Finish();
        }

        /// <summary>Còn bao nhiêu giây nữa thì chân rơi xuống tới độ cao này (tính từ chỗ lấy đà).</summary>
        private float FallTime(float level) =>
            Mathf.Max(0f, peakTime + Mathf.Sqrt(2f * Mathf.Max(0f, jumpPeak - level) / gravity) - jump);

        public Vector2 Velocity(Vector2 movement, float speed, float sprint)
        {
            Vector2 velocity = DesiredVelocity(movement, speed, sprint);
            velocity = step.Move(velocity, Jumping, Altitude, FallTime);
            return crossing.Move(velocity, DoubleJumping, Flying, Altitude);
        }

        private Vector2 DesiredVelocity(Vector2 movement, float speed, float sprint)
        {
            if (Combat.Casting && !Combat.PalmStrike) return Vector2.zero;
            if (Attacking && !Combat.PalmStrike)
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
        // Khinh Thân Đan từng là con số "pills" ở đây; từ tệp lưu phiên bản 2 nó nằm trong PlayerState.inventory.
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
        /// <summary>Bắt đầu tăng tốc (Khinh Thân Đan và các vật phẩm có công dụng Swift).</summary>
        internal void StartBoost(float seconds) => Boost = Mathf.Max(Boost, seconds);

        private static void Save() => SaveGame.Save();
    }
}
