using UnityEngine;

namespace PhamNhanVanDao.Player
{
    /// <summary>
    /// Khinh công trail: while the player runs with khinh công, pale copies of the character are left behind and fade
    /// out, plus a puff of dust at the feet now and then. Added by <see cref="PlayerController"/> when play starts.
    /// </summary>
    public sealed class AfterImageTrail : MonoBehaviour
    {
        private const int Count = 8;
        private const float Every = 0.06f;
        private const float Life = 0.32f;
        private static readonly Color Tint = new Color(0.72f, 0.9f, 1f, 0.5f);

        private PlayerController player;
        private SpriteRenderer source;
        private SpriteRenderer[] ghosts;
        private float[] born;
        private int next;
        private float wait;

        private void Start()
        {
            player = GetComponent<PlayerController>();
            var animation = GetComponentInChildren<PlayerSpriteAnimation>();
            source = animation != null ? animation.GetComponent<SpriteRenderer>() : GetComponentInChildren<SpriteRenderer>();
            if (source == null)
            {
                enabled = false;
                return;
            }

            var root = new GameObject("Bóng khinh công").transform;
            ghosts = new SpriteRenderer[Count];
            born = new float[Count];
            for (int i = 0; i < Count; i++)
            {
                var go = new GameObject("Ảnh " + i);
                go.transform.SetParent(root, false);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sharedMaterial = source.sharedMaterial;
                sr.sortingLayerID = source.sortingLayerID;
                sr.sortingOrder = source.sortingOrder;
                sr.spriteSortPoint = source.spriteSortPoint;
                sr.enabled = false;
                ghosts[i] = sr;
                born[i] = -10f;
            }
        }

        private void OnDestroy()
        {
            if (ghosts != null && ghosts.Length > 0 && ghosts[0] != null)
                Destroy(ghosts[0].transform.parent.gameObject);
        }

        private void LateUpdate()
        {
            float now = Time.time;
            wait -= Time.deltaTime;
            // Xích Kiếm records its own sword poses even if sprint is still held.
            if (player != null && player.IsSprinting && wait <= 0f &&
                player.Actions?.Combat.Skill?.id != SkillTrial.CrimsonArts.Ward)
            {
                wait = Every;
                SpriteRenderer g = ghosts[next];
                born[next] = now;
                next = (next + 1) % Count;
                g.sharedMaterial = source.sharedMaterial;
                g.sprite = source.sprite;
                g.flipX = source.flipX;
                // rotation too: on the fortress map the sprite is turned to face the tilted 3D camera
                g.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                g.transform.localScale = source.transform.lossyScale;
                g.enabled = true;
            }

            for (int i = 0; i < Count; i++)
            {
                SpriteRenderer g = ghosts[i];
                if (!g.enabled)
                    continue;
                float t = (now - born[i]) / Life;
                if (t >= 1f)
                {
                    g.enabled = false;
                    continue;
                }
                Color c = Tint;
                c.a *= (1f - t) * (1f - t);
                g.color = c;
            }
        }
    }
}
