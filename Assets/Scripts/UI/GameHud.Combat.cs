using PhamNhanVanDao.World;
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
            private int hp = -1;

            public PostLabel(RectTransform parent, Font font)
            {
                panel = UiKit.Rect("Mộc nhân", parent, Vector2.one * .5f, new Vector2(.5f, 0),
                    Vector2.zero, new Vector2(144, 33));
                UiKit.Rounded(panel, 7, new Color(.05f, .095f, .11f, .93f));
                UiKit.Border(panel, 7, new Color(.96f, .77f, .41f, .75f));
                caption = UiKit.Label(panel, 3, 1, 138, 22, "", font, 14, UiKit.Paper, TextAnchor.MiddleCenter, true);
                UiKit.Paint(UiKit.TopLeft("Nền", panel, 8, 24, 128, 4), new Color(.27f, .14f, .13f));
                fill = UiKit.TopLeft("Độ bền", panel, 8, 24, 128, 4);
                UiKit.Paint(fill, new Color(.98f, .46f, .22f));
                popup = UiKit.Shadowed(UiKit.Label(panel, -28, -38, 200, 36, "", font, 21, UiKit.Gold,
                    TextAnchor.MiddleCenter, true), 2, 1);
            }

            public void Draw(SectCombat.Post post, bool show, RectTransform root, Camera camera)
            {
                if (panel.gameObject.activeSelf != show) panel.gameObject.SetActive(show);
                if (!show) return;
                Vector2 screen = camera.WorldToScreenPoint(post.Ground + Vector3.up * 1.55f);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var at);
                panel.anchoredPosition = at;
                if (post.Hp != hp)
                {
                    hp = post.Hp;
                    caption.text = hp == 0 ? "Đang phục hồi" : $"Mộc nhân  {hp}/{SectCombat.Post.MaxHp}";
                    fill.sizeDelta = new Vector2(128f * hp / SectCombat.Post.MaxHp, 4);
                    string name = post.Move switch { 0 => "Hoành trảm", 1 => "Nghịch trảm", _ => "Đột thứ" };
                    popup.text = $"{name}  −{post.Damage}";
                }
                float t = post.Age / .44f;
                popup.enabled = t < 1;
                if (!popup.enabled) return;
                Color ink = post.Move == 2 ? new Color(1, .63f, .28f) : UiKit.Gold;
                ink.a = 1 - Mathf.InverseLerp(.68f, 1, t);
                popup.color = ink;
                popup.rectTransform.anchoredPosition = new Vector2(-28, 35 + 38 * t);
            }
        }

        private PostLabel[] postLabels;

        private void PlaceCombatLabels()
        {
            var view = TongMonView.Active;
            if (!view || player.Actions == null) return;
            var posts = player.Actions.Combat.Posts;
            postLabels ??= new PostLabel[posts.Length];
            bool free = player.enabled && !guide.gameObject.activeSelf && !(view.Flights?.Watching >= 0);
            for (int i = 0; i < posts.Length; i++)
            {
                var post = posts[i];
                bool show = free && post.Placed && (post.Feet - (Vector2)player.transform.position).sqrMagnitude < 36;
                if (show) postLabels[i] ??= new PostLabel(root, font);
                postLabels[i]?.Draw(post, show, root, view.View);
            }
        }
    }
}
