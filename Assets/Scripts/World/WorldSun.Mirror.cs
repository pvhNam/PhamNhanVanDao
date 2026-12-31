using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Mặt nước soi bóng: cây, nhà, cầu, người, quái hiện ngược dưới nước, trời và mây đổi màu theo giờ, đêm có trăng, sao và
    /// vệt đèn. Camera nhìn chúc 30° nên tia nhìn dội khỏi mặt nước đi thẳng lên trên màn hình: shader Sun Shadow (lượt Màu,
    /// Hình, Soi, Vệt) dò ngay trên ảnh cảnh của bóng nắng, WaterMirror.hlsl vẽ trời và gợn nước, nền chỉ pha kết quả vào màu nước. Vẽ sau đèn đêm.
    /// </summary>
    internal static partial class WorldSun
    {
        /// <summary>Lấy thêm cảnh chừng này mét phía trên màn hình: vật ở đó vẫn soi xuống nước đang thấy.</summary>
        private const float MirrorRim = 11f;
        /// <summary>Chỗ tự sáng (ảnh L_) dưới nước sáng bằng trên cạn: cùng số với _TongMonLook.x.</summary>
        private const float MirrorGlow = 1.25f;
        private const int HuePass = 6, HueSpritePass = 7, MirrorPass = 8, StreakPass = 9;

        private static readonly int MirrorOnId = Shader.PropertyToID("_MirrorOn");
        private static readonly int MirrorSkyId = Shader.PropertyToID("_MirrorSky");
        private static readonly int MirrorCloudId = Shader.PropertyToID("_MirrorCloud");
        private static readonly int MirrorGlowId = Shader.PropertyToID("_MirrorGlow");
        private static readonly int MirrorTexId = Shader.PropertyToID("_MirrorTex");
        private static readonly int MirrorHueId = Shader.PropertyToID("_MirrorHueTex");
        private static readonly int TintId = Shader.PropertyToID("_SunTint");
        private static readonly int RobeId = Shader.PropertyToID("_Robe");

        private static RenderTexture hue, mirror;
        private static float aloft = float.NaN;

        /// <summary>
        /// Nhân vật ngự kiếm bay cao được vẽ đè lên mọi thứ nên mất độ sâu thật: đưa độ sâu ấy vào đây để vẫn soi bóng đúng chỗ
        /// dưới nước. Không bay cao thì đưa <see cref="float.NaN"/>.
        /// </summary>
        internal static void FlyAt(float depth) => aloft = depth;

        private static void ResetMirror()
        {
            aloft = float.NaN;
            Release(ref hue);
            Release(ref mirror);
            Shader.SetGlobalVector(MirrorOnId, Vector4.zero);
        }

        /// <summary>Màu gốc của các ô nền quanh màn hình, chưa có người, quái: cỏ lấy màu ở đây, mặt nước soi ở đây.</summary>
        private static void DrawHue(Rect window)
        {
            if (hue == null || !hue.IsCreated() || hue.width != scene.width || hue.height != scene.height)
            {
                Release(ref hue);
                Release(ref mirror);
                hue = Target("Nước soi • màu", scene.width, scene.height, GraphicsFormat.R8G8B8A8_SRGB, GraphicsFormat.None);
                mirror = Target("Nước soi", scene.width, scene.height, GraphicsFormat.R16G16B16A16_SFloat, GraphicsFormat.None);
            }
            CommandBuffer c = commands;
            c.SetGlobalVector(MirrorGlowId, new Vector4(MirrorGlow * darkness, 0f, 0f, 0f));
            c.SetRenderTarget(new RenderTargetIdentifier(hue), new RenderTargetIdentifier(scene));
            c.ClearRenderTarget(false, true, Color.clear);
            for (int k = 0; k < WorldLook.Loaded.Count; k++)
            {
                TongMonBackdrop region = WorldLook.Loaded[k];
                for (int i = 0; i < region.SunTiles; i++)
                    if (region.SunArea(i).Overlaps(window))
                        Quad(HuePass, region.SunBlock(i));
            }
        }

        /// <summary>Vẽ hình soi cho phần đang hiện (mét màn hình), sau khi lượt dò bóng và đèn đã xong.</summary>
        private static void DrawMirror(Rect window, Vector2 low, Vector2 high, float night)
        {
            CommandBuffer c = commands;
            if (!float.IsNaN(aloft))
            {
                // người bay cao chỉ thêm vào sau khi bóng nắng, đèn đã dò xong: bóng của họ là đốm tròn dưới đất
                c.SetRenderTarget(scene);
                DrawCasters(window, SpritePass, true);
            }
            // trăng ở mãi xa nên đi theo người nhìn: luôn nằm chếch trên bên trái giữa màn hình, chỗ nào có nước thì thấy
            Vector2 half = (high - low) * 0.5f, moon = Floor((low + half + new Vector2(-0.42f * half.x, 0.34f * half.y)) * Ppu);
            c.SetGlobalVector(MirrorGlowId, new Vector4(MirrorGlow * darkness, Mathf.Floor(Time.time * Beat) / Beat, moon.x, moon.y));
            c.SetGlobalVector(MirrorSkyId, With(Between(MirrorSkyKeys, hour), Between(MirrorShareKeys, hour).x));
            c.SetGlobalVector(MirrorCloudId, With(Between(MirrorCloudKeys, hour), night));
            c.SetRenderTarget(new RenderTargetIdentifier(hue), new RenderTargetIdentifier(scene));
            DrawCasters(window, HueSpritePass, false);
            if (!float.IsNaN(aloft))
                DrawCasters(window, HueSpritePass, true);

            c.SetGlobalTexture(MirrorHueId, hue);
            c.SetRenderTarget(mirror);
            c.ClearRenderTarget(false, true, Color.clear);
            Quad(MirrorPass, null);
            int lamps = Mathf.Min(shining.Count, MostLamps);
            if (lamps > 0)
                c.DrawProcedural(Matrix4x4.identity, material, StreakPass, MeshTopology.Triangles, 6, lamps);

            c.SetGlobalVector(MirrorOnId, new Vector4(1f, 0f, 0f, 0f));
            c.SetGlobalTexture(MirrorTexId, mirror);
        }

        /// <summary>Áo đang mặc của nhân vật chính (vật liệu nhuộm áo có _Robe), 0 là áo gốc và mọi hình khác.</summary>
        private static float RobeOf(SpriteRenderer body)
        {
            Material worn = body.sharedMaterial;
            return worn != null && worn.HasProperty(RobeId) ? worn.GetFloat(RobeId) : 0f;
        }

        // trời dưới nước: bình minh, hoàng hôn tím hồng (không để cam, pha với nước ngọc ra màu bùn), trưa xanh, đêm chàm
        private static readonly Key[] MirrorSkyKeys =
        {
            new Key(0f, 0.012f, 0.022f, 0.070f), new Key(4.6f, 0.018f, 0.028f, 0.080f), new Key(5.8f, 0.36f, 0.31f, 0.50f),
            new Key(7.5f, 0.40f, 0.52f, 0.68f), new Key(12f, 0.24f, 0.47f, 0.70f), new Key(15.5f, 0.30f, 0.47f, 0.66f),
            new Key(17.4f, 0.46f, 0.36f, 0.52f), new Key(18.6f, 0.27f, 0.16f, 0.34f), new Key(19.8f, 0.020f, 0.030f, 0.095f),
            new Key(24f, 0.012f, 0.022f, 0.070f),
        };

        private static readonly Key[] MirrorCloudKeys =
        {
            new Key(0f, 0.045f, 0.065f, 0.135f), new Key(4.6f, 0.055f, 0.075f, 0.150f), new Key(5.8f, 0.95f, 0.56f, 0.55f),
            new Key(7.5f, 0.95f, 0.86f, 0.82f), new Key(12f, 0.86f, 0.95f, 1f), new Key(15.5f, 0.90f, 0.92f, 0.92f),
            new Key(17.4f, 1.12f, 0.71f, 0.54f), new Key(18.6f, 0.80f, 0.34f, 0.40f), new Key(19.8f, 0.060f, 0.075f, 0.160f),
            new Key(24f, 0.045f, 0.065f, 0.135f),
        };

        // trời phủ lên màu nước chừng nào (chỉ số đầu): trưa phủ nhẹ cho nước giữ màu ngọc
        private static readonly Key[] MirrorShareKeys =
        {
            new Key(0f, 0.42f, 0f, 0f), new Key(4.6f, 0.42f, 0f, 0f), new Key(5.8f, 0.56f, 0f, 0f), new Key(7.5f, 0.46f, 0f, 0f),
            new Key(12f, 0.38f, 0f, 0f), new Key(15.5f, 0.40f, 0f, 0f), new Key(17.4f, 0.56f, 0f, 0f),
            new Key(18.6f, 0.58f, 0f, 0f), new Key(19.8f, 0.45f, 0f, 0f), new Key(24f, 0.42f, 0f, 0f),
        };
    }
}
