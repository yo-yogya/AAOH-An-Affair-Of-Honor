using UnityEngine;

namespace AAOH.Data
{
    /// <summary>
    /// Elemental visual and audio family used to select pooled VFX prefabs and cast/impact SFX.
    /// </summary>
    public enum ElementalVisualFamily
    {
        Fire = 0,
        WaterIce = 1,
        ElectricWind = 2,
        Holy = 3,
        DarkGambit = 4
    }

    /// <summary>
    /// Immutable ScriptableObject defining one of the 30 AAOH Spells, its EN cost, cooldown turns,
    /// power/heal/shield metrics, primary & secondary status effects, and Art/VFX intake hooks.
    /// </summary>
    [CreateAssetMenu(fileName = "Spell_New", menuName = "AAOH/Data/Spell", order = 2)]
    public sealed class SpellSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string spellId = "FIREBALL";
        [SerializeField] private string displayName = "Fireball";
        [TextArea(2, 4)]
        [SerializeField] private string description = "40% chance to apply Burn (3t).";

        [Header("Classification & Affinity")]
        [SerializeField] private SpellCategory category = SpellCategory.Damage;
        [SerializeField] private SpellTier tier = SpellTier.Tier1;
        [SerializeField] private DamageClass damageClass = DamageClass.Light;
        [SerializeField] private GuildType guildAffinity = GuildType.Magma;
        [SerializeField] private CombatElement primaryElement = CombatElement.Fire;
        [SerializeField] private bool hasSecondaryElement = false;
        [SerializeField] private CombatElement secondaryElement = CombatElement.Null;

        [Header("Cost & Cooldown")]
        [Min(0)] [SerializeField] private int energyCost = 25;
        [Min(0)] [SerializeField] private int cooldownTurns = 1;

        [Header("Damage, Healing, Shield & Special Mechanics")]
        [Min(0)] [SerializeField] private int baseDamage = 125;
        [Min(0)] [SerializeField] private int baseHeal = 0;
        [Min(0)] [SerializeField] private int baseShield = 0;
        [Range(0f, 1f)] [SerializeField] private float lifestealRatio = 0.0f;
        [Min(0)] [SerializeField] private int selfDamage = 0;
        [Range(0f, 1f)] [SerializeField] private float missChanceModifier = 0.0f;
        [Range(0f, 1f)] [SerializeField] private float critChanceBonus = 0.0f;
        [SerializeField] private int speedPriorityBonus = 0;
        [Range(0f, 1f)] [SerializeField] private float defenseIgnoreRatio = 0.0f;
        [Range(0f, 1f)] [SerializeField] private float lowHpTargetThreshold = 0.0f;
        [Range(0f, 2f)] [SerializeField] private float lowHpBonusDamageRatio = 0.0f;
        [Range(0f, 2f)] [SerializeField] private float blindedTargetBonusDamageRatio = 0.0f;
        [Min(0)] [SerializeField] private int stripEnemyBuffCount = 0;
        [Min(0)] [SerializeField] private int cleanseSelfDebuffCount = 0;
        [SerializeField] private bool cleansesBurnOnCaster = false;
        [Range(0f, 1f)] [SerializeField] private float casterDefenseBuffRatio = 0.0f;
        [Min(0)] [SerializeField] private int casterDefenseBuffTurns = 0;
        [Range(0f, 1f)] [SerializeField] private float targetDefenseDebuffRatio = 0.0f;
        [Min(0)] [SerializeField] private int targetDefenseDebuffTurns = 0;
        [SerializeField] private bool canCritical = true;
        [SerializeField] private bool isFallbackSpell = false;
        [SerializeField] private bool isUtilityOrDebuffForCostPerk = false;
        [SerializeField] private bool isBluffEligible = true;
        [SerializeField] private bool triggersMoveSkip = false;
        [SerializeField] private bool triggersForceFallback = false;
        [SerializeField] private bool triggersRandomBluffPool = false;

        [Header("Primary Status Effect")]
        [SerializeField] private StatusEffectSO appliedStatusEffect = null;
        [SerializeField] private StatusTargetType statusTarget = StatusTargetType.Opponent;
        [Range(0f, 1f)] [SerializeField] private float statusApplyChance = 1.0f;
        [Min(1)] [SerializeField] private int statusStacksToApply = 1;

        [Header("Secondary Status Effect (Optional, e.g. Frozen Heat / Frozen Wood / Electro Swamp)")]
        [SerializeField] private StatusEffectSO secondaryStatusEffect = null;
        [SerializeField] private StatusTargetType secondaryStatusTarget = StatusTargetType.Opponent;
        [Range(0f, 1f)] [SerializeField] private float secondaryStatusApplyChance = 1.0f;
        [Min(1)] [SerializeField] private int secondaryStatusStacksToApply = 1;

        [Header("Presentation & Art/VFX Intake")]
        [Tooltip("Drop Assets/_AAOH/Art/Spells/Icon_Spell_<SPELL_ID>.png (256x256) and run Art Auto-Binder.")]
        [SerializeField] private Sprite icon = null;
        [SerializeField] private Color accentColor = Color.white;
        [Tooltip("Optional Assets/_AAOH/Art/Spells/VFX_Spell_<SPELL_ID>.prefab")]
        [SerializeField] private GameObject vfxPrefab = null;
        [SerializeField] private AudioClip castSfx = null;
        [SerializeField] private AudioClip impactSfx = null;

        public string SpellId => spellId;
        public string DisplayName => displayName;
        public string Description => description;

        public SpellCategory Category => category;
        public SpellTier Tier => tier;
        public DamageClass DamageClass => damageClass;
        public GuildType GuildAffinity => guildAffinity;
        public CombatElement PrimaryElement => primaryElement;
        public bool HasSecondaryElement => hasSecondaryElement;
        public CombatElement SecondaryElement => secondaryElement;

        public int EnergyCost => energyCost;
        public int CooldownTurns => cooldownTurns;

        public int BaseDamage => baseDamage;
        public int BaseHeal => baseHeal;
        public int BaseShield => baseShield;
        public float LifestealRatio => lifestealRatio;
        public int SelfDamage => selfDamage;
        public float MissChanceModifier => missChanceModifier;
        public float CritChanceBonus => critChanceBonus;
        public int SpeedPriorityBonus => speedPriorityBonus;
        public float DefenseIgnoreRatio => defenseIgnoreRatio;
        public float LowHpTargetThreshold => lowHpTargetThreshold;
        public float LowHpBonusDamageRatio => lowHpBonusDamageRatio;
        public float BlindedTargetBonusDamageRatio => blindedTargetBonusDamageRatio;
        public int StripEnemyBuffCount => stripEnemyBuffCount;
        public int CleanseSelfDebuffCount => cleanseSelfDebuffCount;
        public bool CleansesBurnOnCaster => cleansesBurnOnCaster;
        public float CasterDefenseBuffRatio => casterDefenseBuffRatio;
        public int CasterDefenseBuffTurns => casterDefenseBuffTurns;
        public float TargetDefenseDebuffRatio => targetDefenseDebuffRatio;
        public int TargetDefenseDebuffTurns => targetDefenseDebuffTurns;
        public bool CanCritical => canCritical;
        public bool IsFallbackSpell => isFallbackSpell;
        public bool IsUtilityOrDebuffForCostPerk => isUtilityOrDebuffForCostPerk;
        public bool IsBluffEligible => isBluffEligible;
        public bool TriggersMoveSkip => triggersMoveSkip;
        public bool TriggersForceFallback => triggersForceFallback;
        public bool TriggersRandomBluffPool => triggersRandomBluffPool;

        public StatusEffectSO AppliedStatusEffect => appliedStatusEffect;
        public StatusTargetType StatusTarget => statusTarget;
        public float StatusApplyChance => statusApplyChance;
        public int StatusStacksToApply => statusStacksToApply;

        public StatusEffectSO SecondaryStatusEffect => secondaryStatusEffect;
        public StatusTargetType SecondaryStatusTarget => secondaryStatusTarget;
        public float SecondaryStatusApplyChance => secondaryStatusApplyChance;
        public int SecondaryStatusStacksToApply => secondaryStatusStacksToApply;

        public Sprite Icon => icon;
        public Color AccentColor => accentColor;
        public GameObject VfxPrefab => vfxPrefab;
        public AudioClip CastSfx => castSfx;
        public AudioClip ImpactSfx => impactSfx;

        public ElementalVisualFamily ResolveVisualFamily()
        {
            CombatElement norm = CombatConfigSO.NormalizeElement(primaryElement);
            switch (norm)
            {
                case CombatElement.Fire:
                case CombatElement.Earth:
                    return ElementalVisualFamily.Fire;
                case CombatElement.Water:
                case CombatElement.Ice:
                    return ElementalVisualFamily.WaterIce;
                case CombatElement.Electric:
                case CombatElement.Wind:
                    return ElementalVisualFamily.ElectricWind;
                case CombatElement.Light:
                case CombatElement.Grass:
                    return ElementalVisualFamily.Holy;
                case CombatElement.Dark:
                    return ElementalVisualFamily.DarkGambit;
                default:
                    if (guildAffinity == GuildType.HolyTrinity) return ElementalVisualFamily.Holy;
                    if (guildAffinity == GuildType.Aqua) return ElementalVisualFamily.WaterIce;
                    if (guildAffinity == GuildType.Plasma) return ElementalVisualFamily.ElectricWind;
                    if (guildAffinity == GuildType.Magma) return ElementalVisualFamily.Fire;
                    return ElementalVisualFamily.DarkGambit;
            }
        }

        public bool HasElement(CombatElement element)
        {
            CombatElement norm = CombatConfigSO.NormalizeElement(element);
            if (primaryElement == element || CombatConfigSO.NormalizeElement(primaryElement) == norm)
            {
                return true;
            }

            return hasSecondaryElement &&
                   (secondaryElement == element || CombatConfigSO.NormalizeElement(secondaryElement) == norm);
        }

        public static SpellSO CreateTransient(
            string spellId,
            string displayName,
            GuildType guildAffinity,
            CombatElement primaryElement,
            int energyCost,
            int cooldownTurns,
            int baseDamage,
            int baseHeal = 0,
            float lifestealRatio = 0f,
            int selfDamage = 0,
            SpellCategory category = SpellCategory.Damage,
            SpellTier tier = SpellTier.Tier1,
            DamageClass damageClass = DamageClass.Light,
            bool hasSecondaryElement = false,
            CombatElement secondaryElement = CombatElement.Null,
            StatusEffectSO appliedStatusEffect = null,
            StatusTargetType statusTarget = StatusTargetType.Opponent,
            float statusApplyChance = 1f,
            bool isFallbackSpell = false,
            bool isBluffEligible = true,
            bool triggersMoveSkip = false,
            bool triggersForceFallback = false,
            bool triggersRandomBluffPool = false)
        {
            var instance = CreateInstance<SpellSO>();
            instance.spellId = spellId;
            instance.displayName = displayName;
            instance.guildAffinity = guildAffinity;
            instance.primaryElement = primaryElement;
            instance.hasSecondaryElement = hasSecondaryElement;
            instance.secondaryElement = secondaryElement;
            instance.energyCost = Mathf.Max(0, energyCost);
            instance.cooldownTurns = Mathf.Max(0, cooldownTurns);
            instance.baseDamage = Mathf.Max(0, baseDamage);
            instance.baseHeal = Mathf.Max(0, baseHeal);
            instance.lifestealRatio = Mathf.Clamp01(lifestealRatio);
            instance.selfDamage = Mathf.Max(0, selfDamage);
            instance.category = category;
            instance.tier = tier;
            instance.damageClass = damageClass;
            instance.appliedStatusEffect = appliedStatusEffect;
            instance.statusTarget = statusTarget;
            instance.statusApplyChance = Mathf.Clamp01(statusApplyChance);
            instance.isFallbackSpell = isFallbackSpell;
            instance.isBluffEligible = isBluffEligible;
            instance.triggersMoveSkip = triggersMoveSkip;
            instance.triggersForceFallback = triggersForceFallback;
            instance.triggersRandomBluffPool = triggersRandomBluffPool;
            return instance;
        }
    }
}
