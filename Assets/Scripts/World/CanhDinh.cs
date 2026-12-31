using System.Collections.Generic;
using PhamNhanVanDao.Core;
using PhamNhanVanDao.UI;
using UnityEngine;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Cảnh đỉnh của mỗi vùng ngoài thế giới (Tools/Blender/canh_dinh.py, biển mây ở WorldSun.Sea.cs): tới gần thì camera lùi
    /// ra và lia về phía cảnh cho thấy trọn, lần đầu còn hiện tên. Những lần sau phải đứng yên một lúc camera mới lùi, để
    /// đi ngang hay đánh quái quanh đó không bị giật khung nhìn. Lăn chuột là trả lại mức phóng của người chơi. Chỉ là
    /// cách nhìn trên máy này, không dừng thế giới, không ảnh hưởng người chơi khác.
    /// </summary>
    internal static class CanhDinh
    {
        private readonly struct Sight
        {
            /// <summary>Mã ghi vào tệp lưu: không đổi mã đã phát hành.</summary>
            public readonly string Id;
            public readonly string Name, Line;
            /// <summary>Chỗ người chơi đứng ngắm (mặt bằng) và bán kính quanh đó.</summary>
            public readonly Vector2 Stand;
            public readonly float Radius;
            /// <summary>Điểm giữa của cảnh: mặt bằng và độ cao.</summary>
            public readonly Vector3 Centre;

            public Sight(string id, string name, string line, Vector2 stand, float radius, Vector3 centre)
            {
                (Id, Name, Line, Stand, Radius, Centre) = (id, name, line, stand, radius, centre);
            }
        }

        private static readonly Sight[] all =
        {
            new Sight("cu_kiem", "Cự Kiếm", "Thanh kiếm cổ cắm giữa tiền đồn",
                new Vector2(-93.6f, -125f), 15f, new Vector3(-93.6f, -125f, 7f)),
            new Sight("co_thu", "Vạn Niên Cổ Thụ", "Gốc cây già nhất Vạn Yêu Lâm",
                new Vector2(-194f, 1.5f), 17f, new Vector3(-194f, 1.5f, 10.5f)),
            new Sight("van_hoa_thu", "Vạn Hoa Thụ", "Anh đào nở quanh năm giữa biển hoa",
                new Vector2(-1f, -149.5f), 16f, new Vector3(-1f, -149.5f, 7f)),
            new Sight("lien_dai", "Cửu Phẩm Liên Đài", "Đoá sen lớn bằng cả gian điện",
                new Vector2(134f, -126.5f), 19f, new Vector3(134f, -126.5f, 3.5f)),
            new Sight("linh_thach_mau", "Linh Thạch Mẫu", "Mạch linh thạch lộ thiên",
                new Vector2(-124f, 82.5f), 15f, new Vector3(-124f, 82.5f, 13f)),
            new Sight("van_hai", "Vân Hải", "Biển mây dưới chân Huyền Tinh",
                new Vector2(3.3f, 156.5f), 9f, new Vector3(3.3f, 150f, 28.5f)),
            new Sight("cu_long_cot", "Cự Long Cốt", "Hài cốt rồng nằm giữa sa nguyên",
                new Vector2(131f, 35.4f), 17f, new Vector3(131f, 35.4f, 3f)),
            new Sight("ma_dau", "Ma Đầu Môn", "Hai đầu lâu quỷ canh cổng thành",
                new Vector2(148f, 78f), 13f, new Vector3(148f, 76f, 6f)),
        };

        /// <summary>Camera lùi ra tới khi nửa bề cao khung nhìn chừng này mét (nấc điểm vẽ gần nhất).</summary>
        private const float Wide = 11.25f;
        /// <summary>Lùi ra hay trở lại trong chừng này giây.</summary>
        private const float Ease = 1.5f;
        /// <summary>Đã xem rồi thì đứng yên chừng này giây camera mới lùi.</summary>
        private const float Rest = 1.6f;

        private static int current = -1;
        private static bool dismissed, fresh;
        private static float weight, still;
        private static Vector2 lastFeet;

        // Project tắt nạp lại domain khi bấm Play nên phải tự xoá.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget()
        {
            current = -1;
            dismissed = fresh = false;
            weight = still = 0f;
        }

        /// <summary>Người chơi vừa tự đổi mức phóng: thôi lùi camera cho tới khi đi khỏi chỗ này.</summary>
        internal static void Dismiss() => dismissed = true;

        /// <summary>
        /// Chỉnh khung nhìn một khung hình: <paramref name="goal"/> là tâm camera, <paramref name="halfHeight"/> nửa bề cao.
        /// Đang đánh (<paramref name="fighting"/>) thì trả khung nhìn lại ngay và thôi cho tới khi đi khỏi; ngồi thiền
        /// (<paramref name="resting"/>) có khung nhìn riêng.
        /// </summary>
        internal static void Frame(Vector2 feet, bool fighting, bool resting, Camera view, Vector2 zoomRange,
            ref Vector2 goal, ref float halfHeight)
        {
            float step = Time.deltaTime;
            // vừa dịch chuyển thì bỏ khung nhìn của chỗ cũ ngay
            if ((feet - lastFeet).sqrMagnitude > 9f)
            {
                current = -1;
                weight = 0f;
            }
            still = (feet - lastFeet).sqrMagnitude < 0.0001f ? still + step : 0f;
            lastFeet = feet;

            if (current >= 0 && (feet - all[current].Stand).magnitude > all[current].Radius + 3f)
            {
                fresh = false;
                if (weight <= 0f)
                    current = -1;
            }
            else if (current < 0)
            {
                for (int i = 0; i < all.Length && current < 0; i++)
                    if ((feet - all[i].Stand).sqrMagnitude < all[i].Radius * all[i].Radius)
                        Enter(i);
            }
            bool near = current >= 0 && (feet - all[current].Stand).magnitude <= all[current].Radius + 3f;
            dismissed |= fighting;
            bool look = near && !resting && !dismissed && (fresh || weight > 0f || still > Rest);
            weight = Mathf.MoveTowards(weight, look ? 1f : 0f, step / (fighting ? 0.4f : Ease));
            if (current < 0 || weight <= 0f)
                return;

            float k = Mathf.SmoothStep(0f, 1f, weight);
            int tall = Mathf.Max(1, view.pixelHeight);
            float wide = HinhPixel.On ? HinhPixel.ZoomFor(HinhPixel.SizeFor(Wide, zoomRange, tall), tall) : Wide;
            halfHeight = Mathf.Lerp(halfHeight, Mathf.Max(halfHeight, wide), k);
            Vector3 centre = TongMonView.ToView(all[current].Centre, all[current].Centre.z);
            // lia nửa đường về phía cảnh, không quá một phần ba khung hình: người chơi vẫn ở trong khung
            Vector2 shift = ((Vector2)centre - goal) * 0.6f;
            float side = halfHeight * view.aspect * 0.33f, up = halfHeight * 0.45f;
            goal += new Vector2(Mathf.Clamp(shift.x, -side, side), Mathf.Clamp(shift.y, -up, up)) * k;
        }

        private static void Enter(int index)
        {
            current = index;
            dismissed = false;
            List<string> seen = SaveGame.Player.sightsSeen;
            fresh = !seen.Contains(all[index].Id);
            if (!fresh)
                return;
            seen.Add(all[index].Id);
            SaveGame.Save();
            GameHud.Notice(all[index].Name + "\n" + all[index].Line);
        }
    }
}
