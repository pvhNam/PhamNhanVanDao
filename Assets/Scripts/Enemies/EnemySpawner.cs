using System;
using System.Collections.Generic;
using System.Linq;
using PhamNhanVanDao.Items;
using PhamNhanVanDao.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PhamNhanVanDao.Enemies
{
    /// <summary>
    /// Đọc mọi <see cref="EnemyDefinition"/> trong Resources/Quai và dựng các bầy (<see cref="EnemyPack"/>) mỗi khi scene
    /// của một vùng nạp xong, gom dưới đối tượng "Quái" ở gốc scene. Vùng dỡ thì quái mất theo; giờ sống lại nằm trong bản
    /// lưu nên không quên. Thêm bầy, dời ổ chỉ cần sửa asset, không chạy lại menu dựng scene.
    /// </summary>
    internal static class EnemySpawner
    {
        internal const string Folder = "Quai";
        private const string RootName = "Quái";

        private static EnemyDefinition[] all;

        /// <summary>Mọi loài quái, xếp theo tên asset (Q01_…, Q02_…).</summary>
        internal static IReadOnlyList<EnemyDefinition> All => all ??= Load();

        // Project tắt nạp lại domain khi bấm Play: đọc lại danh mục và nghe lại sự kiện nạp scene.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            all = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Spawn(scene);

        private static EnemyDefinition[] Load()
        {
            var found = Resources.LoadAll<EnemyDefinition>(Folder).OrderBy(d => d.name, StringComparer.Ordinal).ToArray();
            foreach (var kind in found)
                foreach (var drop in kind.drops)
                    if (ItemBook.Find(drop.itemId) == null)
                        Debug.LogWarning($"[Quái] {kind.name}: không có vật phẩm mã {drop.itemId} trong Resources/{ItemBook.Folder}.", kind);
            return found;
        }

        private static void Spawn(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                return;
            var roots = scene.GetRootGameObjects();
            if (roots.Any(r => r.name == RootName))
                return;     // đã dựng cho scene này
            var camps = All.SelectMany(kind => kind.camps.Where(c => c.scene == scene.name && c.spots.Count > 0)
                .Select(camp => (kind, camp))).ToList();
            var view = TongMonView.Active;
            // mở riêng scene vùng rồi bấm Play thì không có nhân vật, không có quái
            if (camps.Count == 0 || view == null || view.Hero == null)
                return;

            Material glow = roots.Select(r => r.GetComponentInChildren<TruyenTongTran>(true))
                .FirstOrDefault(t => t != null && t.Glow != null)?.Glow;
            int order = view.Hero.GetComponent<SpriteRenderer>().sortingOrder;
            var holder = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(holder, scene);
            var seen = new HashSet<string>();
            foreach (var (kind, camp) in camps)
            {
                if (string.IsNullOrEmpty(camp.id) || !seen.Add(camp.id))
                {
                    Debug.LogWarning($"[Quái] {kind.name}: bầy {camp.id} thiếu mã hoặc trùng mã với bầy khác, bỏ qua.", kind);
                    continue;
                }
                if (EnemySheet.For(kind) == null)
                {
                    Debug.LogWarning($"[Quái] {kind.name}: chưa gán ảnh hoặc tệp khung hình, bỏ qua.", kind);
                    continue;
                }
                var pack = new GameObject($"{kind.title} • {camp.id}");
                pack.transform.SetParent(holder.transform, false);
                pack.AddComponent<EnemyPack>().Configure(kind, camp, view.SpriteMaterial, glow, order);
            }
        }
    }
}
