using System.Collections.Generic;
using UnityEngine;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Hai cảnh đỉnh vẽ lúc chạy (các cảnh kia là model: Tools/Blender/canh_dinh.py). Vân Hải: biển mây trôi dưới chân dải núi
    /// tuyết Huyền Tinh, phủ sườn núi phía nam nơi chân không tới được; từng cụm mây là một ô vuông của lượt Biển mây trong
    /// shader Sun Shadow, chỗ và cỡ tính ở WorldAir.hlsl (CloudPuff). Vạn Hoa Thụ: biển hoa và cánh hoa rơi quanh cây anh đào
    /// khổng lồ ở Thần Thảo Cốc, là cỏ và tuyết với luật riêng (FlowerSea, Snowflake).
    /// </summary>
    internal static partial class WorldSun
    {
        private const int SeaPass = 16;
        private const string SeaRegion = "huyen_tinh", BloomRegion = "than_thao";
        /// <summary>Mỗi ô chừng này mét mặt bằng có một cụm mây (PUFF_CELL trong WorldAir.hlsl).</summary>
        private static readonly Vector2 PuffCell = new Vector2(1.9f, 2.3f);
        /// <summary>Biển mây nằm trong khoảng này: x từ tây sang đông, y xa nhất về phía bắc (bảng SEA trong WorldAir.hlsl).</summary>
        private const float SeaWest = -84f, SeaEast = 90f, SeaNorth = 159f;
        /// <summary>Mặt mây thấp nhất, cao nhất (mét), và cụm mây to nhất thò ra ngoài tâm chừng này.</summary>
        private const float SeaLow = 20f, SeaHigh = 36f, PuffReach = 3.2f;
        /// <summary>Mây trôi sang đông chừng này mét mỗi giây.</summary>
        private const float SeaDrift = 0.22f;

        /// <summary>Giữa biển hoa (mặt bằng, độ cao đất), chếch về phía nam gốc cây anh đào khổng lồ (CHO trong canh_dinh.py) vì
        /// phía bắc bị tán che, và bán kính.</summary>
        private static readonly Vector3 BloomRoot = new Vector3(-1f, -151.5f, 1.05f);
        private const float BloomRadius = 15f, PetalsThick = 0.62f;

        private static readonly int SeaGridId = Shader.PropertyToID("_SeaGrid");
        private static readonly int SeaWayId = Shader.PropertyToID("_SeaWay");
        private static readonly int BloomAtId = Shader.PropertyToID("_BloomAt");

        private static bool RegionLit(string id)
        {
            IReadOnlyList<TongMonBackdrop> all = WorldLook.Loaded;
            for (int k = 0; k < all.Count; k++)
                if (all[k].SunTiles > 0 && all[k].RegionId == id)
                    return true;
            return false;
        }

        /// <summary>Vẽ biển mây của phần đang hiện vào ảnh cỏ, sau cùng: tuyết đang ở dưới mặt mây thì mất.</summary>
        private static void DrawSea(Vector2 low, Vector2 high)
        {
            // chỗ màn hình thấy được trên mặt mây: v = y/2 + 0,866 z
            float north = Mathf.Min(SeaNorth, 2f * (high.y + PuffReach - 0.8660254f * SeaLow));
            float south = 2f * (low.y - PuffReach - 0.8660254f * SeaHigh);
            float west = Mathf.Max(SeaWest, low.x - PuffReach), east = Mathf.Min(SeaEast, high.x + PuffReach);
            if (north <= south || east <= west || !RegionLit(SeaRegion))
                return;
            float clock = Mathf.Repeat(Time.time, 7200f);
            float drift = clock * SeaDrift;
            float first = Mathf.Floor((west - drift) / PuffCell.x), last = Mathf.Floor((east - drift) / PuffCell.x);
            float top = Mathf.Floor(north / PuffCell.y), bottom = Mathf.Floor(south / PuffCell.y);
            int across = (int)(last - first) + 1, rows = (int)(top - bottom) + 1;
            commands.SetGlobalVector(SeaGridId, new Vector4(first, top, across, rows));
            commands.SetGlobalVector(SeaWayId, new Vector4(clock, drift, 0f, 0f));
            commands.DrawProcedural(Matrix4x4.identity, material, SeaPass, MeshTopology.Triangles, 6, across * rows);
        }

        /// <summary>Biển hoa quanh cây anh đào khổng lồ: tâm trên màn hình, bán kính, có hay không.</summary>
        private static Vector4 FlowerSea()
        {
            if (!RegionLit(BloomRegion))
                return Vector4.zero;
            Vector3 at = TongMonView.ToView(BloomRoot, BloomRoot.z);
            return new Vector4(at.x, at.y, BloomRadius, 1f);
        }

        /// <summary>Phần đang hiện có thấy hoa rơi quanh cây anh đào khổng lồ không.</summary>
        private static bool PetalsFall(Vector2 low, Vector2 high)
        {
            Vector4 at = FlowerSea();
            if (at.w < 0.5f || at.x + 2f * BloomRadius < low.x || at.x - 2f * BloomRadius > high.x ||
                at.y + BloomRadius + SnowTop < low.y || at.y - BloomRadius > high.y)
                return false;
            commands.SetGlobalVector(BloomAtId, at);
            return true;
        }
    }
}
