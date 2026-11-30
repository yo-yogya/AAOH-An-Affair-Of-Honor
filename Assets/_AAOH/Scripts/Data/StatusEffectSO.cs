using UnityEngine;

namespace AAOH.Data
{
    /// <summary>
    /// Immutable definition for one of the 10 AAOH Status Effects (Burn, Freeze, Chill, Shock,
    /// Blind, Suffocate, Root, Fire Cloak, Bluff, Purify).
    /// </summary>
    [CreateAssetMenu(fileName = "Status_New", menuName = "AAOH/Data/Status Effect", order = 4)]
    public sealed class StatusEffectSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string statusId = "BURN";
        [SerializeField] private string displayName = "Burn";
        [TextArea(2, 4)]
        [SerializeField] private string description = "35 DMG/stack/turn; -20% healing received.";
        [SerializeField] private StatusEffectCategory category = StatusEffectCategory.DamageOverTime;
        [SerializeField] private bool isDebuff = true;

        [Header("Duration & Stack Rules")]
        [Min(0)] [SerializeField] private int baseDurationTurns = 3;
        [SerializeField] private StatusTickTiming tickTiming = StatusTickTiming.OnTurnStart;
        [Min(0.1f)] [SerializeField] private float realTimeTickIntervalSeconds = 1.5f;
        [SerializeField] private StatusStackRule stackRule = StatusStackRule.StackIntensity;
        [Min(1)] [SerializeField] private int maxStacks = 3;
        [SerializeField] private StatusRemovalCondition removalCondition = StatusRemovalCondition.DurationExpiry;

        [Header("Tick Behavior (Per Stack)")]
        [Min(0)] [SerializeField] private int damagePerTick = 35;
        [Min(0)] [SerializeField] private int healPerTick = 0;
        [SerializeField] private int energyDeltaPerTick = 0;

        [Header("Combat, Shield & Control Modifiers")]
        [Min(0f)] [SerializeField] private float outgoingDamageMultiplier = 1.0f;
        [Min(0f)] [SerializeField] private float incomingDamageMultiplier = 1.0f;
        [Min(0f)] [SerializeField] private float healingReceivedMultiplier = 1.0f;
        [Min(0f)] [SerializeField] private float speedMultiplier = 1.0f;
        [Min(0f)] [SerializeField] private float defenseMultiplier = 1.0f;
        [Min(0)] [SerializeField] private int cooldownDeltaTurns = 0;
        [Range(0f, 1f)] [SerializeField] private float additiveMissChance = 0.0f;
        [SerializeField] private float accuracyDelta = 0.0f;
        [SerializeField] private bool preventsAction = false;
        [SerializeField] private bool forcesFallback = false;
        [SerializeField] private bool breaksOnIncomingHit = false;
        [Min(1f)] [SerializeField] private float onBreakHitDamageMultiplier = 1.0f;
        [SerializeField] private CombatElement bonusTakenDamageElement = CombatElement.Null;
        [Range(0f, 1f)] [SerializeField] private float bonusTakenElementDamageRatio = 0.0f;
        [Range(0f, 1f)] [SerializeField] private float fumbleChance = 0.0f;
        [Min(0)] [SerializeField] private int fumbleEnergyLoss = 0;
        [SerializeField] private bool disablesEvasion = false;
        [Min(0)] [SerializeField] private int shieldAmount = 0;
        [Min(0)] [SerializeField] private int reactiveThornsDamage = 0;
        [SerializeField] private bool dodgesNextAttack = false;
        [Min(0)] [SerializeField] private int energyGainOnDodge = 0;
        [Min(0)] [SerializeField] private int instantCleanseDebuffCount = 0;

        [Header("Presentation & Art Intake")]
        [Tooltip("Drop Assets/_AAOH/Art/StatusEffects/Icon_Status_<STATUS_ID>.png (128x128) and run Art Auto-Binder.")]
        [SerializeField] private Sprite icon = null;
        [SerializeField] private Color badgeColor = Color.white;
        [SerializeField] private GameObject vfxPrefab = null;

        public string StatusId => statusId;
        public string DisplayName => displayName;
        public string Description => description;
        public StatusEffectCategory Category => category;
        public bool IsDebuff => isDebuff;

        public int BaseDurationTurns => baseDurationTurns;
        public StatusTickTiming TickTiming => tickTiming;
        public float RealTimeTickIntervalSeconds => realTimeTickIntervalSeconds;
        public StatusStackRule StackRule => stackRule;
        public int MaxStacks => maxStacks;
        public StatusRemovalCondition RemovalCondition => removalCondition;

        public int DamagePerTick => damagePerTick;
        public int HealPerTick => healPerTick;
        public int EnergyDeltaPerTick => energyDeltaPerTick;

        public float OutgoingDamageMultiplier => outgoingDamageMultiplier;
        public float IncomingDamageMultiplier => incomingDamageMultiplier;
        public float HealingReceivedMultiplier => healingReceivedMultiplier;
        public float SpeedMultiplier => speedMultiplier;
        public float DefenseMultiplier => defenseMultiplier;
        public int CooldownDeltaTurns => cooldownDeltaTurns;
        public float AdditiveMissChance => additiveMissChance;
        public float AccuracyDelta => accuracyDelta;
        public bool PreventsAction => preventsAction;
        public bool ForcesFallback => forcesFallback;
        public bool BreaksOnIncomingHit => breaksOnIncomingHit;
        public float OnBreakHitDamageMultiplier => onBreakHitDamageMultiplier;
        public CombatElement BonusTakenDamageElement => bonusTakenDamageElement;
        public float BonusTakenElementDamageRatio => bonusTakenElementDamageRatio;
        public float FumbleChance => fumbleChance;
        public int FumbleEnergyLoss => fumbleEnergyLoss;
        public bool DisablesEvasion => disablesEvasion;
        public int ShieldAmount => shieldAmount;
        public int ReactiveThornsDamage => reactiveThornsDamage;
        public bool DodgesNextAttack => dodgesNextAttack;
        public int EnergyGainOnDodge => energyGainOnDodge;
        public int InstantCleanseDebuffCount => instantCleanseDebuffCount;

        public Sprite Icon => icon;
        public Color BadgeColor => badgeColor;
        public GameObject VfxPrefab => vfxPrefab;

        public static StatusEffectSO CreateTransient(
            string statusId,
            string displayName,
            StatusEffectCategory category,
            bool isDebuff,
            int baseDurationTurns,
            StatusTickTiming tickTiming = StatusTickTiming.OnTurnStart,
            StatusStackRule stackRule = StatusStackRule.RefreshDuration,
            int maxStacks = 1,
            int damagePerTick = 0,
            int healPerTick = 0,
            int energyDeltaPerTick = 0,
            float outgoingDamageMultiplier = 1f,
            float incomingDamageMultiplier = 1f,
            float additiveMissChance = 0f,
            bool preventsAction = false,
            bool forcesFallback = false)
        {
            var instance = CreateInstance<StatusEffectSO>();
            instance.statusId = statusId;
            instance.displayName = displayName;
            instance.category = category;
            instance.isDebuff = isDebuff;
            instance.baseDurationTurns = Mathf.Max(0, baseDurationTurns);
            instance.tickTiming = tickTiming;
            instance.stackRule = stackRule;
            instance.maxStacks = Mathf.Max(1, maxStacks);
            instance.damagePerTick = Mathf.Max(0, damagePerTick);
            instance.healPerTick = Mathf.Max(0, healPerTick);
            instance.energyDeltaPerTick = energyDeltaPerTick;
            instance.outgoingDamageMultiplier = Mathf.Max(0f, outgoingDamageMultiplier);
            instance.incomingDamageMultiplier = Mathf.Max(0f, incomingDamageMultiplier);
            instance.additiveMissChance = Mathf.Clamp01(additiveMissChance);
            instance.preventsAction = preventsAction;
            instance.forcesFallback = forcesFallback;
            return instance;
        }
    }
}
