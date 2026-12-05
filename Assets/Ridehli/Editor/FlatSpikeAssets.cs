using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ridehli.EditorTools
{
    /// <summary>
    /// Creates the mobile URP asset, its forward renderer, the global post-process profile and
    /// the material library used by the FlatSpike scene. Everything lives under Assets/Ridehli.
    /// Idempotent: rebuilds generated assets from scratch when the menu item is used.
    /// </summary>
    public static class FlatSpikeAssets
    {
        public const string RidehliRoot = "Assets/Ridehli";
        public const string SettingsFolder = RidehliRoot + "/Settings";
        public const string ArtFolder = RidehliRoot + "/Art";
        public const string TextureFolder = ArtFolder + "/Textures";
        public const string MaterialFolder = ArtFolder + "/Materials";
        public const string MeshFolder = ArtFolder + "/Meshes";

        public const string UrpAssetPath = SettingsFolder + "/RidehliMobileURP.asset";
        public const string RendererDataPath = SettingsFolder + "/RidehliForwardRenderer.asset";
        public const string VolumeProfilePath = SettingsFolder + "/RidehliLook.asset";

        public static readonly string[] TextureSources =
        {
            "PaintedPlaster017", "Tiles141", "Fabric066", "Wood066", "Metal032", "Plastic004"
        };

        public static void EnsureFolders()
        {
            foreach (var path in new[] { RidehliRoot, SettingsFolder, ArtFolder, TextureFolder, MaterialFolder, MeshFolder, RidehliRoot + "/Scenes" })
            {
                string full = Path.Combine(Directory.GetCurrentDirectory(), path);
                Directory.CreateDirectory(full);
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        // ---------------------------------------------------------------- URP

        public static UniversalRenderPipelineAsset EnsureUrp()
        {
            EnsureFolders();

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererDataPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, RendererDataPath);
            }

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(pipeline, UrpAssetPath);
            }

            // Renderer: plain forward, post-processing data wired explicitly.
            var rso = new SerializedObject(rendererData);
            SetInt(rso, "m_RenderingMode", 0); // Forward
            SetInt(rso, "m_IntermediateTextureMode", 0); // Auto
            var postData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            if (postData != null)
                rso.FindProperty("postProcessData").objectReferenceValue = postData;
            rso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rendererData);

            // Pipeline settings for a cheap, dark, 30 fps mobile target.
            var so = new SerializedObject(pipeline);
            SetBool(so, "m_SupportsHDR", false);
            SetInt(so, "m_MSAA", 1); // Disabled
            SetFloat(so, "m_RenderScale", 0.75f);
            SetInt(so, "m_ColorGradingMode", 0); // LDR
            SetInt(so, "m_ColorGradingLutSize", 32);
            SetBool(so, "m_RequireDepthTexture", false);
            SetBool(so, "m_RequireOpaqueTexture", false);
            SetBool(so, "m_MainLightShadowsSupported", false);
            SetInt(so, "m_MainLightShadowmapResolution", 256);
            SetInt(so, "m_AdditionalLightsRenderingMode", 1); // PerPixel
            SetInt(so, "m_AdditionalLightsPerObjectLimit", 4);
            SetBool(so, "m_AdditionalLightShadowsSupported", true);
            SetInt(so, "m_AdditionalLightsShadowmapResolution", 512);
            SetInt(so, "m_AdditionalLightsShadowResolutionTierLow", 128);
            SetInt(so, "m_AdditionalLightsShadowResolutionTierMedium", 256);
            SetInt(so, "m_AdditionalLightsShadowResolutionTierHigh", 384);
            SetFloat(so, "m_ShadowDistance", 22f);
            SetInt(so, "m_ShadowCascadeCount", 1);
            SetBool(so, "m_SoftShadowsSupported", false);
            SetBool(so, "m_UseSRPBatcher", true);
            SetBool(so, "m_SupportsDynamicBatching", false);
            SetBool(so, "m_SupportsLightLayers", false);
            SetBool(so, "m_UseAdaptivePerformance", false);
            SetFloat(so, "m_ShadowDepthBias", 1.0f);
            SetFloat(so, "m_ShadowNormalBias", 0.6f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);

            GraphicsSettings.defaultRenderPipeline = pipeline;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
                QualitySettings.vSyncCount = 0;
                QualitySettings.shadows = UnityEngine.ShadowQuality.HardOnly;
            }
            QualitySettings.SetQualityLevel(0, false);

            AssetDatabase.SaveAssets();
            Debug.Log("Ridehli URP asset ready: " + UrpAssetPath);
            return pipeline;
        }

        static void SetBool(SerializedObject so, string name, bool value)
        {
            var p = so.FindProperty(name);
            if (p == null) { Debug.LogWarning("URP field missing: " + name); return; }
            p.boolValue = value;
        }

        static void SetInt(SerializedObject so, string name, int value)
        {
            var p = so.FindProperty(name);
            if (p == null) { Debug.LogWarning("URP field missing: " + name); return; }
            p.intValue = value;
        }

        static void SetFloat(SerializedObject so, string name, float value)
        {
            var p = so.FindProperty(name);
            if (p == null) { Debug.LogWarning("URP field missing: " + name); return; }
            p.floatValue = value;
        }

        // ---------------------------------------------------------------- Volume

        public static VolumeProfile EnsureVolumeProfile()
        {
            AssetDatabase.DeleteAsset(VolumeProfilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);

            var tonemapping = AddVolumeComponent<Tonemapping>(profile);
            tonemapping.mode.Override(TonemappingMode.Neutral);

            var color = AddVolumeComponent<ColorAdjustments>(profile);
            color.postExposure.Override(0.30f);
            color.contrast.Override(12f);
            color.saturation.Override(-14f);
            color.colorFilter.Override(new Color(0.80f, 0.89f, 1.0f, 1f));

            var vignette = AddVolumeComponent<Vignette>(profile);
            vignette.intensity.Override(0.42f);
            vignette.smoothness.Override(0.55f);
            vignette.rounded.Override(false);

            var grain = AddVolumeComponent<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.32f);
            grain.response.Override(0.8f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            Debug.Log("Ridehli volume profile ready: " + VolumeProfilePath);
            return profile;
        }

        static T AddVolumeComponent<T>(VolumeProfile profile) where T : VolumeComponent
        {
            var component = ScriptableObject.CreateInstance<T>();
            component.name = typeof(T).Name;
            component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(component, profile);
            profile.components.Add(component);
            return component;
        }

        // ---------------------------------------------------------------- Textures

        public static void ImportTextures()
        {
            const string sourceRoot = "Logs/look-spike/texsrc";
            foreach (string assetId in TextureSources)
            {
                string source = Path.Combine(sourceRoot, assetId, assetId + "_1K-JPG_Color.jpg");
                if (!File.Exists(source))
                {
                    Debug.LogError("Missing downloaded texture source: " + source);
                    continue;
                }
                string destination = TextureFolder + "/" + assetId + "_Color.jpg";
                File.Copy(source, destination, true);
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            foreach (string assetId in TextureSources)
            {
                string path = TextureFolder + "/" + assetId + "_Color.jpg";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) { Debug.LogError("No TextureImporter for " + path); continue; }
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.anisoLevel = 2;
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.Compressed;
                var android = importer.GetPlatformTextureSettings("Android");
                android.overridden = true;
                android.maxTextureSize = 1024;
                android.format = TextureImporterFormat.ASTC_6x6;
                android.textureCompression = TextureImporterCompression.Compressed;
                android.compressionQuality = 50;
                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();
            }
            Debug.Log("Ridehli textures imported (ASTC 6x6, max 1024)");
        }

        public static Texture2D LoadTexture(string assetId)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "/" + assetId + "_Color.jpg");
        }

        // ---------------------------------------------------------------- Materials

        public sealed class Library
        {
            public Material WallUpper, WallDado, Ceiling, Floor, FloorKitchen, Fabric, CushionMaroon,
                CushionGreen, Wood, WoodDark, Steel, PlasticBeige, PlasticDark, Screen, ScreenGlow,
                Grid, Paper, Curtain, EmissiveWarm, EmissiveCool, EmissiveGreen, Concrete;
        }

        public static Library EnsureMaterials()
        {
            EnsureFolders();
            var lib = new Library();
            var wall = LoadTexture("PaintedPlaster017");
            var floor = LoadTexture("Tiles141");
            var fabric = LoadTexture("Fabric066");
            var wood = LoadTexture("Wood066");
            var metal = LoadTexture("Metal032");
            var plastic = LoadTexture("Plastic004");

            lib.WallUpper = Lit("WallUpper", wall, new Color(0.78f, 0.84f, 0.87f), 0.08f, 0f);
            lib.WallDado = Lit("WallDado", wall, new Color(0.40f, 0.44f, 0.45f), 0.16f, 0f);
            lib.Ceiling = Lit("Ceiling", wall, new Color(0.80f, 0.81f, 0.80f), 0.04f, 0f);
            lib.Floor = Lit("FloorTile", floor, new Color(0.86f, 0.85f, 0.80f), 0.55f, 0f);
            lib.FloorKitchen = Lit("FloorTileKitchen", floor, new Color(0.55f, 0.55f, 0.52f), 0.40f, 0f);
            lib.Fabric = Lit("SofaFabric", fabric, new Color(0.52f, 0.47f, 0.40f), 0.10f, 0f);
            lib.CushionMaroon = Lit("CushionMaroon", fabric, new Color(0.45f, 0.15f, 0.12f), 0.10f, 0f);
            lib.CushionGreen = Lit("CushionGreen", fabric, new Color(0.16f, 0.28f, 0.22f), 0.10f, 0f);
            lib.Wood = Lit("Wood", wood, new Color(0.40f, 0.27f, 0.18f), 0.30f, 0f);
            lib.WoodDark = Lit("WoodDark", wood, new Color(0.22f, 0.14f, 0.10f), 0.35f, 0f);
            lib.Steel = Lit("Steel", metal, new Color(0.55f, 0.58f, 0.60f), 0.60f, 0.75f);
            lib.PlasticBeige = Lit("PlasticBeige", plastic, new Color(0.70f, 0.64f, 0.48f), 0.35f, 0f);
            lib.PlasticDark = Lit("PlasticDark", null, new Color(0.055f, 0.058f, 0.065f), 0.35f, 0f);
            lib.Screen = Lit("Screen", null, new Color(0.012f, 0.013f, 0.017f), 0.80f, 0f);
            lib.ScreenGlow = Lit("ScreenGlow", null, new Color(0.01f, 0.02f, 0.02f), 0.7f, 0f);
            lib.Grid = Lit("Grille", null, new Color(0.09f, 0.085f, 0.08f), 0.45f, 0.4f);
            lib.Paper = Lit("Paper", null, new Color(0.72f, 0.70f, 0.62f), 0.05f, 0f);
            lib.Curtain = Lit("Curtain", fabric, new Color(0.32f, 0.20f, 0.18f), 0.06f, 0f);
            lib.Concrete = Lit("Concrete", wall, new Color(0.42f, 0.42f, 0.40f), 0.10f, 0f);
            lib.EmissiveWarm = Emissive("TubeWarm", new Color(1.0f, 0.78f, 0.52f) * 3.2f);
            lib.EmissiveCool = Emissive("TubeOn", new Color(1.0f, 0.97f, 0.90f) * 5.0f);
            lib.EmissiveGreen = Emissive("LedGreen", new Color(0.18f, 1.6f, 0.42f));
            return lib;
        }

        static Material Lit(string name, Texture2D texture, Color tint, float smoothness, float metallic)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var material = new Material(shader) { name = name };
            if (texture != null) material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_SpecularHighlights", 1f);
            material.SetFloat("_EnvironmentReflections", 1f);
            material.SetFloat("_ReceiveShadows", 1f);
            material.SetFloat("_Surface", 0f);
            SaveMaterial(material, name);
            return material;
        }

        static Material Emissive(string name, Color emission)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            material.SetColor("_BaseColor", new Color(0.85f, 0.85f, 0.82f));
            material.SetFloat("_Smoothness", 0.2f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            SaveMaterial(material, name);
            return material;
        }

        static void SaveMaterial(Material material, string name)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(material, path);
        }
    }
}
