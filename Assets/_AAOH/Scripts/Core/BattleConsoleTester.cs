using System;
using System.Collections.Generic;
using AAOH.Data;
using UnityEngine;

namespace AAOH.Core
{
    /// <summary>
    /// Drop onto any GameObject in an empty scene and press Play to watch a full
    /// AI-vs-AI match resolve in the Unity Console using Phase 1 ScriptableObjects
    /// (or auto-created transient Master Spec fixtures if no assets are assigned).
    /// </summary>
    public sealed class BattleConsoleTester : MonoBehaviour
    {
        [Header("Optional Phase 1 Assets (Auto-Generated In-Memory If Null)")]
        [SerializeField] private CombatConfigSO combatConfig = null;
        [SerializeField] private SpellDatabaseSO spellDatabase = null;
        [SerializeField] private TerrainSO terrain = null;
        [SerializeField] private GuildSO playerGuild = null;
        [SerializeField] private CombatPathSO playerPath = null;
        [SerializeField] private GuildSO opponentGuild = null;
        [SerializeField] private CombatPathSO opponentPath = null;

        [Header("Simulation Settings")]
        [SerializeField] private CombatPacingMode pacingMode = CombatPacingMode.TurnBased;
        [SerializeField] private bool autoStartOnPlay = true;
        [Tooltip("Delay between turns in seconds. Set to 0 for instant full-match resolution.")]
        [Min(0f)] [SerializeField] private float stepDelaySeconds = 0.4f;
        [SerializeField] private bool useFixedSeed = true;
        [SerializeField] private int randomSeed = 42;

        private readonly List<ScriptableObject> _transientObjects = new List<ScriptableObject>();
        private CombatManager _combatManager;
        private AICombatController _playerAi;
        private AICombatController _opponentAi;
        private float _stepTimer;
        private bool _matchStarted;

        public CombatManager CombatManager => _combatManager;

        private void Start()
        {
            if (autoStartOnPlay)
            {
                StartSimulation();
            }
        }

        private void Update()
        {
            if (!_matchStarted || _combatManager == null || !_combatManager.IsMatchActive)
            {
                return;
            }

            if (_combatManager.PacingMode == CombatPacingMode.RealTime)
            {
                _combatManager.Tick(Time.deltaTime);
                TryStepRealTimeAi(CombatantId.Player, _playerAi);
                TryStepRealTimeAi(CombatantId.Opponent, _opponentAi);
                return;
            }

            if (stepDelaySeconds <= 0f)
            {
                RunUntilMatchEnd();
                return;
            }

            _stepTimer -= Time.deltaTime;
            if (_stepTimer <= 0f)
            {
                _stepTimer = stepDelaySeconds;
                StepSingleAiTurn();
            }
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            CleanupTransientObjects();
        }

        [ContextMenu("Start AI vs AI Match")]
        public void StartSimulation()
        {
            UnsubscribeEvents();
            CleanupTransientObjects();

            MatchSetup setup = BuildMatchSetup();
            IRandomProvider sharedRng = useFixedSeed
                ? new SystemRandomProvider(randomSeed)
                : new SystemRandomProvider();

            _combatManager = new CombatManager();
            _playerAi = new AICombatController(sharedRng);
            _opponentAi = new AICombatController(sharedRng);

            SubscribeEvents();
            _combatManager.StartMatch(setup);
            _matchStarted = true;
            _stepTimer = stepDelaySeconds;

            if (stepDelaySeconds <= 0f)
            {
                RunUntilMatchEnd();
            }
        }

        [ContextMenu("Run Instant Full Match Now")]
        public void RunInstantMatch()
        {
            float previousDelay = stepDelaySeconds;
            stepDelaySeconds = 0f;
            StartSimulation();
            stepDelaySeconds = previousDelay;
        }

        private void RunUntilMatchEnd()
        {
            int safetyGuard = 240;
            while (_combatManager.IsMatchActive && safetyGuard-- > 0)
            {
                if (_combatManager.PacingMode == CombatPacingMode.RealTime)
                {
                    _combatManager.Tick(0.5f);
                    TryStepRealTimeAi(CombatantId.Player, _playerAi);
                    TryStepRealTimeAi(CombatantId.Opponent, _opponentAi);
                }
                else
                {
                    StepSingleAiTurn();
                }
            }
        }

        private void TryStepRealTimeAi(CombatantId id, AICombatController ai)
        {
            if (_combatManager == null || !_combatManager.IsMatchActive) return;

            CombatantState state = _combatManager.State.GetCombatant(id);
            if (!state.IsReadyForRealTimeAction) return;

            SpellSO chosenSpell = ai.SelectBestSpell(_combatManager.State, id);
            if (chosenSpell != null)
            {
                _combatManager.TryExecuteAction(id, chosenSpell, out _);
            }
        }

        private void StepSingleAiTurn()
        {
            if (_combatManager == null || !_combatManager.IsMatchActive)
            {
                return;
            }

            CombatantId activeId = _combatManager.State.ActiveCombatantId;
            AICombatController activeAi = activeId == CombatantId.Player ? _playerAi : _opponentAi;
            SpellSO chosenSpell = activeAi.SelectBestSpell(_combatManager.State, activeId);

            if (chosenSpell == null)
            {
                Debug.LogWarning($"[AAOH Sim] No legal spell found for {activeId}.");
                return;
            }

            _combatManager.TryExecuteAction(activeId, chosenSpell, out TurnActionResult result);
            if (!result.Accepted)
            {
                Debug.LogWarning($"[AAOH Sim] Action rejected for {activeId}: {result.FailureReason}");
            }
        }

        private MatchSetup BuildMatchSetup()
        {
            CombatConfigSO cfg = combatConfig != null
                ? combatConfig
                : Track(CombatConfigSO.CreateTransient());

            StatusEffectSO burn = Track(StatusEffectSO.CreateTransient(
                "BURN", "Burn", StatusEffectCategory.DamageOverTime, true, 3,
                StatusTickTiming.OnTurnStart, StatusStackRule.StackIntensity, 3, damagePerTick: 35));

            StatusEffectSO chill = Track(StatusEffectSO.CreateTransient(
                "CHILL", "Chill", StatusEffectCategory.SpeedAndCooldownDebuff, true, 2,
                StatusTickTiming.None, StatusStackRule.RefreshDuration, 1));

            StatusEffectSO freeze = Track(StatusEffectSO.CreateTransient(
                "FREEZE", "Freeze", StatusEffectCategory.Control, true, 1,
                StatusTickTiming.OnTurnStart, StatusStackRule.IgnoreIfActive, 1,
                preventsAction: true));

            SpellSO struggle = Track(SpellSO.CreateTransient(
                "STRUGGLE", "Struggle", GuildType.Gambit, CombatElement.Null,
                energyCost: 0, cooldownTurns: 0, baseDamage: 65,
                category: SpellCategory.Fallback, damageClass: DamageClass.Fallback,
                isFallbackSpell: true, isBluffEligible: false));

            SpellSO fireball = Track(SpellSO.CreateTransient(
                "FIREBALL", "Fireball", GuildType.Magma, CombatElement.Fire,
                energyCost: 25, cooldownTurns: 1, baseDamage: 125,
                appliedStatusEffect: burn, statusApplyChance: 0.40f));

            SpellSO volcanicAsteroid = Track(SpellSO.CreateTransient(
                "VOLCANIC_ASTEROID", "Volcanic Asteroid", GuildType.Magma, CombatElement.Fire,
                energyCost: 50, cooldownTurns: 4, baseDamage: 220,
                tier: SpellTier.Tier3, damageClass: DamageClass.SuperHeavy,
                hasSecondaryElement: true, secondaryElement: CombatElement.Earth,
                appliedStatusEffect: burn, statusApplyChance: 1.0f));

            SpellSO royalInferno = Track(SpellSO.CreateTransient(
                "ROYAL_INFERNO", "Royal Inferno", GuildType.Magma, CombatElement.Fire,
                energyCost: 55, cooldownTurns: 5, baseDamage: 240,
                tier: SpellTier.Tier3, damageClass: DamageClass.SuperHeavy,
                hasSecondaryElement: true, secondaryElement: CombatElement.Light,
                appliedStatusEffect: burn, statusApplyChance: 1.0f));

            SpellSO aquaImpact = Track(SpellSO.CreateTransient(
                "AQUA_IMPACT", "Aqua Impact", GuildType.Aqua, CombatElement.Water,
                energyCost: 20, cooldownTurns: 1, baseDamage: 110));

            SpellSO surf = Track(SpellSO.CreateTransient(
                "SURF", "Surf", GuildType.Aqua, CombatElement.Water,
                energyCost: 35, cooldownTurns: 2, baseDamage: 155,
                tier: SpellTier.Tier2, damageClass: DamageClass.Heavy));

            SpellSO auroraBeam = Track(SpellSO.CreateTransient(
                "AURORA_BEAM", "Aurora Beam", GuildType.Aqua, CombatElement.Ice,
                energyCost: 30, cooldownTurns: 2, baseDamage: 135,
                appliedStatusEffect: chill, statusApplyChance: 0.30f));

            SpellSO blizzard = Track(SpellSO.CreateTransient(
                "BLIZZARD", "Blizzard", GuildType.Aqua, CombatElement.Ice,
                energyCost: 45, cooldownTurns: 4, baseDamage: 180,
                category: SpellCategory.Control, tier: SpellTier.Tier3, damageClass: DamageClass.Heavy,
                appliedStatusEffect: freeze, statusApplyChance: 0.45f));

            SpellDatabaseSO db = spellDatabase != null
                ? spellDatabase
                : Track(SpellDatabaseSO.CreateTransient(new[]
                {
                    fireball, volcanicAsteroid, royalInferno, aquaImpact, surf, auroraBeam, blizzard, struggle
                }));

            GuildSO pGuild = playerGuild != null
                ? playerGuild
                : Track(GuildSO.CreateTransient(
                    "MAGMA", GuildType.Magma, "Magma", "Molten Core",
                    new Color(0.95f, 0.32f, 0.14f, 1f),
                    new[] { CombatElement.Fire, CombatElement.Earth }, 0.15f,
                    startingSpells: new[] { fireball, volcanicAsteroid, royalInferno },
                    fallbackSpell: struggle));

            GuildSO oGuild = opponentGuild != null
                ? opponentGuild
                : Track(GuildSO.CreateTransient(
                    "AQUA", GuildType.Aqua, "Aqua", "Tidal Resilience",
                    new Color(0.15f, 0.65f, 0.95f, 1f),
                    new[] { CombatElement.Water, CombatElement.Ice }, 0.15f,
                    startingSpells: new[] { aquaImpact, surf, auroraBeam, blizzard },
                    fallbackSpell: struggle));

            CombatPathSO pPath = playerPath != null
                ? playerPath
                : Track(CombatPathSO.CreateTransient(
                    "AGGRESSIVE", CombatPathType.Aggressive, "Aggressive", Color.red,
                    maxHealthModifier: -100, outgoingDamageMultiplier: 1.20f,
                    aiDamageWeight: 1.40f, aiDefenseAndHealWeight: 0.65f, aiStatusAndControlWeight: 1.05f,
                    aiPreferredEnergyReserve: 0));

            CombatPathSO oPath = opponentPath != null
                ? opponentPath
                : Track(CombatPathSO.CreateTransient(
                    "DEFENSIVE", CombatPathType.Defensive, "Defensive", Color.blue,
                    maxHealthModifier: 200, incomingDamageMultiplier: 0.85f, healingMultiplier: 1.15f,
                    aiDamageWeight: 0.80f, aiDefenseAndHealWeight: 1.40f, aiStatusAndControlWeight: 1.20f,
                    aiPreferredEnergyReserve: 15));

            TerrainSO activeTerrain = terrain != null
                ? terrain
                : Track(TerrainSO.CreateTransient(
                    "VOLCANIC_RUINS", TerrainType.VolcanicRuins, "Volcanic Ruins",
                    CombatElement.Fire, 0.20f,
                    new[] { GuildType.Magma }, new[] { GuildType.Aqua }));

            return new MatchSetup(
                cfg,
                activeTerrain,
                db,
                pGuild,
                pPath,
                oGuild,
                oPath,
                playerName: $"AI_1 ({pGuild.GuildName}/{pPath.DisplayName})",
                opponentName: $"AI_2 ({oGuild.GuildName}/{oPath.DisplayName})",
                startingCombatant: CombatantId.Player,
                randomSeed: useFixedSeed ? randomSeed : (int?)null,
                pacingMode: pacingMode);
        }

        private T Track<T>(T obj) where T : ScriptableObject
        {
            if (obj != null)
            {
                _transientObjects.Add(obj);
            }
            return obj;
        }

        private void CleanupTransientObjects()
        {
            for (int i = 0; i < _transientObjects.Count; i++)
            {
                if (_transientObjects[i] != null)
                {
                    Destroy(_transientObjects[i]);
                }
            }
            _transientObjects.Clear();
        }

        private void SubscribeEvents()
        {
            if (_combatManager == null) return;
            _combatManager.OnBattleStarted += HandleBattleStarted;
            _combatManager.OnTurnChanged += HandleTurnChanged;
            _combatManager.OnSpellCast += HandleSpellCast;
            _combatManager.OnDamageDealt += HandleDamageDealt;
            _combatManager.OnHealApplied += HandleHealApplied;
            _combatManager.OnStatusApplied += HandleStatusApplied;
            _combatManager.OnStatusTicked += HandleStatusTicked;
            _combatManager.OnStatusExpired += HandleStatusExpired;
            _combatManager.OnActionSkipped += HandleActionSkipped;
            _combatManager.OnBattleEnded += HandleBattleEnded;
        }

        private void UnsubscribeEvents()
        {
            if (_combatManager == null) return;
            _combatManager.OnBattleStarted -= HandleBattleStarted;
            _combatManager.OnTurnChanged -= HandleTurnChanged;
            _combatManager.OnSpellCast -= HandleSpellCast;
            _combatManager.OnDamageDealt -= HandleDamageDealt;
            _combatManager.OnHealApplied -= HandleHealApplied;
            _combatManager.OnStatusApplied -= HandleStatusApplied;
            _combatManager.OnStatusTicked -= HandleStatusTicked;
            _combatManager.OnStatusExpired -= HandleStatusExpired;
            _combatManager.OnActionSkipped -= HandleActionSkipped;
            _combatManager.OnBattleEnded -= HandleBattleEnded;
        }

        private void HandleBattleStarted(BattleStartedEvent evt)
        {
            string terrainName = evt.Terrain != null ? evt.Terrain.DisplayName : "Neutral Arena";
            Debug.Log(
                $"[AAOH Battle Started | Mode: {evt.PacingMode}] Terrain: {terrainName} | " +
                $"Player: {evt.PlayerGuild.GuildName} ({evt.PlayerPath.DisplayName}, {evt.PlayerMaxHealth} HP / {evt.PlayerMaxEnergy} EN) vs " +
                $"Opponent: {evt.OpponentGuild.GuildName} ({evt.OpponentPath.DisplayName}, {evt.OpponentMaxHealth} HP / {evt.OpponentMaxEnergy} EN)");
        }

        private void HandleTurnChanged(TurnChangedEvent evt)
        {
            Debug.Log($"[Round {evt.RoundNumber} | Turn {evt.TurnNumber}] Active: {evt.ActiveCombatant} (Energy: {evt.ActiveEnergy}/{evt.ActiveMaxEnergy})");
        }

        private void HandleSpellCast(SpellCastEvent evt)
        {
            string bluffNote = evt.WasBluffTriggered ? $" -> Bluff drew [{evt.ResolvedSpell.DisplayName}]" : string.Empty;
            string hitNote = evt.DidMiss ? "MISSED / DODGED!" : (evt.WasCritical ? "CRITICAL!" : "HIT");
            Debug.Log($"  -> {evt.Caster} cast [{evt.RequestedSpell.DisplayName}]{bluffNote} (-{evt.EnergySpent} EN) => {hitNote}");
        }

        private void HandleDamageDealt(DamageDealtEvent evt)
        {
            string source = evt.SourceSpell != null ? evt.SourceSpell.DisplayName : "Status/Thorns";
            string selfNote = evt.IsSelfDamage ? " (Self-Damage)" : string.Empty;
            string shieldNote = evt.ShieldAbsorbed > 0 ? $" [Shield Absorbed {evt.ShieldAbsorbed}]" : string.Empty;
            Debug.Log($"  -> {evt.Defender} took {evt.DamageAmount} HP dmg{shieldNote} from {source}{selfNote} (x{evt.TypeEffectiveness:0.00}) | HP: {evt.DefenderHealthAfter}/{evt.DefenderMaxHealth}");
        }

        private void HandleHealApplied(HealAppliedEvent evt)
        {
            string source = evt.SourceSpell != null ? evt.SourceSpell.DisplayName : "Arena/Status";
            Debug.Log($"  -> {evt.Target} healed +{evt.HealAmount} HP from {source} | HP: {evt.HealthAfter}/{evt.MaxHealth}");
        }

        private void HandleStatusApplied(StatusAppliedEvent evt)
        {
            string state = evt.WasRefreshed ? "refreshed" : "applied";
            Debug.Log($"  -> Status [{evt.StatusEffect.DisplayName}] {state} on {evt.Target} ({evt.Stacks} stack, {evt.RemainingTurns}t)");
        }

        private void HandleStatusTicked(StatusTickedEvent evt)
        {
            Debug.Log($"  -> Status Tick [{evt.StatusEffect.DisplayName}] on {evt.Target}: dmg={evt.DamageDealt}, heal={evt.HealAmount}, enDelta={evt.EnergyDelta}, rem={evt.RemainingTurnsAfter}t");
        }

        private void HandleStatusExpired(StatusExpiredEvent evt)
        {
            Debug.Log($"  -> Status [{evt.StatusEffect.DisplayName}] removed from {evt.Target} ({evt.Reason})");
        }

        private void HandleActionSkipped(ActionSkippedEvent evt)
        {
            Debug.Log($"  -> {evt.Combatant} skipped action: {evt.Reason}");
        }

        private void HandleBattleEnded(BattleEndedEvent evt)
        {
            Debug.Log(
                $"[AAOH Battle Ended] Outcome: {evt.Outcome} | Winner: {(evt.Winner.HasValue ? evt.Winner.Value.ToString() : "None")} | " +
                $"Rounds: {evt.TotalRounds}, Turns: {evt.TotalTurns} | Final HP -> Player: {evt.PlayerFinalHealth}, Opponent: {evt.OpponentFinalHealth} | Reason: {evt.EndReason}");
        }
    }
}
