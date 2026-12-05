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
