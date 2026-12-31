using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.SkillTrial
{
    internal enum ArtForm { None, Sword, Phoenix, Thunder, Forge, Tiger, Eclipse, Seal, Quake, Sanctuary, Lotus, Mountain }

    public sealed partial class SkillTrialArena
    {
        private RectTransform stageFrame;
        private RawImage liveView;
        private AudioSource resonance;
        private float recovery, peakAt, windup;
        private Vector2 focus;
        private ArtForm form;

        private void CreateLens(RawImage view, GameObject display)
        {
            liveView = view;
            if (!FindAnyObjectByType<AudioListener>()) display.AddComponent<AudioListener>();
            resonance = display.AddComponent<AudioSource>();
            resonance.playOnAwake = false;
            resonance.pitch = SkillTempo.Rate;
            resonance.volume = .64f;
        }

        private void EndArt()
        {
            if(form==ArtForm.Mountain && Now<peakAt) resonance.Stop();
            form = ArtForm.None;
            recovery = 0;
            liveView.material = null;
            ResetScrollLens();
        }

        private (ArtForm Style, float Lead, Color Light) ArtProfile(string id) =>
            id switch
            {
                TrialRelics.Myriad => (ArtForm.Sword, TrialRelics.Finish, new Color(1,.31f,.14f)),
                MountainArt.Id => (ArtForm.Mountain, state.Mountain.Lead, new Color(1,.72f,.21f)),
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
                "CP43-2" => (ArtForm.None, ThanhQuang.SealIgnition, Color.clear),
                ThanhQuang.EmperorId => (ArtForm.Seal, ThanhQuang.EmperorFall, new Color(1,.19f,.027f)),
                "CP49-2" => (ArtForm.Quake, .54f, new Color(1,.46f,.065f)),
                "CP50-1" => (ArtForm.Sanctuary, .62f, new Color(1,.72f,.12f)),
                _ => (ArtForm.None, 0, Color.clear)
            };

        private void BeginArt(TrialSkill skill, Vector2 point, Vector2 dir)
        {
            // Delay only the large casts. Existing sword contacts still own their hit timing.
            var (style, lead, light) = ArtProfile(skill.id);
            if (lead<=0) return; // Ordinary seals can have windup without an ultimate lens.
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
            recovery = skill.id switch
            {
                TrialRelics.Myriad => Now + TrialRelics.LandedAt,
                MountainArt.Id => Now + state.Mountain.Length,
                ThanhQuang.EmperorId or "CP43-2" => peakAt + ThanhQuang.RuneRecovery(skill.id),
                _ => peakAt + .15f
            };
            if(style==ArtForm.Mountain && !state.Mountain.Ultimate) return;
            var clip = Resources.Load<AudioClip>("SkillTrial/Resonance/" + skill.id);
            if (clip) resonance.PlayOneShot(clip);
        }

        private void Accent(TrialSkill skill, Vector2 from, Vector2 to)
        {
            var sound=Resources.Load<AudioClip>("SkillTrial/Resonance/"+skill.id);
            if(sound) resonance.PlayOneShot(sound);
        }

        private void UpdateLens()
        {
            if (form == ArtForm.None)
            {
                // Keep the existing recovery for non-cinematic casts.
                if(inkSkill!=null && (inkSkill.id=="CP23-1" || ThanhQuang.Force(inkSkill.id)>0))
                    arena.anchoredPosition=TrialState.PixelsPerMetre*ThanhQuang.Recoil(inkSkill.id,
                        Now-inkStarted,inkFinish-inkStarted,inkImpact-inkStarted);
                return;
            }
            float t = Now - peakAt;
            if (t >= (form==ArtForm.Seal?ThanhQuang.EmperorTail:1.42f) || (form==ArtForm.Mountain && Now>=recovery)) { EndArt(); return; }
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
            if (form==ArtForm.Seal)
            {
                float elapsed=t+windup;
                zoom=.067f*ThanhQuang.EmperorClose(elapsed)+.032f*ThanhQuang.EmperorShock(elapsed);
                pan=-(focus+Vector2.up*85)*zoom+TrialState.PixelsPerMetre*ThanhQuang.EmperorRecoil(elapsed);
            }
            else if (form==ArtForm.Mountain)
            {
                zoom=(state.Mountain.Ultimate?.068f:.026f)*kick;
                pan=shake*(state.Mountain.Ultimate?2.35f:.85f)-focus*zoom;
            }
            else if (stage.Relics.MyriadActive)
            {
                // Hold the seal in view during the volley, then punch in on contact.
                zoom=.085f*decay+.035f*kick;
                float wave=t>=0?Exp(-5*t):0;
                var jolt=new Vector2(14*Sin(95*t+1),23*Cos(74*t))*wave;
                pan=jolt-focus*zoom;
            }
            arena.localScale = Vector3.one * (1+zoom);
            arena.anchoredPosition = pan;
        }
    }
}



