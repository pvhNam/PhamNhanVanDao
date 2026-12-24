using UnityEngine;

namespace PhamNhanVanDao.Core
{
    /// <summary>Mỗi cửa ải nắm cả giá tu vi, cảnh giới đích và số đạo lôi kiếp.</summary>
    internal readonly struct CultivationPath
    {
        public readonly Realm From, To;
        public readonly int Stage, NextStage, Cost, Bolts;
        public bool Complete => From == Realm.ChanTien;
        public bool Major => To != From;
        // Một đạo có thể tách thành nhiều nhánh sáng nhưng chỉ tính một lần kết ấn.
        public int Required => !Major ? 0 : To switch
        {
            Realm.ChanTien => 8,
            Realm.DaiThua => 7,
            Realm.HoaThan => 5,
            _ => Bolts - Bolts / 3
        };
        public int DamagePercent => Major ? 12 + 3 * ((int)To - 1) : 0;
        public float Intensity => Major ? ((int)To - 1) / 8f : 0f;
        public int HpGain => HpBonus(Level(To, NextStage), To) - HpBonus(Level(From, Stage), From);
        public int QiGain => QiBonus(Level(To, NextStage), To) - QiBonus(Level(From, Stage), From);
        public int AttackGain => AttackBonus(Level(To, NextStage), To) - AttackBonus(Level(From, Stage), From);

        public static int Stages(Realm realm) => realm switch
        {
            Realm.PhamNhan => 0, Realm.LuyenKhi => 9, Realm.ChanTien => 1, _ => 3
        };

        public static int Level(Realm realm, int stage) =>
            realm <= Realm.LuyenKhi ? stage : 9 + ((int)realm - (int)Realm.TrucCo) * 3 + stage;

        public static int HpBonus(int level, Realm realm) => 5 * level + 10 * (int)realm;
        public static int QiBonus(int level, Realm realm) => 3 * level + 5 * (int)realm;
        public static int AttackBonus(int level, Realm realm) => 2 * level + 3 * (int)realm;

        public CultivationPath(PlayerState player)
        {
            From = player.realm;
            Stage = player.stage;
            bool last = From == Realm.ChanTien;
            bool advance = !last && Stage == Stages(From);
            To = advance ? From + 1 : From;
            NextStage = last ? Stage : advance ? 1 : Stage + 1;
            Cost = last ? 0 : 30 + 8 * player.Level + 12 * (int)From;
            Bolts = advance ? Mathf.Clamp((int)To + 1, 3, 9) : 0;
        }

        public string Manifestation => To switch
        {
            Realm.LuyenKhi => "Linh khí khai mạch",
            Realm.TrucCo => "Ngọc trụ dựng đạo cơ",
            Realm.KetDan => "Tam hỏa kết Kim Đan",
            Realm.NguyenAnh => "Phá đan kết anh",
            Realm.HoaThan => "Nguyên Anh hóa pháp thân",
            Realm.LuyenHu => "Xé rách hư không",
            Realm.HopThe => "Âm dương hợp nhất",
            Realm.DaiThua => "Vạn kiếm triều tông",
            Realm.ChanTien => "Thiên môn khai mở",
            _ => ""
        };

        public string TrialName => To switch
        {
            Realm.LuyenKhi => "Khai mạch",
            Realm.TrucCo => "Tam nguyên",
            Realm.KetDan => "Tứ tượng",
            Realm.NguyenAnh => "Ngũ hành",
            Realm.HoaThan => "Lục hợp",
            Realm.LuyenHu => "Thất tinh",
            Realm.HopThe => "Bát hoang",
            Realm.DaiThua => "Cửu tiêu",
            Realm.ChanTien => "Cửu thiên phi thăng",
            _ => ""
        };
    }

    internal enum CultivationPhase { Gathering, Channel, Thunder, Success, Failure }

    // All tracks sample the same clock. No animation event can award progress or outlive the trial.
    internal readonly struct SpiritRite
    {
        public readonly float Time;
        public SpiritRite(float seconds) => Time = seconds;
        public float Ramp(float start, float end) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,Time));
        public float Window(float start,float up,float down,float end) => Ramp(start,up)*(1-Ramp(down,end));
        public float Mirror => Window(1.65f,3.1f,7.35f,8.2f);
        public float Panorama => Window(7.35f,8.2f,10.94f,11.82f);
        public float Array => Window(11.34f,12.82f,27.92f,28.57f);
        public float CloseUp => Window(18.92f,20.96f,24.38f,25.45f);
        public float Gather => Ramp(18.87f,21.15f);
        public float Giant => Window(22.18f,Cultivation.SpiritImpact,27.9f,28.65f);
        public float Rotation => -.54f*Ramp(12.25f,16.04f)-5.7431853f*Ramp(15.61f,19.47f);
        public float Radius(float aspect) => Mathf.Min(.608f,aspect*.365f)*(.66f+.34f*Ramp(11.34f,12.82f)
            +.92f*CloseUp-.32f*Ramp(24.38f,25.5f)-.36f*Ramp(27.92f,28.53f));
        public float Appear(int i) => Ramp(12.35f+i*.47f,12.94f+i*.47f);
        public float Return(int i) => Ramp(18.63f+i*.24f,19.43f+i*.24f);
        public float Strike(float at, float falloff) => Time<at ? 0 : Mathf.Exp(-(Time-at)*falloff);
    }

    /// <summary>Phiên tu luyện chỉ sống trong cảnh. Đóng giữa chừng không thể mua cảnh giới hay bỏ qua sét.</summary>
    internal sealed class Cultivation
    {
        public const float ChannelSeconds = 1.45f;
        public const float ImpactSeconds = .62f;
        public readonly PlayerState Player;
        public event System.Action<Realm, int> Advanced;
        public readonly int Rate;
        public readonly bool HasMaster, NearArray;
        public CultivationPath Path { get; private set; }
        public CultivationPhase Phase { get; private set; }
        public float TimeInPhase { get; private set; }
        public float Elapsed { get; private set; }
        public int Strikes { get; private set; }
        public int Blocked { get; private set; }
        private int protectedStrikes;
        public bool BlockedAt(int index) => (protectedStrikes & (1 << index)) != 0;
        public int LastDamage { get; private set; }
        public bool Pressed { get; private set; }
        public bool Guarded { get; private set; }
        public bool Dirty { get; private set; }
        public bool SaveNow { get; private set; }
        public bool Ready => !Path.Complete && Player.FreeXP >= Path.Cost;
        public bool Impact => impactLeft > 0;
        public int CurrentWave => Mathf.Min(Path.Bolts, Strikes + (Impact ? 0 : 1));
        public bool LastWave => Phase == CultivationPhase.Thunder && CurrentWave == Path.Bolts;
        // Keep the core intact throughout the trial. The inner spirit can only be born after a successful last strike.
        public const float CoreLiftStart = .56f, CoreAtApex = 2.08f, CoreBreak = 2.82f, SpiritFormed = 3.55f;
        public bool Birth => Phase == CultivationPhase.Success && Path.From == Realm.KetDan && Path.To == Realm.NguyenAnh;
        public const float SpiritRisen = 2.62f, BodyFormed = 5.08f;
        public const float SpiritImpact = 24.65f, SpiritDuration = 30.4f;
        public bool SpiritTrial => Path.Major && Path.To == Realm.HoaThan;
        public SpiritRite Rite => new(Manifesting ? TimeInPhase : -1);
        public bool Manifesting => Phase == CultivationPhase.Success && Path.From == Realm.NguyenAnh && Path.To == Realm.HoaThan;
        public float BodyGrowth => Manifesting ? Mathf.SmoothStep(0,1,Mathf.InverseLerp(SpiritRisen, BodyFormed, TimeInPhase)) : 0;
        public bool Revelation => Phase == CultivationPhase.Success && Path.Major;
        // The sound, camera, sky and sprites key off the same instant of contact, even in preview.
        public float CrestTime => Path.To switch
        {
            Realm.LuyenKhi => 1.32f, Realm.TrucCo => 1.86f, Realm.KetDan => 2.48f,
            Realm.NguyenAnh => CoreBreak, Realm.HoaThan => SpiritImpact, Realm.LuyenHu => 2.96f,
            Realm.HopThe => 3.36f, Realm.DaiThua => 3.62f, Realm.ChanTien => 3.95f,
            _ => 0
        };
        public float CrestAge => TimeInPhase - CrestTime;
        public float ResultSeconds => !Revelation ? 2.6f : Manifesting ? SpiritDuration :
            CrestTime + 3.98f + 1.34f*Path.Intensity;
        // Leave time for the motif to settle before the cultivation panel returns.
        public float Homecoming => HomecomingAt(TimeInPhase);
        public float HomecomingAt(float seconds) => Revelation && !Manifesting ?
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(ResultSeconds-3.34f,ResultSeconds-1.47f,seconds)) : 0;
        public float ImpactStrength => SpiritTrial ? 1 : .36f + .36f*Path.Intensity;
        public float BodyFocus => BodyGrowth * Mathf.SmoothStep(0,1,(ResultSeconds-TimeInPhase-1.02f)/1.22f);
        public float Finale => Revelation ? Mathf.SmoothStep(0,1,(ResultSeconds-TimeInPhase-1.06f)/.66f) :
            LastWave && Impact && Blocked >= Path.Required ? Mathf.SmoothStep(0,1,(1-Flash)*2.3f) : 0;
        public float Recoil => Manifesting ? Rite.Strike(1.42f,6)*.57f + Rite.Strike(11.38f,6)*.49f +
            Rite.Strike(SpiritImpact,4)*1.46f + Rite.Strike(28.14f,7)*.53f :
            Revelation && CrestAge>=0 ? Mathf.Exp(-CrestAge*6f)*(.065f+.225f*Path.Intensity) : 0;
        public float Opening => Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.055f,.43f,CrestAge));
        public float AscensionLift => !Revelation ? 0 : Manifesting ?
            .22f * Mathf.SmoothStep(0,1,TimeInPhase/1.2f) * Mathf.SmoothStep(0,1,(ResultSeconds-TimeInPhase)/.92f) :
            (Path.To switch
            {
                Realm.TrucCo => .06f, Realm.LuyenHu => .36f, Realm.ChanTien => .78f,
                _ => .09f + .14f * Path.Intensity
            }) * Mathf.SmoothStep(0,1,TimeInPhase/CrestTime) * (1-Homecoming);
        public float Flash => Mathf.Clamp01(impactLeft / ImpactSeconds);
        public float GuardFrom => .55f + .016f * ((int)Path.To - 1);
        public float BoltProgress => Impact ? 1 : Mathf.Clamp01(boltTime / BoltSeconds);
        public bool CanGuard => Phase == CultivationPhase.Thunder && !Impact && !Pressed && BoltProgress >= GuardFrom;
        public float Fill => Path.Complete ? 1f : Mathf.Clamp01((float)Player.FreeXP / Path.Cost);
        public bool Finished => Phase is CultivationPhase.Success or CultivationPhase.Failure;
        // Đạo đầu luôn có thời gian đọc hướng dẫn. Các đạo sau dồn dần và thay đổi tiết tấu.
        private float BoltSeconds => Strikes == 0 ? 2.65f :
            2.05f - .045f * (int)Path.To - .034f * Strikes + (Strikes % 2 == 0 ? .23f : 0f);
        private float remainder, boltTime, impactLeft, checkpoint;
        public bool IsPreview { get; private set; }
        public bool WatchingStorm { get; private set; }

        // Both the in-game realm picker and the Editor menu run the same trial on an isolated character.
        public static Cultivation Preview(Realm target, int robe, bool automatic)
        {
            if (target <= Realm.PhamNhan || target > Realm.ChanTien)
                throw new System.ArgumentOutOfRangeException(nameof(target));
            Realm origin = target - 1;
            var state = new PlayerState { realm = origin, stage = CultivationPath.Stages(origin) };
            state.bag.robe = robe;
            state.hp = state.HpLimit;
            state.qi = state.QiLimit;
            var trial = new Cultivation(state, false, false) { IsPreview = true };
            state.GainCultivation(trial.Path.Cost);
            trial.Press();
            if (!automatic) return trial;
            if (trial.SpiritTrial)
            {
                trial.WatchingStorm = true;
                return trial;
            }
            trial.SeekLastBolt();
            return trial;
        }

        private void SeekLastBolt()
        {
            // Skip to the shield just before the final hit, with the actual animation clock intact.
            for (int frame = 0; frame < 1000; frame++)
            {
                if (CanGuard) Press();
                if (LastWave && Guarded) return;
                Tick(.04f);
            }
            throw new System.InvalidOperationException("Chưa đến đạo lôi kiếp cuối của " + Path.To);
        }

        public Cultivation(PlayerState player, bool nearArray, bool hasMaster)
        {
            Player = player;
            HasMaster = hasMaster;
            NearArray = nearArray;
            Rate = 6 + (nearArray ? 3 : 0) + (hasMaster ? 2 : 0);
            Path = new CultivationPath(player);
        }

        private void Enter(CultivationPhase phase)
        {
            Phase = phase;
            TimeInPhase = 0;
        }

        public void Saved()
        {
            SaveNow = Dirty = false;
            checkpoint = Elapsed;
        }

        public void Press()
        {
            if (WatchingStorm)
            {
                WatchingStorm = false;
                SeekLastBolt();
                return;
            }
            if (Phase == CultivationPhase.Thunder)
            {
                if (Impact || Pressed) return;
                Guarded = CanGuard;
                Pressed = true;
            }
            else if (Phase == CultivationPhase.Gathering && Ready)
            {
                Strikes = Blocked = LastDamage = protectedStrikes = 0;
                Pressed = Guarded = false;
                boltTime = impactLeft = 0;
                Enter(CultivationPhase.Channel);
            }
        }

        public void Tick(float dt)
        {
            Elapsed += dt;
            TimeInPhase += dt;
            switch (Phase)
            {
                case CultivationPhase.Gathering:
                    Recover(dt);
                    if (Dirty && Elapsed - checkpoint >= 10f) SaveNow = true;
                    break;
                case CultivationPhase.Channel:
                    if (TimeInPhase < ChannelSeconds) break;
                    if (Path.Major) Enter(CultivationPhase.Thunder);
                    else Resolve(true);
                    break;
                case CultivationPhase.Thunder:
                    TickThunder(dt);
                    break;
                default:
                    if (TimeInPhase < ResultSeconds) break;
                    Path = new CultivationPath(Player);
                    Enter(CultivationPhase.Gathering);
                    break;
            }
        }

        private void Recover(float dt)
        {
            if (Player.hp < Player.HpLimit || Player.qi < Player.QiLimit)
            {
                Player.hp = Mathf.Min(Player.HpLimit, Player.hp + Player.HpLimit * .08f * dt);
                Player.qi = Mathf.Min(Player.QiLimit, Player.qi + Player.QiLimit * .12f * dt);
                Dirty = true;
            }
            if (Ready || Path.Complete) return;
            remainder += Rate * dt;
            int earned = Mathf.FloorToInt(remainder);
            if (earned < 1) return;
            remainder -= earned;
            Player.GainCultivation(Mathf.Min(earned, Path.Cost - Player.FreeXP));
            Dirty = true;
            if (Ready) SaveNow = true;
        }

        private void TickThunder(float dt)
        {
            if (Impact)
            {
                impactLeft = Mathf.Max(0, impactLeft - dt);
                if (Impact) return;
                if (Strikes == Path.Bolts) Resolve(Blocked >= Path.Required);
                else
                {
                    Pressed = Guarded = false;
                    boltTime = 0;
                }
                return;
            }
            boltTime += dt;
            if (WatchingStorm && CanGuard && BoltProgress >= .76f) Guarded = Pressed = true;
            if (boltTime < BoltSeconds) return;
            impactLeft = ImpactSeconds;
            Strikes++;
            LastDamage = 0;
            if (Guarded)
            {
                protectedStrikes |= 1 << (Strikes - 1);
                Blocked++;
            }
            else
            {
                float old = Player.hp;
                Player.hp = Mathf.Max(1, old - Mathf.Ceil(Player.HpLimit * Path.DamagePercent / 100f));
                LastDamage = Mathf.RoundToInt(old - Player.hp);
                Dirty = true;
            }
        }

        private void Resolve(bool passed)
        {
            WatchingStorm = false;
            // Capture the cost once. Quest listeners can award more XP during RealmChanged.
            if (passed && Ready && Player.realm == Path.From && Player.stage == Path.Stage)
            {
                Player.cultivationSpent += Path.Cost;
                Player.realm = Path.To;
                Player.stage = Path.NextStage;
                Player.hp = Player.HpLimit;
                Player.qi = Player.QiLimit;
                Enter(CultivationPhase.Success);
                Advanced?.Invoke(Player.realm, Player.stage);
            }
            else Enter(CultivationPhase.Failure);
            remainder = 0;
            Dirty = SaveNow = true;
        }
    }
}
