using System;
using UnityEditor;
using UnityEngine;

namespace AAOH.AR.Editor
{
    /// <summary>
    /// Ensures the temporary opponent wizard texture is automatically imported as a
    /// crisp pixel-art Sprite anchored at its feet (1.75 m tall in world space).
    /// </summary>
    public sealed class TempOpponentSpritePostprocessor : AssetPostprocessor
    {
        public const string WizardSpriteAssetPath = "Assets/_AAOH/Resources/AAOH/TempOpponentWizard.png";
        public const string GuildWizardsFolderPrefix = "Assets/_AAOH/Resources/AAOH/Wizards/";
        private const float TargetWorldHeightMeters = 1.75f;
        private const float FallbackSourcePixelHeight = 870f;

        private void OnPreprocessTexture()
        {
            if (!IsWizardSpritePath(assetPath))
            {
                return;
            }

            if (assetImporter is TextureImporter importer)
            {
                ConfigureImporter(importer);
            }
        }

        public static Sprite EnsureWizardSpriteImported()
        {
            var importer = AssetImporter.GetAtPath(WizardSpriteAssetPath) as TextureImporter;
            if (importer != null && ConfigureImporter(importer))
            {
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(WizardSpriteAssetPath);
        }

        private static bool IsWizardSpritePath(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }

            string normalized = path.Replace('\\', '/');
            if (string.Equals(normalized, WizardSpriteAssetPath, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return normalized.StartsWith(GuildWizardsFolderPrefix, StringComparison.OrdinalIgnoreCase) &&
                   normalized.EndsWith(".png", StringComparison.OrdinalIgnoreCase);
        }

        private static bool ConfigureImporter(TextureImporter importer)
        {
            float sourceHeight = FallbackSourcePixelHeight;
            importer.GetSourceTextureWidthAndHeight(out _, out int detectedHeight);
            if (detectedHeight > 0)
            {
                sourceHeight = detectedHeight;
            }
            float targetPpu = sourceHeight / TargetWorldHeightMeters;
            bool changed = false;

            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }

            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }

            if (Mathf.Abs(importer.spritePixelsPerUnit - targetPpu) > 0.01f)
            {
                importer.spritePixelsPerUnit = targetPpu;
                changed = true;
            }

            if (importer.filterMode != FilterMode.Point)
            {
                importer.filterMode = FilterMode.Point;
                changed = true;
            }

            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }

            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                changed = true;
            }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteAlignment != (int)SpriteAlignment.BottomCenter ||
                Vector2.Distance(settings.spritePivot, new Vector2(0.5f, 0f)) > 0.001f)
            {
                settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                settings.spritePivot = new Vector2(0.5f, 0f);
                importer.SetTextureSettings(settings);
                changed = true;
            }

            return changed;
        }
    }
}
