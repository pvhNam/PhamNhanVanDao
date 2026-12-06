using System.Collections.Generic;
using UnityEngine;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Makes a standing object (building, tree, lantern...) see-through while it hides the player, so the
    /// player can walk behind it and still be seen. It fades only when it is drawn in front of the player
    /// (its base is lower on screen than the player's feet) and its outline covers the player's body.
    /// Only the base of the object blocks movement (its collider); everything above it can be walked behind.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OccluderFade : MonoBehaviour
    {
        [Tooltip("Sprites whose outline is tested against the player; they fade.")]
        [SerializeField] private SpriteRenderer[] renderers = new SpriteRenderer[0];
        [Tooltip("Sprites that fade along without being tested (e.g. a glow overlay).")]
        [SerializeField] private SpriteRenderer[] followers = new SpriteRenderer[0];
        [SerializeField, Range(0f, 1f)] private float fadedAlpha = 0.4f;
        [SerializeField, Min(0.01f)] private float fadeSeconds = 0.2f;

        private static readonly Dictionary<Sprite, Vector2[][]> Outlines = new Dictionary<Sprite, Vector2[][]>();
        private static readonly List<Vector2> Scratch = new List<Vector2>();
        private static readonly List<Vector2> Samples = new List<Vector2>();

        private float visibility = 1f;
        private float[] baseAlpha;
        private float[] written;

        public bool IsFaded => visibility < 0.999f;

        public void Configure(SpriteRenderer[] tested, SpriteRenderer[] fadeAlong)
        {
            renderers = tested ?? new SpriteRenderer[0];
            followers = fadeAlong ?? new SpriteRenderer[0];
            baseAlpha = null;
        }

        private void OnEnable()
        {
            visibility = 1f;
            baseAlpha = null;
        }

        private void OnDisable()
        {
            if (visibility < 1f)
            {
                visibility = 1f;
                Apply();
            }
        }

        private void LateUpdate()
        {
            float target = HidesTarget(OcclusionTarget.Current) ? fadedAlpha : 1f;
            if (visibility == target)
                return;
            visibility = Mathf.MoveTowards(visibility, target, Time.deltaTime / fadeSeconds);
            Apply();
        }

        /// <summary>Is the target's body behind this object and covered by its outline?</summary>
        public bool HidesTarget(OcclusionTarget target)
        {
            if (target == null || (Application.isPlaying && !target.isActiveAndEnabled))
                return false;
            // with the transparency sort axis on Y, whatever stands lower on screen is drawn on top
            if (transform.position.y >= target.Feet.y)
                return false;
            Rect body = target.Body;
            bool sampled = false;
            foreach (SpriteRenderer r in renderers)
            {
                if (r == null || !r.enabled || r.sprite == null)
                    continue;
                Bounds b = r.bounds;
                if (b.max.x < body.xMin || b.min.x > body.xMax || b.max.y < body.yMin || b.min.y > body.yMax)
                    continue;
                if (!sampled)
                {
                    target.GetSamples(Samples);
                    sampled = true;
                }
                Vector2[][] outline = OutlineOf(r.sprite);
                foreach (Vector2 p in Samples)
                {
                    if (outline == null)
                    {
                        if (p.x >= b.min.x && p.x <= b.max.x && p.y >= b.min.y && p.y <= b.max.y)
                            return true;
                        continue;
                    }
                    Vector2 local = r.transform.InverseTransformPoint(p);
                    if (r.flipX)
                        local.x = -local.x;
                    if (r.flipY)
                        local.y = -local.y;
                    if (Inside(outline, local))
                        return true;
                }
            }
            return false;
        }

        private void Apply()
        {
            int n = renderers.Length + followers.Length;
            if (baseAlpha == null || baseAlpha.Length != n)
            {
                baseAlpha = new float[n];
                written = new float[n];
                for (int i = 0; i < n; i++)
                {
                    SpriteRenderer r = At(i);
                    baseAlpha[i] = written[i] = r != null ? r.color.a : 1f;
                }
            }
            for (int i = 0; i < n; i++)
            {
                SpriteRenderer r = At(i);
                if (r == null)
                    continue;
                Color c = r.color;
                // someone else (e.g. the day/night fade of a glow layer) changed it: that is the new full alpha
                if (!Mathf.Approximately(c.a, written[i]))
                    baseAlpha[i] = c.a;
                c.a = baseAlpha[i] * visibility;
                r.color = c;
                written[i] = c.a;
            }
        }

        private SpriteRenderer At(int i)
        {
            return i < renderers.Length ? renderers[i] : followers[i - renderers.Length];
        }

        /// <summary>The sprite's outline (its generated physics shape), in sprite units around the pivot.</summary>
        private static Vector2[][] OutlineOf(Sprite sprite)
        {
            if (Outlines.TryGetValue(sprite, out Vector2[][] outline))
                return outline;
            int count = sprite.GetPhysicsShapeCount();
            if (count > 0)
            {
                outline = new Vector2[count][];
                for (int i = 0; i < count; i++)
                {
                    Scratch.Clear();
                    sprite.GetPhysicsShape(i, Scratch);
                    outline[i] = Scratch.ToArray();
                }
            }
            Outlines[sprite] = outline;
            return outline;
        }

        private static bool Inside(Vector2[][] paths, Vector2 p)
        {
            bool inside = false;
            foreach (Vector2[] path in paths)
            {
                for (int i = 0, j = path.Length - 1; i < path.Length; j = i++)
                {
                    Vector2 a = path[i], b = path[j];
                    if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                        inside = !inside;
                }
            }
            return inside;
        }
    }
}
