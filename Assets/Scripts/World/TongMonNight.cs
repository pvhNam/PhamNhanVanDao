using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PhamNhanVanDao.World
{
    /// <summary>
    /// Thanh Huyền Tông về đêm. Ánh đèn trên tường, sân, mái đã render sẵn trong lớp đèn đêm của nền
    /// (<see cref="TongMonBackdrop"/>); ở đây mỗi ngọn đèn có thêm một đèn 2D để soi nhân vật và các sprite đi ngang
    /// qua, và đèn lồng, cửa sổ sáng được nhoè sáng (bloom). <see cref="DayNightCycle"/> bật tắt đèn 2D; thành phần này
    /// bật bloom theo trời tối.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TongMonNight : MonoBehaviour
    {
        [SerializeField] private DayNightCycle sky;
        [Tooltip("x, y: điểm mặt bằng của đèn; z: độ cao ngọn lửa (mét, tuyệt đối).")]
        [SerializeField] private Vector3[] lamps = new Vector3[0];
        [SerializeField] private Light2D[] lights = new Light2D[0];
        [Header("Bloom ban đêm")]
        [SerializeField, Min(0f)] private float bloomThreshold = 0.9f;
        [SerializeField, Min(0f)] private float bloomIntensity = 0.8f;
        [SerializeField, Range(0f, 1f)] private float bloomScatter = 0.65f;
        [SerializeField, Range(0f, 1f)] private float vignette = 0.24f;

        private Volume volume;
        private UniversalAdditionalCameraData view;
        private float shownWeight = -1f;

        public void Configure(DayNightCycle cycle, Vector3[] lampPoints, Light2D[] lampLights)
        {
            sky = cycle;
            lamps = lampPoints;
            lights = lampLights;
        }

        private void Start()
        {
            for (int i = 0; i < lamps.Length && i < lights.Length; i++)
                if (lights[i] != null)
                    lights[i].transform.SetPositionAndRotation(
                        TongMonView.ToView(lamps[i], lamps[i].z) + TongMonView.TowardCamera * 0.5f, Quaternion.identity);
            CreateBloom();
        }

        private void LateUpdate()
        {
            if (volume == null || sky == null)
                return;
            float night = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.8f, sky.Darkness));
            if (Mathf.Approximately(night, shownWeight))
                return;
            shownWeight = night;
            volume.weight = night;
            // hậu kỳ chỉ tốn khi có đêm để hiện
            if (view != null)
                view.renderPostProcessing = night > 0.001f;
        }

        private void CreateBloom()
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Bloom ban đêm";
            profile.hideFlags = HideFlags.DontSave;
            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = bloomThreshold;
            bloom.intensity.value = bloomIntensity;
            bloom.scatter.value = bloomScatter;
            Vignette edge = profile.Add<Vignette>(true);
            edge.intensity.value = vignette;
            edge.smoothness.value = 0.45f;

            var holder = new GameObject("Bloom ban đêm");
            holder.transform.SetParent(transform, false);
            volume = holder.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.weight = 0f;
            volume.sharedProfile = profile;
            Camera eye = TongMonView.Active != null ? TongMonView.Active.View : Camera.main;
            if (eye != null)
                view = eye.GetUniversalAdditionalCameraData();
        }

        private void OnDestroy()
        {
            if (volume != null && volume.sharedProfile != null)
                Destroy(volume.sharedProfile);
        }
    }
}
