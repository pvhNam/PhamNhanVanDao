using PhamNhanVanDao.Core;
using PhamNhanVanDao.Interaction;
using PhamNhanVanDao.World;
using UnityEngine;

namespace PhamNhanVanDao.Items
{
    /// <summary>
    /// Một điểm hái trong cảnh (bụi linh thảo, mạch linh thạch): giữ E để nhận vật phẩm qua <see cref="ItemBook.Give"/>,
    /// rồi chờ mọc lại theo giờ thật. Giờ mọc lại lưu trong <see cref="WorldState"/> theo mã chỗ, nên tắt game rồi mở lại
    /// vẫn nhớ. Đối tượng nằm trên mặt bằng như NPC; hình được dựng đứng vào cảnh (tông môn, vùng) theo độ cao mặt đất,
    /// nhà cây đứng trước che đúng, tối đi trong bóng râm. Lúc hái được thì có quầng linh quang và vài đốm sáng bay lên,
    /// ban đêm rõ hơn. Do <see cref="GatherSpawner"/> dựng khi scene nạp, không đặt tay vào scene.
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class GatherNode : Interactable
    {
        private const int Motes = 3;
        private static readonly Color ShadeTint = new(0.62f, 0.66f, 0.78f);
        private static readonly Color ShadowColor = new(0.045f, 0.063f, 0.10f, 0.5f);

        private GatherDefinition kind;
        private string spotId;
        private SpriteRenderer body, shadow, halo;
        private readonly SpriteRenderer[] motes = new SpriteRenderer[Motes];
        private DayNightCycle sky;
        private Vector3 ground, headAnchor;
        private float width = 0.6f, top = 0.6f, sunlight = 1f, seed, nextCheck;
        private bool inScene, ready = true;

        /// <summary>Mã chỗ này, khoá giờ mọc lại trong <see cref="WorldState"/>.</summary>
        internal string SpotId => spotId;
        internal GatherDefinition Kind => kind;
        /// <summary>Đang hái được (chưa hái, hoặc đã mọc lại).</summary>
        internal bool Ready => ready;

        /// <summary>Chỗ đứng để hái: phía nam gốc một bước (phía camera, không bị điểm hái che). Các chỗ đặt đều còn
        /// trống ít nhất 1,75 m xung quanh nên chỗ này đi được.</summary>
        internal Vector2 StandPoint => Position + new Vector2(0f, -1f);

        /// <summary>Điểm hái gần <paramref name="from"/> nhất đang hái được và cho vật phẩm <paramref name="itemId"/>.</summary>
        internal static GatherNode Nearest(string itemId, Vector2 from)
        {
            GatherNode best = null;
            float bestDistance = float.MaxValue;
            foreach (Interactable candidate in All)
            {
                if (candidate is not GatherNode node || !node.ready || node.kind == null || node.kind.itemId != itemId)
                    continue;
                float d = (node.Position - from).sqrMagnitude;
                if (d < bestDistance)
                {
                    best = node;
                    bestDistance = d;
                }
            }
            return best;
        }

        public override string Title => kind != null ? kind.title : name;
        public override string Verb => HasRoom ? kind.verb : "Túi đã đầy";
        public override Vector3 PromptAnchor => headAnchor;
        public override bool CanInteract => base.CanInteract && kind != null && ready;
        public override float HoldSeconds => HasRoom ? kind.holdSeconds : 0f;

        private bool HasRoom => kind != null && ItemBook.Room(kind.itemId) > 0;

        internal void Configure(GatherDefinition definition, string spot, Material lit, Material glow, int order)
        {
            kind = definition;
            spotId = spot;
            seed = (spot.GetHashCode() & 0xffff) / 6553.6f;
            body = NewSprite("Hình", definition.sprite, lit, order);
            shadow = NewSprite("Bóng", AmbienceSprites.SoftDot, lit, order - 1);
            shadow.color = ShadowColor;
            // quầng sáng luôn vẽ sau hình; đốm sáng cùng thứ tự với nhân vật để người đứng trước che được
            halo = NewSprite("Linh quang", AmbienceSprites.SoftDot, glow, order - 1);
            for (int i = 0; i < Motes; i++)
                motes[i] = NewSprite("Đốm sáng", AmbienceSprites.SoftDot, glow, order);
            WorldSun.Cast(body);
            if (definition.block > 0f)
                gameObject.AddComponent<CircleCollider2D>().radius = definition.block;
            if (definition.sprite != null)
            {
                width = definition.sprite.bounds.size.x;
                top = definition.sprite.bounds.max.y;
            }
        }

        private SpriteRenderer NewSprite(string label, Sprite sprite, Material material, int order)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var image = go.AddComponent<SpriteRenderer>();
            image.sprite = sprite;
            image.sortingOrder = order;
            if (material != null)
                image.sharedMaterial = material;
            return image;
        }

        private void Start()
        {
            if (kind == null)
            {
                Debug.LogWarning("Điểm hái chưa được cấu hình (GatherSpawner dựng điểm hái, không đặt tay vào scene).", this);
                enabled = false;
                return;
            }
            sky = FindAnyObjectByType<DayNightCycle>();
            Place();
            Refresh(true);
        }

        /// <summary>Đặt hình, bóng và quầng sáng vào cảnh theo chỗ đứng trên mặt bằng.</summary>
        internal void Place()
        {
            Vector2 plan = transform.position;
            inScene = TongMonView.Active != null;
            if (inScene)
            {
                ground = TongMonView.GroundPoint(plan);
                TongMonView.Stand(body.transform, ground, Vector3.one);
                HinhPixel.Align(body.transform);
                sunlight = Mathf.InverseLerp(0.25f, 0.85f, TongMonView.SunAt(plan));
                // bóng nằm trên mặt đất, như bóng nhân vật chính
                float sin = Mathf.Sin(TongMonView.Elevation * Mathf.Deg2Rad);
                shadow.transform.SetPositionAndRotation(
                    TongMonView.ToView(plan, TongMonView.HeightAt(plan) + 0.03f) + new Vector3(0f, 0f, -0.02f),
                    TongMonView.GroundRotation * Quaternion.Euler(90f, 0f, 0f));
                shadow.transform.localScale = new Vector3(width * 0.8f, width * 0.28f / sin, 1f);
            }
            else
            {
                // scene phẳng: hình đứng ngay tại chỗ
                ground = plan;
                body.transform.localPosition = Vector3.zero;
                shadow.transform.localPosition = Vector3.zero;
                shadow.transform.localScale = new Vector3(width * 0.8f, width * 0.28f, 1f);
            }
            headAnchor = ground + new Vector3(0f, top + 0.05f, 0f);
            // quầng sáng và đốm sáng quay mặt về camera, nhích về phía camera để mặt đất phía trước không cắt mất
            halo.transform.SetPositionAndRotation(ground + new Vector3(0f, top * 0.45f, -0.5f), Quaternion.identity);
            halo.transform.localScale = Vector3.one * (width * 1.7f);
        }

        /// <summary>Xem đã tới giờ mọc lại chưa; đổi hình khi trạng thái đổi.</summary>
        private void Refresh(bool force)
        {
            long now = WorldState.Now;
            WorldState world = SaveGame.Current.world;
            long left = world.SecondsLeft(spotId, now);
            // đồng hồ máy bị chỉnh lùi: không bắt chờ lâu hơn một lần mọc
            if (left > kind.respawnSeconds)
            {
                world.Wait(spotId, kind.respawnSeconds, now);
                left = kind.respawnSeconds;
            }
            bool nowReady = left <= 0;
            if (nowReady == ready && !force)
                return;
            ready = nowReady;
            Show();
        }

        private void Show()
        {
            bool visible = ready || kind.spent != null;
            body.sprite = ready || kind.spent == null ? kind.sprite : kind.spent;
            body.enabled = visible;
            shadow.enabled = visible;
            halo.enabled = ready;
            foreach (var mote in motes)
                mote.enabled = ready;
        }

        private void Update()
        {
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + 0.5f;
                Refresh(false);
            }
            float night = sky != null ? sky.Darkness : 0f;
            if (inScene)
            {
                WorldSun.Tread(ground, 0.45f + 0.5f * width, false);
                // chỗ có nắng và bóng thật thì không tự tô tối, đốm bóng dưới gốc cũng thôi
                float real = WorldSun.WeightAt(ground);
                body.color = Color.Lerp(ShadeTint, Color.white, Mathf.Lerp(Mathf.Lerp(sunlight, 1f, night), 1f, real));
                shadow.color = new Color(ShadowColor.r, ShadowColor.g, ShadowColor.b, ShadowColor.a * (1f - real));
            }
            if (!ready)
                return;

            // quầng sáng thở nhẹ; ban đêm đậm hơn
            Color glow = kind.glow;
            float strength = Mathf.Min(1f, glow.a * Mathf.Lerp(1f, 2.4f, night));
            float breath = 0.75f + 0.25f * Mathf.Sin((Time.time + seed) * 2.1f);
            halo.color = new Color(glow.r, glow.g, glow.b, strength * breath);
            // đốm sáng bay lên từ gốc rồi tan
            for (int i = 0; i < Motes; i++)
            {
                float t = Mathf.Repeat(Time.time * 0.32f + (float)i / Motes + seed, 1f);
                float x = Mathf.Sin(seed * 3.7f + i * 2.3f + t * 2.5f) * width * 0.32f;
                motes[i].transform.SetPositionAndRotation(ground + new Vector3(x, 0.08f + t * top * 1.5f, -0.5f),
                    Quaternion.identity);
                motes[i].transform.localScale = Vector3.one * Mathf.Lerp(0.09f, 0.05f, t);
                motes[i].color = new Color(glow.r, glow.g, glow.b, Mathf.Sin(t * Mathf.PI) * Mathf.Min(1f, strength * 2.2f));
            }
        }

        public override void Interact(PlayerInteractor who)
        {
            if (!ready)
                return;
            int room = ItemBook.Room(kind.itemId);
            if (room <= 0)
                return;     // lời nhắc đã ghi "Túi đã đầy"
            int amount = Mathf.Min(room, Random.Range(kind.min, Mathf.Max(kind.min, kind.max) + 1));
            // đặt giờ mọc lại trước: Give ghi bản lưu một lần cho cả hai rồi mới phát ItemCollected
            SaveGame.Current.world.Wait(spotId, kind.respawnSeconds, WorldState.Now);
            ready = false;
            Show();
            ItemBook.Give(kind.itemId, amount);
        }
    }
}
