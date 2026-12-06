using System.Collections.Generic;
using UnityEngine;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Marks the character that standing objects should never hide (the player). Put it on the player's
    /// sprite object, whose position is the feet. <see cref="OccluderFade"/> fades whatever covers its body.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OcclusionTarget : MonoBehaviour
    {
        [Tooltip("Height of the visible body above the feet, world units.")]
        [SerializeField, Min(0.05f)] private float bodyHeight = 0.85f;
        [Tooltip("Width of the visible body, world units.")]
        [SerializeField, Min(0.02f)] private float bodyWidth = 0.4f;

        public static OcclusionTarget Current { get; private set; }

        /// <summary>Feet position: the point the renderers are depth-sorted by.</summary>
        public Vector2 Feet => transform.position;

        public Rect Body
        {
            get
            {
                Vector2 feet = Feet;
                return new Rect(feet.x - bodyWidth * 0.5f, feet.y, bodyWidth, bodyHeight);
            }
        }

        private void OnEnable()
        {
            Current = this;
        }

        private void OnDisable()
        {
            if (Current == this)
                Current = null;
        }

        /// <summary>Points on the body (not the feet) that must stay visible.</summary>
        public void GetSamples(List<Vector2> points)
        {
            points.Clear();
            Rect b = Body;
            points.Add(new Vector2(b.center.x, b.yMin + b.height * 0.35f));
            points.Add(new Vector2(b.center.x, b.yMin + b.height * 0.6f));
            points.Add(new Vector2(b.center.x, b.yMin + b.height * 0.88f));
            points.Add(new Vector2(b.xMin + b.width * 0.15f, b.yMin + b.height * 0.55f));
            points.Add(new Vector2(b.xMax - b.width * 0.15f, b.yMin + b.height * 0.55f));
        }
    }
}
