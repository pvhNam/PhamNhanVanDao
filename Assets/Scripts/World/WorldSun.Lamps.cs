using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Đèn đêm và linh quang: đèn của các vùng đang nạp (<see cref="TongMonBackdrop.NightLamps"/>) và thứ tự sáng lúc chạy
    /// (<see cref="Shine"/>) rọi lên đất, tường, người, quái; vật đứng giữa thì chắn đèn, nên bóng ngả theo ngọn lửa. Vẽ sau
    /// lượt dò bóng nắng, trên cùng lưới điểm (shader Sun Shadow, lượt Đèn và Quầng). Ban ngày không tốn gì.
    /// </summary>
    internal static partial class WorldSun
    {
        /// <summary>Đèn vẽ nhiều nhất một lúc (LAMP_MAX trong SunShadow.shader). Thừa thì bỏ đèn yếu.</summary>
        private const int MostLamps = 64;
        /// <summary>Đèn rọi xa chừng này lần cỡ của nó, trong khoảng Nearest tới Farthest (mét).</summary>
        private const float ReachPerSize = 2.6f, Nearest = 3.5f, Farthest = 13f;
        /// <summary>Đèn có khoảng không chắn từ chừng này mét (vực dung nham) thì không dò vật chắn, đổi lại rọi xa hơn.</summary>
        private const float Unblocked = 30f, FarthestUnblocked = 24f;
        /// <summary>Lấy thêm cảnh chừng này mét quanh màn hình, để vật ngoài mép còn chắn đèn.</summary>
        private const float LampRim = 6f;
        /// <summary>Lửa đổi hình chừng này lần mỗi giây, cùng nhịp với cảnh động của nền.</summary>
        private const float Beat = 12f;
        private const int LampPass = 4, HazePass = 5;

        private static readonly int LampOnId = Shader.PropertyToID("_LampOn");
        private static readonly int LampAtId = Shader.PropertyToID("_LampAt");
        private static readonly int LampRgbId = Shader.PropertyToID("_LampRgb");
        private static readonly int LampWayId = Shader.PropertyToID("_LampWay");
        private static readonly int LampLightId = Shader.PropertyToID("_LampLightTex");
        private static readonly int LampHazeId = Shader.PropertyToID("_LampHazeTex");

        private struct Lit
        {
            internal Vector4 At, Rgb, Way;
            internal float Worth;
        }

        private static readonly List<Lit> shining = new List<Lit>();
        private static readonly List<NightLamp> passing = new List<NightLamp>();
        private static readonly Vector4[] lampAt = new Vector4[MostLamps];
        private static readonly Vector4[] lampRgb = new Vector4[MostLamps];
        private static readonly Vector4[] lampWay = new Vector4[MostLamps];
        private static RenderTexture lampLight, lampHaze;
        private static float darkness;

        /// <summary>
        /// Một thứ tự sáng lúc chạy (trận môn…): gọi mỗi khung hình trong Update khi nó còn sáng. <paramref name="at"/>: chỗ
        /// đèn trong khung màn hình (u, v, d); <paramref name="clear"/>: quanh đèn chừng này mét không vật nào chắn.
        /// </summary>
        internal static void Shine(Vector3 at, Color color, float power, float size, float clear)
        {
            if (passing.Count < MostLamps)
                passing.Add(new NightLamp
                {
                    at = at, color = new Vector3(color.r, color.g, color.b), power = power, size = size, clear = clear,
                    kind = LampKind.Steady,
                });
        }

        private static void ResetLamps()
        {
            shining.Clear();
            passing.Clear();
            darkness = 0f;
            Release(ref lampLight);
            Release(ref lampHaze);
            Shader.SetGlobalVector(LampOnId, Vector4.zero);
        }

        private static void NoLamps()
        {
            passing.Clear();
            Shader.SetGlobalVector(LampOnId, Vector4.zero);
        }

        /// <summary>Vẽ đèn cho phần đang hiện (mét màn hình), sau khi lượt dò bóng đã đặt ảnh cảnh và khung.</summary>
        private static void DrawLamps(Vector2 low, Vector2 high)
        {
            CommandBuffer c = commands;
            shining.Clear();
            if (darkness > 0.01f)
            {
                IReadOnlyList<TongMonBackdrop> all = WorldLook.Loaded;
                for (int k = 0; k < all.Count; k++)
                {
                    NightLamp[] lamps = all[k].NightLamps;
                    for (int i = 0; i < lamps.Length; i++)
                        Gather(lamps[i], low, high);
                }
                for (int i = 0; i < passing.Count; i++)
                    Gather(passing[i], low, high);
            }
            passing.Clear();
            // không có đèn mà có đom đóm thì vẫn cần ảnh quầng sáng
            bool any = shining.Count > 0 || flyCells > 0;
            c.SetGlobalVector(LampOnId, new Vector4(any ? 1f : 0f, 0f, 0f, 0f));
            if (!any)
                return;
            if (shining.Count > MostLamps)
                shining.Sort((a, b) => b.Worth.CompareTo(a.Worth));
            int count = Mathf.Min(shining.Count, MostLamps);
            for (int i = 0; i < count; i++)
            {
                lampAt[i] = shining[i].At;
                lampRgb[i] = shining[i].Rgb;
                lampWay[i] = shining[i].Way;
            }
            if (lampLight == null || !lampLight.IsCreated() || lampLight.width != scene.width || lampLight.height != scene.height)
            {
                Release(ref lampLight);
                Release(ref lampHaze);
                lampLight = Target("Đèn đêm", scene.width, scene.height, GraphicsFormat.R16G16B16A16_SFloat, GraphicsFormat.None);
                lampHaze = Target("Quầng đèn", scene.width, scene.height, GraphicsFormat.R16G16B16A16_SFloat, GraphicsFormat.None);
            }
            c.SetGlobalVectorArray(LampAtId, lampAt);
            c.SetGlobalVectorArray(LampRgbId, lampRgb);
            c.SetGlobalVectorArray(LampWayId, lampWay);
            c.SetRenderTarget(lampLight);
            c.ClearRenderTarget(false, true, Color.clear);
            if (count > 0)
                c.DrawProcedural(Matrix4x4.identity, material, LampPass, MeshTopology.Triangles, 6, count);
            c.SetRenderTarget(lampHaze);
            c.ClearRenderTarget(false, true, Color.clear);
            if (count > 0)
                c.DrawProcedural(Matrix4x4.identity, material, HazePass, MeshTopology.Triangles, 6, count);
            DrawFlyGlow();
            c.SetGlobalTexture(LampLightId, lampLight);
            c.SetGlobalTexture(LampHazeId, lampHaze);
        }

        /// <summary>Nhận một đèn nếu nó rọi tới phần đang hiện: tính độ sáng lúc này theo giờ và cách lung linh của nó.</summary>
        private static void Gather(NightLamp lamp, Vector2 low, Vector2 high)
        {
            float reach = Mathf.Clamp(ReachPerSize * lamp.size, Nearest, lamp.clear < Unblocked ? Farthest : FarthestUnblocked);
            Vector3 at = lamp.at;
            // đèn ở phía trên màn hình còn kéo vệt xuống mặt nước đang thấy
            if (at.x + reach < low.x || at.x - reach > high.x || at.y + reach < low.y ||
                at.y - Mathf.Max(reach, MirrorRim) > high.y)
                return;
            // mỗi đèn một nhịp riêng, tính từ chỗ đặt nên máy nào, lần chơi nào cũng giống nhau
            float seed = Mathf.Repeat(at.x * 7.31f + at.y * 3.17f, 97f);
            // chạng vạng: đèn không bật cùng lúc mà lần lượt sáng lên
            float start = 0.15f + 0.35f * Mathf.Repeat(seed * 0.618f, 1f);
            float power = lamp.power * Mathf.SmoothStep(0f, 1f, (darkness - start) / 0.25f);
            if (power <= 0f)
                return;
            float time = Mathf.Floor(Time.time * Beat) / Beat;
            float size = lamp.size;
            switch (lamp.kind)
            {
                case LampKind.Fire:
                    float lick = Mathf.PerlinNoise(time * 3.1f, seed) - 0.5f;
                    power *= 1f + 0.42f * lick;
                    size *= 1f + 0.12f * lick;
                    // ngọn lửa ngả nghiêng thì bóng quanh nó cũng lay theo
                    at.x += 0.10f * (Mathf.PerlinNoise(time * 2.3f, seed + 31f) - 0.5f);
                    break;
                case LampKind.Lantern:
                    power *= 1f + 0.14f * (Mathf.PerlinNoise(time * 1.4f, seed) - 0.5f);
                    break;
                case LampKind.Spirit:
                    power *= 1f + 0.13f * Mathf.Sin(time * 1.1f + seed);
                    break;
                case LampKind.Lava:
                    power *= 1f + 0.10f * Mathf.Sin(time * 0.7f + seed);
                    break;
            }
            shining.Add(new Lit
            {
                At = new Vector4(at.x, at.y, at.z, reach),
                Rgb = new Vector4(lamp.color.x * power, lamp.color.y * power, lamp.color.z * power, size),
                // dung nham sáng cả mặt, không phải một ngọn: quầng tròn quanh từng đèn nhìn như đốm lơ lửng
                Way = new Vector4(lamp.way.x, lamp.way.y, lamp.way.z, lamp.kind == LampKind.Lava ? -lamp.clear : lamp.clear),
                Worth = power * size * size,
            });
        }
    }
}
