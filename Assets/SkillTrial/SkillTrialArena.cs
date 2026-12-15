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
        private static Vector2 Dummy => formation[0];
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

        private float Now => Time.time;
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
            BuildLayout();
            ResetTrial();
            ToggleFree();
            if (practiceSchool>=0)
                SelectSchool(practiceSchool,practiceSchool==1 ? TrialRelics.Myriad : practiceSchool==0 ? "CP03-1" : null);
            else SelectSchool(1, TrialRelics.Myriad);
        }

        private void OnDestroy()
        {
            stage?.Dispose();
            if (radiance) Destroy(radiance);
            if (carried)
            {
                // thua thì còn thoi thóp 1 khí huyết, về tông môn tự hồi dần
                SaveGame.Player.hp = Mathf.Max(1f, state.Health);
                SaveGame.Player.qi = state.Qi;
                SaveGame.Save();
            }
        }

        private void ResetTrial()
        {
            state.Reset();
            if(PeakTraining.Battle)
            {
                if(carried) state.Carry(carriedHealth,carriedQi);
                opponentMax=PeakTraining.Mission switch
                {
                    ChapterStep.Outer=>80, ChapterStep.Duel=>105, ChapterStep.Inner=>140, _=>185
                };
                state.SetOpponentHealth(opponentMax);
                if(mission.friendship>0 && PeakTraining.Mission is ChapterStep.Duel or ChapterStep.Tiger)
                    state.Heal(22,false);
                nextAttack=Now+(PeakTraining.Mission==ChapterStep.Inner && mission.rivalry<=0 ? 5.8f : 3.8f);
                victory=false;
            }
            EndArt();
            resonance.Stop();
            artCaption.text = artName.text = "";
            ClearSword();
            stage.Relics.Reset();
            discActive = false;
            swordFx.Disc = null;
            swordFx.ResetEffects();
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
            statusText.text = carried
                ? "Trận thật: mang theo khí huyết, linh lực hiện có. Space thi triển chiêu, K đâm kiếm không tốn linh lực."
                : "Space thi triển chiêu đã chọn. K đâm kiếm ở cự ly gần.";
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
            if(PeakTraining.Battle && !victory && state.Health>0 && state.TargetHealth>0 && Now>=nextAttack)
            {
                EnemyAttack();
                nextAttack=Now+(PeakTraining.Mission==ChapterStep.Tiger ? 3.4f : 4.6f);
            }
            UpdateSwordMotion();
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
            MoveDisc();
            UpdateZone();
            UpdateActors();
            UpdateLens();
            visuals.Update(Now);
            Value(healthBar, healthText, state.Health, TrialState.MaxHealth);
            Value(qiBar, qiText, state.Qi, TrialState.MaxQi);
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
            float left = state.Remaining(Current, Now);
            castText.text = !freeCast && left > 0 ? $"HỒI CHIÊU · {left:0.0} s" : $"SPACE · Thi triển   |   {Current.qi} LL";
            string active = state.ShieldUntil > Now && state.Shield > 0 ? $"Giáp {state.Shield:0}    " : "";
            if (state.CounterUntil > Now) active += "Có thể phản kích    ";
            if (state.StealthUntil > Now) active += "Ẩn thân    ";
            if (state.PoisonUntil > Now) active += "Nhiễm độc    ";
            if (state.TargetSlowUntil > Now) active += "Mục tiêu bị làm chậm    ";
            if (state.TargetMarkUntil > Now) active += "Mục tiêu có dấu ấn    ";
            if (focusUntil > Now && swordFocus > 0) active += $"Kiếm ý {swordFocus}/2    ";
            if (swordEchoUntil > Now) active += "Kiếm ảnh đang tồn tại    ";
            if (petUntil > Now) active += "Linh thú đang hoạt động    ";
            stateText.text = active.Length > 0 ? active : $"Tốn {Current.qi} linh lực   ·   Hồi {Current.cd} giây";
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
                bool swordLocked = activeMyriad!=null || Now < recovery || IsBladeActive(swordMove, Now - swingAt);
                if (moving && state.Health > 0 && !swordLocked)
                {
                    look = direction.normalized;
                    player = Clamp(player + direction.normalized * 233f * Time.deltaTime);
                    if (direction.x != 0)
                        facing = direction.x < 0 ? 1 : -1;
                }
                if (keyboard.qKey.wasPressedThisFrame) Pick(skillIndex - 1);
                if (keyboard.eKey.wasPressedThisFrame) Pick(skillIndex + 1);
                if (keyboard.rKey.wasPressedThisFrame) ResetTrial();
                if (keyboard.fKey.wasPressedThisFrame) EnemyAttack();
                if (keyboard.gKey.wasPressedThisFrame) ToggleTargetGuard();
                if (keyboard.spaceKey.wasPressedThisFrame) TryCast();
                if (keyboard.kKey.wasPressedThisFrame && !swordLocked && Now >= castUntil &&
                    state.Health > 0 && state.TargetHealth > 0 && Now >= state.DodgeUntil)
                    BasicThrust();
                else if (keyboard.leftShiftKey.wasPressedThisFrame && state.Health > 0 && Now >= state.DodgeUntil && !swordLocked &&
                         !freeCast && !state.TrySpendQi(1f))
                    statusText.text = carried ? "Thiếu linh lực để né (mỗi lần né tốn 1)."
                        : "Thiếu linh lực để né (mỗi lần né tốn 1). Bấm R để làm mới sân thử.";
                else if (keyboard.leftShiftKey.wasPressedThisFrame && state.Health > 0 && Now >= state.DodgeUntil && !swordLocked)
                {
                    // A short practice dodge gives every school a way to test a timed counter.
                    player = Clamp(player + (moving ? direction.normalized : new Vector2(-facing, 0)) * 82);
                    state.DodgeUntil = Now + .43f;
                    state.LastDash = Now;
                    visuals.Spawn("swirl", player, player, 168, 92, Blue, Now, .42f, 0, -85);
                }
            }
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(arena, mouse.position.ReadValue(), null, out Vector2 local) &&
                arena.rect.Contains(local) && RectTransformUtility.RectangleContainsScreenPoint(stageFrame, mouse.position.ReadValue()))
            {
                pointer = Clamp(local - arena.rect.center);
                aimManual = Current.id==TrialRelics.Myriad || Vector2.Distance(pointer, Dummy) > 31f;
            }
        }

        private void UpdateActors()
        {
            aimView.rectTransform.anchoredPosition = aimManual ? pointer : Dummy;
            bool casting = Now < castUntil;
            bool blade = casting && swordMove != null;
            string clip = blade ? swordMove.Motion : casting ? pose : moving ? "Run" : "Idle";
            float phase = casting ? (Now - swingAt) / (castUntil - swingAt) : Mathf.Repeat(Now * (moving ? 1.65f : .43f), 1);
            stage.Animate(player, look, clip, phase, Dummy, hurtAt - Now, attackAt - Now, state.TargetHealth <= 0,
                Ally, Now < state.StealthUntil);
            swordFx.Tick(Now, stage.Hilt, stage.Tip, blade && stage.Sky<.51f && phase > .10f && phase < .87f,
                Dummy + ActorHeight, targetGuard > 0);
            bool showActors = stage.Sky < .5f;
            // Avoid covering the upper rim while the seal is active.
            statOverlay.alpha = 1 - stage.Relics.Seal.w;
            allyLabel.enabled = dummyLabel.enabled = aimView.enabled = showActors;
            dummyLabel.rectTransform.anchoredPosition = Dummy + Vector2.up * 145;
            dummyLabel.text = stage.Relics.SideCast && state.TargetHealth>0 ?
                (targetGuard>0 ? $"Hộ thể · {targetGuard:0.##}" : $"Mục tiêu · {state.TargetHealth:0.##}") :
                targetGuard > 0 ? $"Hộ thể · {targetGuard:0}" :
                state.TargetHealth > 0 ? $"Mục tiêu · {state.TargetHealth:0}" : "Đã hạ mục tiêu";
            if(PeakTraining.Battle && state.TargetHealth>0 && targetGuard<=0)
                dummyLabel.text=$"{mission.Opponent} · {state.TargetHealth:0}";
            dummyLabel.color = targetGuard > 0 ? Gold : TextMain;
            allyLabel.rectTransform.anchoredPosition = Ally + Vector2.up * 146;
            allyLabel.text = $"Đồng môn · {state.AllyHealth:0}";
            UpdateFormation(showActors);
            float progress = Mathf.Clamp01((Now - petCalled) / .4f);
            Vector2 foot = Vector2.Lerp(petStart, pet, progress);
            float lift = petKind == "Crane" ? 2.37f + .19f * Mathf.Sin(Now * 7) :
                (petKind == "Tiger" ? 1.42f : .3f) * Mathf.Sin(progress * Mathf.PI);
            bool shadow = markUntil > Now && markedBy?.id is "CP37-1" or "CP40-2";
            stage.Spirits(showActors && petUntil > Now ? petKind : null, foot, petFacing, lift,
                showActors && shadow ? mark : null, look);
            swordFx.Field(zone?.Skill, zone?.Point ?? default, zone?.Radius ?? 0,
                zone?.Placed ?? 0, zone?.Until ?? 0, mark.HasValue ? markedBy : null,
                mark.GetValueOrDefault(), markUntil, rune?.kind == "domain" ? null : rune, Dummy, runeUntil, player, markSource, runeSource);
        }

        private bool TryCast()
        {
            if (state.Health <= 0)
            {
                statusText.text = "Đã hết máu. Bấm R để bắt đầu lại.";
                return false;
            }
            if (activeMyriad!=null || Now < recovery || IsBladeActive(swordMove, Now - swingAt) || Now < swingAt + .28f && castUntil > 0)
                return false;

            TrialSkill skill = Current;
            string required = skill.id switch
            {
                "CP21-2" => "CP21-1", "CP23-2" => "CP23-1", "CP25-2" => "CP25-1", "CP29-2" => "CP29-1",
                "CP22-2" => "CP22-1", "CP37-2" => "CP37-1", "CP40-2" => "CP40-1", _ => null
            };
            if (required != null)
            {
                bool ready = skill.mode == "Recall"
                    ? mark.HasValue && markUntil > Now && markedBy?.id == required && Vector2.Distance(player, mark.Value) <= Metres(skill.range)
                    : zone?.Skill.id == required && zone.Until > Now && Vector2.Distance(player, zone.Point) <= Metres(skill.range);
                if (!ready)
                {
                    statusText.text = $"Cần dùng {required} trước và đứng trong phạm vi.";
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
            int priority=skill.id==TrialRelics.Myriad ? PriorityEnemy(skill) : -1;
            if(skill.id==TrialRelics.Myriad && priority<0)
            {
                statusText.text=$"Không có địch phía trước trong {skill.range} m. Di chuyển sang trái hoặc bấm R.";
                return false;
            }
            if (!state.TrySpend(skill, Now, freeCast, out string reason))
            {
                // trận thật: R chỉ đánh lại từ lúc vào sân, không nạp đầy linh lực
                statusText.text = carried && state.Qi < skill.qi ? "Thiếu linh lực. Dùng K đâm kiếm, không tốn linh lực." : reason;
                return false;
            }
            Vector2 start = player;
            Vector2 aim = priority>=0 ? formation[priority] : aimManual ? pointer : Dummy;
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
                if (schoolIndex < 2) swordFx.Gather(start + ActorHeight, direction, Tint, Now, .32f, 0);
                else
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
                if (Now < recovery) castUntil = peakAt + .36f;
                RunCast(skill, start, direction, Clamp(point), Tint);
            }
            if(practiceSchool>0)
            {
                practice.Practise(skill.group,skill.id);
                if(mission!=null && PeakTraining.Mission==ChapterStep.Lesson && mission.step==ChapterStep.Lesson && skill.group==practice.school)
                    mission.Next();
                UpdatePracticeCount();
            }
            return true;
        }

        private void RunCast(TrialSkill skill, Vector2 start, Vector2 dir, Vector2 point, Color tint)
        {
            bool ultimate = Now < recovery;
            float when = ultimate ? peakAt - (skill.mode is "Area" or "Detonate" or "MarkBurst" ? .12f : 0) : Now + Windup;
            float duration = skill.duration;
            float power = skill.power;
            float radius = Metres(skill.radius);
            float range = Metres(skill.range);
            bool ally = aimManual && Vector2.Distance(pointer, Ally) <= 87;
            Vector2 receive = ally ? Ally : start;
            bool classic = schoolIndex < 2;
            if (skill.group == "guard" && skill.target == "Tự thân") { ally = false; receive = start; }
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
            if (skill.kind == "stomp" || skill.id == "CP49-2") radius = range;
            switch (skill.mode)
            {
                case "Cone":
                case "Counter":
                case "Assassin":
                case "Combo":
                case "FocusCone":
                case "DebuffHit":
                    bool counter = skill.mode == "Counter" && (state.CounterUntil > Now ||
                                   skill.id == "CP06-2" && Now - state.LastDash <= 2f);
                    bool stealth = skill.mode == "Assassin" && state.StealthUntil > Now;
                    if ((counter || stealth) && skill.bonusPower > 0) power = skill.bonusPower;
                    if (skill.id == "CP06-2" && Now - state.LastDash <= 2f) power = skill.bonusPower;
                    state.StealthUntil = 0;
                    if (counter) state.CounterUntil = 0;
                    if (classic) Arc(skill, start, dir, range, tint, when);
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
                            if (SegmentHit(start, effectAt, Dummy))
                                Later(when + .12f, () => Hit(power, tint, true));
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

                    if (skill.mode == "DashMark") PlaceMark(start, 4, tint);
                    effectAt = player = to;
                    state.DodgeUntil = Now + .47f;
                    state.LastDash = Now;

                    if (power > 0 && SegmentHit(start, to, Dummy))
                        Later(when, () => Hit(power, tint));
                    break;
                case "Mark":
                case "Shadow":
                    effectAt = skill.id is "CP40-1" or "CP07-1" ? start : point;
                    PlaceMark(effectAt, duration, tint);
                    break;
                case "Recall":
                    if (mark.HasValue && Now < markUntil && Vector2.Distance(start, mark.Value) <= range)
                    {
                        if (classic) GroundFx("swirl", start, 220, tint, Now);
                        effectAt = player = mark.Value;
                        mark = null;
                        if (skill.kind == "teleport") PlaceMark(start, 3, tint);
                        state.DodgeUntil = Now + .31f;
                        if (classic) GroundFx("swirl", player, 235, tint, when);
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
                        if (classic) GroundFx("sigil", zone.Point, zone.Radius * 2, tint, when);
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
                            damage *= Mathf.Clamp(Mathf.Floor((Now - zone.Placed) / 2f), 1, 3);
                        zone = null;
                        if (skill.kind == "invert")
                        {
                            CreateZone(skill, center, tint, when);
                            zone.Mode = "DamageZone";
                            return;
                        }
                        Blast(skill.fx, center, size, damage, tint, when, classic);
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
                    if (classic) GroundFx("sigil", point, 246, tint, when);
                    if (Vector2.Distance(point, Dummy) <= HitRadius)
                    {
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
                    if (classic) BodyFx(skill.fx, start, tint, when);
                    break;
                case "Intercept":
                    state.GuardUntil = when + duration;
                    player = Clamp(Ally + new Vector2(-48, -11));
                    state.AllyShield = 10;
                    state.AllyShieldUntil = when + duration;
                    if (classic) BodyFx(skill.fx, Ally, tint, when);
                    break;
                case "Taunt":
                    state.TargetWeakenUntil = when + duration;
                    if (classic) GroundFx("sigil", point, radius * 2, tint, when);
                    EnemyAttack();
                    break;
                case "MarkBurst":
                    Blast(skill.fx, effectAt, radius, power, tint, when, classic);
                    runeUntil = 0;
                    state.TargetMarkUntil = 0;
                    break;
                default:
                    if (skill.id == "CP49-2") power += Mathf.Min(100f, state.Absorbed * 60f / TrialState.Power);
                    Blast(skill.fx, effectAt, radius, power, tint, when, classic);
                    break;
            }
            if (!ultimate) Accent(skill,start,effectAt);
            if (!classic && skill.mode is not ("Boomerang" or "Mark" or "Shadow") &&
                !(skill.mode == "Debuff" && Vector2.Distance(point,Dummy) <= HitRadius))
                swordFx.InvokeArt(skill, start, effectAt, radius, ultimate ? peakAt - .11f : Now);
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
                swordFx.InvokeArt(skill, discPoint, aim, 0, Now);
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
            if (!discActive || Now < discAt) { swordFx.Disc = null; return; }
            Vector2 old = discPoint;
            discPoint = Vector2.MoveTowards(old, discGoal, Time.deltaTime * 760);
            if (!legHit && SegmentHit(old, discPoint, Dummy))
            {
                legHit = true;
                Hit(discPower, discColor, true);
            }
            swordFx.Disc = discPoint + ActorHeight;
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

        private void Arc(TrialSkill skill, Vector2 from, Vector2 dir, float range, Color tint, float at)
        {
            Vector2 pos = from + dir * Mathf.Min(range * .69f, 170) + ActorHeight * .92f;
            float degrees = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            visuals.Spawn("arc", pos, pos + dir * 58, 305, 242, tint, at, .43f, degrees - 29, 77);
            visuals.Spawn(skill.fx == "arc" ? "slash" : skill.fx, pos, pos + dir * 53, 246, 194,
                new Color(.88f,.94f,1f,.82f), at + .035f, .37f, degrees - 18, 66);
            if (skill.mode == "Combo")
                visuals.Spawn("arc", pos, pos + dir * 55, 303, 206, tint, at + .22f, .40f, degrees + 52, -77);
        }

        private void Contact(TrialSkill skill, Vector2 from, Vector2 dir, float range, float power, Color tint)
        {
            Vector2 offset = Dummy - from;
            if (offset.magnitude > range + HitRadius || Vector2.Dot(dir, offset.normalized) < .40f)
            {
                statusText.text = "Không trúng mục tiêu. Tiến gần hoặc đổi hướng ngắm.";
                return;
            }
            if (skill.mode == "DebuffHit") state.TargetWeakenUntil = Now + skill.duration;
            Hit(power, tint);
        }

        private void Launch(TrialSkill skill, Vector2 from, Vector2 dir, float range, float power, Color tint, float at)
        {
            Vector2 to = Clamp(from + dir * range);
            float t = Mathf.Clamp(Vector2.Distance(from, to) / 520f, .22f, .65f);
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            visuals.Spawn(skill.fx, from + ActorHeight, to + ActorHeight, 225, 179, tint, at, t, angle, 41);
            if (SegmentHit(from, to, Dummy))
            {
                float hitAt = at + t * Mathf.Clamp01(Vector2.Distance(from, Dummy) / Mathf.Max(1f, Vector2.Distance(from, to)));
                Later(hitAt, () =>
                {
                    if (skill.fx == "ice") state.TargetSlowUntil = Now + skill.duration;
                    Hit(power, tint);
                });
                if (skill.mode == "Boomerang")
                    Later(at + t * 1.60f, () => Hit(power, tint));
            }
            if (skill.mode == "Boomerang")
                visuals.Spawn(skill.fx, to + ActorHeight, from + ActorHeight, 187, 151, tint, at + t, t, angle + 180, 180);
        }

        private void GroundFx(string fx, Vector2 at, float size, Color color, float start, float life = .62f)
        {
            visuals.Spawn(fx, at, at, size, size * .57f, color, start, life, 0, 22, life > 1f);
        }

        private void BodyFx(string fx, Vector2 at, Color color, float start, float life = .73f)
        {
            GroundFx("sigil", at, 225, color, start, life);
            visuals.Spawn(fx, at + ActorHeight, at + ActorHeight + Vector2.up * 42, 298, 272, color, start, life,
                0, 12, life > 1f);
        }

        private void PlaceMark(Vector2 at, float duration, Color tint)
        {
            markedBy = Current;
            markSource = player;
            mark = at;
            markUntil = Now + duration;

            statusText.text = "Đã đặt mốc.";
        }

        private void Blast(string fx, Vector2 at, float radius, float power, Color tint, float when, bool classic)
        {

            if (power > 0 && Vector2.Distance(at, Dummy) <= radius + HitRadius)
                Later(when + .12f, () => Hit(power, tint));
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
            zone = new Zone
            {
                Skill = skill, Mode = skill.mode, Point = at, Radius = Metres(skill.radius), Until = begin + (skill.kind == "cauldron" ? 8 : skill.duration),
                Placed = begin, TickAt = begin, Value = skill.mode == "HealZone"
                    ? (skill.id == "CP20-1" ? 3f : Mathf.Max(1, skill.health) / Mathf.Max(1, skill.duration))
                    : skill.mode == "ShieldZone" ? Mathf.Max(7, skill.health) : Mathf.Max(10, skill.power),
            };
            if (skill.id == "CP24-2" && Vector2.Distance(at, Dummy) <= zone.Radius) Later(begin, () => Hit(skill.power, tint, true));
            if (skill.id == "CP25-1") zone.Until = begin + 7;

        }

        private void UpdateZone()
        {
            if (zone == null)
                return;
            if (Now >= zone.Until)
            {
                zone = null;
                return;
            }
            if (Now < zone.TickAt)
                return;
            zone.TickAt += 1f;
            bool targetIn = Vector2.Distance(zone.Point, Dummy) <= zone.Radius;
            bool heroIn = Vector2.Distance(zone.Point, player) <= zone.Radius;
            bool allyIn = Vector2.Distance(zone.Point, Ally) <= zone.Radius;
            switch (zone.Mode)
            {
                case "DamageZone":
                    if (targetIn && zone.Skill.kind == "domain")
                    {
                        if (zone.TickAt <= zone.Placed + 1.01f)
                        {
                            rune = zone.Skill;
                            runeSource = zone.Point;
                            runeUntil = state.TargetMarkUntil = zone.Until;
                        }
                    }
                    else if (targetIn) Hit(zone.Value, Gold);
                    break;
                case "SlowZone":
                    if (targetIn) state.TargetSlowUntil = Now + 1.25f;
                    break;
                case "HealZone":
                    if (heroIn) Heal(false, zone.Value, player);
                    if (allyIn) Heal(true, zone.Value, Ally);
                    break;
                case "ShieldZone":
                    if (heroIn && state.ShieldUntil <= Now) state.AddShield(zone.Value, zone.Until);
                    if (allyIn && state.AllyShieldUntil <= Now)
                    {
                        state.AllyShield = zone.Value;
                        state.AllyShieldUntil = zone.Until;
                    }
                    break;
                case "GuardZone":
                    if (heroIn) state.GuardUntil = Now + 1.1f;
                    break;
                case "RestoreZone":
                    if (heroIn) state.RecoverQi(10);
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
            petUntil = when + Mathf.Max(5, skill.duration);
            bool attack = skill.mode is "SummonAttack" or "SummonBurst" && petKind == "Tiger";
            if (skill.mode is "RecallPet" or "SummonSwap") point = player + new Vector2(83,-24);
            if (petKind == "Turtle") point = receive;
            petFacing = (point - petStart).sqrMagnitude > 100 ? (point - petStart).normalized : look;
            if (petKind == "Turtle") petFacing = new Vector2(.79f,-.61f);
            if (petKind == "Crane") petFacing = new Vector2(.65f,-.76f);
            pet = Clamp(point + (attack ? new Vector2(-petFacing.x * 56, -29) :
                petKind == "Turtle" ? new Vector2(93,-35) : new Vector2(114, -18)));
            if (skill.kind!="beast_burst") Accent(skill,petStart,point);
            swordFx.InvokeArt(skill, petStart, point, Metres(skill.radius), petCalled, petKind);
            statusText.text = petKind == "Tiger" ? "Linh hổ xuất trận." : petKind == "Crane" ? "Linh hạc xuất trận." : "Linh quy xuất trận.";
            if (petKind == "Turtle" && skill.mode != "SummonSwap")
            {
                if (receive == Ally)
                {
                    state.AllyShield = Mathf.Max(12, skill.health);
                    state.AllyShieldUntil = when + skill.duration;
                }
                else state.AddShield(Mathf.Max(12, skill.health), when + skill.duration);
            }
            else if (attack && Vector2.Distance(point, Dummy) <= HitRadius)
                Later(petCalled + .40f, () =>
                {
                    if (order != petOrder) return;
                    attackAt = 0;
                    Hit(skill.power, tint, true);
                    if (skill.kind == "pincer") Hit(skill.power, tint, true);
                });
            else if (petKind == "Crane" && skill.mode != "RecallPet")
                state.TargetMarkUntil = when + 6;
        }

        private void EnemyAttack()
        {
            if (attackAt > 0 || state.TargetHealth <= 0 || state.Health <= 0)
                return;
            attackAt = Now + .68f + (state.TargetSlowUntil > Now ? .35f : 0f);
            statusText.text = "Mục tiêu chuẩn bị phản công. Shift để né hoặc dùng chiêu hộ thể.";
            GroundFx("sigil", player, 252, Red, Now, attackAt - Now);
        }

        private void StrikePlayer()
        {
            float damage = state.Incoming(state.TargetWeakenUntil > Now ? 19f : 26f, Now);
            if (damage > 0)
            {
                state.PoisonUntil = Now + 6f;
                statusText.text = $"Nhận {damage:0.#} sát thương từ mục tiêu.";
            }
            else statusText.text = state.CounterUntil > Now ? "Né thành công. Có thể phản kích." : "Lá chắn đã hấp thụ đòn.";
            visuals.Spawn("spark", player + ActorHeight, player + ActorHeight, 220, 170, Red, Now, .39f);
            visuals.Number(damage > 0 ? $"-{damage:0.#} HP" : "Đã chặn", player + ActorHeight, Red, Now);
        }

        private void Hit(float power, Color tint, bool physical = false, bool rapid = false)
        {
            if (power <= 0)
                return;
            if (runeUntil > Now && rune.kind == "domain")
            {
                state.TargetMarkUntil = runeUntil = 0;
                power += rune.power;
            }
            float damage = state.HurtTarget(power, Now);
            if (rapid) return;
            hurtAt = Now + .40f;
            swordFx.Impact(Dummy + ActorHeight, tint, Now, power > 140);
            if (!physical && schoolIndex < 2)
            {
                visuals.Spawn("spark", Dummy + ActorHeight, Dummy + ActorHeight, 226, 215, tint, Now, .52f);
                visuals.Spawn("glow", Dummy + ActorHeight, Dummy + ActorHeight, 165, 165, tint, Now, .28f);
            }
            visuals.Number(damage > 0 ? $"-{damage:0.#}" : "Đã hạ", Dummy + ActorHeight + Vector2.up * 42, tint, Now);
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

