using System.IO;
using AAOH.Core;
using AAOH.Data;
using AAOH.Presentation;
using AAOH.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace AAOH.Tests.Editor
{
    public sealed class AAOHMainMenuTests
    {
        private Scene _previousScene;
        private bool _hadPreviousScene;

        [SetUp]
        public void SetUp()
        {
            _previousScene = SceneManager.GetActiveScene();
            _hadPreviousScene = _previousScene.IsValid() && !string.IsNullOrEmpty(_previousScene.path);
            AAOHPlayerPreferences.ResetAllPreferences();
        }

        [TearDown]
        public void TearDown()
        {
            AAOHPlayerPreferences.ResetAllPreferences();
            if (_hadPreviousScene && File.Exists(_previousScene.path))
            {
                EditorSceneManager.OpenScene(_previousScene.path, OpenSceneMode.Single);
            }
            else
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void SolsticeCourt_HasAllModulesReliefAndMobileTextureOverrides()
        {
            const string folder = "Assets/_AAOH/Art/Solstice/";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "SolsticeCourt.prefab");
            Assert.IsNotNull(prefab.GetComponent<SolsticeCourt>());
            Assert.IsEmpty(prefab.GetComponentsInChildren<Collider>(true));
            foreach (string module in new[] { "Swallows", "Inscription", "Ecliptic", "Zodiac", "Sky",
                "StandardEast", "StandardWest", "LampEast", "LampWest", "Citadel" })
                Assert.IsNotNull(prefab.transform.Find(module), module);
            int triangles = 0;
            foreach (var renderer in prefab.GetComponentsInChildren<MeshRenderer>())
            {
                Assert.AreEqual(ShadowCastingMode.Off, renderer.shadowCastingMode);
                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                Assert.AreEqual(mesh.subMeshCount, renderer.sharedMaterials.Length);
                for (int i = 0; i < mesh.subMeshCount; ++i)
                {
                    triangles += (int)mesh.GetIndexCount(i) / 3;
                    var shader = renderer.sharedMaterials[i].shader;
                    Assert.AreEqual("AAOH/Solstice Court", shader.name);
                    Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
                }
            }
            Assert.Less(triangles, 65000);
            foreach (string stone in new[] { "Ashlar", "Pavement" })
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(folder + "Materials/" + stone + ".mat");
                foreach (string map in new[] { "_MainTex", "_BumpMap" })
                {
                    var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(m.GetTexture(map)));
                    Assert.IsTrue(importer.mipmapEnabled);
                    Assert.AreEqual(4096, importer.maxTextureSize);
                    foreach (string platform in new[] { "Android", "iPhone" })
                    {
                        var settings = importer.GetPlatformTextureSettings(platform);
                        Assert.IsTrue(settings.overridden);
                        Assert.AreEqual(2048, settings.maxTextureSize);
                    }
                }
            }
        }

        [Test]
        public void MainMenuScene_BuildSettings_3DCourtyard_AndThemeMusic_AreConfigured()
        {
            const string menuScenePath = "Assets/_AAOH/Scenes/AAOH_MainMenu.unity";
            const string battleScenePath = "Assets/_AAOH/Scenes/AAOH_Battle.unity";

            Assert.IsTrue(File.Exists(menuScenePath), "AAOH_MainMenu.unity must exist.");
            Assert.IsTrue(File.Exists(battleScenePath), "AAOH_Battle.unity must exist.");

            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            Assert.GreaterOrEqual(scenes.Length, 2, "Build settings must register MainMenu [0] and Battle [1].");
            Assert.AreEqual(menuScenePath, scenes[0].path);
            Assert.IsTrue(scenes[0].enabled, "AAOH_MainMenu.unity must be enabled at build index 0.");
            Assert.AreEqual(battleScenePath, scenes[1].path);
            Assert.IsTrue(scenes[1].enabled, "AAOH_Battle.unity must be enabled at build index 1.");

            GameObject courtyardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_AAOH/Prefabs/MainMenu/Prefab_MainMenu_Courtyard.prefab");
            Assert.IsNotNull(courtyardPrefab, "3D Main Menu Courtyard prefab must exist.");
            Renderer[] renderers = courtyardPrefab.GetComponentsInChildren<Renderer>(true);
            Assert.Greater(renderers.Length, 10, "3D Main Menu Courtyard must contain procedural geometry.");
            Assert.AreEqual(0, courtyardPrefab.GetComponentsInChildren<Collider>(true).Length,
                "Main Menu Courtyard props must stay collider-free.");
            for (int i = 0; i < renderers.Length; i++)
            {
                Assert.AreEqual(ShadowCastingMode.Off, renderers[i].shadowCastingMode,
                    "Mobile Main Menu prop renderers must keep shadow casting off.");
            }

            AudioClip bgm = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_AAOH/Audio/Music/BGM_MainMenuTheme.wav");
            AudioClip selectSfx = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_AAOH/Audio/SFX/SFX_MenuSelect.wav");
            AudioClip confirmSfx = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_AAOH/Audio/SFX/SFX_MenuConfirm.wav");
            AudioClip backSfx = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_AAOH/Audio/SFX/SFX_MenuBack.wav");
            Assert.IsNotNull(bgm, "Main Menu legendary theme WAV must exist.");
            Assert.AreEqual(2, bgm.channels, "Main Menu theme should be stereo.");
            Assert.AreEqual(44100, bgm.frequency, "Main Menu theme should be 44100 Hz.");
            Assert.Greater(bgm.length, 5f, "Main Menu theme should be a substantial loop.");
            Assert.IsNotNull(selectSfx);
            Assert.IsNotNull(confirmSfx);
            Assert.IsNotNull(backSfx);
            Assert.AreEqual(2, backSfx.channels);
            Assert.AreEqual(44100, backSfx.frequency);

            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_AAOH/UI/Sprites/UI_BtnRoyalPrimary.png"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_AAOH/UI/Sprites/UI_BtnRoyalSecondary.png"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_AAOH/UI/Sprites/UI_BtnRoyalSlate.png"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_AAOH/UI/Sprites/UI_TitleCrestBanner.png"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_AAOH/UI/Sprites/UI_Icon_Swords.png"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_AAOH/UI/Sprites/UI_Icon_CrownDual.png"));

            Texture2D hdMarble = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_AAOH/Prefabs/MainMenu/Textures/Tex_Menu_AshlarMarble_HD.png");
            Texture2D hdMarbleNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_AAOH/Prefabs/MainMenu/Textures/Tex_Menu_AshlarMarble_Normal_HD.png");
            Texture2D hdBronze = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_AAOH/Prefabs/MainMenu/Textures/Tex_Menu_VerdigrisBronze_HD.png");
            Texture2D hdGold = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_AAOH/Prefabs/MainMenu/Textures/Tex_Menu_HammeredGold_HD.png");
            Texture2D hdMosaic = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_AAOH/Prefabs/MainMenu/Textures/Tex_Menu_PlazaMosaic_HD.png");
            Texture2D hdCrest = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_AAOH/Prefabs/MainMenu/Textures/Tex_Menu_AAOHCrest_HD.png");
            Texture2D hdFiligree = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_AAOH/Prefabs/MainMenu/Textures/Tex_Menu_FiligreeBay_HD.png");
            Texture2D hdBanner = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_AAOH/Prefabs/MainMenu/Textures/Tex_Menu_SanctuaryBanner_HD.png");
            Texture2D hdCypress = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_AAOH/Prefabs/MainMenu/Textures/Tex_Menu_CypressFoliage_HD.png");
            Texture2D hdSky = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_AAOH/Prefabs/MainMenu/Textures/Tex_Menu_TwilightSky_HD.png");
            Assert.IsNotNull(hdMarble);
            Assert.IsNotNull(hdMarbleNorm);
            Assert.IsNotNull(hdBronze);
            Assert.IsNotNull(hdGold);
            Assert.IsNotNull(hdMosaic);
            Assert.IsNotNull(hdCrest);
            Assert.IsNotNull(hdFiligree);
            Assert.IsNotNull(hdBanner);
            Assert.IsNotNull(hdCypress);
            Assert.IsNotNull(hdSky);
            Assert.GreaterOrEqual(hdMarble.width, 1024);
            Assert.GreaterOrEqual(hdMarbleNorm.width, 1024);
            Assert.GreaterOrEqual(hdBronze.width, 1024);
            Assert.GreaterOrEqual(hdGold.width, 1024);
            Assert.GreaterOrEqual(hdMosaic.width, 1024);
            Assert.GreaterOrEqual(hdCrest.width, 1024);
            Assert.GreaterOrEqual(hdFiligree.width, 1024);
            Assert.GreaterOrEqual(hdCypress.width, 1024);
            Assert.GreaterOrEqual(hdSky.width, 2048);

            Material crestMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_AAOH/Prefabs/MainMenu/Materials/Mat_Menu_AAOHCrest_HD.mat");
            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_AAOH/Prefabs/Terrains/Materials/Mat_SkyDome_MAIN_MENU_DUSK.mat");
            Assert.IsNotNull(crestMat);
            Assert.AreEqual(1f, crestMat.GetFloat("_AlphaClip"), 0.01f, "AAOH Crest must enable alpha-cutout sculpt silhouette.");
            Assert.IsNotNull(skyMat);
            Assert.AreEqual(hdSky, skyMat.GetTexture("_SkyTex"), "Main Menu SkyDome must bind panoramic twilight sky backdrop.");

            Scene scene = EditorSceneManager.OpenScene(menuScenePath, OpenSceneMode.Additive);
            try
            {
                AAOHMainMenuController controller = null;
                AAOHMainMenuResponsiveLayout responsive = null;
                AAOHMenuSfxController menuSfx = null;
                SpriteRenderer heroSr = null;
                UnityEngine.UI.Image topGuildImg = null;
                GameObject[] roots = scene.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    if (controller == null) controller = roots[i].GetComponentInChildren<AAOHMainMenuController>(true);
                    if (responsive == null) responsive = roots[i].GetComponentInChildren<AAOHMainMenuResponsiveLayout>(true);
                    if (menuSfx == null) menuSfx = roots[i].GetComponentInChildren<AAOHMenuSfxController>(true);
                    if (heroSr == null && roots[i].name == "MenuHeroWizard") heroSr = roots[i].GetComponent<SpriteRenderer>();
                    if (topGuildImg == null)
                    {
                        Transform tf = roots[i].transform.Find("SafeAreaRoot/MainMenuBuildPillBtn/TopGuildIconFrame/Icon");
                        if (tf != null) topGuildImg = tf.GetComponent<UnityEngine.UI.Image>();
                    }
                }

                Assert.IsNotNull(controller, "AAOH_MainMenu.unity must include AAOHMainMenuController.");
                Assert.IsNotNull(responsive, "AAOH_MainMenu.unity must include AAOHMainMenuResponsiveLayout.");
                Assert.IsNotNull(menuSfx, "AAOH_MainMenu.unity must include AAOHMenuSfxController.");
                Assert.IsNotNull(heroSr, "AAOH_MainMenu.unity must include MenuHeroWizard SpriteRenderer.");
                Assert.GreaterOrEqual(heroSr.transform.localScale.x, 1.25f, "Main Menu Hero Wizard should be scaled prominently.");
                var heroVfx = heroSr.GetComponent<AAOHMainMenuHeroVfx>();
                Assert.IsNotNull(heroVfx, "MenuHeroWizard must include AAOHMainMenuHeroVfx for elemental staff animations.");
                Assert.GreaterOrEqual(heroSr.GetComponentsInChildren<ParticleSystem>(true).Length, 3,
                    "MenuHeroWizard must host at least 3 configured elemental ParticleSystems.");

                Assert.IsNotNull(topGuildImg, "Top-right build pill icon Image must exist.");
                Assert.IsNotNull(topGuildImg.sprite, "Top-right build pill icon must have Aqua guild sprite pre-bound in EditMode (no white square).");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }

            Scene battleScene = EditorSceneManager.OpenScene(battleScenePath, OpenSceneMode.Additive);
            try
            {
                AAOHMenuSfxController battleSfx = null;
                GameObject[] bRoots = battleScene.GetRootGameObjects();
                for (int i = 0; i < bRoots.Length; i++)
                {
                    if (battleSfx == null) battleSfx = bRoots[i].GetComponentInChildren<AAOHMenuSfxController>(true);
                }
                Assert.IsNotNull(battleSfx, "AAOH_Battle.unity must include AAOHMenuSfxController.");
            }
            finally
            {
                EditorSceneManager.CloseScene(battleScene, true);
            }
        }

        [Test]
        public void PlayerPreferences_Defaults_AndTempOpponentWizardIsMagma()
        {
            Assert.IsFalse(AAOHPlayerPreferences.HasCustomCharacterBuild);
            Assert.AreEqual("AQUA", AAOHPlayerPreferences.GetSelectedGuildId());
            Assert.AreEqual(CombatPathType.Balanced, AAOHPlayerPreferences.GetSelectedPath());
            Assert.AreEqual("VOLCANIC_RUINS", AAOHPlayerPreferences.DefaultTerrainId);
            Assert.AreEqual(1f, AAOHPlayerPreferences.MusicVolume, 0.001f);
            Assert.AreEqual(1f, AAOHPlayerPreferences.SfxVolume, 0.001f);
            Assert.AreEqual(1f, AAOHPlayerPreferences.AmbientVolume, 0.001f);

            AAOHPlayerPreferences.SetCharacterBuild("MAGMA", CombatPathType.Aggressive);
            Assert.IsTrue(AAOHPlayerPreferences.HasCustomCharacterBuild);
            Assert.AreEqual("MAGMA", AAOHPlayerPreferences.GetSelectedGuildId());
            Assert.AreEqual(CombatPathType.Aggressive, AAOHPlayerPreferences.GetSelectedPath());

            AAOHPlayerPreferences.ResetCharacterBuild();
            Assert.IsFalse(AAOHPlayerPreferences.HasCustomCharacterBuild);
            Assert.AreEqual("AQUA", AAOHPlayerPreferences.GetSelectedGuildId());
            Assert.AreEqual(CombatPathType.Balanced, AAOHPlayerPreferences.GetSelectedPath());

            Sprite tempWizard = Resources.Load<Sprite>("AAOH/TempOpponentWizard");
            Assert.IsNotNull(tempWizard, "TempOpponentWizard resource sprite must load.");
            Assert.AreEqual("TempOpponentWizard", tempWizard.name);
            Assert.AreEqual(702f, tempWizard.rect.width, 0.1f);
            Assert.AreEqual(870f, tempWizard.rect.height, 0.1f);

            byte[] tempPngBytes = File.ReadAllBytes("Assets/_AAOH/Resources/AAOH/TempOpponentWizard.png");
            byte[] magmaPngBytes = File.ReadAllBytes("Assets/_AAOH/Resources/AAOH/Wizards/Wizard_MAGMA.png");
            CollectionAssert.AreEqual(magmaPngBytes, tempPngBytes,
                "Default TempOpponentWizard.png placeholder must be the Magma Wizard sprite, not the old blue wizard.");
        }
    }
}
