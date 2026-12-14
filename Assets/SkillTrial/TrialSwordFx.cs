using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PhamNhanVanDao.SkillTrial
{
    // One dynamic mesh for the moving edge, spectral blades, shock waves and impact particles.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed partial class TrialSwordFx : MaskableGraphic
    {
        private enum Kind { Sweep, Pierce, Flight, Wave, Dash, Impact, Charge, Echo, Contact }
        private struct Effect
        {
            public Kind Type;
            public Vector2 From, To;
            public Color Color;
            public float At, Life, Tilt;
            public int Count;
        }
        private readonly List<Effect> effects = new();
        private readonly List<(Vector2 Hilt, Vector2 Tip, float At)> trail = new();
        private float now;
        private Color edge;
        private Vector2 guarded;
        private bool shield;
        private static readonly Color Pearl = new(.94f, 1, .99f);
        private static readonly Color Amber = new(1f, .66f, .19f);

        public void ResetEffects()
        {
            effects.Clear();
            stroke=default;
            arts.Clear();
            trail.Clear();
            shield = false;
            SetVerticesDirty();
        }

        public void Tick(float time, Vector2 hilt, Vector2 tip, bool cutting, Vector2 target, bool guard)
        {
            now = time;
            guarded = target;
            shield = guard;
            for (int i = effects.Count - 1; i >= 0; i--)
                if (time > effects[i].At + effects[i].Life) effects.RemoveAt(i);
            while (trail.Count > 0 && time - trail[0].At > .16f) trail.RemoveAt(0);
            if (cutting && (trail.Count == 0 || (tip - trail[^1].Tip).sqrMagnitude > 2f))
                trail.Add((hilt, tip, time));
            SetVerticesDirty();
        }

        private void Add(Kind type, Vector2 from, Vector2 to, Color color, float start,
            float life, float tilt = 0, int count = 1)
        {
            effects.Add(new Effect { Type = type, From = from, To = to, Color = color, At = start,
                Life = life, Tilt = tilt, Count = count });
        }

        public void Gather(Vector2 at, Vector2 dir, Color color, float start, float duration, int count)
        {
            edge = color;
            Add(Kind.Charge, at, dir, color, start, duration, 0, count);
        }

        public void Cut(Vector2 centre, Vector2 dir, Color color, float start, float tilt, float reach, bool thrust)
        {
            Add(thrust ? Kind.Pierce : Kind.Sweep, centre, dir * reach, color, start - .078f, .39f, tilt);
        }

        public void Fly(Vector2 origin, Vector2 target, Color color, float at, float duration, int count, bool wave)
        {
            Add(wave ? Kind.Wave : Kind.Flight, origin, target, color, at, duration, 0, count);
        }

        public void Dash(Vector2 start, Vector2 end, Color tint, float at)
        {
            Add(Kind.Dash, start, end, tint, at, .53f);
            Add(Kind.Echo, start, start, tint, at, 4);
        }

        public void ConsumeEcho()
        {
            for (int i = effects.Count - 1; i >= 0; i--)
                if (effects[i].Type == Kind.Echo) effects.RemoveAt(i);
        }

        public void SwordContact(Vector2 point, Color tint, float at, int index)
        {
            Add(Kind.Contact,point,Vector2.zero,tint,at,.117f,index*2.4f);
        }

        public void Impact(Vector2 point, Color color, float at, bool heavy)
        {
            Add(Kind.Impact, point, point, color, at, heavy ? .64f : .45f, 0, heavy ? 32 : 17);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            DrawSchools(mesh);
            DrawFinale(mesh);
            DrawStroke(mesh);
            if (shield)
            {
                Fan(mesh, guarded, new Vector2(74, 85), Alpha(Amber, .14f));
                Ring(mesh, guarded, 72, 84, Amber, .82f, now * 1.7f);
            }
            for (int i = 1; i < trail.Count; ++i)
            {
                var a = trail[i - 1];
                var b = trail[i];
                float strength = Mathf.Clamp01(1 - (now - b.At) / .16f);
                Quad(mesh, Vector2.Lerp(a.Hilt, a.Tip, .22f), a.Tip, b.Tip,
                    Vector2.Lerp(b.Hilt, b.Tip, .22f), Alpha(edge, 0), Alpha(edge, strength * .78f),
                    Alpha(edge, strength * .84f), Alpha(edge, 0));
                Streak(mesh, a.Tip, b.Tip, 2f, Pearl, strength);
            }
            foreach (Effect effect in effects)
            {
                float t = (now - effect.At) / effect.Life;
                if (t < 0 || t > 1) continue;
                switch (effect.Type)
                {
                    case Kind.Sweep: Crescent(mesh, effect, t); break;
                    case Kind.Pierce:
                        Beam(mesh, effect.From, effect.From + effect.To * (.7f + .58f * t),
                            effect.Color, 13, 1 - t);
                        break;
                    case Kind.Wave:
                    case Kind.Flight: Volley(mesh, effect, t); break;
                    case Kind.Impact: Burst(mesh, effect, t); break;
                    case Kind.Contact:
                        Fan(mesh,effect.From,Vector2.one*(20-15*t),Alpha(Pearl,1-t));
                        for(int j=0;j<4;j++)
                        {
                            Vector2 ray=Unit(effect.Tilt+j*Mathf.PI*.5f);
                            Streak(mesh,effect.From+ray*13*t,effect.From+ray*(11+26*t),2.4f,effect.Color,1-t);
                        }
                        break;
                    case Kind.Charge: GatherLight(mesh, effect, t); break;
                    case Kind.Dash:
                        for (int i = -2; i <= 2; i++)
                        {
                            Vector2 offset = new Vector2(0, i * 10);
                            Beam(mesh, Vector2.Lerp(effect.From, effect.To, t * t) + offset,
                                Vector2.Lerp(effect.From, effect.To, t * 2.2f) + offset,
                                effect.Color, i == 0 ? 17 : 5, 1 - t);
                        }
                        break;
                }
            }
        }

        private static void Crescent(VertexHelper mesh, Effect e, float t)
        {
            Vector2 axis = e.To.normalized;
            Vector2 normal = new(-axis.y, axis.x);
            float extent = e.To.magnitude * (.83f + .24f * t);
            float sign = e.Tilt < 0 ? -1 : 1;
            float tilt = Mathf.Abs(e.Tilt) * Mathf.Deg2Rad;
            Vector2 sweep = normal * Mathf.Cos(tilt) + axis * Mathf.Sin(tilt) * .51f;
            float alpha = Mathf.Clamp01((1 - t) * 1.6f);
            float head = Mathf.Min(1, t * 2.56f);
            float tail = Mathf.Max(0, (t - .20f) * 1.25f);
            Vector2 previous = default, inner = default;
            for (int i = 0; i <= 40; ++i)
            {
                float u = i / 40f;
                float a = (Mathf.Lerp(tail, head, u) - .5f) * 3.9f * sign;
                float weight = Mathf.Sin(u * Mathf.PI);
                Vector2 radial = axis * Mathf.Cos(a) + sweep * (Mathf.Sin(a) * .83f);
                Vector2 current = e.From + radial * extent;
                Vector2 inside = current - radial * (weight * 31 + 2);
                if (i > 0)
                {
                    Color rim = Alpha(e.Color, alpha * weight * .92f);
                    Quad(mesh, inner, previous, current, inside, Alpha(rim,0), rim, rim, Alpha(rim,0));
                    Streak(mesh, previous, current, 8 * weight, e.Color, .38f * alpha);
                    Streak(mesh, previous, current, 2.5f * weight, Pearl, alpha);
                    Streak(mesh, previous + radial * 8, current + radial * 8, .85f, e.Color, alpha * weight);
                }
                previous = current;
                inner = inside;
            }
        }

        private static void GatherLight(VertexHelper mesh, Effect e, float t)
        {
            Vector2 axis = e.To.normalized;
            Vector2 normal = new(-axis.y, axis.x);
            if (e.Count > 1)
            {
                for (int i = -2; i <= 2; ++i)
                {
                    Vector2 root = e.From + normal * i * 43 - axis * (Mathf.Abs(i) * 16 + 32 * (1-t));
                    Blade(mesh, root, (axis - normal * i * .18f).normalized, e.Color, Mathf.Clamp01(t * 2.8f));
                }
            }
            for (int i = 0; i < 14; i++)
            {
                float angle = i * 2.4f + t * 1.3f;
                float radius = Mathf.Lerp(82 + (i % 4) * 10, 8, t);
                Vector2 ray = Unit(angle);
                Vector2 at = e.From + ray * radius;
                Streak(mesh, at, at + ray * 13, 1.55f, e.Color, Mathf.Sin(t * Mathf.PI));
            }
            Fan(mesh, e.From, Vector2.one * (21 + t * 24), Alpha(e.Color,.55f * t));
        }

        private static void Volley(VertexHelper mesh, Effect e, float t)
        {
            Vector2 axis = (e.To - e.From).normalized;
            Vector2 normal = new(-axis.y, axis.x);
            if (e.Type == Kind.Wave)
            {
                Vector2 top = Vector2.Lerp(e.From, e.To, t);
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 origin = top - axis * (24 + i * 11);
                    for (int j = -16; j < 16; j++)
                    {
                        Vector2 Point(float u) => origin + normal * (u * 94) + axis * ((1 - u * u) * 57);
                        Beam(mesh, Point(j / 16f), Point((j + 1) / 16f), e.Color, 4, 1 - Mathf.Abs(j / 17f));
                    }
                }
                return;
            }
            int half = e.Count / 2;
            for (int i = -half; i <= half; i++)
            {
                Vector2 origin = e.From + normal * (i * 43) - axis * (Mathf.Abs(i) * 16);
                Vector2 Point(float u) => Vector2.Lerp(origin, e.To, u) + normal * (Mathf.Sin(u * Mathf.PI) * i * 23);
                Vector2 head = Point(t);
                Vector2 dir = (Point(Mathf.Min(1, t + .03f)) - Point(Mathf.Max(0, t - .03f))).normalized;
                for (int j = 0; j < 11; j++)
                {
                    float u = Mathf.Max(0, t - j * .036f);
                    float v = Mathf.Max(0, u - .036f);
                    Beam(mesh, Point(v), Point(u), e.Color, 7, 1 - j / 11f);
                }
                Fan(mesh,head,Vector2.one*28,Alpha(e.Color,.43f));
            }
        }

        private static void Blade(VertexHelper mesh, Vector2 point, Vector2 axis, Color color, float alpha)
        {
            Vector2 cross = new(-axis.y, axis.x);
            Vector2 guard = point - axis * 26;
            Vector2 tip = point + axis * 51;
            Fan(mesh, point, new Vector2(37,37), Alpha(color, .38f * alpha));
            Beam(mesh, guard, tip, color, 12, alpha);
            Color white = Alpha(Pearl, alpha);
            Color steel = Alpha(color, alpha);
            Quad(mesh, guard - cross * 5, guard + cross * 5, tip, tip, steel, white, white, white);
            Streak(mesh, guard - axis * 22, guard, 2, Amber, alpha);
            Streak(mesh, guard - cross * 12, guard + cross * 12, 2, Amber, alpha);
            Streak(mesh, guard, tip, 1.3f, Pearl, alpha);
        }

        private static void Burst(VertexHelper mesh, Effect e, float t)
        {
            float strength = (1-t) * (1-t);
            float reach = e.Count > 20 ? 156 : 97;
            Fan(mesh, e.From, Vector2.one * (46 + t * 68), Alpha(e.Color, .79f * strength));
            Fan(mesh, e.From, Vector2.one * (31 + t * 15), Alpha(Pearl, strength));
            Vector2 diagonal = new Vector2(.79f, .61f);
            for (int i = 0; i < 4; i++)
            {
                Vector2 ray = Vector2.Perpendicular(diagonal);
                float length = (i % 2 == 0 ? 92 : 51) * strength;
                Vector2 flare = e.From + ray * length;
                Vector2 side = diagonal * strength * 5;
                Quad(mesh, e.From - side, e.From + side, flare, flare, Alpha(Pearl,strength), Alpha(Pearl,strength),
                    Alpha(e.Color,0), Alpha(e.Color,0));
                diagonal = ray;
            }
            if (e.Count > 20)
                Ring(mesh, e.From - Vector2.up * 50, reach * (1 - strength), reach * .43f * (1 - strength),
                    e.Color, strength, .1f);
            for (int i = 0; i < e.Count; i++)
            {
                Vector2 dir = Unit(i * 2.39996f);
                float distance = reach * (.44f + .56f * Mathf.Repeat(i * .3183f, 1));
                Vector2 at = e.From + dir * distance * (1 - strength) - Vector2.up * (t*t*46);
                Vector2 tail = at - dir * (3 + 30 * strength);
                Beam(mesh, tail, at, i % 3 == 0 ? Amber : e.Color, 3.5f, 1 - t);
            }
        }

        private static Vector2 Unit(float a) => new(Mathf.Cos(a), Mathf.Sin(a));
        private static Color Alpha(Color c, float value) => new(c.r, c.g, c.b, Mathf.Clamp01(value));

        private static void Ring(VertexHelper mesh, Vector2 at, float width, float height, Color tint, float opacity, float angle)
        {
            for (int i = 0; i < 64; i++)
            {
                Vector2 scale = new(width, height);
                Vector2 from = at + Vector2.Scale(Unit(i * Mathf.PI / 32 + angle), scale);
                Vector2 to = at + Vector2.Scale(Unit((i+1) * Mathf.PI / 32 + angle), scale);
                Streak(mesh, from, to, 5, tint, .30f * opacity);
                Streak(mesh, from, to, 1.3f, i % 8 == 0 ? Pearl : tint, opacity);
            }
        }

        private static void Beam(VertexHelper mesh, Vector2 from, Vector2 to, Color color, float width, float alpha)
        {
            Streak(mesh, from, to, width, color, .24f * alpha);
            Streak(mesh, from, to, width * .54f, color, .70f * alpha);
            Streak(mesh, from, to, width * .18f, Pearl, alpha);
        }

        private static void Streak(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color color, float alpha)
        {
            Vector2 delta = to - from;
            if (delta.sqrMagnitude < .001f) return;
            Vector2 side = new Vector2(-delta.y, delta.x).normalized * width;
            Color centre = Alpha(color, alpha);
            Color border = Alpha(color, 0);
            Quad(mesh, from - side, from, to, to - side, border, centre, centre, border);
            Quad(mesh, from, from + side, to + side, to, centre, border, border, centre);
        }

        private static void Fan(VertexHelper mesh, Vector2 origin, Vector2 size, Color color)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(origin, color, Vector2.zero);
            for (int i = 0; i <= 24; ++i)
            {
                Vector2 p = origin + Vector2.Scale(Unit(i * Mathf.PI / 12), size);
                mesh.AddVert(p, Alpha(color, 0), Vector2.zero);
                if (i > 0) mesh.AddTriangle(start, start + i, start + i + 1);
            }
        }

        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d,
            Color ca, Color cb, Color cc, Color cd)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(a, ca, Vector2.zero);
            mesh.AddVert(b, cb, Vector2.zero);
            mesh.AddVert(c, cc, Vector2.zero);
            mesh.AddVert(d, cd, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}

