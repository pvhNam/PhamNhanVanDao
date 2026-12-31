using System.IO;
using UnityEditor;
using UnityEngine;

namespace PhamNhanVanDao.EditorTools
{
    /// <summary>
    /// Kiểu nhập cho ảnh nền Thanh Huyền Tông (Tools/Blender/tong_mon.py, chép vào Assets/Art/TongMon): ảnh độ sâu (D_) và
    /// số hiệu vật che (O_) 16 bit giữ nguyên R16 tuyến tính, không mipmap, lấy mẫu từng điểm (không được trộn giá trị);
    /// ảnh màu, ảnh sau vật che và đèn đêm nén, có mipmap để đẩy camera xa vẫn mịn; mặt nạ chuyển động (M_: nước, thác,
    /// lá) tuyến tính, nén, không mipmap; bản đồ nhìn từ trên xuống cho phím M. Ô nền các vùng của thế giới mở là tranh
    /// pixel (Tools/Blender/pixel_canh.py, chép vào Assets/Art/TheGioi/&lt;vùng&gt;/Tiles): D_, O_ nhập như trên, các lớp còn
    /// lại giữ nguyên từng điểm, không nén, không mipmap (nén làm lem màu, mã chuyển động trong M_ thì sai hẳn). Lớp ánh sáng G_ (màu không
    /// bóng nắng), N_ (hướng mặt, số liệu) của Tools/Blender/pixel_sang.py cũng vậy, vùng nào làm rồi mới có. Lớp E_ (độ sâu của
    /// bậc đá, đá, đài trận nằm sau vật che) nhập như D_, chỉ vài ô có.
    /// </summary>
    internal sealed class TongMonImport : AssetPostprocessor
    {
        internal const string Folder = "Assets/Art/TongMon/";
        internal const string WorldFolder = "Assets/Art/TheGioi/";

        /// <summary>Ảnh màu, đèn, mã chuyển động, lớp ánh sáng (G_, N_) của một ô nền pixel ngoài thế giới mở.</summary>
        internal static bool IsPixelTile(string path)
        {
            if (!path.StartsWith(WorldFolder, System.StringComparison.Ordinal))
                return false;
            string name = Path.GetFileName(path);
            return name.StartsWith("A_") || name.StartsWith("B_") || name.StartsWith("L_") || name.StartsWith("M_") ||
                   name.StartsWith("G_") || name.StartsWith("N_");
        }

        /// <summary>Ảnh pixel ghi số liệu chứ không ghi màu (M_ chuyển động, N_ hướng mặt): nhập tuyến tính.</summary>
        internal static bool IsPixelData(string path)
        {
            string name = Path.GetFileName(path);
            return name.StartsWith("M_") || name.StartsWith("N_");
        }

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
            if (name.StartsWith("D_") || name.StartsWith("O_") || name.StartsWith("E_"))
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
            else if (IsPixelTile(assetPath))
            {
                importer.sRGBTexture = !IsPixelData(assetPath);
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Point;
                importer.anisoLevel = 1;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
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
                // bản đồ M của thế giới: tranh pixel, một điểm vẽ bằng một điểm màn hình ở 1080p (ban_do_pixel.py)
                importer.sRGBTexture = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
            }
        }
    }
}
