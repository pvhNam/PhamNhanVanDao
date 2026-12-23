using System.Collections.Generic;
using PhamNhanVanDao.Core;
using UnityEngine;

namespace PhamNhanVanDao.World
{
    public sealed partial class TongMonBackdrop
    {
        [SerializeField] private Texture2D villageSheet;
        private readonly List<Sprite> villagePieces = new();
        private readonly Vector4[] doorsteps = new Vector4[75];
        private bool VillageReady => villageSheet && villageSheet.width == 1024 && villageSheet.height == 1984
            && villageSheet.isReadable && FrontsReady;
        internal Texture2D GardenArt => VillageReady ? villageSheet : null;
        private readonly float[] gardenRows = new float[HerbGarden.Plots];
        private readonly Sprite[] fireFrames = new Sprite[14];
        private Sprite coldStove;
        private SpriteRenderer stoveRenderer;

        internal void ShowGarden(HerbGarden garden, long now)
        {
            bool changed = false;
            for (int i=0; i<gardenRows.Length; i++)
            {
                int offset = garden.Stage(i,now) switch
                {
                    HerbGarden.Crop.Empty => 640,
                    HerbGarden.Crop.Sprout => 960,
                    HerbGarden.Crop.Leaf => 1280,
                    _ => 0
                };
                if (gardenRows[i] == offset) continue;
                gardenRows[i] = offset;
                changed = true;
            }
            if (changed)
                foreach (var mat in materials) mat.SetFloatArray("_GardenRows",gardenRows);
            if (stoveRenderer)
            {
                var art = garden.Brewing ? fireFrames[(now/80)%fireFrames.Length] : coldStove;
                if (stoveRenderer.sprite != art) stoveRenderer.sprite = art;
            }
        }

        public void ConfigureVillage(Texture2D sheet) => villageSheet = sheet;

        // Same origin as the pixel facade, but a floor decal retains the
        // original depth of each riser. Rows correspond to porch() in SectVillage.
        private void RegisterDoorstep(Front part, int id, float x, float v)
        {
            int row = part switch
            {
                Front.Sanctuary => 448,
                Front.Inner or Front.Outer or Front.Heir => 500,
                Front.Study => 522,
                Front.Dojo => 555,
                Front.Workshop or Front.BellTower => 578,
                Front.Library => 603,
                _ => 0
            };
            if (row == 0) return;
            float scale = id == 14 ? .66f : id == 23 ? .8f : id == 62 ? .885f : 1;
            doorsteps[id] = new Vector4(x, v, row, 24f / scale);
        }

        // These wooden fences share 8 m IDs with parts of the ramparts. Only clear
        // the pen silhouettes, never the entire wall cell. See TongMonVillage.hlsl.
        private bool IsPenCell(int i)
        {
            float x = coverOrigin.x + (i % coverSize.x + .5f) / coverPpu;
            float y = coverOrigin.y + (i / coverSize.x + .5f) / coverPpu;
            return (x > 44.25f && x < 52.75f && y > -30 && y < -25.75f)
                || (x > -66.75f && x < -62.25f && y > -25 && y < -20);
        }

        // Sprite coordinates in Tools/SectVillage.mjs start in the upper left.
        private Sprite VillagePiece(string title, int x, int y, int w, int h)
        {
            var rect = new Rect(x, villageSheet.height - y - h, w, h);
            var piece = Sprite.Create(villageSheet, rect, new Vector2(.5f, 0), 24, 0, SpriteMeshType.FullRect);
            piece.name = "LinhDienPixel/" + title;
            villagePieces.Add(piece);
            return piece;
        }

        private void PrepareVillage()
        {
            // ID numbers are the original Blender cover pass in placement order.
            // Retain the IDs for fade, with a new silhouette for each sprite.
            var shelf = VillagePiece("Kệ thuốc", 28, 345, 72, 97);
            var jars = VillagePiece("Bình ngọc", 158, 370, 68, 71);
            var tea = VillagePiece("Bàn trà", 280, 372, 80, 64);
            var hay = VillagePiece("Đống rơm", 422, 386, 52, 56);
            var logs = VillagePiece("Bó củi", 543, 402, 66, 40);
            var rock = VillagePiece("Đá rêu", 684, 420, 40, 21);
            var lantern = VillagePiece("Đèn lồng", 817, 374, 30, 68);
            var banner = VillagePiece("Cờ võ đường", 940, 332, 40, 110);
            coldStove = VillagePiece("Đỉnh luyện đan", 15, 465, 130, 166);
            for (int i=0; i<fireFrames.Length; ++i)
                fireFrames[i] = VillagePiece($"Đan hỏa {i+1:00}",7+(i%7)*144,1617+(i/7)*192,130,166);
            var desk = VillagePiece("Bàn bút", 178, 524, 128, 44);

            void Veranda(int id, float front)
            {
                Vector4 entry = doorsteps[id];
                // The old brushes, bamboo and lattice were all baked into
                // the same study ID. Keep the walkable plinth below the door.
                trims[id] = new Vector4(entry.y, 0, -1, 0);
                PlaceArt(desk.name, desk, id, entry.x, entry.y-10/entry.w, front,
                    128/entry.w, 44/entry.w);
                if (!plants[40]) return;
                for (int s = -1; s <= 1; s += 2)
                    PlaceArt("Trúc thư phòng", plants[s<0 ? 40 : 42], id, entry.x+s*78/entry.w,
                        entry.y+11/entry.w, front+2.9f, 52/entry.w, 78/entry.w, s>0);
            }
            Veranda(24, 45.66f);
            Veranda(48, 15.86f);
            Veranda(62, -29.62f);

            Transform Put(Sprite sprite, int id, float x, float y, float level, float foot, float width, float height)
            {
                // A negative window width denotes a complete prop replacement.
                if (id < trims.Length) trims[id] = new Vector4(-depthHalf, 0, -1, 0);
                float front = y - foot;
                float v = Mathf.Round((front * SinElevation + level * CosElevation) * 24) / 24f;
                var placed = PlaceArt(sprite.name, sprite, id, x, v, front, width, height);
                GroundShadow(new Vector2(x, y), width * 1.28f);
                return placed;
            }

            stoveRenderer = Put(coldStove, 15, -17.5f, 30, 11.6f, 2, 4.66f, 5.92f).GetComponent<SpriteRenderer>();
            Put(shelf, 16, -23.6f, 30.5f, 11.6f, .86f, 1.55f, 2.05f);
            Put(shelf, 17, -23.6f, 26, 11.6f, .86f, 1.55f, 2.05f);
            Put(shelf, 75, -45.5f, -29.5f, 3.2f, .42f, 2.36f, 3.09f);
            Put(shelf, 84, 13, -44, 0, .42f, 2.16f, 2.83f);
            Put(jars, 18, -13, 34, 11.6f, .49f, 2.12f, 2.21f);
            Put(jars, 47, 20.5f, -4, 7.2f, .49f, 2.12f, 2.21f);
            Put(jars, 76, 46, -29.5f, 3.2f, .49f, 1.95f, 2.04f);
            Put(tea, 27, -43, 30.5f, 13.6f, 1.32f, 3.5f, 2.8f);
            Put(tea, 49, 37.5f, 10, 7.2f, 1.32f, 3.5f, 2.8f);
            Put(banner, 40, -24, 9.6f, 7.2f, .2f, 1.42f, 3.9f);
            Put(banner, 41, -9, 9.6f, 7.2f, .2f, 1.42f, 3.9f);
            Put(rock, 65530, 9.5f, -4, 7.2f, .4f, 1.5f, .79f);

            Vector2[] stacks = { new(-51.5f,-48), new(-38.5f,-48.5f), new(-25.5f,-47.5f),
                new(26.5f,-48), new(39,-49.5f), new(63,-38.5f) };
            for (int i = 0; i < stacks.Length; i++)
            {
                float width = 1.91f + .16f * (i % 3);
                Put(hay, 105+i, stacks[i].x, stacks[i].y, 0, .37f, width, width * 1.08f);
            }
            Vector2[] piles = { new(-63,-38.5f), new(-15.75f,-40.3f), new(14,-38.5f), new(64,-48) };
            for (int i = 0; i < piles.Length; i++)
                Put(logs, 111+i, piles[i].x, piles[i].y, 0, .7f, 2.08f, 1.26f);

            void Lamp(int id, float x, float y, float level)
            {
                Put(fronts[(int)Front.Lamp], id, x, y, level, .35f, 1.16f, 1.78f);
            }
            Lamp(28, -36.5f, 29.5f, 13.6f);
            Lamp(29, -55.5f, 30, 13.6f);
            Lamp(33, 37, 29.5f, 13.6f);
            Lamp(34, 53, 29.5f, 13.6f);
            Lamp(45, -31.5f, 5.5f, 7.2f);
            for (int side = 0; side < 2; side++)
            {
                int s = side == 0 ? 1 : -1;
                Lamp(19+side, -s*12, 17.8f, 11.6f);
                Lamp(21+side, -s*24, 40, 11.6f);
                Lamp(50+side, s*6, -5.5f, 7.2f);
                Lamp(52+side, s*6, 6.5f, 7.2f);
                Lamp(63+side, s*6, -33, 3.2f);
                Lamp(65+side, s*6, -24, 3.2f);
                Lamp(67+side, s*6, -16.5f, 3.2f);
                Put(lantern, 77+side, s*5.2f, -58, 0, .2f, 1.04f, 2.32f);
                Put(lantern, 79+side, s*5.2f, -50, 0, .2f, 1.04f, 2.32f);
                Put(lantern, 81+side, s*5.2f, -43.5f, 0, .2f, 1.04f, 2.32f);
            }

            var rail = VillagePiece("Rào ngang", 296, 485, 48, 25);
            var end = VillagePiece("Rào dọc", 377, 461, 14, 49);
            void Pen(int id, float x, float y, int width, float length)
            {
                for (int side = 0; side < 2; side++)
                {
                    float fy = y + side*length;
                    for (int i = 1; i < width; i += 2)
                        PlaceArt(rail.name, rail, id+side, x+i, fy*.5f, fy-.13f, 2, 25/24f);
                    int count = Mathf.RoundToInt(length/2);
                    float step = length/count;
                    for (int k = 0; k < count; ++k)
                    {
                        float from = y + k*step;
                        PlaceArt(end.name, end, id+2+side, x+side*width, from*.5f,
                            from-.14f, 14/24f, 25/24f+step*.5f);
                    }
                }
            }
            Pen(65510, 44.5f, -59.5f, 8, 6);
            Pen(65514, -66.5f, -49.5f, 4, 7.5f);
        }
    }
}
