using System.Collections.Generic;
using UnityEngine;

namespace AAOH.Data
{
    /// <summary>
    /// Immutable definition of one of the 5 AAOH Guilds, including theme presentation,
    /// passive perks from Master Specification Section 4, elemental affinities, and starting spell loadout.
    /// </summary>
    [CreateAssetMenu(fileName = "Guild_New", menuName = "AAOH/Data/Guild", order = 1)]
    public sealed class GuildSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string guildId = "MAGMA";
        [SerializeField] private GuildType guildType = GuildType.Magma;
        [SerializeField] private string guildName = "Magma";
        [TextArea(2, 4)]
        [SerializeField] private string description = "Masters of volcanic fury and earth-shattering force.";

        [Header("Theme & Art Intake")]
        [SerializeField] private Color themeColor = new Color(0.95f, 0.35f, 0.15f, 1f);
        [SerializeField] private Color accentColor = new Color(1f, 0.72f, 0.25f, 1f);
        [Tooltip("Drop Assets/_AAOH/Art/Guilds/Icon_Guild_<GUILD_ID>.png (512x512) and run Art Auto-Binder.")]
        [SerializeField] private Sprite icon = null;

        [Header("Passive Trait & Master Spec Guild Perks")]
        [SerializeField] private string passiveTraitName = "Molten Core";
        [TextArea(2, 4)]
        [SerializeField] private string passiveTraitDescription = "+15% Fire/Earth spell damage; Burn ticks deal +25% damage.";
        [SerializeField] private List<CombatElement> affinityElements = new List<CombatElement>();
        [Range(0f, 1f)] [SerializeField] private float affinityDamageBonus = 0.15f;
        [Range(0f, 1f)] [SerializeField] private float criticalChanceBonus = 0.0f;
        [Min(1f)] [SerializeField] private float criticalDamageMultiplier = 1.5f;
        [Range(0f, 1f)] [SerializeField] private float evasionBonus = 0.0f;
        [Range(0f, 0.5f)] [SerializeField] private float healMaxHpRatioOnAffinityCast = 0.0f;
        [Min(0)] [SerializeField] private int utilityEnergyCostReduction = 0;
        [Range(0f, 1f)] [SerializeField] private float healingPotencyBonus = 0.0f;
        [Min(0)] [SerializeField] private int cleanseDebuffIntervalTurns = 0;
        [Range(0f, 1f)] [SerializeField] private float burnTickDamageBonus = 0.0f;
        [Range(0f, 1f)] [SerializeField] private float speedPercentBonus = 0.0f;
        [Min(0)] [SerializeField] private int electricCooldownReduction = 0;
        [SerializeField] private bool usesBluffFallback = false;

        [Header("Starting Loadout")]
        [SerializeField] private List<SpellSO> startingSpells = new List<SpellSO>();
        [SerializeField] private SpellSO fallbackSpell;

        public string GuildId => guildId;
        public GuildType GuildType => guildType;
        public string GuildName => guildName;
        public string Description => description;

        public Color ThemeColor => themeColor;
        public Color AccentColor => accentColor;
        public Sprite Icon => icon;

        public string PassiveTraitName => passiveTraitName;
        public string PassiveTraitDescription => passiveTraitDescription;
        public IReadOnlyList<CombatElement> AffinityElements => affinityElements;
        public float AffinityDamageBonus => affinityDamageBonus;
        public float CriticalChanceBonus => criticalChanceBonus;
        public float CriticalDamageMultiplier => criticalDamageMultiplier;
        public float EvasionBonus => evasionBonus;
        public float HealMaxHpRatioOnAffinityCast => healMaxHpRatioOnAffinityCast;
        public int UtilityEnergyCostReduction => utilityEnergyCostReduction;
        public float HealingPotencyBonus => healingPotencyBonus;
        public int CleanseDebuffIntervalTurns => cleanseDebuffIntervalTurns;
        public float BurnTickDamageBonus => burnTickDamageBonus;
        public float SpeedPercentBonus => speedPercentBonus;
        public int ElectricCooldownReduction => electricCooldownReduction;
        public bool UsesBluffFallback => usesBluffFallback;

        public IReadOnlyList<SpellSO> StartingSpells => startingSpells;
        public SpellSO FallbackSpell => fallbackSpell;

        public bool HasElementAffinity(CombatElement element)
        {
            if (affinityElements == null)
            {
                return false;
            }

            CombatElement normalized = CombatConfigSO.NormalizeElement(element);
            for (int i = 0; i < affinityElements.Count; i++)
            {
                if (affinityElements[i] == element || CombatConfigSO.NormalizeElement(affinityElements[i]) == normalized)
                {
                    return true;
                }
            }

            return false;
        }

        public bool HasSpellAffinity(SpellSO spell)
        {
            if (spell == null || affinityElements == null || affinityElements.Count == 0)
            {
                return false;
            }

            if (spell.GuildAffinity == guildType)
            {
                return true;
            }

            for (int i = 0; i < affinityElements.Count; i++)
            {
                if (spell.HasElement(affinityElements[i]))
                {
                    return true;
                }
            }

            return false;
        }

        public static GuildSO CreateTransient(
            string guildId,
            GuildType guildType,
            string guildName,
            string passiveTraitName,
            Color themeColor,
            IEnumerable<CombatElement> affinityElements = null,
            float affinityDamageBonus = 0.15f,
            float criticalChanceBonus = 0f,
            float criticalDamageMultiplier = 1.5f,
            bool usesBluffFallback = false,
            IEnumerable<SpellSO> startingSpells = null,
            SpellSO fallbackSpell = null)
        {
            var instance = CreateInstance<GuildSO>();
            instance.guildId = guildId;
            instance.guildType = guildType;
            instance.guildName = guildName;
            instance.passiveTraitName = passiveTraitName;
            instance.themeColor = themeColor;
            instance.accentColor = themeColor;
            instance.affinityDamageBonus = Mathf.Clamp01(affinityDamageBonus);
            instance.criticalChanceBonus = Mathf.Clamp01(criticalChanceBonus);
            instance.criticalDamageMultiplier = Mathf.Max(1f, criticalDamageMultiplier);
            instance.usesBluffFallback = usesBluffFallback;
            instance.fallbackSpell = fallbackSpell;

            if (affinityElements != null)
            {
                instance.affinityElements.AddRange(affinityElements);
            }

            if (startingSpells != null)
            {
                instance.startingSpells.AddRange(startingSpells);
            }

            return instance;
        }
    }
}
