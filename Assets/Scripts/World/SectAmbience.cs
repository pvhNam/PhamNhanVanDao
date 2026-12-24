using System;
using UnityEngine;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// The moving life of the sect, built when play starts: smoke over the incense urns and the alchemy cauldron, koi in
    /// the ponds, fireflies at night (they follow <see cref="DayNightCycle"/>), small flocks of birds crossing the sky by
    /// day and water streaks and mist on waterfalls. Places are ground (plan) points, like the colliders. In Thanh Huyền
    /// Tông (<see cref="TongMonView"/>) everything is put in its 3D view: smoke and fireflies face the camera, koi lie
    /// on the water and the birds fly between the camera and the roofs.
    /// </summary>
    public sealed class SectAmbience : MonoBehaviour
    {
        [Serializable]
        public struct Smoke
        {
            [Tooltip("Map point under the source.")] public Vector2 foot;
            [Tooltip("Height of the mouth the smoke leaves, in world units.")] public float height;
        }

        [Serializable]
        public struct Pond
        {
            [Tooltip("Map point of the pond's centre on the ground.")] public Vector2 centre;
            [Tooltip("Half width (east) and half depth (north) of the water, in ground units.")] public Vector2 radii;
            [Tooltip("Height of the water surface.")] public float level;
            [Tooltip("Centre of an island the fish swim around, from the pond's centre (ground units).")]
            public Vector2 islandOffset;
            [Tooltip("Half width and half depth of the island; zero for none.")] public Vector2 islandRadii;
        }

        [Serializable]
        public struct Falls
        {
            [Tooltip("Lip of the falls (world, flat maps only).")] public Vector2 top;
            [Tooltip("Foot of the falls, where the foam is (world; in the 3D view a ground point).")] public Vector2 bottom;
            [Tooltip("Width of the falling water.")] public float width;
            [Tooltip("3D view: height of the water at the foot above the ground there.")] public float level;
        }

        [Tooltip("Unlit sprite material for things that shine in the dark (fireflies).")]
        [SerializeField] private Material glowMaterial;
        [Tooltip("Lit sprite material for the rest (smoke, fish, birds, water), so they darken at night like the scenery.")]
        [SerializeField] private Material litMaterial;
        [SerializeField] private Smoke[] incense = Array.Empty<Smoke>();
        [SerializeField] private Pond[] ponds = Array.Empty<Pond>();
        [SerializeField] private Texture2D koiSheet;
        [SerializeField, Range(0, 12)] private int koiPerPond = 4;
        [SerializeField] private Rect[] fireflyAreas = Array.Empty<Rect>();
        [SerializeField, Range(0, 40)] private int firefliesPerArea = 9;
        [SerializeField] private bool birds = true;
        [SerializeField] private Falls[] waterfalls = Array.Empty<Falls>();

        private const int SmokeOrder = 8, BirdOrder = 30, FireflyOrder = 29, FishOrder = -18, RippleOrder = -17;
        private const int RippleCount = 48;
        // In the 3D view smoke starts this far toward the camera from its source, so the source never hides it.
        private const float SmokeInFront = 1.5f;
        // and the birds fly this far in front of the camera, over every roof
        private const float SkyDistance = 30f;

        /// <summary>Vật liệu sprite không chịu ánh sáng chung (sáng cả lúc đêm), cho thứ phát sáng như điểm hái.</summary>
        internal Material Glow => glowMaterial;

        /// <summary>Vật liệu sprite tối đi lúc đêm như cảnh vật.</summary>
        internal Material Lit => litMaterial;

        private DayNightCycle cycle;
        private Camera view;
        private bool upright;
        private Quaternion facing = Quaternion.identity;

        private sealed class Puff
        {
            public SpriteRenderer sr;
            public Vector2 origin;
            public float height;
            public float born = -100f, life, drift;
        }

        private sealed class Fish
        {
            public SpriteRenderer sr;
            public Pond pond;
            public Vector2 pos, target;    // ground units from the pond's centre: x east, y north
            public float heading, speed, rest, nextRipple;
            public int variety, frame;
            public float stroke;
        }

        /// <summary>A ring spreading on the water from a fish or the foot of a falls.</summary>
        private sealed class Ripple
        {
            public SpriteRenderer sr;
            public Vector2 ground;         // map point
            public float level, born = -100f, life, size, strength;
        }

        private sealed class Firefly
        {
            public SpriteRenderer sr;
            public Vector2 home;
            public float seed;
        }

        private sealed class Flock
        {
            public Transform root;
            public SpriteRenderer[] birds;
            public Vector3 velocity;
            public float phase;
            public bool flying;
        }

        private Puff[][] smoke;
        private float[] smokeWait;
        private Fish[] fish;
        private const int KoiFrames = 16, KoiVarieties = 3;
        private Sprite[] swimming;
        private Firefly[] flies;
        private Flock flock;
        private float nextFlock;
        private SpriteRenderer[][] streaks;
        private Puff[][] mist;
        private Ripple[] ripples;
        private int nextRippleSlot;
        private float[] fallsRippleWait;

        /// <summary>Written by the map builder (editor).</summary>
        public void Configure(Material glow, Material lit, Smoke[] smokeSources, Pond[] koiPonds, Rect[] fireflyZones,
            Falls[] falls, Texture2D koiArt = null)
        {
            glowMaterial = glow;
            litMaterial = lit;
            incense = smokeSources;
            ponds = koiPonds;
            koiSheet = koiArt;
            fireflyAreas = fireflyZones;
            waterfalls = falls;
        }

        private void Start()
        {
            cycle = FindAnyObjectByType<DayNightCycle>();
            view = Camera.main;
            upright = TongMonView.Active != null;
            if (upright)
                facing = TongMonView.FacingCamera;
            var rnd = new System.Random(12345);

            smoke = new Puff[incense.Length][];
            smokeWait = new float[incense.Length];
            for (int i = 0; i < incense.Length; i++)
                smoke[i] = MakePuffs("Khói hương", 9, incense[i].foot, incense[i].height, SmokeOrder);

            PrepareKoi();
            fish = new Fish[ponds.Length * koiPerPond];
            for (int p = 0; p < ponds.Length; p++)
                for (int k = 0; k < koiPerPond; k++)
                {
                    var f = new Fish { pond = ponds[p] };
                    f.variety = (p + k) % KoiVarieties;
                    f.frame = (p*7 + k*5) % KoiFrames;
                    f.stroke = f.frame;
                    var art = swimming == null ? AmbienceSprites.Koi : swimming[f.variety*KoiFrames+f.frame];
                    f.sr = NewSprite("Cá chép", art, FishOrder, null);
                    f.sr.color = new Color(1f, 1f, 1f, swimming == null ? .85f : .97f);
                    f.pos = InWater(f.pond, rnd);
                    f.target = InWater(f.pond, rnd);
                    f.speed = 0.5f + (float)rnd.NextDouble() * 0.5f;
                    f.heading = (float)rnd.NextDouble() * 360f;
                    float size = (0.8f + (float)rnd.NextDouble() * 0.45f) * (upright ? 1.25f : 1f);
                    if (swimming != null) size = Mathf.Min(size, f.pond.radii.y * .64f, 1.32f);
                    f.sr.transform.localScale = new Vector3(size, size, 1f);
                    f.nextRipple = (float)rnd.NextDouble() * 2f;
                    fish[p * koiPerPond + k] = f;
                }

            flies = new Firefly[fireflyAreas.Length * firefliesPerArea];
            for (int a = 0; a < fireflyAreas.Length; a++)
                for (int k = 0; k < firefliesPerArea; k++)
                {
                    Rect area = fireflyAreas[a];
                    var f = new Firefly { seed = (float)rnd.NextDouble() * 100f };
                    f.home = new Vector2(Mathf.Lerp(area.xMin, area.xMax, (float)rnd.NextDouble()),
                        Mathf.Lerp(area.yMin, area.yMax, (float)rnd.NextDouble()));
                    f.sr = NewSprite("Đom đóm", upright ? AmbienceSprites.Firefly : AmbienceSprites.SoftDot, FireflyOrder, glowMaterial);
                    f.sr.transform.localScale = Vector3.one * 0.32f;
                    f.sr.enabled = false;
                    flies[a * firefliesPerArea + k] = f;
                }

            ripples = new Ripple[RippleCount];
            for (int k = 0; k < ripples.Length; k++)
            {
                ripples[k] = new Ripple { sr = NewSprite("Gợn sóng", upright ? AmbienceSprites.PixelRipple :
                    AmbienceSprites.Ripple, RippleOrder, null) };
                ripples[k].sr.enabled = false;
            }
            fallsRippleWait = new float[waterfalls.Length];

            streaks = new SpriteRenderer[waterfalls.Length][];
            mist = new Puff[waterfalls.Length][];
            for (int w = 0; w < waterfalls.Length; w++)
            {
                // in the 3D view the backdrop shader makes the falling water flow: only mist and ripples at the foot
                streaks[w] = new SpriteRenderer[upright ? 0 : 12];
                for (int k = 0; k < streaks[w].Length; k++)
                {
                    SpriteRenderer s = NewSprite("Dòng thác", AmbienceSprites.Streak, SmokeOrder, null);
                    s.color = new Color(1f, 1f, 1f, 0f);
                    streaks[w][k] = s;
                }
                mist[w] = MakePuffs("Hơi nước", 10, waterfalls[w].bottom, 0f, SmokeOrder);
                if (upright)
                    foreach (Puff puff in mist[w]) puff.sr.sprite = AmbienceSprites.Spray;
            }

            nextFlock = Time.time + 6f;
        }

        private void Update()
        {
            float now = Time.time, dt = Time.deltaTime;
            float dark = cycle != null ? cycle.Darkness : 0f;
            UpdateSmoke(now, dt);
            UpdateFish(dt);
            UpdateFireflies(now, dark);
            UpdateBirds(now, dt, dark);
            UpdateFalls(now, dt);
            UpdateRipples(now);
        }

        // ------------------------------------------------------------------ where things show

        /// <summary>
        /// A point near a map point: <paramref name="east"/> and <paramref name="north"/> along the ground and
        /// <paramref name="up"/> above it, in world units. A flat map shows the ground as if seen from 30° up.
        /// </summary>
        private Vector3 Place(Vector2 map, float east, float up, float north)
        {
            if (upright)
                return TongMonView.GroundPoint(map) + TongMonView.GroundRotation * new Vector3(east, up, north);
            return new Vector3(map.x + east, map.y + north * 0.5f + up * 0.87f, 0f);
        }

        // ------------------------------------------------------------------ incense smoke and waterfall mist

        private Puff[] MakePuffs(string name, int count, Vector2 origin, float height, int order)
        {
            var puffs = new Puff[count];
            for (int k = 0; k < count; k++)
            {
                puffs[k] = new Puff { origin = origin, height = height,
                    sr = NewSprite(name, upright ? AmbienceSprites.SmokePixel : AmbienceSprites.SoftDot, order, null) };
                puffs[k].sr.enabled = false;
            }
            return puffs;
        }

        private void UpdateSmoke(float now, float dt)
        {
            Vector3 inFront = upright ? TongMonView.TowardCamera * SmokeInFront : Vector3.zero;
            for (int i = 0; i < smoke.Length; i++)
            {
                smokeWait[i] -= dt;
                bool furnace = upright && (incense[i].foot-new Vector2(-17.5f,30)).sqrMagnitude < .01f;
                if (smokeWait[i] <= 0f && (!furnace || Core.SaveGame.Current.garden.Brewing))
                {
                    smokeWait[i] = furnace ? .22f : .42f;
                    Spawn(smoke[i], now, 3.4f, 0.12f);
                }
                foreach (Puff p in smoke[i])
                {
                    float t = (now - p.born) / p.life;
                    if (t >= 1f)
                    {
                        p.sr.enabled = false;
                        continue;
                    }
                    // a thin thread that curls and widens as it rises
                    float rise = 1.85f * t;
                    float x = Mathf.Sin(t * 5f + p.drift * 6f) * 0.12f * t + p.drift * t * 0.9f;
                    p.sr.transform.position = Place(p.origin, x, p.height + rise, 0f) + inFront;
                    float size = Mathf.Lerp(0.18f, 0.85f, t);
                    p.sr.transform.localScale = new Vector3(size, size, 1f);
                    p.sr.color = new Color(0.88f, 0.88f, 0.86f, 0.3f * Mathf.Sin(Mathf.Sqrt(t) * Mathf.PI));
                }
            }
        }

        private static void Spawn(Puff[] puffs, float now, float life, float drift)
        {
            foreach (Puff p in puffs)
            {
                if (p.sr.enabled && now - p.born < p.life)
                    continue;
                p.born = now;
                p.life = life * UnityEngine.Random.Range(0.85f, 1.15f);
                p.drift = UnityEngine.Random.Range(-drift, drift);
                p.sr.enabled = true;
                return;
            }
        }

        // ------------------------------------------------------------------ koi

        // Share all poses across the ponds. Each row is one variety and
        // each column advances the tail stroke by 1/16 of a cycle.
        private void PrepareKoi()
        {
            if (!koiSheet || ponds.Length == 0) return;
            const int w = 48, h = 32;
            if (koiSheet.width != KoiFrames*w || koiSheet.height != KoiVarieties*h)
            {
                Debug.LogError("Kiểm tra kích thước và thiết lập nhập CaChepPixel.", this);
                return;
            }
            swimming = new Sprite[KoiFrames*KoiVarieties];
            for (int row = 0; row < KoiVarieties; row++)
            for (int i = 0; i < KoiFrames; i++)
            {
                Rect area = new(i*w, koiSheet.height-(row+1)*h, w, h);
                var sprite = Sprite.Create(koiSheet, area, new Vector2(.5f,.5f), 38f, 0, SpriteMeshType.FullRect);
                sprite.name = $"CaChepPixel/{row}/{i}";
                swimming[row*KoiFrames+i] = sprite;
            }
        }

        private void OnDestroy()
        {
            if (swimming != null)
                foreach (Sprite pose in swimming) if (pose) Destroy(pose);
        }

        private void UpdateFish(float dt)
        {
            foreach (Fish f in fish)
            {
                if (f.rest > 0f)
                {
                    f.rest -= dt;
                }
                else
                {
                    Vector2 to = f.target - f.pos;
                    if (to.magnitude < 0.3f)
                    {
                        f.target = InWater(f.pond, null);
                        if (UnityEngine.Random.value < 0.35f)
                            f.rest = UnityEngine.Random.Range(0.8f, 2.5f);
                    }
                    float want = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
                    f.heading = Mathf.MoveTowardsAngle(f.heading, want, 110f * dt);
                    float rad = f.heading * Mathf.Deg2Rad;
                    f.pos = KeepInWater(f.pond, f.pos + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * (f.speed * dt));
                }
                // a ring spreads from the fish now and then, more often while it swims
                f.nextRipple -= dt;
                if (f.nextRipple <= 0f)
                {
                    f.nextRipple = f.rest > 0f ? UnityEngine.Random.Range(2.5f, 5f) : UnityEngine.Random.Range(1.1f, 2.6f);
                    float nose = f.heading * Mathf.Deg2Rad;
                    Vector2 at2 = f.pond.centre + f.pos + new Vector2(Mathf.Cos(nose), Mathf.Sin(nose)) * 0.22f;
                    SpawnRipple(at2, f.pond.level, UnityEngine.Random.Range(0.8f, 1.15f), 1.6f, 0.4f);
                }
                if (swimming != null)
                {
                    float fps = f.rest > 0 ? 4f : 8f + f.speed * 14f;
                    f.stroke = Mathf.Repeat(f.stroke + dt*fps, KoiFrames);
                    int frame = (int)f.stroke;
                    if (frame != f.frame)
                    {
                        f.frame = frame;
                        f.sr.sprite = swimming[f.variety*KoiFrames+frame];
                    }
                }
                float wiggle = swimming != null || f.rest > 0f ? 0f : Mathf.Sin(Time.time * 9f + f.pos.x) * 6f;
                Vector3 at = Place(f.pond.centre, f.pos.x, f.pond.level + 0.015f, f.pos.y);
                Quaternion turn;
                if (upright)
                {
                    // lying on the water, nose along the heading
                    turn = TongMonView.GroundRotation * Quaternion.Euler(90f, 0f, 0f) *
                           Quaternion.Euler(0f, 0f, f.heading + wiggle);
                }
                else
                {
                    float rad = f.heading * Mathf.Deg2Rad;
                    turn = Quaternion.Euler(0f, 0f, Mathf.Atan2(Mathf.Sin(rad) * 0.5f, Mathf.Cos(rad)) * Mathf.Rad2Deg + wiggle);
                }
                f.sr.transform.SetPositionAndRotation(at, turn);
            }
        }

        /// <summary>A random point of open water: inside the bank, outside the island.</summary>
        private static Vector2 InWater(Pond pond, System.Random rnd)
        {
            for (int attempt = 0; attempt < 40; attempt++)
            {
                float u = rnd != null ? (float)rnd.NextDouble() : UnityEngine.Random.value;
                float v = rnd != null ? (float)rnd.NextDouble() : UnityEngine.Random.value;
                var p = new Vector2((u * 2f - 1f) * pond.radii.x, (v * 2f - 1f) * pond.radii.y);
                if (Ellipse(p, Vector2.zero, pond.radii) <= 0.8f &&
                    (pond.islandRadii == Vector2.zero || Ellipse(p, pond.islandOffset, pond.islandRadii) >= 1.15f))
                    return p;
            }
            return new Vector2(0f, -pond.radii.y * 0.6f);
        }

        private static Vector2 KeepInWater(Pond pond, Vector2 p)
        {
            float m = Ellipse(p, Vector2.zero, pond.radii);
            if (m > 0.86f)
                p *= 0.86f / m;
            if (pond.islandRadii != Vector2.zero)
            {
                Vector2 q = p - pond.islandOffset;
                float k = Ellipse(q, Vector2.zero, pond.islandRadii);
                if (k < 1.08f && k > 0.0001f)
                    p = pond.islandOffset + q * (1.08f / k);
            }
            return p;
        }

        /// <summary>How far out a point is on an ellipse's scale: 1 on its edge.</summary>
        private static float Ellipse(Vector2 p, Vector2 centre, Vector2 radii) =>
            new Vector2((p.x - centre.x) / Mathf.Max(radii.x, 0.01f), (p.y - centre.y) / Mathf.Max(radii.y, 0.01f)).magnitude;

        // ------------------------------------------------------------------ fireflies

        private void UpdateFireflies(float now, float dark)
        {
            float shown = Mathf.InverseLerp(0.35f, 0.9f, dark);
            foreach (Firefly f in flies)
            {
                if (shown <= 0.01f)
                {
                    if (f.sr.enabled)
                        f.sr.enabled = false;
                    continue;
                }
                f.sr.enabled = true;
                float s = f.seed;
                // drifting over the grass, about a man's height up
                float east = (Mathf.PerlinNoise(s, now * 0.18f) - 0.5f) * 3.2f;
                float north = (Mathf.PerlinNoise(s + 7.3f, now * 0.18f) - 0.5f) * 2.2f;
                float up = 0.6f + Mathf.PerlinNoise(s + 3.1f, now * 0.23f) * 1.2f;
                f.sr.transform.position = Place(f.home, east, up, north);
                float blink = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(now * (1.3f + (s % 1f)) + s * 3f), 3f);
                f.sr.color = new Color(0.82f, 1f, 0.42f, shown * (0.15f + 0.85f * blink));
            }
        }

        // ------------------------------------------------------------------ birds

        private void UpdateBirds(float now, float dt, float dark)
        {
            if (!birds || view == null)
                return;
            if (flock == null)
            {
                flock = new Flock { root = new GameObject("Đàn chim").transform, birds = new SpriteRenderer[5] };
                flock.root.SetParent(transform, false);
                for (int i = 0; i < flock.birds.Length; i++)
                {
                    flock.birds[i] = NewSprite("Chim", upright ? AmbienceSprites.Crane(0) : AmbienceSprites.Bird[0], BirdOrder, null);
                    flock.birds[i].transform.SetParent(flock.root, false);
                    flock.birds[i].transform.localRotation = Quaternion.identity;
                    flock.birds[i].color = upright ? Color.white : new Color(0.13f, 0.13f, 0.16f, 0.9f);
                    flock.birds[i].enabled = false;
                }
            }

            // the flock crosses a plane facing the camera: in front of every roof in the 3D view
            Transform eye = view.transform;
            float halfH = view.orthographicSize, halfW = halfH * view.aspect;
            Vector3 centre = upright ? eye.position + eye.forward * SkyDistance : new Vector3(eye.position.x, eye.position.y, 0f);
            if (!flock.flying)
            {
                if (now < nextFlock || dark > 0.5f)
                    return;
                // in from one side of the view, out the other, a little slanted
                float dir = UnityEngine.Random.value < 0.5f ? 1f : -1f;
                float y = UnityEngine.Random.Range(-halfH * 0.6f, halfH * 0.6f);
                flock.root.SetPositionAndRotation(centre + eye.right * (-dir * (halfW + 2f)) + eye.up * y, eye.rotation);
                flock.velocity = eye.right * (dir * UnityEngine.Random.Range(3.2f, 4.4f)) +
                                 eye.up * UnityEngine.Random.Range(-0.6f, 0.6f);
                int count = UnityEngine.Random.Range(2, flock.birds.Length + 1);
                for (int i = 0; i < flock.birds.Length; i++)
                {
                    SpriteRenderer b = flock.birds[i];
                    b.enabled = i < count;
                    // a loose V behind the leader
                    int rank = (i + 1) / 2, side = i % 2 == 0 ? 1 : -1;
                    b.transform.localPosition = new Vector3(-dir * rank * 0.7f, side * rank * 0.45f, 0f);
                    b.flipX = dir < 0f;
                }
                flock.phase = UnityEngine.Random.value * 10f;
                flock.flying = true;
                return;
            }

            flock.root.position += flock.velocity * dt;
            for (int i = 0; i < flock.birds.Length; i++)
            {
                SpriteRenderer b = flock.birds[i];
                if (!b.enabled)
                    continue;
                float phase = Mathf.Repeat(now*(upright ? 1.65f : 7f) + i*.37f + flock.phase,1f);
                b.sprite = upright ? AmbienceSprites.Crane(Mathf.FloorToInt(phase*8)%8)
                    : AmbienceSprites.Bird[phase<.5f ? 0 : 1];
            }
            if (Mathf.Abs(Vector3.Dot(flock.root.position - centre, eye.right)) > halfW + 6f)
            {
                flock.flying = false;
                foreach (SpriteRenderer b in flock.birds)
                    b.enabled = false;
                nextFlock = now + UnityEngine.Random.Range(18f, 40f);
            }
        }

        // ------------------------------------------------------------------ ripples

        private void SpawnRipple(Vector2 ground, float level, float size, float life, float strength)
        {
            Ripple r = ripples[nextRippleSlot];
            nextRippleSlot = (nextRippleSlot + 1) % ripples.Length;
            r.ground = ground;
            r.level = level;
            r.size = size;
            r.life = life;
            r.strength = strength;
            r.born = Time.time;
            r.sr.enabled = true;
        }

        private void UpdateRipples(float now)
        {
            foreach (Ripple r in ripples)
            {
                if (!r.sr.enabled)
                    continue;
                float t = (now - r.born) / r.life;
                if (t >= 1f)
                {
                    r.sr.enabled = false;
                    continue;
                }
                // spreads fast at first, then slows; fades as it widens
                float grow = 1f - (1f - t) * (1f - t);
                float size = Mathf.Lerp(0.12f, r.size, grow);
                if (upright)
                {
                    r.sr.transform.SetPositionAndRotation(Place(r.ground, 0f, r.level + 0.01f, 0f),
                        TongMonView.GroundRotation * Quaternion.Euler(90f, 0f, 0f));
                    r.sr.transform.localScale = new Vector3(size, size, 1f);
                }
                else
                {
                    r.sr.transform.SetPositionAndRotation(Place(r.ground, 0f, r.level, 0f), Quaternion.identity);
                    r.sr.transform.localScale = new Vector3(size, size * 0.5f, 1f);
                }
                r.sr.color = new Color(0.92f, 0.97f, 1f, r.strength * (1f - t) * Mathf.Clamp01(t * 8f));
            }
        }

        // ------------------------------------------------------------------ waterfalls

        private void UpdateFalls(float now, float dt)
        {
            for (int w = 0; w < waterfalls.Length; w++)
            {
                Falls f = waterfalls[w];
                if (upright)
                {
                    UpdateFallsFoot(w, f, now, dt);
                    continue;
                }
                float drop = f.top.y - f.bottom.y;
                for (int k = 0; k < streaks[w].Length; k++)
                {
                    SpriteRenderer s = streaks[w][k];
                    // each streak falls from the lip to the foam, then starts again somewhere else across the falls
                    float speed = 3.2f + (k % 4) * 0.5f;
                    float cycleTime = drop / speed + 0.25f;
                    float t = Mathf.Repeat(now + k * 0.37f, cycleTime) / cycleTime;
                    float lane = Mathf.Repeat(k * 0.618f + Mathf.Floor((now + k * 0.37f) / cycleTime) * 0.29f, 1f) - 0.5f;
                    float widen = Mathf.Lerp(1f, 1.35f, t);
                    var p = new Vector2(f.top.x + lane * f.width * widen, f.top.y - drop * t);
                    s.transform.position = p;
                    s.transform.localScale = new Vector3(1.2f, Mathf.Lerp(0.8f, 1.6f, t), 1f);
                    s.color = new Color(1f, 1f, 1f, 0.55f * Mathf.Sin(t * Mathf.PI));
                }

                Spawn(mist[w], now, 1.8f, 0.6f);
                foreach (Puff p in mist[w])
                {
                    float t = (now - p.born) / p.life;
                    if (t >= 1f)
                    {
                        p.sr.enabled = false;
                        continue;
                    }
                    float x = p.drift * f.width * 1.2f + p.drift * t * 1.5f;
                    p.sr.transform.position = new Vector3(f.bottom.x + x, f.bottom.y + 0.15f + t * 0.8f, 0f);
                    float size = Mathf.Lerp(0.4f, 1.3f, t);
                    p.sr.transform.localScale = new Vector3(size, size * 0.7f, 1f);
                    p.sr.color = new Color(0.95f, 0.98f, 1f, 0.35f * Mathf.Sin(t * Mathf.PI));
                }
            }
        }

        /// <summary>Spray arcs away from the impact point as ripples spread downstream.</summary>
        private void UpdateFallsFoot(int w, Falls f, float now, float dt)
        {
            fallsRippleWait[w] -= dt;
            if (fallsRippleWait[w] <= 0f)
            {
                fallsRippleWait[w] = UnityEngine.Random.Range(0.18f, 0.4f);
                var at = new Vector2(f.bottom.x + UnityEngine.Random.Range(-0.5f, 0.5f) * f.width,
                    f.bottom.y - UnityEngine.Random.Range(0.1f, 0.9f));
                SpawnRipple(at, f.level, UnityEngine.Random.Range(0.9f, 1.5f), 1.3f, 0.45f);
            }

            Spawn(mist[w], now, .76f, .6f);
            Vector3 inFront = TongMonView.TowardCamera * 0.6f;
            foreach (Puff p in mist[w])
            {
                float t = (now - p.born) / p.life;
                if (t >= 1f)
                {
                    p.sr.enabled = false;
                    continue;
                }
                float x = p.drift * (f.width * .92f + t * .92f);
                float rise = 4*t*(1-t)*p.life;
                p.sr.transform.position = Place(f.bottom, x, f.level + .24f + rise, -.28f*t) + inFront;
                p.sr.transform.localScale = new Vector3(.72f, .72f, 1f);
                p.sr.color = new Color(.9f, 1f, 1f, .92f * Mathf.Sin(t * Mathf.PI));
            }
        }

        // ------------------------------------------------------------------ helpers

        private SpriteRenderer NewSprite(string name, Sprite sprite, int order, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            // standing sprites face the camera; koi turn themselves every frame
            go.transform.rotation = facing;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            if (material != null)
                sr.sharedMaterial = material;
            else if (litMaterial != null)
                sr.sharedMaterial = litMaterial;
            return sr;
        }
    }
}
