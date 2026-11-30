using UnityEngine;

namespace AAOH.Data
{
    /// <summary>
    /// Immutable definition of a Combat Path (Aggressive, Balanced, Defensive)
    /// carrying Master Spec percentage modifiers on HP/ATK/DEF, crit, regen, healing/shielding,
    /// AI tactical weights, and arena positioning offsets.
    /// </summary>
    [CreateAssetMenu(fileName = "Path_New", menuName = "AAOH/Data/Combat Path", order = 5)]
    public sealed class CombatPathSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string pathId = "BALANCED";
        [SerializeField] private CombatPathType pathType = CombatPathType.Balanced;
        [SerializeField] private string displayName = "Balanced";
        [TextArea(2, 4)]
        [SerializeField] private string description = "+5% Max HP, +5% ATK, +5% DEF, +5 EN regen/turn.";
        [SerializeField] private Color themeColor = new Color(0.25f, 0.80f, 0.45f, 1f);
        [SerializeField] private Sprite icon = null;

        [Header("Master Spec Path Percentage & Flat Modifiers")]
        [SerializeField] private float maxHealthPercentModifier = 0.05f;
        [SerializeField] private float attackPowerPercentModifier = 0.05f;
        [SerializeField] private float defensePercentModifier = 0.05f;
        [Range(-0.5f, 1f)] [SerializeField] private float critChanceBonus = 0.0f;
        [SerializeField] private int energyRegenModifier = 5;
        [Min(0f)] [SerializeField] private float healingAndShieldMultiplier = 1.00f;

        [Header("Flat & Legacy Stat Modifiers")]
        [SerializeField] private int maxHealthModifier = 0;
        [SerializeField] private int maxEnergyModifier = 0;
        [Min(0f)] [SerializeField] private float outgoingDamageMultiplier = 1.00f;
        [Min(0f)] [SerializeField] private float incomingDamageMultiplier = 1.00f;
        [Min(0f)] [SerializeField] private float healingMultiplier = 1.00f;
        [Range(-0.25f, 0.25f)] [SerializeField] private float accuracyModifier = 0.0f;

        [Header("AI Behavior & Arena Modifiers")]
        [Min(0f)] [SerializeField] private float aiDamageWeight = 1.0f;
        [Min(0f)] [SerializeField] private float aiDefenseAndHealWeight = 1.0f;
        [Min(0f)] [SerializeField] private float aiStatusAndControlWeight = 1.0f;
        [Min(0)] [SerializeField] private int aiPreferredEnergyReserve = 10;
        [SerializeField] private float arenaAnchorDepthOffset = 0.0f;

        public string PathId => pathId;
        public CombatPathType PathType => pathType;
        public string DisplayName => displayName;
        public string Description => description;
        public Color ThemeColor => themeColor;
        public Sprite Icon => icon;

        // Master Spec Modifiers
        public float MaxHealthPercentModifier => maxHealthPercentModifier;
        public float AttackPowerPercentModifier => attackPowerPercentModifier;
        public float DefensePercentModifier => defensePercentModifier;
        public float CritChanceBonus => critChanceBonus;
        public int EnergyRegenModifier => energyRegenModifier;
        public float HealingAndShieldMultiplier => healingAndShieldMultiplier;

        // Flat / Legacy Compatibility
        public int MaxHealthModifier => maxHealthModifier;
        public int MaxEnergyModifier => maxEnergyModifier;
        public float OutgoingDamageMultiplier => outgoingDamageMultiplier;
        public float IncomingDamageMultiplier => incomingDamageMultiplier;
        public float HealingMultiplier => healingMultiplier;
        public float AccuracyModifier => accuracyModifier;

        public float AiDamageWeight => aiDamageWeight;
        public float AiDefenseAndHealWeight => aiDefenseAndHealWeight;
        public float AiStatusAndControlWeight => aiStatusAndControlWeight;
        public int AiPreferredEnergyReserve => aiPreferredEnergyReserve;
        public float ArenaAnchorDepthOffset => arenaAnchorDepthOffset;

        public static CombatPathSO CreateTransient(
            string pathId,
            CombatPathType pathType,
            string displayName,
            Color themeColor,
            int maxHealthModifier = 0,
            int maxEnergyModifier = 0,
            int energyRegenModifier = 0,
            float outgoingDamageMultiplier = 1f,
            float incomingDamageMultiplier = 1f,
            float healingMultiplier = 1f,
            float accuracyModifier = 0f,
            float aiDamageWeight = 1f,
            float aiDefenseAndHealWeight = 1f,
            float aiStatusAndControlWeight = 1f,
            int aiPreferredEnergyReserve = 10,
            float arenaAnchorDepthOffset = 0f,
            float maxHealthPercentModifier = 0f,
            float attackPowerPercentModifier = 0f,
            float defensePercentModifier = 0f,
            float critChanceBonus = 0f,
            float healingAndShieldMultiplier = 1f)
        {
            var instance = CreateInstance<CombatPathSO>();
            instance.pathId = pathId;
            instance.pathType = pathType;
            instance.displayName = displayName;
            instance.themeColor = themeColor;
            instance.maxHealthModifier = maxHealthModifier;
            instance.maxEnergyModifier = maxEnergyModifier;
            instance.energyRegenModifier = energyRegenModifier;
            instance.outgoingDamageMultiplier = Mathf.Max(0f, outgoingDamageMultiplier);
            instance.incomingDamageMultiplier = Mathf.Max(0f, incomingDamageMultiplier);
            instance.healingMultiplier = Mathf.Max(0f, healingMultiplier);
            instance.accuracyModifier = Mathf.Clamp(accuracyModifier, -0.25f, 0.25f);
            instance.aiDamageWeight = Mathf.Max(0f, aiDamageWeight);
            instance.aiDefenseAndHealWeight = Mathf.Max(0f, aiDefenseAndHealWeight);
            instance.aiStatusAndControlWeight = Mathf.Max(0f, aiStatusAndControlWeight);
            instance.aiPreferredEnergyReserve = Mathf.Max(0, aiPreferredEnergyReserve);
            instance.arenaAnchorDepthOffset = arenaAnchorDepthOffset;
            instance.maxHealthPercentModifier = maxHealthPercentModifier;
            instance.attackPowerPercentModifier = attackPowerPercentModifier;
            instance.defensePercentModifier = defensePercentModifier;
            instance.critChanceBonus = critChanceBonus;
            instance.healingAndShieldMultiplier = Mathf.Max(0f, healingAndShieldMultiplier);
            return instance;
        }
    }
}
