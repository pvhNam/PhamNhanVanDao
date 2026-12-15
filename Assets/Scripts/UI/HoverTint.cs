using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PhamNhanVanDao.UI
{
    /// <summary>Đổi màu nền và độ rõ của viền khi chuột lướt qua một nút.</summary>
    internal sealed class HoverTint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        internal Graphic Back, Edge;
        internal Color BackNormal, BackHover, EdgeNormal, EdgeHover;

        internal void Setup(Graphic back, Color backHover, Graphic edge, Color edgeHover)
        {
            Back = back;
            Edge = edge;
            BackNormal = back.color;
            BackHover = backHover;
            EdgeNormal = edge ? edge.color : Color.clear;
            EdgeHover = edgeHover;
        }

        public void OnPointerEnter(PointerEventData eventData) => Apply(true);

        public void OnPointerExit(PointerEventData eventData) => Apply(false);

        private void OnDisable() => Apply(false);

        private void Apply(bool hover)
        {
            if (Back) Back.color = hover ? BackHover : BackNormal;
            if (Edge) Edge.color = hover ? EdgeHover : EdgeNormal;
        }
    }
}
