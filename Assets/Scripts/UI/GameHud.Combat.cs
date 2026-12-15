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
            private int hp = -1, serial=-1;
            private string status;

            public PostLabel(RectTransform parent, Font font)
            {
                panel = UiKit.Rect("Mộc nhân", parent, Vector2.one * .5f, new Vector2(.5f, 0),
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

            public void Draw(SectCombat.Post post, bool show, RectTransform root, Camera camera)
            {
                if (panel.gameObject.activeSelf != show) panel.gameObject.SetActive(show);
                if (!show) return;
                Vector2 screen = camera.WorldToScreenPoint(post.Ground + Vector3.up * 1.55f);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var at);
                var bounds=root.rect;
                float margin=panel.rect.width*.5f+10;
                at.x=Mathf.Clamp(at.x,bounds.xMin+margin,bounds.xMax-margin);
                at.y=Mathf.Clamp(at.y,bounds.yMin+100,bounds.yMax-120);
                panel.anchoredPosition = at;
                string effect = post.SlowUntil>Time.time?"Trói chân":post.WeakenUntil>Time.time?"Suy yếu":
                    post.MarkUntil>Time.time?"Đã ghi dấu":"Mộc nhân";
                if (post.Hp != hp || post.Serial != serial || effect!=status)
                {
                    serial=post.Serial;
                    status=effect;
                    hp = post.Hp;
                    caption.text = hp == 0 ? "Đang phục hồi" : $"{status}  {hp}/{post.Capacity}";
                    fill.sizeDelta = new Vector2(166f * hp / post.Capacity, 4);
                    popup.text = post.Damage==0 ? post.Caption : $"{post.Caption}  −{post.Damage}";
                }
                float t = post.Age / .44f;
                popup.enabled = t < 1;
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
            var posts = player.Actions.Combat.Posts;
            postLabels ??= new PostLabel[posts.Length];
            bool free = player.enabled && !guide.gameObject.activeSelf;
            for (int i = 0; i < posts.Length; i++)
            {
                var post = posts[i];
                bool show = free && post.Placed && (post.Feet - (Vector2)player.transform.position).sqrMagnitude < (post.Age<1 ? 121 : 36);
                if (show) postLabels[i] ??= new PostLabel(root, font);
                postLabels[i]?.Draw(post, show, root, view.View);
            }
        }
    }
}
