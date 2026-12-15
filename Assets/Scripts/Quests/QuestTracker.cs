using PhamNhanVanDao.Player;
using PhamNhanVanDao.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PhamNhanVanDao.Quests
{
    /// <summary>
    /// Theo người chơi trong tông môn cho sổ nhiệm vụ: vào scene thì xét lại các nhiệm vụ đang làm (mục tiêu cảnh giới,
    /// trận đã thắng ở sân thử chiêu), rồi vài lần mỗi giây báo chỗ đứng cho mục tiêu "tới nơi". Tự dựng khi scene
    /// Thanh Huyền Tông nạp xong, không cần đặt trong scene.
    /// </summary>
    internal sealed class QuestTracker : MonoBehaviour
    {
        private const float Interval = 0.25f;

        private PlayerController player;
        private float next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AfterFirstScene() => Ensure(SceneManager.GetActiveScene());

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Ensure(scene);

        private static void Ensure(Scene scene)
        {
            if (scene.name != PeakTraining.Home) return;
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponent<QuestTracker>() != null) return;
            var tracker = new GameObject("Sổ nhiệm vụ");
            SceneManager.MoveGameObjectToScene(tracker, scene);
            tracker.AddComponent<QuestTracker>();
        }

        private void Start()
        {
            player = FindAnyObjectByType<PlayerController>();
            if (player == null)
            {
                Destroy(gameObject);
                return;
            }
            QuestBook.SettleAll();
        }

        private void Update()
        {
            if (Time.time < next || !player.enabled) return;
            next = Time.time + Interval;
            QuestBook.Visit(player.transform.position);
        }
    }
}
