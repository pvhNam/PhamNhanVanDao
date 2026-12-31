using System;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.World;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PhamNhanVanDao.SkillTrial
{
    [DisallowMultipleComponent]
    public sealed partial class SkillTrialArena : MonoBehaviour
    {
        private static readonly Vector2 StartPlayer = new(-150, -56);
        private Vector2 Dummy => formation[0];
        private static readonly Vector2 Ally = new(-294, -43);
        private static readonly Vector2 Min = new(-423, -190);
        private static readonly Vector2 Max = new(423, 99);
        private static readonly Vector2 ActorHeight = new(0, 58);
        private const float Windup = 0.18f;
        private const float HitRadius = 30f;

        private sealed class Zone
        {
            public string Mode;
            public TrialSkill Skill;
            public Vector2 Point;
            public float Radius, Until, TickAt, Value, Placed;
            public int WetTicks;
            public int EmperorCursor, FireHits, SwordHits;
            public float EmperorLoss;
        }

        private SectStory mission;
        // trận nhiệm vụ: khí huyết, linh lực của nhân vật lúc vào sân; R đánh lại từ số này, rời sân thì ghi kết quả về nhân vật
        private bool carried;
        private float carriedHealth, carriedQi;
        private float nextAttack,opponentMax=TrialState.MaxTargetHealth;
        private bool victory;
        private int practiceSchool = -1;
        private PeakProgress practice;
        private readonly TrialState state = new();
        private bool queuedHeaven;
        private Player.HeroBag equipment;
        private Treasure equippedWeapon;
        private readonly List<(float At, Action Run)> tasks = new();
        private TrialCatalog catalog;
        private Vector2 player, pointer, pet;
        private Vector2? mark;
        private TrialSkill markedBy;
        private Vector2 petStart, petFacing, markSource, runeSource;
        private float petCalled;
        private int petOrder;
        private float runeUntil;
        private TrialSkill rune;
        private float markUntil, petUntil, attackAt, swingAt, castUntil, hurtAt;
        private string petKind, pose = "Idle";
        private int facing = -1;
        private bool moving, aimManual;
        private Zone zone;

        private float Now => SkillTempo.Clock;
        private static Vector2 Clamp(Vector2 p) => Vector2.Max(Min, Vector2.Min(Max, p));
        private static float Metres(float m) => TrialState.PixelsPerMetre * m;

        private void Awake()
        {
            var source = Resources.Load<TextAsset>("SkillTrial/catalog");
            catalog = source == null ? null : JsonUtility.FromJson<TrialCatalog>(source.text);
            if (catalog == null || catalog.skills.Length == 0)
            {
                Debug.LogError("Thiếu danh mục chiêu thức của sân thử.", this);
                enabled = false;
                return;
            }
            if (PeakTraining.School != null)
            {
                practiceSchool = Array.IndexOf(SchoolKeys,PeakTraining.School);
                practice = SaveGame.Current.peaks;
                if(PeakTraining.Battle || PeakTraining.Mission==ChapterStep.Lesson)
                    mission=SaveGame.Current.story;
                if(PeakTraining.Battle)
                {
                    carried=true;
                    carriedHealth=SaveGame.Player.hp;
                    carriedQi=SaveGame.Player.qi;
                }
            }
            equipment = Player.HeroBag.Load();
            if (equipment.weapon > 0 && equipment.weapon <= TreasureCatalog.Weapons.Length)
                equippedWeapon = TreasureCatalog.Weapons[equipment.weapon - 1];
            state.SetBonuses(equipment.FocusBonus, equipment.GuardBonus);
            BuildLayout();
            ink=new ThanhQuang(arena,stage.FirstActor,dummyLabel.transform);
            ResetTrial();
            ToggleFree();
            if (practiceSchool>=0)
                SelectSchool(practiceSchool,practiceSchool==1 ? TrialRelics.Myriad : practiceSchool==0 ? "CP03-1" : null);
            else SelectSchool(1, TrialRelics.Myriad);
        }

        private void ResetTrial()
        {
            state.Reset();
            ResetImpacts();
            inkSkill=null;
            inkWard=null;
            Array.Clear(inkHits,0,inkHits.Length);
            if(PeakTraining.Battle)
            {
                if(carried) state.Carry(carriedHealth,carriedQi,SaveGame.Player.HpLimit,SaveGame.Player.QiLimit,SaveGame.Player.PowerFactor);
                opponentMax=PeakTraining.Mission switch
                {
                    ChapterStep.Outer=>80, ChapterStep.Duel=>105, ChapterStep.Inner=>140, _=>185
                };
                state.SetOpponentHealth(opponentMax);
                if(mission.friendship>0 && PeakTraining.Mission is ChapterStep.Duel or ChapterStep.Tiger)
                    state.Heal(22,false);
                nextAttack=Time.time+(PeakTraining.Mission==ChapterStep.Inner && mission.rivalry<=0 ? 5.8f : 3.8f);
                victory=false;
            }
            EndArt();
            queuedHeaven=false;
            resonance.Stop();
            artCaption.text = artName.text = "";
            ClearSword();
            ClearCrimson();
            scrollSkill=null;
            ClearSeals();
            scrollAttack=false;
            scrollComboUntil=0;
            stage.Relics.Reset();
            discActive = false;
            look = Vector2.right;
            player = StartPlayer;
            pointer = Dummy;
            aimManual = false;
            attackAt = swingAt = hurtAt = castUntil = markUntil = petUntil = 0;
            facing = -1;
            mark = null;
            zone = null;
            petKind = null;
            markedBy = rune = null;
            runeUntil = 0;
            petOrder++;
            tasks.Clear();
            Array.Fill(flankHealth,TrialState.MaxTargetHealth);
            Array.Clear(flankFlash,0,flankFlash.Length);
            activeMyriad=null;
            nextLaunch=nextContact=landed=0;
            totalDamage=0;
            chainText.text="";
            visuals.Clear();
            statusText.text = HasScroll ? "Space thi triển chiêu đã chọn. Bấm K liên tiếp để phóng bút và kết ấn." :
                "Space thi triển chiêu đã chọn. K đâm kiếm ở cự ly gần.";
        }

        private void Update()
        {
            if (visibleSkills == null || visibleSkills.Length == 0)
                return;

            if (practiceSchool>=0 && Keyboard.current?.escapeKey.wasPressedThisFrame==true)
            {
                PeakTraining.Return();
                return;
            }
            if(PeakTraining.Battle && !victory && state.Health>0 && state.TargetHealth>0 && Time.time>=nextAttack)
            {
                EnemyAttack();
                nextAttack=Time.time+(PeakTraining.Mission==ChapterStep.Tiger ? 3.4f : 4.6f);
            }
            MoveImpacts();
            UpdateSwordMotion();
            if(Now>=castUntil) scrollAttack=false;
            Controls();
            for (int i = tasks.Count - 1; i >= 0; i--)
            {
                if (tasks[i].At > Now)
                    continue;
                Action action = tasks[i].Run;
                tasks.RemoveAt(i);
                action();
            }
            if (attackAt > 0 && Now >= attackAt)
            {
                attackAt = 0;
                StrikePlayer();
            }
            TickMyriad();
            if(scrollSkill!=null) TickScroll();
            else TickCrimson();
            MoveDisc();
            UpdateZone();
            UpdateActors();
            DrawInk();
            UpdateLens();
            visuals.Update(Now);
            Value(healthBar, healthText, state.Health, state.HealthLimit);
            Value(qiBar, qiText, state.Qi, state.QiLimit);
            Value(targetBar, targetText, state.TargetHealth, opponentMax);
            if(PeakTraining.Battle)
            {
                if (state.TargetHealth<=0 && state.Health>0 && !victory)
                {
                    victory=true;
                    attackAt=0;
                    if(mission.step==PeakTraining.Mission) mission.Next();
                    GameEvents.RaiseEnemyDefeated(SectStory.OpponentId(PeakTraining.Mission));
                }
                if(victory) statusText.text="Đã thắng · Nhấn Esc về tông môn và J để xem nhiệm vụ tiếp theo.";
                else if(state.Health<=0) statusText.text="Thất bại · Nhấn R để thử lại hoặc Esc để về tông môn.";
            }
            float left = state.Remaining(Current, Time.time);
            float cost = state.Cost(Current, freeCast);
            castText.text = !freeCast && left > 0 ? $"HỒI CHIÊU · {left:0.0} s" : $"SPACE · Thi triển  |  {cost:0.##} LL";
            string active = state.ShieldUntil > Now && state.Shield > 0 ? $"Giáp {state.Shield:0}    " : "";
            if (state.CounterUntil > Now) active += "Có thể phản kích    ";
            if (state.StealthUntil > Now) active += "Ẩn thân    ";
            if (state.PoisonUntil > Now) active += "Nhiễm độc    ";
            if (state.TargetSlowUntil > Now) active += "Mục tiêu bị làm chậm    ";
            if (state.TargetMarkUntil > Now) active += "Mục tiêu có dấu ấn    ";
            if (focusUntil > Now && swordFocus > 0) active += $"Kiếm ý {swordFocus}/2    ";
            if (swordEchoUntil > Now) active += "Kiếm ảnh đang tồn tại    ";
            if (petUntil > Now) active += "Linh thú đang hoạt động    ";
            stateText.text = active.Length > 0 ? active : $"Tốn {cost:0.##} linh lực   ·   Hồi {(freeCast ? 0 : Current.cd)} giây";
            if(state.Mountain.Active)
            {
                stateText.text=$"Pháp Tướng  {Mathf.CeilToInt(state.Mountain.Remaining)} s   ·   Miễn nhiễm   ·   K đánh chưởng";
                if(Current.id==MountainArt.Id)
                    castText.text=state.Mountain.Used ? "Đã dùng Thiên Thủ" : "SPACE · Thiên Thủ";
            }
        }

        private void Controls()
        {
            var keyboard = Keyboard.current;
            moving = false;
            if (keyboard != null)
            {
                Vector2 direction = new(
                    (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0) -
                    (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0),
                    (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0) -
                    (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0));
                moving = direction.sqrMagnitude > 0;
                bool swordLocked = activeMyriad!=null || scrollSkill!=null || Now < recovery || IsBladeActive(swordMove, Now - swingAt);
                if (moving && state.Health > 0 && (!swordLocked || form==ArtForm.Mountain))
                {
                    look = direction.normalized;
                    player = Clamp(player + direction.normalized * MoveRate * 233f * Time.deltaTime);
                    if (direction.x != 0)
                        facing = direction.x < 0 ? 1 : -1;
                }
                if (keyboard.qKey.wasPressedThisFrame) Pick(skillIndex - 1);
                if (keyboard.eKey.wasPressedThisFrame) Pick(skillIndex + 1);
                if (keyboard.rKey.wasPressedThisFrame) ResetTrial();
                if (keyboard.fKey.wasPressedThisFrame) EnemyAttack();
                if (keyboard.gKey.wasPressedThisFrame) ToggleTargetGuard();
                if (keyboard.spaceKey.wasPressedThisFrame) TryCast();
                if (queuedHeaven && Now>=recovery)
                {
                    queuedHeaven=false;
                    if(state.Mountain.Active && state.Health>0) CastPalm(true);
                }
                if ((keyboard.kKey.wasPressedThisFrame || (state.Mountain.Active && keyboard.kKey.isPressed)) &&
                    !swordLocked && Now >= castUntil &&
                    state.Health > 0 && state.TargetHealth > 0 && Now >= state.DodgeUntil)
                {
                    if(state.Mountain.Active) CastPalm(false);
                    else if(HasScroll) StartScrollAttack();
                    else BasicThrust();
                }
                else if (keyboard.leftShiftKey.wasPressedThisFrame && state.Health > 0 && Now >= state.DodgeUntil && !swordLocked &&
                         !freeCast && !state.TrySpendQi(1f))
                    statusText.text = carried ? "Thiếu linh lực để né (mỗi lần né tốn 1)."
                        : "Thiếu linh lực để né (mỗi lần né tốn 1). Bấm R để làm mới sân thử.";
                else if (keyboard.leftShiftKey.wasPressedThisFrame && state.Health > 0 && Now >= state.DodgeUntil && !swordLocked)
                {
                    // A short practice dodge gives every school a way to test a timed counter.
                    stage.StopCast();
                    player = Clamp(player + (moving ? direction.normalized : new Vector2(-facing, 0)) * 82);
                    state.DodgeUntil = Now + SkillTempo.FromSeconds(.43f);
                    state.LastDash = Now;
                    visuals.Spawn("PixelFX/HaloDisc", player, player, 113, 47, Blue, Now, .42f, sheetGrid:1);
                }
            }
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(arena, mouse.position.ReadValue(), null, out Vector2 local) &&
                arena.rect.Contains(local) && RectTransformUtility.RectangleContainsScreenPoint(stageFrame, mouse.position.ReadValue()))
            {
                pointer = Clamp(local - arena.rect.center);
                aimManual = Current.Crimson || Current.id==TrialRelics.Myriad || Vector2.Distance(pointer, Dummy) > 31f;
                if(state.Mountain.Active && Now>=castUntil && Now>=recovery && state.Health>0 &&
                   activeMyriad==null && !IsBladeActive(swordMove,Now-swingAt)) CastPalm(false);
            }
        }

        private void UpdateActors()
        {
            aimView.rectTransform.anchoredPosition = aimManual ? pointer : Dummy;
            bool casting = Now < castUntil;
            bool blade = casting && swordMove != null;
            string clip = blade ? swordMove.Motion : casting ? pose : moving ? "Run" : "Idle";
            if(moving && form==ArtForm.Mountain) clip="Run";
            float phase = casting ? (Now - swingAt) / (castUntil - swingAt) : Mathf.Repeat(Time.time * (moving ? 1.65f : .43f), 1);
            int scrollRow=scrollAttack ? scrollMove+1 : HasScroll && !casting && !state.Mountain.Active ? 0 : -1;
            stage.EmperorPressure=inkSkill?.id==ThanhQuang.EmperorId &&
                (Dummy-inkTo).sqrMagnitude<=Metres(1.03f)*Metres(1.03f)
                ? ThanhQuang.EmperorPressure(Now-inkStarted) : 0;
            stage.Animate(player, look, clip, phase, Dummy, hurtAt - Now, attackAt - Now, state.TargetHealth <= 0,
                Ally, Now < state.StealthUntil, state.Health<=0,scrollRow);
            DrawRushEchoes();
            bool showActors = true;
            // Avoid covering the upper rim while the seal is active.
            float breach=scrollSkill==null ? 0 : HeavenScroll.Breach(Now-swingAt-scrollSkill.contacts[2]);
            statOverlay.alpha = (1-stage.Relics.Seal.w)*(1-breach);
            artCaption.enabled=artName.enabled=breach<.5f;
            allyLabel.enabled = dummyLabel.enabled = aimView.enabled = showActors;
            dummyLabel.rectTransform.anchoredPosition = ScrollFoot(0) + Vector2.up * (stage.Relics.SideCast ? 171 : 145);
            dummyLabel.text = stage.Relics.SideCast && state.TargetHealth>0 ?
                (targetGuard>0 ? $"Hộ thể · {targetGuard:0.##}" : $"Mục tiêu · {state.TargetHealth:0.##}") :
                targetGuard > 0 ? $"Hộ thể · {targetGuard:0}" :
                state.TargetHealth > 0 ? $"Mục tiêu · {state.TargetHealth:0}" : "Đã hạ mục tiêu";
            if(PeakTraining.Battle && state.TargetHealth>0 && targetGuard<=0)
                dummyLabel.text=$"{mission.Opponent} · {state.TargetHealth:0}";
            dummyLabel.color = targetGuard > 0 ? Gold : TextMain;
            allyLabel.rectTransform.anchoredPosition = Ally + Vector2.up * (stage.Relics.SideCast ? -32 : 146);
            allyLabel.text = $"Đồng môn · {state.AllyHealth:0}";
            UpdateFormation(showActors);
            float progress = Mathf.Clamp01((Now - petCalled) / .4f);
            Vector2 foot = Vector2.Lerp(petStart, pet, progress);
            float lift = petKind == "Crane" ? 2.37f + .19f * Mathf.Sin(Now * 7) :
                (petKind == "Tiger" ? 1.42f : .3f) * Mathf.Sin(progress * Mathf.PI);
            bool shadow = markUntil > Now && markedBy?.id is "CP37-1" or "CP40-2";
            stage.Spirits(showActors && petUntil > Now ? petKind : null, foot, petFacing, lift,
                showActors && shadow ? mark : null, look);
            UpdatePixelCues();
        }

        private bool TryCast()
        {
            if (state.Health <= 0)
            {
                statusText.text = "Đã hết máu. Bấm R để bắt đầu lại.";
                return false;
            }
            if (Current.id==MountainArt.Id && state.Mountain.Active && form==ArtForm.Mountain &&
                Now<recovery && !state.Mountain.Used)
            {
                queuedHeaven=true;
                return true;
            }
            if (activeMyriad!=null || scrollSkill!=null || Now < recovery || IsBladeActive(swordMove, Now - swingAt) || Now < swingAt + .28f && castUntil > 0)
                return false;

            TrialSkill skill = Current;
            string required = skill.id switch
            {
                "CP21-2" => "CP21-1", "CP23-2" => "CP23-1", HeavenScroll.Id => HeavenScroll.Opener, "CP29-2" => "CP29-1",
                "CP22-2" => "CP22-1", "CP37-2" => "CP37-1", "CP40-2" => "CP40-1", _ => null
            };
            bool opened=skill.id==HeavenScroll.Id && zone?.Skill.id==HeavenScroll.Opener && zone.Until>Now;
            bool preview=skill.id==HeavenScroll.Id && freeCast && !PeakTraining.Battle && !opened;
            if (required != null && !preview)
            {
                bool ready = skill.mode == "Recall"
                    ? mark.HasValue && markUntil > Now && markedBy?.id == required && Vector2.Distance(player, mark.Value) <= Metres(skill.range)
                    : zone?.Skill.id == required && zone.Until > Now && Vector2.Distance(player, zone.Point) <= Metres(skill.range);
                if (!ready)
                {
                    statusText.text = skill.id==HeavenScroll.Id
                        ? $"Dùng Khai Môn Hộ Trận trước và đứng cách tâm trận tối đa {skill.range} m."
                        : $"Cần dùng {required} trước và đứng trong phạm vi.";
                    return false;
                }
            }
            if (skill.kind == "ignite" && (runeUntil <= Now || Vector2.Distance(player, Dummy) > Metres(skill.range)))
            {
                statusText.text = "Cần khắc dấu trong tầm trước. Thử Tam Triện Khắc Dấu.";
                return false;
            }
            if (skill.kind == "redirect" && (!discActive || redirected))
            {
                statusText.text = "Dùng khi Phi Hoàn đang bay, mỗi lượt ném chỉ đổi hướng một lần.";
                return false;
            }
            int priority=skill.Crimson ? CrimsonTarget(skill) : skill.id==TrialRelics.Myriad ? PriorityEnemy(skill) : -1;
            if(skill.Crimson && priority<0 && skill.id!=CrimsonArts.Ward)
            {
                statusText.text=$"Không có địch trong {skill.range} m. Đến gần hoặc bấm R.";
                return false;
            }
            if(skill.id==TrialRelics.Myriad && priority<0)
            {
                statusText.text=$"Không có địch phía trước trong {skill.range} m. Di chuyển sang trái hoặc bấm R.";
                return false;
            }
            if(skill.id==MountainArt.Id && state.Mountain.Active) return CastPalm(true);
            if (!state.TrySpend(skill, Time.time, freeCast, out string reason))
            {
                // trận thật: R chỉ đánh lại từ lúc vào sân, không nạp đầy linh lực
                statusText.text = carried && state.Qi < skill.qi ? "Thiếu linh lực. Dùng K đánh thường, không tốn linh lực." : reason;
                return false;
            }
            inkSkill=null;
            if(skill.id==MountainArt.Id)
            {
                state.Mountain.Summon(skill);
                state.PoisonUntil=0;
                heroImpulse=Vector2.zero;
                swordMove=null;
                stage.EndGesture();
                stage.StopCast();
                artCaption.text=skill.school;
                artName.text=skill.name;
                chainText.text="";
                statusText.text="Miễn nhiễm 15 giây. K đánh chưởng, Space giáng Thiên Thủ.";
                Accent(skill,player,player);
                RecordPractice(skill);
                return true;
            }
            Vector2 start = player;
            Vector2 aim = opened ? zone.Point : priority>=0 ? formation[priority] :
                skill.id is HeavenScroll.Id or HeavenScroll.Opener ? SealAim(skill) : aimManual ? pointer : Dummy;
            Vector2 direction = (aim - start).sqrMagnitude > 1 ? (aim - start).normalized : Vector2.right;
            Vector2 point = start + Vector2.ClampMagnitude(aim - start, Metres(skill.range));
            if (skill.id == TrialRelics.Myriad) direction = Vector2.right;
            facing = direction.x >= 0 ? -1 : 1;
            look = direction;
            pose = skill.IsWeapon ? "Sword" : "Cast";
            swingAt = Now;
            castUntil = Now + .58f;
            artCaption.text = skill.school + "   ·   " + skill.id;
            artCaption.color = Tint;
            artName.text = skill.name;
            statusText.text = "Thi triển " + skill.name;
            swordMove = null;
            chainText.text="";
            stage.EndGesture();
            if(skill.id==HeavenScroll.Id)
            {
                if(opened) zone=null;
                StartScroll(skill,Clamp(point),direction);
                RecordPractice(skill);
                return true;
            }
            if(skill.Crimson)
            {
                StartCrimson(skill,priority,direction);
                RecordPractice(skill);
                return true;
            }
            BeginArt(skill, Clamp(point), direction);
            Vector2 visualPoint = skill.mode == "Recall" ? mark.GetValueOrDefault(start) :
                skill.mode == "Projectile" ? Clamp(start+direction*Metres(skill.range)) : Clamp(point);
            stage.Relics.Cast(skill.id,start,Now<recovery ? focus : visualPoint,Now,Now<recovery ? peakAt : Now);
            if (skill.id == TrialRelics.Myriad)
            {
                pose = "SwordCall";
                castUntil = recovery;
                swordDirection = direction;
                StartMyriad(skill);
            }
            else if (SwordMoves.TryGetValue(skill.id, out SwordMove move))
            {
                if (Now >= recovery)
                {
                    Vector2 anchor=move.Form==BladeForm.Dash ? Clamp(start+direction*Metres(skill.range)) : Clamp(point);
                    Accent(skill,start,anchor);
                }
                StartSword(skill, move, direction, Tint);
            }
            else
            {
                if (schoolIndex >= 2)
                {
                    pose = skill.kind switch
                    {
                        "inferno" or "beam" or "boomerang" or "mark" or "marks" or "anchor" => "SwordThrow",
                        "stomp" or "shock" or "cauldron" or "flag" or "stance" => "SwordPlant",
                        "stealth_dash" or "retreat" or "swap" or "intercept" or "teleport" => "SwordSlide",
                        "shield" or "delay" or "turtle" or "shell" or "fortress" => "SwordWard",
                        "deflect" or "link" or "wall" => "SwordBrace",
                        "tiger" or "crane" or "menagerie" or "domain" or "beast_burst" => "SwordCall",
                        "detonate" or "chain" or "burst" or "seal" or "pincer" or "ignite" => "SwordPalm",
                        _ => "SwordScatter"
                    };
                    castUntil = Now + (pose == "SwordCall" ? .89f : .63f);
                }
                if (Now < recovery) castUntil = skill.id==ThanhQuang.EmperorId ? recovery : peakAt + .36f;
                RunCast(skill, start, direction, Clamp(point), Tint);
            }
            float lead=swordMove!=null?swordMove.Contacts[0]:Now<recovery?peakAt-Now:
                skill.mode=="SummonAttack"?.4f:skill.mode is "Area" or "Detonate" or "MarkBurst" or "Projectile" ? Windup+.12f:Windup;
            stage.Cast(skill.id,direction.x<0,lead,skill.id==TrialRelics.Myriad?TrialRelics.LandedAt:castUntil-Now,swordMove?.Contacts);
            RecordPractice(skill);
            return true;
        }

        private void RecordPractice(TrialSkill skill)
        {
            if(practiceSchool>0)
            {
                practice.Practise(skill.group,skill.id);
                if(mission!=null && PeakTraining.Mission==ChapterStep.Lesson && mission.step==ChapterStep.Lesson && skill.group==practice.school)
                    mission.Next();
                UpdatePracticeCount();
            }
        }

        private bool CastPalm(bool ultimate)
        {
            var mountain=state.Mountain;
            if(!mountain.BeginPalm(ultimate))
            {
                statusText.text="Đã dùng Thiên Thủ trong lần triệu hồi này. K để đánh chưởng.";
                return false;
            }
            var skill=mountain.Art;
            var delta=Vector2.ClampMagnitude((aimManual ? pointer : Dummy)-player,Metres(skill.range));
            if(delta.sqrMagnitude>1) look=delta.normalized;
            swingAt=Now;
            swordMove=null;
            stage.EndGesture();
            pose="Cast";
            BeginArt(skill,Clamp(player+delta),look);
            castUntil=recovery;
            stage.Cast(skill.id,look.x<0,mountain.Lead,mountain.Length,null);
            artCaption.text=skill.name;
            artName.text=mountain.AttackName;
            statusText.text=mountain.AttackName;
            float radius=Metres(mountain.Radius);
            float width=MountainArt.PalmWidth(radius);
            float headroom=arena.rect.height*.5f-focus.y;
            palmCue.texture=visuals.Texture("PixelFX/"+(ultimate ? MountainArt.Heaven : MountainArt.Palm));
            palmCue.rectTransform.sizeDelta=new Vector2(width,Mathf.Min(width,headroom*1.32f));
            var sound=Resources.Load<AudioClip>(mountain.ImpactSound);
            Later(peakAt,()=>{if(sound) resonance.PlayOneShot(sound);});
            Blast(skill,focus,radius,mountain.Power,Gold,peakAt-.12f,false);
            return true;
        }

        private void RunCast(TrialSkill skill, Vector2 start, Vector2 dir, Vector2 point, Color tint)
        {
            bool ultimate = Now < recovery;
            float when = ultimate ? peakAt - (skill.mode is "Area" or "Detonate" or "MarkBurst" ? .12f : 0) : Now + Windup;
            float duration = SkillTempo.FromSeconds(skill.duration);
            float power = skill.power;
            float radius = Metres(skill.radius);
            float range = Metres(skill.range);
            bool ally = aimManual && Vector2.Distance(pointer, Ally) <= 87;
            Vector2 receive = ally ? Ally : start;
            bool classic = schoolIndex < 2;
            if (skill.target == "Tự thân") { ally = false; receive = start; }
            Vector2 effectAt = skill.mode switch
            {
                "Cleanse" or "Shield" or "Guard" or "Heal" => receive,
                "Enhance" or "Restore" or "Stealth" => start,
                "Enlarge" or "Detonate" => zone?.Point ?? point,
                "Intercept" => Ally,
                _ => point
            };
            if (skill.target.StartsWith("Vòng", StringComparison.Ordinal) || skill.kind == "stomp") effectAt = start;
            if (skill.kind == "link") effectAt = Ally;
            if (skill.kind == "ignite") effectAt = Dummy;
            if (skill.id is "CP47-2" or "CP49-2" or "CP42-2" or "CP10-2") radius = range;
            switch(skill.id)
            {
                case "CP47-1": anchored=when+duration; break;
                case "CP08-2": resist=when+duration; break;
                case "CP02-2": case "CP32-2":
                    haste=when+duration; hasteFactor=skill.id=="CP02-2"?1.15f:1.2f; break;
            }
            switch (skill.mode)
            {
                case "Cone":
                case "Counter":
                case "Assassin":
                case "Combo":
                case "FocusCone":
                case "DebuffHit":
                    bool counter = skill.mode == "Counter" && (state.CounterUntil > Now ||
                                   skill.id == "CP06-2" && Now - state.LastDash <= SkillTempo.FromSeconds(2));
                    bool stealth = skill.mode == "Assassin" && state.StealthUntil > Now;
                    if ((counter || stealth) && skill.bonusPower > 0) power = skill.bonusPower;
                    if (skill.id == "CP06-2" && Now - state.LastDash <= SkillTempo.FromSeconds(2)) power = skill.bonusPower;
                    state.StealthUntil = 0;
                    if (counter) state.CounterUntil = 0;
                    int hits = skill.mode == "Combo" ? 3 : 1;
                    for (int i = 0; i < hits; ++i)
                    {
                        float impact = when + .09f + i * .12f;
                        Later(impact, () => Contact(skill, start, dir, range, power, tint));
                    }
                    break;
                case "Projectile":
                case "Boomerang":
                    if (!classic)
                    {
                        if (!ultimate) Accent(skill,skill.kind=="redirect"?discPoint:start,point);
                        if (skill.mode == "Boomerang") ThrowDisc(skill, start, dir, point, tint, when);
                        else
                        {
                            effectAt = Clamp(start + dir * range);
                            Later(when + .12f, () => { if(SegmentHit(start,effectAt,Dummy)) Hit(power,tint,true,incoming:dir,source:skill.id); });
                        }
                        break;
                    }
                    Launch(skill, start, dir, range, power, tint, when);
                    break;
                case "Dash":
                case "Retreat":
                case "DashMark":
                    Vector2 to = Clamp(start + (skill.mode == "Retreat" ? -dir : dir) *
                        Mathf.Min(range, Metres(skill.mode == "Retreat" ? 3 : 4)));

                    if (skill.mode == "DashMark") PlaceMark(start, SkillTempo.FromSeconds(4), tint);
                    effectAt = player = to;
                    state.DodgeUntil = Now + SkillTempo.FromSeconds(.47f);
                    state.LastDash = Now;

                    if (power > 0)
                        Later(when, () => { if(SegmentHit(start,to,Dummy)) Hit(power,tint,incoming:dir,source:skill.id); });
                    break;
                case "Mark":
                case "Shadow":
                    effectAt = skill.id is "CP40-1" or "CP07-1" ? start : point;
                    PlaceMark(effectAt, duration, tint);
                    break;
                case "Recall":
                    if (mark.HasValue && Now < markUntil && Vector2.Distance(start, mark.Value) <= range)
                    {
                        effectAt = player = mark.Value;
                        mark = null;
                        if (skill.kind == "teleport") PlaceMark(start, SkillTempo.FromSeconds(3), tint);
                        state.DodgeUntil = Now + SkillTempo.FromSeconds(.31f);
                    }
                    else statusText.text = "Cần đặt mốc bằng chiêu cùng bộ trong phạm vi.";
                    break;
                case "Heal":
                    HealPulse(skill, receive, ally, tint, when);
                    break;
                case "HealZone":
                case "DamageZone":
                case "SlowZone":
                case "GuardZone":
                case "RestoreZone":
                case "ShieldZone":
                case "Field":
                    Vector2 centre = skill.mode == "HealZone" && skill.id != "CP20-1" || skill.mode == "ShieldZone" ||
                        skill.mode == "RestoreZone" ? start : point;
                    if (!ultimate) Accent(skill,start,centre);
                    CreateZone(skill, centre, tint, when);
                    return;
                case "Enlarge":
                    if (zone != null)
                    {
                        radius = zone.Radius += Metres(.75f);
                        if(Vector2.Distance(zone.Point,Dummy)<=radius)
                        {
                            state.TargetSlowUntil=when+SkillTempo.FromSeconds(1.25f);
                            Gesture(skill,1,when);
                        }
                    }
                    else statusText.text = "Cần đặt trận kỳ trước khi mở rộng.";
                    break;
                case "Detonate":
                    if (zone != null)
                    {
                        Vector2 center = zone.Point;
                        float size = radius = skill.kind == "chain" ? radius : zone.Radius;
                        float damage = power;
                        if (skill.id == "CP29-2")
                            damage *= Mathf.Clamp(Mathf.Floor((Now - zone.Placed) / SkillTempo.FromSeconds(2)), 1, 3);
                        zone = null;
                        Blast(skill, center, size, damage, tint, when, classic);
                    }
                    else statusText.text = "Cần đặt trận hoặc pháp khí trước khi kích nổ.";
                    break;
                case "Shield":
                case "Guard":
                case "Enhance":
                case "Empower":
                case "Tame":
                    if (skill.mode == "Shield")
                    {
                        if (ally)
                        {
                            state.AllyShield = Mathf.Max(7, skill.health);
                            state.AllyShieldUntil = when + duration;
                        }
                        else state.AddShield(Mathf.Max(7, skill.health), when + duration);
                    }
                    else if (skill.mode == "Guard") state.GuardUntil = when + duration;
                    else if (skill.mode == "Tame") state.TargetWeakenUntil = when + duration;
                    else state.EmpowerUntil = when + duration;

                    break;
                case "Restore":

                    Later(when + .13f, () =>
                    {
                        float before = state.Qi;
                        state.RecoverQi(power > 0 ? power : skill.id == "CP09-1" ? 14 : 10);
                        visuals.Number("+" + (state.Qi - before).ToString("0") + " LL", receive + ActorHeight, Blue, Now);
                        statusText.text = "Đã hồi linh lực.";
                    });
                    break;
                case "Cleanse":
                    state.PoisonUntil = 0;

                    statusText.text = "Đã giải hiệu ứng bất lợi.";
                    break;
                case "Debuff":
                case "Purge":
                    if (Vector2.Distance(point, Dummy) <= HitRadius)
                    {
                        Gesture(skill,1,when);
                        if (skill.mode == "Purge") state.TargetPowerUntil = 0;
                        else
                        {
                            state.TargetMarkUntil = when + duration;
                            if (skill.group == "rune") { rune = skill; runeSource = start; runeUntil = state.TargetMarkUntil; }
                        }
                        visuals.Number(skill.mode == "Purge" ? "Giải cường hóa" : "Dấu ấn", Dummy + ActorHeight, tint, when);
                    }
                    break;
                case "Scout":
                case "SummonAttack":
                case "SummonShield":
                case "SummonSwap":
                case "SummonBurst":
                case "RecallPet":
                    Summon(skill, point, receive, tint, when);
                    return;
                case "Stealth":
                    state.StealthUntil = when + duration;
                    break;
                case "Intercept":
                    state.GuardUntil = when + duration;
                    player = Clamp(Ally + new Vector2(-48, -11));
                    state.AllyShield = 10;
                    state.AllyShieldUntil = when + duration;
                    break;
                case "Taunt":
                    state.TargetWeakenUntil = when + duration;
                    EnemyAttack();
                    break;
                case "MarkBurst":
                    Blast(skill, effectAt, radius, power, tint, when, classic);
                    runeUntil = 0;
                    state.TargetMarkUntil = 0;
                    break;
                default:
                    if (skill.id == "CP49-2") power += Mathf.Min(100f, state.Absorbed * 60f / TrialState.Power);
                    Blast(skill, effectAt, radius, power, tint, when, classic);
                    break;
            }
            switch(skill.mode)
            {
                case "Mark": case "Shadow": case "Stealth": case "Enhance": case "Empower":
                case "Recall": case "Dash": case "DashMark": case "Retreat": case "Enlarge":
                    Gesture(skill,0,when); break;
                case "Shield": case "Heal": case "Cleanse":
                    Gesture(skill,ally?2:0,when); break;
                case "Guard": case "Intercept":
                    Gesture(skill,0,when);
                    if(skill.kind=="link" || skill.mode=="Intercept") Gesture(skill,2,when+.09f);
                    break;
                case "Restore": Gesture(skill,0,when+.13f); break;
                case "Tame": case "Taunt": Gesture(skill,1,when); break;
                case "Boomerang": if(skill.kind=="redirect") Gesture(skill,0,Now); break;
            }
            float inkAt=when+(skill.mode switch
            {
                "Area" or "Detonate" or "MarkBurst" or "Projectile" => .12f,
                "Restore" => .13f,
                "DebuffHit" => .09f,
                "Boomerang" => Vector2.Distance(start,effectAt)/760f,
                _ => 0
            });
            BeginInk(skill,start,effectAt,dir,when,inkAt);
            if (!ultimate) Accent(skill,start,effectAt);
        }

        // One travelling disc. The same hit budget follows it through redirection.
        private bool discActive, redirected, returning, legHit;
        private Vector2 discPoint, discGoal;
        private float discAt, discPower;
        private Color discColor;

        private void ThrowDisc(TrialSkill skill, Vector2 start, Vector2 dir, Vector2 aim, Color tint, float at)
        {
            if (skill.kind == "redirect")
            {
                redirected = true;
                discGoal = aim;
                return;
            }
            discAt = at;
            discPoint = start;
            discGoal = Clamp(start + dir * Metres(skill.range));
            discActive = true;
            redirected = returning = legHit = false;
            discPower = skill.power;
            discColor = tint;
        }

        private void MoveDisc()
        {
            if (!discActive || Now < discAt) return;
            Vector2 old = discPoint;
            discPoint = Vector2.MoveTowards(old, discGoal, SkillTempo.FromSeconds(Time.deltaTime) * 760);
            if (!legHit && SegmentHit(old, discPoint, Dummy))
            {
                legHit = true;
                Hit(discPower, discColor, true,incoming:discPoint-old,source:redirected?"CP28-2":"CP28-1");
            }
            if (discPoint != discGoal) return;
            if (returning && discGoal == player) discActive = false;
            else
            {
                if (!returning) legHit = false;
                returning = true;
                discGoal = player;
            }
        }

        private void Later(float at, Action run) => tasks.Add((at, run));

        private void Contact(TrialSkill skill, Vector2 from, Vector2 dir, float range, float power, Color tint)
        {
            Vector2 offset = Dummy - from;
            if (offset.magnitude > range + HitRadius || Vector2.Dot(dir, offset.normalized) < .40f)
            {
                statusText.text = "Không trúng mục tiêu. Tiến gần hoặc đổi hướng ngắm.";
                return;
            }
            if (skill.mode == "DebuffHit") state.TargetWeakenUntil = Now + SkillTempo.FromSeconds(skill.duration);
            Hit(power, tint,source:skill.id);
        }

        private void Launch(TrialSkill skill, Vector2 from, Vector2 dir, float range, float power, Color tint, float at)
        {
            Vector2 to = Clamp(from + dir * range);
            float t = Mathf.Clamp(Vector2.Distance(from, to) / 520f, .22f, .65f);
            if (SegmentHit(from, to, Dummy))
            {
                float hitAt = at + t * Mathf.Clamp01(Vector2.Distance(from, Dummy) / Mathf.Max(1f, Vector2.Distance(from, to)));
                Later(hitAt, () =>
                {
                    if (skill.fx == "ice") state.TargetSlowUntil = Now + SkillTempo.FromSeconds(skill.duration);
                    Hit(power, tint,source:skill.id);
                });
                if (skill.mode == "Boomerang")
                    Later(at + t * 1.60f, () => Hit(power, tint,source:skill.id));
            }
        }

        private void PlaceMark(Vector2 at, float duration, Color tint)
        {
            markedBy = Current;
            markSource = player;
            mark = at;
            markUntil = Now + duration;

            statusText.text = "Đã đặt mốc.";
        }

        private void Blast(TrialSkill skill, Vector2 at, float radius, float power, Color tint, float when, bool classic)
        {

            if (power > 0 || skill.id=="CP42-2")
                Later(when + .12f, () =>
                {
                    if(state.TargetHealth<=0 || Vector2.Distance(at,Dummy)>radius+HitRadius) return;
                    Vector2 direction=(Dummy-at).sqrMagnitude<100?Dummy-player:Dummy-at;
                    if(skill.id=="CP42-2")
                    {
                        Impact(0,direction,0,source:skill.id);
                        statusText.text="Đẩy lùi mục tiêu · không gây sát thương.";
                    }
                    else Hit(power,tint,incoming:direction,heavy:!classic,source:skill.id);
                });
        }

        private void HealPulse(TrialSkill skill, Vector2 at, bool ally, Color tint, float when)
        {

            int ticks = skill.id == "CP19-1" ? 1 : Mathf.Clamp(skill.duration, 1, 5);
            float value = Mathf.Max(1, skill.health) / ticks;
            for (int i = 0; i < ticks; ++i)
                Later(when + i * .53f, () => Heal(ally, value, at));
        }

        private void Heal(bool ally, float amount, Vector2 at)
        {
            float added = state.Heal(amount, ally);
            visuals.Number($"+{added:0.#} HP", at + ActorHeight, Green, Now);
            statusText.text = $"Hồi {added:0.#} máu " + (ally ? "cho đồng môn." : "cho bản thân.");
        }

        private void CreateZone(TrialSkill skill, Vector2 at, Color tint, float begin)
        {
            BeginInk(skill,player,at,look,begin,begin);
            zone = new Zone
            {
                Skill = skill, Mode = skill.mode, Point = at, Radius = Metres(skill.radius),
                Until = begin + SkillTempo.FromSeconds(skill.kind == "cauldron" ? 8 : skill.duration),
                Placed = begin, TickAt = begin, Value = skill.mode == "HealZone"
                    ? (skill.id == "CP20-1" ? 3f : Mathf.Max(1, skill.health) / Mathf.Max(1, skill.duration))
                    : skill.mode == "ShieldZone" ? Mathf.Max(7, skill.health) : Mathf.Max(10, skill.power),
            };
            if(skill.mode is "Field" or "GuardZone" or "HealZone" or "ShieldZone" or "RestoreZone")
                Gesture(skill,0,begin);
            if (skill.id == "CP24-2")
            {
                float size=zone.Radius;
                Later(begin,()=>{ if(Vector2.Distance(at,Dummy)<=size) Hit(skill.power,tint,true,rising:true,source:skill.id); });
            }
        }

        private void EmperorContacts()
        {
            float elapsed=Now-zone.Placed+EmperorDamage.Fall;
            Vector2 offset=(Dummy-zone.Point)/TrialState.PixelsPerMetre;
            float before=state.TargetHealth;
            while(state.TargetHealth>0 && EmperorDamage.TryNext(elapsed,ref zone.EmperorCursor,out var contact))
            {
                var delta=offset-new Vector2(contact.X,contact.Y);
                if(delta.sqrMagnitude>contact.Radius*contact.Radius) continue;
                bool blade=contact.Blade>=0;
                float hp=state.TargetHealth;
                Hit(EmperorDamage.PowerAt(zone.Skill.power,zone.EmperorCursor-1),blade?Gold:Red,
                    rapid:blade,incoming:Vector2.down,source:zone.Skill.id,beat:2);
                if(state.TargetHealth<hp)
                {
                    if(blade) zone.SwordHits++;
                    else zone.FireHits++;
                }
            }
            if(before>state.TargetHealth) ReportEmperor(before);
        }

        private void ReportEmperor(float before)
        {
            zone.EmperorLoss+=before-state.TargetHealth;
            chainText.color=Gold;
            chainText.text=$"Long tức {zone.FireHits}/{EmperorDamage.Breaths}  ·  Kiếm {zone.SwordHits}/{EmperorDamage.Blades}\nTổng sát thương {zone.EmperorLoss:0.##}";
            if(state.TargetHealth<=0) statusText.text="Đã hạ mục tiêu. Bấm R để làm mới sân thử.";
        }

        private void UpdateZone()
        {
            if (zone == null)
                return;
            if(zone.Skill.id==EmperorDamage.Id && zone.EmperorCursor<EmperorDamage.Slam)
                EmperorContacts();
            if (Now >= zone.Until)
            {
                zone = null;
                return;
            }
            if (Now < zone.TickAt)
                return;
            zone.TickAt += SkillTempo.FromSeconds(1f);
            bool targetIn = Vector2.Distance(zone.Point, Dummy) <= zone.Radius;
            bool heroIn = Vector2.Distance(zone.Point, player) <= zone.Radius;
            bool allyIn = Vector2.Distance(zone.Point, Ally) <= zone.Radius;
            switch (zone.Mode)
            {
                case "DamageZone":
                    if (targetIn && zone.Skill.kind == "domain")
                    {
                        if (zone.TickAt <= zone.Placed + SkillTempo.FromSeconds(1.01f))
                        {
                            if(zone.Skill.id==ThanhQuang.EmperorId)
                            {
                                float before=state.TargetHealth;
                                if(before<=0) break;
                                Hit(EmperorDamage.PowerAt(zone.Skill.power,EmperorDamage.Slam),
                                    Gold,incoming:Dummy-player,heavy:true,source:zone.Skill.id);
                                ReportEmperor(before);
                                if(state.TargetHealth<=0) break;
                            }
                            else stage.Respond(1,zone.Skill.id,Dummy.x-player.x);
                            rune = zone.Skill;
                            runeSource = zone.Point;
                            runeUntil = state.TargetMarkUntil = zone.Until;
                        }
                    }
                    else if (targetIn) Hit(zone.Value, Gold, incoming:Dummy-zone.Point,rising:zone.Skill.kind=="inferno",source:zone.Skill.id);
                    break;
                case "SlowZone":
                    if(targetIn && state.TargetHealth>0)
                    {
                        state.TargetSlowUntil=Now+SkillTempo.FromSeconds(1.25f);
                        if(zone.Skill.kind=="water" && ++zone.WetTicks==3)
                        {
                            bound=Now+SkillTempo.FromSeconds(1);
                            velocity[0]=default;
                        }
                        if(zone.Skill.kind!="seal") stage.Respond(1,zone.Skill.id,Dummy.x-player.x);
                    }
                    else zone.WetTicks=0;
                    break;
                case "HealZone":
                    if (heroIn)
                    {
                        stage.Respond(0,zone.Skill.id,look.x);
                        Heal(false, zone.Value, player);
                    }
                    if (allyIn)
                    {
                        stage.Respond(2,zone.Skill.id,1);
                        Heal(true, zone.Value, Ally);
                    }
                    break;
                case "ShieldZone":
                    if (heroIn && state.ShieldUntil <= Now)
                    {
                        stage.Respond(0,zone.Skill.id,look.x);
                        state.AddShield(zone.Value, zone.Until);
                    }
                    if (allyIn && state.AllyShieldUntil <= Now)
                    {
                        stage.Respond(2,zone.Skill.id,1);
                        state.AllyShield = zone.Value;
                        state.AllyShieldUntil = zone.Until;
                    }
                    break;
                case "GuardZone":
                    if (heroIn)
                    {
                        stage.Respond(0,zone.Skill.id,look.x);
                        state.GuardUntil = Now + SkillTempo.FromSeconds(1.1f);
                    }
                    break;
                case "RestoreZone":
                    if (heroIn)
                    {
                        stage.Respond(0,zone.Skill.id,look.x);
                        state.RecoverQi(10);
                    }
                    break;
            }
        }

        private void Summon(TrialSkill skill, Vector2 point, Vector2 receive, Color tint, float when)
        {
            string old = petKind;
            petKind = skill.mode switch
            {
                "SummonSwap" => old == "Tiger" ? "Crane" : old == "Crane" ? "Turtle" : "Tiger",
                "Scout" or "RecallPet" => "Crane",
                "SummonShield" => "Turtle",
                "SummonAttack" => "Tiger",
                _ => old ?? "Tiger"
            };
            int order = ++petOrder;
            petStart = old == petKind && petUntil > Now ? pet : player + new Vector2(0, -30);
            petCalled = skill.kind == "beast_burst" ? peakAt - .4f : Now;
            petUntil = when + SkillTempo.FromSeconds(Mathf.Max(5, skill.duration));
            bool attack = skill.mode is "SummonAttack" or "SummonBurst" && petKind == "Tiger";
            if (skill.mode is "RecallPet" or "SummonSwap") point = player + new Vector2(83,-24);
            if (petKind == "Turtle") point = receive;
            petFacing = (point - petStart).sqrMagnitude > 100 ? (point - petStart).normalized : look;
            if (petKind == "Turtle") petFacing = new Vector2(.79f,-.61f);
            if (petKind == "Crane") petFacing = new Vector2(.65f,-.76f);
            pet = Clamp(point + (attack ? new Vector2(-petFacing.x * 56, -29) :
                petKind == "Turtle" ? new Vector2(93,-35) : new Vector2(114, -18)));
            if (skill.kind!="beast_burst") Accent(skill,petStart,point);
            BeginInk(skill,petStart,point,petFacing,when,attack?petCalled+.4f:when);
            if(!attack)
            {
                int recipient=skill.mode is "SummonSwap" or "RecallPet" ? 0 :
                    petKind=="Turtle" ? (receive==Ally?2:0) : 1;
                Gesture(skill,recipient,when);
            }
            statusText.text = petKind == "Tiger" ? "Linh hổ xuất trận." : petKind == "Crane" ? "Linh hạc xuất trận." : "Linh quy xuất trận.";
            if (petKind == "Turtle" && skill.mode != "SummonSwap")
            {
                if (receive == Ally)
                {
                    state.AllyShield = Mathf.Max(12, skill.health);
                    state.AllyShieldUntil = when + SkillTempo.FromSeconds(skill.duration);
                }
                else state.AddShield(Mathf.Max(12, skill.health), when + SkillTempo.FromSeconds(skill.duration));
            }
            else if (attack && Vector2.Distance(point, Dummy) <= HitRadius)
                Later(petCalled + .40f, () =>
                {
                    if (order != petOrder || Vector2.Distance(point,Dummy)>HitRadius) return;
                    attackAt = 0;
                    Hit(skill.power,tint,true,incoming:point-petStart,source:skill.id);
                    if (skill.kind == "pincer")
                        Later(Now+.14f,()=>{ if(order==petOrder && Vector2.Distance(point,Dummy)<=HitRadius+18)
                            Hit(skill.power,tint,true,incoming:-petFacing,source:skill.id); });
                });
            else if (petKind == "Crane" && skill.mode != "RecallPet")
                state.TargetMarkUntil = when + SkillTempo.FromSeconds(6);
        }

        private void EnemyAttack()
        {
            if (stage.Seals[0].Held || Now < stagger[0] || attackAt > 0 || state.TargetHealth <= 0 || state.Health <= 0)
                return;
            attackAt = Now + .68f + (state.TargetSlowUntil > Now ? .35f : 0f);
            statusText.text = "Mục tiêu chuẩn bị phản công. Shift để né hoặc dùng chiêu hộ thể.";
            visuals.Spawn("PixelFX/Reticle", player, player, 252, 132, Red, Now, attackAt - Now, sheetGrid:1);
        }

        private void StrikePlayer()
        {
            if(state.TargetHealth<=0 || state.Health<=0) return;
            if(state.Mountain.Active)
            {
                statusText.text="Pháp Tướng đã chặn đòn.";
                visuals.Number("Miễn nhiễm",player+ActorHeight,Gold,Now);
                visuals.Spawn("PixelFX/Deflect",player+ActorHeight,player+ActorHeight,182,182,Gold,Now,.32f,sheetGrid:4);
                return;
            }
            bool dodge=Now<state.DodgeUntil || Now<state.StealthUntil;
            bool shield=Now<state.ShieldUntil && state.Shield>0;
            float damage = state.Incoming(state.TargetWeakenUntil > Now ? 19f : 26f, Now, Time.time);
            if(dodge)
            {
                statusText.text="Né thành công. Có thể phản kích.";
                visuals.Number("Né",player+ActorHeight,Blue,Now);
                return;
            }
            Vector2 dir=(player-Dummy).normalized;
            bool broken=shield && state.Shield<=0;
            ContactFlash(player,dir,shield,broken,damage>0?.78f:.15f,false);
            stage.React(0,dir,damage>0?.78f:.15f,.31f,damage<=0,false,state.Health<=0);
            if (damage > 0)
            {
                heroImpulse=dir*280*(Now<anchored?0:Now<resist?.55f:1);
                state.PoisonUntil = Now + SkillTempo.FromSeconds(6);
                statusText.text = $"Nhận {damage:0.#} sát thương từ mục tiêu.";
            }
            else statusText.text = "Lá chắn đã hấp thụ đòn.";
            visuals.Number(damage > 0 ? $"-{damage:0.#} HP" : "Đã chặn", player + ActorHeight, Red, Now);
        }

        private void Hit(float power, Color tint, bool physical = false, bool rapid = false, Vector2? incoming = null, bool heavy = false, bool rising = false,string source=null,int beat=0)
        {
            if (power <= 0)
                return;
            if (runeUntil > Now && rune.kind == "domain")
            {
                state.TargetMarkUntil = runeUntil = 0;
                power += rune.id==EmperorDamage.Id ? EmperorDamage.SealPower : rune.power;
            }
            float damage = state.HurtTarget(power, Now);
            if(damage<=0) return;
            Impact(0,incoming??(Dummy-player),damage,heavy,rapid,rising:rising,source:source,beat:beat);
            if (rapid) return;
            visuals.Number(damage > 0 ? $"-{damage:0.#}" : "Đã hạ", ScrollFoot(0) + new Vector2(78,102), tint, Now);
            statusText.text = state.TargetHealth <= 0 ? "Đã hạ mục tiêu. Bấm R để làm mới sân thử." :
                $"Đánh trúng · {damage:0.#} sát thương.";
        }

        private static bool SegmentHit(Vector2 a, Vector2 b, Vector2 p)
        {
            Vector2 d = b - a;
            float t = d.sqrMagnitude > .001f ? Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude) : 0f;
            return (a + d * t - p).sqrMagnitude <= HitRadius * HitRadius;
        }
    }
}

