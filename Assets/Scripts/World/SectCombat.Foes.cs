using PhamNhanVanDao.Enemies;
using PhamNhanVanDao.SkillTrial;
using UnityEngine;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Nối quái ngoài thế giới vào bộ chiến đấu. Mỗi con quái ở gần chiếm một ô ở cuối <see cref="Posts"/>, như một cái
    /// bia biết đi: chỗ đứng và máu đọc từ quái, đòn trúng ô thì chuyển sang <see cref="Enemy.TakeHit"/>. Nhờ vậy đòn đánh
    /// thường, chiêu thức và hiệu ứng trúng đòn đều dùng nguyên luật nhắm sẵn có, không phải viết riêng cho quái.
    /// </summary>
    internal sealed partial class SectCombat
    {
        private const int FoeSlots = 12;
        // chiêu xa nhất với tới 13 m (Vạn Kiếm Huyết Ngục: tầm 9 m, bán kính 4 m)
        private const float FoeRange = 14f, FoeLinger = 1.2f;
        private static readonly int FirstFoe = FirstYardPost + TongMonBackdrop.TrainingSites.Length;

        // con đang bị chiêu bám theo: bia đứng yên, còn quái chạy trong lúc ra chiêu
        private Post chased;

        internal sealed partial class Post
        {
            /// <summary>Con quái đang chiếm ô này; null nếu là bia hoặc người chơi khác.</summary>
            public Enemy Foe { get; private set; }

            /// <summary>Vừa mất máu trong khung hình trước.</summary>
            internal bool Wounded { get; private set; }

            /// <summary>Nửa bề ngang thân, cộng vào tầm và bề rộng của đòn. Bia tập là 0 nên luật cũ giữ nguyên.</summary>
            public float Girth => Foe ? Foe.Radius : 0f;

            /// <summary>Thân quái chiếm thêm bao nhiêu độ mỗi bên khi nhìn từ khoảng cách này.</summary>
            public float Slack(float distance) => Foe ? Mathf.Atan2(Foe.Radius, distance) * Mathf.Rad2Deg : 0f;

            /// <summary>Quái dí sát người: đòn nào cũng trúng, kể cả khi nó lệch khỏi hướng ngắm.</summary>
            public bool Hugging(float distance) => Foe && distance < Foe.Radius + 0.3f;

            internal void Follow(Enemy foe)
            {
                Release();
                Recover();
                Foe = foe;
                Source = Caption = null;
                Placed = true;
                Read();
            }

            /// <summary>Chép chỗ đứng, máu từ quái; chép trạng thái chiêu gây ra sang quái.</summary>
            internal void Read()
            {
                Wounded = false;
                Feet = Foe.Position;
                Ground = TongMonView.GroundPoint(Feet);
                Hp = Foe.Hp;
                Capacity = Foe.MaxHp;
                Foe.SlowUntil = SlowUntil;
                Foe.WeakUntil = WeakenUntil;
                Foe.MarkUntil = MarkUntil;
                Foe.Lift = Foe.Kind.Steady ? 0f : AirHeight + LaunchHeight;
            }

            internal void Release()
            {
                if (Foe)
                {
                    Foe.Lift = 0f;
                    Foe.StageOrder = 0;
                    Foe.StagePressure = 0;
                }
                Foe = null;
                Hide();
            }

            /// <summary>Chuyển một cú trúng sang quái. Lực đẩy và độ khựng của chiêu lấy theo <see cref="SkillMotion"/>.</summary>
            private void StrikeFoe(int move, int damage, Vector2 way, string skill)
            {
                // đòn thường: đòn thứ ba của chuỗi đẩy xa hơn và ngắt được cú cắn
                float push = move == 2 ? 0.9f : 0.35f, stun = move == 2 ? HitInfo.HeavyStun : 0f;
                string school = null;
                if (skill != null)
                {
                    var motion = SkillMotion.For(skill, move, skill == TrialRelics.Myriad && move != 2);
                    push = motion.Push / TrialState.PixelsPerMetre;
                    stun = Mathf.Max(0f, motion.Span - Enemy.HurtSeconds);
                    if (SectArts.ById.TryGetValue(skill, out var art))
                        school = art.group;
                }
                var view = TongMonView.Active;
                Foe.TakeHit(new HitInfo(damage, view ? view.gameObject : null, way * push, stun, school));
                Hp = Foe.Hp;
                Wounded |= damage > 0;
            }
        }

        /// <summary>Đầu mỗi khung hình: cập nhật các ô quái, nhận con mới tới gần, bỏ con đã chết hay đi xa.</summary>
        private void SyncFoes(Vector2 feet)
        {
            for (int i = FirstFoe; i < Posts.Length; i++)
            {
                var post = Posts[i];
                if (post.Foe is null)
                    continue;
                // đang ra chiêu thì giữ nguyên ô, để chiêu không nhảy sang con khác giữa chừng
                bool gone = post.Foe && !Casting && (!post.Foe.Alive ? post.Age > FoeLinger :
                    !post.Foe.Exposed || (post.Foe.Position - feet).sqrMagnitude > FoeRange * FoeRange);
                if (!post.Foe || gone)
                {
                    post.Release();
                    continue;
                }
                // ra tay thì lộ mình. Xét ở khung sau chứ không ngay lúc trúng, vì một nhát ám sát có thể trúng nhiều con
                if (post.Wounded)
                    HiddenTime = 0f;
                post.Read();
            }
            foreach (var foe in Enemy.All)
                if (foe.Exposed && (foe.Position - feet).sqrMagnitude < FoeRange * FoeRange)
                    Seat(foe);
            for (int i = FirstFoe; i < Posts.Length; i++)
                if (Posts[i].Foe && Bound(Posts[i]))
                    Posts[i].Foe.Hold(0.15f);
        }

        /// <summary>Đất rung vì quái to giáng đòn: rung màn hình như chiêu nặng, tắt dần trong chốc lát.</summary>
        internal void Jolt(float strength) => Quake = Mathf.Max(Quake, strength);

        private void Seat(Enemy foe)
        {
            Post free = null;
            for (int i = FirstFoe; i < Posts.Length; i++)
            {
                if (ReferenceEquals(Posts[i].Foe, foe))
                    return;
                if (Posts[i].Foe is null)
                    free ??= Posts[i];
            }
            free?.Follow(foe);
        }

        /// <summary>
        /// Đang bị trận của chiêu khoá tại chỗ: các chiêu Huyết Ảnh và Bế Môn Hoán Thế đánh nhiều nhịp vào một chỗ cố định,
        /// quái đứng trong trận không chạy ra được cho tới nhịp cuối.
        /// </summary>
        private bool Bound(Post post)
        {
            if (!Casting || Skill.contacts == null || Beat >= Skill.contacts.Length)
                return false;
            if (Skill.id == HeavenScroll.Id)
                return post.Seal.Held || (post.Feet - Goal).sqrMagnitude <= Skill.radius * Skill.radius;
            return Skill.Crimson && CrimsonArts.InZone(Skill, Goal, post.Feet, post == Targets[0]);
        }

        /// <summary>Lúc bắt đầu chiêu: nhắm vào một con quái thì chỗ đánh đi theo nó tới khi chiêu chạm.</summary>
        private void Lock(Post target) =>
            // PvP fire travels along the line announced with Ignite.
            chased = target != null && target.Foe &&
                     (Skill.IsFlame || Skill.contacts is not { Length: > 0 }) && !IsDash && !SelfCast && !Myriad &&
                     Goal == target.Feet ? target : null;

        private void Chase(Vector2 feet, float before)
        {
            if (chased == null)
                return;
            // chưởng của Pháp Tướng giáng xuống một ấn vẽ sẵn dưới đất: khoá chỗ sớm hơn một chút cho kịp thấy
            float until = PalmStrike ? Release - 0.12f : Arrival + PairGap + (Skill.mode == "Combo" ? 0.44f : Skill.mode == "Boomerang" ? 0.28f : 0f);
            // Track the moving enemy during wind-up and flight only. Later area
            // attacks stay anchored at impact even if the enemy runs away.
            if (Skill.IsFlame) until = Arrival;
            if (!chased.Placed || (!chased.Foe && chased.Opponent==null) || chased.Hp <= 0 || before >= until)
            {
                chased = null;
                return;
            }
            Vector2 way = chased.Feet - feet;
            float distance = way.magnitude;
            if (distance > Skill.range + chased.Girth)
                return;
            Goal = chased.Feet;
            if (distance < 0.05f || PalmStrike)
                return;
            Aim = way / distance;
            look.Face(Aim);
        }
    }
}
