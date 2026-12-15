using PhamNhanVanDao.Player;
using PhamNhanVanDao.SkillTrial;
using UnityEngine;

namespace PhamNhanVanDao.World
{
    // All props are reused. World coordinates here are already projected by TongMonView.
    internal sealed class HeroActionView : System.IDisposable
    {
        private readonly Transform parent;
        private readonly HeroActions state;
        private readonly Transform board, blade;
        private readonly SpriteRenderer wake, shine, pulse, flare, glint;
        private readonly Mesh[] models = new Mesh[HeroBag.Models.Length];
        private readonly Material[] surfaces = new Material[HeroBag.Models.Length];
        private int equipped = -1, heldItem = -1;
        private Mesh itemMesh;
        private Material itemSkin;
        private Color energy;

        public HeroActionView(Transform owner, HeroActions actions)
        {
            parent = owner;
            state = actions;
            board = Sword("Ngự kiếm");
            blade = Sword("Kiếm xuất thủ");
            wake = Light("Vệt gió");
            shine = Light("Kiếm khí");
            flare = Light("Ánh kiếm");
            glint = Light("Tinh quang");
            pulse = Light("Tiếp đất");
            pulse.sprite = AmbienceSprites.Ripple;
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
            if (index == equipped && heldItem == state.Bag.weapon) return;
            heldItem = state.Bag.weapon;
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

        public void Draw(Vector3 feet, Vector3 floor, float speed)
        {
            bool fly = state.Riding, attack = state.Attacking;
            if (board.gameObject.activeSelf != fly) board.gameObject.SetActive(fly);
            if (blade.gameObject.activeSelf != attack) blade.gameObject.SetActive(attack);
            wake.enabled = shine.enabled = flare.enabled = glint.enabled = pulse.enabled = false;
            if (state.Landing > 0)
            {
                float span = Mathf.Lerp(2.2f,.42f,state.Landing);
                Beam(pulse, floor + Vector3.back * .1f, Quaternion.identity, span, span * .5f, Color.white, state.Landing * .8f);
            }
            if (!fly && !attack) return;

            Equip(state.Bag.sword);
            Vector2 dir = state.Facing;
            Vector3 along = new Vector3(dir.x, .62f * dir.y, 0).normalized;
            Quaternion angle = Quaternion.FromToRotation(Vector3.up, -along);
            if (fly)
            {
                float length = 2.15f * Mathf.Lerp(.72f,1,Mathf.Abs(dir.x)) * Mathf.Clamp01(.1f + state.Altitude * 2);
                Vector3 p = feet + new Vector3(0,-.035f,-.14f);
                board.SetPositionAndRotation(p + along * (.53f * length), angle);
                board.localScale = new Vector3(1.85f,1,1) * length;
                float wind = Mathf.Clamp01(speed / 9);
                Beam(wake, p - along * (.33f + wind * .7f) + Vector3.back * .09f, angle,
                    .39f, length * (1.1f + wind), energy, .62f);
            }
            if (!attack) return;
            float extend = state.Extension;
            float size = Mathf.Clamp01(Mathf.Min(state.StrikePhase * 8, (1-state.StrikePhase) * 7));
            float reach = (1.26f + .26f * extend) * size * (1 + state.Bag.ReachBonus * .01f);
            Color aura = heldItem > 0 ? TreasureCatalog.Weapons[heldItem-1].Tint : energy;
            Vector3 hand = feet + new Vector3(0,.33f,dir.y > .55f ? -.08f : -.36f) + along * (.12f + .23f * extend);
            Vector3 tip = hand + along * (.85f * reach);
            blade.SetPositionAndRotation(tip, heldItem > 0 ? angle : angle * Quaternion.Euler(0, (1-extend)*41, 0));
            blade.localScale = new Vector3(heldItem > 0 ? 1 : 1.65f,1,1) * reach;
            tip += Vector3.back * .12f;
            Beam(shine, tip - along * .43f, angle, .3f, reach * 1.5f, aura, .62f * extend);
            Beam(flare, tip, angle, .11f, 1.28f, Color.white, extend);
            Beam(glint, tip, angle, .48f, .085f, Color.white, extend);
        }

        public void Dispose()
        {
            if (itemMesh) Object.Destroy(itemMesh);
            if (itemSkin) Object.Destroy(itemSkin);
            foreach (var mesh in models) if (mesh) Object.Destroy(mesh);
            foreach (var mat in surfaces) if (mat) Object.Destroy(mat);
        }
    }
}
