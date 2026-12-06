using UnityEngine;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Draws this character raised by the height of a bridge deck under its feet (see <see cref="BridgeArch"/>),
    /// so it climbs over arched bridges. Only the pictures move: the body and its collider stay on the ground
    /// plane, so walking, collisions and the camera are unchanged.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArchWalker : MonoBehaviour
    {
        [Tooltip("Picture objects to raise (the character sprite and anything that should ride along with it).")]
        [SerializeField] private Transform[] visuals = new Transform[0];
        [Tooltip("Where the feet touch the ground, relative to this object.")]
        [SerializeField] private Vector2 feetOffset = new Vector2(0f, -0.25f);

        private Vector3[] rest;

        public void Configure(Transform[] pictures, Vector2 feet)
        {
            visuals = pictures;
            feetOffset = feet;
            rest = null;
        }

        private void OnEnable()
        {
            Remember();
        }

        private void OnDisable()
        {
            // leave the pictures where they belong on the ground
            if (rest == null)
                return;
            for (int i = 0; i < visuals.Length; i++)
                if (visuals[i] != null)
                    visuals[i].localPosition = rest[i];
        }

        private void LateUpdate()
        {
            if (rest == null || rest.Length != visuals.Length)
                Remember();
            float lift = BridgeArch.LiftAt((Vector2)transform.position + feetOffset);
            for (int i = 0; i < visuals.Length; i++)
                if (visuals[i] != null)
                    visuals[i].localPosition = rest[i] + new Vector3(0f, lift, 0f);
        }

        private void Remember()
        {
            rest = new Vector3[visuals.Length];
            for (int i = 0; i < visuals.Length; i++)
                rest[i] = visuals[i] != null ? visuals[i].localPosition : Vector3.zero;
        }
    }
}
