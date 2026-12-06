using System.Collections.Generic;
using UnityEngine;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// The arched deck of a bridge. Anyone with an <see cref="ArchWalker"/> standing on it is drawn raised to the
    /// deck's height, so crossing climbs over the arch and comes down the other side.
    /// Sizes are in the bridge sprite's own units (one unit = one metre of the Blender model); the deck runs along
    /// local x and its height is the same parabola the model was built with.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BridgeArch : MonoBehaviour
    {
        private static readonly List<BridgeArch> Active = new List<BridgeArch>();

        // the map is drawn by a camera 30° above the ground: heights show at cos 30°, depths at sin 30°
        private const float HeightOnScreen = 0.8660254f;
        private const float DepthOnScreen = 0.5f;

        [Tooltip("Half the deck length, end to end along the bridge.")]
        [SerializeField, Min(0.1f)] private float halfLength = 2.8f;
        [Tooltip("Half the deck width, rail to rail.")]
        [SerializeField, Min(0.05f)] private float halfWidth = 0.675f;
        [Tooltip("How much higher the middle of the deck is than its ends.")]
        [SerializeField, Min(0f)] private float rise = 0.55f;

        public void Configure(float length, float width, float archRise)
        {
            halfLength = length * 0.5f;
            halfWidth = width * 0.5f;
            rise = archRise;
        }

        private void OnEnable()
        {
            Active.Add(this);
        }

        private void OnDisable()
        {
            Active.Remove(this);
        }

        /// <summary>How far up (world units) the deck lifts someone whose feet are at <paramref name="feet"/>; 0 off every bridge.</summary>
        public static float LiftAt(Vector2 feet)
        {
            float lift = 0f;
            for (int i = 0; i < Active.Count; i++)
                lift = Mathf.Max(lift, Active[i].Lift(feet));
            return lift;
        }

        private float Lift(Vector2 feet)
        {
            Vector3 local = transform.InverseTransformPoint(feet);
            float u = local.x / halfLength;
            if (u <= -1f || u >= 1f || Mathf.Abs(local.y) > halfWidth * DepthOnScreen)
                return 0f;
            return DeckHeight(u) * HeightOnScreen * Mathf.Abs(transform.lossyScale.y);
        }

        /// <summary>Height above the ends at <paramref name="u"/> = -1 (one end) .. 1 (other end).</summary>
        private float DeckHeight(float u)
        {
            return rise * (1f - u * u);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.3f);
            Gizmos.matrix = transform.localToWorldMatrix;
            float d = halfWidth * DepthOnScreen;
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(halfLength * 2f, d * 2f, 0f));
            Vector3 previous = new Vector3(-halfLength, 0f, 0f);
            for (int i = 1; i <= 24; i++)
            {
                float u = -1f + 2f * i / 24f;
                var point = new Vector3(u * halfLength, DeckHeight(u) * HeightOnScreen, 0f);
                Gizmos.DrawLine(previous, point);
                previous = point;
            }
        }
    }
}
