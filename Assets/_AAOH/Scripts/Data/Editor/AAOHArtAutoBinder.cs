using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AAOH.Data.Editor
{
    /// <summary>
    /// Scans Assets/_AAOH/Art/{Guilds,Terrains,Spells,StatusEffects} for user-supplied artwork
    /// following the strict AAOH naming convention, automatically generates color-coded
    /// placeholder sprites/materials for any missing slots, and binds them to Phase 1 SOs.
    /// </summary>
    public static class AAOHArtAutoBinder
    {
        public const string ArtRoot = "Assets/_AAOH/Art";
        public const string GuildsArtFolder = ArtRoot + "/Guilds";
        public const string TerrainsArtFolder = ArtRoot + "/Terrains";
        public const string SpellsArtFolder = ArtRoot + "/Spells";
        public const string StatusArtFolder = ArtRoot + "/StatusEffects";

        public const string PlaceholdersRoot = ArtRoot + "/Placeholders";
        private const string PlaceholderGuildsFolder = PlaceholdersRoot + "/Guilds";
        private const string PlaceholderTerrainsFolder = PlaceholdersRoot + "/Terrains";
        private const string PlaceholderSpellsFolder = PlaceholdersRoot + "/Spells";
        private const string PlaceholderStatusFolder = PlaceholdersRoot + "/StatusEffects";
        private const string PlaceholderMaterialsFolder = PlaceholdersRoot + "/Materials";
        private const string GeneratedTerrainPrefabsFolder = "Assets/_AAOH/Prefabs/Terrains";
        private const string GeneratedVfxPrefabsFolder = "Assets/_AAOH/Prefabs/VFX";
        private const string GeneratedSpellAudioFolder = "Assets/_AAOH/Audio/Spells";
        private const string GeneratedAmbienceAudioFolder = "Assets/_AAOH/Audio/Ambience";

        private const string DataAssetsRoot = "Assets/_AAOH/DataAssets";
        private static readonly string[] ImageExtensions = { ".png", ".jpg", ".jpeg", ".tga" };
        private static readonly string[] AudioExtensions = { ".wav", ".ogg", ".mp3" };

        [MenuItem("AAOH/Phase 1/2. Auto-Bind User Art Assets & Placeholders", priority = 2)]
        public static void BindAllArtAssets()
        {
            EnsureArtFolderStructure();

            int userBound = 0;
            int placeholderBound = 0;

            BindGuilds(ref userBound, ref placeholderBound);
            BindTerrains(ref userBound, ref placeholderBound);
            BindSpells(ref userBound, ref placeholderBound);
            BindStatusEffects(ref userBound, ref placeholderBound);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                $"[AAOH Art Auto-Binder] Bound artwork across 55 canonical assets " +
                $"(User Art: {userBound}, Color-Coded Placeholders: {placeholderBound}).");
        }

        [MenuItem("AAOH/Phase 1/Ensure Art Intake Folders", priority = 4)]
        public static void EnsureArtFolderStructure()
        {
            EnsureFolder("Assets", "_AAOH");
            EnsureFolder("Assets/_AAOH", "Art");
            EnsureFolder(ArtRoot, "Guilds");
            EnsureFolder(ArtRoot, "Terrains");
            EnsureFolder(ArtRoot, "Spells");
            EnsureFolder(ArtRoot, "StatusEffects");
            EnsureFolder(ArtRoot, "Placeholders");
            EnsureFolder(PlaceholdersRoot, "Guilds");
            EnsureFolder(PlaceholdersRoot, "Terrains");
            EnsureFolder(PlaceholdersRoot, "Spells");
            EnsureFolder(PlaceholdersRoot, "StatusEffects");
            EnsureFolder(PlaceholdersRoot, "Materials");
        }

        private static void BindGuilds(ref int userBound, ref int placeholderBound)
        {
            foreach (GuildSO guild in LoadAssetsInFolder<GuildSO>(DataAssetsRoot + "/Guilds"))
            {
                string expectedName = $"Icon_Guild_{guild.GuildId}";
                Sprite userSprite = TryFindAndImportUserSprite(GuildsArtFolder, expectedName);
                Sprite finalSprite = userSprite;

                if (userSprite != null)
                {
                    userBound++;
                }
                else
                {
                    string phPath = $"{PlaceholderGuildsFolder}/PH_{expectedName}.png";
                    finalSprite = EnsureGeneratedPlaceholderSprite(
                        phPath, 128, 128, guild.ThemeColor, guild.AccentColor, pattern: 1);
                    placeholderBound++;
                }

                var so = new SerializedObject(guild);
                so.FindProperty("icon").objectReferenceValue = finalSprite;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(guild);
            }
        }

        private static void BindTerrains(ref int userBound, ref int placeholderBound)
        {
            foreach (TerrainSO terrain in LoadAssetsInFolder<TerrainSO>(DataAssetsRoot + "/Terrains"))
            {
                string thumbName = $"Thumb_Terrain_{terrain.TerrainId}";
                Sprite userThumb = TryFindAndImportUserSprite(TerrainsArtFolder, thumbName);
                Sprite finalThumb = userThumb;

                if (userThumb != null)
                {
                    userBound++;
                }
                else
                {
                    string phPath = $"{PlaceholderTerrainsFolder}/PH_{thumbName}.png";
                    finalThumb = EnsureGeneratedPlaceholderSprite(
                        phPath, 256, 128, terrain.AmbientColor, Color.Lerp(terrain.AmbientColor, Color.black, 0.45f), pattern: 2);
                    placeholderBound++;
                }

                // Optional user terrain prefab / material / ground texture / ambience clip
                GameObject userPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{TerrainsArtFolder}/Prefab_Terrain_{terrain.TerrainId}.prefab")
                    ?? AssetDatabase.LoadAssetAtPath<GameObject>($"{GeneratedTerrainPrefabsFolder}/Prefab_Terrain_{terrain.TerrainId}.prefab");
                Material userMat = AssetDatabase.LoadAssetAtPath<Material>($"{TerrainsArtFolder}/Mat_Terrain_{terrain.TerrainId}.mat");
                Texture2D userGroundTex = TryFindUserTexture(TerrainsArtFolder, $"Tex_Terrain_{terrain.TerrainId}");
                AudioClip ambientClip = TryFindAudioClip(TerrainsArtFolder, $"AMB_Terrain_{terrain.TerrainId}")
                    ?? AssetDatabase.LoadAssetAtPath<AudioClip>(ResolveDefaultAmbiencePath(terrain));

                Material finalMat = userMat;
                if (finalMat == null)
                {
                    string matPath = $"{PlaceholderMaterialsFolder}/Mat_Placeholder_{terrain.TerrainId}.mat";
                    finalMat = EnsurePlaceholderTerrainMaterial(matPath, terrain.AmbientColor, userGroundTex);
                }

                var so = new SerializedObject(terrain);
                so.FindProperty("thumbnail").objectReferenceValue = finalThumb;
                so.FindProperty("groundMaterial").objectReferenceValue = finalMat;
                if (userPrefab != null)
                {
                    so.FindProperty("arenaVisualPrefab").objectReferenceValue = userPrefab;
                }
                if (ambientClip != null)
                {
                    so.FindProperty("ambientLoopSfx").objectReferenceValue = ambientClip;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(terrain);
            }
        }

        private static void BindSpells(ref int userBound, ref int placeholderBound)
        {
            foreach (SpellSO spell in LoadAssetsInFolder<SpellSO>(DataAssetsRoot + "/Spells"))
            {
                string iconName = $"Icon_Spell_{spell.SpellId}";
                Sprite userIcon = TryFindAndImportUserSprite(SpellsArtFolder, iconName);
                Sprite finalIcon = userIcon;

                if (userIcon != null)
                {
                    userBound++;
                }
                else
                {
                    string phPath = $"{PlaceholderSpellsFolder}/PH_{iconName}.png";
                    Color secondary = Color.Lerp(spell.AccentColor, Color.white, 0.35f);
                    finalIcon = EnsureGeneratedPlaceholderSprite(phPath, 128, 128, spell.AccentColor, secondary, pattern: 3);
                    placeholderBound++;
                }

                string familySuffix = ResolveElementFamilySuffix(spell);
                GameObject userVfx = AssetDatabase.LoadAssetAtPath<GameObject>($"{SpellsArtFolder}/VFX_Spell_{spell.SpellId}.prefab")
                    ?? AssetDatabase.LoadAssetAtPath<GameObject>($"{GeneratedVfxPrefabsFolder}/VFX_Element_{familySuffix}.prefab");
                AudioClip castClip = TryFindAudioClip(SpellsArtFolder, $"SFX_Cast_{spell.SpellId}")
                    ?? AssetDatabase.LoadAssetAtPath<AudioClip>($"{GeneratedSpellAudioFolder}/SFX_Cast_{familySuffix}.wav");
                AudioClip impactClip = TryFindAudioClip(SpellsArtFolder, $"SFX_Impact_{spell.SpellId}")
                    ?? AssetDatabase.LoadAssetAtPath<AudioClip>($"{GeneratedSpellAudioFolder}/SFX_Impact_{familySuffix}.wav");

                var so = new SerializedObject(spell);
                so.FindProperty("icon").objectReferenceValue = finalIcon;
                if (userVfx != null)
                {
                    so.FindProperty("vfxPrefab").objectReferenceValue = userVfx;
                }
                if (castClip != null)
                {
                    so.FindProperty("castSfx").objectReferenceValue = castClip;
                }
                if (impactClip != null)
                {
                    so.FindProperty("impactSfx").objectReferenceValue = impactClip;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(spell);
            }
        }

        private static void BindStatusEffects(ref int userBound, ref int placeholderBound)
        {
            foreach (StatusEffectSO status in LoadAssetsInFolder<StatusEffectSO>(DataAssetsRoot + "/StatusEffects"))
            {
                string iconName = $"Icon_Status_{status.StatusId}";
                Sprite userIcon = TryFindAndImportUserSprite(StatusArtFolder, iconName);
                Sprite finalIcon = userIcon;

                if (userIcon != null)
                {
                    userBound++;
                }
                else
                {
                    string phPath = $"{PlaceholderStatusFolder}/PH_{iconName}.png";
                    Color secondary = status.IsDebuff ? new Color(0.18f, 0.05f, 0.08f, 1f) : new Color(0.90f, 0.98f, 1f, 1f);
                    finalIcon = EnsureGeneratedPlaceholderSprite(phPath, 96, 96, status.BadgeColor, secondary, pattern: 0);
                    placeholderBound++;
                }

                var so = new SerializedObject(status);
                so.FindProperty("icon").objectReferenceValue = finalIcon;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(status);
            }
        }

        private static Sprite TryFindAndImportUserSprite(string folder, string baseFileName)
        {
            for (int i = 0; i < ImageExtensions.Length; i++)
            {
                string candidate = $"{folder}/{baseFileName}{ImageExtensions[i]}";
                if (!File.Exists(candidate))
                {
                    continue;
                }

                AssetDatabase.ImportAsset(candidate, ImportAssetOptions.ForceUpdate);
                var importer = AssetImporter.GetAtPath(candidate) as TextureImporter;
                if (importer != null && (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single))
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                }

                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(candidate);
                if (sprite != null)
                {
                    return sprite;
                }
            }

            return null;
        }

        private static AudioClip TryFindAudioClip(string folder, string baseFileName)
        {
            for (int i = 0; i < AudioExtensions.Length; i++)
            {
                string candidate = $"{folder}/{baseFileName}{AudioExtensions[i]}";
                if (File.Exists(candidate))
                {
                    AssetDatabase.ImportAsset(candidate, ImportAssetOptions.ForceUpdate);
                    return AssetDatabase.LoadAssetAtPath<AudioClip>(candidate);
                }
            }

            return null;
        }

        private static string ResolveElementFamilySuffix(SpellSO spell)
        {
            return (spell != null ? spell.ResolveVisualFamily() : ElementalVisualFamily.Fire).ToString();
        }

        private static string ResolveDefaultAmbiencePath(TerrainSO terrain)
        {
            if (terrain == null)
            {
                return $"{GeneratedAmbienceAudioFolder}/AMB_VoidShadow.wav";
            }

            switch (terrain.FavoredElement)
            {
                case CombatElement.Fire:
                case CombatElement.Earth:
                case CombatElement.Ground:
                    return $"{GeneratedAmbienceAudioFolder}/AMB_Fire.wav";
                case CombatElement.Water:
                case CombatElement.Ice:
                    return $"{GeneratedAmbienceAudioFolder}/AMB_Water.wav";
                case CombatElement.Wind:
                case CombatElement.Electric:
                case CombatElement.Lightning:
                    return $"{GeneratedAmbienceAudioFolder}/AMB_Wind.wav";
                case CombatElement.Light:
                case CombatElement.Grass:
                    return $"{GeneratedAmbienceAudioFolder}/AMB_HolyNature.wav";
                default:
                    return $"{GeneratedAmbienceAudioFolder}/AMB_VoidShadow.wav";
            }
        }

        private static Texture2D TryFindUserTexture(string folder, string baseFileName)
        {
            for (int i = 0; i < ImageExtensions.Length; i++)
            {
                string candidate = $"{folder}/{baseFileName}{ImageExtensions[i]}";
                if (File.Exists(candidate))
                {
                    AssetDatabase.ImportAsset(candidate, ImportAssetOptions.ForceUpdate);
                    return AssetDatabase.LoadAssetAtPath<Texture2D>(candidate);
                }
            }

            return null;
        }

        private static Sprite EnsureGeneratedPlaceholderSprite(
            string assetPath,
            int width,
            int height,
            Color primary,
            Color secondary,
            int pattern)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            float cx = (width - 1) * 0.5f;
            float cy = (height - 1) * 0.5f;
            float maxR = Mathf.Min(cx, cy);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = (x - cx) / Mathf.Max(1f, cx);
                    float dy = (y - cy) / Mathf.Max(1f, cy);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    Color pixel;

                    if (pattern == 0)
                    {
                        // Circular badge with border ring
                        float alpha = dist <= 0.94f ? 1f : 0f;
                        bool ring = dist > 0.78f && dist <= 0.94f;
                        pixel = ring ? Color.Lerp(primary, Color.white, 0.45f) : Color.Lerp(primary, secondary, dist * 0.65f);
                        pixel.a = alpha;
                    }
                    else if (pattern == 1)
                    {
                        // Guild emblem diamond + border
                        float manhattan = Mathf.Abs(dx) + Mathf.Abs(dy);
                        bool inner = manhattan < 0.72f;
                        bool border = dist > 0.85f && dist <= 0.98f;
                        pixel = border ? secondary : (inner ? Color.Lerp(primary, Color.white, 0.25f) : Color.Lerp(primary, secondary, 0.5f));
                        pixel.a = dist <= 0.98f ? 1f : 0f;
                    }
                    else if (pattern == 2)
                    {
                        // Wide terrain gradient + subtle grid horizon
                        float t = (float)y / Mathf.Max(1, height - 1);
                        pixel = Color.Lerp(secondary, primary, t);
                        if ((x % 32 == 0) || (y % 32 == 0))
                        {
                            pixel = Color.Lerp(pixel, Color.white, 0.14f);
                        }
                        pixel.a = 1f;
                    }
                    else
                    {
                        // Spell rounded square card with central orb motif
                        float corner = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
                        float alpha = corner <= 0.94f ? 1f : 0f;
                        bool orb = dist < 0.46f;
                        pixel = orb
                            ? Color.Lerp(secondary, Color.white, Mathf.Clamp01(1f - dist * 2f) * 0.65f)
                            : Color.Lerp(primary * 0.55f, primary, 1f - corner * 0.4f);
                        pixel.a = alpha;
                    }

                    _ = maxR;
                    tex.SetPixel(x, y, pixel);
                }
            }

            tex.Apply();
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Material EnsurePlaceholderTerrainMaterial(string matPath, Color tint, Texture2D optionalTex)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }

            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", tint);
            }
            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", tint);
            }
            if (optionalTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", optionalTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", optionalTex);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static List<T> LoadAssetsInFolder<T>(string folder) where T : UnityEngine.Object
        {
            var list = new List<T>();
            if (!AssetDatabase.IsValidFolder(folder))
            {
                return list;
            }

            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { folder });
            for (int i = 0; i < guids.Length; i++)
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (asset != null)
                {
                    list.Add(asset);
                }
            }
            return list;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string combined = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(combined))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
