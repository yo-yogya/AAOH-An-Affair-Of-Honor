using System;
using System.IO;
using AAOH.Data;
using UnityEditor;
using UnityEngine;

namespace AAOH.UI.Editor
{
    /// <summary>
    /// Procedural SDF generator for AAOH's bronze-slate AR fantasy RPG UI chrome sprites
    /// and world-space arcane ground rune textures. All UI sprites live under Assets/_AAOH/UI/Sprites/
    /// so AAOHUISpriteAtlasConfigurator packs them cleanly into AAOH_UI_Atlas.spriteatlasv2.
    /// </summary>
    public static class AAOHFantasyArChromeBuilder
    {
        public const string SpriteFolder = "Assets/_AAOH/UI/Sprites";
        public const string RuneTexturePath = "Assets/_AAOH/Art/VFX/Textures/Tex_ArcaneRuneCircle.png";
        public const string RuneMaterialPath = "Assets/_AAOH/Art/VFX/Materials/Mat_ArcaneRuneCircle.mat";

        public const string ObsidianPanelFramePath = SpriteFolder + "/UI_ObsidianPanelFrame.png";
        public const string DetailCardFramePath = SpriteFolder + "/UI_DetailCardFrame.png";
        public const string SpellCardFramePath = SpriteFolder + "/UI_SpellCardFrame.png";
        public const string SpellCardBorderPath = SpriteFolder + "/UI_SpellCardBorder.png";
        public const string SpellCardSelectedFramePath = SpriteFolder + "/UI_SpellCardSelectedFrame.png";
        public const string HexStatusBannerPath = SpriteFolder + "/UI_HexStatusBanner.png";
        public const string TopBadgeBackingPath = SpriteFolder + "/UI_TopBadgeBacking.png";
        public const string DiamondButtonFramePath = SpriteFolder + "/UI_DiamondButtonFrame.png";
        public const string EmblemRingPath = SpriteFolder + "/UI_EmblemRing.png";
        public const string EmblemMaskPath = SpriteFolder + "/UI_EmblemMask.png";
        public const string StarCrestMedallionPath = SpriteFolder + "/UI_StarCrestMedallion.png";
        public const string BarTrackPath = SpriteFolder + "/UI_BarTrackFantasy.png";
        public const string BarFillPath = SpriteFolder + "/UI_BarFillGlossy.png";
        public const string BtnOrangeChamferPath = SpriteFolder + "/UI_BtnOrangeChamfer.png";
        public const string BtnEmeraldRunicPath = SpriteFolder + "/UI_BtnEmeraldRunic.png";
        public const string BtnRoyalPrimaryPath = SpriteFolder + "/UI_BtnRoyalPrimary.png";
        public const string BtnRoyalSecondaryPath = SpriteFolder + "/UI_BtnRoyalSecondary.png";
        public const string BtnRoyalSlatePath = SpriteFolder + "/UI_BtnRoyalSlate.png";
        public const string TitleCrestBannerPath = SpriteFolder + "/UI_TitleCrestBanner.png";
        public const string CompassIconPath = SpriteFolder + "/UI_Icon_Compass.png";
        public const string GearIconPath = SpriteFolder + "/UI_Icon_Gear.png";
        public const string OrbIconPath = SpriteFolder + "/UI_Icon_Orb.png";
        public const string HourglassIconPath = SpriteFolder + "/UI_Icon_Hourglass.png";
        public const string ReadyDotIconPath = SpriteFolder + "/UI_Icon_ReadyDot.png";
        public const string CooldownClockIconPath = SpriteFolder + "/UI_Icon_CooldownClock.png";
        public const string SwordsIconPath = SpriteFolder + "/UI_Icon_Swords.png";
        public const string CrownDualIconPath = SpriteFolder + "/UI_Icon_CrownDual.png";

        public struct ChromeSprites
        {
            public Sprite ObsidianPanelFrame;
            public Sprite DetailCardFrame;
            public Sprite SpellCardFrame;
            public Sprite SpellCardBorder;
            public Sprite SpellCardSelectedFrame;
            public Sprite HexStatusBanner;
            public Sprite TopBadgeBacking;
            public Sprite DiamondButtonFrame;
            public Sprite EmblemRing;
            public Sprite EmblemMask;
            public Sprite StarCrestMedallion;
            public Sprite BarTrack;
            public Sprite BarFill;
            public Sprite BtnOrangeChamfer;
            public Sprite BtnEmeraldRunic;
            public Sprite BtnRoyalPrimary;
            public Sprite BtnRoyalSecondary;
            public Sprite BtnRoyalSlate;
            public Sprite TitleCrestBanner;
            public Sprite CompassIcon;
            public Sprite GearIcon;
            public Sprite OrbIcon;
            public Sprite HourglassIcon;
            public Sprite ReadyDotIcon;
            public Sprite CooldownClockIcon;
            public Sprite SwordsIcon;
            public Sprite CrownDualIcon;
            public Material ArcaneRuneMaterial;
        }

        // Core dark obsidian/slate + metallic steel + gold/cyan RPG palette aligned with mockup
        private static readonly Color32 PanelTopColor = new Color32(20, 30, 44, 236);
        private static readonly Color32 PanelBottomColor = new Color32(10, 15, 22, 240);
        private static readonly Color32 SteelBorder = new Color32(44, 62, 80, 255);
        private static readonly Color32 CyanEdge = new Color32(56, 189, 248, 255);
        private static readonly Color32 GoldHighlight = new Color32(230, 213, 184, 255);
        private static readonly Color32 GoldMid = new Color32(200, 155, 60, 255);
        private static readonly Color32 GoldShadow = new Color32(114, 82, 28, 255);
        private static readonly Color32 GrooveDark = new Color32(7, 10, 16, 252);

        public static ChromeSprites EnsureAllChromeAssets()
        {
            Directory.CreateDirectory(SpriteFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(RuneTexturePath) ?? "Assets/_AAOH/Art/VFX/Textures");
            Directory.CreateDirectory(Path.GetDirectoryName(RuneMaterialPath) ?? "Assets/_AAOH/Art/VFX/Materials");

            ChromeSprites set = default;
            set.ObsidianPanelFrame = BuildAndLoadChamferPanel(
                ObsidianPanelFramePath, 192, 192, chamferPx: 14f, alphaFill: 250,
                border: new Vector4(28f, 28f, 28f, 34f), accentTopRivet: true, brighterRim: false);

            set.DetailCardFrame = BuildAndLoadChamferPanel(
                DetailCardFramePath, 192, 224, chamferPx: 14f, alphaFill: 252,
                border: new Vector4(28f, 32f, 28f, 38f), accentTopRivet: true, brighterRim: true);

            set.SpellCardFrame = BuildAndLoadSpellCardFrame(
                SpellCardFramePath, 128, 160, selected: false,
                border: new Vector4(18f, 22f, 18f, 22f));

            set.SpellCardBorder = BuildAndLoadSpellCardBorder(
                SpellCardBorderPath, 128, 160,
                border: new Vector4(18f, 22f, 18f, 22f));

            set.SpellCardSelectedFrame = BuildAndLoadSpellCardFrame(
                SpellCardSelectedFramePath, 128, 160, selected: true,
                border: new Vector4(18f, 22f, 18f, 22f));

            set.HexStatusBanner = BuildAndLoadHexStatusBanner(HexStatusBannerPath, 256, 64);
            set.TopBadgeBacking = BuildAndLoadTopBadgeBacking(TopBadgeBackingPath, 192, 96);
            set.DiamondButtonFrame = BuildAndLoadDiamondButton(DiamondButtonFramePath, 96, 96);
            set.EmblemRing = BuildAndLoadEmblemRing(EmblemRingPath, 128, 128);
            set.EmblemMask = BuildAndLoadCircleMask(EmblemMaskPath, 128, 128);
            set.StarCrestMedallion = BuildAndLoadStarCrest(StarCrestMedallionPath, 96, 64);
            set.BarTrack = BuildAndLoadBarTrack(BarTrackPath, 96, 32);
            set.BarFill = BuildAndLoadBarFill(BarFillPath, 64, 32);
            set.BtnOrangeChamfer = BuildAndLoadOrangeButton(BtnOrangeChamferPath, 192, 64);
            set.BtnEmeraldRunic = BuildAndLoadEmeraldRunicButton(BtnEmeraldRunicPath, 224, 72);
            set.BtnRoyalPrimary = BuildAndLoadRoyalButton(
                BtnRoyalPrimaryPath, 256, 84,
                new Color32(28, 92, 82, 255), new Color32(15, 56, 52, 255), new Color32(9, 32, 32, 255),
                new Color32(118, 224, 192, 255), addChevronTick: true);
            set.BtnRoyalSecondary = BuildAndLoadRoyalButton(
                BtnRoyalSecondaryPath, 256, 84,
                new Color32(98, 52, 22, 255), new Color32(64, 31, 13, 255), new Color32(34, 16, 8, 255),
                new Color32(240, 184, 96, 255), addChevronTick: false);
            set.BtnRoyalSlate = BuildAndLoadRoyalButton(
                BtnRoyalSlatePath, 256, 84,
                new Color32(26, 37, 54, 255), new Color32(15, 22, 34, 255), new Color32(9, 13, 22, 255),
                new Color32(198, 164, 92, 255), addChevronTick: false);
            set.TitleCrestBanner = BuildAndLoadTitleCrestBanner(TitleCrestBannerPath, 440, 96);

            set.CompassIcon = BuildAndLoadCompassIcon(CompassIconPath, 64, 64);
            set.GearIcon = BuildAndLoadGearIcon(GearIconPath, 64, 64);
            set.OrbIcon = BuildAndLoadOrbIcon(OrbIconPath, 64, 64);
            set.HourglassIcon = BuildAndLoadHourglassIcon(HourglassIconPath, 64, 64);
            set.ReadyDotIcon = BuildAndLoadReadyDotIcon(ReadyDotIconPath, 32, 32);
            set.CooldownClockIcon = LoadOrFallbackClockIcon(CooldownClockIconPath);
            set.SwordsIcon = BuildAndLoadSwordsIcon(SwordsIconPath, 64, 64);
            set.CrownDualIcon = BuildAndLoadCrownDualIcon(CrownDualIconPath, 64, 64);

            set.ArcaneRuneMaterial = BuildOrUpdateArcaneRuneMaterial();

            EnsureResourceSpriteImported("Assets/_AAOH/Resources/AAOH/UI/aqua-crest.png");
            EnsureResourceSpriteImported("Assets/_AAOH/Resources/AAOH/UI/icon-signal.png");
            Sprite signalSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_AAOH/Resources/AAOH/UI/icon-signal.png");

            PublishRuntimeThemeChromeAsset(set, signalSprite);

            AssetDatabase.SaveAssets();
            return set;
        }

        private static void PublishRuntimeThemeChromeAsset(ChromeSprites set, Sprite signalSprite)
        {
            const string assetFolder = "Assets/_AAOH/Resources/AAOH/UI";
            const string assetPath = assetFolder + "/AAOHThemeChrome.asset";
            Directory.CreateDirectory(assetFolder);

            AAOHThemeChromeSO chromeAsset = AssetDatabase.LoadAssetAtPath<AAOHThemeChromeSO>(assetPath);
            if (chromeAsset == null)
            {
                chromeAsset = ScriptableObject.CreateInstance<AAOHThemeChromeSO>();
                AssetDatabase.CreateAsset(chromeAsset, assetPath);
            }

            chromeAsset.obsidianPanelFrame = set.ObsidianPanelFrame;
            chromeAsset.detailCardFrame = set.DetailCardFrame;
            chromeAsset.topBadgeBacking = set.TopBadgeBacking;
            chromeAsset.diamondButtonFrame = set.DiamondButtonFrame;
            chromeAsset.starCrestMedallion = set.StarCrestMedallion;
            chromeAsset.btnRoyalPrimary = set.BtnRoyalPrimary;
            chromeAsset.btnRoyalSecondary = set.BtnRoyalSecondary;
            chromeAsset.btnRoyalSlate = set.BtnRoyalSlate;
            chromeAsset.btnEmeraldRunic = set.BtnEmeraldRunic;
            chromeAsset.btnOrangeChamfer = set.BtnOrangeChamfer;
            chromeAsset.crownDualIcon = set.CrownDualIcon;
            chromeAsset.swordsIcon = set.SwordsIcon;
            chromeAsset.gearIcon = set.GearIcon;
            chromeAsset.signalIcon = signalSprite;
            EditorUtility.SetDirty(chromeAsset);
        }

        private static Sprite BuildAndLoadChamferPanel(
            string path,
            int w,
            int h,
            float chamferPx,
            byte alphaFill,
            Vector4 border,
            bool accentTopRivet,
            bool brighterRim)
        {
            var pixels = new Color32[w * h];
            float hw = (w - 4f) * 0.5f;
            float hh = (h - 4f) * 0.5f;
            float cx = (w - 1f) * 0.5f;
            float cy = (h - 1f) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                float tY = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float px = x - cx;
                    float py = y - cy;
                    float dOuter = SdChamferBox(px, py, hw, hh, chamferPx);

                    Color32 col = new Color32(0, 0, 0, 0);
                    if (dOuter <= 1.25f)
                    {
                        float cov = Mathf.Clamp01(1.25f - dOuter);

                        if (dOuter > -1.4f)
                        {
                            // Outer dark crisp outline
                            col = GrooveDark;
                        }
                        else if (dOuter > -4.6f)
                        {
                            // Beveled bronze-gold frame
                            float rimT = Mathf.Clamp01((tY * 0.6f) + (brighterRim ? 0.35f : 0.15f));
                            col = Lerp32(GoldShadow, brighterRim ? GoldHighlight : GoldMid, rimT);
                            if (dOuter > -2.5f && dOuter < -1.8f)
                            {
                                col = Lerp32(col, GoldHighlight, 0.55f);
                            }
                        }
                        else if (dOuter > -6.5f)
                        {
                            // Inner recessed groove + thin hairline highlight
                            col = dOuter > -5.5f ? GrooveDark : new Color32(62, 74, 90, 220);
                        }
                        else
                        {
                            // Translucent obsidian glass body with vertical vignette
                            Color32 fill = Lerp32(PanelBottomColor, PanelTopColor, tY);
                            fill.a = alphaFill;
                            col = fill;
                        }

                        // Subtle center top gold diamond notch
                        if (accentTopRivet && Mathf.Abs(px) < 10f && py > hh - 10f && py < hh + 1f)
                        {
                            float rivetD = (Mathf.Abs(px) + Mathf.Abs(py - (hh - 3.5f))) - 5.5f;
                            if (rivetD <= 0.5f)
                            {
                                col = rivetD > -1.2f ? GrooveDark : GoldHighlight;
                            }
                        }

                        col.a = (byte)Mathf.RoundToInt(col.a * cov);
                    }

                    pixels[y * w + x] = col;
                }
            }

            return SaveSpritePng(path, w, h, pixels, border);
        }

        private static Sprite BuildAndLoadSpellCardFrame(string path, int w, int h, bool selected, Vector4 border)
        {
            var pixels = new Color32[w * h];
            float hw = (w - 4f) * 0.5f;
            float hh = (h - 4f) * 0.5f;
            float cx = (w - 1f) * 0.5f;
            float cy = (h - 1f) * 0.5f;

            Color32 rimA = selected ? new Color32(28, 175, 130, 255) : GoldShadow;
            Color32 rimB = selected ? new Color32(130, 255, 210, 255) : GoldHighlight;

            for (int y = 0; y < h; y++)
            {
                float tY = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float px = x - cx;
                    float py = y - cy;
                    float d = SdChamferBox(px, py, hw, hh, 8f);
                    Color32 col = new Color32(0, 0, 0, 0);

                    if (d <= 1.2f)
                    {
                        float cov = Mathf.Clamp01(1.2f - d);
                        if (d > -1.3f)
                        {
                            col = GrooveDark;
                        }
                        else if (d > -4.0f)
                        {
                            col = Lerp32(rimA, rimB, Mathf.Clamp01(0.35f + tY * 0.65f));
                        }
                        else if (d > -5.5f)
                        {
                            col = GrooveDark;
                        }
                        else
                        {
                            Color32 bgBottom = selected ? new Color32(14, 36, 40, 252) : new Color32(13, 18, 27, 250);
                            Color32 bgTop = selected ? new Color32(24, 54, 58, 252) : new Color32(25, 33, 46, 250);
                            col = Lerp32(bgBottom, bgTop, tY);

                            // Subtle horizontal divider shelf separating art & bottom label tray (~32% from bottom)
                            float sepY = -hh + (h * 0.30f);
                            if (Mathf.Abs(py - sepY) < 1.1f && Mathf.Abs(px) < hw - 8f)
                            {
                                col = Lerp32(col, rimB, 0.5f);
                            }
                        }

                        col.a = (byte)Mathf.RoundToInt(col.a * cov);
                    }

                    pixels[y * w + x] = col;
                }
            }

            return SaveSpritePng(path, w, h, pixels, border);
        }

        private static Sprite BuildAndLoadSpellCardBorder(string path, int w, int h, Vector4 border)
        {
            var pixels = new Color32[w * h];
            float hw = (w - 4f) * 0.5f;
            float hh = (h - 4f) * 0.5f;
            float cx = (w - 1f) * 0.5f;
            float cy = (h - 1f) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                float tY = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float d = SdChamferBox(x - cx, y - cy, hw, hh, 8f);
                    Color32 col = new Color32(0, 0, 0, 0);
                    if (d <= 0.8f && d >= -8.0f)
                    {
                        if (d > -3.2f)
                        {
                            float cov = Mathf.Clamp01(0.8f - d);
                            byte lum = (byte)Mathf.RoundToInt(Mathf.Lerp(210f, 255f, tY));
                            col = new Color32(lum, lum, lum, (byte)Mathf.RoundToInt(235f * cov));
                        }
                        else
                        {
                            float inner = Mathf.Clamp01(1f - (-d - 3.2f) / 4.8f);
                            col = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(inner * inner * 52f));
                        }
                    }

                    pixels[y * w + x] = col;
                }
            }

            return SaveSpritePng(path, w, h, pixels, border);
        }

        private static Sprite BuildAndLoadHexStatusBanner(string path, int w, int h)
        {
            var pixels = new Color32[w * h];
            float cx = (w - 1f) * 0.5f;
            float hh = h - 4f;
            float slope = hh * 0.85f;
            float halfTopW = w * 0.48f;

            for (int y = 0; y < h; y++)
            {
                float distFromTop = (h - 1f) - y;
                float insetAtY = Mathf.Clamp(distFromTop, 0f, slope) * 0.62f;
                float halfWAtY = Mathf.Max(8f, halfTopW - insetAtY);

                for (int x = 0; x < w; x++)
                {
                    float ax = Mathf.Abs(x - cx);
                    float dSide = ax - halfWAtY;
                    float dBottom = 3f - y;
                    float d = Mathf.Max(dSide, dBottom);

                    Color32 col = new Color32(0, 0, 0, 0);
                    if (d <= 1.2f && y <= h - 1)
                    {
                        float cov = Mathf.Clamp01(1.2f - d);
                        if (d > -1.3f)
                        {
                            col = GrooveDark;
                        }
                        else if (d > -3.6f)
                        {
                            col = GoldMid; // Crisp gold trim matching mockup
                        }
                        else if (d > -5.0f)
                        {
                            col = Lerp32(SteelBorder, CyanEdge, 0.25f);
                        }
                        else
                        {
                            col = Lerp32(PanelBottomColor, PanelTopColor, y / (float)h);
                        }
                        col.a = (byte)Mathf.RoundToInt(col.a * cov);
                    }

                    pixels[y * w + x] = col;
                }
            }

            return SaveSpritePng(path, w, h, pixels, new Vector4(48f, 12f, 48f, 6f));
        }

        private static Sprite BuildAndLoadTopBadgeBacking(string path, int w, int h)
        {
            var pixels = new Color32[w * h];
            float hw = (w - 4f) * 0.5f;
            float hh = (h - 4f) * 0.5f;
            float cx = (w - 1f) * 0.5f;
            float cy = (h - 1f) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                float tY = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float d = SdChamferBox(x - cx, y - cy, hw, hh, 10f);
                    Color32 col = new Color32(0, 0, 0, 0);
                    if (d <= 1.2f)
                    {
                        float cov = Mathf.Clamp01(1.2f - d);
                        if (d > -1.2f)
                        {
                            col = GrooveDark;
                        }
                        else if (d > -3.2f)
                        {
                            col = Lerp32(SteelBorder, GoldMid, tY * 0.45f);
                        }
                        else if (d > -4.4f)
                        {
                            col = Lerp32(SteelBorder, CyanEdge, tY * 0.35f);
                        }
                        else
                        {
                            col = Lerp32(PanelBottomColor, PanelTopColor, tY);
                        }
                        col.a = (byte)Mathf.RoundToInt(col.a * cov);
                    }

                    pixels[y * w + x] = col;
                }
            }

            return SaveSpritePng(path, w, h, pixels, new Vector4(22f, 16f, 22f, 16f));
        }

        private static Sprite BuildAndLoadDiamondButton(string path, int w, int h)
        {
            var pixels = new Color32[w * h];
            float hw = (w - 6f) * 0.5f;
            float hh = (h - 6f) * 0.5f;
            float cx = (w - 1f) * 0.5f;
            float cy = (h - 1f) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                float tY = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float d = SdChamferBox(x - cx, y - cy, hw, hh, 10f);
                    Color32 col = new Color32(0, 0, 0, 0);
                    if (d <= 2.5f)
                    {
                        if (d > 0f)
                        {
                            byte shadowA = (byte)Mathf.RoundToInt(Mathf.Clamp01(1f - d / 2.5f) * 125f);
                            col = new Color32(0, 0, 0, shadowA);
                        }
                        else if (d > -1.4f)
                        {
                            col = GrooveDark;
                        }
                        else if (d > -4.4f)
                        {
                            col = Lerp32(SteelBorder, CyanEdge, tY * 0.58f);
                        }
                        else if (d > -6.0f)
                        {
                            col = GrooveDark;
                        }
                        else
                        {
                            col = Lerp32(new Color32(15, 22, 32, 242), new Color32(34, 48, 66, 245), tY);
                        }
                    }

                    pixels[y * w + x] = col;
                }
            }

            return SaveSpritePng(path, w, h, pixels, Vector4.zero);
        }

        private static Sprite BuildAndLoadEmblemRing(string path, int w, int h)
        {
            var pixels = new Color32[w * h];
            float cx = (w - 1f) * 0.5f;
            float cy = (h - 1f) * 0.5f;
            float outerR = Mathf.Min(w, h) * 0.47f;
            float innerR = outerR - 11f;

            for (int y = 0; y < h; y++)
            {
                float tY = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    Color32 col = new Color32(0, 0, 0, 0);

                    if (dist <= outerR + 3f && dist >= innerR - 1.5f)
                    {
                        if (dist > outerR)
                        {
                            float a = Mathf.Clamp01(1f - (dist - outerR) / 3f) * 130f;
                            col = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(a));
                        }
                        else if (dist > outerR - 1.8f || dist < innerR + 1.2f)
                        {
                            col = GrooveDark;
                        }
                        else
                        {
                            float ringT = (dist - innerR) / (outerR - innerR);
                            float ridge = 1f - Mathf.Abs(ringT * 2f - 1f);
                            Color32 gold = Lerp32(GoldShadow, GoldHighlight, Mathf.Clamp01(tY * 0.55f + ridge * 0.55f));
                            col = gold;
                        }
                    }

                    pixels[y * w + x] = col;
                }
            }

            return SaveSpritePng(path, w, h, pixels, Vector4.zero);
        }

        private static Sprite BuildAndLoadCircleMask(string path, int w, int h)
        {
            var pixels = new Color32[w * h];
            float cx = (w - 1f) * 0.5f;
            float cy = (h - 1f) * 0.5f;
            float r = Mathf.Min(w, h) * 0.48f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dist = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    float cov = Mathf.Clamp01(r - dist + 0.5f);
                    pixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(cov * 255f));
                }
            }

            return SaveSpritePng(path, w, h, pixels, Vector4.zero);
        }

        private static Sprite BuildAndLoadStarCrest(string path, int w, int h)
        {
            var pixels = new Color32[w * h];
            float cx = (w - 1f) * 0.5f;
            float cy = h * 0.44f;

            for (int y = 0; y < h; y++)
            {
                float tY = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float px = x - cx;
                    float py = y - cy;
                    // Ornate wide chevron shield crest
                    float dShield = Mathf.Max(
                        Mathf.Abs(px) * 0.52f + Mathf.Abs(py) * 0.92f - 23f,
                        Mathf.Abs(py) - 18f);

                    Color32 col = new Color32(0, 0, 0, 0);
                    if (dShield <= 1.2f)
                    {
                        float cov = Mathf.Clamp01(1.2f - dShield);
                        if (dShield > -1.3f) col = GrooveDark;
                        else if (dShield > -4.2f) col = Lerp32(GoldShadow, GoldHighlight, tY);
                        else if (dShield > -5.8f) col = GrooveDark;
                        else col = new Color32(18, 25, 36, 248);

                        // Inner 5-point star glyph
                        float dStar = SdStar5(px, py, 10.5f, 0.44f);
                        if (dStar <= 0.7f)
                        {
                            Color32 starCol = Lerp32(new Color32(215, 165, 58, 255), new Color32(255, 242, 168, 255), Mathf.Clamp01(0.4f + py / 16f));
                            col = Lerp32(col, starCol, Mathf.Clamp01(0.7f - dStar));
                        }

                        col.a = (byte)Mathf.RoundToInt(col.a * cov);
                    }

                    pixels[y * w + x] = col;
                }
            }

            return SaveSpritePng(path, w, h, pixels, Vector4.zero);
        }

        private static Sprite BuildAndLoadBarTrack(string path, int w, int h)
        {
            var pixels = new Color32[w * h];
            float hw = (w - 4f) * 0.5f;
            float hh = (h - 4f) * 0.5f;
            float cx = (w - 1f) * 0.5f;
            float cy = (h - 1f) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                float tY = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float d = SdChamferBox(x - cx, y - cy, hw, hh, 4f);
                    Color32 col = new Color32(0, 0, 0, 0);
                    if (d <= 1f)
                    {
                        float cov = Mathf.Clamp01(1f - d);
                        if (d > -1.2f) col = GrooveDark;
                        else if (d > -2.6f) col = new Color32(84, 96, 114, 235);
                        else col = Lerp32(new Color32(16, 20, 27, 242), new Color32(28, 34, 44, 242), tY);
                        col.a = (byte)Mathf.RoundToInt(col.a * cov);
                    }

                    pixels[y * w + x] = col;
                }
            }

            return SaveSpritePng(path, w, h, pixels, new Vector4(12f, 8f, 12f, 8f));
        }

        private static Sprite BuildAndLoadBarFill(string path, int w, int h)
        {
            var pixels = new Color32[w * h];
            float hw = (w - 2f) * 0.5f;
            float hh = (h - 2f) * 0.5f;
            float cx = (w - 1f) * 0.5f;
            float cy = (h - 1f) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                float tY = y / (float)(h - 1);
                // Top gloss band fading smoothly toward richer base
                byte lum = (byte)Mathf.RoundToInt(tY > 0.62f ? 255f : Mathf.Lerp(192f, 240f, tY / 0.62f));
                for (int x = 0; x < w; x++)
                {
                    float d = SdChamferBox(x - cx, y - cy, hw, hh, 3f);
                    float cov = Mathf.Clamp01(1f - d);
                    pixels[y * w + x] = new Color32(lum, lum, lum, (byte)Mathf.RoundToInt(cov * 255f));
                }
            }

            return SaveSpritePng(path, w, h, pixels, new Vector4(8f, 6f, 8f, 6f));
        }

        private static Sprite BuildAndLoadOrangeButton(string path, int w, int h)
        {
            return BuildAndLoadRoyalButton(
                path, w, h,
                new Color32(174, 98, 30, 255),
                new Color32(124, 62, 16, 255),
                new Color32(72, 34, 8, 255),
                new Color32(252, 204, 114, 255),
                addChevronTick: false);
        }

        private static Sprite BuildAndLoadEmeraldRunicButton(string path, int w, int h)
        {
            return BuildAndLoadRoyalButton(
                path, w, h,
                new Color32(30, 102, 88, 255),
                new Color32(16, 62, 56, 255),
                new Color32(8, 34, 32, 255),
                new Color32(118, 232, 198, 255),
                addChevronTick: true);
        }

        private static Sprite BuildAndLoadRoyalButton(
            string path,
            int w,
            int h,
            Color32 topGlow,
            Color32 midBody,
            Color32 edgeDeep,
            Color32 innerSheen,
            bool addChevronTick)
        {
            var pixels = new Color32[w * h];
            float hw = (w - 8f) * 0.5f;
            float hh = (h - 8f) * 0.5f;
            float cx = (w - 1f) * 0.5f;
            float cy = (h - 1f) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                float tY = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float px = x - cx;
                    float py = y - cy;
                    float d = SdChamferBox(px, py, hw, hh, 10f);
                    Color32 col = new Color32(0, 0, 0, 0);

                    if (d <= 3.0f)
                    {
                        if (d > 0f)
                        {
                            float shadow = Mathf.Clamp01(1f - d / 3.0f);
                            col = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(shadow * shadow * 145f));
                        }
                        else if (d > -1.3f)
                        {
                            col = GrooveDark;
                        }
                        else if (d > -4.2f)
                        {
                            float bevelT = Mathf.Clamp01(0.25f + tY * 0.75f);
                            col = Lerp32(GoldShadow, GoldHighlight, bevelT);
                            if (d > -2.5f && d < -1.8f)
                            {
                                col = Lerp32(col, GoldHighlight, 0.45f);
                            }
                        }
                        else if (d > -5.5f)
                        {
                            col = GrooveDark;
                        }
                        else if (d > -7.0f)
                        {
                            col = Lerp32(GoldShadow, innerSheen, tY * 0.65f + 0.20f);
                        }
                        else
                        {
                            float radialX = Mathf.Abs(px) / Mathf.Max(1f, hw);
                            Color32 vert = tY > 0.55f
                                ? Lerp32(midBody, topGlow, (tY - 0.55f) / 0.45f)
                                : Lerp32(edgeDeep, midBody, tY / 0.55f);
                            col = Lerp32(vert, edgeDeep, radialX * radialX * 0.45f);

                            if (addChevronTick)
                            {
                                float ax = Mathf.Abs(px) - (hw - 17f);
                                if (Mathf.Abs(ax) < 5.5f && Mathf.Abs(py) < 8f)
                                {
                                    float chevronD = Mathf.Abs(ax + Mathf.Abs(py) * 0.65f - 1.5f);
                                    if (chevronD < 1.25f)
                                    {
                                        col = Lerp32(col, GoldHighlight, 0.78f);
                                    }
                                }
                            }

                            // Subtle antique brass diamond pin at left/right bevel corners (without crossing text)
                            float pinDist = Mathf.Abs(Mathf.Abs(px) - (hw - 10f)) + Mathf.Abs(Mathf.Abs(py) - (hh - 10f));
                            if (pinDist < 3.2f)
                            {
                                col = Lerp32(col, GoldHighlight, 0.85f);
                            }
                        }
                    }

                    pixels[y * w + x] = col;
                }
            }

            return SaveSpritePng(path, w, h, pixels, new Vector4(22f, 12f, 22f, 12f));
        }

        private static Sprite BuildAndLoadTitleCrestBanner(string path, int w, int h)
        {
            var pixels = new Color32[w * h];
            float hw = (w - 8f) * 0.5f;
            float hh = (h - 8f) * 0.5f;
            float cx = (w - 1f) * 0.5f;
            float cy = (h - 1f) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                float tY = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float px = x - cx;
                    float py = y - cy;
                    float d = SdChamferBox(px, py, hw, hh, 16f);
                    Color32 col = new Color32(0, 0, 0, 0);

                    if (d <= 3.0f)
                    {
                        if (d > 0f)
                        {
                            float s = Mathf.Clamp01(1f - d / 3.0f);
                            col = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(s * 140f));
                        }
                        else if (d > -1.4f)
                        {
                            col = GrooveDark;
                        }
                        else if (d > -4.6f)
                        {
                            col = Lerp32(GoldShadow, GoldHighlight, 0.25f + tY * 0.75f);
                        }
                        else if (d > -6.0f)
                        {
                            col = GrooveDark;
                        }
                        else if (d > -7.2f)
                        {
                            col = Lerp32(GoldMid, GoldHighlight, 0.4f);
                        }
                        else
                        {
                            float rx = Mathf.Abs(px) / Mathf.Max(1f, hw);
                            Color32 bg = Lerp32(new Color32(11, 16, 26, 252), new Color32(22, 31, 46, 252), tY);
                            bg = Lerp32(bg, new Color32(7, 10, 17, 252), rx * rx * 0.4f);
                            col = bg;
                        }
                    }

                    pixels[y * w + x] = col;
                }
            }

            return SaveSpritePng(path, w, h, pixels, new Vector4(36f, 20f, 36f, 20f));
        }

        private static Sprite BuildAndLoadCompassIcon(string path, int w, int h)
        {
            const string fetchedSendPath = "Assets/_AAOH/Art/Icons/UI/icon-send.png";
            if (File.Exists(fetchedSendPath))
            {
                return ImportAndCopyIconPng(fetchedSendPath, path);
            }

            var pixels = new Color32[w * h];
            float cx = (w - 1f) * 0.5f;
            float cy = (h - 1f) * 0.5f;

            // Crisp angled navigation pointer pointing upper-right (~40 deg)
            float angle = -0.68f;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float rx = dx * cos - dy * sin;
                    float ry = dx * sin + dy * cos;

                    // Symmetric dart pointing +Y in rotated space
                    float tipDist = 18f - ry;
                    float halfW = tipDist * 0.42f;
                    float notch = ry < -6f ? (-6f - ry) * 1.4f : 0f;
                    bool inside = ry >= -15f && ry <= 18f && Mathf.Abs(rx) <= halfW && (Mathf.Abs(rx) >= notch || ry > -6f);

                    Color32 col = new Color32(0, 0, 0, 0);
                    if (inside)
                    {
                        col = rx < 0f
                            ? new Color32(236, 242, 248, 255)
                            : new Color32(176, 194, 212, 255);
                    }

                    pixels[y * w + x] = col;
                }
            }

            return SaveSpritePng(path, w, h, pixels, Vector4.zero);
        }

        private static Sprite BuildAndLoadGearIcon(string path, int w, int h)
        {
            const string fetchedSettingsPath = "Assets/_AAOH/Art/Icons/UI/icon-settings.png";
            if (File.Exists(fetchedSettingsPath))
            {
                return ImportAndCopyIconPng(fetchedSettingsPath, path);
            }

            var pixels = new Color32[w * h];
            float cx = (w - 1f) * 0.5f;
            float cy = (h - 1f) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float toothWave = Mathf.Clamp01((Mathf.Cos(ang * 8f) + 0.25f) * 2.2f);
                    float outerR = 15.5f + toothWave * 4.5f;
                    float innerHoleR = 6.8f;

                    Color32 col = new Color32(0, 0, 0, 0);
                    float cov = Mathf.Min(Mathf.Clamp01(outerR - r + 0.6f), Mathf.Clamp01(r - innerHoleR + 0.6f));
                    if (cov > 0.01f)
                    {
                        float shade = y / (float)h;
                        col = Lerp32(GoldMid, GoldHighlight, shade);
                        col.a = (byte)Mathf.RoundToInt(cov * 255f);
                    }

                    pixels[y * w + x] = col;
                }
            }

            return SaveSpritePng(path, w, h, pixels, Vector4.zero);
        }

        private static void EnsureResourceSpriteImported(string path)
        {
            if (File.Exists(path))
            {
                ImportSpritePngAtPath(path);
            }
        }

        private static Sprite LoadOrFallbackClockIcon(string path)
        {
            if (File.Exists(path))
            {
                return ImportSpritePngAtPath(path);
            }

            return BuildAndLoadHourglassIcon(path, 64, 64);
        }

        private static Sprite ImportAndCopyIconPng(string sourcePngPath, string destPngPath)
        {
            byte[] bytes = File.ReadAllBytes(sourcePngPath);
            string dir = Path.GetDirectoryName(destPngPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            File.WriteAllBytes(destPngPath, bytes);
            return ImportSpritePngAtPath(destPngPath);
        }

        private static Sprite ImportSpritePngAtPath(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.spriteBorder = Vector4.zero;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.crunchedCompression = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite BuildAndLoadSwordsIcon(string path, int w, int h)
        {
            var pixels = new Color32[w * h];
            float cx = (w - 1f) * 0.5f;
            float cy = (h - 1f) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    Color32 col = new Color32(0, 0, 0, 0);

                    for (int s = -1; s <= 1; s += 2)
                    {
                        // Symmetric crossed blades tilted ±40 deg
                        float ang = s * 0.72f;
                        float c = Mathf.Cos(ang);
                        float si = Mathf.Sin(ang);
                        float rx = dx * c - dy * si;
                        float ry = dx * si + dy * c;

                        bool inBlade = ry >= -7f && ry <= 21f && Mathf.Abs(rx) <= (ry > 14f ? (21f - ry) * 0.56f : 3.4f);
                        bool inGuard = Mathf.Abs(ry - (-7f)) <= 2.2f && Mathf.Abs(rx) <= 8.4f;
                        bool inHilt = ry >= -17f && ry < -7f && Mathf.Abs(rx) <= 2.0f;
                        bool inPommel = (rx * rx + (ry + 18.5f) * (ry + 18.5f)) <= 7.5f;

                        if (inGuard || inPommel)
                        {
                            col = rx < 0 ? GoldHighlight : GoldMid;
                        }
                        else if (inHilt)
                        {
                            col = new Color32(138, 86, 44, 255);
                        }
                        else if (inBlade)
                        {
                            col = rx < 0f
                                ? new Color32(240, 246, 254, 255)
                                : new Color32(174, 194, 214, 255);
                        }
                    }

                    pixels[y * w + x] = col;
                }
            }

            return SaveSpritePng(path, w, h, pixels, Vector4.zero);
        }

        private static Sprite BuildAndLoadCrownDualIcon(string path, int w, int h)
        {
            var pixels = new Color32[w * h];
            float cx = (w - 1f) * 0.5f;
            float cy = (h - 1f) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    Color32 col = new Color32(0, 0, 0, 0);

                    bool inBand = dy >= -14f && dy <= -7f && Mathf.Abs(dx) <= 18f;
                    float crownTop = -7f + 19f * Mathf.Clamp01(1f - Mathf.Abs(Mathf.Abs(dx) - 0f) / 7.5f);
                    float sidePeak = -7f + 15f * Mathf.Clamp01(1f - Mathf.Abs(Mathf.Abs(dx) - 14f) / 5.5f);
                    float roof = Mathf.Max(crownTop, sidePeak);
                    bool inBody = dy >= -7f && dy <= roof && Mathf.Abs(dx) <= (17.5f + (dy + 7f) * 0.16f);

                    if (inBand || inBody)
                    {
                        float t = Mathf.Clamp01((dy + 12f) / 24f);
                        col = Lerp32(GoldShadow, GoldHighlight, t);
                        if (dy >= -10f && dy <= -7.5f && Mathf.Abs(dx) < 13f)
                        {
                            col = GoldShadow;
                        }
                    }

                    // Tip jewels
                    if ((dx * dx + (dy - 11.5f) * (dy - 11.5f)) <= 5.5f ||
                        ((Mathf.Abs(dx) - 13.5f) * (Mathf.Abs(dx) - 13.5f) + (dy - 8.5f) * (dy - 8.5f)) <= 4.5f)
                    {
                        col = new Color32(255, 224, 148, 255);
                    }

                    // Central teal-sapphire crown gem
                    if (dx * dx + (dy + 1f) * (dy + 1f) <= 7.5f)
                    {
                        col = new Color32(82, 224, 212, 255);
                    }

                    pixels[y * w + x] = col;
                }
            }

            return SaveSpritePng(path, w, h, pixels, Vector4.zero);
        }

        private static Sprite BuildAndLoadOrbIcon(string path, int w, int h)
        {
            var pixels = new Color32[w * h];
            float cx = (w - 1f) * 0.5f;
            float cy = (h - 1f) * 0.5f;
            float rOuter = 20f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    Color32 col = new Color32(0, 0, 0, 0);

                    if (dist <= rOuter + 1.5f)
                    {
                        float cov = Mathf.Clamp01(rOuter - dist + 0.6f);
                        float nx = dx / rOuter;
                        float ny = dy / rOuter;
                        float spec = Mathf.Exp(-((nx + 0.32f) * (nx + 0.32f) + (ny - 0.36f) * (ny - 0.36f)) * 9f);
                        float core = Mathf.Clamp01(1f - dist / rOuter);

                        Color32 baseCol = Lerp32(new Color32(12, 92, 185, 255), new Color32(82, 212, 255, 255), core);
                        baseCol = Lerp32(baseCol, new Color32(242, 252, 255, 255), spec * 0.9f);
                        if (dist > rOuter - 2f)
                        {
                            baseCol = new Color32(20, 48, 84, 255);
                        }

                        baseCol.a = (byte)Mathf.RoundToInt(cov * 255f);
                        col = baseCol;
                    }

                    pixels[y * w + x] = col;
                }
            }

            return SaveSpritePng(path, w, h, pixels, Vector4.zero);
        }

        private static Sprite BuildAndLoadHourglassIcon(string path, int w, int h)
        {
            var pixels = new Color32[w * h];
            float cx = (w - 1f) * 0.5f;
            float cy = (h - 1f) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float px = Mathf.Abs(x - cx);
                    float py = y - cy;
                    float apy = Mathf.Abs(py);
                    Color32 col = new Color32(0, 0, 0, 0);

                    // Top & bottom bronze caps
                    if (apy >= 16f && apy <= 20f && px <= 14.5f)
                    {
                        col = Lerp32(GoldShadow, GoldHighlight, y / (float)h);
                    }
                    else if (apy < 16f)
                    {
                        float bulbWidth = 2.5f + (apy / 16f) * 10.5f;
                        if (px <= bulbWidth)
                        {
                            bool isSand = (py < -2f && py > -15f && px <= bulbWidth - 2.2f) ||
                                          (py > 0f && py < 8f && px <= (py / 8f) * 6.5f);
                            if (px > bulbWidth - 2.2f)
                            {
                                col = GoldMid;
                            }
                            else if (isSand)
                            {
                                col = new Color32(236, 198, 108, 255);
                            }
                            else
                            {
                                col = new Color32(94, 128, 152, 165);
                            }
                        }
                    }

                    pixels[y * w + x] = col;
                }
            }

            return SaveSpritePng(path, w, h, pixels, Vector4.zero);
        }

        private static Sprite BuildAndLoadReadyDotIcon(string path, int w, int h)
        {
            var pixels = new Color32[w * h];
            float cx = (w - 1f) * 0.5f;
            float cy = (h - 1f) * 0.5f;
            float r = 11.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    Color32 col = new Color32(0, 0, 0, 0);

                    if (dist <= r + 1f)
                    {
                        float cov = Mathf.Clamp01(r - dist + 0.6f);
                        col = dist > r - 2f
                            ? new Color32(12, 46, 24, 255)
                            : Lerp32(new Color32(34, 196, 92, 255), new Color32(138, 255, 168, 255), Mathf.Clamp01(0.5f + dy / (2f * r)));
                        col.a = (byte)Mathf.RoundToInt(cov * 255f);
                    }

                    pixels[y * w + x] = col;
                }
            }

            return SaveSpritePng(path, w, h, pixels, Vector4.zero);
        }

        private static Material BuildOrUpdateArcaneRuneMaterial()
        {
            const int size = 512;
            var pixels = new Color32[size * size];
            float c = (size - 1f) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - c) / c;
                    float dy = (y - c) / c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);

                    float alpha = 0f;
                    if (r < 0.98f)
                    {
                        // Outer double circle rings
                        alpha += Mathf.Exp(-Mathf.Pow((r - 0.88f) / 0.018f, 2f)) * 0.95f;
                        alpha += Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.012f, 2f)) * 0.75f;
                        // Mid ring + tick notches
                        alpha += Mathf.Exp(-Mathf.Pow((r - 0.56f) / 0.014f, 2f)) * 0.70f;
                        float tickBand = Mathf.Exp(-Mathf.Pow((r - 0.83f) / 0.032f, 2f));
                        float ticks = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(ang * 16f)), 6f);
                        alpha += tickBand * ticks * 0.85f;
                        // Rotating square star geometry
                        float sq1 = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) - 0.53f;
                        float rx = dx * 0.7071f - dy * 0.7071f;
                        float ry = dx * 0.7071f + dy * 0.7071f;
                        float sq2 = Mathf.Max(Mathf.Abs(rx), Mathf.Abs(ry)) - 0.53f;
                        alpha += Mathf.Exp(-Mathf.Pow(sq1 / 0.015f, 2f)) * 0.55f;
                        alpha += Mathf.Exp(-Mathf.Pow(sq2 / 0.015f, 2f)) * 0.55f;
                        // Soft ambient floor glow (subtle so floor texture & rune rings remain crisp)
                        alpha += Mathf.Clamp01(1f - r / 0.95f) * 0.04f;
                    }

                    alpha = Mathf.Clamp01(alpha);
                    Color32 tint = Lerp32(new Color32(120, 218, 255, 255), new Color32(255, 214, 138, 255), Mathf.Clamp01(r));
                    tint.a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = tint;
                }
            }

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(RuneTexturePath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(RuneTexturePath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(RuneTexturePath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }

            Texture2D runeTex = AssetDatabase.LoadAssetAtPath<Texture2D>(RuneTexturePath);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(RuneMaterialPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shader == null)
                {
                    shader = Shader.Find("Universal Render Pipeline/Unlit");
                }
                if (shader == null)
                {
                    shader = Shader.Find("Sprites/Default");
                }

                mat = new Material(shader);
                mat.name = "Mat_ArcaneRuneCircle";
                AssetDatabase.CreateAsset(mat, RuneMaterialPath);
            }

            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f); // Transparent
            }
            if (mat.HasProperty("_Blend"))
            {
                mat.SetFloat("_Blend", 0f); // Alpha blend (prevents additive whiteout)
            }
            if (mat.HasProperty("_SrcBlend"))
            {
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            }
            if (mat.HasProperty("_DstBlend"))
            {
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            }
            if (mat.HasProperty("_ZWrite"))
            {
                mat.SetFloat("_ZWrite", 0f);
            }
            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", runeTex);
            }
            if (mat.HasProperty("_MainTex"))
            {
                mat.SetTexture("_MainTex", runeTex);
            }
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", new Color(1f, 0.96f, 0.88f, 0.72f));
            }
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.DisableKeyword("_ADDITIVE");
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Sprite SaveSpritePng(string path, int w, int h, Color32[] pixels, Vector4 border)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.spriteBorder = border;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.crunchedCompression = false;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);

                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static float SdChamferBox(float px, float py, float hw, float hh, float chamfer)
        {
            float ax = Mathf.Abs(px);
            float ay = Mathf.Abs(py);
            float dBox = Mathf.Max(ax - hw, ay - hh);
            float dDiag = ((ax + ay) - (hw + hh - chamfer)) * 0.70710678f;
            return Mathf.Max(dBox, dDiag);
        }

        private static float SdStar5(float px, float py, float r, float rf)
        {
            // Point-up 5-star SDF approximation
            const float k1x = 0.80901699f;
            const float k1y = -0.58778525f;
            const float k2x = -0.80901699f;
            const float k2y = -0.58778525f;

            px = Mathf.Abs(px);
            float d1 = 2f * Mathf.Max(k1x * px + k1y * py, 0f);
            px -= d1 * k1x;
            py -= d1 * k1y;

            float d2 = 2f * Mathf.Max(k2x * px + k2y * py, 0f);
            px -= d2 * k2x;
            py -= d2 * k2y;

            px = Mathf.Abs(px);
            py -= r;

            float bax = rf * -k1y - 0f;
            float bay = rf * k1x - 1f;
            float dot = px * bax + py * bay;
            float ba2 = bax * bax + bay * bay;
            float h = Mathf.Clamp(dot / Mathf.Max(0.0001f, ba2), 0f, r);
            return Mathf.Sqrt((px - bax * h) * (px - bax * h) + (py - bay * h) * (py - bay * h)) * Mathf.Sign(py * bax - px * bay);
        }

        private static Color32 Lerp32(Color32 a, Color32 b, float t)
        {
            t = Mathf.Clamp01(t);
            return new Color32(
                (byte)Mathf.RoundToInt(Mathf.Lerp(a.r, b.r, t)),
                (byte)Mathf.RoundToInt(Mathf.Lerp(a.g, b.g, t)),
                (byte)Mathf.RoundToInt(Mathf.Lerp(a.b, b.b, t)),
                (byte)Mathf.RoundToInt(Mathf.Lerp(a.a, b.a, t)));
        }
    }
}
