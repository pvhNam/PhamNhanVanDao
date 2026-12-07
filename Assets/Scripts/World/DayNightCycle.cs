using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Day and night for the map. One in-game day (24 hours) lasts <see cref="dayLengthSeconds"/> of play.
    /// Dawn and dusk pass through warm twilight colours; at night the global light dims, the lamps and glow
    /// layers come up and the baked shadows fade. N jumps straight to the coming night or morning.
    /// </summary>
    public sealed class DayNightCycle : MonoBehaviour
    {
        [SerializeField] private Light2D globalLight;
        [SerializeField] private Light2D[] nightLights = new Light2D[0];
        [SerializeField] private SpriteRenderer[] glowLayers = new SpriteRenderer[0];
        [SerializeField] private SpriteRenderer[] shadows = new SpriteRenderer[0];
        [SerializeField, HideInInspector] private float[] lampIntensity;
        [SerializeField, HideInInspector] private float[] shadowAlpha;

        [Header("Time")]
        [SerializeField] private bool autoCycle = true;
        [Tooltip("Real seconds for one whole in-game day (24 hours).")]
        [SerializeField, Min(10f)] private float dayLengthSeconds = 600f;
        [SerializeField, Range(0f, 24f)] private float startHour = 8f;
        [Tooltip("Hours of dawn: x = first light, y = full day.")]
        [SerializeField] private Vector2 dawn = new Vector2(5f, 7f);
        [Tooltip("Hours of dusk: x = sunset begins, y = full night.")]
        [SerializeField] private Vector2 dusk = new Vector2(17.5f, 19.5f);
        [Tooltip("Show the time panel under the minimap while playing.")]
        [SerializeField] private bool showClock = true;

        [Header("Day")]
        [SerializeField] private Color dayColor = new Color(1f, 0.97f, 0.92f);
        [SerializeField, Min(0f)] private float dayIntensity = 1f;
        [SerializeField, Range(0f, 1f)] private float dayGlow = 0.15f;

        [Header("Twilight")]
        [SerializeField] private Color duskColor = new Color(1f, 0.6f, 0.36f);
        [SerializeField] private Color dawnColor = new Color(1f, 0.74f, 0.66f);
        [SerializeField, Range(0f, 1f)] private float twilightStrength = 0.75f;

        [Header("Night")]
        [SerializeField] private Color nightColor = new Color(0.42f, 0.5f, 0.78f);
        [SerializeField, Min(0f)] private float nightIntensity = 0.32f;
        [SerializeField, Range(0f, 1f)] private float nightShadow = 0.15f;

        [Tooltip("Seconds the light takes to catch up after a jump with N.")]
        [SerializeField, Min(0.01f)] private float skipSeconds = 2.5f;

        private float hour;
        private float night;       // what is shown: 0 = full day, 1 = full night
        private float direction = 1f; // > 0 getting darker (dusk colours), < 0 getting lighter (dawn colours)
        private InputAction skip;

        /// <summary>In-game hour, 0 to 24.</summary>
        public float Hour => hour;

        /// <summary>How dark it is right now, 0 = day, 1 = night.</summary>
        public float Darkness => night;

        public bool IsNight => TargetNight(hour) >= 0.5f;
        public bool IsDawn => hour >= dawn.x && hour < dawn.y;
        public bool IsDusk => hour >= dusk.x && hour < dusk.y;

        private void Awake()
        {
            skip = new InputAction("Skip to night or morning", InputActionType.Button, "<Keyboard>/n");
            skip.performed += _ => SkipToNext();
        }

        private void OnEnable()
        {
            CacheDefaults();
            SetHour(startHour);
            skip?.Enable();
        }

        private void Start()
        {
            if (showClock && Application.isPlaying)
                DayNightClock.Attach(this);
        }

        private void OnDisable()
        {
            skip?.Disable();
        }

        private void OnDestroy()
        {
            skip?.Dispose();
        }

        private void Update()
        {
            if (autoCycle)
                hour = Mathf.Repeat(hour + Time.deltaTime * 24f / dayLengthSeconds, 24f);

            float target = TargetNight(hour);
            if (Mathf.Approximately(night, target))
                return;
            float before = night;
            night = Mathf.MoveTowards(night, target, Time.deltaTime / skipSeconds);
            direction = night >= before ? 1f : -1f;
            Apply();
        }

        /// <summary>Jump to the coming night (from day) or the coming morning (from night); the light follows over a moment.</summary>
        public void SkipToNext()
        {
            hour = IsNight ? dawn.y : dusk.y;
        }

        /// <summary>Wire the scene objects and remember the lamps' full brightness and the shadows' opacity.</summary>
        public void Configure(Light2D global, Light2D[] lamps, SpriteRenderer[] glows, SpriteRenderer[] shadowSprites)
        {
            globalLight = global;
            nightLights = lamps;
            glowLayers = glows;
            shadows = shadowSprites;
            lampIntensity = null;
            shadowAlpha = null;
            CacheDefaults();
        }

        /// <summary>Jump straight to midday or midnight (also works in edit mode, e.g. for screenshots).</summary>
        public void SetNight(bool value)
        {
            SetHour(value ? 0f : 12f);
        }

        /// <summary>Jump straight to an hour and show its light at once (also works in edit mode).</summary>
        public void SetHour(float value)
        {
            CacheDefaults();
            hour = Mathf.Repeat(value, 24f);
            night = TargetNight(hour);
            direction = IsDawn ? -1f : 1f;
            Apply();
        }

        /// <summary>Darkness the hour asks for: 0 in the day, 1 at night, a ramp through dawn and dusk.</summary>
        private float TargetNight(float h)
        {
            if (h >= dawn.y && h < dusk.x)
                return 0f;
            if (h >= dawn.x && h < dawn.y)
                return 1f - Mathf.InverseLerp(dawn.x, dawn.y, h);
            if (h >= dusk.x && h < dusk.y)
                return Mathf.InverseLerp(dusk.x, dusk.y, h);
            return 1f;
        }

        private void CacheDefaults()
        {
            if (lampIntensity == null || lampIntensity.Length != nightLights.Length)
            {
                lampIntensity = new float[nightLights.Length];
                for (int i = 0; i < nightLights.Length; i++)
                    lampIntensity[i] = nightLights[i] != null ? nightLights[i].intensity : 0f;
            }
            if (shadowAlpha == null || shadowAlpha.Length != shadows.Length)
            {
                shadowAlpha = new float[shadows.Length];
                for (int i = 0; i < shadows.Length; i++)
                    shadowAlpha[i] = shadows[i] != null ? shadows[i].color.a : 1f;
            }
        }

        private void Apply()
        {
            float t = night;
            float sky = t * t * (3f - 2f * t);
            // lamps are lit while the sky is still glowing, and are fully up a little before full night
            float lamps = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.8f, t));
            // warm colour peaks half way through dawn or dusk
            float twilight = Mathf.Sin(Mathf.PI * t) * twilightStrength;

            if (globalLight != null)
            {
                Color baseColor = Color.Lerp(dayColor, nightColor, sky);
                globalLight.color = Color.Lerp(baseColor, direction < 0f ? dawnColor : duskColor, twilight);
                globalLight.intensity = Mathf.Lerp(dayIntensity, nightIntensity, sky);
            }
            for (int i = 0; i < nightLights.Length; i++)
            {
                if (nightLights[i] == null)
                    continue;
                nightLights[i].intensity = lampIntensity[i] * lamps;
                nightLights[i].enabled = lamps > 0.001f;
            }
            for (int i = 0; i < glowLayers.Length; i++)
            {
                if (glowLayers[i] == null)
                    continue;
                Color c = glowLayers[i].color;
                c.a = Mathf.Lerp(dayGlow, 1f, lamps);
                glowLayers[i].color = c;
            }
            for (int i = 0; i < shadows.Length; i++)
            {
                if (shadows[i] == null)
                    continue;
                Color c = shadows[i].color;
                c.a = shadowAlpha[i] * Mathf.Lerp(1f, nightShadow, sky);
                shadows[i].color = c;
            }
        }
    }
}
