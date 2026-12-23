using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PhamNhanVanDao.EditorTools
{
    /// <summary>
    /// Menu Tools → Phàm Nhân Vấn Đạo → Sắp thứ tự scene bản build: màn chọn chế độ <c>ChonCheDo</c> (Offline / LAN)
    /// đứng đầu, Thanh Huyền Tông ngay sau, các scene khác giữ nguyên thứ tự. Không có <c>ChonCheDo</c> thì tông môn
    /// đứng đầu. Dùng menu thay cho sửa tay <c>EditorBuildSettings.asset</c> khi Unity đang mở.
    /// </summary>
    internal static class BuildOrderMenu
    {
        private const string ModeScene = "Assets/Scenes/ChonCheDo.unity";
        private const string SectScene = "Assets/Scenes/ThanhHuyenTong.unity";

        /// <summary>Đưa <c>ChonCheDo</c> (nếu có) rồi Thanh Huyền Tông lên đầu danh sách, giữ thứ tự phần còn lại.</summary>
        internal static void Arrange(List<EditorBuildSettingsScene> scenes)
        {
            int at = 0;
            foreach (string path in new[] { ModeScene, SectScene })
            {
                int i = scenes.FindIndex(s => s.path == path);
                if (i < 0)
                {
                    if (path == ModeScene || AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                        continue;
                    scenes.Insert(at++, new EditorBuildSettingsScene(path, true));
                    continue;
                }
                EditorBuildSettingsScene scene = scenes[i];
                scenes.RemoveAt(i);
                scenes.Insert(at++, scene);
            }
        }

        [MenuItem("Tools/Phàm Nhân Vấn Đạo/Sắp thứ tự scene bản build")]
        private static void SectFirst()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            Arrange(scenes);
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Bản build] Thứ tự scene: " + string.Join(", ", scenes.Select((scene, i) =>
                $"{i}. {Path.GetFileNameWithoutExtension(scene.path)}" + (scene.enabled ? "" : " (tắt)"))));
        }
    }
}
