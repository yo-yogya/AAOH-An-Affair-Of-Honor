using System;
using UnityEngine;

namespace AAOH.Data
{
    /// <summary>
    /// Persistent PlayerPrefs wrapper storing the player's Character Build
    /// (Guild + Combat Path, defaulting to Aqua + Balanced when unconfigured)
    /// and global audio / accessibility options across scenes and sessions.
    /// </summary>
    public static class AAOHPlayerPreferences
    {
        public const string HasCustomBuildKey = "AAOH_Build_HasCustom";
        public const string SelectedGuildIdKey = "AAOH_Build_GuildId";
        public const string SelectedPathKey = "AAOH_Build_Path";

        public const string DefaultGuildId = "AQUA";
        public const CombatPathType DefaultPath = CombatPathType.Balanced;
        public const string DefaultTerrainId = "VOLCANIC_RUINS";

        public const string MusicVolumeKey = "AAOH_Audio_MusicVol";
        public const string SfxVolumeKey = "AAOH_Audio_SfxVol";
        public const string AmbientVolumeKey = "AAOH_Audio_AmbientVol";
        public const string MusicMutedKey = "AAOH_Audio_MusicMuted";
        public const string SfxMutedKey = "AAOH_Audio_SfxMuted";
        public const string AmbientMutedKey = "AAOH_Audio_AmbientMuted";
        public const string ReduceFlashingKey = "AAOH_HitFx_ReduceFlashing";

        public static event Action OnPreferencesChanged;

        public static bool HasCustomCharacterBuild => PlayerPrefs.GetInt(HasCustomBuildKey, 0) != 0;

        public static string GetSelectedGuildId()
        {
            if (!HasCustomCharacterBuild)
            {
                return DefaultGuildId;
            }

            string id = PlayerPrefs.GetString(SelectedGuildIdKey, DefaultGuildId);
            return string.IsNullOrWhiteSpace(id) ? DefaultGuildId : id.Trim();
        }

        public static CombatPathType GetSelectedPath()
        {
            if (!HasCustomCharacterBuild)
            {
                return DefaultPath;
            }

            int raw = PlayerPrefs.GetInt(SelectedPathKey, (int)DefaultPath);
            return Enum.IsDefined(typeof(CombatPathType), raw) ? (CombatPathType)raw : DefaultPath;
        }

        public static void SetCharacterBuild(string guildId, CombatPathType path)
        {
            string cleanGuildId = string.IsNullOrWhiteSpace(guildId) ? DefaultGuildId : guildId.Trim();
            PlayerPrefs.SetInt(HasCustomBuildKey, 1);
            PlayerPrefs.SetString(SelectedGuildIdKey, cleanGuildId);
            PlayerPrefs.SetInt(SelectedPathKey, (int)path);
            PlayerPrefs.Save();
            OnPreferencesChanged?.Invoke();
        }

        public static void ResetCharacterBuild()
        {
            PlayerPrefs.DeleteKey(HasCustomBuildKey);
            PlayerPrefs.DeleteKey(SelectedGuildIdKey);
            PlayerPrefs.DeleteKey(SelectedPathKey);
            PlayerPrefs.Save();
            OnPreferencesChanged?.Invoke();
        }

        public static float MusicVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, 1.0f));
            set
            {
                PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(value));
                PlayerPrefs.Save();
                OnPreferencesChanged?.Invoke();
            }
        }

        public static float SfxVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumeKey, 1.0f));
            set
            {
                PlayerPrefs.SetFloat(SfxVolumeKey, Mathf.Clamp01(value));
                PlayerPrefs.Save();
                OnPreferencesChanged?.Invoke();
            }
        }

        public static float AmbientVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(AmbientVolumeKey, 1.0f));
            set
            {
                PlayerPrefs.SetFloat(AmbientVolumeKey, Mathf.Clamp01(value));
                PlayerPrefs.Save();
                OnPreferencesChanged?.Invoke();
            }
        }

        public static bool MusicMuted
        {
            get => PlayerPrefs.GetInt(MusicMutedKey, 0) != 0;
            set
            {
                PlayerPrefs.SetInt(MusicMutedKey, value ? 1 : 0);
                PlayerPrefs.Save();
                OnPreferencesChanged?.Invoke();
            }
        }

        public static bool SfxMuted
        {
            get => PlayerPrefs.GetInt(SfxMutedKey, 0) != 0;
            set
            {
                PlayerPrefs.SetInt(SfxMutedKey, value ? 1 : 0);
                PlayerPrefs.Save();
                OnPreferencesChanged?.Invoke();
            }
        }

        public static bool AmbientMuted
        {
            get => PlayerPrefs.GetInt(AmbientMutedKey, 0) != 0;
            set
            {
                PlayerPrefs.SetInt(AmbientMutedKey, value ? 1 : 0);
                PlayerPrefs.Save();
                OnPreferencesChanged?.Invoke();
            }
        }

        public static int ReduceFlashingModeInt
        {
            get => PlayerPrefs.GetInt(ReduceFlashingKey, 0);
            set
            {
                PlayerPrefs.SetInt(ReduceFlashingKey, Mathf.Clamp(value, 0, 2));
                PlayerPrefs.Save();
                OnPreferencesChanged?.Invoke();
            }
        }

        public static void ResetAudioDefaults()
        {
            PlayerPrefs.SetFloat(MusicVolumeKey, 1.0f);
            PlayerPrefs.SetFloat(SfxVolumeKey, 1.0f);
            PlayerPrefs.SetFloat(AmbientVolumeKey, 1.0f);
            PlayerPrefs.SetInt(MusicMutedKey, 0);
            PlayerPrefs.SetInt(SfxMutedKey, 0);
            PlayerPrefs.SetInt(AmbientMutedKey, 0);
            PlayerPrefs.SetInt(ReduceFlashingKey, 0);
            PlayerPrefs.Save();
            OnPreferencesChanged?.Invoke();
        }

        public static void ResetAllPreferences()
        {
            PlayerPrefs.DeleteKey(HasCustomBuildKey);
            PlayerPrefs.DeleteKey(SelectedGuildIdKey);
            PlayerPrefs.DeleteKey(SelectedPathKey);
            PlayerPrefs.DeleteKey(MusicVolumeKey);
            PlayerPrefs.DeleteKey(SfxVolumeKey);
            PlayerPrefs.DeleteKey(AmbientVolumeKey);
            PlayerPrefs.DeleteKey(MusicMutedKey);
            PlayerPrefs.DeleteKey(SfxMutedKey);
            PlayerPrefs.DeleteKey(AmbientMutedKey);
            PlayerPrefs.DeleteKey(ReduceFlashingKey);
            PlayerPrefs.Save();
            OnPreferencesChanged?.Invoke();
        }
    }

    /// <summary>
    /// Lightweight runtime handoff when transitioning from the Main Menu into AAOH_Battle.
    /// Consumed once upon Battle scene initialization.
    /// </summary>
    public static class AAOHSceneLaunchArgs
    {
        public static bool OpenMultiplayerLobbyOnBattleLoad { get; set; }
        public static bool IsSingleplayerSession { get; set; }

        public static bool ConsumeOpenMultiplayerLobby()
        {
            bool requested = OpenMultiplayerLobbyOnBattleLoad;
            OpenMultiplayerLobbyOnBattleLoad = false;
            return requested;
        }
    }
}
