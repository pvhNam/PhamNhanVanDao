using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Nắng, bóng đổ và phối màu theo giờ của thế giới mở, cho những vùng đã có lớp ánh sáng (ảnh G_, N_ của
    /// Tools/Blender/pixel_sang.py; từ 29/12/2026 là cả tám vùng). Ngay trước khi camera vẽ, lớp này gom độ sâu của các ô nền
    /// quanh màn hình cùng hình người, quái, điểm hái vào một ảnh, dò xem điểm nào khuất nắng (shader Sun Shadow), rồi
    /// đặt các biến của SunLight.hlsl để nền và hình cùng dùng. Hình nào gọi <see cref="Cast"/> thì đổ bóng. Vùng chưa có
    /// lớp ánh sáng, và cả tông môn, vẽ y như trước. Đèn đêm ở WorldSun.Lamps.cs, mặt nước soi bóng ở WorldSun.Mirror.cs,
    /// cỏ ở WorldSun.Grass.cs, mây, sương, đom đóm ở WorldSun.Air.cs, tia nắng, tuyết ở WorldSun.Weather.cs, bóng của nhân vật
    /// chính ở WorldSun.Figure.cs. F4 bật tắt để so hai cách.
    /// </summary>
    internal static partial class WorldSun
    {
        /// <summary>Điểm vẽ mỗi mét của cảnh: bóng dò trên đúng lưới này nên mép bóng là bậc điểm.</summary>
        private const float Ppu = 24f;
        /// <summary>Ánh sáng mới chuyển sang cách cũ trong chừng này mét tính từ ô chưa có (MEP trong pixel_sang.py).</summary>
        private const float Blend = 5f;
        /// <summary>Bấm N thì mặt trời chạy tới giờ mới nhanh chừng này (giờ trong game mỗi giây).</summary>
        private const float CatchUp = 5f;
        /// <summary>Sắc thái của vùng đổi dần trong chừng này mét về mỗi bên ranh giới.</summary>
        private const float Border = 10f;
        /// <summary>Vật ngoài màn hình tới chừng này mét vẫn có thể đổ bóng vào.</summary>
        private const float Around = 30f;
        private const int ScenePass = 0, SpritePass = 1, ShadowPass = 2, CleanPass = 3;

        private static readonly int DirId = Shader.PropertyToID("_SunDir");
        private static readonly int ColorId = Shader.PropertyToID("_SunColor");
        private static readonly int SkyId = Shader.PropertyToID("_SunSky");
        private static readonly int BounceId = Shader.PropertyToID("_SunBounce");
        private static readonly int ShadowTintId = Shader.PropertyToID("_SunShadowTint");
        private static readonly int HighTintId = Shader.PropertyToID("_SunHighTint");
        private static readonly int GradeId = Shader.PropertyToID("_SunGrade");
        private static readonly int WindowId = Shader.PropertyToID("_SunWindow");
        private static readonly int TargetId = Shader.PropertyToID("_SunTarget");
        private static readonly int ViewId = Shader.PropertyToID("_SunView");
        private static readonly int SceneTexId = Shader.PropertyToID("_SunSceneTex");
        private static readonly int RawTexId = Shader.PropertyToID("_SunRawTex");
        private static readonly int ShadeTexId = Shader.PropertyToID("_SunShadeTex");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int ModelId = Shader.PropertyToID("_SunModel");
        private static readonly int RectId = Shader.PropertyToID("_SunRect");
        private static readonly int UvId = Shader.PropertyToID("_SunUV");
        private static readonly int CutId = Shader.PropertyToID("_SunCut");

        private readonly struct Caster
        {
            internal readonly SpriteRenderer Body;
            internal readonly float Cut;
            internal readonly bool Own;
            internal Caster(SpriteRenderer body, float cut, bool own) { Body = body; Cut = cut; Own = own; }
        }

        private static readonly List<Caster> casters = new List<Caster>();
        private static Material material;
        private static MaterialPropertyBlock block;
        private static CommandBuffer commands;
        private static RenderTexture scene, raw, clean;
        private static float hour;
        private static bool started, off, lit, failed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            // project tắt nạp lại domain khi Play: gỡ sự kiện và trạng thái của lần Play trước
            RenderPipelineManager.beginCameraRendering -= Draw;
            RenderPipelineManager.beginCameraRendering += Draw;
            casters.Clear();
            figures.Clear();
            if (material != null)
                Object.DestroyImmediate(material);
            material = null;
            block = null;
            commands?.Release();
            commands = null;
            Release(ref scene);
            Release(ref raw);
            Release(ref clean);
            ResetLamps();
            ResetMirror();
            ResetGrass();
            ResetWeather();
            started = off = lit = failed = false;
            Shader.SetGlobalVector(SkyId, Vector4.zero);
            Shader.SetGlobalVector(WindowId, Vector4.zero);
        }

        /// <summary>Độ đục từ chừng này mới là thân, cho hình có bóng vẽ sẵn dưới chân (đục chừng 0,6).</summary>
        internal const float PaintedCut = 0.71f;

        /// <summary>
        /// Hình này đổ bóng theo nắng. <paramref name="cut"/>: độ đục từ chừng này mới tính là thân.
        /// <paramref name="own"/>: bóng nắng vẽ riêng, phải gọi <see cref="Stand"/> mỗi khung hình (vẫn soi nước, chắn đèn
        /// như hình khác). Hình bị huỷ thì tự ra khỏi danh sách.
        /// </summary>
        internal static void Cast(SpriteRenderer body, float cut = 0.5f, bool own = false)
        {
            if (body != null)
                casters.Add(new Caster(body, cut, own));
        }

        /// <summary>
        /// Chỗ này trên màn hình dùng ánh sáng mới tới đâu: 0 cách cũ, 1 hẳn cách mới. Hình tự tô tối trong bóng râm,
        /// đốm bóng tròn dưới chân đều phải bớt đi chừng ấy, vì đã có bóng thật.
        /// </summary>
        internal static float WeightAt(Vector2 at)
        {
            if (off || failed)
                return 0f;
            bool inside = false;
            float near = Blend;
            IReadOnlyList<TongMonBackdrop> all = WorldLook.Loaded;
            for (int k = 0; k < all.Count; k++)
            {
                TongMonBackdrop b = all[k];
                for (int i = 0; i < b.SunTiles; i++)
                {
                    Rect r = b.SunArea(i);
                    if (b.HasSun(i))
                    {
                        inside |= r.Contains(at);
                        continue;
                    }
                    float dx = Mathf.Max(r.xMin - at.x, 0f, at.x - r.xMax);
                    float dy = Mathf.Max(r.yMin - at.y, 0f, at.y - r.yMax);
                    near = Mathf.Min(near, Mathf.Sqrt(dx * dx + dy * dy));
                }
            }
            return inside ? Mathf.SmoothStep(0f, 1f, near / Blend) : 0f;
        }

        /// <summary>Gọi một lần mỗi khung hình (TongMonBackdrop): giờ của mặt trời chạy theo đồng hồ, phím F4.</summary>
        internal static void Tick(DayNightCycle sky)
        {
            if (Keyboard.current != null && Keyboard.current.f4Key.wasPressedThisFrame)
                off = !off;
            float target = sky != null ? sky.Hour : 12f;
            // bấm N thì mặt trời lướt tới giờ mới, bóng quay theo; lần đầu, hay giờ lùi lại, thì đặt ngay
            float ahead = Mathf.Repeat(target - hour, 24f);
            hour = started && ahead < 13f ? Mathf.Repeat(hour + Mathf.Min(ahead, CatchUp * Time.deltaTime), 24f) : target;
            started = true;
            darkness = sky != null ? sky.Darkness : 0f;
        }

        private static void Draw(ScriptableRenderContext context, Camera camera)
        {
            TongMonView active = TongMonView.Active;
            if (active == null || camera != active.View)
                return;
            Vector2 centre = camera.transform.position;
            var half = new Vector2(camera.orthographicSize * camera.aspect, camera.orthographicSize);
            bool wanted = !off && !failed && SunOnScreen(centre - half, centre + half) && Ready();
            if (!wanted)
            {
                figures.Clear();
                NoLamps();
                NoGrass();
                if (lit)
                    Shader.SetGlobalVector(SkyId, Vector4.zero);
                lit = false;
                return;
            }
            lit = true;
            commands.Clear();
            Trace(centre - half, centre + half);
            figures.Clear();
            context.ExecuteCommandBuffer(commands);
        }

        private static bool SunOnScreen(Vector2 low, Vector2 high)
        {
            var view = Rect.MinMaxRect(low.x, low.y, high.x, high.y);
            IReadOnlyList<TongMonBackdrop> all = WorldLook.Loaded;
            for (int k = 0; k < all.Count; k++)
                for (int i = 0; i < all[k].SunTiles; i++)
                    if (all[k].HasSun(i) && all[k].SunArea(i).Overlaps(view))
                        return true;
            return false;
        }

        private static bool Ready()
        {
            if (material != null)
                return true;
            var shader = Resources.Load<Shader>("SunShadow");
            // máy không vẽ được vào ảnh số thực 32 bit thì giữ cách chiếu sáng cũ
            if (shader == null || !shader.isSupported ||
                !SystemInfo.IsFormatSupported(GraphicsFormat.R32G32B32A32_SFloat, GraphicsFormatUsage.Render))
            {
                failed = true;
                Debug.LogWarning("Không chạy được Resources/SunShadow: thế giới giữ ánh sáng cũ.");
                return false;
            }
            material = new Material(shader) { name = "Dò bóng nắng", hideFlags = HideFlags.DontSave };
            block = new MaterialPropertyBlock();
            commands = new CommandBuffer { name = "Bóng nắng" };
            return true;
        }

        /// <summary>Đặt biến ánh sáng rồi dò bóng cho phần đang hiện (<paramref name="low"/> tới <paramref name="high"/>).</summary>
        private static void Trace(Vector2 low, Vector2 high)
        {
            Light now = At(hour);
            Mood mood = MoodHere();
            SetWeather(ref now, mood, low, high);
            // đủ xa cho vật cao nhất quanh đây: ngắn hơn thì bóng nhà bị cắt cụt một đường thẳng
            float tall = TallestAround(low, high);
            float need = tall / Mathf.Max(now.Toward.z, 0.12f);
            float reach = Mathf.Min(need, Mathf.Min(tall * 2.4f, 38f));
            // vật ngoài màn hình ở phía mặt trời vẫn đổ bóng vào: lấy thêm cảnh về phía đó
            Vector2 toward = new Vector2(now.Toward.x, 0.5f * now.Toward.y + 0.8660254f * now.Toward.z) * reach;
            // đêm có đèn: tường ở ngay ngoài màn hình vẫn phải chắn được đèn
            Vector2 rim = Vector2.one * (darkness > 0.01f ? LampRim : 2f);
            Vector2 from = Floor((Vector2.Min(low, low + toward) - rim) * Ppu);
            Vector2 to = Floor((Vector2.Max(high, high + toward) + rim) * Ppu) + Vector2.one;
            // cây, nhà ở phía trên màn hình vẫn soi xuống mặt nước đang thấy
            to.y = Mathf.Max(to.y, Mathf.Floor((high.y + MirrorRim) * Ppu));
            // tia nắng có chân ở ngay ngoài màn hình vẫn vươn vào
            if (rays > 0f)
            {
                from = Vector2.Min(from, Floor((low - Vector2.one * RayRim) * Ppu));
                to = Vector2.Max(to, Floor((high + Vector2.one * RayRim) * Ppu));
            }
            Vector2 size = to - from;
            Fit(Mathf.CeilToInt(size.x), Mathf.CeilToInt(size.y));
            Vector2 first = Floor(low * Ppu) - Vector2.one, last = Floor(high * Ppu) + Vector2.one * 2f;

            CommandBuffer c = commands;
            c.SetGlobalVector(DirId, new Vector4(now.Toward.x, now.Toward.y, now.Toward.z, reach));
            c.SetGlobalVector(ColorId, With(now.Sun, now.Night));
            c.SetGlobalVector(SkyId, With(now.Sky, 1f));
            // nắng xiên quá thì bóng còn dài hơn tầm dò: SunLight.hlsl làm nhạt dần phần cuối
            c.SetGlobalVector(BounceId, With(Vector3.Scale(now.Sky, new Vector3(0.55f, 0.50f, 0.34f)) +
                Vector3.Scale(now.Sun, new Vector3(0.10f, 0.085f, 0.05f)), Mathf.Clamp01((need / reach - 1f) * 3f)));
            c.SetGlobalVector(ShadowTintId, now.Dark + mood.Dark);
            c.SetGlobalVector(HighTintId, Vector3.Scale(now.Bright, mood.Bright));
            c.SetGlobalVector(GradeId, Vector4.Lerp(mood.Day, mood.Night, now.Night));
            c.SetGlobalVector(WindowId, new Vector4(from.x, from.y, size.x, size.y));
            c.SetGlobalVector(TargetId, new Vector4(scene.width, scene.height, 0f, 0f));
            c.SetGlobalVector(ViewId, new Vector4(first.x, first.y, last.x, last.y));

            SetAir(now, mood, low, high);

            // chỗ chưa có nền coi như rất xa: không chắn nắng
            c.SetRenderTarget(scene);
            c.ClearRenderTarget(true, true, new Color(1000f, 3f, 0f, 0f));
            Rect window = Rect.MinMaxRect(from.x / Ppu, from.y / Ppu, to.x / Ppu, to.y / Ppu);
            IReadOnlyList<TongMonBackdrop> all = WorldLook.Loaded;
            for (int k = 0; k < all.Count; k++)
                for (int i = 0; i < all[k].SunTiles; i++)
                    if (all[k].SunArea(i).Overlaps(window))
                        Quad(ScenePass, all[k].SunBlock(i));
            DrawHue(window);
            DrawGrass(low, high);
            c.SetRenderTarget(scene);
            DrawCasters(window, SpritePass);

            c.SetRenderTarget(raw);
            c.ClearRenderTarget(false, true, new Color(1f, 1f, 0f, 1f));
            c.SetGlobalTexture(SceneTexId, scene);
            Quad(ShadowPass, null);
            c.SetRenderTarget(clean);
            c.ClearRenderTarget(false, true, new Color(1f, 1f, 0f, 1f));
            c.SetGlobalTexture(RawTexId, raw);
            Quad(CleanPass, null);
            DrawFigures(now.Toward, first, last);
            c.SetGlobalTexture(ShadeTexId, clean);
            DrawRays(low, high, now);
            DrawLamps(low, high);
            DrawMirror(window, low, high, now.Night);
        }

        /// <summary>Vẽ các hình đứng trong cảnh bằng một lượt của shader.</summary>
        private static void DrawCasters(Rect window, int pass)
        {
            for (int i = casters.Count - 1; i >= 0; i--)
            {
                SpriteRenderer body = casters[i].Body;
                if (body == null)
                {
                    casters.RemoveAt(i);
                    continue;
                }
                Sprite sprite = body.sprite;
                // đang ẩn hay tàng hình thì không đổ bóng
                if (sprite == null || !body.enabled || !body.gameObject.activeInHierarchy || body.color.a < 0.44f)
                    continue;
                Bounds bounds = body.bounds;
                if (!window.Overlaps(Rect.MinMaxRect(bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y)))
                    continue;
                block.Clear();
                block.SetTexture(MainTexId, sprite.texture);
                Matrix4x4 model = body.transform.localToWorldMatrix *
                    Matrix4x4.Scale(new Vector3(body.flipX ? -1f : 1f, body.flipY ? -1f : 1f, 1f));
                block.SetMatrix(ModelId, model);
                SetFrame(sprite);
                block.SetFloat(CutId, casters[i].Cut);
                block.SetFloat(OwnId, casters[i].Own ? 1f : 0f);
                if (pass == HueSpritePass)
                    block.SetVector(TintId, With((Vector4)body.color.linear, RobeOf(body)));
                Quad(pass, block);
            }
        }

        private static void Quad(int pass, MaterialPropertyBlock properties) =>
            commands.DrawProcedural(Matrix4x4.identity, material, pass, MeshTopology.Triangles, 6, 1, properties);

        /// <summary>Ảnh dò bóng chỉ lớn thêm, không nhỏ lại: kéo camera ra vào không phải cấp lại liên tục.</summary>
        private static void Fit(int width, int height)
        {
            if (scene != null && scene.IsCreated() && scene.width >= width && scene.height >= height)
                return;
            width = Mathf.CeilToInt(Mathf.Max(width, scene != null ? scene.width : 0) / 64f) * 64;
            height = Mathf.CeilToInt(Mathf.Max(height, scene != null ? scene.height : 0) / 64f) * 64;
            Release(ref scene);
            Release(ref raw);
            Release(ref clean);
            scene = Target("Bóng nắng • cảnh", width, height, GraphicsFormat.R32G32B32A32_SFloat, GraphicsFormat.D32_SFloat);
            raw = Target("Bóng nắng • thô", width, height, GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None);
            clean = Target("Bóng nắng", width, height, GraphicsFormat.R8G8B8A8_UNorm, GraphicsFormat.None);
        }

        private static RenderTexture Target(string name, int width, int height, GraphicsFormat format, GraphicsFormat depth)
        {
            var target = new RenderTexture(new RenderTextureDescriptor(width, height, format, depth))
            {
                name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave,
            };
            target.Create();
            return target;
        }

        private static void Release(ref RenderTexture target)
        {
            if (target != null)
            {
                target.Release();
                Object.DestroyImmediate(target);
            }
            target = null;
        }

        private static Vector2 Floor(Vector2 v) => new Vector2(Mathf.Floor(v.x), Mathf.Floor(v.y));
        private static Vector4 With(Vector3 rgb, float w) => new Vector4(rgb.x, rgb.y, rgb.z, w);

        // ------------------------------------------------------------------ sắc thái từng vùng

        /// <summary>Phối màu riêng của một vùng, chồng lên màu nắng, màu trời theo giờ chung của cả thế giới.</summary>
        private struct Mood
        {
            internal Vector4 Day, Night;    // độ tươi, tương phản, phơi sáng, tối bốn góc: ban ngày, ban đêm
            internal Vector3 Dark, Bright;  // cộng thêm vào vùng tối, nhân thêm vào vùng sáng của hình
            internal float Tall;            // bề cao (mét) của vật cao nhất vùng, kể cả cảnh đỉnh: bóng dò đủ xa cho nó
            internal float Mist, Flies;     // sương dày, đom đóm đông gấp chừng nào mức chung (0 là không có)
            internal float Rays, Snow;      // tia nắng rõ gấp chừng nào mức chung; tuyết rơi dày chừng nào (0 là không có)
        }

        private static Mood Of(Vector4 day, Vector4 night, Vector3 dark, Vector3 bright, float tall, float mist, float flies,
            float rays, float snow = 0f) =>
            new Mood
            {
                Day = day, Night = night, Dark = dark, Bright = bright, Tall = tall, Mist = mist, Flies = flies,
                Rays = rays, Snow = snow,
            };

        private static Mood MoodOf(TongMonBackdrop region) =>
            moods.TryGetValue(region.RegionId, out Mood own) ? own : moods["bach_duoc"];

        /// <summary>Theo mã vùng (tên thư mục trong Assets/Art/TheGioi). Vùng không có tên ở đây thì dùng Bách Dược Sơn.</summary>
        private static readonly Dictionary<string, Mood> moods = new Dictionary<string, Mood>
        {
            // sân đất trại lính: nắng khô, không gắt màu
            ["tien_phong_doanh"] = Of(new Vector4(1f, 0.4f, 0.94f, 0.48f), new Vector4(1.12f, 0.38f, 1.38f, 0.75f),
                new Vector3(0.01f, 0.005f, 0f), new Vector3(1.02f, 1f, 0.97f), 17f, 0.7f, 0.5f, 0.7f),
            // rừng già: xanh sẫm, vùng tối ngả lục
            ["van_yeu"] = Of(new Vector4(1.14f, 0.42f, 1.13f, 0.55f), new Vector4(1.14f, 0.36f, 1.62f, 0.68f),
                new Vector3(0f, 0.015f, 0.015f), new Vector3(0.99f, 1.02f, 0.97f), 19f, 1.25f, 1f, 1.25f),
            // đồng cỏ hoa: tươi và trong nhất
            ["than_thao"] = Of(new Vector4(1.15f, 0.38f, 1.1f, 0.42f), new Vector4(1.16f, 0.36f, 1.42f, 0.72f),
                Vector3.zero, new Vector3(1.01f, 1f, 0.99f), 15f, 0.9f, 1f, 0.9f),
            // cỏ thuốc xanh tươi, đêm ngả xanh ngọc
            ["bach_duoc"] = Of(new Vector4(1.12f, 0.38f, 1.09f, 0.45f), new Vector4(1.16f, 0.36f, 1.4f, 0.75f),
                Vector3.zero, Vector3.one, 12f, 1f, 1f, 1f),
            // mỏ linh thạch: đêm tinh thể xanh rực lên
            ["linh_thach"] = Of(new Vector4(1.14f, 0.42f, 1.08f, 0.5f), new Vector4(1.22f, 0.42f, 1.36f, 0.85f),
                new Vector3(0f, 0.01f, 0.03f), new Vector3(1f, 1.01f, 1.01f), 17f, 0.8f, 0.6f, 0.7f),
            // tuyết: bớt sáng kẻo cháy trắng, bóng ngả lam
            ["huyen_tinh"] = Of(new Vector4(1.08f, 0.4f, 0.82f, 0.45f), new Vector4(1.1f, 0.4f, 1.18f, 0.65f),
                new Vector3(0f, 0.01f, 0.04f), new Vector3(0.98f, 1f, 1.03f), 12f, 0.9f, 0f, 0.8f, 1f),
            // sa mạc đất đỏ: cát sáng sẵn nên bớt phơi sáng
            ["huyet_thu"] = Of(new Vector4(1f, 0.42f, 0.86f, 0.5f), new Vector4(1.12f, 0.4f, 1.4f, 0.8f),
                new Vector3(0.02f, 0f, 0.01f), new Vector3(1.02f, 0.985f, 0.97f), 12f, 0.25f, 0.25f, 0.5f),
            // thành quỷ: tương phản mạnh, vùng tối ngả tím, tối bốn góc
            ["yeu_vuong"] = Of(new Vector4(1.12f, 0.46f, 1.12f, 0.7f), new Vector4(1.16f, 0.42f, 1.5f, 0.8f),
                new Vector3(0.03f, 0f, 0.03f), new Vector3(1.04f, 0.98f, 0.96f), 18f, 0.5f, 0f, 0.6f),
        };

        /// <summary>Sắc thái ở chỗ nhân vật đứng: gần ranh giới thì trộn các vùng, đúng ranh giới là mỗi bên một nửa.</summary>
        private static Mood MoodHere()
        {
            Vector3 feet = WorldLook.HeroFeet;
            var plan = new Vector2(feet.x, 0.5f * feet.y + 0.8660254f * feet.z);
            Mood sum = default;
            float total = 0f;
            IReadOnlyList<TongMonBackdrop> all = WorldLook.Loaded;
            for (int k = 0; k < all.Count; k++)
            {
                if (all[k].SunTiles == 0)
                    continue;
                float share = 1f - Mathf.Clamp01(all[k].DistanceTo(plan) / Border);
                if (share <= 0f)
                    continue;
                Mood one = MoodOf(all[k]);
                share *= share;
                sum.Day += one.Day * share;
                sum.Night += one.Night * share;
                sum.Dark += one.Dark * share;
                sum.Bright += one.Bright * share;
                sum.Mist += one.Mist * share;
                sum.Flies += one.Flies * share;
                sum.Rays += one.Rays * share;
                sum.Snow += one.Snow * share;
                total += share;
            }
            if (total <= 0f)
                return moods["bach_duoc"];
            return Of(sum.Day / total, sum.Night / total, sum.Dark / total, sum.Bright / total,
                12f, sum.Mist / total, sum.Flies / total, sum.Rays / total, sum.Snow / total);
        }

        /// <summary>Bề cao (mét) của vật cao nhất ở các vùng quanh màn hình.</summary>
        private static float TallestAround(Vector2 low, Vector2 high)
        {
            float tall = 12f;
            var near = Rect.MinMaxRect(low.x - Around, low.y - Around, high.x + Around, high.y + Around);
            IReadOnlyList<TongMonBackdrop> all = WorldLook.Loaded;
            for (int k = 0; k < all.Count; k++)
            {
                float here = MoodOf(all[k]).Tall;
                for (int i = 0; here > tall && i < all[k].SunTiles; i++)
                    if (all[k].SunArea(i).Overlaps(near))
                        tall = here;
            }
            return tall;
        }

        // ------------------------------------------------------------------ bầu trời theo giờ

        /// <summary>Ánh sáng của một giờ. Màu là màu tuyến tính, có thể hơn 1.</summary>
        private struct Light
        {
            internal Vector3 Toward;    // hướng tới mặt trời hoặc mặt trăng: x đông, y bắc, z lên trời
            internal Vector3 Sun, Sky;  // màu nắng, màu trời
            internal Vector3 Dark, Bright;  // cộng vào vùng tối, nhân vào vùng sáng của hình
            internal float Night;
        }

        private readonly struct Key
        {
            internal readonly float Hour;
            internal readonly Vector3 Value;
            internal Key(float hour, float r, float g, float b) { Hour = hour; Value = new Vector3(r, g, b); }
        }

        // nắng sớm hồng, trưa trắng, chiều vàng cam, hoàng hôn đỏ
        private static readonly Key[] SunKeys =
        {
            new Key(5f, 1f, 0.42f, 0.34f), new Key(6.2f, 1.95f, 1.02f, 0.62f), new Key(8f, 1.65f, 1.26f, 0.86f),
            new Key(12f, 1.12f, 1.05f, 0.93f), new Key(15.5f, 1.42f, 1.14f, 0.78f), new Key(17.2f, 2.35f, 1.22f, 0.50f),
            new Key(18.2f, 1.9f, 0.64f, 0.32f), new Key(18.8f, 0.9f, 0.28f, 0.22f),
        };

        private static readonly Key[] SkyKeys =
        {
            new Key(0f, 0.036f, 0.058f, 0.135f), new Key(4.6f, 0.044f, 0.066f, 0.142f), new Key(5.8f, 0.27f, 0.27f, 0.42f),
            new Key(7.5f, 0.40f, 0.45f, 0.54f), new Key(12f, 0.46f, 0.53f, 0.60f), new Key(15.5f, 0.43f, 0.47f, 0.56f),
            new Key(17.4f, 0.34f, 0.33f, 0.48f), new Key(18.6f, 0.24f, 0.19f, 0.36f), new Key(19.8f, 0.050f, 0.066f, 0.160f),
            new Key(24f, 0.036f, 0.058f, 0.135f),
        };

        private static readonly Key[] DarkKeys =
        {
            new Key(0f, 0.02f, 0.03f, 0.10f), new Key(5f, 0.03f, 0.02f, 0.10f), new Key(6.5f, 0.05f, 0.03f, 0.12f),
            new Key(12f, 0f, 0.03f, 0.07f), new Key(17f, 0.06f, 0.01f, 0.12f), new Key(19f, 0.06f, 0.01f, 0.13f),
            new Key(21f, 0.02f, 0.03f, 0.10f), new Key(24f, 0.02f, 0.03f, 0.10f),
        };

        private static readonly Key[] BrightKeys =
        {
            new Key(0f, 0.94f, 1f, 1.08f), new Key(6.5f, 1.06f, 0.99f, 0.94f), new Key(12f, 1.02f, 1.01f, 0.97f),
            new Key(17f, 1.08f, 1f, 0.88f), new Key(19f, 1.05f, 0.96f, 0.96f), new Key(21f, 0.95f, 1f, 1.07f),
            new Key(24f, 0.94f, 1f, 1.08f),
        };

        private static Light At(float h)
        {
            Light now;
            now.Night = 1f - Ease(4.8f, 6.6f, h) * (1f - Ease(17.6f, 19.6f, h));
            if (h > 5.05f && h < 18.75f)
            {
                // Mọc ở đông, trưa hơi ngả về phía camera để mặt trước nhà cửa có nắng, lặn ở tây. Đúng trưa vẫn lệch
                // một chút sang tây cho bóng ngả sang bên, không rúc hết sau lưng vật.
                float turn = Mathf.PI * Mathf.InverseLerp(5.2f, 18.7f, h);
                float across = Mathf.Cos(turn), up = Mathf.Max(Mathf.Sin(turn), 0f);
                now.Toward = new Vector3(across * 0.98f - 0.32f * up,
                    0.42f * Mathf.Pow(Mathf.Abs(across), 1.2f) - 0.30f * up, 0.20f + 0.82f * Mathf.Pow(up, 1.25f));
                now.Sun = Between(SunKeys, h) * Mathf.Min(Ease(5.05f, 6.2f, h), 1f - Ease(18f, 18.75f, h));
            }
            else
            {
                now.Toward = new Vector3(-0.52f, 0.42f, 0.74f);
                now.Sun = new Vector3(0.115f, 0.185f, 0.350f) * (h > 12f ? Ease(18.75f, 20.2f, h) : 1f - Ease(3.8f, 5.05f, h));
            }
            now.Toward.Normalize();
            now.Sky = Between(SkyKeys, h);
            now.Dark = Between(DarkKeys, h);
            now.Bright = Between(BrightKeys, h);
            return now;
        }

        private static float Ease(float from, float to, float h) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, h));

        private static Vector3 Between(Key[] keys, float h)
        {
            for (int i = 1; i < keys.Length; i++)
                if (h <= keys[i].Hour)
                    return Vector3.Lerp(keys[i - 1].Value, keys[i].Value,
                        Mathf.InverseLerp(keys[i - 1].Hour, keys[i].Hour, h));
            return keys[keys.Length - 1].Value;
        }
    }
}
