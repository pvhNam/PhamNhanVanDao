using PhamNhanVanDao.Enemies;
using PhamNhanVanDao.World;
using UnityEngine;
using UnityEngine.UI;

namespace PhamNhanVanDao.UI
{
    /// <summary>
    /// Phần giao chiến với quái của giao diện: tên và thanh máu trên đầu con đang đánh nhau hoặc còn vết thương, số sát
    /// thương bay lên khi quái hay nhân vật trúng đòn.
    /// </summary>
    internal sealed partial class GameHud
    {
        private const int EnemyLabels = 8, PopCount = 14;
        private const float PopSeconds = 0.85f, EnemyLabelRange = 15f;

        private static readonly Color PoisonInk = new(0.62f, 0.9f, 0.25f), PoisonBar = new(0.36f, 0.62f, 0.14f);

        private sealed class EnemyLabel
        {
            public RectTransform panel, fill;
            public Text title;
            public EnemyDefinition kind;
            public string status;
            public float shown;
        }

        private sealed class PopText
        {
            public Text text;
            public Vector3 at;
            public Color ink;
            public float born = float.NegativeInfinity, drift;
        }

        private readonly EnemyLabel[] enemyLabels = new EnemyLabel[EnemyLabels];
        private readonly PopText[] pops = new PopText[PopCount];
        private int nextPop;

        /// <summary>
        /// Cho một số bay lên từ <paramref name="at"/> (điểm trong cảnh). Người chơi mất máu thì số đỏ có dấu trừ; đòn bị
        /// hộ thể đỡ hết thì ghi "Đỡ". Mất máu vì độc (<paramref name="poison"/>) thì số xanh.
        /// </summary>
        internal void PopNumber(Vector3 at, int amount, bool heavy, bool hero, bool poison = false)
        {
            var pop = pops[nextPop] ??= NewPop();
            nextPop = (nextPop + 1) % PopCount;
            pop.at = at;
            pop.born = Time.time;
            pop.drift = Random.Range(-22f, 22f);
            pop.text.text = !hero ? amount.ToString() : amount > 0 ? "−" + amount : "Đỡ";
            pop.text.fontSize = heavy ? 30 : 23;
            pop.ink = !hero ? heavy ? new Color(1f, 0.63f, 0.28f) : UiKit.Gold :
                amount <= 0 ? UiKit.Qi : poison ? PoisonInk : new Color(1f, 0.38f, 0.32f);
        }

        private PopText NewPop()
        {
            var rect = UiKit.Rect("Sát thương", root, Vector2.one * 0.5f, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(120f, 36f));
            var text = UiKit.Label(rect, 0f, 0f, 120f, 36f, "", font, 23, UiKit.Gold, TextAnchor.MiddleCenter, true);
            UiKit.Shadowed(text, 2f, 1f);
            rect.SetAsFirstSibling();       // dưới mọi bảng của giao diện
            return new PopText { text = text };
        }

        private EnemyLabel NewEnemyLabel()
        {
            var panel = UiKit.Rect("Máu quái", root, Vector2.one * 0.5f, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(96f, 26f));
            var title = UiKit.Label(panel, -32f, 0f, 160f, 18f, "", font, 13, UiKit.Paper, TextAnchor.MiddleCenter, true);
            UiKit.Shadowed(title);
            var fill = UiKit.Bar(panel, 0f, 19f, 96f, 7f, UiKit.Blood);
            panel.SetAsFirstSibling();
            return new EnemyLabel { panel = panel, fill = fill, title = title };
        }

        private void PlaceEnemyLabels()
        {
            var view = TongMonView.Active;
            int used = 0;
            if (view != null && view.View != null)
            {
                Rect bounds = root.rect;
                Vector2 hero = player.transform.position;
                if (player.enabled && !guide.gameObject.activeSelf)
                    foreach (var enemy in Enemy.All)
                    {
                        if (used == EnemyLabels)
                            break;
                        if (!enemy.Engaged || (enemy.Position - hero).sqrMagnitude > EnemyLabelRange * EnemyLabelRange)
                            continue;
                        Vector2 at = ToRoot(view.View, enemy.HeadAnchor);
                        // tinh anh cao quá đầu màn hình thì thanh máu dừng ở mép trên
                        if (enemy.Kind.Steady)
                            at.y = Mathf.Min(at.y, bounds.yMax - 40f);
                        if (!bounds.Contains(at))
                            continue;
                        var label = enemyLabels[used++] ??= NewEnemyLabel();
                        // đang chịu hiệu ứng của chiêu thì ghi hiệu ứng thay cho cảnh giới
                        string status = enemy.Status ?? enemy.Kind.rank;
                        if (label.kind != enemy.Kind || label.status != status)
                        {
                            label.kind = enemy.Kind;
                            label.panel.localScale = Vector3.one * (enemy.Kind.Steady ? 1.35f : 1f);
                            label.status = status;
                            label.title.text = enemy.Kind.title + (string.IsNullOrEmpty(status) ? "" : "  · " + status);
                            label.shown = -1f;
                        }
                        if (!label.panel.gameObject.activeSelf)
                            label.panel.gameObject.SetActive(true);
                        label.panel.anchoredPosition = at;
                        if (!Mathf.Approximately(label.shown, enemy.Health))
                            UiKit.SetFill(label.fill, label.shown = enemy.Health);
                    }
                foreach (var pop in pops)
                {
                    if (pop == null)
                        continue;
                    float t = (Time.time - pop.born) / PopSeconds;
                    pop.text.enabled = t < 1f;
                    if (t >= 1f)
                        continue;
                    var rect = (RectTransform)pop.text.transform.parent;
                    rect.anchoredPosition = ToRoot(view.View, pop.at) + new Vector2(pop.drift * t, 14f + 52f * (1f - (1f - t) * (1f - t)));
                    Color ink = pop.ink;
                    ink.a = 1f - Mathf.InverseLerp(0.6f, 1f, t);
                    pop.text.color = ink;
                }
            }
            for (int i = used; i < EnemyLabels; i++)
                if (enemyLabels[i] != null && enemyLabels[i].panel.gameObject.activeSelf)
                    enemyLabels[i].panel.gameObject.SetActive(false);
        }

        /// <summary>Điểm trong cảnh ra toạ độ của khung giao diện (gốc ở giữa màn hình).</summary>
        private Vector2 ToRoot(Camera camera, Vector3 point) =>
            Rect.NormalizedToPoint(root.rect, camera.WorldToViewportPoint(point));
    }
}
