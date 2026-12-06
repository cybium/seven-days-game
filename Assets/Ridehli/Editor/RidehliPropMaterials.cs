using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ridehli.EditorTools
{
    /// <summary>
    /// Shared material library for the prop kit, keyed by the FBX slot names (M_Teak, M_Steel, ...).
    /// One URP Lit material per slot is created under Art/Materials and reused by every prop, so a
    /// colour change is one asset. Colours are an Indian middle-class flat: dark teak, painted
    /// steel, worn plastics, maroon and floral fabrics, brass and a dim fluorescent tube.
    /// </summary>
    public static class RidehliPropMaterials
    {
        public const string Folder = FlatSpikeAssets.MaterialFolder;

        sealed class Spec
        {
            public Color Color;
            public float Smoothness;
            public float Metallic;
            public string Texture;
            public float Tiling = 1f;
            public Color Emission;
        }

        static readonly Dictionary<string, Spec> Specs = new Dictionary<string, Spec>
        {
            { "M_Teak", new Spec { Color = new Color(0.36f, 0.22f, 0.13f), Smoothness = 0.34f, Texture = "Wood066", Tiling = 2.5f } },
            { "M_Plywood", new Spec { Color = new Color(0.55f, 0.38f, 0.22f), Smoothness = 0.24f, Texture = "Wood066", Tiling = 3f } },
            { "M_Steel", new Spec { Color = new Color(0.62f, 0.64f, 0.65f), Smoothness = 0.68f, Metallic = 0.8f, Texture = "Metal032", Tiling = 2f } },
            { "M_PaintedSteel_Grey", new Spec { Color = new Color(0.33f, 0.35f, 0.36f), Smoothness = 0.42f, Metallic = 0.2f, Texture = "Metal032", Tiling = 2f } },
            { "M_PaintedSteel_Green", new Spec { Color = new Color(0.16f, 0.27f, 0.20f), Smoothness = 0.45f, Metallic = 0.2f, Texture = "Metal032", Tiling = 2f } },
            { "M_Aluminium", new Spec { Color = new Color(0.73f, 0.74f, 0.75f), Smoothness = 0.55f, Metallic = 0.85f, Texture = "Metal032", Tiling = 2f } },
            { "M_PlasticWhite", new Spec { Color = new Color(0.80f, 0.80f, 0.76f), Smoothness = 0.45f, Texture = "Plastic004", Tiling = 2f } },
            { "M_PlasticBeige", new Spec { Color = new Color(0.70f, 0.63f, 0.47f), Smoothness = 0.40f, Texture = "Plastic004", Tiling = 2f } },
            { "M_PlasticRed", new Spec { Color = new Color(0.52f, 0.10f, 0.09f), Smoothness = 0.38f, Texture = "Plastic004", Tiling = 2f } },
            { "M_PlasticBlue", new Spec { Color = new Color(0.15f, 0.30f, 0.44f), Smoothness = 0.38f, Texture = "Plastic004", Tiling = 2f } },
            { "M_Fabric_Maroon", new Spec { Color = new Color(0.33f, 0.10f, 0.10f), Smoothness = 0.06f, Texture = "Fabric066", Tiling = 2f } },
            { "M_Fabric_Floral", new Spec { Color = new Color(0.58f, 0.47f, 0.33f), Smoothness = 0.06f, Texture = "Fabric066", Tiling = 2f } },
            { "M_Glass", new Spec { Color = new Color(0.10f, 0.13f, 0.14f), Smoothness = 0.92f, Metallic = 0.15f } },
            { "M_Rubber_Black", new Spec { Color = new Color(0.045f, 0.045f, 0.05f), Smoothness = 0.12f } },
            { "M_Brass", new Spec { Color = new Color(0.58f, 0.43f, 0.17f), Smoothness = 0.56f, Metallic = 0.9f } },
            { "M_Paper", new Spec { Color = new Color(0.74f, 0.71f, 0.61f), Smoothness = 0.05f } },
            { "M_Emissive_Tube", new Spec { Color = new Color(0.86f, 0.85f, 0.80f), Smoothness = 0.5f, Emission = new Color(0.62f, 0.58f, 0.46f) } },
            { "M_Ceramic_White", new Spec { Color = new Color(0.87f, 0.88f, 0.86f), Smoothness = 0.58f } },
            { "M_Grass_Broom", new Spec { Color = new Color(0.42f, 0.34f, 0.17f), Smoothness = 0.08f } },
            { "M_Marigold", new Spec { Color = new Color(0.80f, 0.45f, 0.06f), Smoothness = 0.22f } }
        };

        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        public static string[] SlotNames
        {
            get
            {
                var names = new string[Specs.Count];
                Specs.Keys.CopyTo(names, 0);
                return names;
            }
        }

        public static void EnsureAll()
        {
            Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), Folder));
            foreach (string slot in Specs.Keys) Get(slot);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Material for a prop slot; null when the slot is not part of the kit.</summary>
        public static Material Get(string slot)
        {
            if (string.IsNullOrEmpty(slot)) return null;
            slot = CleanSlot(slot);
            if (!Specs.ContainsKey(slot)) return null;
            Material cached;
            if (cache.TryGetValue(slot, out cached) && cached != null) return cached;

            string path = Folder + "/" + slot + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = slot };
                AssetDatabase.CreateAsset(material, path);
            }
            Apply(material, Specs[slot]);
            cache[slot] = material;
            return material;
        }

        static void Apply(Material material, Spec spec)
        {
            Texture2D texture = null;
            if (!string.IsNullOrEmpty(spec.Texture)) texture = FlatSpikeAssets.LoadTexture(spec.Texture);
            material.shader = Shader.Find("Universal Render Pipeline/Lit");
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", spec.Color);
            material.SetFloat("_Smoothness", spec.Smoothness);
            material.SetFloat("_Metallic", spec.Metallic);
            material.SetFloat("_SpecularHighlights", 1f);
            material.SetFloat("_EnvironmentReflections", 1f);
            if (texture != null) material.SetTextureScale("_BaseMap", new Vector2(spec.Tiling, spec.Tiling));
            if (spec.Emission.maxColorComponent > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", spec.Emission);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(material);
        }

        /// <summary>"M_Teak.001" -> "M_Teak".</summary>
        public static string CleanSlot(string slot)
        {
            int dot = slot.LastIndexOf('.');
            if (dot > 0)
            {
                bool numeric = true;
                for (int i = dot + 1; i < slot.Length; i++) if (!char.IsDigit(slot[i])) { numeric = false; break; }
                if (numeric) slot = slot.Substring(0, dot);
            }
            return slot.Trim();
        }
    }
}
