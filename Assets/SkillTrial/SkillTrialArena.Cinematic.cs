using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.SkillTrial
{
    internal enum ArtForm { None, Sword, Phoenix, Thunder, Forge, Tiger, Eclipse, Seal, Quake, Sanctuary, Lotus }

    public sealed partial class SkillTrialArena
    {
        private RectTransform stageFrame;
        private RawImage liveView;
        private Material radiance;
        private AudioSource resonance;
        private float recovery, peakAt, windup;
        private Vector2 focus;
        private ArtForm form;

        private void CreateLens(RawImage view, GameObject display)
        {
            liveView = view;
            var shader = Resources.Load<Shader>("SkillTrial/CelestialImpact");
            if (shader && shader.isSupported) radiance = new Material(shader);
            if (!FindAnyObjectByType<AudioListener>()) display.AddComponent<AudioListener>();
            resonance = display.AddComponent<AudioSource>();
            resonance.playOnAwake = false;
            resonance.volume = .64f;
        }

        private void EndArt()
        {
            form = ArtForm.None;
            recovery = 0;
            accentAt=-10;
            liveView.material = null;
            arena.anchoredPosition = Vector2.zero;
            arena.localScale = Vector3.one;
            swordFx.ClearFinale();
        }

        private (ArtForm Style, float Lead, Color Light) ArtProfile(string id) =>
            id switch
            {
                TrialRelics.Myriad => (ArtForm.Sword, TrialRelics.Finish, new Color(1,.31f,.14f)),
                "CP15-2" => (ArtForm.Sword, 3.69f, new Color(1,.82f,.21f)),
                "CP14-1" => (ArtForm.Sword, .48f, new Color(1,.51f,.09f)),
                "CP17-2" => (ArtForm.Phoenix, .64f, new Color(1,.12f,.014f)),
                "CP20-1" => (ArtForm.Lotus, .62f, new Color(.07f,1f,.52f)),
                "CP23-2" => (ArtForm.Thunder, .61f, new Color(.37f,.41f,1)),
                "CP29-2" => (ArtForm.Forge, .59f, new Color(.15f,.72f,1)),
                "CP30-2" => (ArtForm.Forge, .62f, new Color(1,.44f,.045f)),
                "CP35-2" when petKind == null || petKind == "Tiger" => (ArtForm.Tiger, .58f, new Color(1,.33f,.022f)),
                "CP35-2" => (ArtForm.Lotus, .58f, new Color(.1f,.82f,.79f)),
                "CP39-1" => (ArtForm.Eclipse, .26f, new Color(.64f,.13f,1)),
                "CP43-2" => (ArtForm.Seal, .52f, new Color(1,.086f,.01f)),
                "CP49-2" => (ArtForm.Quake, .54f, new Color(1,.46f,.065f)),
                "CP50-1" => (ArtForm.Sanctuary, .62f, new Color(1,.72f,.12f)),
                _ => (ArtForm.None, 0, Color.clear)
            };

        private void BeginArt(TrialSkill skill, Vector2 point, Vector2 dir)
        {
            // Delay only the large casts. Existing sword contacts still own their hit timing.
            var (style, lead, light) = ArtProfile(skill.id);
            if (style == ArtForm.None) return;
            if (skill.mode == "Detonate") point = zone.Point;
            if (skill.kind == "ignite") point = Dummy;
            if (skill.kind is "burst" or "shock") point = player;
            if (skill.kind == "beast_burst" && petKind == "Turtle") point = aimManual && Vector2.Distance(pointer, Ally) <= 87 ? Ally : player;
            if (skill.id is "CP14-1" or "CP39-1")
            {
                var move = SwordMoves[skill.id];
                Vector2 delta = Dummy - player;
                point = delta.magnitude <= move.Reach + move.Step + HitRadius && Vector2.Dot(dir,delta.normalized) >= move.Alignment
                    ? Dummy : Clamp(player + dir * (move.Step + move.Reach));
            }
            if (skill.id == "CP15-2")
            {
                Vector2 delta = Dummy - player;
                if (delta.magnitude <= Metres(skill.range) + HitRadius &&
                    (delta.magnitude <= HitRadius || Vector2.Dot(dir,delta.normalized) >= .7071f)) point = Dummy;
                else point = Clamp(player + dir * Metres(skill.range));
                lead += Mathf.Clamp((Vector2.Distance(player,point) - 26)/680f,.27f,.74f);
            }

            form = style;
            windup = lead;
            focus = point;
            peakAt = Now + lead;
            recovery = skill.id == TrialRelics.Myriad ? Now + TrialRelics.LandedAt : peakAt + .15f;
            liveView.material = radiance;
            if (radiance)
            {
                radiance.SetVector("_Focus",new Vector4(focus.x, focus.y, (int)style, skill.id==TrialRelics.Myriad ? 1 : 0));
                radiance.SetVector("_Hue",light);
            }
            swordFx.Finale(style, player, point, light, peakAt, lead, skill.id);
            var clip = Resources.Load<AudioClip>("SkillTrial/Resonance/" + skill.id);
            if (clip) resonance.PlayOneShot(clip);
        }

        private float accentAt=-10;
        private Vector2 accentPoint;
        private void Accent(TrialSkill skill, Vector2 from, Vector2 to)
        {
            swordFx.Stroke(skill,from,to,Now);
            var sound=Resources.Load<AudioClip>("SkillTrial/Resonance/"+skill.id);
            if(sound) resonance.PlayOneShot(sound);
            accentAt = Now;
            accentPoint = to;
            if (radiance)
            {
                var c = skill.kind switch
                {
                    "ice" or "water" or "crane" or "stream" => new Color(.1f,.64f,1),
                    "stagger" or "flame_aura" or "tiger" => new Color(1,.33f,.08f),
                    "glyph" or "beacon" or "heal" => new Color(1,.74f,.16f),
                    _ => Tint
                };
                radiance.SetVector("_AccentHue", c);
            }
        }

        private void UpdateLens()
        {
            if (form == ArtForm.None)
            {
                float age=Now-accentAt;
                if(age<1.24f && radiance)
                {
                    liveView.material=radiance;
                    radiance.SetVector("_Accent",new Vector4(accentPoint.x,accentPoint.y,age,1));
                }
                else if(liveView.material==radiance) liveView.material=null;
                return;
            }
            if(radiance) radiance.SetVector("_Accent",Vector4.zero);
            float t = Now - peakAt;
            if (t >= 1.42f) { EndArt(); return; }
            float charge = t < 0 ? SmoothStep(0,1,1+t/Min(.76f,windup)) : 0;
            float decay = t < 0 ? 0 : 1-SmoothStep(0,1,t/1.42f);
            float intensity = charge + decay;
            float kick = t >= 0 ? Exp(-t*8) : 0;
            // Only the world moves. HUD and control targets stay in screen space.
            float zoom = .107f*intensity + .056f*kick;
            Vector2 shake = new Vector2(Sin(89*t+1),Cos(73*t)) * (kick*7);
            Vector2 pan = -(focus + Vector2.up*38)*zoom + shake;
            pan.x = Mathf.Clamp(pan.x,-500*zoom,500*zoom);
            pan.y = Mathf.Clamp(pan.y,-280*zoom,280*zoom);
            if (stage.Relics.MyriadActive)
            {
                zoom = 0;
                pan = Vector2.zero;
            }
            arena.localScale = Vector3.one * (1+zoom);
            arena.anchoredPosition = pan;
            if (radiance) radiance.SetVector("_Pulse",new Vector4(t,intensity,charge,decay));
        }
    }
}



