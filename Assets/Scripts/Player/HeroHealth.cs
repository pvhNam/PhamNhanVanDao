using System.Collections;
using System.Collections.Generic;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.UI;
using PhamNhanVanDao.World;
using UnityEngine;

namespace PhamNhanVanDao.Player
{
    /// <summary>
    /// Nhân vật bị đánh ngoài thế giới mở: mọi sát thương lên khí huyết đi qua <see cref="Hurt"/>, nên trang bị giảm đòn,
    /// chiêu hộ thể (và sau này né, khiên) chen vào được ở một chỗ. Hết khí huyết thì ngất, được đưa về truyền tống trận
    /// đã kích hoạt hoặc trận môn gần nhất với một phần khí huyết; không mất đồ. Trúng độc thì mỗi giây mất thêm một ít
    /// (<see cref="Poison"/>). Tự gắn vào nhân vật khi bị đánh lần đầu.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(150)]
    internal sealed class HeroHealth : MonoBehaviour
    {
        // bị đánh ngất: nằm chừng này giây rồi mới được đưa đi, tỉnh dậy được bảo hộ thêm một lúc
        private const float FaintSeconds = 1.2f, SafeSeconds = 3f, WakeHealth = 0.4f;
        private const float FlashSeconds = 0.28f;
        private static readonly Color HurtTint = new(1f, 0.36f, 0.32f), PoisonTint = new(0.55f, 0.95f, 0.35f);

        private PlayerController player;
        private SpriteRenderer body;
        private float flashUntil, safeUntil, absorbed, guardUntil, poisonLeft, poisonRate, poisonTick;
        private string poisonBy;
        private bool fainting;

        internal static HeroHealth Of(PlayerController hero)
        {
            if (!hero.TryGetComponent<HeroHealth>(out var health))
            {
                health = hero.gameObject.AddComponent<HeroHealth>();
                health.player = hero;
                health.body = hero.GetComponentInChildren<PlayerSpriteAnimation>(true).GetComponent<SpriteRenderer>();
            }
            return health;
        }

        /// <summary>
        /// Đánh được người chơi lúc này không. Đang mở túi đồ, bản đồ, hội thoại, nhập định, qua cổng (đều tắt điều khiển),
        /// đang diễn chiêu có cảnh quay, hoặc vừa tỉnh dậy thì không.
        /// </summary>
        internal static bool Vulnerable(PlayerController hero)
        {
            if (hero == null || !hero.isActiveAndEnabled || hero.Actions == null)
                return false;
            var combat = hero.Actions.Combat;
            if (combat.Down || combat.ScrollCinematic)
                return false;
            return !hero.TryGetComponent<HeroHealth>(out var health) || !health.fainting && Time.time >= health.safeUntil;
        }

        /// <summary>Người chơi còn nhiễm độc bao nhiêu giây (0 là không).</summary>
        internal static float PoisonLeft(PlayerController hero) =>
            hero != null && hero.TryGetComponent<HeroHealth>(out var health) ? health.poisonLeft : 0f;

        /// <summary>
        /// Nhiễm độc: mỗi giây mất <paramref name="perSecond"/> khí huyết. Độc đã vào người nên hộ thể, giảm đòn không đỡ được
        /// nữa. Trúng thêm lần nữa thì lấy mức mạnh hơn và tính lại thời gian, không cộng dồn.
        /// </summary>
        internal void Poison(float perSecond, float seconds, string by)
        {
            if (perSecond <= 0f || fainting)
                return;
            if (poisonLeft <= 0f)
                poisonTick = poisonRate = 0f;
            poisonRate = Mathf.Max(poisonRate, perSecond);
            poisonLeft = Mathf.Max(poisonLeft, seconds);
            poisonBy = by;
        }

        private void Update()
        {
            // mở túi đồ, hội thoại, qua cổng… thì độc ngừng chạy chứ không tự hết: mở túi không né được độc
            if (poisonLeft <= 0f || !Vulnerable(player))
                return;
            float dt = Mathf.Min(Time.deltaTime, poisonLeft);
            poisonLeft -= dt;
            poisonTick += dt;
            if (poisonTick < 0.999f)
                return;
            poisonTick -= 1f;     // trừ chứ không đặt về 0: 4 giây phải đủ 4 nhịp
            Lose(Mathf.Max(1, Mathf.RoundToInt(poisonRate)), poisonBy, true);
        }

        /// <summary>
        /// Trừ khí huyết sau khi trừ giảm đòn của trang bị và lớp hộ thể đang bật. <paramref name="by"/> là tên kẻ đánh.
        /// Trả về số khí huyết đã mất.
        /// </summary>
        internal int Hurt(float damage, string by)
        {
            if (damage <= 0f || !Vulnerable(player))
                return 0;
            var combat = player.Actions.Combat;
            float left = damage * (1f - Mathf.Clamp01(player.Actions.Bag.GuardBonus * 0.01f));
            if (combat.Manifesting)
                left = 0f;      // Pháp Tướng Trấn Sơn: miễn sát thương trong lúc triệu pháp thân
            if (combat.GuardTime > Time.time)
            {
                // lớp hộ thể đỡ được tổng cộng combat.Barrier; dựng lại lớp mới thì tính lại từ đầu
                if (!Mathf.Approximately(guardUntil, combat.GuardTime))
                {
                    guardUntil = combat.GuardTime;
                    absorbed = 0f;
                }
                float block = Mathf.Clamp(combat.Barrier - absorbed, 0f, left);
                absorbed += block;
                left -= block;
            }
            return Lose(Mathf.RoundToInt(left), by, false);
        }

        private int Lose(int lost, string by, bool poison)
        {
            Vector3 head = TongMonView.GroundPoint(player.transform.position) +
                           new Vector3(0f, TongMonView.CharacterHeight + player.Actions.Altitude * 0.866f, 0f);
            if (GameHud.Instance != null)
                GameHud.Instance.PopNumber(head, lost, false, true, poison);
            if (lost <= 0)
                return 0;
            if (!poison)
                flashUntil = Time.time + FlashSeconds;
            if (SaveGame.Player.LoseHp(lost))
                StartCoroutine(Faint(by));
            return lost;
        }

        private IEnumerator Faint(string by)
        {
            fainting = true;
            poisonLeft = 0f;
            player.enabled = false;
            GameHud.Notice($"Bị {by} đánh ngất\nĐồng môn đưa ngươi về nơi an toàn");
            yield return new WaitForSeconds(FaintSeconds);
            Vector2 to = Refuge(player.transform.position);
            SaveGame.Player.hp = Mathf.Ceil(SaveGame.Player.HpLimit * WakeHealth);
            SaveGame.Save();
            player.enabled = true;
            CongChuyenCanh.Jump(player, to, Wake);
            // đang qua cổng đúng lúc đó thì Jump không chạy: vẫn phải tỉnh lại
            yield return new WaitForSeconds(8f);
            if (fainting)
                Wake();
        }

        private void Wake()
        {
            fainting = false;
            safeUntil = Time.time + SafeSeconds;
        }

        /// <summary>Truyền tống trận đã kích hoạt hoặc trận môn gần nhất; không có thì nằm lại chỗ cũ.</summary>
        private static Vector2 Refuge(Vector2 from)
        {
            Vector2 best = from;
            float nearest = float.MaxValue;
            void Consider(Vector2 at)
            {
                float d = (at - from).sqrMagnitude;
                if (d >= nearest)
                    return;
                nearest = d;
                best = at;
            }
            if (WorldMap.Active != null)
            {
                var arrays = new List<SectMapDisplay.Spot>();
                WorldMap.Active.CollectArrays(arrays);
                foreach (var spot in arrays)
                    if (spot.Ready)
                        Consider(spot.At);
            }
            foreach (var gate in CongChuyenCanh.All)
                if (gate != null && gate.IsBarrierGate)
                    Consider(gate.Arrive);
            return best;
        }

        private void OnDisable()
        {
            // rời scene giữa lúc ngất: không để nhân vật kẹt ở trạng thái đó
            fainting = false;
            poisonLeft = 0f;
        }

        // sau khi TongMonView đặt màu thân của khung hình này
        private void LateUpdate()
        {
            if (body == null)
                return;
            if (poisonLeft > 0f)
            {
                // người ngả xanh, đậm nhạt theo nhịp
                Color sick = Color.Lerp(body.color, body.color * PoisonTint, 0.55f + 0.25f * Mathf.Sin(Time.time * 6f));
                sick.a = body.color.a;
                body.color = sick;
            }
            float flash = Mathf.Clamp01((flashUntil - Time.time) / FlashSeconds);
            if (fainting)
                flash = Mathf.Max(flash, 0.55f);
            if (flash > 0f)
            {
                Color tint = Color.Lerp(body.color, HurtTint, flash);
                tint.a = body.color.a;
                body.color = tint;
            }
        }
    }
}
