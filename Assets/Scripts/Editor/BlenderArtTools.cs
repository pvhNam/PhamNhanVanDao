using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PhamNhanVanDao.Player;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PhamNhanVanDao.EditorTools
{
    /// <summary>
    /// Shared pieces for putting the Blender renders into the game (used by <see cref="SectArtSwap"/>):
    /// the Ninji sprite sheet on the player, the post-processing profile and night point lights.
    /// The Ninji sheet comes from Tools/Blender/nhan_vat_ninji.py.
    /// </summary>
    public static class BlenderArtTools
    {
        private const string ProfilePath = "Assets/Settings/SectVolumeProfile.asset";
        private const string LitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
        private const string CharacterDir = "Assets/Art/Sect3D/Ninji3D";
        private const string CharacterMetaPath = CharacterDir + "/Ninji3D.json";
        private const string CharacterSheetPath = CharacterDir + "/Ninji3D_Color.png";
        private const string CharacterNormalPath = CharacterDir + "/Ninji3D_Normal.png";
        private static readonly string[] Directions = { "down", "up", "left", "right" };

#pragma warning disable 0649 // filled by JsonUtility
        [Serializable]
        private sealed class FrameMeta
        {
            public string name;
            public int[] rect;
        }

        [Serializable]
        private sealed class CharacterMeta
        {
            public float ppu;
            public int[] cell;
            public float[] pivot;
            public int runFrames;
            public FrameMeta[] frames;
        }
#pragma warning restore 0649

        /// <summary>Give the player the Blender-rendered Ninji sheet (idle + run, 4 directions, with normal map).</summary>
        public static void UseBlenderNinji(GameObject player)
        {
            var meta = JsonUtility.FromJson<CharacterMeta>(File.ReadAllText(CharacterMetaPath));
            Dictionary<string, Sprite> sprites = ImportCharacterSheet(meta);
            var lit = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);

            var animation = player.GetComponentInChildren<PlayerSpriteAnimation>(true);
            if (animation == null)
                throw new InvalidOperationException("Player has no PlayerSpriteAnimation");
            var so = new SerializedObject(animation);
            foreach (string direction in Directions)
            {
                SerializedProperty set = so.FindProperty(direction);
                set.FindPropertyRelative("idle").objectReferenceValue = sprites[direction + "_idle"];
                SerializedProperty walk = set.FindPropertyRelative("walk");
                walk.arraySize = meta.runFrames;
                for (int k = 0; k < meta.runFrames; k++)
                    walk.GetArrayElementAtIndex(k).objectReferenceValue = sprites[direction + "_run_" + k];
            }
            so.FindProperty("framesPerSecond").floatValue = 12f;
            so.ApplyModifiedPropertiesWithoutUndo();

            var spriteRenderer = animation.GetComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprites["down_idle"];
            spriteRenderer.sharedMaterial = lit;
            animation.gameObject.name = "Ninji (Blender 3D)";
            animation.transform.localScale = Vector3.one;
            // the ground shadow is baked into every frame, so the old blob shadow goes
            Transform blob = player.transform.Find("Shadow");
            if (blob != null)
                blob.gameObject.SetActive(false);
        }

        /// <summary>The bloom / colour / vignette profile, created if it is missing.</summary>
        public static VolumeProfile LoadOrCreateVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            return profile != null ? profile : CreateVolumeProfile();
        }

        /// <summary>A point light that also lights the normal maps, as if it hung <paramref name="height"/> above the ground.</summary>
        public static Light2D PointLight(GameObject parent, string name, Vector2 offset, Color color, float intensity,
            float inner, float outer, float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = offset;
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightInnerRadius = inner;
            light.pointLightOuterRadius = outer;
            light.falloffIntensity = 0.6f;
            light.targetSortingLayers = SortingLayer.layers.Select(l => l.id).ToArray();
            var so = new SerializedObject(light);
            so.FindProperty("m_NormalMapQuality").intValue = (int)Light2D.NormalMapQuality.Accurate;
            so.FindProperty("m_NormalMapDistance").floatValue = height;
            so.ApplyModifiedPropertiesWithoutUndo();
            return light;
        }

        // ------------------------------------------------------------------ import

        private static void ImportNormalMap(string path)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.NormalMap;
            ti.convertToNormalmap = false;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }

        private static Dictionary<string, Sprite> ImportCharacterSheet(CharacterMeta meta)
        {
            ImportNormalMap(CharacterNormalPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(CharacterSheetPath);
            if (ti == null)
                throw new FileNotFoundException("Missing character sheet (render Tools/Blender/nhan_vat_ninji.py first)", CharacterSheetPath);
            ti.textureType = TextureImporterType.Sprite;
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteMode = (int)SpriteImportMode.Multiple;
            settings.spritePixelsPerUnit = meta.ppu;
            settings.spriteMeshType = SpriteMeshType.Tight;
            settings.spriteGenerateFallbackPhysicsShape = false;
            settings.mipmapEnabled = false;
            settings.filterMode = FilterMode.Bilinear;
            settings.wrapMode = TextureWrapMode.Clamp;
            settings.alphaIsTransparency = true;
            ti.SetTextureSettings(settings);
            ti.spriteImportMode = SpriteImportMode.Multiple;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.secondarySpriteTextures = new[]
            {
                new SecondarySpriteTexture { name = "_NormalMap", texture = AssetDatabase.LoadAssetAtPath<Texture2D>(CharacterNormalPath) },
            };
            ti.SaveAndReimport();

            // slice the sheet; keep the sprite IDs of frames that already exist so references survive a rebuild
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(ti);
            provider.InitSpriteEditorDataProvider();
            var ids = new Dictionary<string, GUID>();
            foreach (SpriteRect existing in provider.GetSpriteRects())
                ids[existing.name] = existing.spriteID;
            var pivot = new Vector2(meta.pivot[0], meta.pivot[1]);
            SpriteRect[] rects = meta.frames.Select(f => new SpriteRect
            {
                name = f.name,
                rect = new Rect(f.rect[0], f.rect[1], f.rect[2], f.rect[3]),
                alignment = SpriteAlignment.Custom,
                pivot = pivot,
                spriteID = ids.TryGetValue(f.name, out GUID id) ? id : GUID.Generate(),
            }).ToArray();
            provider.SetSpriteRects(rects);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(
                rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
            provider.Apply();
            ti.SaveAndReimport();

            var sprites = new Dictionary<string, Sprite>();
            foreach (Sprite sprite in AssetDatabase.LoadAllAssetRepresentationsAtPath(CharacterSheetPath).OfType<Sprite>())
                sprites[sprite.name] = sprite;
            return sprites;
        }

        private static VolumeProfile CreateVolumeProfile()
        {
            AssetDatabase.DeleteAsset(ProfilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.8f);
            bloom.intensity.Override(0.8f);
            bloom.scatter.Override(0.65f);
            var color = profile.Add<ColorAdjustments>(true);
            color.contrast.Override(10f);
            color.saturation.Override(8f);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.45f);

            foreach (VolumeComponent component in profile.components)
            {
                component.name = component.GetType().Name;
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }
    }
}
