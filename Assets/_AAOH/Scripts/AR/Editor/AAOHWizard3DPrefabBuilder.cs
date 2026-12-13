using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AAOH.AR.Editor
{
    /// <summary>
    /// Imports normalized Blender wizard FBX models, creates matching URP Lit materials,
    /// verifies 1.75m upright scale and orientation, and generates Resources prefabs under
    /// Assets/_AAOH/Resources/AAOH/Wizards3D/.
    /// </summary>
    public static class AAOHWizard3DPrefabBuilder
    {
        public const string ModelsFolder = "Assets/_AAOH/Art/Wizards3D/Models";
        public const string MaterialsFolder = "Assets/_AAOH/Art/Wizards3D/Materials";
        public const string PrefabsResourcesFolder = "Assets/_AAOH/Resources/AAOH/Wizards3D";
        public const float TargetWorldHeightMeters = 1.75f;

        private readonly struct MaterialSpec
        {
            public readonly string Name;
            public readonly Color LinearBase;
            public readonly float Metallic;
            public readonly float Roughness;
            public readonly Color LinearEmission;
            public readonly float EmissionStrength;

            public MaterialSpec(
                string name,
                Color linearBase,
                float metallic,
                float roughness,
                Color linearEmission = default,
                float emissionStrength = 0f)
            {
                Name = name;
                LinearBase = linearBase;
                Metallic = metallic;
                Roughness = roughness;
                LinearEmission = linearEmission;
                EmissionStrength = emissionStrength;
            }
        }

        private static readonly string[] GuildSlugs =
        {
            "AQUA",
            "GAMBIT",
            "HOLY_TRINITY",
            "MAGMA",
            "PLASMA",
        };

        private static readonly Dictionary<string, MaterialSpec> Specs = BuildSpecs();

        private static Dictionary<string, MaterialSpec> BuildSpecs()
        {
            var list = new[]
            {
                // Aqua (11)
                new MaterialSpec("Aqua_BeltLeather", new Color(0.16f, 0.11f, 0.08f), 0f, 0.56f),
                new MaterialSpec("Aqua_CyanEye", new Color(0.12f, 0.85f, 1.00f), 0f, 0.20f, new Color(0.08f, 0.80f, 1.00f), 5.0f),
                new MaterialSpec("Aqua_IceCrystal", new Color(0.45f, 0.72f, 0.90f), 0f, 0.10f, new Color(0.12f, 0.78f, 1.00f), 3.2f),
                new MaterialSpec("Aqua_IceTrim", new Color(0.45f, 0.72f, 0.90f), 0f, 0.52f),
                new MaterialSpec("Aqua_NavyInner", new Color(0.04f, 0.07f, 0.16f), 0f, 0.75f),
                new MaterialSpec("Aqua_RoyalBlue", new Color(0.06f, 0.22f, 0.56f), 0f, 0.72f),
                new MaterialSpec("Aqua_Silver", new Color(0.74f, 0.80f, 0.86f), 0.88f, 0.24f),
                new MaterialSpec("Aqua_Skin", new Color(0.76f, 0.51f, 0.36f), 0f, 0.55f),
                new MaterialSpec("Aqua_StaffWood", new Color(0.24f, 0.13f, 0.07f), 0f, 0.62f),
                new MaterialSpec("Aqua_TealStole", new Color(0.08f, 0.42f, 0.68f), 0f, 0.66f),
                new MaterialSpec("Aqua_WhiteHair", new Color(0.86f, 0.88f, 0.91f), 0f, 0.72f),

                // Gambit (12)
                new MaterialSpec("Gambit_CrescentMoon", new Color(1.00f, 0.24f, 0.35f), 0f, 0.25f, new Color(1.00f, 0.24f, 0.35f), 2.8f),
                new MaterialSpec("Gambit_Crimson", new Color(0.50f, 0.065f, 0.12f), 0f, 0.68f),
                new MaterialSpec("Gambit_DarkPants", new Color(0.08f, 0.055f, 0.10f), 0f, 0.78f),
                new MaterialSpec("Gambit_GoldTrim", new Color(0.88f, 0.64f, 0.18f), 0.88f, 0.25f),
                new MaterialSpec("Gambit_IvoryMask", new Color(0.82f, 0.74f, 0.62f), 0f, 0.45f),
                new MaterialSpec("Gambit_MagentaEye", new Color(1.00f, 0.05f, 0.58f), 0f, 0.20f, new Color(1.00f, 0.05f, 0.58f), 4.5f),
                new MaterialSpec("Gambit_PlumCloth", new Color(0.24f, 0.085f, 0.28f), 0f, 0.72f),
                new MaterialSpec("Gambit_RubyGem", new Color(0.95f, 0.10f, 0.24f), 0f, 0.18f, new Color(0.95f, 0.10f, 0.24f), 3.5f),
                new MaterialSpec("Gambit_Skin", new Color(0.76f, 0.54f, 0.38f), 0f, 0.56f),
                new MaterialSpec("Gambit_StaffWood", new Color(0.24f, 0.14f, 0.10f), 0f, 0.62f),
                new MaterialSpec("Gambit_StarGlow", new Color(1.00f, 0.84f, 0.52f), 0f, 0.20f, new Color(1.00f, 0.84f, 0.52f), 3.2f),
                new MaterialSpec("Gambit_Void", new Color(0.02f, 0.01f, 0.03f), 0f, 0.95f),

                // HolyTrinity (9)
                new MaterialSpec("Holy_BlondeHair", new Color(0.86f, 0.74f, 0.46f), 0f, 0.60f),
                new MaterialSpec("Holy_BrownShoes", new Color(0.24f, 0.15f, 0.09f), 0f, 0.58f),
                new MaterialSpec("Holy_DarkEye", new Color(0.12f, 0.08f, 0.06f), 0f, 0.25f),
                new MaterialSpec("Holy_EmeraldSash", new Color(0.06f, 0.45f, 0.22f), 0f, 0.62f),
                new MaterialSpec("Holy_Gold", new Color(0.90f, 0.68f, 0.18f), 0.90f, 0.22f),
                new MaterialSpec("Holy_IvoryRobe", new Color(0.90f, 0.86f, 0.76f), 0f, 0.68f),
                new MaterialSpec("Holy_PureWhite", new Color(0.95f, 0.94f, 0.91f), 0f, 0.62f),
                new MaterialSpec("Holy_RadiantHalo", new Color(1.00f, 0.72f, 0.14f), 0.60f, 0.22f, new Color(1.00f, 0.72f, 0.14f), 3.2f),
                new MaterialSpec("Holy_Skin", new Color(0.82f, 0.62f, 0.48f), 0f, 0.52f),

                // Magma (15)
                new MaterialSpec("Magma_Boot", new Color(0.10f, 0.08f, 0.085f), 0f, 0.55f),
                new MaterialSpec("Magma_CharcoalCloth", new Color(0.085f, 0.075f, 0.085f), 0f, 0.78f),
                new MaterialSpec("Magma_CrimsonRobe", new Color(0.48f, 0.045f, 0.045f), 0f, 0.72f),
                new MaterialSpec("Magma_DarkMetal", new Color(0.14f, 0.11f, 0.11f), 0.75f, 0.36f),
                new MaterialSpec("Magma_EyeGlow", new Color(1.00f, 0.42f, 0.02f), 0f, 0.20f, new Color(1.00f, 0.42f, 0.02f), 10.0f),
                new MaterialSpec("Magma_FlameCore", new Color(1.00f, 0.82f, 0.18f), 0f, 0.15f, new Color(1.00f, 0.82f, 0.18f), 12.0f),
                new MaterialSpec("Magma_FlameOuter", new Color(1.00f, 0.28f, 0.01f), 0f, 0.20f, new Color(1.00f, 0.28f, 0.01f), 7.5f),
                new MaterialSpec("Magma_GoldTrim", new Color(0.86f, 0.60f, 0.14f), 0.88f, 0.28f),
                new MaterialSpec("Magma_HandSkin", new Color(0.62f, 0.38f, 0.27f), 0f, 0.58f),
                new MaterialSpec("Magma_Hood", new Color(0.11f, 0.09f, 0.10f), 0f, 0.75f),
                new MaterialSpec("Magma_Horn", new Color(0.24f, 0.17f, 0.14f), 0f, 0.52f),
                new MaterialSpec("Magma_LavaArmor", new Color(0.24f, 0.17f, 0.16f), 0.68f, 0.32f),
                new MaterialSpec("Magma_RubyGem", new Color(1.00f, 0.22f, 0.02f), 0f, 0.18f, new Color(1.00f, 0.22f, 0.02f), 4.5f),
                new MaterialSpec("Magma_ShadowVoid", new Color(0.005f, 0.004f, 0.005f), 0f, 0.98f),
                new MaterialSpec("Magma_StaffWood", new Color(0.18f, 0.10f, 0.06f), 0f, 0.68f),

                // Plasma (10)
                new MaterialSpec("Plasma_BrownLeather", new Color(0.24f, 0.14f, 0.09f), 0f, 0.58f),
                new MaterialSpec("Plasma_CyanGlow", new Color(0.06f, 0.72f, 1.00f), 0f, 0.15f, new Color(0.06f, 0.72f, 1.00f), 4.5f),
                new MaterialSpec("Plasma_DarkNavy", new Color(0.09f, 0.09f, 0.16f), 0f, 0.72f),
                new MaterialSpec("Plasma_PurpleHorn", new Color(0.30f, 0.15f, 0.50f), 0f, 0.42f),
                new MaterialSpec("Plasma_RoyalPurple", new Color(0.28f, 0.10f, 0.48f), 0f, 0.56f),
                new MaterialSpec("Plasma_ShadowVoid", new Color(0.01f, 0.01f, 0.02f), 0f, 0.98f),
                new MaterialSpec("Plasma_SilverArmor", new Color(0.68f, 0.74f, 0.84f), 0.86f, 0.25f),
                new MaterialSpec("Plasma_Skin", new Color(0.76f, 0.52f, 0.37f), 0f, 0.55f),
                new MaterialSpec("Plasma_StaffShaft", new Color(0.22f, 0.15f, 0.12f), 0f, 0.62f),
                new MaterialSpec("Plasma_TealAccent", new Color(0.05f, 0.30f, 0.60f), 0f, 0.35f, new Color(0.05f, 0.30f, 0.60f), 0.45f),
            };

            var dict = new Dictionary<string, MaterialSpec>(StringComparer.OrdinalIgnoreCase);
            foreach (MaterialSpec spec in list)
            {
                dict[spec.Name] = spec;
            }

            return dict;
        }

        [MenuItem("AAOH/Targeting/Build 3D Wizard Materials & Prefabs", priority = 22)]
        public static void BuildAllWizard3DPrefabs()
        {
            EnsureFolder(MaterialsFolder);
            EnsureFolder(PrefabsResourcesFolder);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (urpLit == null)
            {
                throw new InvalidOperationException("[AAOH Wizard3D] Could not locate URP Lit shader.");
            }

            ColorSpace projectColorSpace = PlayerSettings.colorSpace;
            Dictionary<string, Material> materials = EnsureMaterials(urpLit, projectColorSpace);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            int builtCount = 0;
            foreach (string slug in GuildSlugs)
            {
                string fbxPath = $"{ModelsFolder}/Wizard_{slug}.fbx";
                if (!File.Exists(fbxPath))
                {
                    Debug.LogError($"[AAOH Wizard3D] Missing FBX at '{fbxPath}'.");
                    continue;
                }

                ConfigureFbxImporter(fbxPath, materials);
                GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (modelAsset == null)
                {
                    Debug.LogError($"[AAOH Wizard3D] Failed to load FBX asset at '{fbxPath}'.");
                    continue;
                }

                string prefabPath = $"{PrefabsResourcesFolder}/Wizard_{slug}.prefab";
                GameObject prefabAsset = SaveNormalizedPrefab(modelAsset, prefabPath, slug, materials);
                if (prefabAsset != null)
                {
                    builtCount++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[AAOH Wizard3D] Built {builtCount}/5 normalized 3D wizard prefabs (ColorSpace={projectColorSpace}).");
        }

        private static Dictionary<string, Material> EnsureMaterials(Shader urpLit, ColorSpace colorSpace)
        {
            var created = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, MaterialSpec> kvp in Specs)
            {
                MaterialSpec spec = kvp.Value;
                string matPath = $"{MaterialsFolder}/Mat_{spec.Name}.mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(urpLit) { name = $"Mat_{spec.Name}" };
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                else
                {
                    mat.shader = urpLit;
                }

                // Compensate for Gamma-space Unity lighting without Blender AgX tone-mapping so dark/mid
                // crimson, plum, and cobalt fabrics stay rich and saturated rather than milky.
                Color baseSrgb = spec.LinearBase;
                if (colorSpace == ColorSpace.Gamma)
                {
                    baseSrgb = ToFilmicGamma(spec.LinearBase);
                }
                else
                {
                    baseSrgb = spec.LinearBase.gamma;
                }
                baseSrgb.a = 1f;
                mat.SetColor("_BaseColor", baseSrgb);
                mat.SetColor("_Color", baseSrgb);
                mat.SetFloat("_Metallic", spec.Metallic);
                mat.SetFloat("_Smoothness", Mathf.Clamp01(1f - spec.Roughness));
                mat.SetFloat("_EnvironmentReflections", 1f);
                mat.SetFloat("_SpecularHighlights", 1f);
                mat.SetFloat("_Surface", 0f); // Opaque for crisp depth sorting & 60 FPS mobile fillrate.

                if (spec.EmissionStrength > 0.001f)
                {
                    Color emLinear = NormalizeEmissionForLdrOrHdr(spec.LinearEmission, spec.EmissionStrength);
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", emLinear);
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                else
                {
                    mat.DisableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", Color.black);
                }

                EditorUtility.SetDirty(mat);
                created[spec.Name] = mat;
            }

            return created;
        }

        private static Color ToFilmicGamma(Color linear)
        {
            const float invGamma = 1f / 1.50f;
            return new Color(
                Mathf.Pow(Mathf.Clamp01(linear.r), invGamma),
                Mathf.Pow(Mathf.Clamp01(linear.g), invGamma),
                Mathf.Pow(Mathf.Clamp01(linear.b), invGamma),
                linear.a);
        }

        private static Color NormalizeEmissionForLdrOrHdr(Color linearEm, float strength)
        {
            // Project URP pipeline disables HDR by default (supportsHDR = false).
            // Clamp channel overflow smoothly while preserving chroma hue so runes/eyes glow cleanly without clipping white.
            Color scaled = linearEm * Mathf.Clamp(strength * 0.35f, 0.35f, 1.35f);
            float maxChannel = Mathf.Max(scaled.r, Mathf.Max(scaled.g, scaled.b));
            if (maxChannel > 1.35f)
            {
                float k = 1.35f / maxChannel;
                scaled.r *= k;
                scaled.g *= k;
                scaled.b *= k;
            }

            scaled.a = 1f;
            return scaled;
        }

        private static void ConfigureFbxImporter(string fbxPath, Dictionary<string, Material> materials)
        {
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
            {
                return;
            }

            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.isReadable = false;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.External;
            importer.materialName = ModelImporterMaterialName.BasedOnMaterialName;

            // Bind every expected material by exact Blender material name.
            foreach (KeyValuePair<string, Material> kvp in materials)
            {
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kvp.Key), kvp.Value);
            }

            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
        }

        private static GameObject SaveNormalizedPrefab(
            GameObject modelAsset,
            string prefabPath,
            string slug,
            Dictionary<string, Material> materials)
        {
            var root = new GameObject($"Wizard_{slug}");
            try
            {
                GameObject modelChild = PrefabUtility.InstantiatePrefab(modelAsset) as GameObject;
                if (modelChild == null)
                {
                    modelChild = UnityEngine.Object.Instantiate(modelAsset);
                }

                modelChild.name = "Model";
                modelChild.transform.SetParent(root.transform, false);
                modelChild.transform.localPosition = Vector3.zero;
                modelChild.transform.localRotation = Quaternion.identity;
                modelChild.transform.localScale = Vector3.one;

                // Replace materials explicitly on MeshRenderers and enforce mobile no-shadow rendering.
                MeshRenderer[] renderers = modelChild.GetComponentsInChildren<MeshRenderer>(true);
                int assignedSlots = 0;
                Bounds combined = default;
                bool hasBounds = false;

                for (int i = 0; i < renderers.Length; i++)
                {
                    MeshRenderer mr = renderers[i];
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    mr.lightProbeUsage = LightProbeUsage.Off;
                    mr.reflectionProbeUsage = ReflectionProbeUsage.Off;

                    Material[] shared = mr.sharedMaterials;
                    for (int s = 0; s < shared.Length; s++)
                    {
                        Material cur = shared[s];
                        if (cur == null) continue;
                        string rawName = cur.name.StartsWith("Mat_", StringComparison.OrdinalIgnoreCase)
                            ? cur.name.Substring(4)
                            : cur.name;
                        if (materials.TryGetValue(rawName, out Material mapped))
                        {
                            shared[s] = mapped;
                            assignedSlots++;
                        }
                    }

                    mr.sharedMaterials = shared;
                    if (!hasBounds)
                    {
                        combined = mr.bounds;
                        hasBounds = true;
                    }
                    else
                    {
                        combined.Encapsulate(mr.bounds);
                    }
                }

                // Strip any accidental colliders from imported meshes.
                Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < colliders.Length; i++)
                {
                    UnityEngine.Object.DestroyImmediate(colliders[i]);
                }

                if (hasBounds)
                {
                    // Guard against floating-point drift on floor pivot or height.
                    if (Mathf.Abs(combined.min.y) > 0.002f)
                    {
                        modelChild.transform.localPosition += new Vector3(0f, -combined.min.y, 0f);
                    }

                    if (combined.size.y > 0.01f && Mathf.Abs(combined.size.y - TargetWorldHeightMeters) > 0.005f)
                    {
                        float factor = TargetWorldHeightMeters / combined.size.y;
                        modelChild.transform.localScale *= factor;
                    }

                    Debug.Log(
                        $"[AAOH Wizard3D] Wizard_{slug}: renderers={renderers.Length}, slots={assignedSlots}, " +
                        $"boundsMin={combined.min:F4}, boundsMax={combined.max:F4}, size={combined.size:F4}, " +
                        $"childRot={modelChild.transform.localEulerAngles:F2}");
                }

                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void EnsureFolder(string assetPath)
        {
            string normalized = assetPath.Replace('\\', '/').TrimEnd('/');
            string[] parts = normalized.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }
    }
}
