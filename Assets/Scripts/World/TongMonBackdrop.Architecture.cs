using System.Collections.Generic;
using UnityEngine;

namespace PhamNhanVanDao.World
{
    public sealed partial class TongMonBackdrop
    {
        [Header("Kiến trúc Thanh Huyền Tông")]
        [SerializeField] private Shader architectureShader;
        [SerializeField] private Sprite gateArt, roofArt, strawArt, lionArt, incenseArt;
        [SerializeField] private Sprite wallSheet;
        [SerializeField] private Texture2D pagodaSheet;
        private readonly Sprite[] pagodas = new Sprite[3];

        // Keyed by the building IDs in the O pass of the shipped Blender tiles.
        // x is the bottom of the roof in projected coordinates. The remaining
        // fields protect the upper storey's windows and balcony between eaves.
        private readonly Vector4[] trims = new Vector4[128];
        private readonly List<(SpriteRenderer image, int id)> facades = new();
        // Never share a sprite material across sheets. Camera culling and fading
        // can change the order of batches while the player is moving.
        private readonly Dictionary<(Texture2D sheet, bool faded), Material> artMaterials = new();
        private Sprite tiledArt, sanctuaryArt, skirtArt;

        private const int RoofBand = 144, BeamPivot = 18;

        private Sprite RoofSlice(int row, string label)
        {
            Rect rect = roofArt.rect;
            rect.y = rect.yMax - (row + 1) * RoofBand;
            rect.height = RoofBand;
            var part = Sprite.Create(roofArt.texture, rect, new Vector2(.5f, (float)BeamPivot / RoofBand),
                roofArt.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            part.name = label;
            return part;
        }

        // Each band in ThanNhaPixel is centred horizontally. Trim the transparent
        // margins once, keeping the intended scale independent of the atlas size.
        private enum Front
        {
            Sanctuary, Inscription, Library, Balcony, Workshop, JadeBalcony,
            Dojo, Study, Outer, Inner, Heir, Thatch, Shutters, Tea, Lamp, Porch, Rail,
            WallTiles, WallSpine, WallPeak, Terrace, Handrail, Newel, Bridge,
            Masonry, GardenWall, Pier, Lintel, GatePier, BellTower, SideGate
        }

        private readonly Sprite[] fronts = new Sprite[(int)Front.SideGate + 1];
        private bool FrontsReady => fronts[(int)Front.Sanctuary] != null;
        // Keep the original art as a fallback for a partially imported scene.
        private bool FullPixelMap => VillageReady && lastPlant > 0 && pagodas[2] && shoreSheet
            && crossingSheet && cliffSheet && terrain && routes && dais;

        private void SliceFronts()
        {
            const int bandHeight = 64;
            Texture2D sheet = wallSheet.texture;
            if (!sheet.isReadable || sheet.height != bandHeight * fronts.Length)
            {
                Debug.LogWarning("Kiểm tra kích thước và Read/Write của ThanNhaPixel.", this);
                return;
            }
            Color32[] pixels = sheet.GetPixels32();
            for (int i = 0; i < fronts.Length; i++)
            {
                int first = sheet.height - bandHeight * (i+1);
                int left = sheet.width, bottom = sheet.height, top = -1;
                for (int y = first; y < first + bandHeight; y++)
                for (int x = 0; x < sheet.width; x++)
                {
                    if (pixels[y * sheet.width + x].a == 0) continue;
                    left = Mathf.Min(left, x);
                    bottom = Mathf.Min(bottom, y);
                    top = Mathf.Max(top, y);
                }
                Rect region = new(left, bottom, sheet.width - left * 2, top - bottom + 1);
                fronts[i] = Sprite.Create(sheet, region, new Vector2(.5f, 0), wallSheet.pixelsPerUnit,
                    0, SpriteMeshType.FullRect);
                fronts[i].name = $"ThanNhaPixel/{(Front)i}";
            }
        }

        private void Frontage(Front type, int id, float x, float bottom, float top, float front, float width)
        {
            if (!FrontsReady) return;
            RegisterDoorstep(type, id, x, bottom);
            PlaceArt(type == Front.Lamp ? "Đèn đá" : "Mặt tiền " + type,
                fronts[(int)type], id, x, bottom, front, width, top-bottom);
        }

        private bool HasWindows(Texture2D sheet) =>
            sheet == pagodaSheet || sheet == villageSheet || (wallSheet && sheet == wallSheet.texture);

        private Material Surface(Texture2D sheet, bool faded)
        {
            var key = (sheet, faded);
            if (artMaterials.TryGetValue(key, out var material)) return material;

            material = new Material(architectureShader)
            {
                name = sheet.name + (faded ? " (mờ)" : " (rõ)"),
                hideFlags = HideFlags.DontSave
            };
            // _MainTex is supplied per renderer by Unity. The sheet used for
            // these UVs must stay fixed even when a different sprite draws next.
            material.SetTexture("_ArtSheet", sheet);
            material.SetFloat("_UseArtSheet", 1);
            material.SetFloat("_WriteDepth", faded ? 0 : 1);
            material.SetFloat("_WindowMask", HasWindows(sheet) ? 1 : 0);
            material.SetFloat("_Foliage", sheet == treeSheet ? 1 : 0);
            artMaterials.Add(key, material);
            return material;
        }

        private void ReleaseFronts()
        {
            foreach (var item in villagePieces)
                if (item) Destroy(item);
            villagePieces.Clear();
            foreach (var span in wallSpans.Values)
                if (span) Destroy(span);
            foreach (var part in fronts)
                if (part) Destroy(part);
            foreach (var tower in pagodas)
                if (tower) Destroy(tower);
            foreach (var material in artMaterials.Values)
                if (material) Destroy(material);
            artMaterials.Clear();
        }

        public void ConfigureArchitecture(Shader surface, Sprite gate, Sprite roof, Sprite straw, Sprite lion,
            Sprite urn, Sprite walls, Texture2D towers)
        {
            architectureShader = surface;
            gateArt = gate;
            roofArt = roof;
            strawArt = straw;
            lionArt = lion;
            incenseArt = urn;
            wallSheet = walls;
            pagodaSheet = towers;
        }

        // The O pass groups each tower, its podium and its steps under a single ID.
        // Pin the bottom stair at the existing walk mesh. Use the door plane for
        // depth so the player can walk up to it and the tower fades from behind.
        private void PreparePagodas()
        {
            if (!pagodaSheet || !FrontsReady) return;
            if (!pagodaSheet.isReadable || pagodaSheet.width != 193 || pagodaSheet.height != 1024)
            {
                Debug.LogError("Kiểm tra kích thước và Read/Write của BaoThapPixel.", this);
                return;
            }

            void Tower(int id, string title, int bottom, int height, int density,
                float x, float y, float z, float scale, float baseWidth)
            {
                var rect = new Rect(0, bottom, pagodaSheet.width, height);
                var sprite = Sprite.Create(pagodaSheet, rect, new Vector2(.5f, 2f/height),
                    density, 0, SpriteMeshType.FullRect);
                sprite.name = "BaoThapPixel/" + title;
                pagodas[id-85] = sprite;
                float door = y - scale * baseWidth * .5f;
                float foot = (door - scale * 1.7f) * SinElevation + z * CosElevation;
                trims[id] = new Vector4(foot - .1f, 0, 0, 0);
                PlaceArt(title, sprite, id, x, foot, door, rect.width/density, rect.height/density);
            }
            Tower(85, "Tháp Truyền Thừa", 512, 512, 24, 45, 41, 13.64f, 1, 4.4f);
            Tower(86, "Tàng Thư Các", 160, 352, 24, 37.5f, -1.5f, 7.2f, .85f, 3.8f);
            Tower(87, "Thủy Tạ", 0, 160, 30, 27, -22.8f, 3.52f, .5f, 3);
        }

        private void PrepareArchitecture()
        {
            if (!architectureShader || !gateArt || !roofArt || !strawArt || !lionArt || !incenseArt || coverIds == null)
                return;

            if (wallSheet) SliceFronts();
            tiledArt = RoofSlice(0, "MaiNhaPixel");
            sanctuaryArt = RoofSlice(1, "MaiNhaPixel/ThanhDien");
            skirtArt = RoofSlice(2, "MaiNhaPixel/Hien");

            // Screen u,v and the y of the vertical plane through the eave, in metres.
            // Each roof inherits its building's fade ID. Do not erase the house beneath it.
            void Roof(int id, float x, float v, float front, float width, float height)
            {
                trims[id] = new Vector4(v + .045f, 0, 0, 0);
                PlaceArt("Mái ngói", tiledArt, id, x, v, front, width, height);
            }

            void Hall(int id, float x, float v, float front, float width, float upperV,
                float upperWidth, float upperHeight, float balcony)
            {
                trims[id] = new Vector4(v + .04f, x, FrontsReady ? 0f : upperWidth * .355f, upperV + .07f);
                PlaceArt("Tầng mái trên", id == 9 ? sanctuaryArt : tiledArt, id, x, upperV, front + .95f, upperWidth, upperHeight);
                // The apron touches the balcony at row 69. Its two tips rise freely alongside it.
                const float apronRise = (RoofBand - BeamPivot - 69f) / RoofBand;
                PlaceArt("Mái hiên", skirtArt, id, x, v, front, width, (balcony - v) / apronRise);
                var upper = id == 9 ? Front.Inscription :
                    id == 14 || id == 61 ? Front.Balcony : Front.JadeBalcony;
                Frontage(upper, id, x, balcony - .07f, upperV + .13f, front + 1.18f, upperWidth * .738f);
            }

            // Tam quan and its forecourt. The original six piers still define the three passages.
            trims[1] = new Vector4(-31.8f, 0, 0, 0);
            PlaceArt("Tam quan", gateArt, 1, 0, -31.52f, -63.66f, 18.5f, 12.52f);
            for (int s = -1; s <= 1; s += 2)
            {
                var basePoint = new Vector2(s * 8.98f, -64.12f);
                var position = TongMonView.ToView(basePoint, HeightAt(basePoint));
                // IDs above all baked objects, distinct so that only the nearer statue fades.
                int guardian = s < 0 ? 65533 : 65534;
                PlaceArt("Sư tử đá", lionArt, guardian, position.x, position.y, basePoint.y - .34f, 2.12f, 2.73f, s > 0);
                Plinth(basePoint);
                // The second pair have their own baked collision beside the sanctuary stairs.
                // Reuse both footprints and replace the poles in front with low stone lamps.
                int statue = s < 0 ? 10 : 11;
                trims[statue] = new Vector4(30.3f, 0, 0, 0);
                PlaceArt("Sư tử Thánh Điện", lionArt, statue, s * 6.2f, 30.65f, 40.27f, 2.43f, 3.13f, s > 0);
                GroundShadow(new Vector2(s * 6.2f, 40.8f), 4.1f);
                Frontage(Front.Rail, 9, 6.05f * s, 37.31f, 38.13f, 48.18f, 8.13f);
                int burner = s < 0 ? 12 : 13;
                trims[burner] = new Vector4(27.9f, 0, 0, 0);
                PlaceArt("Lư hương Thánh Điện", incenseArt, burner, s * 7.5f, 28.22f, 36.1f, 2.25f, 3.17f);
            }

            // Gatehouses on the inner axis keep their own lintels, lamps and narrower openings.
            Roof(2, 0, -11.3f, -36.1f, 10.35f, 4.33f);
            Roof(3, 0, 6.16f, -8.15f, 10.35f, 4.33f);
            Hall(9, 0, 40.43f, 47.9f, 24.38f, 43.91f, 20.05f, 6.03f, 42.34f);
            Hall(14, -18.5f, 29.4f, 35.72f, 8.2f, 31.09f, 6.42f, 2.62f, 30.18f);
            Hall(23, 18.5f, 27.8f, 30.95f, 10.24f, 29.91f, 7.96f, 3.2f, 28.87f);
            Hall(46, 15, 10.44f, 2.84f, 12.8f, 13.08f, 9.95f, 4f, 11.78f);
            Hall(61, 17.5f, -3.18f, -16.95f, 12.55f, -.77f, 9.82f, 3.95f, -1.98f);
            // Small porches in front of the two libraries.
            PlaceArt("Hiên cửa", tiledArt, 14, -18.5f, 29.05f, 35.02f, 2.48f, 1.23f);
            PlaceArt("Hiên cửa", tiledArt, 61, 17.5f, -3.89f, -17.92f, 3.8f, 1.88f);
            Roof(35, -16.5f, 13.55f, 10.12f, 13.28f, 4.43f);
            Roof(54, -22, -3.09f, -16.29f, 13.28f, 4.43f);
            Roof(24, -44, 36.85f, 45.73f, 7.52f, 3.88f);
            Roof(48, 40.5f, 16.45f, 15.93f, 7.52f, 3.88f);
            Roof(62, 15, -10.04f, -29.55f, 6.65f, 3.43f);
            Roof(83, -12, -21.27f, -46.2f, 5.48f, 2.93f);

            // Keep the original podiums, steps and rails in the depth pass.
            Frontage(Front.Sanctuary, 9, 0, 37.72f, 40.58f, 48.89f, 19.78f);
            Frontage(Front.Library, 14, -18.5f, 28.44f, 29.53f, 36.04f, 6.45f);
            Frontage(Front.Porch, 14, -18.5f, 28.09f, 29.14f, 35.35f, 1.8f);
            Frontage(Front.Library, 61, 17.5f, -4.86f, -3.06f, -16.25f, 9.89f);
            Frontage(Front.Porch, 61, 17.5f, -5.28f, -3.74f, -17.49f, 2.74f);
            Frontage(Front.BellTower, 23, 18.5f, 26.33f, 27.94f, 31.55f, 7.79f);
            Frontage(Front.Workshop, 46, 15, 8.44f, 10.61f, 3.61f, 9.74f);
            Frontage(Front.Dojo, 35, -16.5f, 11.92f, 13.68f, 10.71f, 10.76f);
            Frontage(Front.Dojo, 54, -22, -4.74f, -2.96f, -15.69f, 10.76f);
            Frontage(Front.Study, 24, -44, 35.31f, 36.97f, 46.42f, 4.71f);
            Frontage(Front.Study, 48, 40.5f, 14.86f, 16.58f, 16.63f, 4.71f);
            Frontage(Front.Study, 62, 15, -11.41f, -9.89f, -28.93f, 4.17f);
            Frontage(Front.Tea, 83, -12, -22.74f, -21.15f, -45.68f, 4.04f);

            void Residence(int id, float x, float y, float level)
            {
                float floor = y * .5f + level * CosElevation;
                Roof(id, x, floor + 1.15f, y - 2.4f, 8.18f, 4.17f);
                var style = id < 42 ? Front.Heir : id < 69 ? Front.Inner : Front.Outer;
                Frontage(style, id, x, floor - .56f, floor + 1.29f, y - 1.94f, 6.19f);
            }
            Residence(25, -51.5f, 38, 13.6f);
            Residence(26, -40, 36.5f, 13.6f);
            Residence(42, -43, 13.5f, 7.2f);
            Residence(43, -34.5f, 13.5f, 7.2f);
            Residence(44, -43.5f, 7, 7.2f);
            Residence(69, -55.5f, -16, 3.2f);
            Residence(70, -46.5f, -16, 3.2f);
            Residence(71, -53.5f, -26, 3.2f);
            Residence(72, 55.5f, -16, 3.2f);
            Residence(73, 46.5f, -16, 3.2f);
            Residence(74, 53.5f, -26, 3.2f);

            // The two mill cottages are in the crossings atlas with their wheels.
            void Hut(int id, float x, float v, float front, float width, float height, float wall)
            {
                // Set the bottom course just above the small front window.
                trims[id] = new Vector4(v + .06f, 0, 0, 0);
                PlaceArt("Mái rơm", strawArt, id, x, v + .29f, front, width, height - .29f);
                Frontage(id % 2 == 0 ? Front.Thatch : Front.Shutters, id, x,
                    v - 1.08f, v + .44f, front + .04f, wall + .39f);
            }
            Hut(96, -58, -22.93f, -48.36f, 8.03f, 4.67f, 6f);
            Hut(97, -45.5f, -21.56f, -45.75f, 7.17f, 4.36f, 5.2f);
            Hut(98, -32, -22.56f, -47.75f, 7.6f, 4.36f, 5.6f);
            Hut(99, -20, -21.13f, -45.1f, 6.55f, 4.06f, 4.6f);
            Hut(100, 20.5f, -21.43f, -45.55f, 6.98f, 4.22f, 5f);
            Hut(101, 33, -22.56f, -47.75f, 7.37f, 4.36f, 5.4f);
            Hut(102, -60, -28.11f, -58.94f, 5.48f, 4.15f, 3.6f);

            if (FrontsReady) PrepareRamparts();
            PreparePagodas();
            PrepareNature();
            if (VillageReady) PrepareVillage();
            StampArchitecture();
        }

        private Transform PlaceArt(string title, Sprite art, int id, float x, float v, float front,
            float width, float height, bool mirror = false)
        {
            var image = new GameObject($"{title} • {id}").AddComponent<SpriteRenderer>();
            image.transform.SetParent(transform, false);
            image.sprite = art;
            image.sharedMaterial = Surface(art.texture, false);
            image.sortingOrder = HasWindows(art.texture) ? -991 : -990;
            Vector3 point = new(x, v, (front - v * SinElevation) / CosElevation);
            TongMonView.Stand(image.transform, point, new Vector3(
                (mirror ? -width : width) / art.bounds.size.x, height / art.bounds.size.y, 1));
            facades.Add((image, id));
            return image.transform;
        }

        private void Plinth(Vector2 position)
        {
            var foot = new GameObject("Bệ sư tử đá").AddComponent<BoxCollider2D>();
            foot.transform.SetParent(transform, false);
            foot.transform.position = position;
            foot.size = new Vector2(1.86f, .82f);
            GroundShadow(position, 3.72f);
        }

        private void GroundShadow(Vector2 position, float width)
        {
            var shadow = new GameObject("Bóng bệ đá").AddComponent<SpriteRenderer>();
            shadow.transform.SetParent(transform, false);
            shadow.sprite = AmbienceSprites.SoftDot;
            shadow.sharedMaterial = Surface(shadow.sprite.texture, true);
            shadow.sortingOrder = -995;
            shadow.color = new Color(.025f, .017f, .042f, .74f);
            shadow.transform.position = TongMonView.ToView(position + new Vector2(.16f, .05f),
                HeightAt(position)) + Vector3.back * 1.15f;
            shadow.transform.localScale = new Vector3(width, width * .33f, 1);
        }

        // Replace the silhouette in the same low-resolution grid used by FindCovering.
        // In particular, walking through an open arch must not fade the entire gate.
        private void StampArchitecture()
        {
            bool village = VillageReady;
            bool pixel = FullPixelMap;
            for (int i = 0; i < coverIds.Length; ++i)
            {
                int id = coverIds[i];
                // Only the animated crossings still read the baked occluder IDs.
                // All other cover now comes from the opaque pixels of the sprites
                // below, including holes in the gates, roofs and wall ornaments.
                if (pixel)
                {
                    if (id is not (6 or 7 or 8 or 103 or 104)) coverIds[i] = 0;
                    continue;
                }
                if (ReplacedPlant(id) || (village && id >= 60000 && IsPenCell(i)))
                {
                    coverIds[i] = 0;
                    continue;
                }
                if (id >= trims.Length || trims[id].x == 0) continue;
                Vector4 cut = trims[id];
                float v = coverOrigin.y + (i / coverSize.x + .5f) / coverPpu;
                float u = coverOrigin.x + (i % coverSize.x + .5f) / coverPpu;
                if (v >= cut.x && (v >= cut.w || Mathf.Abs(u - cut.y) >= cut.z))
                    coverIds[i] = 0;
            }
            foreach (var (image, id) in facades)
            {
                Bounds b = image.bounds;
                Rect uv = image.sprite.rect;
                Texture2D tex = image.sprite.texture;
                Vector2Int start = Vector2Int.Max(Vector2Int.zero,
                    Vector2Int.FloorToInt(((Vector2)b.min - coverOrigin) * coverPpu));
                Vector2Int end = Vector2Int.Min(coverSize,
                    Vector2Int.CeilToInt(((Vector2)b.max - coverOrigin) * coverPpu));
                // X runs along the wall, Y either stands upright or follows
                // the stair slope. Undo that projection for the cover grid.
                Transform t = image.transform;
                Vector3 origin = t.position;
                Vector3 across = t.TransformVector(Vector3.right * image.sprite.bounds.size.x);
                Vector3 up = t.TransformVector(Vector3.up * image.sprite.bounds.size.y);
                float pivot = image.sprite.pivot.y / uv.height;
                for (int j = start.y; j < end.y; j++)
                {
                    float v = coverOrigin.y + (j + .5f) / coverPpu;
                    for (int k = start.x; k < end.x; k++)
                    {
                        int i = j * coverSize.x + k;
                        float u = (coverOrigin.x + (k + .5f) / coverPpu - origin.x) / across.x;
                        float h = (v - origin.y - u*across.y) / up.y;
                        if (u < -.5f || u >= .5f || h + pivot < 0 || h + pivot >= 1) continue;
                        float d = origin.z + u*across.z + h*up.z;
                        int depth = Mathf.RoundToInt((.5f + .5f * d / depthHalf) * 65535);
                        if (coverIds[i] != 0 && coverDepth[i] <= depth) continue;
                        int x = Mathf.FloorToInt(uv.x + (u + .5f) * uv.width);
                        int y = Mathf.FloorToInt(uv.y + (h + pivot) * uv.height);
                        if (tex.GetPixel(x, y).a < .25f) continue;
                        coverIds[i] = (ushort)id;
                        coverDepth[i] = (ushort)depth;
                    }
                }
            }
        }

        private void FadeArchitecture()
        {
            foreach (var (image, id) in facades)
            {
                float k = WorldLook.FadeFor(id);
                float alpha = 1 - k * seeThrough;
                if (Mathf.Approximately(image.color.a, alpha)) continue;
                var material = Surface(image.sprite.texture, k > .02f);
                if (image.sharedMaterial != material) image.sharedMaterial = material;
                image.color = new Color(1, 1, 1, alpha);
            }
        }
    }
}
