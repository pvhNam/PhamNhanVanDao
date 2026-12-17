using PhamNhanVanDao.Core;
using PhamNhanVanDao.Player;
using PhamNhanVanDao.SkillTrial;
using UnityEngine;

namespace PhamNhanVanDao.World
{
    // All props are reused. World coordinates here are already projected by TongMonView.
    internal sealed class HeroActionView : System.IDisposable
    {
        private readonly Transform parent;
        internal WeaponPose Pose { get; private set; }
        private readonly Transform board, blade;
        private readonly SpriteRenderer wake, shine, pulse, flare, glint;
        private readonly SpriteRenderer[] edge = new SpriteRenderer[12];
        private readonly SectCombatView practice;
        private readonly Mesh[] models = new Mesh[HeroBag.Models.Length];
        private readonly Material[] surfaces = new Material[HeroBag.Models.Length];
        private int equipped = -1, heldItem = -1;
        private Mesh itemMesh;
        private Material itemSkin;
        private Color energy;

        public HeroActionView(Transform owner, SectCombat.Post[] posts = null)
        {
            parent = owner;
            board = Sword("Ngự kiếm");
            blade = Sword("Kiếm xuất thủ");
            wake = Light("Vệt gió");
            shine = Light("Kiếm khí");
            flare = Light("Ánh kiếm");
            glint = Light("Tinh quang");
            pulse = Light("Tiếp đất");
            pulse.sprite = AmbienceSprites.Ripple;
            for (int i = 0; i < edge.Length; i++) edge[i] = Light("Vệt mũi kiếm");
            if (posts != null) practice = new SectCombatView(owner, posts);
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
            if (itemMesh) Object.Destroy(itemMesh);
            if (itemSkin) Object.Destroy(itemSkin);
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
            foreach (Transform t in new[] {board, blade})
            {
                t.GetComponent<MeshFilter>().sharedMesh = models[index];
                t.GetComponent<MeshRenderer>().sharedMaterial = surfaces[index];
            }
            if (heldItem > 0)
            {
                var item = TreasureCatalog.Weapons[heldItem-1];
                itemMesh = TrialRelics.ItemMesh(item);
                itemSkin = TrialRelics.ItemMaterial(item);
                blade.GetComponent<MeshFilter>().sharedMesh = itemMesh;
                blade.GetComponent<MeshRenderer>().sharedMaterial = itemSkin;
            }
        }

        private static void Beam(SpriteRenderer s, Vector3 p, Quaternion rotation, float w, float h, Color c, float alpha)
        {
            s.enabled = true;
            s.transform.SetPositionAndRotation(p, rotation);
            s.transform.localScale = new Vector3(w, h, 1);
            c.a = alpha;
            s.color = c;
        }

        public void DrawLocal(HeroActions state, Vector3 feet, Vector3 floor, float speed)
        {
            practice.Draw();
            Vector3 hand = state.Combat.Armed ? state.Grip - feet : Vector3.zero;
            Draw(new WeaponPose
            {
                sword = state.Bag.sword, weapon = state.Bag.weapon, relic = state.Bag.relic,
                aimX = state.Facing.x, aimY = state.Facing.y, gripX = hand.x, gripY = hand.y,
                armed = state.Combat.Armed, attacking = state.Attacking, riding = state.Riding,
                phase = state.StrikePhase, move = state.Combat.Move, swing = state.Combat.Swing,
                speed = speed, landing = state.Landing
            }, feet, floor, state.Altitude);
        }

        public void Draw(WeaponPose pose, Vector3 feet, Vector3 floor, float lift)
        {
            Pose = pose;
            bool fly = pose.riding, armed = pose.armed;
            if (board.gameObject.activeSelf != fly) board.gameObject.SetActive(fly);
            if (blade.gameObject.activeSelf != armed) blade.gameObject.SetActive(armed);
            wake.enabled = shine.enabled = flare.enabled = glint.enabled = pulse.enabled = false;
            foreach (var part in edge) part.enabled = false;
            if (pose.landing > 0)
            {
                float span = Mathf.Lerp(2.2f,.42f,pose.landing);
                Beam(pulse, floor + Vector3.back * .1f, Quaternion.identity, span, span * .5f, Color.white, pose.landing * .8f);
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
            if (armed) DrawStrike(feet);
        }

        private void DrawStrike(Vector3 feet)
        {
            float t = Pose.phase;
            Color aura = heldItem > 0 ? TreasureCatalog.Weapons[heldItem-1].Tint : energy;
            Vector3 tip = BladeTip(feet, t, out Vector3 hand);
            Vector3 shaft = tip - hand;
            Quaternion rotation = Quaternion.Euler(0, 0, 90 + Mathf.Atan2(shaft.y, shaft.x) * Mathf.Rad2Deg);
            // Gốc model ở mũi, tay cầm ở 85% chiều dài. Giữ chuôi tại bàn tay trong cả cung quét.
            blade.SetPositionAndRotation(tip, rotation);
            blade.localScale = new Vector3(heldItem > 0 ? 1 : .95f, 1, 1) * (shaft.magnitude / .85f);
            if (!Pose.attacking) return;
            tip += Vector3.back * .13f;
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
                Vector3 previous = BladeTip(feet, past, out _) + Vector3.back * .13f;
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
            Vector2 aim = new(Pose.aimX, Pose.aimY);
            Vector2 dir = Quaternion.Euler(0, 0, SectCombat.Bearing(Pose.move, aim.x, t)) * aim;
            Vector3 along = new Vector3(dir.x, .5f * dir.y, 0);
            float lift = Pose.move == 1 ? Mathf.Lerp(-.44f, .44f, Mathf.InverseLerp(.20f, .60f, t)) : 0;
            float blend = Mathf.SmoothStep(0, 1, Mathf.Min(t / .18f, (1 - t) / .28f));
            float side = Mathf.Abs(aim.x) > .4f ? Mathf.Sign(aim.x) : -Mathf.Sign(aim.y);
            Vector3 guard = new Vector3(.93f * side, .58f + .72f * aim.y, 0);
            hand = feet + new Vector3(Pose.gripX, Pose.gripY, 0);
            float length = 1.43f * (1 + TreasureStats.Sum(Pose.weapon, Pose.relic).Reach * .01f);
            Vector3 cut = along * length + Vector3.up * (.68f + feet.y - hand.y + lift);
            float angle = Mathf.LerpAngle(Mathf.Atan2(guard.y, guard.x) * Mathf.Rad2Deg,
                Mathf.Atan2(cut.y, cut.x) * Mathf.Rad2Deg, blend) * Mathf.Deg2Rad;
            Vector3 shaft = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) *
                Mathf.Lerp(length, cut.magnitude, blend);
            // Khi chĩa xuống nam, đưa lưỡi ra trước nền dốc để mũi không bị mặt đất che mất.
            hand.z = feet.z - .65f + 1.74f * Mathf.Min(0, shaft.y);
            return hand + shaft;
        }

        public void Dispose()
        {
            practice?.Dispose();
            if (itemMesh) Object.Destroy(itemMesh);
            if (itemSkin) Object.Destroy(itemSkin);
            foreach (var mesh in models) if (mesh) Object.Destroy(mesh);
            foreach (var mat in surfaces) if (mat) Object.Destroy(mat);
        }
    }
}
