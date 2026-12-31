using System.Collections.Generic;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.Player;
using PhamNhanVanDao.SkillTrial;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.World
{
    // Casts never load the story arena or advance a story duel.
    internal sealed partial class SectCombat
    {
        public readonly TrialSkill[] Slots = new TrialSkill[5];
        private readonly Dictionary<string,float> readyAt = new();
        private TrialSkill requested;
        public TrialSkill Skill { get; private set; }
        public bool Casting => Skill != null;
        public bool Myriad => Skill?.id == TrialRelics.Myriad;
        internal bool ScrollCinematic => (Skill?.id==HeavenScroll.Id && Age<Length-.23f)
            || (Skill?.id==CrimsonArts.Prison && Age<CrimsonArts.IntroEnd);
        public readonly MountainForm Mountain = new();
        public bool Manifesting => Mountain.Active;
        public bool PalmStrike => Skill?.id == MountainArt.Id;
        public bool EmptyHands => PalmStrike || Skill?.IsFlame==true || Skill?.id==HeavenScroll.Id || (Manifesting && !Casting);
        public bool FreePractice { get; set; } = true;
        public float Age { get; private set; }
        public float Release { get; private set; }
        public float Arrival { get; private set; }
        public float Length { get; private set; }
        public float CastPhase => Casting ? Clamp01(Age/Length) : 0;
        public Vector2 Start { get; private set; }
        public Vector2 Goal { get; private set; }
        public int CastSerial { get; private set; }
        public int Beat { get; private set; }
        public int Landed { get; private set; }
        public string Message { get; private set; }
        public float MessageUntil { get; private set; }
        public float Quake { get; private set; }
        public string MarkId { get; private set; }
        public float MarkTime { get; private set; }
        public Vector2 MarkPoint { get; private set; }
        public TrialSkill Field { get; private set; }
        public float FieldTime { get; private set; }
        public float Radius { get; private set; }
        public Vector2 FieldPoint { get; private set; }
        public float Barrier { get; private set; }
        public float GuardTime { get; private set; }
        public TrialSkill GuardSource { get; private set; }
        public float EmpowerTime { get; private set; }
        public float HiddenTime { get; private set; }
        public float HasteTime { get; private set; }
        public float CleanTime { get; private set; }
        private float fieldTick, lastDash=-10;
        private int repeated, emperorCursor;
        internal readonly CrimsonArts.WardRush Rush = new();
        internal readonly Vector2[] Exits = new Vector2[TrialRelics.Count];
        internal readonly Post[] Targets = new Post[TrialRelics.Count];
        internal int Launched { get; private set; }
        private readonly System.Random launchRandom = new();
        private const string Pref = "PNVD.Sect.Hotbar.";
        public bool IsDash => Skill?.mode is "Dash" or "DashMark" or "Retreat" or "Intercept";
        // Paired direct strikes share the original skill's power. Existing multi-hit
        // combos, returning relics and the two summoned sword formations keep their own beats.
        private bool Direct => Skill?.IsWeapon==true && Skill.mode is not ("Combo" or "Boomerang") && Skill.id!="CP15-2";
        public float PairGap => Direct && Form.Paired ? .13f : 0;
        public bool HandLaunch => Direct && Form.Ranged;
        public bool Projectile => HandLaunch || Skill?.mode is "Projectile" or "Boomerang" or "SummonAttack" or "DebuffHit";
        public bool SelfCast => Skill?.mode is "Restore" or "Heal" or "Cleanse" or "Shield" or "Guard"
            or "Stealth" or "Enhance" or "Empower" or "SummonShield" or "SummonSwap" or "RecallPet"
            or "ShieldZone" or "RestoreZone" or "Intercept" or "Dash" or "DashMark" or "Retreat" ||
            Skill?.id is "CP10-2" or "CP47-2" or "CP49-2" or "CP42-2" or "CP16-1" or "CP40-1" or "CP07-1";
        // Lotus levitation is part of the pose. Keep the actual hit height for
        // enemy targeting, ground spells and the LAN server's collision checks.
        internal float VisualLift => Skill?.IsLotus==true ? LotusRider.Lift(Age) : Lift;
        public float Lift => Skill?.id==HeavenScroll.Id ? HeavenScroll.Body(Age).Lift :
            Skill?.id==ThanhQuang.EmperorId ? ThanhQuang.EmperorLift(Age) :
            Skill?.id==CrimsonArts.Prison ? BloodStorm.Lift(Age,Skill.contacts[^1]) :
            Myriad ? 1.72f * SmoothStep(0,1,Age/1.07f) *
            (1-SmoothStep(0,1,(Age-TrialRelics.Finish)/.68f)) :
            IsDash ? .37f*Sin(PI*CastPhase) : Skill?.id=="CP15-2" ? .8f*Sin(PI*CastPhase) : 0;
        public float Frame
        {
            get
            {
                if (!Casting) return 0;
                if (Myriad) return Age<1 ? Age*8 : Age<TrialRelics.Finish ? 8 : Lerp(8,15,(Age-TrialRelics.Finish)/.68f);
                if (Skill.id==HeavenScroll.Id) return HeavenScroll.Body(Age).Frame;
                if (Skill.id==ThanhQuang.EmperorId) return ThanhQuang.EmperorFrame(Age);
                if (Skill.Crimson) return CrimsonArts.Frame(Age,Skill.contacts,Length,Skill.id==CrimsonArts.Ward);
                if (Skill.IsFlame) return FlameVfx.CastFrame(Skill,Age);
                if (Skill.mode=="Combo" && Age>=Release && Age<Release+.44f)
                    return 8+3*Sin((Age-Release)*PI/.22f);
                if(Age<Release) return 8*Age/Release;
                float last = Skill.mode=="Combo" ? Release+.44f : Release;
                if(Skill.IsWeapon && !Projectile) last+=.082f+PairGap;
                return Lerp(8,15,InverseLerp(last,Length,Age));
            }
        }
        public float Pose(int axis) => Casting ? SectArts.Motion[Skill.id].Sample(axis,Frame) : 0;
        public float Cooldown(TrialSkill s) => !FreePractice && readyAt.TryGetValue(s.id,out float at) ? Max(0,at-Time.time) : 0;
        public float Cost(TrialSkill s) => s.IsLotus ? SaveGame.Player.QiLimit : s.qi*(1-bag.FocusBonus*.01f);
        internal static bool LotusCharged => SaveGame.Player.qi>=SaveGame.Player.QiLimit;
        internal static int QiPercent => Clamp(FloorToInt(SaveGame.Player.qi*100/SaveGame.Player.QiLimit),0,100);
        internal const string LotusRecovery="Tu luyện [C] hoặc dùng đan để hồi đầy linh lực";

        private SkillPose snapshot;
        private float receivedAt;

        // Remote actors only replay the visual timeline. They never advance local combat or hit posts.
        internal SectCombat()
        {
            Posts = System.Array.Empty<Post>();
            Rush.Reset(-1,Vector2.zero);
        }

        internal SkillPose CaptureSkill()
        {
            if (!Casting && Field == null && MarkId == null && GuardTime <= Time.time && !Manifesting)
            {
                return null;
            }
            var pose = new SkillPose
            {
                id = Skill?.id,
                serial = CastSerial,
                beat = Beat,
                age = Age,
                duration = Length,
                release = Release,
                arrival = Arrival,
                startX = Start.x,
                startY = Start.y,
                goalX = Goal.x,
                goalY = Goal.y,
                field = Field?.id,
                fieldX = FieldPoint.x,
                fieldY = FieldPoint.y,
                radius = Radius,
                mark = MarkId,
                markX = MarkPoint.x,
                markY = MarkPoint.y,
                guard = GuardTime > Time.time ? GuardSource?.id : null,
                guardianAge = Manifesting || PalmStrike ? Mountain.Age : 0,
                guardianLeft = Mountain.Remaining,
                ultimate = Mountain.Ultimate
            };
            if (Skill?.id == CrimsonArts.Ward)
            {
                pose.rushLeg = Rush.Leg;
                pose.rushHit = Rush.Slot >= 0;
                pose.fromX = Rush.From.x;
                pose.fromY = Rush.From.y;
                pose.targetX = Rush.Target.x;
                pose.targetY = Rush.Target.y;
            }
            if (Myriad && Launched > 0)
            {
                pose.firstSword = Max(0, Landed - 1);
                pose.swordTargets = new float[2 * (Launched - pose.firstSword)];
                for (int i = pose.firstSword; i < Launched; i++)
                {
                    Vector2 feet = Targets[i].Feet;
                    int offset = (i - pose.firstSword) * 2;
                    pose.swordTargets[offset] = feet.x;
                    pose.swordTargets[offset + 1] = feet.y;
                }
            }
            return pose;
        }

        private static TrialSkill Lookup(string id) =>
            !string.IsNullOrEmpty(id) && SectArts.ById.TryGetValue(id,out var skill) ? skill : null;

        internal void ShowRemote(SkillPose s, WeaponPose gear, DuelState fight)
        {
            // Dùng kết quả va chạm và chín dị hỏa của người tung chiêu trên máy chủ.
            FireDuel = fight;
            fireSnapshot = Time.time;
            Petals = fight.lotusFires;
            if (s == null)
            {
                Skill = Field = GuardSource = null;
                GuardTime = 0;
                MarkId = null;
                Mountain.Reset();
                snapshot = null;
                return;
            }
            if (s != snapshot)
            {
                snapshot = s;
                receivedAt = Time.unscaledTime;
                Skill = Lookup(s.id);
                Form = WeaponForm.For(gear.weapon);
                Aim = new Vector2(gear.aimX,gear.aimY);
                Start = new Vector2(s.startX,s.startY);
                Goal = new Vector2(s.goalX,s.goalY);
                Release = s.release;
                Arrival = s.arrival;
                Length = s.duration;
                CastSerial = s.serial;
                Beat = s.beat;
                if (Skill?.id == CrimsonArts.Ward)
                    Rush.ShowRemote(Skill,s.rushLeg,s.rushHit,new Vector2(s.fromX,s.fromY),new Vector2(s.targetX,s.targetY),Aim);
                Field = Lookup(s.field);
                FieldPoint = new Vector2(s.fieldX,s.fieldY);
                Radius = s.radius;
                MarkId = Lookup(s.mark)?.id;
                MarkPoint = new Vector2(s.markX,s.markY);
                GuardSource = Lookup(s.guard);
                GuardTime = GuardSource == null ? 0 : float.PositiveInfinity;
                if (s.guardianLeft > 0 || PalmStrike)
                    Mountain.ShowRemote(SectArts.ById[MountainArt.Id],s.guardianAge,s.guardianLeft,s.ultimate);
                else Mountain.Reset();

                Launched = Landed = 0;
                if (Myriad && s.swordTargets != null && s.firstSword >= 0 &&
                    s.firstSword <= Targets.Length - s.swordTargets.Length/2)
                {
                    Landed = s.firstSword;
                    Launched = Landed+s.swordTargets.Length/2;
                    for (int i=Landed;i<Launched;i++)
                    {
                        int offset = (i-Landed)*2;
                        Targets[i] ??= new Post();
                        Targets[i].Place(new Vector2(s.swordTargets[offset],s.swordTargets[offset+1]));
                        Exits[i] = new Vector2(Cos(i*2.4f),Sin(i*2.4f))*(1.72f*Repeat(i*.618f,1));
                    }
                }
            }
            if (Skill?.IsFlame == true && CastSerial > 0 && CastSerial == fight.extinguishedCast)
                Skill = null;
            Age = Min(Length,s.age+SkillTempo.FromSeconds(Min(.12f,Time.unscaledTime-receivedAt)));
            while (Landed < Launched && Age >= TrialRelics.Arrival(Landed)) Landed++;
        }

        private void LoadSkills()
        {
            string[] defaults={"CP11-1","CP12-1","CP13-1","CP15-2","VK01-1"};
            for(int i=0;i<Slots.Length;i++)
                Slots[i]=SectArts.ById.TryGetValue(PlayerPrefs.GetString(Pref+i,""),out var saved)
                    && (!saved.IsLotus || LotusReady) ? saved : SectArts.ById[defaults[i]];
        }

        internal static int Collection=>SaveGame.Player.collectedFires;
        internal static bool LotusReady=>NineLotus.CountOf(Collection)>=NineLotus.Count;
        internal int Petals { get; private set; }

        private void CollectFire(int bits)
        {
            int added=bits & NineLotus.All & ~Collection;
            if(added==0)return;
            int old=NineLotus.CountOf(Collection);
            int previous=NineLotus.Strength(NineLotus.Best(Collection));
            SaveGame.Player.collectedFires|=added;
            SaveGame.Save();
            int count=NineLotus.CountOf(Collection);
            if(old<NineLotus.Count && LotusReady)
                Say("Đủ chín dị hỏa  ·  Mở khóa "+NineLotus.Name+"  [V]",3);
            else if(NineLotus.Strength(NineLotus.Best(Collection))>previous)
                Say("Dị hỏa mới  ·  Kim Liên mạnh hơn  [V]",2.4f);
            else
                Say($"Đã thu thập {count}/15 dị hỏa  ·  "+(LotusReady?"Kim Liên đã mở":$"Còn {9-count} loại để kết sen"),2.2f);
        }

        public void Bind(int slot, TrialSkill skill)
        {
            if(skill.IsLotus && !LotusReady)return;
            int old=System.Array.IndexOf(Slots,skill);
            if(old>=0)
            {
                Slots[old]=Slots[slot];
                PlayerPrefs.SetString(Pref+old,Slots[old].id);
            }
            Slots[slot]=skill;
            PlayerPrefs.SetString(Pref+slot,skill.id);
            PlayerPrefs.Save();
        }

        private int requestedRival=-1;
        internal int PracticeRival { get; private set; }=-1;
        public void Request(TrialSkill skill) => Request(skill,-1);
        internal void Request(TrialSkill skill,int rival)
        {
            requested=skill;
            requestedRival=rival;
        }

        public void Say(string text, float time=1.65f)
        {
            Message=text;
            MessageUntil=Time.time+time;
        }

        internal sealed class LotusField
        {
            internal Vector2 Center;
            internal int Petals, Pulses;
            internal NineLotus.Cast Source;
            internal int Cast=>Source.Serial;
            internal float Seconds;
        }
        private NineLotus.Cast lotusCast;
        private int lastBacklash, lastCounter;
        internal float RecoilUntil {get;private set;}
        internal float CounterUntil {get;private set;}

        internal bool CounterLotus(Realm enemy)
        {
            if(Skill?.IsLotus!=true || !lotusCast.Counters((int)enemy,""))return false;
            ShowCounter();
            return true;
        }
        private void ShowCounter()
        {
            CounterUntil=Time.time+.48f;
            Say("Kim Liên  ·  Hóa giải công pháp đồng cảnh",1.6f);
        }
        private void ShowBacklash()
        {
            RecoilUntil=Time.time+.62f;
            Quake=Max(Quake,.66f);
            Say("Phản phệ  ·  Mất nửa khí huyết hiện tại",2.4f);
        }
        private void Backlash(NineLotus.Cast source,Realm enemy)
        {
            var player=SaveGame.Player;
            if(player.hp<=0 || !source.TakeBacklash((int)enemy))return;
            player.LoseHp(player.hp*.5f);
            ShowBacklash();
            SaveGame.Save();
        }
        // Compare major realms only. A one-realm challenge uses at least
        // the attack factor of the first stage of that realm.
        private static float LotusPower(NineLotus.Cast source,Realm enemy,float power)
        {
            if((int)enemy!=source.Realm+1)return power;
            int level=CultivationPath.Level(enemy,1);
            float factor=1+CultivationPath.AttackBonus(level,enemy)*.01f;
            return power*Max(1,factor/SaveGame.Player.PowerFactor);
        }

        // Independent of the current cast and the spell formation slot. A
        // second practice cast can overlap the first for its last few ticks.
        internal readonly List<LotusField> LotusFields=new(2);
        private void AdvanceLotus(LotusField zone,float dt)
        {
            zone.Seconds+=dt;
            int due=NineLotus.PulseCount(zone.Seconds);
            while(zone.Pulses<due)
            {
                zone.Pulses++;
                for(int i=0;i<Posts.Length;i++)
                {
                    var post=Posts[i];
                    // The server ticks duel players and shared training posts.
                    if(Shared(i) || !InSight(post,zone.Center,NineLotus.FieldRadius))continue;
                    int hp=post.Hp;
                    var enemy=post.Foe?post.Foe.Kind:null;
                    float power=NineLotus.BurnDamage(zone.Petals);
                    if(enemy)power=LotusPower(zone.Source,enemy.realm,power);
                    post.Hit(0,Damage(power,post),Vector2.zero,"Thiêu đốt",NineLotus.Id);
                    if(enemy && post.Hp<hp)Backlash(zone.Source,enemy.realm);
                    if(post.Hp==0 && !post.Foe)
                        post.StandAfter=Max(2,NineLotus.BurnSeconds-zone.Seconds+.32f);
                }
            }
        }

        private void SignalFire(int kind,bool completed=false)
        {
            if(Skill?.IsFlame==true && Network?.Welcome?.skillPvp==true)
                Network.Actions.Enqueue(new PostAction{kind=kind,source=Skill.id,cast=CastSerial,index=-1,x=Goal.x,y=Goal.y,
                    beat=completed && Skill.IsLotus ? Beat : 0});
        }

        private void StopCast()
        {
            if(Skill?.id==HeavenScroll.Id)
                foreach(var post in Posts) post.Seal=default;
            if(Skill?.id==CrimsonArts.Ward) RestoreYardBases();
            SignalFire(PostAction.Quench);
            Skill=requested=null;
            Age=0;
            Quake=0;
        }

        public void ResetPractice()
        {
            Cancel();
            Mountain.Reset();
            LotusFields.Clear();
            Field=null;
            GuardSource=null;
            MarkId=null;
            MarkTime=FieldTime=EmpowerTime=HiddenTime=GuardTime=HasteTime=CleanTime=Barrier=0;
        }

        private int Damage(float power, Post post)
        {
            if(EmpowerTime>Time.time) power*=1.12f;
            if(post.MarkUntil>Time.time) power*=1.18f;
            return Max(1,RoundToInt(power*(1+bag.PowerBonus*.01f)*SaveGame.Player.PowerFactor));
        }

        private bool TickSkills(Vector2 feet, Vector2 input, float dt, Keyboard keys)
        {
            for(int i=LotusFields.Count-1;i>=0;i--)
            {
                var zone=LotusFields[i];
                AdvanceLotus(zone,dt);
                if(zone.Seconds>=NineLotus.BurnSeconds)LotusFields.RemoveAt(i);
            }
            Quake=MoveTowards(Quake,0,dt*4);
            if(GuardTime<=Time.time) { Barrier=0; GuardSource=null; }
            if(MarkTime<=Time.time) MarkId=null;
            if(FieldTime<=Time.time) Field=null;
            if(Field!=null && Time.time>=fieldTick) PulseField(feet);

            if(keys!=null)
                for(int i=0;i<Slots.Length;i++)
                    if(keys[(Key)((int)Key.Digit1+i)].wasPressedThisFrame)
                        Request(Slots[i]);

            if (Casting)
            {
                if (keys?.escapeKey.wasPressedThisFrame==true){ StopCast(); return true; }
                float before=Age;
                Age=Min(Age+SkillTempo.FromSeconds(dt),Length);
                Chase(feet,before);
                if(Myriad) AdvanceMyriad(feet);
                else if(Skill.id==HeavenScroll.Id) AdvanceScroll();
                else if(Skill.Crimson) AdvanceCrimson(feet);
                else if(Skill.IsFlame)
                {
                    if(before<Release && Age>=Release && Skill.Grade>=3)Quake=Max(Skill.IsLotus?.72f:.54f,Quake);
                    AdvanceFlame(before);
                }
                else
                {
                    if(IsDash) Dash(feet,before);
                    if(Skill.id==EmperorDamage.Id) AdvanceEmperor(feet);
                    if(before<Arrival && Age>=Arrival) Resolve(feet);
                    if(PairGap>0 && before<Arrival+PairGap && Age>=Arrival+PairGap)
                    {
                        repeated=1;
                        Resolve(feet);
                    }
                    if(Skill.mode=="Combo")
                        while(repeated<2 && Age>=Arrival+.22f*(repeated+1))
                        {
                            repeated++;
                            Resolve(feet);
                        }
                    if(Skill.mode=="Boomerang" && before<Arrival+.28f && Age>=Arrival+.28f)
                    {
                        repeated=1;
                        Resolve(feet);
                    }
                }
                if(Casting && Age>=Length)
                {
                    if(Skill.id==CrimsonArts.Ward) RestoreYardBases();
                    if(Skill.IsLotus && Beat==NineLotus.Contacts.Length && NineLotus.Strength(Petals)>0)
                    {
                        if(!LotusCharged && RecoilUntil<=Time.time)Say(LotusRecovery,3.2f);
                        var zone=new LotusField{Center=Goal,Petals=Petals,Source=lotusCast};
                        AdvanceLotus(zone,Max(0,dt-SkillTempo.ToSeconds(Length-before)));
                        if(zone.Seconds<NineLotus.BurnSeconds)LotusFields.Add(zone);
                    }
                    SignalFire(PostAction.Quench,true);
                    Skill=null;
                }
                return true;
            }
            if(requested==null || remaining>0) return false;
            var next=requested;
            requested=null;
            Begin(next, feet, input,false,requestedRival);
            requestedRival=-1;
            return true;
        }

        private readonly List<Post> opponents = new();
        private readonly List<Post> rushTargets = new();
        private int fieldCast, fieldBeat;

        internal IReadOnlyList<Post> Rivals => opponents;
        internal DuelState FireDuel { get; private set; }
        private float fireSnapshot;
        internal float ClashAge=>FireDuel.clashAge+(Time.time-fireSnapshot)*FlameGrade.Tempo;
        private void SyncOpponents(OnlineLink.Reply world)
        {
            CollectFire(world.fight.learnedFires);
            if(world.fight.clashId!=0 && world.fight.clashId!=FireDuel.clashId)
            {
                Quake=Max(Quake,.23f);
                if(world.fight.activeFire==world.fight.clashWinner)
                    Say("Đã thiêu rụi dị hỏa đối phương");
            }
            if(world.fight.lotusBacklash>lastBacklash){lastBacklash=world.fight.lotusBacklash;ShowBacklash();}
            if(world.fight.lotusCounter>lastCounter){lastCounter=world.fight.lotusCounter;ShowCounter();}
            FireDuel=world.fight;
            fireSnapshot=Time.time;
            if(Skill?.IsFlame==true && world.fight.extinguishedCast==CastSerial && CastSerial>0)
            {
                Say(FireDuel.Mutual?"Đồng giai  ·  Hai ngọn lửa đã triệt tiêu":Skill.realm+" đã bị dị hỏa bậc cao thiêu rụi");
                StopCast();
                Quake=FireDuel.Mutual?.62f:.26f;
            }
            foreach (var opponent in opponents) opponent.Hide();
            if (world.fight.arena != 0 && world.fight.down == 0 && world.players != null)
                foreach (var actor in world.players)
                {
                    if (actor.fight.arena != world.fight.arena || actor.fight.down > 0) continue;
                    var opponent = opponents.Find(p => p.Opponent == actor.name);
                    if (opponent == null) opponents.Add(opponent = new Post());
                    opponent.Follow(actor);
                }
            opponents.RemoveAll(p => !p.Placed);
        }

        private IEnumerable<Post> SkillTargets()
        {
            foreach (var opponent in opponents) yield return opponent;
            foreach (var post in Posts) yield return post;
        }

        private bool InSight(Post post, Vector2 from, float range) =>
            post.Placed && post.Hp>0 && (post.Feet-from).sqrMagnitude<=(range+post.Girth)*(range+post.Girth) &&
            Clear(from,post.Feet-from,.045f,forAttack:true);

        private Post FindTarget(Vector2 feet, float range, Vector2 input, int ordinal=-1,bool preferAir=false)
        {
            Post best=null;
            float score=float.PositiveInfinity;
            int count=0;
            foreach(var post in SkillTargets())
            {
                if(!InSight(post,feet,range)) continue;
                Vector2 d=post.Feet-feet;
                if(input.sqrMagnitude>.01f && Vector2.Dot(input.normalized,d.normalized)<.4f) continue;
                if(ordinal>=0){count++; continue;}
                // Ưu tiên người cùng sân trong hướng ngắm, vẫn có thể nhắm bia theo hướng khác.
                if (best?.Opponent != null && post.Opponent == null) break;
                float value=d.sqrMagnitude;
                if(preferAir && post.AirHeight+post.LaunchHeight>.1f) value-=range*range+1;
                if(value<score){ score=value; best=post; }
            }
            if(ordinal<0 || count==0) return best;
            ordinal%=count;
            foreach(var post in SkillTargets())
                if(InSight(post,feet,range) && ordinal--==0) return post;
            return null;
        }

        private void Begin(TrialSkill chosen, Vector2 feet, Vector2 input, bool basicPalm=false,int rival=-1)
        {
            if(chosen.IsLotus && !LotusReady)
            {
                Say("Cần thu thập 9 dị hỏa khác nhau để kết sen");
                return;
            }
            Petals=chosen.IsLotus?NineLotus.Best(Collection):0;
            bool palm=chosen.id==MountainArt.Id && Manifesting;
            if(!palm && Cooldown(chosen)>0){ Say("Đang hồi  ·  "+CeilToInt(Cooldown(chosen))+" giây"); return; }
            bool scripture=chosen.id==HeavenScroll.Id;
            bool opened=scripture && Field?.id==HeavenScroll.Opener && FieldTime>Time.time;
            if(scripture && !opened && !FreePractice)
            {
                Say("Hãy dùng Khai Môn Hộ Trận trước.");
                return;
            }
            if(opened && ((FieldPoint-feet).sqrMagnitude>chosen.range*chosen.range ||
                !Clear(feet,FieldPoint-feet,.045f,forAttack:true)))
            {
                Say($"Hãy đến gần tâm trận trong {chosen.range} m và tránh vật cản.");
                return;
            }
            bool preferAir=(scripture && !opened) || chosen.id==HeavenScroll.Opener;
            var target=FindTarget(feet,chosen.range,input,preferAir:preferAir);
            if((chosen.id==TrialRelics.Myriad || chosen.id==MountainArt.Id || chosen.Crimson || scripture) && target==null)
                target=FindTarget(feet,chosen.range,Vector2.zero,preferAir:preferAir);
            if(chosen.Crimson && chosen.id!=CrimsonArts.Ward && target==null)
            {
                Say($"Cần mục tiêu trong {chosen.range} m  ·  Shift + T đặt bia bền");
                return;
            }
            if(chosen.id==TrialRelics.Myriad && target==null)
            {
                Say("Cần mục tiêu trong 10 m  ·  Shift + T đặt bia bền");
                return;
            }
            if(chosen.IsLotus)
            {
                // A real release always drains the full bar. Only the book preview is free.
                if(!SaveGame.Player.TrySpendLotus()){Say(LotusRecovery,3.2f);return;}
                if(!FreePractice)readyAt[chosen.id]=Time.time+chosen.cd;
                SaveGame.Save();
            }
            else if(!FreePractice && !palm)
            {
                if(!SaveGame.Player.TrySpendQi(Cost(chosen))){Say("Không đủ linh lực");return;}
                readyAt[chosen.id]=Time.time+chosen.cd;
            }
            if(chosen.id==MountainArt.Id)
            {
                if(!palm)
                {
                    queued=false;
                    nextUntil=0;
                    Mountain.Summon(chosen);
                    return;
                }
                if(!Mountain.BeginPalm(!basicPalm)) return;
            }
            PracticeRival=chosen.IsFlame && FreePractice && Network==null && target!=null &&
                !target.Foe && target.Opponent==null && rival is >=0 and <15 ? rival : -1;
            Skill=chosen;
            CastSerial++;
            if(chosen.IsLotus)lotusCast=new NineLotus.Cast((int)SaveGame.Player.realm,CastSerial);
            Aim=opened ? (FieldPoint-feet).normalized : target!=null ? (target.Feet-feet).normalized :
                input.sqrMagnitude>.01f ? input.normalized : look.Heading;
            if(Aim.sqrMagnitude<.5f) Aim=Vector2.right;
            look.Face(Aim);
            queued=false;
            nextUntil=0;
            Start=feet;
            Goal=SelfCast ? feet : opened ? FieldPoint : target!=null ? target.Feet :
                FreePoint(feet,Aim,scripture?3.3f:palm?3.6f:chosen.range);
            if(chosen.mode=="Recall" && MarkId!=null) Goal=MarkPoint;
            if(opened) { Field=null; FieldTime=0; }
            else if(!scripture && (chosen.mode=="Detonate" || chosen.mode=="Enlarge") && Field!=null) Goal=FieldPoint;
            if(IsDash)
            {
                Goal=FreePoint(feet,Skill.mode=="Retreat"?-Aim:Aim,chosen.range);
                if(chosen.id=="CP15-1") Mark(feet,4);
            }
            Age=0;
            Beat=Landed=Launched=repeated=emperorCursor=0;
            Lock(target);
            if(scripture || chosen.Crimson || chosen.IsFlame)
            {
                if(scripture) TrackBindings();
                if(chosen.Crimson) Targets[0]=target;
                if(chosen.id==CrimsonArts.Ward)
                {
                    Goal=Start;
                    rushTargets.Clear();
                    rushTargets.AddRange(SkillTargets());
                    Rush.Reset(rushTargets.IndexOf(target),Start);
                    BypassYardBases(chosen.radius);
                }
                Arrival=chosen.contacts[0];
                Release=chosen.IsFlame ? Arrival-FlameVfx.FlightTime : Arrival;
                if(chosen.IsFlame)SignalFire(PostAction.Ignite);
                Length=chosen.span;
                armedUntil=Time.time+SkillTempo.ToSeconds(Length)+4;
                Say(chosen.IsLotus?"Cửu Hỏa Kim Liên  ·  Đã rút cạn linh lực":chosen.name,Min(Length,2.5f));
                return;
            }
            Release=chosen.id switch
            {
                MountainArt.Id=>Mountain.Lead,
                "CP15-2"=>1.14f, "CP13-1"=>.21f, "CP14-1"=>.46f, "CP11-2"=>.37f,
                "CP43-2"=>ThanhQuang.SealIgnition, ThanhQuang.EmperorId=>ThanhQuang.EmperorFall,
                "CP06-2"=>.19f, "CP39-1"=>.18f, TrialRelics.Myriad=>1.47f,
                _=>IsDash ? .16f:Clamp(SectArts.Clips[chosen.id].duration*.22f,.21f,.53f)
            };
            if(!Myriad && chosen.IsWeapon) Release*=Form.Speed;
            Arrival=Release+(Projectile ? Clamp((Goal-Start).magnitude/14f,.14f,.65f) : 0);
            Length=palm ? Mountain.Length : Myriad ? TrialRelics.LandedAt : Arrival + PairGap + (chosen.mode=="Combo" ? .77f :
                chosen.mode=="Boomerang" ? .59f : IsDash ? .24f : Clamp(SectArts.Clips[chosen.id].duration*.42f,.37f,.88f));
            Length=Max(Length,Arrival+ThanhQuang.RuneRecovery(chosen.id));
            armedUntil=Time.time+SkillTempo.ToSeconds(Length)+4;
            Say(palm ? Mountain.AttackName : chosen.name,Min(Length+1,2.5f));
        }

        private Vector2? RushTarget(int i) => InSight(rushTargets[i],Start,Skill.radius) ? rushTargets[i].Feet : null;

        // Only the small training-post feet can be crossed. Keep walls and
        // all other scenery solid, including between physics steps.
        private readonly List<Collider2D> bypassedBases=new();
        private void BypassYardBases(float radius)
        {
            var player=view.GetComponent<BoxCollider2D>();
            foreach(var edge in yardBases)
            {
                if(!edge || ((Vector2)edge.bounds.center-Start).sqrMagnitude>(radius+.7f)*(radius+.7f) ||
                   Physics2D.GetIgnoreCollision(player,edge)) continue;
                Physics2D.IgnoreCollision(player,edge,true);
                bypassedBases.Add(edge);
            }
        }

        private void RestoreYardBases()
        {
            if(bypassedBases.Count==0) return;
            var player=view.GetComponent<BoxCollider2D>();
            // Escape may be pressed in the exact frame the two bodies overlap.
            foreach(var edge in bypassedBases)
                if(edge && player.bounds.Intersects(edge.bounds))
                {
                    MoveHero(view.transform.position,Start);
                    break;
                }
            foreach(var edge in bypassedBases)
                if(edge) Physics2D.IgnoreCollision(player,edge,false);
            bypassedBases.Clear();
        }

        private bool RushClear(Vector2 from,Vector2 to) =>
            Clear(from,to-from,.27f,forAttack:true);

        private Vector2 AdvanceRush(Vector2 feet)
        {
            if(Rush.Ready(Skill,Beat,Age))
            {
                if(Beat>0) MoveHero(feet,Rush.To);
                feet=view.transform.position;
                Rush.Plan(Skill,Beat,Start,feet,rushTargets.Count,RushTarget,RushClear);
            }
            // Stop at the contact instant before advancing the remainder of this frame.
            float at=Beat<Skill.contacts.Length ? Min(Age,Skill.contacts[Beat]) : Age;
            MoveHero(feet,Rush.At(at));
            feet=view.transform.position;
            if(Rush.Slot>=0)
            {
                Aim=Rush.Direction;
                look.Face(Aim);
            }
            return feet;
        }

        private void AdvanceCrimson(Vector2 feet)
        {
            bool rush=Skill.id==CrimsonArts.Ward;
            while(true)
            {
                // Evaluate the position before each hit, including a frame
                // crossing multiple contacts and the final return journey.
                if(rush) feet=AdvanceRush(feet);
                if(Beat>=Skill.contacts.Length || Age<Skill.contacts[Beat]) break;
                int i=Beat++;
                bool final=Beat==Skill.contacts.Length;
                if(final && Skill.id is CrimsonArts.Triad or CrimsonArts.Prison)
                    Quake=CrimsonArts.Shake(Skill,true);
                foreach(var post in SkillTargets())
                {
                    if(rush && !final && (Rush.Slot<0 || !Rush.Reached(rushTargets.IndexOf(post),feet,post.Feet,
                        post.Opponent==null ? .05f : .35f))) continue;
                    if(!CrimsonArts.InZone(Skill,Goal,post.Feet,post==Targets[0]) ||
                       !InSight(post,rush?Start:feet,Skill.range+Skill.radius)) continue;
                    if(rush && !final && !Clear(feet,post.Feet-feet,.045f,forAttack:true)) continue;
                    bool pierce=Time.time<post.BrokenUntil;
                    bool fracture=Skill.id==CrimsonArts.Fang && final;
                    bool cage=Skill.id==CrimsonArts.Prison && !final && i>=BloodStorm.RainBeats;
                    var delta=post.Feet-(cage || final && CrimsonArts.RadialFinish(Skill)?Goal:feet);
                    var dir=(rush && !final) || delta.sqrMagnitude<.001f ? Aim : delta.normalized;
                    int total=Damage(Skill.power*(pierce?CrimsonArts.PierceBonus:1f),post);
                    SkillHit(post,i,CrimsonArts.Portion(Skill.id,Skill.contacts.Length,i,total),dir,
                        fracture ? "Phá giáp" : pierce ? "Xuyên giáp" : Skill.name,Skill.id,i);
                    if(post.Hp==0) post.StandAfter=Max(2f,SkillTempo.ToSeconds(Length-Age)+.32f);
                    if(fracture) post.BrokenUntil=Time.time+Skill.duration;
                    Landed++;
                    Quake=CrimsonArts.Shake(Skill,final);
                }
            }
        }

        private Vector2 FreePoint(Vector2 from,Vector2 dir,float distance)
        {
            int count=Physics2D.CircleCast(from,.27f,dir,solid,hits,distance);
            for(int i=0;i<count;i++)
            {
                if(Skill?.id==CrimsonArts.Ward && yardBases.Contains(hits[i].collider)) continue;
                if(!hits[i].transform.IsChildOf(view.transform)) distance=Min(distance,Max(0,hits[i].distance-.04f));
            }
            return from+dir*distance;
        }

        // Moving over a floor never skips a wall or calls TeleportTo (which resets the cast).
        private void Dash(Vector2 feet,float previous)
        {
            if(previous>=Arrival+.12f) return;
            var next=Vector2.Lerp(Start,Goal,SmoothStep(0,1,Age/(Arrival+.12f)));
            MoveHero(feet,next);
        }

        private void MoveHero(Vector2 from, Vector2 to)
        {
            var delta=to-from;
            if(delta.sqrMagnitude<.00001f) return;
            Vector2 next=FreePoint(from,delta.normalized,delta.magnitude);
            var rigid=view.GetComponent<Rigidbody2D>();
            rigid.position=next;
            view.transform.position=new Vector3(next.x,next.y,view.transform.position.z);
        }

        private void Mark(Vector2 at,float seconds)
        {
            MarkPoint=at; MarkId=Skill.id; MarkTime=Time.time+seconds;
        }

        private void Ward(float value,float until,TrialSkill source)
        {
            if(until>=GuardTime) GuardSource=source;
            GuardTime=Max(GuardTime,until);
            Barrier=Max(Barrier,value);
        }

        private void Restore(float amount,bool health)
        {
            var p=SaveGame.Player;
            if(!FreePractice)
            {
                if(health) p.hp=Min(p.HpLimit,p.hp+amount);
                else p.qi=Min(p.QiLimit,p.qi+amount);
            }
            Say((FreePractice?"Thử hồi ":"Hồi ")+amount+(health?" khí huyết":" linh lực"));
        }

        private void Resolve(Vector2 feet)
        {
            var s=Skill;
            Beat++;
            float until=Time.time+Max(1,s.duration);
            switch(s.mode)
            {
                case "Dash": case "DashMark": case "Retreat": case "Intercept":
                    lastDash=Time.time;
                    if(s.mode=="Intercept") Ward(10,until,s);
                    if(s.mode=="Retreat") HasteTime=until;
                    break;
                case "Shadow": case "Mark":
                    Mark(Goal,s.duration);
                    foreach(var p in SkillTargets()) if(InSight(p,feet,s.range)) p.MarkUntil=until;
                    break;
                case "Recall":
                    if(MarkId==null || Vector2.Distance(feet,MarkPoint)>s.range) Say("Hãy đặt mốc gần trước khi hồi vị");
                    else
                    {
                        MoveHero(feet,MarkPoint);
                        MarkId=null; MarkTime=0;
                        if(s.id=="CP40-2") Mark(feet,3);
                    }
                    break;
                case "Heal": Restore(Max(8,s.health),true); break;
                case "Restore": Restore(s.power>0?s.power:s.id=="CP09-1"?14:10,false);break;
                case "Cleanse": CleanTime=until;Say("Tịnh hóa  ·  hộ mạch "+s.duration+" giây");break;
                case "Shield": case "Guard": case "SummonShield":
                    Ward(Max(8,s.health),until,s); break;
                case "Empower": case "Enhance": case "SummonSwap": EmpowerTime=until;break;
                case "Stealth": HiddenTime=until; break;
                case "RecallPet": HasteTime=until; Ward(8,until,s);break;
                case "HealZone": case "DamageZone": case "ShieldZone": case "GuardZone":
                case "SlowZone": case "RestoreZone": case "Field":
                    fieldCast=CastSerial; fieldBeat=-1;
                    Field=s; FieldPoint=Goal; FieldTime=until; Radius=s.radius; PulseField(feet); break;
                case "Enlarge":
                    if(Field!=null){ Radius+=.75f; FieldTime+=2; PulseField(feet); }
                    else Say("Cần đặt trận trước khi mở rộng");
                    break;
                case "Detonate":
                    if(Field!=null)
                    {
                        StrikeArea(s,FieldPoint,Max(s.radius,Radius),s.power,feet);
                        Field=null;FieldTime=0;
                    }
                    else Say("Cần đặt trận hoặc pháp khí trước");
                    break;
                case "Scout": case "Taunt": case "Tame": case "Purge": case "Debuff":
                    foreach(var post in SkillTargets())
                    {
                        if(!InSight(post,feet,s.range)) continue;
                        if(s.mode is "Tame" or "Taunt") post.WeakenUntil=until;
                        else post.MarkUntil=until;
                    }
                    break;
                case "Area": case "SummonBurst":
                    if(PalmStrike)
                    {
                        StrikeArea(s,Goal,Mountain.Radius,Mountain.Power,feet);
                        Quake=Mountain.Ultimate?1.9f:.66f;
                        break;
                    }
                    StrikeArea(s,Goal,SelfCast?s.range:s.radius,s.power,feet);
                    if(s.health>0) Ward(s.health,until,s);
                    break;
                default:
                    foreach(var post in SkillTargets())
                    {
                        if(!InSight(post,feet,s.range+.1f)) continue;
                        Vector2 delta=post.Feet-feet;
                        if(s.mode is "Cone" or "Combo" or "FocusCone" or "Counter" or "Assassin")
                        {
                            if(Vector2.Dot(delta.normalized,Aim)<.45f && !post.Hugging(delta.magnitude)) continue;
                        }
                        else if(Vector2.Distance(post.Feet,Goal)>.68f+post.Girth) continue;
                        float power=s.power;
                        if(s.mode=="Counter" && (Time.time<GuardTime || Time.time-lastDash<=2)) power=s.bonusPower;
                        if(s.mode=="Assassin" && Time.time<HiddenTime) power=s.bonusPower;
                        if(s.mode=="MarkBurst" && Time.time<post.MarkUntil) { power*=1.5f;post.MarkUntil=0; }
                        if(s.id=="CP28-2") power=65;
                        if(s.id=="CP12-2") post.SlowUntil=until;
                        if(s.mode=="DebuffHit") post.WeakenUntil=until;
                        StrikePost(post,s,power,feet);
                    }
                    break;
            }
        }

        private void AdvanceFlame(float before)
        {
            float distance=Vector2.Distance(Goal,Start);
            if(PracticeRival>=0)
            {
                float meet=FlameFlight.Meeting(distance,Skill.FireCode,PracticeRival+1,out _);
                int result=FlameGrade.Clash(Skill.FireCode,PracticeRival+1);
                if(before<meet && Age>=meet)
                {
                    Quake=Max(result==0?.62f:.26f,Quake);
                    Say(result==0?"Đồng giai  ·  Hai ngọn lửa đã triệt tiêu":result>0?"Đã thiêu rụi dị hỏa đối phương":"Dị hỏa bị thiêu rụi giữa đường");
                }
                if(Age>=meet && result==0)
                {
                    Length=Min(Length,meet+.63f);
                    return;
                }
                // The post's countershot is visual only. Keep rendering its
                // arrival after our shot has died, without triggering any waves.
                if(Age>=meet && result<0)
                {
                    if(before<Arrival && Age>=Arrival)Quake=Max(.51f,Quake);
                    Length=Min(Length,Arrival+.8f);
                    return;
                }
            }
            // A late frame can cross several contacts. Overlapping paths in the
            // same contact (e.g. the centre of a star) hit a given enemy once.
            while(Beat<Skill.contacts.Length && Age>=Skill.contacts[Beat])
            {
                var wave=Skill.waves[Beat];
                if(Skill.IsLotus && Beat<=2)Quake=Max(Quake,Beat==1?1.42f:Beat==2?.87f:.39f);
                foreach(var post in SkillTargets())
                {
                    var p=post.Feet-Start;
                    if(!wave.Hits(distance,Vector2.Dot(p,Aim),p.y*Aim.x-p.x*Aim.y,post.Girth) ||
                       !InSight(post,Start,Skill.range+Skill.radius)) continue;
                    // Residual flames on practice posts are only a visual marker.
                    if(!Skill.IsLotus && post.Opponent==null && !Shared(System.Array.IndexOf(Posts,post)))post.SetFire(Skill.FireCode);
                    float impact=Beat==0 || Beat==Skill.contacts.Length-1 ? 1f:.34f;
                    if(!Skill.IsLotus)Quake=Max(Quake,impact*(.12f+.24f*Skill.Grade));
                    float power=Skill.IsLotus?NineLotus.Damage(Petals,Beat):Skill.power;
                    var enemy=Skill.IsLotus && post.Foe?post.Foe.Kind:null;
                    if(enemy)power=LotusPower(lotusCast,enemy.realm,power);
                    int hp=post.Hp;
                    int reaction=Skill.IsLotus?NineLotus.Reaction(Beat):Beat==Skill.contacts.Length-1?2:Beat%2;
                    bool burning=Skill.IsLotus && Beat>=3;
                    Vector2 direction=burning?Vector2.zero:p.sqrMagnitude>.001f?p.normalized:Aim;
                    SkillHit(post,reaction,Damage(power,post),direction,burning?"Thiêu đốt":Skill.name,Skill.id,Beat);
                    if(enemy && post.Hp<hp)Backlash(lotusCast,enemy.realm);
                    if(!Skill.IsLotus && post.Opponent==null && post.Hp<hp)
                        CollectFire(1<<Skill.fire);
                    Landed++;
                    if(post.Hp==0 && !post.Foe)
                        post.StandAfter=Max(2,SkillTempo.ToSeconds(Length-Age)+.32f);
                }
                Beat++;
            }
        }

        private void AdvanceEmperor(Vector2 feet)
        {
            while(EmperorDamage.TryNext(Age,ref emperorCursor,out var contact))
            {
                int beat=emperorCursor-1;
                var point=Goal+new Vector2(contact.X,contact.Y);
                float power=EmperorDamage.PowerAt(Skill.power,beat);
                foreach(var post in SkillTargets())
                {
                    if(!InSight(post,point,contact.Radius)) continue;
                    SkillHit(post,2,Damage(power,post),(post.Feet-feet).normalized,
                        contact.Blade<0 ? "Long tức" : "Mưa kiếm",Skill.id,beat);
                    if(post.Hp==0 && !post.Foe)
                        post.StandAfter=Max(2,SkillTempo.ToSeconds(Length-Age)+.32f);
                    Landed++;
                }
            }
        }

        private void StrikeArea(TrialSkill s,Vector2 center,float radius,float power,Vector2 feet)
        {
            foreach(var p in SkillTargets())
                if(InSight(p,center,radius)) StrikePost(p,s,power,feet);
        }

        private void StrikePost(Post post,TrialSkill s,float power,Vector2 feet)
        {
            Vector2 delta=post.Feet-Goal;
            Vector2 dir=s.id==MountainArt.Id && delta.sqrMagnitude>.01f ? delta.normalized : (post.Feet-feet).normalized;
            int amount=power>0?Damage(power,post):0;
            if(PairGap>0 && s==Skill) amount=(amount+(repeated==0?1:0))/2;
            bool emperor=s.id==EmperorDamage.Id && s==Field;
            int motionBeat=emperor ? Min(fieldBeat,1) : repeated;
            int networkBeat=emperor ? EmperorDamage.Slam+fieldBeat : s==Field ? fieldBeat : repeated;
            string caption=emperor && fieldBeat>0 ? "Trùng Văn Áp Chế" :
                s.id==MountainArt.Id ? Mountain.AttackName : s.name;
            SkillHit(post,Clamp(motionBeat,0,2),amount,dir,caption,s.id,networkBeat,power>s.power);
            if(amount>0) Landed++;
            if(power>=160) Quake=.45f;
        }

        private bool InsideSeal(Post post) => InSight(post,Goal,Skill.radius) &&
            InSight(post,Start,Skill.range+Skill.radius);

        private void TrackBindings()
        {
            if(Age>=HeavenScroll.Impact) return;
            foreach(var post in Posts)
            {
                if(!post.Placed || post.Hp<=0) continue;
                float height=post.AirHeight+post.LaunchHeight;
                if(!post.Seal.Held && height>.1f && InsideSeal(post))
                    post.Seal.Catch(Age,height);
                post.Seal.Track(Age);
            }
        }

        private void AdvanceScroll()
        {
            TrackBindings();
            while(Beat<Skill.contacts.Length && Age>=Skill.contacts[Beat])
            {
                int i=Beat++;
                Quake=HeavenScroll.Shock(i);
                foreach(var post in SkillTargets())
                {
                    if(!post.Placed || post.Hp<=0 || (!post.Seal.Held && !InsideSeal(post))) continue;
                    var delta=post.Feet-Goal;
                    if(post.Opponent==null)
                    {
                        if(i==1) post.Seal.Catch(Skill.contacts[i],post.AirHeight);
                        if(i==2) post.Slam();
                    }
                    SkillHit(post,i,Damage(HeavenScroll.Power(Skill,i),post),delta.sqrMagnitude>.001f ? delta.normalized : Aim,
                        Skill.name,Skill.id,i);
                    if(post.Hp==0) post.StandAfter=Max(2,SkillTempo.ToSeconds(Length-Age)+.32f);
                    Landed++;
                }
            }
        }

        private void PulseField(Vector2 feet)
        {
            fieldBeat++;
            fieldTick=Time.time+1;
            bool inside=Vector2.Distance(FieldPoint,feet)<=Radius;
            switch(Field.mode)
            {
                case "DamageZone":
                    float power=Field.id==EmperorDamage.Id
                        ? EmperorDamage.PowerAt(Field.power,EmperorDamage.Slam+fieldBeat) : Field.power;
                    StrikeArea(Field,FieldPoint,Radius,power,feet);
                    break;
                case "HealZone": if(inside) Restore(Field.health,true); break;
                case "ShieldZone": case "GuardZone": if(inside) Ward(Max(7,Field.health),FieldTime,Field);break;
                case "RestoreZone": if(inside) Restore(6,false);break;
                case "SlowZone":
                    foreach(var p in SkillTargets())
                        if(InSight(p,FieldPoint,Radius)) {
                            if(p.SlowUntil<=Time.time && Field.power>0) StrikePost(p,Field,Field.power,feet);
                            p.SlowUntil=FieldTime;
                        }
                    break;
            }
        }

        private void AdvanceMyriad(Vector2 feet)
        {
            if(Landed==TrialRelics.Count) return;
            var best=FindTarget(feet,Skill.range,Vector2.zero);
            if(best==null){ Say("Hết mục tiêu  ·  "+Landed+" kiếm trúng"); StopCast(); armedUntil=Time.time+.45f; return; }
            while(Launched<TrialRelics.Count && Age>=TrialRelics.Launch(Launched))
            {
                int i=Launched++;
                Targets[i]=FindTarget(feet,Skill.range,Vector2.zero,i)??best;
                float a=(float)launchRandom.NextDouble()*2*PI;
                Exits[i]=new Vector2(Cos(a),Sin(a))*(1.72f*Sqrt((float)launchRandom.NextDouble()));
            }
            for(int i=Landed;i<Launched;i++)
            {
                if(!Targets[i].Placed || Targets[i].Hp<=0) Targets[i]=best;
                if(Age<TrialRelics.Arrival(i)) continue;
                var target=Targets[i];
                bool final=i==TrialRelics.Last;
                int amount=Damage(Skill.power*TrialRelics.PowerShare(i),target);
                SkillHit(target,final?2:i%2,amount,(target.Feet-feet).normalized,Skill.name,Skill.id,i);
                Landed++; Beat++;
                if(final) Quake=1;
                if(target.Hp<=0 && !final)
                {
                    best=FindTarget(feet,Skill.range,Vector2.zero);
                    if(best==null){ Say("Hết mục tiêu  ·  "+Landed+" kiếm trúng"); StopCast();armedUntil=Time.time+.45f;return; }
                }
            }
        }
    }
}
