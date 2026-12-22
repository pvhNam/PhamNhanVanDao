using System.Collections.Generic;
using PhamNhanVanDao.Player;
using UnityEngine;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Truyền tống trận: a teleport array. Every array in the scene shows on the full map (M); clicking one there (or
    /// pressing its number) carries the player to it. In the world a rune ring turns slowly over the dais, sparks
    /// rise from it, and it flares when someone arrives. The object stays on its ground (plan) point; in Thanh Huyền
    /// Tông the dais is part of the rendered scenery (<see cref="TongMonBackdrop"/>) and the ring lies flat on top of it.
    /// Trận ngoài thế giới có mã (<see cref="Id"/>): chưa kích hoạt thì vòng mờ, không có tia sáng; người chơi đứng lên
    /// trận một lần thì trận sáng lên, được ghi vào tệp lưu (<see cref="WorldMap.Activate"/>) và từ đó dịch chuyển tới
    /// được bằng bản đồ M. Trận của tông môn không có mã, luôn dùng được.
    /// </summary>
    public sealed class TruyenTongTran : MonoBehaviour
    {
        private static readonly List<TruyenTongTran> all = new List<TruyenTongTran>();
        private static readonly Color RingColor = new Color(0.45f, 1f, 0.9f, 0.55f);
        private static readonly Color SleepColor = new Color(0.55f, 0.7f, 0.72f, 0.16f);
        private static PlayerController hero;

        [SerializeField] private string displayName = "Truyền tống trận";
        [Tooltip("Unlit sprite material, so the ring still shines at night.")]
        [SerializeField] private Material glowMaterial;
        [Tooltip("Radius of the dais top in world units.")]
        [SerializeField, Min(0.1f)] private float radius = 1.15f;
        [Tooltip("Height of the dais top above its base point, on screen.")]
        [SerializeField] private float topHeight = 0.17f;
        [Tooltip("Mã trận ngoài thế giới (TheGioi.json, mục teleports), ghi vào tệp lưu khi kích hoạt: không đổi. Để trống " +
                 "là trận của tông môn, luôn dùng được.")]
        [SerializeField] private string arrayId = "";

        private Transform spin;
        private bool upright;
        private float top;
        private SpriteRenderer ring;
        private SpriteRenderer[] sparks;
        private float[] sparkBorn;
        private float flash;

        /// <summary>The arrays in the scene, in the order they were placed.</summary>
        public static IReadOnlyList<TruyenTongTran> All => all;

        public string DisplayName => displayName;

        /// <summary>Mã trận ngoài thế giới, rỗng với trận của tông môn.</summary>
        public string Id => arrayId;

        /// <summary>Trận ngoài thế giới chưa kích hoạt.</summary>
        public bool Dormant => !string.IsNullOrEmpty(arrayId) && !WorldMap.IsActive(arrayId);

        /// <summary>Vật liệu phát sáng của vòng trận (trận môn của Hộ Sơn Đại Trận dùng chung).</summary>
        internal Material Glow => glowMaterial;

        /// <summary>Where a traveller stands after arriving (on the dais, a little in front of its centre).</summary>
        public Vector2 ArrivalPoint => (Vector2)transform.position + new Vector2(0f, topHeight * 0.5f);

        public void Configure(string name, Material glow, string id = "")
        {
            displayName = name;
            glowMaterial = glow;
            arrayId = id ?? "";
        }

        private void OnEnable()
        {
            if (!all.Contains(this))
                all.Add(this);
            all.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
        }

        private void OnDisable()
        {
            all.Remove(this);
        }

        private void Start()
        {
            var body = GetComponent<SpriteRenderer>();
            if (body == null)
                body = GetComponentInChildren<SpriteRenderer>();
            int layer = body != null ? body.sortingLayerID : 0;
            int order = body != null ? body.sortingOrder + 2 : 3;   // over the dais and its night glow

            // In Thanh Huyền Tông the ring and sparks live in a ground frame under the array (x east, y up, z north);
            // the dais top is as high as it shows on screen, seen from the camera's 30° or so.
            Transform frame = transform;
            top = topHeight;
            upright = TongMonView.Active != null;
            if (upright)
            {
                frame = new GameObject("Mặt đất 3D").transform;
                frame.SetParent(transform, false);
                frame.SetPositionAndRotation(TongMonView.GroundPoint(transform.position),
                    TongMonView.GroundRotation);
                float sine = Vector3.Dot(TongMonView.TowardCamera, frame.up);
                top = topHeight / Mathf.Sqrt(1f - sine * sine);
            }

            // the ring lies on the dais: flat on the ground frame, or on a flat map a parent squashed for the 30° view
            var tilt = new GameObject("Vòng phù văn").transform;
            tilt.SetParent(frame, false);
            tilt.localPosition = new Vector3(0f, top, 0f);
            if (upright)
            {
                tilt.localRotation = Quaternion.Euler(90f, 0f, 0f);
                tilt.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            }
            else
            {
                tilt.localScale = new Vector3(radius * 2f, radius, 1f);
            }
            spin = new GameObject("Xoay").transform;
            spin.SetParent(tilt, false);
            ring = spin.gameObject.AddComponent<SpriteRenderer>();
            ring.sprite = AmbienceSprites.Ring;
            ring.color = RingColor;
            ring.sortingLayerID = layer;
            ring.sortingOrder = order;
            if (glowMaterial != null)
                ring.sharedMaterial = glowMaterial;

            sparks = new SpriteRenderer[10];
            sparkBorn = new float[sparks.Length];
            for (int i = 0; i < sparks.Length; i++)
            {
                var s = new GameObject("Tia sáng " + i).AddComponent<SpriteRenderer>();
                s.transform.SetParent(frame, false);
                if (upright)
                    s.transform.rotation = TongMonView.FacingCamera;
                s.sprite = AmbienceSprites.SoftDot;
                s.sortingLayerID = layer;
                s.sortingOrder = 8;
                if (glowMaterial != null)
                    s.sharedMaterial = glowMaterial;
                s.enabled = false;
                sparks[i] = s;
                sparkBorn[i] = -10f - i * 0.3f;
            }
        }

        /// <summary>Flare up (someone just arrived or left).</summary>
        public void Flash()
        {
            flash = 1f;
        }

        private void Update()
        {
            if (spin == null)
                return;
            float now = Time.time;
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 1.4f);
            if (Dormant)
            {
                // chưa kích hoạt: vòng mờ quay chậm, không tia sáng; đứng lên đài thì kích hoạt
                spin.Rotate(0f, 0f, Time.deltaTime * 6f);
                ring.color = SleepColor;
                foreach (SpriteRenderer s in sparks)
                    s.enabled = false;
                if (hero == null)
                    hero = FindAnyObjectByType<PlayerController>();
                if (hero != null && hero.enabled &&
                    Vector2.Distance(hero.transform.position, transform.position) < radius * 0.85f)
                {
                    WorldMap.Activate(arrayId, displayName);
                    Flash();
                }
                return;
            }
            spin.Rotate(0f, 0f, Time.deltaTime * (18f + 220f * flash));
            float pulse = 0.75f + 0.25f * Mathf.Sin(now * 2.1f + transform.position.x);
            Color c = RingColor;
            c.a = Mathf.Clamp01(RingColor.a * pulse + flash * 0.45f);
            ring.color = c;
            spin.localScale = Vector3.one * (1f + 0.12f * flash);

            const float life = 1.6f;
            for (int i = 0; i < sparks.Length; i++)
            {
                float age = now - sparkBorn[i];
                if (age > life)
                {
                    // a new spark from a random point of the outer ring
                    sparkBorn[i] = now + Random.Range(0f, 0.9f) * (1f - flash);
                    float a = Random.Range(0f, Mathf.PI * 2f);
                    sparks[i].transform.localPosition = upright
                        ? new Vector3(Mathf.Cos(a) * radius * 0.85f, top, Mathf.Sin(a) * radius * 0.85f)
                        : new Vector3(Mathf.Cos(a) * radius * 0.85f, top + Mathf.Sin(a) * radius * 0.42f, 0f);
                    sparks[i].enabled = false;
                    continue;
                }
                if (age < 0f)
                    continue;
                float t = age / life;
                SpriteRenderer s = sparks[i];
                s.enabled = true;
                Vector3 p = s.transform.localPosition;
                p.y += Time.deltaTime * (0.55f + flash * 1.5f);
                s.transform.localPosition = p;
                s.transform.localScale = Vector3.one * Mathf.Lerp(0.16f, 0.06f, t);
                s.color = new Color(0.6f, 1f, 0.92f, Mathf.Sin(t * Mathf.PI) * 0.9f);
            }
        }
    }
}
