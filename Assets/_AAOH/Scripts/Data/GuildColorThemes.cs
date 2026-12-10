using System;
using System.Collections.Generic;
using UnityEngine;

namespace AAOH.Data
{
    /// <summary>
    /// Visual color palette applied to an opponent's wizard representation and arcane base visuals.
    /// </summary>
    [Serializable]
    public struct GuildColorTheme : IEquatable<GuildColorTheme>
    {
        public Color PrimaryColor;
        public Color SecondaryColor;
        public Color AccentColor;

        public GuildColorTheme(Color primaryColor, Color secondaryColor, Color accentColor)
        {
            PrimaryColor = primaryColor;
            SecondaryColor = secondaryColor;
            AccentColor = accentColor;
        }

        public bool Equals(GuildColorTheme other)
        {
            return PrimaryColor.Equals(other.PrimaryColor)
                   && SecondaryColor.Equals(other.SecondaryColor)
                   && AccentColor.Equals(other.AccentColor);
        }

        public override bool Equals(object obj) => obj is GuildColorTheme other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = PrimaryColor.GetHashCode();
                hash = (hash * 397) ^ SecondaryColor.GetHashCode();
                hash = (hash * 397) ^ AccentColor.GetHashCode();
                return hash;
            }
        }
    }

    /// <summary>
    /// Central Guild -> Color Theme registry and synced opponent guild state.
    /// Edit guild primary, secondary, and accent colors in this single file.
    /// </summary>
    public static class GuildColorThemes
    {
        /// <summary>
        /// Safe fallback palette used when an opponent guild is null, missing, or unknown.
        /// </summary>
        public static readonly GuildColorTheme DefaultTheme = new GuildColorTheme(
            primaryColor: Color.white,
            secondaryColor: new Color(0.72f, 0.78f, 0.88f, 1f),
            accentColor: new Color(0.92f, 0.86f, 0.68f, 1f));

        /// <summary>
        /// Edit each GuildType palette here:
        /// - PrimaryColor: Opponent wizard sprite tint
        /// - SecondaryColor: Opponent ground arcane rune / base ring tint
        /// - AccentColor: Opponent aura / highlight glow tint
        /// </summary>
        private static readonly Dictionary<GuildType, GuildColorTheme> Themes = new Dictionary<GuildType, GuildColorTheme>
        {
            {
                GuildType.Aqua,
                new GuildColorTheme(
                    primaryColor: new Color(0.55f, 0.88f, 1.00f, 1f),
                    secondaryColor: new Color(0.14f, 0.64f, 0.95f, 1f),
                    accentColor: new Color(0.75f, 0.96f, 1.00f, 1f))
            },
            {
                GuildType.Gambit,
                new GuildColorTheme(
                    primaryColor: new Color(0.92f, 0.56f, 1.00f, 1f),
                    secondaryColor: new Color(0.76f, 0.22f, 0.68f, 1f),
                    accentColor: new Color(1.00f, 0.68f, 0.92f, 1f))
            },
            {
                GuildType.HolyTrinity,
                new GuildColorTheme(
                    primaryColor: new Color(1.00f, 0.93f, 0.58f, 1f),
                    secondaryColor: new Color(0.95f, 0.82f, 0.30f, 1f),
                    accentColor: new Color(0.72f, 0.52f, 0.98f, 1f))
            },
            {
                GuildType.Magma,
                new GuildColorTheme(
                    primaryColor: new Color(1.00f, 0.56f, 0.42f, 1f),
                    secondaryColor: new Color(0.95f, 0.32f, 0.14f, 1f),
                    accentColor: new Color(1.00f, 0.72f, 0.25f, 1f))
            },
            {
                GuildType.Plasma,
                new GuildColorTheme(
                    primaryColor: new Color(0.58f, 1.00f, 0.88f, 1f),
                    secondaryColor: new Color(0.32f, 0.88f, 0.84f, 1f),
                    accentColor: new Color(0.98f, 0.90f, 0.28f, 1f))
            }
        };

        /// <summary>
        /// Most recently synced or active opponent guild for runtime wizard stand-ins.
        /// </summary>
        public static GuildType? CurrentOpponentGuild { get; private set; }

        /// <summary>
        /// Current resolved opponent theme (falls back safely to DefaultTheme).
        /// </summary>
        public static GuildColorTheme CurrentOpponentTheme => GetThemeOrDefault(CurrentOpponentGuild);

        /// <summary>
        /// Fired whenever the active or network-synced opponent guild changes.
        /// </summary>
        public static event Action<GuildType?> OnOpponentGuildChanged;

        public static bool IsDefinedGuildType(GuildType guildType)
        {
            return Themes.ContainsKey(guildType);
        }

        public static GuildColorTheme GetTheme(GuildType guildType)
        {
            return Themes.TryGetValue(guildType, out GuildColorTheme theme) ? theme : DefaultTheme;
        }

        public static GuildColorTheme GetTheme(GuildSO guild)
        {
            if (guild == null)
            {
                return DefaultTheme;
            }

            if (Themes.TryGetValue(guild.GuildType, out GuildColorTheme theme))
            {
                return theme;
            }

            return !string.IsNullOrWhiteSpace(guild.GuildId) && TryParseGuildType(guild.GuildId, out GuildType parsed)
                ? GetTheme(parsed)
                : DefaultTheme;
        }

        public static GuildColorTheme GetThemeOrDefault(GuildType? guildType)
        {
            return guildType.HasValue ? GetTheme(guildType.Value) : DefaultTheme;
        }

        public static GuildColorTheme GetThemeOrDefault(string guildId)
        {
            return TryParseGuildType(guildId, out GuildType parsed) ? GetTheme(parsed) : DefaultTheme;
        }

        public static bool TryParseGuildType(string guildId, out GuildType guildType)
        {
            guildType = GuildType.Aqua;
            if (string.IsNullOrWhiteSpace(guildId))
            {
                return false;
            }

            string trimmed = guildId.Trim();
            if (string.Equals(trimmed, "AQUA", StringComparison.OrdinalIgnoreCase))
            {
                guildType = GuildType.Aqua;
                return true;
            }
            if (string.Equals(trimmed, "GAMBIT", StringComparison.OrdinalIgnoreCase))
            {
                guildType = GuildType.Gambit;
                return true;
            }
            if (string.Equals(trimmed, "HOLY_TRINITY", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, "HOLYTRINITY", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, "HOLY TRINITY", StringComparison.OrdinalIgnoreCase))
            {
                guildType = GuildType.HolyTrinity;
                return true;
            }
            if (string.Equals(trimmed, "MAGMA", StringComparison.OrdinalIgnoreCase))
            {
                guildType = GuildType.Magma;
                return true;
            }
            if (string.Equals(trimmed, "PLASMA", StringComparison.OrdinalIgnoreCase))
            {
                guildType = GuildType.Plasma;
                return true;
            }

            return false;
        }

        public static void SetCurrentOpponentGuild(GuildSO guild)
        {
            if (guild == null)
            {
                SetCurrentOpponentGuild((GuildType?)null);
                return;
            }

            if (Themes.ContainsKey(guild.GuildType))
            {
                SetCurrentOpponentGuild((GuildType?)guild.GuildType);
                return;
            }

            SetCurrentOpponentGuild(
                !string.IsNullOrWhiteSpace(guild.GuildId) && TryParseGuildType(guild.GuildId, out GuildType parsed)
                    ? (GuildType?)parsed
                    : guild.GuildType);
        }

        public static void SetCurrentOpponentGuild(GuildType? guildType)
        {
            CurrentOpponentGuild = guildType;
            OnOpponentGuildChanged?.Invoke(CurrentOpponentGuild);
        }

        public static void ClearCurrentOpponentGuild()
        {
            CurrentOpponentGuild = null;
            OnOpponentGuildChanged?.Invoke(null);
        }
    }
}
