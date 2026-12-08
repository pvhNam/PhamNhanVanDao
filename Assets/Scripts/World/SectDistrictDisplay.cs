using System;
using UnityEngine;
using UnityEngine.UI;

namespace PhamNhanVanDao.World
{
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
