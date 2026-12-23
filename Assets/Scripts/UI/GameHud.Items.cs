using System.Collections.Generic;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.Items;
using PhamNhanVanDao.World;
using UnityEngine;
using UnityEngine.UI;

namespace PhamNhanVanDao.UI
{
    /// <summary>
    /// Phần nhận vật phẩm của giao diện: mỗi lần túi có thêm đồ (hái thảo, đào linh thạch, phần thưởng nhiệm vụ) hiện
    /// một dòng "hình  tên  ×số" ở mép phải màn hình, vài giây sau tự mờ đi. Nhận tiếp cùng món khi dòng còn hiện thì
    /// cộng dồn vào dòng đó. Nghe <see cref="GameEvents.ItemCollected"/>.
    /// </summary>
    internal sealed partial class GameHud
    {
        private const int PickupRows = 5;
        private const float PickupSeconds = 3.2f, PickupRowHeight = 46f, PickupWidth = 290f;

        private sealed class Pickup
        {
            public RectTransform rect;
            public CanvasGroup group;
            public Text label;
            public string id;
            public int count;
            public float born, until, slot;
        }

        private RectTransform pickupColumn;
        private readonly List<Pickup> pickups = new();

        private void BuildPickups()
        {
            pickupColumn = UiKit.Rect("Nhận vật phẩm", root, new Vector2(1f, 0.5f), new Vector2(1f, 1f),
                new Vector2(-24f, 60f), new Vector2(PickupWidth, PickupRows * PickupRowHeight));
            GameEvents.ItemCollected += OnItemCollected;
        }

        private void ForgetPickups() => GameEvents.ItemCollected -= OnItemCollected;

        private void OnItemCollected(string id, int quantity)
        {
            // khung theo dõi nhiệm vụ hiện số đã thu thập
            questsDirty = true;
            float now = Time.unscaledTime;
            Pickup row = pickups.Find(p => p.id == id && p.until > now + 0.4f);
            if (row == null)
            {
                if (pickups.Count >= PickupRows)
                    DropPickup(pickups[0]);
                row = NewPickup(id);
                row.born = now;
                row.slot = -pickups.Count * PickupRowHeight;
                pickups.Add(row);
            }
            row.count += quantity;
            row.label.text = $"{ItemBook.NameOf(id)}   <color=#FCD387><b>×{row.count}</b></color>";
            row.until = now + PickupSeconds;
        }

        private Pickup NewPickup(string id)
        {
            RectTransform rect = UiKit.Rect("Dòng", pickupColumn, new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero,
                new Vector2(PickupWidth, PickupRowHeight - 6f));
            UiKit.Rounded(rect, 12, UiKit.CardBack);
            var gold = UiKit.Gold;
            UiKit.Border(rect, 12, new Color(gold.r, gold.g, gold.b, 0.25f));

            RectTransform picture = UiKit.TopLeft("Hình", rect, 8f, 4f, 32f, 32f);
            ItemDefinition item = ItemBook.Find(id);
            if (item != null && item.icon != null)
            {
                var image = picture.gameObject.AddComponent<Image>();
                image.sprite = item.icon;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }
            else
            {
                picture.gameObject.AddComponent<BagIcon>().Show(item != null ? item.iconKey : "paper");
            }

            Text label = UiKit.Shadowed(UiKit.Label(rect, 48f, 0f, PickupWidth - 58f, PickupRowHeight - 6f, "", font, 18,
                UiKit.Paper));
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            var group = rect.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            group.alpha = 0f;
            return new Pickup { rect = rect, group = group, label = label, id = id };
        }

        private void DropPickup(Pickup row)
        {
            pickups.Remove(row);
            Destroy(row.rect.gameObject);
        }

        private void TickPickups()
        {
            float now = Time.unscaledTime;
            for (int i = pickups.Count - 1; i >= 0; i--)
                if (pickups[i].until <= now)
                    DropPickup(pickups[i]);
            // dòng cũ ở trên, dòng mới ở dưới; dòng trên tan thì các dòng dưới trượt lên
            float step = PickupRowHeight * 8f * Time.unscaledDeltaTime;
            for (int i = 0; i < pickups.Count; i++)
            {
                Pickup row = pickups[i];
                row.slot = Mathf.MoveTowards(row.slot, -i * PickupRowHeight, step);
                float enter = Mathf.Clamp01((now - row.born) / 0.18f);
                row.rect.anchoredPosition = new Vector2((1f - enter) * 40f, row.slot);
                row.group.alpha = enter * Mathf.Clamp01((row.until - now) / 0.5f);
            }
        }
    }
}
