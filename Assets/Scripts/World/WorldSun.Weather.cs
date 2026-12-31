using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Tia nắng và tuyết của thế giới mở. Tia nắng: mỗi tia là một dải sáng nối từ tán lá xuống chỗ nắng lọt tới đất, nghiêng
    /// đúng theo hướng nắng, rõ nhất lúc sáng sớm và xế chiều. Tuyết: từng bông rơi xuống đúng mặt đất trong vùng có tuyết,
    /// ra khỏi vùng thì thưa dần; lúc tuyết dày thì trời u, nắng nhạt đi. Chỗ của từng tia, từng bông tính ở WorldAir.hlsl
    /// (SunRay, Snowflake), vẽ bằng lượt Tia nắng, Tuyết của shader Sun Shadow. Vùng nào tia rõ, tuyết dày: hai số cuối
    /// trong bảng sắc thái từng vùng (moods).
    /// </summary>
    internal static partial class WorldSun
    {
        private const int RayPass = 13, SnowPass = 14;
        /// <summary>Tia nắng có chân ở ngoài màn hình tới chừng này mét vẫn được vẽ.</summary>
        private const float RayRim = 4f;
        /// <summary>Tuyết rơi từ chừng này mét trên mặt đất (SNOW_TOP trong WorldAir.hlsl).</summary>
        private const float SnowTop = 7f;
        /// <summary>Gió đưa bông tuyết sang đông chừng này mét mỗi khi nó rơi xuống một mét.</summary>
        private const float SnowDrift = 0.35f;
        /// <summary>Ra khỏi vùng có tuyết chừng này mét thì hết hẳn.</summary>
        private const float SnowFringe = 22f;
        /// <summary>Mỗi ô chừng này điểm vẽ có nhiều nhất một tia, một bông (RAY_CELL, SNOW_CELL trong WorldAir.hlsl).</summary>
        private static readonly Vector2 RayCell = new Vector2(30f, 20f), SnowCell = new Vector2(24f, 17f);

        private static readonly int RaysId = Shader.PropertyToID("_SunRays");
        private static readonly int RaysTexId = Shader.PropertyToID("_SunRaysTex");
        private static readonly int RayGridId = Shader.PropertyToID("_RayGrid");
        private static readonly int RayOnId = Shader.PropertyToID("_RayOn");
        private static readonly int SnowGridId = Shader.PropertyToID("_SnowGrid");
        private static readonly int SnowOnId = Shader.PropertyToID("_SnowOn");
        private static readonly int SnowAtId = Shader.PropertyToID("_SnowAt");
        private static readonly int SnowWayId = Shader.PropertyToID("_SnowWay");

        private static RenderTexture rayLight;
        /// <summary>Tia nắng lúc này rõ chừng nào (0 là không có).</summary>
        private static float rays;
        private static int snowCells;

        private static void ResetWeather()
        {
            rays = 0f;
            snowCells = 0;
            Release(ref rayLight);
            Shader.SetGlobalVector(RaysId, Vector4.zero);
        }

        /// <summary>Tính tia nắng, tuyết lúc này cho phần đang hiện; tuyết dày thì sửa luôn màu nắng, màu trời.</summary>
        private static void SetWeather(ref Light now, in Mood mood, Vector2 low, Vector2 high)
        {
            // lúc lác đác, lúc dày
            float wave = 0.66f + 0.34f * Mathf.Sin(Time.time * 0.021f);
            float gloom = mood.Snow * wave * (1f - now.Night);
            float grey = Vector3.Dot(now.Sun, new Vector3(0.30f, 0.59f, 0.11f));
            now.Sun = Vector3.Lerp(now.Sun, new Vector3(0.34f, 0.36f, 0.40f) * grey, 0.85f * gloom);
            now.Sky *= 1f + 0.10f * gloom;

            rays = Between(AirKeys, hour).z * mood.Rays * (1f - gloom);
            if (rays < 0.02f)
                rays = 0f;

            Vector3 feet = WorldLook.HeroFeet;
            float ground = 0.8660254f * feet.y - 0.5f * feet.z;
            var thick = new Vector4(SnowAt(low.x, low.y, ground), SnowAt(high.x, low.y, ground),
                SnowAt(low.x, high.y, ground), SnowAt(high.x, high.y, ground)) * wave;
            snowCells = 0;
            bool petals = false;
            if (Mathf.Max(Mathf.Max(thick.x, thick.y), Mathf.Max(thick.z, thick.w)) < 0.02f)
            {
                // không có tuyết thì có thể có hoa rơi quanh cây anh đào khổng lồ (WorldSun.Sea.cs)
                petals = PetalsFall(low, high);
                if (!petals)
                    return;
                thick = Vector4.one * PetalsThick;
            }
            // bông đang bay trên màn hình có thể đáp ở phía dưới, bên phải màn hình
            Vector2 first = Floor((low - new Vector2(0.4f, 0.8660254f * SnowTop)) * Ppu / SnowCell);
            Vector2 cells = Floor((high + new Vector2((petals ? 2f : 1f) * SnowDrift * SnowTop + 0.4f, 0.2f)) * Ppu / SnowCell) + Vector2.one - first;
            snowCells = (int)(cells.x * cells.y);
            commands.SetGlobalVector(SnowGridId, new Vector4(first.x, first.y, cells.x, cells.y));
            commands.SetGlobalVector(SnowOnId, new Vector4(low.x, low.y, high.x - low.x, high.y - low.y) * Ppu);
            commands.SetGlobalVector(SnowAtId, thick);
            // từng khung hình một chứ không theo 12 hình mỗi giây: rơi từng điểm một mới mượt
            commands.SetGlobalVector(SnowWayId, new Vector4(Mathf.Repeat(Time.time, 3600f), petals ? 2f * SnowDrift : SnowDrift, petals ? 1f : 0f, 0f));
        }

        /// <summary>Tuyết rơi dày chừng nào ở chỗ (u, v) trên màn hình, coi như đất ở đó cao bằng chỗ nhân vật.</summary>
        private static float SnowAt(float u, float v, float ground)
        {
            var plan = new Vector2(u, (v - 0.8660254f * ground) * 2f);
            float thick = 0f;
            IReadOnlyList<TongMonBackdrop> all = WorldLook.Loaded;
            for (int k = 0; k < all.Count; k++)
            {
                float snow = all[k].SunTiles > 0 ? MoodOf(all[k]).Snow : 0f;
                if (snow > thick)
                    thick = Mathf.Max(thick, snow * Mathf.SmoothStep(1f, 0f, all[k].DistanceTo(plan) / SnowFringe));
            }
            return thick;
        }

        /// <summary>Vẽ tuyết vào ảnh cỏ như đom đóm: bông nào bay trước người thì vẽ đè lên người.</summary>
        private static void DrawSnow()
        {
            if (snowCells > 0)
                commands.DrawProcedural(Matrix4x4.identity, material, SnowPass, MeshTopology.Triangles, 6, snowCells);
        }

        /// <summary>Vẽ tia nắng cho phần đang hiện, sau khi ảnh cảnh đã có cả người, quái.</summary>
        private static void DrawRays(Vector2 low, Vector2 high, in Light now)
        {
            CommandBuffer c = commands;
            if (rays <= 0f)
            {
                c.SetGlobalVector(RaysId, Vector4.zero);
                return;
            }
            if (rayLight == null || !rayLight.IsCreated() || rayLight.width != scene.width || rayLight.height != scene.height)
            {
                Release(ref rayLight);
                rayLight = Target("Tia nắng", scene.width, scene.height, GraphicsFormat.R8_UNorm, GraphicsFormat.None);
            }
            Vector2 rim = Vector2.one * RayRim;
            Vector2 first = Floor((low - rim) * Ppu / RayCell);
            Vector2 cells = Floor((high + rim) * Ppu / RayCell) + Vector2.one - first;
            // màu nắng của giờ đó, không theo độ mạnh, pha chút trắng ngà
            Vector3 tint = now.Sun / Mathf.Max(now.Sun.x, now.Sun.y, now.Sun.z, 0.001f);
            c.SetGlobalVector(RaysId, With(Vector3.Lerp(tint, new Vector3(1f, 0.95f, 0.80f), 0.25f) * 0.42f, 1f));
            c.SetGlobalVector(RayGridId, new Vector4(first.x, first.y, cells.x, cells.y));
            c.SetGlobalVector(RayOnId, new Vector4(rays, Clock, 0f, 0f));
            c.SetRenderTarget(rayLight);
            c.ClearRenderTarget(false, true, Color.clear);
            c.DrawProcedural(Matrix4x4.identity, material, RayPass, MeshTopology.Triangles, 6, (int)(cells.x * cells.y));
            c.SetGlobalTexture(RaysTexId, rayLight);
        }
    }
}
