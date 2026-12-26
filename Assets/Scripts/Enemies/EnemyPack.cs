using System.Collections.Generic;
using PhamNhanVanDao.Player;
using PhamNhanVanDao.World;
using UnityEngine;

namespace PhamNhanVanDao.Enemies
{
    /// <summary>
    /// Một bầy quái: nhìn người chơi hộ cả bầy, báo động cho cả bầy khi một con thấy hoặc bị đánh, chia chỗ đứng vây
    /// quanh (ưu tiên sau lưng), chỉ cho một con (bầy ong: vài con) lao cắn mỗi lúc, và bỏ đuổi khi người chơi đã chạy xa hoặc
    /// mất dấu. Loài hiền thì không có báo động cả bầy: con nào ở gần con bị động thì bỏ chạy theo (<see cref="Scare"/>).
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-10)]
    internal sealed class EnemyPack : MonoBehaviour
    {
        // mất dấu (tàng hình, mở túi đồ, nhập định, bay lên cao…) chừng này giây thì bỏ đuổi
        private const float LoseAfter = 6f;
        // bay cao hơn chừng này thì quái không với tới, cũng không để ý
        private const float OutOfReach = 1.5f;
        // góc lệch so với sau lưng người chơi của từng con, theo thứ tự trong bầy
        private static readonly float[] Slots = { 0f, 75f, -75f, 140f, -140f };

        private readonly List<Enemy> members = new();
        private EnemyDefinition kind;
        private PlayerController player;
        private Vector2 centre;
        private readonly List<Enemy> biters = new();
        private float nextBite, lastSeen, back;

        internal IReadOnlyList<Enemy> Members => members;
        /// <summary>Cả bầy đang săn người chơi.</summary>
        internal bool Alerted { get; private set; }
        /// <summary>Chỗ người chơi đứng lần cuối bầy còn thấy.</summary>
        internal Vector2 Target { get; private set; }
        /// <summary>Người chơi đang ở chỗ quái thấy được và đánh được.</summary>
        internal bool Visible { get; private set; }
        internal float HeroAltitude { get; private set; }
        internal Vector2 HeroVelocity { get; private set; }
        internal PlayerController Hero => player;

        internal void Configure(EnemyDefinition definition, EnemyDefinition.Camp camp, Material lit, Material glow, int order)
        {
            kind = definition;
            for (int i = 0; i < camp.spots.Count; i++)
            {
                centre += camp.spots[i] / camp.spots.Count;
                var body = new GameObject($"{definition.title} #{i + 1}");
                body.transform.SetParent(transform, false);
                var enemy = body.AddComponent<Enemy>();
                enemy.Configure(definition, this, $"{camp.id}#{i + 1}", camp.spots[i], lit, glow, order);
                members.Add(enemy);
            }
        }

        private void Update()
        {
            if (player == null)
            {
                player = TongMonView.Active != null ? TongMonView.Active.GetComponent<PlayerController>() : null;
                if (player == null || player.Actions == null)
                {
                    player = null;
                    Visible = false;
                    return;
                }
            }
            var actions = player.Actions;
            Vector2 feet = player.transform.position;
            // chiêu đưa người lên không (Vạn Kiếm Quy Tông, Huyết Ngục…) cũng làm cú cắn không với tới
            HeroAltitude = actions.Altitude + actions.Combat.Lift;
            HeroVelocity = player.Velocity;
            Visible = HeroHealth.Vulnerable(player) && actions.Altitude < OutOfReach && actions.Combat.HiddenTime <= Time.time;
            if (Visible && (Alerted || (feet - centre).sqrMagnitude < 60f * 60f))
                Target = feet;
            if (!Alerted)
                return;

            if (Visible)
                lastSeen = Time.time;
            // sau lưng người chơi xoay chậm lại, để bầy không chạy loạn mỗi lần người chơi quay mặt
            Vector2 facing = actions.Facing;
            back = Mathf.MoveTowardsAngle(back, Mathf.Atan2(-facing.y, -facing.x) * Mathf.Rad2Deg, 100f * Time.deltaTime);
            if ((feet - centre).magnitude > kind.leash || Time.time - lastSeen > LoseAfter)
                CalmDown();
        }

        /// <summary>Một con thấy người chơi hoặc bị đánh: cả bầy vào cuộc, con sau chậm hơn con trước một nhịp.</summary>
        internal void Rouse(Enemy first)
        {
            if (player == null)
                return;
            if (kind.Timid)
            {
                Scare(first);
                return;
            }
            lastSeen = Time.time;       // còn bị đánh thì còn biết người chơi ở đâu
            if (Alerted)
                return;
            Alerted = true;
            Target = player.transform.position;
            nextBite = Time.time + 1.1f;
            Vector2 facing = player.Actions.Facing;
            back = Mathf.Atan2(-facing.y, -facing.x) * Mathf.Rad2Deg;
            float delay = 0.25f;
            first.Wake(delay);
            foreach (var member in members)
                if (member != first)
                    member.Wake(delay += Random.Range(0.12f, 0.3f));
        }

        /// <summary>Một con giật mình: nó và các con đứng quanh đó bỏ chạy, con ở xa vẫn gặm cỏ.</summary>
        private void Scare(Enemy first)
        {
            Target = player.transform.position;
            foreach (var member in members)
                if (member == first)
                    member.Bolt(0.22f);
                else if ((member.Position - first.Position).sqrMagnitude < 36f)
                    member.Bolt(Random.Range(0.3f, 0.6f));
        }

        private void CalmDown()
        {
            Alerted = false;
            biters.Clear();
            foreach (var member in members)
                member.Retreat();
        }

        /// <summary>Chỗ con này nên đứng khi vây: sau lưng, rồi hai bên. Chia lại theo số con còn sống.</summary>
        internal Vector2 SlotFor(Enemy enemy)
        {
            // tinh anh chậm và đánh một mình: đi thẳng tới, không vòng ra sau lưng
            if (kind.Steady)
            {
                Vector2 off = enemy.Position - Target;
                return Target + (off.sqrMagnitude > 0.01f ? off.normalized : Vector2.up) * Mathf.Max(0.5f, kind.lunge - 1f);
            }
            int rank = 0;
            foreach (var member in members)
            {
                if (member == enemy)
                    break;
                if (member.Alive)
                    rank++;
            }
            // loài nổ bào tử: sấn thẳng tới sát người chơi, mỗi con một phía
            if (kind.Bursts)
            {
                Vector2 off = enemy.Position - Target;
                float at = Mathf.Atan2(off.y, off.x) + (rank % 3 - 1) * 0.5f;
                return Target + new Vector2(Mathf.Cos(at), Mathf.Sin(at)) * 0.85f;
            }
            float angle = back + Slots[rank % Slots.Length];
            // loài phun nọc: con chẵn áp sát, con lẻ đứng xa để phun
            float radius = 2.15f + (kind.Spits ? 2.4f : 0.3f) * (rank % 2);
            // không băng thẳng qua người chơi: đi vòng từng quãng
            Vector2 from = enemy.Position - Target;
            if (from.sqrMagnitude < 25f)
                angle = Mathf.MoveTowardsAngle(Mathf.Atan2(from.y, from.x) * Mathf.Rad2Deg, angle, 50f);
            angle *= Mathf.Deg2Rad;
            return Target + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        /// <summary>Xin lượt lao cắn: mỗi lúc chỉ một con (hay <see cref="EnemyDefinition.biters"/> con), cách nhau một nhịp.</summary>
        internal bool TakeTurn(Enemy enemy)
        {
            if (biters.Count >= kind.biters || !Visible || Time.time < nextBite || HeroAltitude > 0.8f)
                return false;
            biters.Add(enemy);
            // bầy ong: con thứ hai lao vào sau con thứ nhất một nhịp, để người chơi kịp thấy hai vòng đỏ
            nextBite = Time.time + 0.3f;
            return true;
        }

        internal void EndTurn(Enemy enemy)
        {
            if (!biters.Remove(enemy))
                return;
            nextBite = Time.time + Random.Range(0.35f, 0.9f);
        }
    }
}
