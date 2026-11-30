using System.Collections.Generic;
using UnityEngine;

namespace AAOH.Data
{
    /// <summary>
    /// Immutable arena terrain definition containing Boosted (+20%)/Weakened (-15%) Guilds,
    /// Master Spec Arena Passives, and Terrain Art/Prefab/Material intake hooks.
    /// </summary>
    [CreateAssetMenu(fileName = "Terrain_New", menuName = "AAOH/Data/Terrain", order = 7)]
    public sealed class TerrainSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string terrainId = "VOLCANIC_RUINS";
        [SerializeField] private TerrainType terrainType = TerrainType.VolcanicRuins;
        [SerializeField] private string displayName = "Volcanic Ruins";
        [TextArea(2, 4)]
        [SerializeField] private string description = "Burn deals +15 extra DMG/tick.";

        [Header("Guild & Elemental Modifiers")]
        [SerializeField] private CombatElement favoredElement = CombatElement.Fire;
        [Range(0f, 1f)] [SerializeField] private float elementDamageBonus = 0.20f;
        [SerializeField] private List<GuildType> boostedGuilds = new List<GuildType>();
        [SerializeField] private List<GuildType> weakenedGuilds = new List<GuildType>();
        [Min(0.1f)] [SerializeField] private float boostedGuildDamageMultiplier = 1.20f;
        [Min(0.1f)] [SerializeField] private float weakenedGuildDamageMultiplier = 0.85f;

        [Header("Master Spec Arena Passives")]
        [Min(0.1f)] [SerializeField] private float globalDefenseMultiplier = 1.0f;
        [Min(0.1f)] [SerializeField] private float globalSpeedMultiplier = 1.0f;
        [Min(0.1f)] [SerializeField] private float healingEffectivenessMultiplier = 1.0f;
        [Range(0f, 1f)] [SerializeField] private float globalCritChanceBonus = 0.0f;
        [Range(0f, 1f)] [SerializeField] private float electricShockBonusChance = 0.0f;
        [Min(0)] [SerializeField] private int chillAndFreezeExtraDurationTurns = 0;
        [Min(1)] [SerializeField] private int maxFreezeDurationTurns = 1;
        [Min(0)] [SerializeField] private int blindAndSuffocateExtraDurationTurns = 0;
        [Min(0)] [SerializeField] private int endOfTurnHealAll = 0;
        [Min(0)] [SerializeField] private int burnExtraTickDamage = 0;
        [Range(-0.25f, 0.25f)] [SerializeField] private float globalAccuracyModifier = 0.0f;
        [Min(0)] [SerializeField] private int endOfTurnDamageAll = 0;
        [SerializeField] private int endOfTurnEnergyRegenBonus = 0;

        [Header("AR & Presentation Art Intake")]
        [Tooltip("Drop Assets/_AAOH/Art/Terrains/Thumb_Terrain_<TERRAIN_ID>.png (1024x512) and run Art Auto-Binder.")]
        [SerializeField] private Sprite thumbnail = null;
        [SerializeField] private Color ambientColor = new Color(0.95f, 0.40f, 0.18f, 1f);
        [Tooltip("Optional Assets/_AAOH/Art/Terrains/Prefab_Terrain_<TERRAIN_ID>.prefab")]
        [SerializeField] private GameObject arenaVisualPrefab = null;
        [SerializeField] private Material groundMaterial = null;
        [SerializeField] private Material skyboxMaterial = null;
        [SerializeField] private AudioClip ambientLoopSfx = null;

        public string TerrainId => terrainId;
        public TerrainType TerrainType => terrainType;
        public string DisplayName => displayName;
        public string Description => description;

        public CombatElement FavoredElement => favoredElement;
        public float ElementDamageBonus => elementDamageBonus;
        public IReadOnlyList<GuildType> BoostedGuilds => boostedGuilds;
        public IReadOnlyList<GuildType> WeakenedGuilds => weakenedGuilds;
        public float BoostedGuildDamageMultiplier => boostedGuildDamageMultiplier;
        public float WeakenedGuildDamageMultiplier => weakenedGuildDamageMultiplier;

        public float GlobalDefenseMultiplier => globalDefenseMultiplier;
        public float GlobalSpeedMultiplier => globalSpeedMultiplier;
        public float HealingEffectivenessMultiplier => healingEffectivenessMultiplier;
        public float GlobalCritChanceBonus => globalCritChanceBonus;
        public float ElectricShockBonusChance => electricShockBonusChance;
        public int ChillAndFreezeExtraDurationTurns => chillAndFreezeExtraDurationTurns;
        public int MaxFreezeDurationTurns => maxFreezeDurationTurns;
        public int BlindAndSuffocateExtraDurationTurns => blindAndSuffocateExtraDurationTurns;
        public int EndOfTurnHealAll => endOfTurnHealAll;
        public int BurnExtraTickDamage => burnExtraTickDamage;
        public float GlobalAccuracyModifier => globalAccuracyModifier;
        public int EndOfTurnDamageAll => endOfTurnDamageAll;
        public int EndOfTurnEnergyRegenBonus => endOfTurnEnergyRegenBonus;

        public Sprite Thumbnail => thumbnail;
        public Color AmbientColor => ambientColor;
        public GameObject ArenaVisualPrefab => arenaVisualPrefab;
        public Material GroundMaterial => groundMaterial;
        public Material SkyboxMaterial => skyboxMaterial;
        public AudioClip AmbientLoopSfx => ambientLoopSfx;

        public bool IsGuildBoosted(GuildType guild) => ContainsGuild(boostedGuilds, guild);
        public bool IsGuildWeakened(GuildType guild) => ContainsGuild(weakenedGuilds, guild);

        public float GetGuildDamageMultiplier(GuildType guild)
        {
            if (IsGuildBoosted(guild)) return boostedGuildDamageMultiplier;
            if (IsGuildWeakened(guild)) return weakenedGuildDamageMultiplier;
            return 1.0f;
        }

        public bool HasElementBonus(SpellSO spell) => spell != null && spell.HasElement(favoredElement);

        private static bool ContainsGuild(List<GuildType> list, GuildType guild)
        {
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == guild) return true;
            }
            return false;
        }

        public static TerrainSO CreateTransient(
            string terrainId,
            TerrainType terrainType,
            string displayName,
            CombatElement favoredElement,
            float elementDamageBonus = 0.20f,
            IEnumerable<GuildType> boostedGuilds = null,
            IEnumerable<GuildType> weakenedGuilds = null,
            float boostedGuildDamageMultiplier = 1.20f,
            float weakenedGuildDamageMultiplier = 0.85f,
            float globalAccuracyModifier = 0f,
            int endOfTurnDamageAll = 0,
            int endOfTurnEnergyRegenBonus = 0)
        {
            var instance = CreateInstance<TerrainSO>();
            instance.terrainId = terrainId;
            instance.terrainType = terrainType;
            instance.displayName = displayName;
            instance.favoredElement = favoredElement;
            instance.elementDamageBonus = Mathf.Clamp01(elementDamageBonus);
            instance.boostedGuildDamageMultiplier = Mathf.Max(0.1f, boostedGuildDamageMultiplier);
            instance.weakenedGuildDamageMultiplier = Mathf.Max(0.1f, weakenedGuildDamageMultiplier);
            instance.globalAccuracyModifier = Mathf.Clamp(globalAccuracyModifier, -0.25f, 0.25f);
            instance.endOfTurnDamageAll = Mathf.Max(0, endOfTurnDamageAll);
            instance.endOfTurnEnergyRegenBonus = endOfTurnEnergyRegenBonus;

            if (boostedGuilds != null) instance.boostedGuilds.AddRange(boostedGuilds);
            if (weakenedGuilds != null) instance.weakenedGuilds.AddRange(weakenedGuilds);
            return instance;
        }
    }
}
