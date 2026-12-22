using System.IO;
using UnityEditor;
using UnityEngine;

namespace PhamNhanVanDao.EditorTools
{
    /// <summary>
    /// Kiểu nhập cho ảnh nền Thanh Huyền Tông (Tools/Blender/tong_mon.py, chép vào Assets/Art/TongMon): ảnh độ sâu (D_) và
    /// số hiệu vật che (O_) 16 bit giữ nguyên R16 tuyến tính, không mipmap, lấy mẫu từng điểm (không được trộn giá trị);
    /// ảnh màu, ảnh sau vật che và đèn đêm nén, có mipmap để đẩy camera xa vẫn mịn; mặt nạ chuyển động (M_: nước, thác,
    /// lá) tuyến tính, nén, không mipmap; bản đồ nhìn từ trên xuống cho phím M. Ô nền các vùng của thế giới mở
    /// (Tools/Blender/the_gioi.py, chép vào Assets/Art/TheGioi/&lt;vùng&gt;/Tiles) nhập y như vậy.
    /// </summary>
    internal sealed class TongMonImport : AssetPostprocessor
    {
        internal const string Folder = "Assets/Art/TongMon/";
        internal const string WorldFolder = "Assets/Art/TheGioi/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder, System.StringComparison.Ordinal) &&
                !assetPath.StartsWith(WorldFolder, System.StringComparison.Ordinal))
                return;
            var importer = (TextureImporter)assetImporter;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.maxTextureSize = 2048;
            if (name.StartsWith("D_") || name.StartsWith("O_"))
            {
                importer.sRGBTexture = false;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                foreach (string platform in new[] { "Standalone", "Android", "iPhone", "WebGL" })
                    importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                    {
                        name = platform, overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.R16,
                    });
            }
            else if (name.StartsWith("A_") || name.StartsWith("B_") || name.StartsWith("L_"))
            {
                importer.sRGBTexture = true;
                importer.mipmapEnabled = true;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 2;
                // ảnh màu chính nén chất lượng cao (BC7); hai lớp phụ nén thường (DXT1) cho nhẹ bộ nhớ
                importer.textureCompression = name.StartsWith("A_")
                    ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
            }
            else if (name.StartsWith("M_"))
            {
                // mặt nạ: giá trị, không phải màu; nén DXT1 đủ (shader chỉ cần vùng mờ dần)
                importer.sRGBTexture = false;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Compressed;
            }
            else if (name == "TongMon_Map")
            {
                importer.sRGBTexture = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.maxTextureSize = 1024;
            }
            else if (name == "TheGioi_Map")
            {
                // bản đồ M của thế giới: thu nhỏ trên bản đồ lớn, phóng to ở bản đồ góc, nên giữ mipmap
                importer.sRGBTexture = true;
                importer.mipmapEnabled = true;
                importer.filterMode = FilterMode.Trilinear;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
            }
        }
    }
}
