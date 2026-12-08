using System;
using System.Linq;
using PhamNhanVanDao.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PhamNhanVanDao.World
{
    /// <summary>Shows Blender geometry in the existing 2D game projection.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerController))]
    public sealed class FortressProjection : MonoBehaviour
    {
        // The plan angle converts the existing 2D collider coordinates back to ground coordinates.
        private const float PlanElevation = 65f;
        private const string ResourcesFolder = "Fortress/";
        private const string ReferenceName = "Thành trì ba vòng • ảnh đã duyệt";
        private static readonly float Sin = Mathf.Sin(PlanElevation * Mathf.Deg2Rad);
        private static readonly float Cos = Mathf.Cos(PlanElevation * Mathf.Deg2Rad);
        // Southeast of the target, at the same azimuth and elevation as the approved Blender view.
        private static readonly Vector3 ViewOffset = new Vector3(21f, 34.5f, -54f).normalized * 130f;
        private static readonly int NightId = Shader.PropertyToID("_FortressNight");

        private GameObject rig;
        private Material modelMaterial;
        private Material houseMaterial;
        private Material shadowMaterial;
        private Mesh shadowPlane;
        private Transform viewportSprite;
        private Camera gameCamera;
        private Vector2 feetOffset;
        private MeshRenderer[] fortressMeshes = Array.Empty<MeshRenderer>();
        private MeshRenderer shadows;
        private DayNightCycle sky;
        private MaterialPropertyBlock lighting;
        private float lastNight = -1f;

        private void Awake()
        {
            GameObject[] roots = gameObject.scene.GetRootGameObjects();
            var art = roots.SingleOrDefault(root => root.name == ReferenceName);
            var camera = roots.Select(root => root.GetComponentInChildren<FollowCamera2D>()).FirstOrDefault(view => view != null);
            sky = roots.Select(root => root.GetComponentInChildren<DayNightCycle>()).FirstOrDefault(cycle => cycle != null);
            viewportSprite = GetComponentInChildren<PlayerSpriteAnimation>(true)?.transform;
            try
            {
                if (art == null || camera == null || sky == null || viewportSprite == null)
                    throw new InvalidOperationException("Fortress artwork, player, camera or lighting is missing.");
                MountFortress();
                camera.enabled = false;
                gameCamera = camera.GetComponent<Camera>();
                gameCamera.orthographicSize = 12.5f;
                if (TryGetComponent(out ArchWalker bridgeWalker))
                    bridgeWalker.enabled = false;
                feetOffset = viewportSprite.localPosition;
                art.SetActive(false);
                lighting = new MaterialPropertyBlock();
                UpdateProjection();
            }
            catch (InvalidOperationException exception)
            {
                if (rig != null)
                    rig.SetActive(false);
                Debug.LogError(exception.Message, this);
                enabled = false;
            }
        }

        private void MountFortress()
        {
            var model = Resources.Load<GameObject>(ResourcesFolder + "ThanhTriBaVong");
            var meshShader = Resources.Load<Shader>(ResourcesFolder + "FortressMesh");
            var shadowShader = Resources.Load<Shader>(ResourcesFolder + "FortressGroundShadow");
            var shadowTexture = Resources.Load<Texture2D>(ResourcesFolder + "FortressShadow");
            var stoneTexture = Resources.Load<Texture2D>(ResourcesFolder + "AncientStone");
            var houseTextures = Resources.Load<Texture2D>(ResourcesFolder + "HouseMaterials");
            if (model == null || meshShader == null || shadowShader == null || shadowTexture == null ||
                stoneTexture == null || houseTextures == null)
                throw new InvalidOperationException("The Blender fortress FBX, shader or textures are missing.");

            rig = new GameObject("Thành trì Blender • hình học 3D");
            SceneManager.MoveGameObjectToScene(rig, gameObject.scene);
            rig.transform.rotation = Quaternion.Euler(-PlanElevation, 0f, 0f);
            var basis = new GameObject("Hệ trục FBX").transform;
            basis.SetParent(rig.transform, false);
            Transform instance = Instantiate(model, basis, false).transform;
            Transform[] nodes = instance.GetComponentsInChildren<Transform>(true);
            AlignFbx(nodes, basis, instance);

            modelMaterial = new Material(meshShader) { name = "Thành trì · đá và ngói" };
            modelMaterial.SetTexture("_AncientStone", stoneTexture);
            houseMaterial = new Material(modelMaterial) { name = "Nhà cổ · Vinish" };
            houseMaterial.SetTexture("_HouseMaterials", houseTextures);
            houseMaterial.SetFloat("_UseHouseAtlas", 1f);
            fortressMeshes = instance.GetComponentsInChildren<MeshRenderer>();
            if (fortressMeshes.Length < 40 ||
                fortressMeshes.Any(part => !part.GetComponent<MeshFilter>().sharedMesh.HasVertexAttribute(VertexAttribute.Color)))
                throw new InvalidOperationException("The Blender FBX does not contain the expected colored meshes.");
            foreach (MeshRenderer part in fortressMeshes)
            {
                part.sharedMaterial = part.name is "Nhà Ngoại Môn phía bắc" or "Nhà Nội Môn phía nam"
                    ? houseMaterial : modelMaterial;
                part.sortingOrder = -30;
            }
            foreach (Transform marker in nodes.Where(node => node.name.StartsWith("Axis ", StringComparison.Ordinal)))
                marker.gameObject.SetActive(false);
            AddShadow(shadowTexture, shadowShader);
        }

        private static void AlignFbx(Transform[] parts, Transform basis, Transform model)
        {
            Vector3 origin = Axis(parts, basis, "Axis Origin");
            Vector3 east = Axis(parts, basis, "Axis East") - origin;
            Vector3 north = Axis(parts, basis, "Axis North") - origin;
            Vector3 up = Axis(parts, basis, "Axis Up") - origin;
            Quaternion axes = Quaternion.LookRotation(north, up);
            Quaternion rotate = Quaternion.Inverse(axes);
            float scale = 10f / north.magnitude;
            basis.localScale = new Vector3(Mathf.Sign(Vector3.Dot(axes * Vector3.right, east)), 1f, 1f) * scale;
            model.localRotation = rotate * model.localRotation;
            model.localPosition = rotate * (model.localPosition - origin);
            Transform frame = basis.parent;
            if (Vector3.Distance(Axis(parts, frame, "Axis East"), 10f * Vector3.right) > .01f ||
                Vector3.Distance(Axis(parts, frame, "Axis North"), 10f * Vector3.forward) > .01f ||
                Vector3.Distance(Axis(parts, frame, "Axis Up"), 10f * Vector3.up) > .01f)
                throw new InvalidOperationException("The Blender axes do not align with the 2D walk plane.");
        }

        private static Vector3 Axis(Transform[] parts, Transform coordinates, string name)
        {
            Transform marker = parts.SingleOrDefault(part => part.name == name);
            if (marker == null)
                throw new InvalidOperationException($"Missing FBX reference point {name}.");
            return coordinates.InverseTransformPoint(marker.position);
        }

        private void AddShadow(Texture2D texture, Shader shader)
        {
            const float halfWidth = 90.5f;
            const float halfHeight = 67.875f;
            const float height = .32f;
            float near = (-halfHeight - height * Cos) / Sin;
            float far = (halfHeight - height * Cos) / Sin;
            shadowPlane = new Mesh { name = "Bóng đổ từ mô hình Blender" };
            shadowPlane.vertices = new[] { new Vector3(-halfWidth, height, near), new Vector3(-halfWidth, height, far),
                new Vector3(halfWidth, height, far), new Vector3(halfWidth, height, near) };
            shadowPlane.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            shadowPlane.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            shadowPlane.RecalculateBounds();
            var ground = new GameObject("Bóng đổ • cổng, tường, mái và cây");
            ground.transform.SetParent(rig.transform, false);
            ground.AddComponent<MeshFilter>().sharedMesh = shadowPlane;
            shadows = ground.AddComponent<MeshRenderer>();
            shadowMaterial = new Material(shader) { mainTexture = texture };
            shadows.sharedMaterial = shadowMaterial;
            shadows.sortingOrder = -20;
        }

        private void LateUpdate() => UpdateProjection();

        private void UpdateProjection()
        {
            Vector2 feet = (Vector2)transform.position + feetOffset;
            float height = StairHeight(feet);
            Vector3 pivot = rig.transform.TransformPoint(new Vector3(feet.x, height + .17f, (feet.y - height * Cos) / Sin));
            // Pull the target inward near the map edge to keep the scenery in frame.
            Vector3 focus = rig.transform.TransformPoint(new Vector3(
                Mathf.Clamp(feet.x, -79f, 79f), 1.2f, Mathf.Clamp(feet.y / Sin + 3f, -60f, 60f)));
            Vector3 cameraOffset = rig.transform.TransformVector(ViewOffset);
            Quaternion rotation = Quaternion.LookRotation(-cameraOffset, rig.transform.up);
            gameCamera.transform.SetPositionAndRotation(focus + cameraOffset, rotation);
            viewportSprite.SetPositionAndRotation(pivot + cameraOffset.normalized * .10f, rotation);

            float night = sky.Darkness;
            if (Mathf.Approximately(lastNight, night))
                return;
            lastNight = night;
            lighting.SetFloat(NightId, night);
            foreach (MeshRenderer part in fortressMeshes)
                part.SetPropertyBlock(lighting);
            shadows.SetPropertyBlock(lighting);
        }

        private static float StairHeight(Vector2 point)
        {
            float x = point.x * 8f + 724f;
            float y = 543f - point.y * 8f;
            if (x >= 632 && x <= 816 && y >= 347 && y <= 411)
                return Riser(y, 355, 411, 4f, 14);
            if (x >= 696 && x <= 752)
                return Mathf.Max(Riser(y, 985, 1033, .95f, 7) * Mathf.InverseLerp(977, 985, y),
                    Riser(y, 854, 912, .95f, 7) * Mathf.InverseLerp(846, 854, y),
                    Riser(y, 745, 788, .95f, 7) * Mathf.InverseLerp(737, 745, y));
            return 0f;
        }

        private static float Riser(float y, float top, float bottom, float height, int count)
        {
            float t = Mathf.InverseLerp(bottom, top, y);
            return Mathf.Ceil(t * count) * height / count;
        }

        private void OnDestroy()
        {
            Destroy(rig);
            Destroy(modelMaterial);
            Destroy(houseMaterial);
            Destroy(shadowMaterial);
            Destroy(shadowPlane);
        }
    }
}
