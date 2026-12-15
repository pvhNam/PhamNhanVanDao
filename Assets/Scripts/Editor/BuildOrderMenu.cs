using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PhamNhanVanDao.EditorTools
{
    /// <summary>
    /// Menu Tools → Phàm Nhân Vấn Đạo → Đưa Thanh Huyền Tông lên đầu bản build: bản build mở vào tông môn thay vì sân
    /// thử <c>Prototype</c>. Dùng menu thay cho sửa tay <c>EditorBuildSettings.asset</c> khi Unity đang mở.
    /// </summary>
    internal static class BuildOrderMenu
    {
        private const string SectScene = "Assets/Scenes/ThanhHuyenTong.unity";

        [MenuItem("Tools/Phàm Nhân Vấn Đạo/Đưa Thanh Huyền Tông lên đầu bản build")]
        private static void SectFirst()
        {
            var scenes = EditorBuildSettings.scenes.Where(scene => scene.path != SectScene).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(SectScene, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Bản build] Thứ tự scene: " + string.Join(", ", scenes.Select((scene, i) =>
                $"{i}. {Path.GetFileNameWithoutExtension(scene.path)}" + (scene.enabled ? "" : " (tắt)"))));
        }
    }
}
