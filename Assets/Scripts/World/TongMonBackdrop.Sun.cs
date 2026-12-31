using UnityEngine;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Phần nắng theo giờ của nền: cho <see cref="WorldSun"/> biết các ô của vùng nằm đâu, ô nào có lớp ánh sáng (ảnh G_,
    /// N_), và gói sẵn ảnh của từng ô để dò bóng. Tông môn không có phần này.
    /// </summary>
    public sealed partial class TongMonBackdrop
    {
        private MaterialPropertyBlock[] sunBlocks;

        private string regionId;

        /// <summary>Mã vùng, theo tên scene chứa nền này ("Vung_" và mã).</summary>
        internal string RegionId => regionId ??= gameObject.scene.name.Replace("Vung_", string.Empty);

        /// <summary>Số ô tham gia dò bóng: mọi ô của một vùng ngoài thế giới, 0 ở tông môn.</summary>
        internal int SunTiles => IsRegion ? tiles.Length : 0;

        /// <summary>Vùng màn hình (u, v) của một ô.</summary>
        internal Rect SunArea(int index) => tiles[index].area;

        /// <summary>Ô này có lớp ánh sáng theo giờ không.</summary>
        internal bool HasSun(int index) => tiles[index].plain != null && tiles[index].facing != null;

        /// <summary>Ảnh và số liệu của một ô cho lượt gom độ sâu và lượt lấy màu để nước soi (shader Sun Shadow, lượt Cảnh, Màu).</summary>
        internal MaterialPropertyBlock SunBlock(int index)
        {
            sunBlocks ??= new MaterialPropertyBlock[tiles.Length];
            if (sunBlocks[index] != null)
                return sunBlocks[index];
            Tile tile = tiles[index];
            var block = new MaterialPropertyBlock();
            block.SetTexture("_DepthTex", tile.depth);
            block.SetTexture("_FacingTex", HasSun(index) ? tile.facing : Texture2D.blackTexture);
            block.SetTexture("_MotionTex", tile.motion != null ? tile.motion : Texture2D.blackTexture);
            // mặt nước soi (WorldSun.Mirror.cs) lấy màu của cảnh ở hai ảnh này
            block.SetTexture("_PlainTex", HasSun(index) ? tile.plain : Texture2D.blackTexture);
            block.SetTexture("_LampTex", tile.lamps != null ? tile.lamps : Texture2D.blackTexture);
            block.SetVector("_Area", new Vector4(tile.area.x, tile.area.y, tile.area.width, tile.area.height));
            block.SetVector("_SunTile", new Vector4(depthHalf, HasSun(index) ? 1f : 0f, 0f, 0f));
            return sunBlocks[index] = block;
        }

        private void SetSunLayers(Material material, int index)
        {
            if (!IsRegion || !HasSun(index))
                return;
            material.SetTexture("_PlainTex", tiles[index].plain);
            material.SetTexture("_FacingTex", tiles[index].facing);
            material.EnableKeyword("SUN_LIGHT");
            material.SetFloat("_RealLamps", nightLamps.Length > 0 ? 1f : 0f);
        }
    }
}
