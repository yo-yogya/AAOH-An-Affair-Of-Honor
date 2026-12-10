using System.IO;
using AAOH.Core;
using AAOH.Data;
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
            Assert.IsNotNull(bgm, "Main Menu legendary theme WAV must exist.");
            Assert.AreEqual(2, bgm.channels, "Main Menu theme should be stereo.");
            Assert.AreEqual(44100, bgm.frequency, "Main Menu theme should be 44100 Hz.");
            Assert.Greater(bgm.length, 5f, "Main Menu theme should be a substantial loop.");
            Assert.IsNotNull(selectSfx);
            Assert.IsNotNull(confirmSfx);

            Scene scene = EditorSceneManager.OpenScene(menuScenePath, OpenSceneMode.Additive);
            try
            {
                AAOHMainMenuController controller = null;
                AAOHMainMenuResponsiveLayout responsive = null;
                GameObject[] roots = scene.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    if (controller == null) controller = roots[i].GetComponentInChildren<AAOHMainMenuController>(true);
                    if (responsive == null) responsive = roots[i].GetComponentInChildren<AAOHMainMenuResponsiveLayout>(true);
                }

                Assert.IsNotNull(controller, "AAOH_MainMenu.unity must include AAOHMainMenuController.");
                Assert.IsNotNull(responsive, "AAOH_MainMenu.unity must include AAOHMainMenuResponsiveLayout.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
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
