using PhamNhanVanDao.World;
using UnityEditor;
using UnityEngine.SceneManagement;

namespace PhamNhanVanDao.EditorTools
{
    // Unity không khôi phục được điều khiển, HUD và hiệu ứng dựng ở Awake/Start
    // khi thay assembly giữa lượt chơi. Chờ dừng thử bản đồ rồi nạp mã đã biên dịch.
    [InitializeOnLoad]
    internal static class TongMonPlayMode
    {
        private static bool holdingReload;

        static TongMonPlayMode()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && !holdingReload &&
                SceneManager.GetActiveScene().name == PeakTraining.Home)
            {
                EditorApplication.LockReloadAssemblies();
                holdingReload = true;
            }
            else if (state == PlayModeStateChange.EnteredEditMode && holdingReload)
            {
                holdingReload = false;
                EditorApplication.UnlockReloadAssemblies();
            }
        }
    }
}
