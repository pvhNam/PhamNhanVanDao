using PhamNhanVanDao.SkillTrial;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

namespace PhamNhanVanDao.World
{
    // One bounded set of sources for the baked depth map and the 2D sprite renderer.
    // Always collect in TongMonView coordinates, before sprite sorting/depth biases.
    internal sealed class SkillRadiance : System.IDisposable
    {
        private const int Limit = 8; // SkillRadiance.hlsl
        private static readonly int CountId = Shader.PropertyToID("_SectLightCount");
        private static readonly int PointId = Shader.PropertyToID("_SectLightPoint");
        private static readonly int RgbId = Shader.PropertyToID("_SectLightRGB");
        private readonly Vector4[] points = new Vector4[Limit];
        private readonly Vector4[] colors = new Vector4[Limit];
        private readonly Light2D[] lamps = new Light2D[Limit];
        private readonly int[] layers = System.Array.ConvertAll(SortingLayer.layers, layer => layer.id);
        private readonly Transform root;
        private Material glow, normal;
        private int used, active;
        private float night;
        private Vector3 hero;
        private Color tint;
        internal bool Night => night > .001f;

        internal SkillRadiance(Transform root) => this.root = root;

        // Only for default SpriteRenderers. Keep the filtering on held weapons
        // and the separate cinematic/sky materials intact.
        internal void Shade(SpriteRenderer part, bool emit = true)
        {
            if (!normal) normal = part.sharedMaterial;
            if (Night && emit && !glow)
                glow = new Material(Resources.Load<Shader>("SkillTrial/SkillRadiance"));
            var material = Night && emit ? glow : normal;
            if (part.sharedMaterial != material) part.sharedMaterial = material;
        }

        private static Color Tint(TrialSkill skill) =>
            skill.IsFlame ? skill.FlameTint :
            ThanhQuang.Supports(skill.id) ? ThanhQuang.Radiance(skill.id) :
                SectArts.Clips[skill.id].Light(SectArts.Tint(skill.group));

        internal Color Tone(TrialSkill skill, Color day)
        {
            if (!Night) return day;
            var color = Color.Lerp(day, Tint(skill), night);
            color.a = day.a;
            return color;
        }

        private static float Pulse(float dt, float decay)
        {
            if (dt < 0) return SmoothStep(0, 1, 1 + dt / .085f);
            float left = 1 - Clamp01(dt / decay);
            return left * left;
        }

        internal void Begin(float darkness, SectCombat combat, Vector3 feet)
        {
            used = 0;
            night = SmoothStep(0, 1, darkness);
            if (!Night) return;
            hero = feet + TongMonView.ToView(Vector2.zero, .65f);
            if (combat.Casting)
            {
                tint = Tint(combat.Skill);
                if (!combat.Myriad) Cast(combat);
            }
            else if (combat.Active)
                Add(hero, SectArts.Clips["basic-thrust"].Light(Color.yellow), 2.15f,
                    .53f * SectCombat.Extension(combat.Move, combat.Phase));

            if(combat.RecoilUntil>Time.time)Add(hero,new Color(1,.09f,.17f),3.7f,(combat.RecoilUntil-Time.time)*2.4f);
            else if(combat.CounterUntil>Time.time)Add(hero,new Color(1,.86f,.44f),3.9f,(combat.CounterUntil-Time.time)*2.8f);
            if(combat.Skill?.IsLotus==true)Add(hero,new Color(1,.66f,.2f),3.8f,
                .38f+.64f*Pulse(combat.Age-NineLotus.Release,.54f));
            foreach(var z in combat.LotusFields)GroundFire(z.Center,z.Seconds);
            for(int i=0;i<combat.Rivals.Count;i++)
            {
                var remote=combat.Rivals[i];
                var f=remote.Flight;
                if(f.lotusGround!=null)
                    foreach(var z in f.lotusGround)GroundFire(new Vector2(z.x,z.y),z.seconds+remote.SnapshotAge);
                if(f.activeFire==0 || f.fireCast<=0)continue;
                OpposingFire(f.activeFire-1,new Vector2(f.fireX,f.fireY),new Vector2(f.fireToX,f.fireToY),
                    remote.FlightAge,f.fireStrike);
            }
            var clash=combat.FireDuel;
            if(clash.Mutual && combat.ClashAge<.55f)
                Add(TongMonView.GroundPoint(new Vector2(clash.clashX,clash.clashY))+Vector3.up*1.1f,
                    Color.Lerp(FlameVfx.Tone(clash.clashWinner-1),FlameVfx.Tone(clash.clashLoser-1),.5f),
                    4.15f,1.86f*Pulse(combat.ClashAge,.52f));
            if (combat.Manifesting)
            {
                var form = combat.Mountain;
                Add(hero, Tint(form.Art), 4.4f, form.Presence * (.64f + .09f * Sin(form.Age * 5)
                    + Pulse(form.Age - 1.36f, .77f)));
            }
            if (combat.Field != null)
                Add(TongMonView.GroundPoint(combat.FieldPoint), Tint(combat.Field), combat.Radius * 1.35f + .68f,
                    (.51f + .1f * Sin(Time.time * 4)) * Clamp01((combat.FieldTime - Time.time) * 3));
            if (combat.GuardTime > Time.time)
                Add(hero, Tint(combat.GuardSource), 2.32f, .43f * Clamp01((combat.GuardTime - Time.time) * 4));
            if (combat.MarkId != null)
                Add(TongMonView.GroundPoint(combat.MarkPoint), Tint(SectArts.ById[combat.MarkId]), 1.8f,
                    .45f * Clamp01((combat.MarkTime - Time.time) * 4));
        }

        private void GroundFire(Vector2 center,float seconds)
        {
            float energy=FireLotusVfx.Glow(seconds)*(.52f+.18f*Cos(seconds*PI*4));
            if(energy>.001f)Add(TongMonView.GroundPoint(center),SectArts.Lotus.FlameTint,5.6f,energy);
        }

        private void OpposingFire(int fire,Vector2 from,Vector2 to,float age,float strike)
        {
            if(fire==NineLotus.Code-1)strike=NineLotus.Bloom;
            if(age<0 || age>strike+.54f)return;
            float u=FlameVfx.Travel(InverseLerp(FlameFlight.Release,FlameFlight.Arrival,age-FlameFlight.Delay(fire+1)));
            var path=to-from;
            bool lotus=fire==NineLotus.Code-1;
            var palm=from+path.normalized*(lotus?LotusRider.Hand(path.magnitude,age):FlameVfx.Palm(path.magnitude,age/FlameFlight.Release));
            var p=TongMonView.GroundPoint(Vector2.Lerp(palm,to,u))+Vector3.up*(lotus?LotusRider.SeedHeight(age):FlameVfx.Height(u));
            float flash=Pulse(age-strike,.54f);
            Add(p,FlameVfx.Tone(fire),1.84f+flash*2.37f,(.74f+flash)*Clamp01(age*4)*Clamp01((strike+.54f-age)*5));
        }

        private void Cast(SectCombat c)
        {
            var s = c.Skill;
            float t = c.Age;
            float focus = SmoothStep(0, 1, t / Min(.55f, c.Release));
            float fade = Clamp01((c.Length - t) / .22f);
            float charge = focus * (1 - InverseLerp(c.Release, c.Release + .32f, t));
            bool sequence = s.Crimson || s.id == HeavenScroll.Id || s.IsFlame;
            bool ultimate = s.id is HeavenScroll.Id or CrimsonArts.Prison || (c.PalmStrike && c.Mountain.Ultimate);
            float hit = Pulse(t - c.Arrival, .42f);
            float last = c.Arrival;
            if (sequence)
            {
                last = s.contacts[^1];
                foreach (float contact in s.contacts) hit = Max(hit, Pulse(t - contact, .36f));
            }
            else if (s.mode == "Combo")
                hit = Max(hit, Max(Pulse(t - last - .22f, .3f), Pulse(t - last - .44f, .3f)));
            else if (c.PairGap > 0) hit = Max(hit, Pulse(t - last - c.PairGap, .34f));

            if (!c.SelfCast)
                Add(hero, tint, ultimate ? 4.1f : 2.4f,
                    (.18f + .72f * charge + (sequence ? .4f * focus : 0)) * fade);
            bool area = sequence || c.PalmStrike || s.mode is "Area" or "Field" || s.mode.EndsWith("Zone");
            float radius = area ? Clamp((c.PalmStrike ? c.Mountain.Radius : s.radius) * 1.23f + .88f, 2.6f, 6.3f) : 2.74f;
            float open = sequence || c.SelfCast || c.PalmStrike || s.id == "CP15-2"
                ? .17f + .83f * focus : InverseLerp(c.Arrival - .16f, c.Arrival, t);
            float burst = ultimate ? Pulse(t - last, .73f) : 0;
            Vector3 point = c.SelfCast ? hero : TongMonView.GroundPoint(c.Goal) + Vector3.up * .32f;
            if(s.IsFlame)
            {
                // Carry the night light from the gathering spiral to first impact.
                float length=Vector2.Distance(c.Start,c.Goal);
                if(c.PracticeRival>=0)
                {
                    int outcome=FlameGrade.Clash(s.FireCode,c.PracticeRival+1);
                    float meet=FlameFlight.Meeting(length,s.FireCode,c.PracticeRival+1,out float along);
                    if(outcome<0 || t<meet)OpposingFire(c.PracticeRival,c.Goal,c.Start,t-FlameFlight.Delay(s.FireCode),FlameFlight.Arrival);
                    if(t>=meet)
                        Add(TongMonView.GroundPoint(c.Start+c.Aim*along)+Vector3.up*1.1f,
                            FlameVfx.Tone(outcome>0?s.fire:c.PracticeRival,1,.2f),2.88f,Pulse(t-meet,.22f));
                    if(outcome<=0 && t>=meet)return;
                }
                var offset=FlameVfx.Impact(s,length,out int strike);
                float impactTime=s.contacts[strike];
                var right=new Vector2(-c.Aim.y,c.Aim.x);
                var end=c.Start+c.Aim*offset.x+right*offset.y;
                float u=FlameVfx.Travel(InverseLerp(c.Release,c.Arrival,t));
                var palm=c.Start+c.Aim*(s.IsLotus?LotusRider.Hand(length,t):FlameVfx.Palm(length,t/c.Release));
                var path=Vector2.Lerp(palm,end,u);
                float height=s.IsLotus?LotusRider.SeedHeight(t):FlameVfx.Height(u);
                point=TongMonView.GroundPoint(path)+Vector3.up*height;
                open=focus;
                radius=Lerp(1.34f+.26f*s.Grade,radius,u);
                burst=Pulse(t-impactTime,.56f)*(.18f+.17f*s.Grade);
                if(s.IsLotus)
                    burst+=1.62f*Pulse(t-NineLotus.Bloom,.66f)+.74f*Pulse(t-NineLotus.Echo,.61f)
                        +.24f*Pulse(t-NineLotus.Contacts[3],.4f)+.19f*Pulse(t-NineLotus.Contacts[4],.4f);
            }
            if(s.id==CrimsonArts.Prison)
            {
                float dt=t-last;
                burst+=.88f*Pulse(dt-BloodStorm.Echo,1.1f);
                Add(point+Vector3.up*3.52f,tint,4.7f,.94f*BloodStorm.Reveal(dt));
            }
            else if(s.id==HeavenScroll.Id)
                foreach(var post in c.Posts)
                    if(post.Seal.Held)
                        Add(SectCombatView.PresentedFeet(post)+Vector3.up*.6f,tint,1.78f,.69f);
            Add(point, tint, radius + burst * 2.5f,
                (open * .58f + .96f * hit + 1.83f * burst) * fade);
        }

        // A missile has a camera-facing render depth. Reconstruct its real depth along the shot.
        internal void Flight(Vector2 at, Vector2 goal, float progress, Color weapon, bool casting)
        {
            if (!Night || progress <= 0 || progress >= 1) return;
            float depth = Lerp(hero.z, TongMonView.GroundPoint(goal).z - .32f, progress);
            Add(new Vector3(at.x, at.y, depth), casting ? tint : weapon, 2.36f, .85f);
        }

        internal void Volley(Vector3 gate, float power, Vector3 center, int count, bool red, Vector3 goal, float impact)
        {
            Add(gate, new Color(.26f,1,.79f), 4.75f, power * 1.32f);
            if (count > 0)
                Add(center / count, red ? new Color(1,.16f,.08f) : tint, 3.35f, .67f + .34f * Clamp01(count / 8f));
            float flash = Pulse(impact, .77f);
            if (flash > 0) Add(goal, new Color(1,.67f,.17f), 6.7f, flash * 3);
        }

        internal void Finish(SectCombat combat)
        {
            if (Night)
            {
                foreach (var post in combat.Posts)
                {
                    if (used == Limit) break;
                    if (!post.Placed || post.Damage <= 0 || post.Age >= .27f) continue;
                    Color glowColor = post.Source != null && SectArts.ById.TryGetValue(post.Source, out var source)
                        ? Tint(source) : SectArts.Clips["basic-thrust"].Light(Color.yellow);
                    Add(SectCombatView.PresentedFeet(post) + Vector3.up * .48f, glowColor, 2.15f,
                        .92f * Pulse(post.Age, .27f));
                }
            }
            for (int i = used; i < active; ++i) lamps[i].enabled = false;
            if (used > 0)
            {
                Shader.SetGlobalVectorArray(PointId, points);
                Shader.SetGlobalVectorArray(RgbId, colors);
            }
            if (active != used) Shader.SetGlobalInteger(CountId, used);
            active = used;
        }

        private void Add(Vector3 point, Color color, float radius, float strength)
        {
            strength *= night;
            if (strength < .002f || used >= Limit) return;
            var lamp = lamps[used];
            if (!lamp)
            {
                lamps[used] = lamp = new GameObject("Ánh chiêu thức").AddComponent<Light2D>();
                lamp.transform.SetParent(root, false);
                lamp.lightType = Light2D.LightType.Point;
                lamp.falloffIntensity = .55f;
                lamp.targetSortingLayers = layers;
            }
            lamp.transform.position = point;
            lamp.pointLightOuterRadius = .78f * radius;
            lamp.pointLightInnerRadius = .085f * radius;
            lamp.color = color;
            lamp.intensity = Min(.96f, .62f * strength);
            lamp.enabled = true;
            points[used] = new Vector4(point.x, point.y, point.z, 1 / (radius * radius));
            colors[used] = color.linear * strength;
            used++;
        }

        internal void Clear()
        {
            for (int i = 0; i < active; i++) if (lamps[i]) lamps[i].enabled = false;
            active = used = 0;
            night = 0;
            Shader.SetGlobalInteger(CountId, 0);
        }

        public void Dispose()
        {
            foreach (var lamp in lamps) if (lamp) Object.Destroy(lamp.gameObject);
            if (glow) Object.Destroy(glow);
        }
    }
}
