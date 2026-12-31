using PhamNhanVanDao.World;
using PhamNhanVanDao.SkillTrial;
using UnityEngine;
using UnityEngine.UI;

namespace PhamNhanVanDao.UI
{
    internal sealed partial class GameHud
    {
        private sealed class PostLabel
        {
            private readonly RectTransform panel, fill;
            private readonly Text caption, popup;
            private int hp = -1, serial=-1;
            private string status;
            private bool inlineDamage;

            public PostLabel(RectTransform parent, Font font)
            {
                panel = UiKit.Rect("Người rơm", parent, Vector2.one * .5f, new Vector2(.5f, 0),
                    Vector2.zero, new Vector2(182, 33));
                UiKit.Rounded(panel, 7, new Color(.05f, .095f, .11f, .93f));
                UiKit.Border(panel, 7, new Color(.96f, .77f, .41f, .75f));
                caption = UiKit.Label(panel, 3, 1, 176, 22, "", font, 15, UiKit.Paper, TextAnchor.MiddleCenter, true);
                UiKit.Paint(UiKit.TopLeft("Nền", panel, 8, 24, 166, 4), new Color(.27f, .14f, .13f));
                fill = UiKit.TopLeft("Độ bền", panel, 8, 24, 166, 4);
                UiKit.Paint(fill, new Color(.98f, .46f, .22f));
                popup = UiKit.Shadowed(UiKit.Label(panel, -84, -38, 350, 36, "", font, 21, UiKit.Gold,
                    TextAnchor.MiddleCenter, true), 2, 1);
            }

            public void Draw(SectCombat.Post post, bool show, RectTransform root, Camera camera, SectCombat.Post[] posts)
            {
                if (panel.gameObject.activeSelf != show) panel.gameObject.SetActive(show);
                if (!show) return;
                var bounds=root.rect;
                Vector3 shown=SectCombatView.PresentedFeet(post);
                Vector2 feet = Rect.NormalizedToPoint(bounds, camera.WorldToViewportPoint(shown));
                float scale = bounds.height / (2 * camera.orthographicSize);
                Vector2 at = feet + Vector2.up * (1.5f * scale);
                // Nếu hàng sau quá gần, đặt thanh máu dưới chân bia và ghi sát thương ngay trên thanh.
                float space = bounds.yMax - at.y - 6;
                float clearance = panel.rect.width * .5f + .66f * scale + 4;
                foreach (var other in posts)
                {
                    if (!other.Placed || other == post || other.Foe) continue;
                    Vector2 offset = (SectCombatView.PresentedFeet(other) - shown) * scale;
                    if (offset.y > 0 && Mathf.Abs(offset.x) < clearance)
                        space = Mathf.Min(space, offset.y - 1.5f * scale - 4);
                }
                if (space < panel.rect.height) at.y = feet.y - panel.rect.height - 6;
                float margin=panel.rect.width*.5f+10;
                at.x=Mathf.Clamp(at.x,bounds.xMin+margin,bounds.xMax-margin);
                at.y=Mathf.Clamp(at.y,bounds.yMin+100,bounds.yMax-panel.rect.height-6);
                panel.anchoredPosition = at;
                string effect = post.Seal.Held?"Khóa không":post.Flying?"Bia bay":
                    post.SlowUntil>Time.time?"Trói chân":post.WeakenUntil>Time.time?"Suy yếu":
                    post.MarkUntil>Time.time?"Đã ghi dấu":"Người rơm";
                float t = post.Age / .44f;
                bool compact = space < 110 && t < 1 && post.Damage > 0;
                if (post.Hp != hp || post.Serial != serial || effect!=status || inlineDamage != compact)
                {
                    inlineDamage = compact;
                    serial=post.Serial;
                    status=effect;
                    hp = post.Hp;
                    bool burst=post.BurstHits>1;
                    int loss=burst?post.BurstDamage:post.Damage;
                    caption.text = hp == 0 ? "Đang phục hồi" : compact ? $"−{loss}    {hp}/{post.Capacity}" : $"{status}  {hp}/{post.Capacity}";
                    fill.sizeDelta = new Vector2(166f * hp / post.Capacity, 4);
                    bool rain=post.Source==CrimsonArts.Prison;
                    popup.text = burst ? $"{post.Caption} ×{post.BurstHits}  −{loss}" :
                        post.Damage==0 ? post.Caption : rain ? $"−{post.Damage}" : $"{post.Caption}  −{post.Damage}";
                    popup.fontSize=rain && post.Move==BloodStorm.LastBeat ? 29 : 21;
                }
                popup.enabled = t < 1 && !compact;
                if (!popup.enabled) return;
                Color ink = post.Move == 2 ? new Color(1, .63f, .28f) : UiKit.Gold;
                ink.a = 1 - Mathf.InverseLerp(.68f, 1, t);
                popup.color = ink;
                float half=popup.rectTransform.rect.width*.5f+8;
                float center=Mathf.Clamp(at.x,bounds.xMin+half,bounds.xMax-half);
                popup.rectTransform.anchoredPosition = new Vector2(-84+center-at.x, 35 + 38 * t);
            }
        }

        private PostLabel[] postLabels;

        private void PlaceCombatLabels()
        {
            var view = TongMonView.Active;
            if (!view || player.Actions == null) return;
            var combat = player.Actions.Combat;
            var posts = combat.Posts;
            postLabels ??= new PostLabel[posts.Length];
            bool free = player.enabled && !guide.gameObject.activeSelf;
            // Trong cụm bia chỉ hiện tên bia gần nhất và những bia đang chịu tác động.
            Vector2 feet = player.transform.position;
            for (int i = 0; i < posts.Length; i++)
            {
                var post = posts[i];
                if (post.Foe) continue;     // quái có thanh máu riêng (GameHud.Enemies)
                bool affected = post.Seal.Held || post.Flying || post.Hp < post.Capacity || post.MarkUntil > Time.time ||
                                post.SlowUntil > Time.time || post.WeakenUntil > Time.time;
                bool show = free && post.Placed && (post == combat.NearbyPost || (affected &&
                    (post.Feet - feet).sqrMagnitude < (post.Age < 1 ? 121 : 36)));
                if(combat.ScrollCinematic)
                    show &= post.Source==combat.Skill.id && post.Age<.59f && combat.Age>=combat.Skill.contacts[0];
                if (show) postLabels[i] ??= new PostLabel(root, font);
                postLabels[i]?.Draw(post, show, root, view.View, posts);
            }
        }
    }
}
