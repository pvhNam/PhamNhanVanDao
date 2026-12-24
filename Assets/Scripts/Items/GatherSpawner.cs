using System;
using System.Collections.Generic;
using System.Linq;
using PhamNhanVanDao.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace PhamNhanVanDao.Items
{
    /// <summary>
    /// Đọc mọi <see cref="GatherDefinition"/> trong Resources/DiemHai và dựng điểm hái (<see cref="GatherNode"/>) mỗi
    /// khi một scene nạp xong, gom dưới một đối tượng "Điểm hái" ở gốc scene. Không cần đặt vào scene hay chạy lại menu
    /// dựng scene: thêm, dời chỗ hái chỉ cần sửa asset. Ngoài thế giới mở, điểm hái thuộc scene của từng vùng
    /// (Vung_&lt;mã&gt;): vùng nạp thì dựng, vùng dỡ thì mất theo; giờ mọc lại nằm trong bản lưu nên không quên.
    /// </summary>
    internal static class GatherSpawner
    {
        internal const string Folder = "DiemHai";
        private const string RootName = "Điểm hái";

        private static GatherDefinition[] all;

        /// <summary>Mọi loại điểm hái, xếp theo tên asset (DH01_…, DH02_…).</summary>
        internal static IReadOnlyList<GatherDefinition> All => all ??= Load();

        // Project tắt nạp lại domain khi bấm Play: đọc lại danh mục và nghe lại sự kiện nạp scene.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            all = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AfterFirstScene() => Spawn(SceneManager.GetActiveScene());

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Spawn(scene);

        private static GatherDefinition[] Load()
        {
            var found = Resources.LoadAll<GatherDefinition>(Folder).OrderBy(d => d.name, StringComparer.Ordinal).ToArray();
            foreach (var kind in found)
            {
                if (ItemBook.Find(kind.itemId) == null)
                    Debug.LogWarning($"[Điểm hái] {kind.name}: không có vật phẩm mã {kind.itemId} trong Resources/{ItemBook.Folder}.", kind);
                if (kind.sprite == null)
                    Debug.LogWarning($"[Điểm hái] {kind.name}: chưa gán hình, bỏ qua.", kind);
            }
            return found;
        }

        /// <summary>
        /// Vật liệu nhận sáng (hình, bóng) và vật liệu tự sáng (quầng, đốm sáng). Tông môn lấy của <see cref="SectAmbience"/>.
        /// Vùng thế giới không có cảnh động: hình lấy vật liệu của nhân vật để ban đêm tối cùng cảnh, phần sáng lấy của
        /// truyền tống trận trong vùng.
        /// </summary>
        private static (Material lit, Material glow) Materials(Scene scene)
        {
            var ambience = Object.FindAnyObjectByType<SectAmbience>();
            Material lit = ambience != null ? ambience.Lit : null;
            Material glow = ambience != null ? ambience.Glow : null;
            if (lit == null && TongMonView.Active != null)
                lit = TongMonView.Active.SpriteMaterial;
            if (glow == null)
                glow = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<TruyenTongTran>(true))
                    .FirstOrDefault(t => t != null && t.Glow != null)?.Glow;
            return (lit, glow);
        }

        private static void Spawn(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                return;
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == RootName)
                    return;     // đã dựng cho scene này
            var kinds = All.Where(k => k.scene == scene.name && k.sprite != null && k.spots.Count > 0).ToList();
            if (kinds.Count == 0)
                return;

            // cùng vật liệu và thứ tự vẽ với cảnh vật, nhân vật
            (Material lit, Material glow) = Materials(scene);
            SpriteRenderer hero = TongMonView.Active != null && TongMonView.Active.Hero != null
                ? TongMonView.Active.Hero.GetComponent<SpriteRenderer>()
                : null;
            int order = hero != null ? hero.sortingOrder : 0;

            var holder = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(holder, scene);
            var seen = new HashSet<string>();
            foreach (var kind in kinds)
            {
                foreach (var spot in kind.spots)
                {
                    if (spot == null || string.IsNullOrEmpty(spot.id) || !seen.Add(spot.id))
                    {
                        Debug.LogWarning($"[Điểm hái] {kind.name}: chỗ {spot?.id} thiếu mã hoặc trùng mã với chỗ khác, bỏ qua.", kind);
                        continue;
                    }
                    var node = new GameObject($"{kind.title} • {spot.id}");
                    node.transform.SetParent(holder.transform, false);
                    node.transform.position = spot.point;
                    node.AddComponent<GatherNode>().Configure(kind, spot.id, lit, glow, order);
                }
            }
        }
    }
}
