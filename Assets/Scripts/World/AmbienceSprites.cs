using UnityEngine;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Small pictures drawn in code when play starts, for the moving life of the sect: a soft dot (smoke, fireflies,
    /// mist), a rune ring (teleport arrays), a koi, a ripple ring, a bird in two wing positions and a water streak.
    /// </summary>
    public static class AmbienceSprites
    {
        private static Sprite softDot, ring, koi, ripple, streak, thread;
        private static Sprite[] bird;

        /// <summary>White disc fading to clear at the edge; 1 unit across.</summary>
        public static Sprite SoftDot => softDot != null ? softDot : softDot = Make(32, 32, 32f, (u, v) =>
        {
            float d = Mathf.Clamp01(Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f);
            float a = 1f - d;
            return new Color(1f, 1f, 1f, a * a * (3f - 2f * a));
        });

        /// <summary>White ring with rune ticks; 1 unit across.</summary>
        public static Sprite Ring => ring != null ? ring : ring = Make(128, 128, 128f, (u, v) =>
        {
            var p = new Vector2(u - 0.5f, v - 0.5f);
            float r = p.magnitude;
            float angle = Mathf.Atan2(p.y, p.x) / (Mathf.PI * 2f) + 0.5f;
            float a = Band(r, 0.455f, 0.48f, 0.012f) * 0.95f;
            a = Mathf.Max(a, Band(r, 0.3f, 0.315f, 0.01f) * 0.7f);
            // twelve runes between the rings
            float tick = Mathf.Repeat(angle * 12f, 1f);
            if (tick > 0.38f && tick < 0.62f)
                a = Mathf.Max(a, Band(r, 0.345f, 0.42f, 0.012f) * 0.8f);
            return new Color(1f, 1f, 1f, a);
        });

        /// <summary>A thin soft ring of water spreading out, a little brighter on its outer edge; 1 unit across.</summary>
        public static Sprite Ripple => ripple != null ? ripple : ripple = Make(96, 96, 96f, (u, v) =>
        {
            float r = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            float outer = Band(r, 0.86f, 0.95f, 0.05f);
            float inner = Band(r, 0.62f, 0.7f, 0.06f) * 0.45f;
            return new Color(1f, 1f, 1f, Mathf.Max(outer, inner));
        });

        /// <summary>A koi seen from above, nose to the right (+x); 0.6 units long.</summary>
        public static Sprite Koi => koi != null ? koi : koi = Make(40, 16, 66f, (u, v) =>
        {
            float x = u, y = (v - 0.5f) * 2f;
            // body: a fat teardrop from the tail (x 0.18) to the nose (x 0.95)
            float t = Mathf.InverseLerp(0.18f, 0.95f, x);
            float half = t <= 0f || t >= 1f ? 0f : Mathf.Sin(Mathf.Pow(t, 0.8f) * Mathf.PI) * 0.62f;
            bool body = Mathf.Abs(y) < half;
            // tail fan
            float tailT = Mathf.InverseLerp(0.2f, 0.0f, x);
            bool tail = tailT > 0f && tailT < 1f && Mathf.Abs(y) < 0.15f + tailT * 0.75f;
            if (!body && !tail)
                return Color.clear;
            Color orange = new Color(0.98f, 0.45f, 0.12f), white = new Color(0.97f, 0.95f, 0.9f);
            // white patches
            bool patch = (Mathf.Sin(x * 23f + 1.3f) + Mathf.Cos(y * 3f)) > 1.15f;
            Color c = tail ? new Color(1f, 0.62f, 0.32f, 0.8f) : patch ? white : orange;
            if (body && x > 0.86f)
                c = Color.Lerp(c, white, 0.5f);
            return c;
        });

        /// <summary>Two frames of a bird with its wings up and down; 0.4 units across.</summary>
        public static Sprite[] Bird => bird != null ? bird : bird = new[]
        {
            Make(24, 12, 60f, (u, v) => Wing(u, v, 0.35f)),
            Make(24, 12, 60f, (u, v) => Wing(u, v, -0.25f)),
        };

        /// <summary>Thin vertical streak, bright in the middle; 0.08 x 0.6 units.</summary>
        public static Sprite Streak => streak != null ? streak : streak = Make(4, 32, 53f, (u, v) =>
        {
            float a = Mathf.Sin(v * Mathf.PI) * (1f - Mathf.Abs(u - 0.5f) * 1.6f);
            return new Color(1f, 1f, 1f, Mathf.Clamp01(a));
        });

        /// <summary>A strand of silk hanging down, fading out at its upper end; 0.06 x 1 units.</summary>
        public static Sprite Thread => thread != null ? thread : thread = Make(2, 32, 32f, (u, v) =>
            new Color(0.93f, 0.95f, 0.9f, Mathf.Clamp01((1f - v) * 3.5f)));

        private static Color Wing(float u, float v, float lift)
        {
            // a flat V: two arcs from the body in the middle out to the wing tips
            float x = (u - 0.5f) * 2f;
            float centre = 0.45f + lift * Mathf.Abs(x) - 0.25f * x * x;
            float thickness = 0.16f * (1f - Mathf.Abs(x) * 0.7f) + (Mathf.Abs(x) < 0.12f ? 0.1f : 0f);
            float d = Mathf.Abs(v - centre);
            return d < thickness ? new Color(1f, 1f, 1f, 1f) : Color.clear;
        }

        private static float Band(float r, float inner, float outer, float soft)
        {
            return Mathf.Clamp01((r - inner) / soft + 1f) * Mathf.Clamp01((outer - r) / soft + 1f);
        }

        private static Sprite Make(int w, int h, float ppu, System.Func<float, float, Color> paint)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = paint((x + 0.5f) / w, (y + 0.5f) / h);
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu);
        }
    }
}
