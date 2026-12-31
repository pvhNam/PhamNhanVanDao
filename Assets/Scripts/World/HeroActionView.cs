using PhamNhanVanDao.Core;
using PhamNhanVanDao.Player;
using PhamNhanVanDao.SkillTrial;
using UnityEngine;

namespace PhamNhanVanDao.World
{
    // All props are reused. World coordinates here are already projected by TongMonView.
    internal sealed partial class HeroActionView : System.IDisposable
    {
        private readonly Transform parent;
        private readonly HeroActions state;
        internal WeaponPose Pose { get; private set; }
        private readonly Transform board;
        private readonly SpriteRenderer wake, shine, pulse, flare, glint;
        private readonly SpriteRenderer[] edge = new SpriteRenderer[12];
        private readonly SectCombatView practice;
        private SectSkillView remoteArts;
        private readonly Mesh[] models = new Mesh[HeroBag.Models.Length];
        private readonly Material[] surfaces = new Material[HeroBag.Models.Length];
        private int equipped = -1, heldItem = -1;
        private WeaponLook weapon;
        private Color energy;

        public HeroActionView(Transform owner, HeroActions actions = null)
        {
            parent = owner;
            state = actions;
            board = Sword("Ngự kiếm");
            wake = Light("Vệt gió");
            shine = Light("Kiếm khí");
            flare = Light("Ánh kiếm");
            glint = Light("Tinh quang");
            pulse = Light("Tiếp đất");
            pulse.sprite = AmbienceSprites.Ripple;
            for (int i = 0; i < edge.Length; i++) edge[i] = Light("Vệt mũi kiếm");
            if (actions != null)
            {
                practice = new SectCombatView(owner, actions.Combat.Posts);
                arts = new SectSkillView(owner, actions.Combat);
            }
            SetupHands();
        }

        private Transform Sword(string title)
        {
            var t = new GameObject(title, typeof(MeshFilter), typeof(MeshRenderer)).transform;
            t.SetParent(parent, false);
            t.gameObject.SetActive(false);
            return t;
        }

        private SpriteRenderer Light(string title)
        {
            var s = new GameObject(title).AddComponent<SpriteRenderer>();
            s.transform.SetParent(parent, false);
            s.sortingOrder = 8;
            s.sprite = AmbienceSprites.SoftDot;
            s.enabled = false;
            return s;
        }

        private void Equip(int index)
        {
            if (index == equipped && heldItem == Pose.weapon) return;
            heldItem = Pose.weapon;
            weapon=WeaponLook.Get(heldItem>0?heldItem:-index);
            equipped = index;
            energy = index switch
            {
                0 => new Color(1,.79f,.32f),
                1 => new Color(.21f,.95f,1),
                2 => new Color(.85f,.36f,1),
                _ => new Color(.47f,.39f,1)
            };
            if (!models[index])
            {
                string name = HeroBag.Models[index];
                models[index] = TrialRelics.LoadMesh(name);
                var mat = new Material(Resources.Load<Shader>("SkillTrial/Relics/Relic"));
                mat.mainTexture = Resources.Load<Texture2D>("SkillTrial/Relics/" + name);
                mat.SetVector("_Glow", new Vector4(energy.r, energy.g, energy.b, .58f));
                surfaces[index] = mat;
            }
            board.GetComponent<MeshFilter>().sharedMesh = models[index];
            board.GetComponent<MeshRenderer>().sharedMaterial = surfaces[index];
        }

        private void Beam(SpriteRenderer s, Vector3 p, Quaternion rotation, float w, float h, Color c, float alpha)
        {
            if(arts!=null && s!=props[0] && s!=props[1] && s!=shots[0] && s!=shots[1])
                arts.Light.Shade(s,state.Combat.Active);
            s.enabled = true;
            s.transform.SetPositionAndRotation(p, rotation);
            s.transform.localScale = new Vector3(w, h, 1);
            c.a = alpha;
            s.color = c;
        }

        private Transform echoRoot;
        private Material echoInk;
        private readonly SpriteRenderer[,] echoes=new SpriteRenderer[CrimsonArts.WardRush.EchoCapacity,3];

        private void CaptureEcho(int index,int part,SpriteRenderer source,Vector3 offset,int order)
        {
            var image=echoes[index,part];
            if(!source.enabled || !source.sprite)
            {
                if(image) image.enabled=false;
                return;
            }
            if(!image)
            {
                image=echoes[index,part]=new GameObject(part==0?"Bóng kiếm khách":"Bóng binh khí").AddComponent<SpriteRenderer>();
                image.transform.SetParent(echoRoot,false);
                image.sortingLayerID=source.sortingLayerID;
                image.sortingOrder=order;
                image.sharedMaterial=echoInk;
            }
            image.sprite=source.sprite;
            image.flipX=source.flipX;
            image.flipY=source.flipY;
            image.transform.SetPositionAndRotation(source.transform.position+offset,source.transform.rotation);
            image.transform.localScale=source.transform.localScale;
            image.enabled=true;
        }

        private void DrawRushEchoes(SpriteRenderer body)
        {
            var combat=state.Combat;
            if(combat.Skill?.id!=CrimsonArts.Ward)
            {
                if(echoRoot && echoRoot.gameObject.activeSelf) echoRoot.gameObject.SetActive(false);
                return;
            }
            if(!echoRoot)
            {
                echoRoot=new GameObject("Tàn ảnh Xích Kiếm").transform;
                echoRoot.SetParent(parent,false);
                // The airborne shader removes the baked floor shadow from each copy.
                echoInk=new Material(Resources.Load<Shader>("SkillTrial/AirborneHero"));
                echoInk.SetFloat("_Robe",1);
            }
            if(!echoRoot.gameObject.activeSelf) echoRoot.gameObject.SetActive(true);
            // Counter the player's translation. Old poses stay at their footprints.
            echoRoot.position=Vector3.zero;
            var rush=combat.Rush;
            float t=combat.Age;
            while(rush.TakeEcho(t,out int index,out Vector2 foot))
            {
                Vector3 offset=TongMonView.GroundPoint(foot)-TongMonView.GroundPoint(parent.position);
                CaptureEcho(index,0,body,offset,body.sortingOrder-1);
                for(int hand=0;hand<props.Length;hand++)
                    CaptureEcho(index,hand+1,props[hand],offset,body.sortingOrder-1);
            }
            for(int i=0;i<CrimsonArts.WardRush.EchoCapacity;i++)
            {
                var tint=rush.EchoColor(i,t);
                for(int part=0;part<3;part++)
                {
                    var image=echoes[i,part];
                    if(!image || !image.enabled) continue;
                    if(tint.a<.01f) image.enabled=false;
                    else image.color=tint;
                }
            }
        }

        public void ClearLight() => arts?.Light.Clear();

        public void Draw(Vector3 feet, Vector3 floor, float speed, SpriteRenderer body, float darkness, Vector3 lightOrigin)
        {
            var combat=state.Combat;
            lightOrigin.x = feet.x;
            arts.Light.Begin(darkness, combat, lightOrigin);
            practice.Draw(combat,arts.Light);
            arts.Draw(feet,floor);

            bool armed = !combat.Myriad && !combat.EmptyHands && (!state.Riding || combat.Armed);
            Vector3 hand = armed ? state.Grip - feet : Vector3.zero;
            var pose = new WeaponPose
            {
                sword = state.Bag.sword, weapon = state.Bag.weapon, relic = state.Bag.relic,
                aimX = state.Facing.x, aimY = state.Facing.y, gripX = hand.x, gripY = hand.y,
                armed = armed, attacking = state.Attacking && !combat.Casting, riding = state.Riding && combat.Skill?.IsLotus!=true,
                phase = state.StrikePhase, move = combat.Move, swing = combat.Swing,
                speed = speed, landing = state.Landing
            };
            Draw(pose, feet, floor, state.Altitude);
            DrawRushEchoes(body);
            arts.Light.Finish(combat);

            // Send both grips after their weapon-specific animation has run.
            if (combat.Network == null || !armed) return;
            pose.main = Capture(props[0], feet);
            pose.off = Capture(props[1], feet);
            pose.hands = true;
            Pose = pose;
        }

        private static HandPose Capture(SpriteRenderer prop, Vector3 feet)
        {
            if (!prop.enabled) return default;
            var t = prop.transform;
            Vector3 offset = t.position - feet;
            return new HandPose { x = offset.x, y = offset.y, z = offset.z, angle = t.eulerAngles.z,
                width = t.localScale.x, height = t.localScale.y, order = prop.sortingOrder };
        }

        private void DrawHand(int index, HandPose hand, Vector3 feet)
        {
            if (hand.height == 0) return;
            var prop = props[index];
            prop.sprite = weapon.Model;
            prop.sortingOrder = hand.order;
            Beam(prop, feet + new Vector3(hand.x, hand.y, hand.z), Quaternion.Euler(0, 0, hand.angle),
                hand.width, hand.height, Color.white, 1);
        }

        // A remote avatar has no local actions, training posts or light manager.
        internal Gesture DrawRemote(OnlineLink.Avatar actor, Vector3 feet, Vector3 floor)
        {
            var pose = actor.pose;
            var gear = pose.gear;
            Draw(gear,feet,floor,pose.lift);
            if (pose.skill != null) remoteArts ??= new SectSkillView(parent,new SectCombat(),remote:true);
            var gesture = remoteArts?.DrawRemote(actor,feet,floor) ?? Gesture.None;
            return gear.attacking ? CombatArt.Swing(WeaponForm.For(gear.weapon).Style,gear.move,gear.phase) : gesture;
        }

        private void Draw(WeaponPose pose, Vector3 feet, Vector3 floor, float lift)
        {
            Pose = pose;
            HideHands();
            bool fly = pose.riding, armed = pose.armed;
            if (board.gameObject.activeSelf != fly) board.gameObject.SetActive(fly);
            flare.sprite=AmbienceSprites.SoftDot;
            wake.enabled = shine.enabled = flare.enabled = glint.enabled = pulse.enabled = false;
            foreach (var part in edge)
            {
                if (part.enabled && part.sprite!=AmbienceSprites.SoftDot) part.sprite=AmbienceSprites.SoftDot;
                part.enabled=false;
            }
            if (pose.landing > 0)
            {
                float span = Mathf.Lerp(2.2f,.42f,pose.landing);
                Beam(pulse, floor + Vector3.back * .1f, Quaternion.identity, span, span * .5f, Color.white, pose.landing * .8f);
            }
            else if (state != null && state.DoubleJumping && state.JumpPhase < .34f)
            {
                // Gợn khí ở đúng điểm đạp chân lần hai, để lại phía sau khi người chơi lướt tới.
                float t = state.JumpPhase / .34f;
                float span = Mathf.Lerp(.52f, 2.1f, 1 - (1 - t) * (1 - t));
                Beam(pulse, state.AirStepOrigin - Vector3.up * (.16f * t), Quaternion.identity,
                    span, span * .36f, new Color(.5f, .95f, 1f), 1 - t * t);
            }
            if (!fly && !armed) return;

            Equip(pose.sword);
            Vector2 dir = new(pose.aimX, pose.aimY);
            Vector3 along = new Vector3(dir.x, .62f * dir.y, 0).normalized;
            Quaternion angle = Quaternion.FromToRotation(Vector3.up, -along);
            if (fly)
            {
                float length = 2.15f * Mathf.Lerp(.72f,1,Mathf.Abs(dir.x)) * Mathf.Clamp01(.1f + lift * 2);
                Vector3 p = feet + new Vector3(0,-.035f,-.14f);
                board.SetPositionAndRotation(p + along * (.53f * length), angle);
                board.localScale = new Vector3(1.85f,1,1) * length;
                float wind = Mathf.Clamp01(pose.speed / 9);
                Beam(wake, p - along * (.33f + wind * .7f) + Vector3.back * .09f, angle,
                    .39f, length * (1.1f + wind), energy, .62f);
            }
            if (armed && state == null)
            {
                if (pose.hands)
                {
                    DrawHand(0, pose.main, feet);
                    DrawHand(1, pose.off, feet);
                }
                else
                {
                    // Client v3 ban đầu chỉ gửi vị trí một bàn tay.
                    float angleZ = pose.attacking ? SectCombat.Bearing(pose.move, dir.x, pose.phase) : 0;
                    Vector3 shaft = Project(Quaternion.Euler(0, 0, angleZ) * dir).normalized;
                    Hold(0, feet + new Vector3(pose.gripX, pose.gripY, -.8f),
                        shaft * (weapon.Height * (1 - weapon.Palm / 256f)), Vector2.one);
                }
            }
            else if (armed)
            {
                if (state.Combat.Casting || weapon.Form.Style!=HandStyle.Sword) DrawEquipped(feet);
                else DrawStrike(feet);
                if(state.Combat.Active && !state.Combat.Casting && !weapon.Form.Ranged &&
                    weapon.Form.Style!=HandStyle.Lash) DrawContact();
            }
        }

        private void DrawStrike(Vector3 feet)
        {
            var strike = state.Combat;
            float t = strike.Phase;
            Color aura = heldItem > 0 ? TreasureCatalog.Weapons[heldItem-1].Tint : energy;
            Vector3 tip = BladeTip(feet, t, out Vector3 hand);
            Vector3 shaft = tip - hand;
            Quaternion rotation = Quaternion.Euler(0, 0, 90 + Mathf.Atan2(shaft.y, shaft.x) * Mathf.Rad2Deg);
            Hold(0,hand,shaft,Vector2.one);
            if (!strike.Active) return;
            // All samples of the arc share a depth. The camera sees only XY.
            tip.z += 1.74f * Mathf.Min(0, shaft.y) - .13f;
            Beam(shine, tip - shaft * .42f, rotation, .24f, shaft.magnitude * 1.4f, aura, .5f * SectCombat.Extension(Pose.move, t));
            float glimmer = Mathf.Clamp01(1 - Mathf.Abs(t - .4f) * 8);
            Beam(flare, tip, rotation, .08f, .65f, Color.white, glimmer);
            Beam(glint, tip, rotation, .35f, .07f, Color.white, glimmer);
            if (t <= .20f || t > .74f) return;
            // Lấy mẫu chính đường mũi kiếm, kể cả lúc khựng khi trúng và lúc đổi hướng.
            Vector3 latest = tip;
            for (int i = 0; i < edge.Length; i++)
            {
                float tail = 1f - (float)i / edge.Length;
                float past = Mathf.Max(.2f, t - (i + 1) * .014f);
                Vector3 previous = BladeTip(feet, past, out _);
                previous.z = tip.z;
                Vector3 segment = latest - previous;
                if (segment.sqrMagnitude < .00001f) break;
                Beam(edge[i], (previous + latest) * .5f, Quaternion.FromToRotation(Vector3.up, segment),
                    (.035f + .16f * tail), segment.magnitude * 3, Color.Lerp(aura, Color.white, tail * .72f),
                    tail * Mathf.InverseLerp(.74f, .57f, t));
                latest = previous;
            }
        }

        private Vector3 BladeTip(Vector3 feet, float t, out Vector3 hand)
        {
            var strike = state.Combat;
            Vector2 aim = state.Facing;
            hand = state.Grip;
            hand.z = feet.z - .8f;
            float guard = Guard(0).angle;
            float length = weapon.Height*(1-weapon.Palm/256f);
            if (!strike.Active) return hand + Polar(guard) * length;

            // Follow the projected collision sweep. Adding a vertical translation
            // to this vector used to reverse it when the player faced south.
            float arc = Mathf.Clamp(t, .20f, .60f);
            Vector3 path = Project(Quaternion.Euler(0, 0, strike.Bearing(arc)) * aim);
            float angle = Mathf.Atan2(path.y, path.x) * Mathf.Rad2Deg;
            float side = aim.x < 0 ? -1 : 1;
            if (strike.Move != 2)
            {
                var stance = SwordPose;
                float prep = stance.draw + (stance.height - .58f) * 18;
                angle += side * (prep * Window(arc,.20f,.17f) + stance.finish * Window(arc,.60f,.17f));
            }
            float correction = Mathf.Atan2(feet.y + .68f - hand.y, strike.Reach) * Mathf.Rad2Deg;
            angle += aim.x * correction * Window(arc,.40f,.14f);
            // In profile, the low fist is already at the floor. Let the tip
            // skim it through the end of a cut or the start of a reverse cut.
            float low = strike.Move switch
            {
                0 => Mathf.SmoothStep(0, 1, (arc - .45f) / .13f),
                1 => Mathf.SmoothStep(0, 1, (.35f - arc) / .15f),
                _ => 0
            };
            angle = Mathf.LerpAngle(angle, side > 0 ? -4 : 184,
                low * Mathf.InverseLerp(.78f, .98f, Mathf.Abs(aim.x)));
            float weight = Mathf.SmoothStep(0, 1, Mathf.Min(t / .20f, (1 - t) / .31f));
            // Wind up and recover on the same side of the guard, even across the ±180° seam.
            Vector3 forward = Project(aim);
            float center = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
            float turn = Mathf.DeltaAngle(guard, center);
            float sweep = Mathf.DeltaAngle(center, angle);
            if (turn * sweep > 0)
                sweep *= Mathf.Clamp01((180f - Mathf.Abs(turn)) / 90f);
            float travel = Mathf.Clamp(turn + sweep, -180f, 180f);
            return hand + Polar(guard + travel * weight) * length;
        }

        public void Dispose()
        {
            if(echoRoot) Object.Destroy(echoRoot.gameObject);
            if(echoInk) Object.Destroy(echoInk);
            practice?.Dispose();
            arts?.Dispose();
            remoteArts?.Dispose();
            DisposeHands();
            foreach (var mesh in models) if (mesh) Object.Destroy(mesh);
            foreach (var mat in surfaces) if (mat) Object.Destroy(mat);
        }
    }
}
