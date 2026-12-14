using UnityEditor;
using UnityEditor.SceneManagement;

namespace PhamNhanVanDao.SkillTrial
{
    internal static class SkillTrialMenu
    {
        [MenuItem("Tools/Phàm Nhân Vấn Đạo/Mở sân thử chiêu thức")]
        private static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene("Assets/Scenes/SanThuChieuThuc.unity");
        }
    }
}

