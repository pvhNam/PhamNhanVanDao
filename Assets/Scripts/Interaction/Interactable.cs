using System.Collections.Generic;
using UnityEngine;

namespace PhamNhanVanDao.Interaction
{
    /// <summary>
    /// Thứ người chơi đứng gần rồi bấm E để tương tác: NPC, cổng, ruộng linh thảo, bảng nhiệm vụ... Vị trí đo trên mặt bằng
    /// (x đông, y bắc), cùng hệ toạ độ với nhân vật và va chạm. <see cref="PlayerInteractor"/> chọn cái gần nhất trong tầm
    /// và hiện lời nhắc "[E] ..." trên nó.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        private static readonly List<Interactable> all = new List<Interactable>();

        [Tooltip("Người chơi đứng cách chừng này (đơn vị mặt bằng) là bấm E được.")]
        [SerializeField, Min(0.3f)] private float range = 1.6f;

        /// <summary>Mọi thứ tương tác được đang bật trong cảnh.</summary>
        public static IReadOnlyList<Interactable> All => all;

        public float Range => range;

        /// <summary>Điểm trên mặt bằng để đo khoảng cách tới người chơi.</summary>
        public virtual Vector2 Position => transform.position;

        /// <summary>Tên trên lời nhắc, ví dụ "Chấp Sự Tạp Dịch".</summary>
        public abstract string Title { get; }

        /// <summary>Việc sẽ làm khi bấm E, ví dụ "Trò chuyện".</summary>
        public abstract string Verb { get; }

        /// <summary>Điểm trong cảnh (toạ độ thế giới mà camera nhìn thấy) để treo lời nhắc, thường là trên đầu.</summary>
        public abstract Vector3 PromptAnchor { get; }

        public virtual bool CanInteract => isActiveAndEnabled;

        /// <summary>Phải giữ E chừng này giây mới tương tác (0: bấm là được). Đang giữ thì lời nhắc có thanh tiến độ.</summary>
        public virtual float HoldSeconds => 0f;

        /// <summary>Các trạm có bảng thao tác riêng tự hiển thị phím E.</summary>
        public virtual bool HasOwnPrompt => false;

        public abstract void Interact(PlayerInteractor who);

        protected virtual void OnEnable() => all.Add(this);

        protected virtual void OnDisable() => all.Remove(this);
    }
}
