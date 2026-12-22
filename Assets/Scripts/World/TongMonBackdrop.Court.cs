using UnityEngine;

namespace PhamNhanVanDao.World
{
    public sealed partial class TongMonBackdrop
    {
        // In plan metres. Matches the projection and staircase profiles in Tools/SectPaving.mjs.
        private static readonly Vector2 DaisCenter = new(-16.5f, 3.50f);
        private const float HalfLength = 4.40f, SideLanding = 2.25f - 3.50f;
        private const float SouthRun = 1.20f, NorthRun = 1.74f;
        private const float DaisGround = 7.24f, DaisRise = .64f;
        private Texture2D routes, dais;
        private Tile pavingSource;
        private Vector4 pavingUV;
        private Transform railings;
        internal bool IsRailing(Collider2D obstacle) => railings && obstacle.transform == railings;

        internal float CourtFocus(Vector2 feet)
        {
            if (!dais) return 0;
            var delta = feet - DaisCenter;
            return Mathf.SmoothStep(1, 0, Mathf.InverseLerp(3, 6, delta.magnitude));
        }

        private void PrepareCourtyard()
        {
            const string folder = "SkillTrial/PixelFX/";
            routes = Resources.Load<Texture2D>(folder + "SectRoutes");
            dais = Resources.Load<Texture2D>(folder + "InnerDais");

            // The unobstructed Inner Gate road in the Blender B pass. Reuse the
            // scene texture itself, without copying pixels or importing a second set.
            Vector2 origin = TongMonView.ToView(Vector2.zero, DaisGround);
            pavingSource = System.Array.Find(tiles, t => t != null && t.behind && t.area.Contains(origin));
            if (pavingSource != null)
            {
                Rect area = pavingSource.area;
                pavingUV = new Vector4((origin.x-area.x)/area.width, (origin.y-area.y)/area.height,
                                       1f/area.width, .5f/area.height);
            }
            if (!dais || !routes || pavingSource == null)
            {
                Debug.LogError("Thiếu mặt sân hoặc gạch đường Thanh Huyền Tông.", this);
                return;
            }

            // Four separate rails leave the front, rear and two side flights open.
            // Use the same collision group and take-off grid as the existing low walls.
            railings = new GameObject(CollisionName).transform;
            railings.SetParent(transform, false);
            railings.position = DaisCenter;
            foreach (int sx in new[] { -1, 1 })
            foreach (int sy in new[] { -1, 1 })
            {
                var edge = railings.gameObject.AddComponent<EdgeCollider2D>();
                edge.edgeRadius = .055f;
                edge.points = new Vector2[] {
                    new(sx * 1.30f, sy * (HalfLength - .09f)), new(sx * 4.24f, sy * (HalfLength - .09f)),
                    new(sx * 5.72f, sy * (HalfLength - 1.56f)), new(sx * 5.72f, SideLanding + sy * 1.12f)
                };
                if (wallCells == null || gridCell <= 0) continue;
                var points = edge.points;
                for (int i = 1; i < points.Length; i++)
                {
                    int count = Mathf.CeilToInt(Vector2.Distance(points[i - 1], points[i]) * 2 / gridCell);
                    for (int k = 0; k <= count; k++)
                    {
                        Vector2 p = DaisCenter + Vector2.Lerp(points[i - 1], points[i], (float)k / count);
                        Vector2Int cell = Vector2Int.FloorToInt((p - gridOrigin) / gridCell);
                        if (cell.x < 0 || cell.y < 0 || cell.x >= gridSize.x || cell.y >= gridSize.y) continue;
                        int at = cell.y * gridSize.x + cell.x;
                        if (wallCells[at] == 0)
                            wallCells[at] = (byte)(1 + Mathf.RoundToInt((DaisGround + DaisRise) * 10));
                    }
                }
            }
        }

        private void SetPaving(Material tile)
        {
            if (IsRegion) return;   // sân Nội Môn chỉ có ở tông môn
            if (pavingSource != null && routes)
            {
                tile.SetTexture("_SectRoutes", routes);
                tile.SetTexture("_PavingSource", pavingSource.behind);
                tile.SetVector("_PavingUV", pavingUV);
            }
            tile.SetTexture("_InnerDais", dais);
            var center = TongMonView.ToView(DaisCenter, DaisGround);
            tile.SetVector("_CourtRect", new Vector4(center.x, center.y, 1f/17f, 1f/12f));
        }

        private float PlatformLift(Vector2 feet)
        {
            if (!dais) return 0;
            var delta = feet - DaisCenter;
            float x = Mathf.Abs(delta.x), y = Mathf.Abs(delta.y);
            if (x <= 5.83f && y <= HalfLength && x+y <= 5.83f + HalfLength - 1.52f) return DaisRise;
            float run = delta.y < 0 ? SouthRun : NorthRun;
            if (x <= 1.33f) return DaisRise * Mathf.Clamp01((HalfLength + run - y) / run);
            if (Mathf.Abs(delta.y-SideLanding) <= 1.02f) return DaisRise * Mathf.Clamp01((7.6f - x) / 1.77f);
            return 0;
        }
    }
}
