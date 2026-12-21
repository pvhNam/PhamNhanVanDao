using System.Collections.Generic;
using UnityEngine;
using PhamNhanVanDao.World;

namespace PhamNhanVanDao.SkillTrial
{
    public sealed partial class SkillTrialArena
    {
        private enum BladeForm { Sweep, Thrust, Riposte, Combo, Cleave, Wave, Frost, Dash, Flight, Rising }

        private sealed class SwordMove
        {
            public readonly BladeForm Form;
            public readonly string Motion;
            public readonly float Duration, Step, Reach, Alignment;
            public readonly float[] Contacts;

            public SwordMove(BladeForm form, string motion, float duration, float step, float reach,
                float alignment, params float[] contacts)
            {
                Form = form;
                Motion = motion;
                Duration = duration;
                Step = step;
                Reach = reach;
                Alignment = alignment;
                Contacts = contacts;
            }
        }

        private static readonly SwordMove Sweep = new(BladeForm.Sweep, "SwordWide", .68f, 61, 154, .38f, .30f);
        private static readonly SwordMove Thrust = new(BladeForm.Thrust, "SwordThrust", .59f, 59, 128, .87f, .32f);
        private static readonly SwordMove Riposte = new(BladeForm.Riposte, "SwordCounter", .53f, 70, 141, .68f, .26f);
        private static readonly SwordMove Triple = new(BladeForm.Combo, "SwordCombo", 1.36f, 62, 152, .57f, .22f, .56f, 1.03f);
        private static readonly SwordMove Cleave = new(BladeForm.Cleave, "SwordHeavy", .91f, 109, 148, .73f, .48f);
        private static readonly SwordMove Rising = new(BladeForm.Rising, "SwordUpper", .64f, 66, 151, .66f, .29f);
        private static readonly Dictionary<string, SwordMove> SwordMoves = new()
        {
            ["CP03-1"] = Sweep,
            ["CP03-2"] = Rising,
            ["CP06-1"] = Sweep,
            ["CP06-2"] = Thrust,
            ["CP11-1"] = Sweep,
            ["CP11-2"] = Riposte,
            ["CP12-1"] = new(BladeForm.Wave, "SwordThrust", .68f, 32, 0, 0, .30f),
            ["CP12-2"] = new(BladeForm.Frost, "SwordUpper", .77f, 22, 0, 0, .34f),
            ["CP13-1"] = Triple,
            ["CP13-2"] = new(BladeForm.Sweep, "SwordWide", .80f, 91, 202, .21f, .35f),
            ["CP14-1"] = Cleave,
            ["CP14-2"] = new(BladeForm.Wave, "SwordHeavy", .98f, 51, 0, 0, .49f),
            ["CP15-1"] = new(BladeForm.Dash, "SwordDash", .74f, 0, 0, 0, .34f),
            ["CP15-2"] = new(BladeForm.Flight, "SwordUpper", 4.52f, 26, 0, 0, 3.69f),
            ["CP39-1"] = Riposte,
        };

        private SwordMove swordMove;
        private Vector2 swordStart, swordEnd, swordDirection;
        private float focusUntil, swordEchoUntil, targetGuard, guardBrokenUntil;
        private int swordFocus;
        private string lastSwordHit;
        private Vector2 swordEcho;
        private Color swordTint;

        private static bool IsBladeActive(SwordMove move, float elapsed) => move != null && elapsed < move.Duration;

        private void ClearSword()
        {
            swordMove = null;
            focusUntil = swordEchoUntil = targetGuard = guardBrokenUntil = 0;
            swordFocus = 0;
            lastSwordHit = null;
        }

        private void ToggleTargetGuard()
        {
            targetGuard = targetGuard > 0 ? 0 : 62;
            guardBrokenUntil = 0;
            statusText.text = targetGuard > 0 ? "Mục tiêu dựng hộ thể. Dùng Bích Hà Phá Thuẫn." : "Mục tiêu hạ hộ thể.";
        }

        // Shared basic attack, independent of the selected school and its skill progression.
        private static readonly TrialSkill BasicStab = new()
        {
            id = "basic-thrust", group = "common", range = 1.65f, power = 42
        };

        private void BasicThrust()
        {
            Vector2 aim = aimManual ? pointer : Dummy;
            if ((aim - player).sqrMagnitude > 1) look = (aim - player).normalized;
            swingAt = Now;
            statusText.text = equippedWeapon == null ? "Đâm kiếm" : "Đánh thường · " + equippedWeapon.Name;
            artCaption.text = $"Đánh thường   ·   Sát thương +{equipment.PowerBonus}%   ·   Tầm +{equipment.ReachBonus}%";
            artCaption.color = equippedWeapon?.Tint ?? Blue;
            artName.text = equippedWeapon?.Name ?? "Đâm kiếm";
            chainText.text = "";
            stage.Relics.Cast(BasicStab.id, player, aim, Now, Now + Thrust.Contacts[0]);
            stage.StopCast();
            StartSword(BasicStab, Thrust, look, artCaption.color);
        }

        private void StartSword(TrialSkill skill, SwordMove move, Vector2 direction, Color tint)
        {
            if (skill.id == "CP15-2")
            {
                // Draw in the blue blades before the main rain.
                for (int j=0;j<12;j++)
                {
                    float a=j*Mathf.PI/6;
                    Vector2 p=focus+new Vector2(Mathf.Cos(a)*185, 118+Mathf.Sin(a)*92);
                    visuals.Spawn("PixelFX/SpiritBlade",p+Vector2.up*103,p,111,19,Color.white,
                        Now+.08f*j,2.95f-.05f*j,-90,sheetGrid:1);
                }
                PixelArt(skill, focus, peakAt);
            }
            swordMove = move;
            swordStart = player;
            swordDirection = direction;
            tint = skill.id switch
            {
                "CP11-1" or "CP13-2" => new Color(.19f, 1f, .78f),
                "CP11-2" or "CP14-1" => new Color(1f, .66f, .17f),
                "CP12-2" => new Color(.44f, .94f, 1f),
                "CP13-1" => new Color(.50f, 1f, .44f),
                "CP15-1" or "CP15-2" => new Color(.31f, .86f, 1f),
                _ => tint
            };
            swordTint = tint;
            float advance = move.Form == BladeForm.Dash ? Metres(skill.range) : move.Step;
            facing = direction.x >= 0 ? -1 : 1;
            castUntil = Now + move.Duration;

            float power = skill.power;
            if (skill == BasicStab) power *= 1 + equipment.PowerBonus / 100f;
            bool counter = skill.id == "CP11-2" && state.CounterUntil > Now;
            bool concealed = skill.id == "CP39-1" && state.StealthUntil > Now;
            if (counter || concealed || skill.id == "CP06-2" && Now - state.LastDash <= SkillTempo.FromSeconds(2))
                power = skill.bonusPower;
            if (counter)
            {
                state.CounterUntil = 0;
                advance = 115f;
                statusText.text = "Hồi Phong Phản Kiếm · phản kích sau khi né.";
            }
            if (move.Form != BladeForm.Dash)
            {
                // Leave room for the blade when chaining attacks at point-blank range.
                Vector2 toTarget = Dummy - swordStart;
                float distanceAhead = Vector2.Dot(toTarget, direction);
                if (distanceAhead > 0 && Vector2.Dot(toTarget.normalized, direction) >= move.Alignment)
                    advance = Mathf.Min(advance, Mathf.Max(0f, distanceAhead - 84f));
            }
            swordEnd = Clamp(swordStart + direction * advance);
            // Line up the painted crossing with the same point used by the swing.
            // The impact itself is evaluated later, even if this animation misses.
            float lead=skill.id switch
            {
                "CP14-1"=>.13f, "CP11-1"=>.09f, "CP03-2"=>.045f, "CP06-1"=>.034f,
                "CP06-2"=>.04f, "CP13-1"=>.055f, "CP13-2"=>.078f, _=>0
            };
            if(lead>0)
            {
                Vector2 delta=Dummy-swordEnd;
                float reach=Mathf.Min(move.Reach,Metres(skill.range));
                Vector2 point=delta.magnitude<=reach+HitRadius && Vector2.Dot(direction,delta.normalized)>=move.Alignment
                    ? Dummy : swordEnd+direction*reach;
                visuals.Pixel(skill.id,point,Now+move.Contacts[0]-lead,flip:direction.x<0);
            }
            state.StealthUntil = 0;
            if (move.Form == BladeForm.Dash)
            {
                swordEcho = swordStart;
                swordEchoUntil = Now + SkillTempo.FromSeconds(4);
                state.DodgeUntil = Now + .54f;
                state.LastDash = Now;
            }

            for (int i = 0; i < move.Contacts.Length; ++i)
            {
                float contactTime = move.Contacts[i];
                int index = i;
                Later(Now + contactTime, () => SwordContact(skill, move, power, index));
            }
        }

        private void UpdateSwordMotion()
        {
            if (swordMove == null)
                return;
            float elapsed = Now - swingAt;
            if (!IsBladeActive(swordMove, elapsed))
            {
                player = swordEnd;
                swordMove = null;
                return;
            }
            float first = swordMove.Contacts[0];
            float step = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.06f, first, elapsed));
            player = Vector2.Lerp(swordStart, swordEnd, step);
        }

        private void SwordContact(TrialSkill skill, SwordMove move, float power, int index)
        {
            Vector2 origin = player;
            Vector2 direction = swordDirection;
            Color tint = swordTint;
            if (move.Form is BladeForm.Wave or BladeForm.Frost or BladeForm.Flight)
            {
                ReleaseSword(skill, move.Form, origin, direction, power, tint);
                return;
            }
            if (move.Form == BladeForm.Dash)
            {
                PixelArt(skill, swordEnd, Now);
                Gesture(skill,0,Now);
                return;
            }

            float reach = Mathf.Min(move.Reach, Metres(skill.range));
            if (skill == BasicStab) reach *= 1 + equipment.ReachBonus / 100f;
            Vector2 offset = Dummy - origin;
            if(index==0 && (skill.id=="CP03-1" || move.Form==BladeForm.Riposte))
                PixelArt(skill,origin+direction*Mathf.Min(reach,offset.magnitude),Now);
            if (offset.sqrMagnitude > (reach + HitRadius) * (reach + HitRadius) ||
                Vector2.Dot(direction, offset.normalized) < move.Alignment)
            {
                statusText.text = "Chưa chạm mục tiêu. Tiến gần hoặc chỉnh hướng.";
                return;
            }

            if (skill.id == "CP13-2" && focusUntil >= Now)
            {
                power += 35 * swordFocus;
                swordFocus = 0;
                focusUntil = 0;
            }
            if (skill.id == "CP03-2" && attackAt > Now)
                attackAt = 0;
            if(skill==BasicStab) visuals.Pixel(skill.id,Dummy,Now,.7f,direction.x<0);
            BladeHit(skill, power, tint, move.Form == BladeForm.Cleave,beat:index);
        }

        private void ReleaseSword(TrialSkill skill, BladeForm form, Vector2 origin, Vector2 direction, float power, Color tint)
        {
            float range = Metres(skill.range);
            Vector2 end = Clamp(origin + direction * range);
            bool hit = SegmentHit(origin, end, Dummy);
            if (form == BladeForm.Flight)
            {
                Vector2 toTarget = Dummy - origin;
                hit = toTarget.magnitude <= range + HitRadius &&
                      (toTarget.magnitude <= HitRadius || Vector2.Dot(direction, toTarget.normalized) >= .7071f);
                if (hit)
                    end = Dummy;
            }
            float flight = Mathf.Clamp(Vector2.Distance(origin, end) / 680f, .27f, .74f);
            if (form is BladeForm.Frost || skill.id=="CP12-1")
                visuals.Pixel(skill.id,origin,Now,ray:(hit && form!=BladeForm.Frost ? Dummy : end)-origin,duration:form==BladeForm.Frost ? 1.25f : flight+.28f);
            else if (form != BladeForm.Flight)
                visuals.Pixel(skill.id,origin,Now,flip:direction.x<0,duration:flight+.15f,end:end);
            if (!hit)
            {
                statusText.text = "Kiếm khí lướt qua. Hãy chỉnh hướng ngắm.";
                return;
            }
            float hitAt = Now + flight * Mathf.Clamp01(Vector2.Distance(origin, Dummy) / Mathf.Max(1, Vector2.Distance(origin, end)));
            if(skill.id=="CP12-1") hitAt=Now+(flight+.28f)*.77f/1.75f;
            if(form==BladeForm.Frost)
            {
                float ratio=Mathf.Clamp01(Vector2.Distance(origin,Dummy)/Mathf.Max(1,Vector2.Distance(origin,end)));
                hitAt=Now+1.25f*(.12f+.44f*(1-Mathf.Pow(1-ratio,1/1.7f)))/3;
            }
            Later(hitAt, () =>
            {
                if(form==BladeForm.Flight ? Vector2.Distance(end,Dummy)>HitRadius : !SegmentHit(origin,end,Dummy)) return;
                if (form == BladeForm.Frost)
                {
                    state.TargetSlowUntil = Now + SkillTempo.FromSeconds(skill.duration);
                }
                if (skill.id == "CP15-2" && Now < swordEchoUntil && Vector2.Distance(swordEcho, Dummy) <= range)
                {
                    stage.Relics.ConsumeEcho();
                    visuals.Spawn("PixelFX/SpiritBlade", swordEcho+ActorHeight,Dummy+ActorHeight,128,22,Color.white,Now,.26f,Heading(Dummy-swordEcho),sheetGrid:1);
                    power += 60;
                    swordEchoUntil = 0;
                }
                BladeHit(skill, power, tint, false);
            });
        }

        // Slot zero shares the normal sparring target and its status effects.
        // The two additional stationary opponents only enter the ranged trial.
        private readonly float[] flankHealth = new float[Stances.Length-1];
        private readonly float[] flankFlash = new float[Stances.Length-1];
        private readonly int[] bladeTargets = new int[TrialRelics.Last+1];
        private TrialSkill activeMyriad;
        private int nextLaunch, nextContact, nextEnemy, landed;
        private float totalDamage;

        private float EnemyHealth(int slot) => slot==0 ? state.TargetHealth : flankHealth[slot-1];

        private bool InReach(int slot, TrialSkill skill)
        {
            if(PeakTraining.Battle && slot!=0) return false;
            if(skill.id==CrimsonArts.Ward)
            {
                Vector2 center=crimsonSkill?.id==CrimsonArts.Ward?crimsonCenter:player;
                return EnemyHealth(slot)>0 && CrimsonArts.InZone(skill,WardGround(center),WardGround(formation[slot]),false);
            }
            Vector2 delta=formation[slot]-player;
            float range=Metres(skill.range);
            return (skill.Crimson || delta.x>0) && delta.sqrMagnitude<=range*range && EnemyHealth(slot)>0;
        }

        // Prefer the clicked opponent for the finisher. Without a selection
        // reach the most distant living opponent in the forward half-circle.
        private int PriorityEnemy(TrialSkill skill)
        {
            int best=-1;
            float score=float.NegativeInfinity;
            for(int i=0;i<formation.Length;i++)
            {
                if(!InReach(i,skill)) continue;
                Vector2 foot=formation[i];
                Vector2 body=new(foot.x,Mathf.Clamp(pointer.y,foot.y-20,foot.y+120));
                if(aimManual && (pointer-body).sqrMagnitude<55*55) return i;
                float distance=(foot-player).sqrMagnitude;
                if(distance>score) { score=distance; best=i; }
            }
            return best;
        }

        private void StartMyriad(TrialSkill skill)
        {
            activeMyriad=skill;
            nextLaunch=nextContact=nextEnemy=landed=0;
            totalDamage=0;
            chainText.text="";
        }

        private void LaunchBlade(int index)
        {
            int slot=-1;
            bool final=index==TrialRelics.Last;
            if(final) slot=PriorityEnemy(activeMyriad);
            else
            {
                for(int n=0;n<formation.Length;n++)
                {
                    int candidate=nextEnemy;
                    nextEnemy=(nextEnemy+1)%formation.Length;
                    if(InReach(candidate,activeMyriad)) { slot=candidate; break; }
                }
            }
            bladeTargets[index]=slot;
            Vector2 foot=slot>=0 ? formation[slot] : focus;
            stage.Relics.ReleaseBlade(index,foot+ActorHeight);
            if(final && slot>=0) focus=foot;
        }

        private void StopEmptyVolley()
        {
            // Discard outstanding blades and release movement immediately. The short
            // landing is purely visual and does not change cooldowns or other skills.
            activeMyriad=null;
            castUntil=0;
            stage.Relics.CancelMyriad();
            resonance.Stop();
            EndArt();
            chainText.text=$"{landed}/{nextLaunch} kiếm trúng\nTổng sát thương  {totalDamage:0.##}";
            statusText.text="Không còn mục tiêu trong tầm. Đã thu kiếm.";
        }

        private void TickMyriad()
        {
            if(activeMyriad==null) return;
            int fallback=PriorityEnemy(activeMyriad);
            if(fallback<0)
            {
                StopEmptyVolley();
                return;
            }
            for(int i=nextContact;i<nextLaunch;i++)
            {
                if(bladeTargets[i]>=0 && InReach(bladeTargets[i],activeMyriad))continue;
                bladeTargets[i]=fallback;
                stage.Relics.Redirect(i,formation[fallback]+ActorHeight);
                if(i==TrialRelics.Last)focus=formation[fallback];
            }
            float age=stage.Relics.CastAge;
            int previousLaunch=nextLaunch;
            // Both sequences are monotonic. Merge them chronologically so a
            // low frame rate cannot schedule a new sword at a defeated enemy.
            while(nextContact<=TrialRelics.Last)
            {
                float release=nextLaunch<=TrialRelics.Last ? TrialRelics.Launch(nextLaunch) : float.PositiveInfinity;
                float arrival=TrialRelics.Arrival(nextContact);
                if(Mathf.Min(release,arrival)>age) break;
                if(release<arrival) LaunchBlade(nextLaunch++);
                else
                {
                    // A frame can contain several contacts. Recheck before processing
                    // another one, so a kill never leaves extra swords firing.
                    int slot=bladeTargets[nextContact];
                    if(slot<0 || !InReach(slot,activeMyriad))
                        bladeTargets[nextContact]=PriorityEnemy(activeMyriad);
                    ResolveBlade(nextContact++);
                    if(nextContact<=TrialRelics.Last && PriorityEnemy(activeMyriad)<0)
                    {
                        StopEmptyVolley();
                        return;
                    }
                }
            }
            if(landed==0 && nextLaunch!=previousLaunch)
            {
                chainText.color=TextMain;
                chainText.text=$"Đã phóng {nextLaunch}/{TrialRelics.Count} kiếm";
            }
            if(age<TrialRelics.Finish) return;
            chainText.text=$"{landed:N0}/{nextLaunch:N0} kiếm trúng\nTổng sát thương  {totalDamage:0.##}";
            if(PriorityEnemy(activeMyriad)<0)
            {
                // Keep the impact already fired by the finisher, but unlock controls.
                castUntil=recovery=0;
                statusText.text="Đã hạ các mục tiêu trong tầm. Bấm R để thử lại.";
            }
            activeMyriad=null;
        }

        private void ResolveBlade(int index)
        {
            int slot=bladeTargets[index];
            if(slot<0 || !InReach(slot,activeMyriad)) return;
            bool final=index==TrialRelics.Last;
            if (final || index%9==0)
                visuals.Pixel(TrialRelics.Myriad,formation[slot],Now,final?1.6f:.39f);
            stage.Relics.AimBlade(index,formation[slot]+ActorHeight);
            Vector2 incoming=stage.Relics.ContactDirection(index);
            if(final)
            {
                Vector2 center=formation[slot];
                focus=center;
                visuals.Spawn("PixelFX/MyriadRupture",center,center,715,715,Color.white,Now,.83f,sheetGrid:4);
                visuals.Spawn("PixelFX/Crack",center+ActorHeight,center+ActorHeight,364,364,Color.white,Now,.44f,sheetGrid:4);
                visuals.Spawn("PixelFX/Cinders",center,center+Vector2.up*38,428,220,Gold,Now,.68f,sheetGrid:4);
            }
            bool blocked=slot==0 && targetGuard>0;
            float before=EnemyHealth(slot);
            float power=activeMyriad.power*TrialRelics.PowerShare(index);
            Color tint=blocked || final ? Gold : index<TrialRelics.SilverCount ? Blue : Red;
            if(slot==0) BladeHit(activeMyriad,power,tint,final,!final,index,incoming);
            else
            {
                flankHealth[slot-1]=Mathf.Max(0,before-state.OutgoingDamage(power,Now));
                Impact(slot,incoming,before-flankHealth[slot-1],final,!final,source:activeMyriad.id,beat:index);
            }
            float lost=before-EnemyHealth(slot);
            totalDamage+=lost;
            landed++;
            string amount=blocked?"Hộ thể":$"−{lost:0.000} HP/kiếm";
            chainText.text=$"{landed:N0} trúng  ·  {amount}\nPhóng {nextLaunch:N0}/{TrialRelics.Count}  ·  −{totalDamage:0.##} HP";
            chainText.color=blocked || final ? Gold : TextMain;
            if(!blocked) statusText.text=$"Trúng {landed} kiếm · {totalDamage:0.##} sát thương";
        }

        private void BladeHit(TrialSkill skill, float power, Color tint, bool heavy, bool rapid=false,int beat=0,Vector2? incoming=null)
        {
            if (state.TargetHealth <= 0)
                return;
            if (targetGuard > 0)
            {
                targetGuard = Mathf.Max(0f, targetGuard - TrialState.Power * power / 100f * (skill.id == "CP14-1" ? 1.8f : 1f));
                Impact(0,incoming??swordDirection,0,heavy,rapid,true,targetGuard<=0,source:skill.id,beat:beat);
                string guard = targetGuard > 0 ? $"Hộ thể còn {targetGuard:0}" : "Phá hộ thể";
                if (targetGuard <= 0)
                    guardBrokenUntil = Now + SkillTempo.FromSeconds(7);
                if(rapid && targetGuard>0) return;
                visuals.Number(guard, Dummy + ActorHeight + Vector2.up * 45, Gold, Now);
                statusText.text = guard;
                return;
            }
            if (skill.id == "CP14-2" && guardBrokenUntil > Now)
                state.TargetDefenceUntil = Now + SkillTempo.FromSeconds(skill.duration);
            if (skill.group == "sword")
            {
                if (focusUntil <= Now)
                    swordFocus = 0;
                else if (skill.id != lastSwordHit)
                    swordFocus = Mathf.Min(2, swordFocus + 1);
                focusUntil = Now + SkillTempo.FromSeconds(4);
                lastSwordHit = skill.id;
            }
            Hit(power,tint,physical:true,rapid:rapid,incoming:incoming??swordDirection,
                heavy:heavy||skill.id=="CP15-2",rising:skill.id is "CP03-2" or "CP12-2",source:skill.id,beat:beat);
        }

        private static float Heading(Vector2 direction) => Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    }
}

