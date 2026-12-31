using UnityEngine;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Không khí của thế giới mở: bóng mây trôi trên đất lúc có nắng, sương là là mặt đất lúc sáng sớm, chạng vạng và ban
    /// đêm, đom đóm ban đêm. Mây và sương tính ở SunLight.hlsl (SunCloud, SunFog), đom đóm là lượt Đom đóm và Quầng đom
    /// đóm của shader Sun Shadow, chỗ của từng con tính ở WorldAir.hlsl. Vùng nào sương dày, nhiều đom đóm: hai số
    /// cuối trong bảng sắc thái từng vùng (moods).
    /// </summary>
    internal static partial class WorldSun
    {
        private const int FlyPass = 11, FlyGlowPass = 12;
        /// <summary>Bóng mây trôi mỗi giây chừng này mét, sang đông và hơi lên bắc như gió lay cỏ.</summary>
        private static readonly Vector2 CloudDrift = new Vector2(1.7f, 0.35f);
        /// <summary>Mỗi ô chừng này điểm vẽ có nhiều nhất một con đom đóm (FLY_CELL trong WorldAir.hlsl).</summary>
        private static readonly Vector2 FlyCell = new Vector2(66f, 34f);

        private static readonly int CloudId = Shader.PropertyToID("_SunCloud");
        private static readonly int MistId = Shader.PropertyToID("_SunMist");
        private static readonly int MistWayId = Shader.PropertyToID("_SunMistWay");
        private static readonly int FlyGridId = Shader.PropertyToID("_FlyGrid");
        private static readonly int FlyOnId = Shader.PropertyToID("_FlyOn");

        /// <summary>Đom đóm lúc này đông chừng nào (0 ban ngày) và số ô phải xem quanh màn hình.</summary>
        private static float flies;
        private static int flyCells;

        /// <summary>Đặt biến của mây, sương trước khi dò bóng; tính xem lúc này có đom đóm không.</summary>
        private static void SetAir(in Light now, in Mood mood, Vector2 low, Vector2 high)
        {
            Vector3 air = Between(AirKeys, hour);
            Vector2 drift = CloudDrift * Time.time;
            // lúc quang, lúc nhiều mây
            float gap = 0.49f + 0.05f * Mathf.Sin(Time.time * 0.021f);
            commands.SetGlobalVector(CloudId, new Vector4(drift.x, drift.y, air.x, gap));
            commands.SetGlobalVector(MistId, With(now.Sky * 1.25f + now.Sun * 0.22f, air.y * mood.Mist));
            commands.SetGlobalVector(MistWayId, new Vector4(Mathf.Floor(Time.time * Beat) / Beat, 0f, 0f, 0f));

            flies = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.9f, darkness)) * mood.Flies;
            Vector2 first = Floor((low * Ppu - new Vector2(50f, 40f)) / FlyCell);
            Vector2 cells = Floor((high * Ppu + new Vector2(50f, 16f)) / FlyCell) + Vector2.one - first;
            flyCells = flies > 0.01f ? (int)(cells.x * cells.y) : 0;
            commands.SetGlobalVector(FlyGridId, new Vector4(first.x, first.y, cells.x, cells.y));
            commands.SetGlobalVector(FlyOnId, new Vector4(flies, Clock, 0f, 0f));
        }

        /// <summary>Vẽ đom đóm vào ảnh cỏ, ngay sau cỏ: nền đọc ảnh đó nên con nào bay trước người thì vẽ đè lên người.</summary>
        private static void DrawFlies()
        {
            if (flyCells > 0)
                commands.DrawProcedural(Matrix4x4.identity, material, FlyPass, MeshTopology.Triangles, 6, flyCells);
        }

        /// <summary>Cộng quầng sáng của đom đóm vào ảnh quầng đèn đang vẽ.</summary>
        private static void DrawFlyGlow()
        {
            if (flyCells > 0)
                commands.DrawProcedural(Matrix4x4.identity, material, FlyGlowPass, MeshTopology.Triangles, 6, flyCells);
        }

        // bóng mây che nắng chừng nào; sương dày chừng nào; tia nắng xuyên tán lá rõ chừng nào
        private static readonly Key[] AirKeys =
        {
            new Key(0f, 0f, 0.26f, 0f), new Key(4.6f, 0f, 0.34f, 0f), new Key(5.2f, 0f, 0.40f, 0f), new Key(6.2f, 0.40f, 0.45f, 0.35f),
            new Key(7.5f, 0.58f, 0.34f, 1f), new Key(9.5f, 0.65f, 0.10f, 0.8f), new Key(11f, 0.68f, 0f, 0.55f), new Key(12f, 0.70f, 0f, 0.45f),
            new Key(16f, 0.62f, 0f, 0.85f), new Key(17.6f, 0.46f, 0.14f, 1f), new Key(18.4f, 0.30f, 0.19f, 0.25f), new Key(19.3f, 0f, 0.25f, 0f),
            new Key(24f, 0f, 0.26f, 0f),
        };
    }
}
