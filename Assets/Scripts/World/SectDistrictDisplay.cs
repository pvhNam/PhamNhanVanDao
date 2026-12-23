using System;
using UnityEngine;
using UnityEngine.UI;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Tên trên bản đồ góc: khu của tông môn đang đứng (khu nhỏ nhất chứa nhân vật), ngoài thế giới mở là tên vùng
    /// (<see cref="WorldStreamer.CurrentTitle"/>).
    /// </summary>
    public sealed class SectDistrictDisplay : MonoBehaviour
    {
        [Serializable]
        private struct District
        {
            public string name;
            public Rect bounds;
        }

        [SerializeField] private Transform player;
        [SerializeField] private Text minimapTitle;
        [SerializeField] private District[] districts;

        private void Start()
        {
            SectMapDisplay map = transform.root.GetComponentInChildren<SectMapDisplay>();
            if (map == null)
                return;
            foreach (District district in districts)
                if (district.name != "Tạp Dịch" && district.name != "Ngoại Môn" && district.name != "Nội Môn")
                    map.AddOverviewLabel(district.name, district.bounds.center, minimapTitle.font);
        }

        private void LateUpdate()
        {
            string title = "THANH HUYỀN TÔNG";
            if (WorldStreamer.Active != null)
            {
                title = (WorldStreamer.Active.CurrentTitle ?? "Thế giới").ToUpperInvariant();
                if (minimapTitle.text != title)
                    minimapTitle.text = title;
                return;
            }
            Vector2 position = player.position;
            foreach (District district in districts)
            {
                if (!district.bounds.Contains(position))
                    continue;

                title = district.name.ToUpperInvariant();
                break;
            }

            if (minimapTitle.text != title)
                minimapTitle.text = title;
        }
    }
}
