using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace AAOH.UI.Editor
{
    /// <summary>
    /// Enables Unity's SpriteAtlas V2 packer in EditorSettings and packs all UI icons
    /// (Spells, StatusEffects, Guilds, and 9-sliced/radial UI Sprites) into a single
    /// mobile-compressed SpriteAtlas to minimize UGUI draw calls across EditMode, PlayMode, and mobile builds.
    /// </summary>
    public static class AAOHUISpriteAtlasConfigurator
    {
        public const string AtlasAssetPath = "Assets/_AAOH/UI/AAOH_UI_Atlas.spriteatlasv2";
        private const string LegacyV1AtlasPath = "Assets/_AAOH/UI/AAOH_UI_Atlas.spriteatlas";

        public static readonly string[] PackedFolders =
        {
            "Assets/_AAOH/Art/Spells",
            "Assets/_AAOH/Art/StatusEffects",
            "Assets/_AAOH/Art/Guilds",
            "Assets/_AAOH/UI/Sprites"
        };

        [MenuItem("AAOH/UI/Configure & Pack UI SpriteAtlas", priority = 31)]
        public static SpriteAtlas ConfigureAndPackUIAtlas()
        {
            EnsureUiFolderExists();
            RemoveLegacyV1AtlasIfPresent();

            if (EditorSettings.spritePackerMode != SpritePackerMode.SpriteAtlasV2)
            {
                EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
            }

            var atlasAsset = new SpriteAtlasAsset();
            atlasAsset.SetIncludeInBuild(true);
            atlasAsset.SetIsVariant(false);

            // Disable tight packing and rotation so 9-sliced UI_Card borders and Radial360 fills remain accurate.
            var packingSettings = new SpriteAtlasPackingSettings
            {
                blockOffset = 1,
                padding = 4,
                enableRotation = false,
                enableTightPacking = false,
                enableAlphaDilation = true
            };
            atlasAsset.SetPackingSettings(packingSettings);

            var textureSettings = new SpriteAtlasTextureSettings
            {
                readable = false,
                generateMipMaps = false,
                sRGB = true,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 1
            };
            atlasAsset.SetTextureSettings(textureSettings);

            atlasAsset.SetPlatformSettings(new TextureImporterPlatformSettings
            {
                name = "DefaultTexturePlatform",
                maxTextureSize = 2048,
                textureCompression = TextureImporterCompression.Compressed,
                compressionQuality = 50
            });

            atlasAsset.SetPlatformSettings(CreateMobilePlatformSettings("Android"));
            atlasAsset.SetPlatformSettings(CreateMobilePlatformSettings("iPhone"));

            var packables = new List<Object>(PackedFolders.Length);
            for (int i = 0; i < PackedFolders.Length; i++)
            {
                string folderPath = PackedFolders[i];
                if (!AssetDatabase.IsValidFolder(folderPath))
                {
                    Debug.LogWarning($"[AAOH UI SpriteAtlas] Expected packable folder '{folderPath}' does not exist yet.");
                    continue;
                }

                Object folderObj = AssetDatabase.LoadMainAssetAtPath(folderPath);
                if (folderObj != null)
                {
                    packables.Add(folderObj);
                }
            }

            if (packables.Count > 0)
            {
                atlasAsset.Add(packables.ToArray());
            }

            SpriteAtlasAsset.Save(atlasAsset, AtlasAssetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(AtlasAssetPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);

            SpriteAtlas packedAtlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(AtlasAssetPath);
            if (packedAtlas != null)
            {
                SpriteAtlasUtility.PackAtlases(new[] { packedAtlas }, EditorUserBuildSettings.activeBuildTarget, false);
                SpriteAtlasUtility.CleanupAtlasPacking();
                Debug.Log($"[AAOH UI SpriteAtlas] Configured SpritePackerMode={EditorSettings.spritePackerMode} and packed {packedAtlas.spriteCount} sprites into '{AtlasAssetPath}'.");
            }
            else
            {
                Debug.LogError($"[AAOH UI SpriteAtlas] Failed to load SpriteAtlas after import at '{AtlasAssetPath}'.");
            }

            return packedAtlas;
        }

        private static TextureImporterPlatformSettings CreateMobilePlatformSettings(string platformName)
        {
            return new TextureImporterPlatformSettings
            {
                name = platformName,
                overridden = true,
                maxTextureSize = 2048,
                format = TextureImporterFormat.ASTC_6x6,
                textureCompression = TextureImporterCompression.Compressed,
                compressionQuality = 50
            };
        }

        private static void EnsureUiFolderExists()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_AAOH"))
            {
                AssetDatabase.CreateFolder("Assets", "_AAOH");
            }

            if (!AssetDatabase.IsValidFolder("Assets/_AAOH/UI"))
            {
                AssetDatabase.CreateFolder("Assets/_AAOH", "UI");
            }
        }

        private static void RemoveLegacyV1AtlasIfPresent()
        {
            if (File.Exists(LegacyV1AtlasPath))
            {
                AssetDatabase.DeleteAsset(LegacyV1AtlasPath);
            }
        }
    }
}
