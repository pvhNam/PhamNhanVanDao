using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Cỏ mọc lúc chạy trên thảm cỏ của thế giới mở: từng bụi đặt theo lưới cố định trong thế giới (lượt Cỏ của shader Sun
    /// Shadow), lấy màu của đất dưới chân nó, lay theo gió. Chỗ có người, quái đi qua (<see cref="Tread"/>) thì cỏ rẽ ra hai
    /// bên, đi khỏi rồi bật dần trở lại. Đường, bậc, bờ nước, chân công trình không có cỏ mọc. Chỉ là hình vẽ: không cần
    /// ảnh hay dữ liệu scene, không đổi va chạm.
    /// </summary>
    internal static partial class WorldSun
    {
        private const int GrassPass = 10;
        /// <summary>Số chỗ rẽ cỏ nhiều nhất mỗi khung hình (PRESS_MAX trong SunShadow.shader).</summary>
        private const int MostPresses = 64;
        /// <summary>Đi thêm chừng này mét thì để lại một dấu chân mới; dấu chân giữ cỏ rạp chừng này giây.</summary>
        private const float Stride = 0.42f, PrintSeconds = 3f;
        private const int TuftWide = 17, TuftHigh = 16, TuftKinds = 8;
        /// <summary>Mỗi ô chừng này điểm vẽ có nhiều nhất một bụi (GRASS_CELL trong WorldAir.hlsl).</summary>
        private static readonly Vector2 GrassCell = new Vector2(9f, 7f);

        private static readonly int GrassOnId = Shader.PropertyToID("_GrassOn");
        private static readonly int GrassTexId = Shader.PropertyToID("_GrassTex");
        private static readonly int GrassArtId = Shader.PropertyToID("_GrassArt");
        private static readonly int GrassGridId = Shader.PropertyToID("_GrassGrid");
        private static readonly int GrassWindId = Shader.PropertyToID("_GrassWind");
        private static readonly int GrassPressId = Shader.PropertyToID("_GrassPress");
        private static readonly int GrassPushId = Shader.PropertyToID("_GrassPush");

        /// <summary>Một chỗ cỏ bị rẽ: tâm trong cảnh (u, v, độ sâu), bán kính, và có bị ép rạp hẳn không.</summary>
        private struct Print
        {
            internal Vector3 At;
            internal float Radius, Born;
            internal bool Flat;
        }

        private static readonly List<Print> standing = new List<Print>(), prints = new List<Print>();
        private static readonly Vector4[] pressAt = new Vector4[MostPresses], pressHow = new Vector4[MostPresses];
        private static RenderTexture grass;
        private static Texture2D tufts;

        /// <summary>
        /// Có chân đứng trên mặt đất ở chỗ này (tâm trong cảnh, <see cref="TongMonView.ToView"/>): cỏ trong
        /// <paramref name="radius"/> mét rẽ ra. Gọi mỗi khung hình, trong LateUpdate; đang ở trên không thì đừng gọi.
        /// <paramref name="trail"/>: đi khỏi rồi cỏ còn rạp một lúc.
        /// </summary>
        internal static void Tread(Vector3 at, float radius, bool trail = true) => Press(at, radius, false, trail);

        /// <summary>Ép rạp cỏ trong cả vòng này: cho vòng báo đòn, vũng nọc, để cỏ không che mất chỗ nguy hiểm.</summary>
        internal static void Flatten(Vector3 at, float radius) => Press(at, radius * 1.15f, true, true);

        private static void Press(Vector3 at, float radius, bool flat, bool trail)
        {
            if (off || failed || !lit)
                return;
            var print = new Print { At = at, Radius = radius, Born = Time.time, Flat = flat };
            if (standing.Count < MostPresses)
                standing.Add(print);
            if (!trail)
                return;
            for (int i = prints.Count - 1; i >= 0; i--)
            {
                Print old = prints[i];
                Vector2 far = old.At - at;
                far.y *= 2f;
                if (old.Flat != flat || old.Radius < radius * 0.8f || far.sqrMagnitude > Stride * Stride)
                    continue;
                // còn đứng quanh dấu chân cũ: giữ dấu đó mới nguyên
                old.Born = print.Born;
                prints[i] = old;
                return;
            }
            prints.Add(print);
        }

        private static void ResetGrass()
        {
            NoGrass();
            prints.Clear();
            Release(ref grass);
            if (tufts != null)
                Object.DestroyImmediate(tufts);
            tufts = null;
        }

        /// <summary>Khung hình này không vẽ cỏ.</summary>
        private static void NoGrass()
        {
            standing.Clear();
            Shader.SetGlobalVector(GrassOnId, Vector4.zero);
        }

        /// <summary>Vẽ cỏ của phần đang hiện (mét màn hình). Cảnh và ảnh màu lúc này mới chỉ có nền, chưa có người.</summary>
        private static void DrawGrass(Vector2 low, Vector2 high)
        {
            if (grass == null || !grass.IsCreated() || grass.width != scene.width || grass.height != scene.height)
            {
                Release(ref grass);
                grass = Target("Cỏ", scene.width, scene.height, GraphicsFormat.R16G16B16A16_SFloat, GraphicsFormat.None);
            }
            if (tufts == null)
                tufts = PaintTufts();
            int count = GatherPresses(low, high);
            // lấy thêm quanh màn hình: bụi ở ngay ngoài mép vẫn thò ngọn vào
            Vector2 first = Floor((low * Ppu - new Vector2(28f, 24f)) / GrassCell);
            Vector2 last = Floor((high * Ppu + new Vector2(28f, 3f)) / GrassCell) + Vector2.one;
            Vector2 cells = last - first;

            var c = commands;
            c.SetRenderTarget(grass);
            c.ClearRenderTarget(false, true, Color.clear);
            c.SetGlobalTexture(SceneTexId, scene);
            c.SetGlobalTexture(MirrorHueId, hue);
            c.SetGlobalTexture(GrassArtId, tufts);
            c.SetGlobalVector(GrassGridId, new Vector4(first.x, first.y, cells.x, cells.y));
            c.SetGlobalVector(GrassWindId, new Vector4(Clock, 1f, count, 0f));
            c.SetGlobalVectorArray(GrassPressId, pressAt);
            c.SetGlobalVectorArray(GrassPushId, pressHow);
            c.SetGlobalVector(BloomAtId, FlowerSea());
            c.DrawProcedural(Matrix4x4.identity, material, GrassPass, MeshTopology.Triangles, 6, (int)(cells.x * cells.y));
            DrawFlies();
            DrawSnow();
            DrawSea(low, high);
            c.SetGlobalVector(GrassOnId, new Vector4(1f, 0f, 0f, 0f));
            c.SetGlobalTexture(GrassTexId, grass);
        }

        /// <summary>Đồng hồ của gió, sương, đom đóm: 12 hình mỗi giây như mọi thứ cử động trong tranh pixel.</summary>
        private static float Clock => Mathf.Floor(Mathf.Repeat(Time.time, 3600f) * Beat) / Beat;

        /// <summary>Gom chỗ cỏ bị rẽ quanh màn hình: chân đang đứng trước, rồi dấu chân từ mới tới cũ.</summary>
        private static int GatherPresses(Vector2 low, Vector2 high)
        {
            int count = 0;
            for (int i = 0; i < standing.Count; i++)
                Add(standing[i], 1f, standing[i].Flat ? 1f : 0f);
            standing.Clear();
            // dấu chân được làm mới tại chỗ nên không còn đúng thứ tự: xếp lại
            prints.RemoveAll(p => Time.time - p.Born >= PrintSeconds || Time.time < p.Born);
            prints.Sort((a, b) => b.Born.CompareTo(a.Born));
            for (int i = 0; i < prints.Count && count < MostPresses; i++)
            {
                // cỏ bật dậy, quá đà một chút rồi mới yên
                float age = Time.time - prints[i].Born, left = Mathf.Exp(-1.15f * age) * Mathf.Clamp01((PrintSeconds - age) * 2f);
                Add(prints[i], left * Mathf.Cos(2.6f * age), left);
            }
            return count;

            void Add(in Print p, float push, float flat)
            {
                if (count >= MostPresses || p.At.x + p.Radius < low.x || p.At.x - p.Radius > high.x ||
                    p.At.y + p.Radius < low.y - 1f || p.At.y - p.Radius > high.y)
                    return;
                pressAt[count] = new Vector4(p.At.x, p.At.y, p.At.z, p.Radius);
                pressHow[count++] = new Vector4(p.Flat ? 0f : push, flat, p.Flat ? 0.88f : 0.55f, 0f);
            }
        }

        // ------------------------------------------------------------------ hình bụi cỏ

        /// <summary>Tám hình bụi cỏ xếp ngang trong một ảnh, hàng dưới cùng là gốc.</summary>
        private static Texture2D PaintTufts()
        {
            var pixels = new byte[TuftWide * TuftKinds * TuftHigh];
            Paint(TallTufts, 0);
            Paint(LowTufts, 4);
            var art = new Texture2D(TuftWide * TuftKinds, TuftHigh, TextureFormat.R8, false, true)
            {
                name = "Bụi cỏ", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave,
            };
            art.SetPixelData(pixels, 0);
            art.Apply(false, true);
            return art;

            void Paint(string[] rows, int from)
            {
                for (int y = 0; y < rows.Length; y++)
                    for (int kind = 0; kind < 4; kind++)
                        for (int x = 0; x < TuftWide; x++)
                        {
                            char tone = rows[rows.Length - 1 - y][kind * (TuftWide + 1) + x];
                            if (tone != '.')
                                pixels[y * TuftWide * TuftKinds + (from + kind) * TuftWide + x] = (byte)((tone - '0') * 50);
                        }
            }
        }

        // Mỗi hình 17 điểm ngang, cách nhau một dấu cách. 1 tối nhất (gốc) tới 5 sáng nhất (ngọn). Đổi bề cao một hình thì
        // đổi theo trong lượt Cỏ của SunShadow.shader (o.shape).
        private static readonly string[] TallTufts =
        {
            "........4........ ................. ............4.... ......3..........",
            "........4........ .......4......... ............4.... ......3..........",
            ".....4..4........ .......4....3.... ...3.......4..... ......3..........",
            ".....4..3........ .......4....3.... ...3.......3..... ......2...4......",
            ".....4..42..4.... ....4..3...3..... ....3.....42...3. ...3..31..4......",
            ".....42.42..4.3.. ....4..425.31.... ....314...42..3.. ...3..31..4......",
            "..3..42.42.4.3... .....4.42531..... ....314..542..3.. ....3.31.42......",
            "...3..424242.2... .....4242431...4. ....313..542.31.. ....3131.42..3...",
            "...31.42424231... .3...4242331..4.. .4...342534231... ....5131.42.3....",
            "...31.4231421.... ..3..4242331.42.. ..4..342531.31... .....51214231..4.",
            "....313321421.... ...31423211.42... ...4224253211.... .....53131.31.4..",
            "....31332111..... ...31.3321142.... ...4221313211.... .....531321142...",
            "....213321211.... ....332321131.... ....423212211.... .....25332142....",
            ".....2332121..... .....3232131..... .....33212111.... .....24232131....",
            ".....1222111..... .....2222131..... .....3221211..... .....1422231.....",
            ".....1111111..... .....1111111..... .....1111111..... .....1111111.....",
        };

        private static readonly string[] LowTufts =
        {
            "......4.......... ........4........ ................. .................",
            "......4....4..... ........4........ ................. .................",
            "......3....4..... ....4...3........ ................. .................",
            "...3..42..42.3... .....4..42....... ................. .................",
            "....3.42..423.... .....42.42..4.... ........4........ .................",
            "....3142.4231.... .....42.42.4..... ........4........ .....4...........",
            ".....3131421..... .....42.3142..... .....4..42.4..... ......3...4......",
            ".....3323211..... ......332142..... .....42.4242..... ......42.42......",
            ".....2323211..... ......33211...... ......42312...... ......31.42......",
            "......22221...... ......32211...... ......31311...... ......3131.......",
            "......11111...... ......11111...... ......11111...... ......1111.......",
        };
    }
}
