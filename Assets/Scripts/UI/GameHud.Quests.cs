using System.Collections.Generic;
using System.Linq;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.Interaction;
using PhamNhanVanDao.Quests;
using PhamNhanVanDao.World;
using UnityEngine;
using UnityEngine.UI;

namespace PhamNhanVanDao.UI
{
    /// <summary>
    /// Phần nhiệm vụ phụ của giao diện: khung theo dõi dưới các thẻ góc trên trái (mục tiêu đang làm của tối đa ba
    /// nhiệm vụ), dấu trên đầu NPC ("!" có việc để nhận, "?" đang cần gặp người này) và dòng báo nhận, xong nhiệm vụ.
    /// </summary>
    internal sealed partial class GameHud
    {
        private const int TrackedMax = 3;
        private const float TrackerWidth = 368f;
        private const float MarkSeconds = 0.5f;

        private RectTransform tracker, trackerRows;
        private PlayerInteractor interactor;
        private Camera eye;
        private readonly Dictionary<Npc, Text> marks = new();
        private readonly Queue<string> news = new();
        private float marksNext;
        private bool questsDirty = true, tracking;

        private void BuildQuests()
        {
            interactor = player.GetComponent<PlayerInteractor>();
            tracker = UiKit.TopLeft("Nhiệm vụ phụ", root, 20f, 160f, TrackerWidth, 60f);
            UiKit.Rounded(tracker, 14, UiKit.CardBack);
            var gold = UiKit.Gold;
            UiKit.Border(tracker, 14, new Color(gold.r, gold.g, gold.b, 0.22f));
            trackerRows = UiKit.Covering("Dòng", tracker);
            tracker.gameObject.SetActive(false);

            GameEvents.QuestStarted += OnQuestStarted;
            GameEvents.QuestAdvanced += OnQuestAdvanced;
            GameEvents.QuestCompleted += OnQuestCompleted;
        }

        private void ForgetQuests()
        {
            GameEvents.QuestStarted -= OnQuestStarted;
            GameEvents.QuestAdvanced -= OnQuestAdvanced;
            GameEvents.QuestCompleted -= OnQuestCompleted;
        }

        private void TickQuests(bool free)
        {
            if (questsDirty)
            {
                questsDirty = false;
                RebuildTracker();
                marksNext = 0f;
            }
            bool show = free && tracking;
            if (tracker.gameObject.activeSelf != show) tracker.gameObject.SetActive(show);
            if (Time.unscaledTime >= marksNext)
            {
                marksNext = Time.unscaledTime + MarkSeconds;
                RefreshMarks();
            }
        }

        private void LateUpdate()
        {
            PlaceMarks();
            PlaceCombatLabels();
            PlaceEnemyLabels();
            PlaceCultivationEffects();
        }

        // ------------------------------------------------------------------ khung theo dõi

        private void RebuildTracker()
        {
            foreach (Transform child in trackerRows) Destroy(child.gameObject);
            var active = QuestBook.Active.Take(TrackedMax).ToList();
            tracking = active.Count > 0;
            if (!tracking) return;

            float y = 11f;
            UiKit.Label(trackerRows, 16f, y, TrackerWidth - 32f, 16f, "NHIỆM VỤ PHỤ     ·     J  xem sổ", font, 12,
                UiKit.Muted, bold: true);
            y += 22f;
            foreach (var quest in active)
            {
                UiKit.Label(trackerRows, 16f, y, TrackerWidth - 32f, 20f, quest.Title, font, 16, UiKit.Gold, bold: true);
                y += 22f;
                var line = UiKit.Label(trackerRows, 26f, y, TrackerWidth - 42f, 18f, "» " + QuestBook.CurrentText(quest),
                    font, 14, UiKit.Paper);
                float height = Mathf.Max(18f, line.preferredHeight);
                line.rectTransform.sizeDelta = new Vector2(TrackerWidth - 42f, height);
                y += height + 8f;
            }
            tracker.sizeDelta = new Vector2(TrackerWidth, y + 4f);
        }

        // ------------------------------------------------------------------ dấu trên đầu NPC

        private void RefreshMarks()
        {
            foreach (var item in Interactable.All)
            {
                if (item is not Npc npc) continue;
                var mark = QuestBook.MarkOf(npc);
                if (!marks.TryGetValue(npc, out var label))
                {
                    if (mark == QuestBook.Mark.None) continue;
                    label = UiKit.Shadowed(UiKit.Label(root, 0f, 0f, 40f, 44f, "", font, 34, UiKit.Gold,
                        TextAnchor.MiddleCenter, bold: true));
                    label.rectTransform.anchorMin = label.rectTransform.anchorMax = label.rectTransform.pivot =
                        new Vector2(0.5f, 0.5f);
                    label.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.85f);
                    label.transform.SetAsFirstSibling();       // dưới thanh trạng thái, bảng hướng dẫn
                    marks[npc] = label;
                }
                label.text = mark switch { QuestBook.Mark.Offer => "!", QuestBook.Mark.Objective => "?", _ => "" };
                label.color = mark == QuestBook.Mark.Objective ? UiKit.Qi : UiKit.Gold;
            }
        }

        private void PlaceMarks()
        {
            if (marks.Count == 0) return;
            if (eye == null) eye = TongMonView.Active != null ? TongMonView.Active.View : Camera.main;
            bool show = eye != null && player.enabled && !DialogueBox.IsOpen;
            foreach (var pair in marks)
            {
                Npc npc = pair.Key;
                Text label = pair.Value;
                if (label == null) continue;
                bool on = show && npc != null && label.text.Length > 0 && (interactor == null || interactor.Target != npc);
                Vector3 screen = on ? eye.WorldToScreenPoint(npc.PromptAnchor + Vector3.up * 0.35f) : Vector3.zero;
                on &= screen.z > 0f && screen.x > 0f && screen.x < Screen.width && screen.y > 0f && screen.y < Screen.height;
                if (label.enabled != on) label.enabled = on;
                if (!on) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var local);
                // nhấp nhô nhẹ cho dễ thấy
                label.rectTransform.anchoredPosition = local + Vector2.up * (3f * Mathf.Sin(Time.unscaledTime * 3f));
            }
        }

        // ------------------------------------------------------------------ dòng báo

        private void OnQuestStarted(string id)
        {
            questsDirty = true;
            var quest = QuestBook.Find(id);
            if (quest != null) Announce("Nhận nhiệm vụ   ·   " + quest.Title);
        }

        private void OnQuestAdvanced(string id)
        {
            questsDirty = true;
            var quest = QuestBook.Find(id);
            if (quest != null) Announce(quest.Title + "\n» " + QuestBook.CurrentText(quest));
        }

        private void OnQuestCompleted(string id)
        {
            questsDirty = true;
            var quest = QuestBook.Find(id);
            if (quest != null) Announce("Hoàn thành   ·   " + quest.Title + "\n" + QuestBook.RewardText(quest));
        }

        /// <summary>Dòng báo giữa trên màn hình cho hệ thống khác (tên vùng khi bước sang vùng mới...).</summary>
        internal static void Notice(string text)
        {
            if (Instance != null) Instance.Announce(text);
        }

        /// <summary>Hiện một dòng báo ở giữa trên màn hình. Đang có dòng khác thì xếp hàng chờ.</summary>
        internal void Announce(string text)
        {
            news.Enqueue(text);
            if (!toast.gameObject.activeSelf) ShowNextNews();
        }

        private void ShowNextNews()
        {
            if (news.Count == 0) return;
            toastText.text = news.Dequeue();
            toastUntil = Time.unscaledTime + ToastSeconds;
            toast.alpha = 0f;
            toast.gameObject.SetActive(true);
        }
    }
}
