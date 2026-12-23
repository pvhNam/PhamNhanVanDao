using System.Collections.Generic;
using UnityEngine;

namespace PhamNhanVanDao.World
{
    public sealed partial class TongMonBackdrop
    {
        [Tooltip("Lá và cánh hoa rơi từ tán cây khi có gió.")]
        [SerializeField] private bool fallingLeaves = true;

        // All falling leaves share one draw, with no particle objects or colliders.
        private struct Leaf
        {
            public int tree, kind;
            public Vector3 foot;
            public Vector2 branch;
            public float period, offset, duration, phase, radius;
        }

        private readonly List<Leaf> leaves = new();
        private Mesh leafMesh;
        private MeshRenderer leafRenderer;
        private Texture2D leafSheet;
        private Vector3[] leafPoints;
        private Color32[] leafColors;

        private void AddFallingLeaves(int id, int cell, Vector3 root, float size, bool mirror)
        {
            int kind = cell / 8;
            int count = kind switch { 1 => 5, 2 => 4, 3 => 1, _ => 3 };
            var random = new System.Random(id * 7919);
            float Pick(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            float period = kind == 3 ? Pick(10, 14) : Pick(7.4f, 9.5f);
            float start = Pick(0, period);
            for (int n = 0; n < count; n++)
            {
                // Pick an opaque leaf pixel from the actual, possibly mirrored, crown.
                for (int attempt = 0; attempt < 24; attempt++)
                {
                    int x = random.Next(13, 115), y = random.Next(59, 103);
                    Color pixel = treeSheet.GetPixel(cell%8 * 128 + x, (7-kind) * 128 + y);
                    if (pixel.a < .8f || (kind != 1 && kind != 2 && pixel.g < pixel.r * .84f)) continue;
                    var branch = new Vector2((x + .5f - 64) * (mirror ? -1 : 1), y + .5f - 6) * (size/128);
                    leaves.Add(new Leaf
                    {
                        tree = id, kind = kind, foot = root, branch = branch, period = period,
                        offset = start + (n + Pick(-.24f, .24f)) * period / count,
                        duration = Pick(3.3f, 4.55f) + .38f * (branch.y - 2.5f),
                        phase = Pick(0, 2 * Mathf.PI),
                        radius = Pick(.089f, .116f) * (kind == 1 ? .86f : 1)
                    });
                    break;
                }
            }
        }

        private void PrepareLeaves()
        {
            if (leaves.Count == 0) return;
            leafSheet = new Texture2D(48, 8, TextureFormat.RGBA32, false)
            {
                name = "Lá và cánh hoa", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };

            // Eight pixels per pose. Keep a dark edge and a bright folded face
            // so these read on grass as well as against the light stone paths.
            void Paint(int kind, uint edge, uint back, uint face, uint light, params string[] rows)
            {
                Color32 Ink(uint c) => new((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
                Color32[] colors = {default, Ink(edge), Ink(back), Ink(face), Ink(light)};
                for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                    leafSheet.SetPixel(kind*8 + x, 7-y, colors[rows[y][x]-'0']);
            }

            Paint(0, 0x315625, 0x639326, 0xb4d943, 0xf1f59c,
                "00000001","00003441","00344431","03444321","03443210","03322100","01211000","01000000");
            Paint(1, 0xb44568, 0xff87ab, 0xffc3d4, 0xfff6ec,
                "00330030","03443343","03444443","02344332","00233321","00023210","00001100","00000000");
            Paint(2, 0x8f3222, 0xe94a1f, 0xff9326, 0xffd662,
                "00004000","04034300","03434304","02333231","41322310","02321210","00012000","00100000");
            Paint(3, 0x835425, 0xba8123, 0xe8b74a, 0xffdc78,
                "00300000","00300004","00300030","00200300","00203000","00220000","00100000","00100000");
            Paint(4, 0x31712d, 0x6cac28, 0xbadc37, 0xedf88b,
                "00000040","00000430","00004310","00043200","00332000","00310000","02100000","01000000");
            Paint(5, 0x28623b, 0x46944a, 0x96d951, 0xdafe8a,
                "00000004","00000430","00004320","00043200","00322000","03210000","02000000","10000000");
            leafSheet.Apply(false, true);

            leafPoints = new Vector3[leaves.Count * 4];
            leafColors = new Color32[leafPoints.Length];
            var uv = new Vector2[leafPoints.Length];
            var faces = new int[leaves.Count * 6];
            var canopy = new Bounds(leaves[0].foot, Vector3.zero);
            for (int i = 0; i < leaves.Count; i++)
            {
                Leaf leaf = leaves[i];
                canopy.Encapsulate(leaf.foot);
                canopy.Encapsulate(leaf.foot + new Vector3(leaf.branch.x, leaf.branch.y, -leaf.branch.y*DepthPerHeight));
                int v = i*4, j = i*6;
                float u = leaf.kind * 8;
                uv[v]   = new Vector2((u+.1f)/48, .01f);
                uv[v+1] = new Vector2((u+.1f)/48, .99f);
                uv[v+2] = new Vector2((u+7.9f)/48, .99f);
                uv[v+3] = new Vector2((u+7.9f)/48, .01f);
                faces[j] = faces[j+3] = v;
                faces[j+1] = v+1;
                faces[j+2] = faces[j+4] = v+2;
                faces[j+5] = v+3;
            }
            leafMesh = new Mesh {name = "Lá rơi", hideFlags = HideFlags.DontSave};
            leafMesh.MarkDynamic();
            leafMesh.vertices = leafPoints;
            leafMesh.uv = uv;
            leafMesh.triangles = faces;
            // The initial quads are collapsed. Include every branch and the
            // maximum drift so culling works away from the map origin, too.
            canopy.Expand(new Vector3(7f, 1.2f, 2.6f));
            leafMesh.bounds = canopy;
            var obj = new GameObject("Lá rơi trong gió");
            obj.transform.SetParent(transform, false);
            obj.AddComponent<MeshFilter>().sharedMesh = leafMesh;
            leafRenderer = obj.AddComponent<MeshRenderer>();
            leafRenderer.sortingOrder = -989;
            leafRenderer.sharedMaterial = Surface(leafSheet, true);
            leafRenderer.sharedMaterial.SetFloat("_Foliage", 3);
        }

        private void UpdateLeaves()
        {
            if (!leafRenderer) return;
            bool visible = animate && fallingLeaves && swayAmount > 0;
            if (leafRenderer.enabled != visible) leafRenderer.enabled = visible;
            if (!visible) return;

            float now = Time.time;
            float wind = Mathf.Sqrt(swayAmount / .06f);
            for (int i = 0; i < leaves.Count; i++)
            {
                Leaf leaf = leaves[i];
                int v = i * 4;
                float age = Mathf.Repeat(now + leaf.offset, leaf.period);
                if (age >= leaf.duration + .85f)
                {
                    leafPoints[v+1] = leafPoints[v+2] = leafPoints[v+3] = leafPoints[v];
                    continue;
                }

                float u = Mathf.Min(age / leaf.duration, 1);
                float fall = u * u * (3 - 2*u);
                float roll = leaf.phase + 9.2f * u;
                float wave = Mathf.Sin(roll);
                // Sample the same wind phase at release. Each pass has a
                // different drift, but the landing point stays still during fade.
                float gust = Mathf.Sin((now - age)*1.28f - leaf.foot.x*.165f - leaf.foot.y*.082f);
                float drift = (.39f + .79f*gust) * fall + .44f * wave * Mathf.Sin(Mathf.PI*u);
                float forward = .12f + .12f * (1 + Mathf.Cos(leaf.phase));
                float rise = (leaf.branch.y + forward) * (1-fall);
                var center = leaf.foot + new Vector3(leaf.branch.x + drift*wind, rise-forward,
                    -.29f - forward * CosElevation/SinElevation - rise*DepthPerHeight);

                float rest = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.87f, 1, u));
                float angle = (1-rest) * (.82f * wave + leaf.phase*.4f - 1.2f) - rest*.42f;
                float squeeze = Mathf.Lerp(.31f + .69f * Mathf.Abs(Mathf.Cos(roll*1.32f)), .37f, rest);
                var right = leaf.radius * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                var up = squeeze * new Vector3(-right.y, right.x, 0);
                leafPoints[v] = center - right - up;
                leafPoints[v+1] = center - right + up;
                leafPoints[v+2] = center + right + up;
                leafPoints[v+3] = center + right - up;

                float alpha = Mathf.Clamp01(age/.25f) * Mathf.Clamp01((leaf.duration + .85f-age)/.64f);
                alpha *= 1 - WorldLook.FadeFor(leaf.tree) * seeThrough;
                leafColors[v] = leafColors[v+1] = leafColors[v+2] = leafColors[v+3] =
                    new Color32(255, 255, 255, (byte)(alpha*255));
            }
            leafMesh.SetVertices(leafPoints, 0, leafPoints.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            leafMesh.colors32 = leafColors;
        }
    }
}
