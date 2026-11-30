using System;
using System.Collections.Generic;
using AAOH.Data;

namespace AAOH.Core
{
    /// <summary>
    /// Pure C# runtime wrapper holding a combatant's mutable HP, Shield, Energy, cooldowns,
    /// temporary stat modifiers, control state, and active status effects without mutating SOs.
    /// </summary>
    public sealed class CombatantState
    {
        private readonly List<SpellSO> _loadout = new List<SpellSO>(8);
        private readonly Dictionary<string, int> _cooldownsBySpellId = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float> _realTimeCooldownsBySpellId = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _cooldownKeyScratch = new List<string>(8);
        private readonly List<ActiveStatusInstance> _activeStatuses = new List<ActiveStatusInstance>(8);
        private readonly List<TemporaryStatModifier> _tempModifiers = new List<TemporaryStatModifier>(4);
        private readonly CombatConfigSO _config;

        private float _realTimeEnergyAccumulator;

        public CombatantId Id { get; }
        public string DisplayName { get; }
        public GuildSO Guild { get; }
        public CombatPathSO CombatPath { get; }
        public CombatElement PrimaryDefendingElement { get; }
        public SpellSO FallbackSpell { get; }

        public IReadOnlyList<SpellSO> Loadout => _loadout;
        public IReadOnlyList<ActiveStatusInstance> ActiveStatuses => _activeStatuses;
        public IReadOnlyList<TemporaryStatModifier> TemporaryModifiers => _tempModifiers;

        public int MaxHealth { get; }
        public int CurrentHealth { get; private set; }
        public int MaxEnergy { get; }
        public int CurrentEnergy { get; private set; }
        public int EnergyRegenPerTurn { get; }

        public int CurrentShield { get; private set; }
        public int MaxShield { get; private set; }
        public int TurnsTakenCount { get; private set; }
        public float RealTimeGlobalCooldownRemaining { get; private set; }

        public bool IsAlive => CurrentHealth > 0;
        public bool IsReadyForRealTimeAction => IsAlive && RealTimeGlobalCooldownRemaining <= 0.0001f;
        public bool PendingMoveSkip { get; private set; }
        public bool PendingForceFallback { get; private set; }
        public int ControlImmunityTurns { get; private set; }

        public CombatantState(
            CombatantId id,
            string displayName,
            CombatConfigSO config,
            GuildSO guild,
            CombatPathSO combatPath,
            IReadOnlyList<SpellSO> customLoadout = null)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            Guild = guild ?? throw new ArgumentNullException(nameof(guild));
            CombatPath = combatPath ?? throw new ArgumentNullException(nameof(combatPath));

            Id = id;
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? guild.GuildName : displayName;

            PrimaryDefendingElement = (guild.AffinityElements != null && guild.AffinityElements.Count > 0)
                ? guild.AffinityElements[0]
                : CombatElement.Null;

            int rawMaxHp = Math.Abs(combatPath.MaxHealthPercentModifier) > 0.0001f
                ? (int)Math.Round(config.BaseMaxHealth * (1f + combatPath.MaxHealthPercentModifier), MidpointRounding.AwayFromZero)
                : config.BaseMaxHealth + combatPath.MaxHealthModifier;
            MaxHealth = Math.Max(1, rawMaxHp);

            int hpDelta = MaxHealth - config.BaseMaxHealth;
            CurrentHealth = Clamp(config.StartingHealth + hpDelta, 1, MaxHealth);

            int rawMaxEnergy = config.BaseMaxEnergy + combatPath.MaxEnergyModifier;
            MaxEnergy = Math.Max(1, rawMaxEnergy);
            CurrentEnergy = Clamp(config.StartingEnergy + combatPath.MaxEnergyModifier, 0, MaxEnergy);

            EnergyRegenPerTurn = Math.Max(0, config.EnergyRegenPerTurn + combatPath.EnergyRegenModifier);

            IReadOnlyList<SpellSO> sourceSpells = (customLoadout != null && customLoadout.Count > 0)
                ? customLoadout
                : guild.StartingSpells;

            if (sourceSpells != null)
            {
                for (int i = 0; i < sourceSpells.Count; i++)
                {
                    SpellSO spell = sourceSpells[i];
                    if (spell != null && !_loadout.Contains(spell))
                    {
                        _loadout.Add(spell);
                    }
                }
            }

            FallbackSpell = guild.FallbackSpell;
            if (FallbackSpell == null)
            {
                for (int i = 0; i < _loadout.Count; i++)
                {
                    if (_loadout[i].IsFallbackSpell)
                    {
                        FallbackSpell = _loadout[i];
                        break;
                    }
                }
            }

            if (FallbackSpell != null && !_loadout.Contains(FallbackSpell))
            {
                _loadout.Add(FallbackSpell);
            }
        }

        public float GetEffectiveAttackPower()
        {
            return Math.Max(1f, _config.BaseAttackPower * (1f + CombatPath.AttackPowerPercentModifier));
        }

        public float GetEffectiveDefense(TerrainSO terrain = null, SpellSO incomingSpell = null)
        {
            StatusModifierSnapshot statusMods = ComputeStatusModifiers();
            float baseDef = _config.BaseDefense * (1f + CombatPath.DefensePercentModifier);
            float terrainDefMult = terrain != null ? terrain.GlobalDefenseMultiplier : 1f;
            float tempDefMult = GetTemporaryDefenseMultiplier();

            float effectiveDef = Math.Max(0f, baseDef * terrainDefMult * statusMods.DefenseMultiplier * tempDefMult);
            if (incomingSpell != null && incomingSpell.DefenseIgnoreRatio > 0f)
            {
                float ignore = Math.Max(0f, Math.Min(1f, incomingSpell.DefenseIgnoreRatio));
                effectiveDef *= (1f - ignore);
            }

            return effectiveDef;
        }

        public float GetEffectiveSpeed(TerrainSO terrain = null, SpellSO spell = null)
        {
            StatusModifierSnapshot statusMods = ComputeStatusModifiers();
            float baseSpd = _config.BaseSpeed * (1f + Guild.SpeedPercentBonus);
            float terrainSpdMult = terrain != null ? terrain.GlobalSpeedMultiplier : 1f;
            int priority = spell != null ? spell.SpeedPriorityBonus : 0;
            return Math.Max(1f, (baseSpd * terrainSpdMult * statusMods.SpeedMultiplier) + priority);
        }

        public float GetEffectiveAccuracy()
        {
            StatusModifierSnapshot statusMods = ComputeStatusModifiers();
            float acc = _config.BaseAccuracy + CombatPath.AccuracyModifier + statusMods.AccuracyDelta;
            return Clamp01(acc);
        }

        public float GetEffectiveEvasion()
        {
            StatusModifierSnapshot statusMods = ComputeStatusModifiers();
            if (statusMods.DisablesEvasion)
            {
                return 0f;
            }

            return Clamp01(Guild.EvasionBonus);
        }

        public int GetEffectiveEnergyCost(SpellSO spell)
        {
            if (spell == null) return 0;

            int cost = Math.Max(0, spell.EnergyCost);
            if (cost > 0 && Guild.UtilityEnergyCostReduction > 0 && spell.IsUtilityOrDebuffForCostPerk)
            {
                cost = Math.Max(0, cost - Guild.UtilityEnergyCostReduction);
            }

            return cost;
        }

        public int GetEffectiveCooldownTurns(SpellSO spell)
        {
            if (spell == null) return 0;

            int cd = Math.Max(0, spell.CooldownTurns);
            if (cd > 0 && Guild.ElectricCooldownReduction > 0 && spell.HasElement(CombatElement.Electric))
            {
                cd = Math.Max(1, cd - Guild.ElectricCooldownReduction);
            }

            StatusModifierSnapshot statusMods = ComputeStatusModifiers();
            if (statusMods.CooldownDeltaTurns != 0 && !spell.IsFallbackSpell)
            {
                cd = Math.Max(0, cd + statusMods.CooldownDeltaTurns);
            }

            return cd;
        }

        public int GetRemainingCooldown(SpellSO spell)
        {
            if (spell == null || string.IsNullOrEmpty(spell.SpellId))
            {
                return 0;
            }

            if (_cooldownsBySpellId.TryGetValue(spell.SpellId, out int turns) && turns > 0)
            {
                return turns;
            }

            if (_realTimeCooldownsBySpellId.TryGetValue(spell.SpellId, out float rtSeconds) && rtSeconds > 0.0001f)
            {
                float turnScale = Math.Max(0.5f, _config.StatusTickIntervalSeconds);
                return (int)Math.Ceiling(rtSeconds / turnScale);
            }

            return 0;
        }

        public float GetRemainingCooldownSeconds(SpellSO spell)
        {
            if (spell == null || string.IsNullOrEmpty(spell.SpellId))
            {
                return 0f;
            }

            return _realTimeCooldownsBySpellId.TryGetValue(spell.SpellId, out float sec) ? Math.Max(0f, sec) : 0f;
        }

        public bool IsSpellInLoadout(SpellSO spell)
        {
            if (spell == null)
            {
                return false;
            }

            if (spell == FallbackSpell)
            {
                return true;
            }

            for (int i = 0; i < _loadout.Count; i++)
            {
                if (_loadout[i] == spell)
                {
                    return true;
                }
            }

            return false;
        }

        public bool CanCastSpell(SpellSO spell, out string reason)
        {
            return CanCastSpell(spell, CombatPacingMode.TurnBased, out reason);
        }

        public bool CanCastSpell(SpellSO spell, CombatPacingMode pacingMode, out string reason)
        {
            if (!IsAlive)
            {
                reason = "Combatant is defeated.";
                return false;
            }

            if (spell == null)
            {
                reason = "Spell reference is null.";
                return false;
            }

            if (!IsSpellInLoadout(spell))
            {
                reason = $"Spell '{spell.DisplayName}' is not in {DisplayName}'s loadout.";
                return false;
            }

            StatusModifierSnapshot statusMods = ComputeStatusModifiers();
            if (pacingMode == CombatPacingMode.RealTime && (PendingMoveSkip || statusMods.PreventsAction))
            {
                reason = "Incapacitated by status effect.";
                return false;
            }

            if ((PendingForceFallback || statusMods.ForcesFallback) && !spell.IsFallbackSpell)
            {
                reason = "Forced into fallback action.";
                return false;
            }

            if (pacingMode == CombatPacingMode.RealTime && RealTimeGlobalCooldownRemaining > 0.0001f)
            {
                reason = $"Global cooldown active ({RealTimeGlobalCooldownRemaining:0.0}s remaining).";
                return false;
            }

            if (pacingMode == CombatPacingMode.RealTime)
            {
                float rtCd = GetRemainingCooldownSeconds(spell);
                if (rtCd > 0.0001f)
                {
                    reason = $"'{spell.DisplayName}' is on cooldown ({rtCd:0.0}s remaining).";
                    return false;
                }
            }
            else
            {
                int cd = GetRemainingCooldown(spell);
                if (cd > 0)
                {
                    reason = $"'{spell.DisplayName}' is on cooldown ({cd} turn(s) remaining).";
                    return false;
                }
            }

            int energyCost = GetEffectiveEnergyCost(spell);
            if (CurrentEnergy < energyCost)
            {
                reason = $"Insufficient energy ({CurrentEnergy}/{energyCost}).";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public void PopulateLegalSpells(List<SpellSO> buffer, CombatPacingMode pacingMode = CombatPacingMode.TurnBased)
        {
            if (buffer == null)
            {
                return;
            }

            buffer.Clear();
            if (!IsAlive)
            {
                return;
            }

            StatusModifierSnapshot statusMods = ComputeStatusModifiers();
            bool forceFallback = PendingForceFallback || statusMods.ForcesFallback;

            if (!forceFallback)
            {
                for (int i = 0; i < _loadout.Count; i++)
                {
                    SpellSO spell = _loadout[i];
                    if (spell != null && !spell.IsFallbackSpell && CanCastSpell(spell, pacingMode, out _))
                    {
                        buffer.Add(spell);
                    }
                }
            }

            if (FallbackSpell != null && (forceFallback || buffer.Count == 0) && CanCastSpell(FallbackSpell, pacingMode, out _))
            {
                buffer.Add(FallbackSpell);
            }
        }

        public bool TrySpendEnergy(int amount)
        {
            if (amount <= 0)
            {
                return true;
            }

            if (CurrentEnergy < amount)
            {
                return false;
            }

            CurrentEnergy -= amount;
            return true;
        }

        public int AdjustEnergy(int delta)
        {
            int previous = CurrentEnergy;
            CurrentEnergy = Clamp(CurrentEnergy + delta, 0, MaxEnergy);
            return CurrentEnergy - previous;
        }

        public bool AddRealTimeEnergyFraction(float amount)
        {
            if (amount <= 0f || CurrentEnergy >= MaxEnergy)
            {
                if (CurrentEnergy >= MaxEnergy) _realTimeEnergyAccumulator = 0f;
                return false;
            }

            _realTimeEnergyAccumulator += amount;
            int whole = (int)Math.Floor(_realTimeEnergyAccumulator);
            if (whole <= 0)
            {
                return false;
            }

            _realTimeEnergyAccumulator -= whole;
            int gained = AdjustEnergy(whole);
            return gained > 0;
        }

        public void GrantShield(int rawShieldAmount)
        {
            if (rawShieldAmount <= 0 || !IsAlive)
            {
                return;
            }

            float pathMult = Math.Max(0.1f, CombatPath.HealingAndShieldMultiplier);
            int scaled = Math.Max(1, (int)Math.Round(rawShieldAmount * pathMult, MidpointRounding.AwayFromZero));
            CurrentShield = Math.Max(CurrentShield, scaled);
            MaxShield = Math.Max(MaxShield, CurrentShield);
        }

        public void ClearShield()
        {
            CurrentShield = 0;
            MaxShield = 0;
        }

        public int ApplyDamage(int rawAmount)
        {
            return ApplyDamage(rawAmount, bypassShield: false, out _);
        }

        public int ApplyDamage(int rawAmount, bool bypassShield, out int shieldAbsorbed)
        {
            shieldAbsorbed = 0;
            if (rawAmount <= 0 || !IsAlive)
            {
                return 0;
            }

            int remaining = rawAmount;
            if (!bypassShield && CurrentShield > 0)
            {
                shieldAbsorbed = Math.Min(CurrentShield, remaining);
                CurrentShield -= shieldAbsorbed;
                remaining -= shieldAbsorbed;
                if (CurrentShield == 0)
                {
                    MaxShield = 0;
                }
            }

            if (remaining <= 0)
            {
                return 0;
            }

            int previous = CurrentHealth;
            CurrentHealth = Math.Max(0, CurrentHealth - remaining);
            return previous - CurrentHealth;
        }

        public int ApplyHeal(int rawAmount)
        {
            if (rawAmount <= 0 || !IsAlive)
            {
                return 0;
            }

            int previous = CurrentHealth;
            CurrentHealth = Math.Min(MaxHealth, CurrentHealth + rawAmount);
            return CurrentHealth - previous;
        }

        public void IncrementTurnsTaken()
        {
            TurnsTakenCount++;
        }

        public void PutSpellOnCooldown(SpellSO spell)
        {
            if (spell == null || string.IsNullOrEmpty(spell.SpellId))
            {
                return;
            }

            int effectiveCd = GetEffectiveCooldownTurns(spell);
            if (effectiveCd > 0)
            {
                _cooldownsBySpellId[spell.SpellId] = effectiveCd;
            }
        }

        public void PutSpellOnRealTimeCooldown(SpellSO spell, float secondsPerTurn)
        {
            if (spell == null || string.IsNullOrEmpty(spell.SpellId))
            {
                return;
            }

            int effectiveCd = GetEffectiveCooldownTurns(spell);
            if (effectiveCd > 0)
            {
                _realTimeCooldownsBySpellId[spell.SpellId] = effectiveCd * Math.Max(0.5f, secondsPerTurn);
            }
        }

        public void SetRealTimeGlobalCooldown(float baseSeconds, TerrainSO terrain)
        {
            float spd = GetEffectiveSpeed(terrain);
            RealTimeGlobalCooldownRemaining = Math.Max(0.35f, baseSeconds * (_config.BaseSpeed / spd));
        }

        public void TickCooldowns()
        {
            if (_cooldownsBySpellId.Count == 0)
            {
                return;
            }

            _cooldownKeyScratch.Clear();
            foreach (string key in _cooldownsBySpellId.Keys)
            {
                _cooldownKeyScratch.Add(key);
            }

            for (int i = 0; i < _cooldownKeyScratch.Count; i++)
            {
                string key = _cooldownKeyScratch[i];
                int next = _cooldownsBySpellId[key] - 1;
                if (next <= 0)
                {
                    _cooldownsBySpellId.Remove(key);
                }
                else
                {
                    _cooldownsBySpellId[key] = next;
                }
            }
        }

        public void TickRealTimeCooldowns(float deltaSeconds)
        {
            if (deltaSeconds <= 0f)
            {
                return;
            }

            if (RealTimeGlobalCooldownRemaining > 0f)
            {
                RealTimeGlobalCooldownRemaining = Math.Max(0f, RealTimeGlobalCooldownRemaining - deltaSeconds);
            }

            if (_realTimeCooldownsBySpellId.Count == 0)
            {
                return;
            }

            _cooldownKeyScratch.Clear();
            foreach (string key in _realTimeCooldownsBySpellId.Keys)
            {
                _cooldownKeyScratch.Add(key);
            }

            for (int i = 0; i < _cooldownKeyScratch.Count; i++)
            {
                string key = _cooldownKeyScratch[i];
                float next = _realTimeCooldownsBySpellId[key] - deltaSeconds;
                if (next <= 0.0001f)
                {
                    _realTimeCooldownsBySpellId.Remove(key);
                }
                else
                {
                    _realTimeCooldownsBySpellId[key] = next;
                }
            }
        }

        public void SyncCooldownsOnModeChange(CombatPacingMode newMode, float secondsPerTurn)
        {
            float scale = Math.Max(0.5f, secondsPerTurn);
            if (newMode == CombatPacingMode.RealTime)
            {
                foreach (KeyValuePair<string, int> kv in _cooldownsBySpellId)
                {
                    if (kv.Value > 0)
                    {
                        _realTimeCooldownsBySpellId[kv.Key] = kv.Value * scale;
                    }
                }
                _cooldownsBySpellId.Clear();
            }
            else
            {
                foreach (KeyValuePair<string, float> kv in _realTimeCooldownsBySpellId)
                {
                    int turns = (int)Math.Ceiling(kv.Value / scale);
                    if (turns > 0)
                    {
                        _cooldownsBySpellId[kv.Key] = turns;
                    }
                }
                _realTimeCooldownsBySpellId.Clear();
                RealTimeGlobalCooldownRemaining = 0f;
            }
        }

        public void AddOrRefreshTemporaryDefenseModifier(string tag, float defenseDeltaRatio, int durationTurns)
        {
            if (Math.Abs(defenseDeltaRatio) <= 0.0001f || durationTurns <= 0 || !IsAlive)
            {
                return;
            }

            float tickInterval = Math.Max(0.5f, _config.StatusTickIntervalSeconds);
            for (int i = _tempModifiers.Count - 1; i >= 0; i--)
            {
                if (string.Equals(_tempModifiers[i].SourceTag, tag, StringComparison.OrdinalIgnoreCase))
                {
                    _tempModifiers.RemoveAt(i);
                }
            }

            _tempModifiers.Add(new TemporaryStatModifier(tag, defenseDeltaRatio, durationTurns, tickInterval));
        }

        public void TickTemporaryModifiers()
        {
            float tickInterval = Math.Max(0.5f, _config.StatusTickIntervalSeconds);
            for (int i = _tempModifiers.Count - 1; i >= 0; i--)
            {
                _tempModifiers[i].DecrementTurn(tickInterval);
                if (_tempModifiers[i].IsExpired)
                {
                    _tempModifiers.RemoveAt(i);
                }
            }
        }

        public void TickTemporaryModifiersRealTime(float deltaSeconds)
        {
            float tickInterval = Math.Max(0.5f, _config.StatusTickIntervalSeconds);
            for (int i = _tempModifiers.Count - 1; i >= 0; i--)
            {
                _tempModifiers[i].TickSeconds(deltaSeconds, tickInterval);
                if (_tempModifiers[i].IsExpired)
                {
                    _tempModifiers.RemoveAt(i);
                }
            }
        }

        public int StripTemporaryBuffs(int maxCount)
        {
            int stripped = 0;
            for (int i = _tempModifiers.Count - 1; i >= 0 && stripped < maxCount; i--)
            {
                if (_tempModifiers[i].DefenseDeltaRatio > 0f)
                {
                    _tempModifiers.RemoveAt(i);
                    stripped++;
                }
            }
            return stripped;
        }

        public int CleanseTemporaryDebuffs(int maxCount)
        {
            int cleansed = 0;
            for (int i = _tempModifiers.Count - 1; i >= 0 && cleansed < maxCount; i--)
            {
                if (_tempModifiers[i].DefenseDeltaRatio < 0f)
                {
                    _tempModifiers.RemoveAt(i);
                    cleansed++;
                }
            }
            return cleansed;
        }

        public bool TryApplyControlMoveSkip()
        {
            if (ControlImmunityTurns > 0 || PendingMoveSkip)
            {
                return false;
            }

            PendingMoveSkip = true;
            ControlImmunityTurns = 1;
            return true;
        }

        public bool TryApplyForceFallback()
        {
            if (ControlImmunityTurns > 0 || PendingForceFallback)
            {
                return false;
            }

            PendingForceFallback = true;
            ControlImmunityTurns = 1;
            return true;
        }

        public void ConsumeMoveSkip() => PendingMoveSkip = false;
        public void ConsumeForceFallback() => PendingForceFallback = false;

        public void TickControlImmunity()
        {
            if (ControlImmunityTurns > 0)
            {
                ControlImmunityTurns--;
            }
        }

        public ActiveStatusInstance ApplyOrRefreshStatus(
            StatusEffectSO statusSo,
            CombatantId sourceCombatant,
            out bool wasRefreshed,
            out bool didChange)
        {
            return ApplyOrRefreshStatus(statusSo, sourceCombatant, 0, 1, out wasRefreshed, out didChange);
        }

        public ActiveStatusInstance ApplyOrRefreshStatus(
            StatusEffectSO statusSo,
            CombatantId sourceCombatant,
            int durationTurnsOverride,
            int stacksToApply,
            out bool wasRefreshed,
            out bool didChange)
        {
            wasRefreshed = false;
            didChange = false;

            if (statusSo == null || !IsAlive)
            {
                return null;
            }

            float tickInterval = Math.Max(0.5f, _config.StatusTickIntervalSeconds);
            for (int i = 0; i < _activeStatuses.Count; i++)
            {
                ActiveStatusInstance existing = _activeStatuses[i];
                if (string.Equals(existing.Definition.StatusId, statusSo.StatusId, StringComparison.OrdinalIgnoreCase))
                {
                    wasRefreshed = true;
                    didChange = existing.Reapply(sourceCombatant, durationTurnsOverride, stacksToApply);
                    return existing;
                }
            }

            var created = new ActiveStatusInstance(statusSo, sourceCombatant, durationTurnsOverride, stacksToApply, tickInterval);
            _activeStatuses.Add(created);
            didChange = true;
            return created;
        }

        public StatusModifierSnapshot ComputeStatusModifiers()
        {
            float outgoing = 1f;
            float incoming = 1f;
            float miss = 0f;
            bool preventsAction = false;
            bool forcesFallback = false;

            float healingReceivedMult = 1f;
            float speedMult = 1f;
            float defenseMult = 1f;
            int cdDelta = 0;
            float accuracyDelta = 0f;
            bool disablesEvasion = false;
            bool dodgesNext = false;
            float breakHitMult = 1f;
            float electricTakenMult = 1f;
            float fumbleChance = 0f;
            int fumbleLoss = 0;
            int reactiveThorns = 0;

            for (int i = 0; i < _activeStatuses.Count; i++)
            {
                ActiveStatusInstance inst = _activeStatuses[i];
                if (inst.IsExpired)
                {
                    continue;
                }

                StatusEffectSO def = inst.Definition;
                outgoing *= def.OutgoingDamageMultiplier;
                incoming *= def.IncomingDamageMultiplier;
                miss += def.AdditiveMissChance * inst.Stacks;
                preventsAction |= def.PreventsAction;
                forcesFallback |= def.ForcesFallback;

                healingReceivedMult *= def.HealingReceivedMultiplier;
                speedMult *= def.SpeedMultiplier;
                defenseMult *= def.DefenseMultiplier;
                cdDelta += def.CooldownDeltaTurns;
                accuracyDelta += def.AccuracyDelta;
                disablesEvasion |= def.DisablesEvasion;
                dodgesNext |= def.DodgesNextAttack;

                if (def.BreaksOnIncomingHit && def.OnBreakHitDamageMultiplier > 1f)
                {
                    breakHitMult *= def.OnBreakHitDamageMultiplier;
                }

                if (CombatConfigSO.NormalizeElement(def.BonusTakenDamageElement) == CombatElement.Electric &&
                    def.BonusTakenElementDamageRatio > 0f)
                {
                    electricTakenMult *= (1f + def.BonusTakenElementDamageRatio);
                }

                if (def.FumbleChance > fumbleChance)
                {
                    fumbleChance = def.FumbleChance;
                    fumbleLoss = def.FumbleEnergyLoss;
                }

                reactiveThorns += def.ReactiveThornsDamage;
            }

            return new StatusModifierSnapshot(
                outgoing,
                incoming,
                miss,
                preventsAction,
                forcesFallback,
                Math.Max(0f, healingReceivedMult),
                Math.Max(0.1f, speedMult),
                Math.Max(0.1f, defenseMult),
                cdDelta,
                accuracyDelta,
                disablesEvasion,
                dodgesNext,
                breakHitMult,
                electricTakenMult,
                fumbleChance,
                fumbleLoss,
                reactiveThorns);
        }

        private float GetTemporaryDefenseMultiplier()
        {
            float mult = 1f;
            for (int i = 0; i < _tempModifiers.Count; i++)
            {
                if (!_tempModifiers[i].IsExpired)
                {
                    mult *= (1f + _tempModifiers[i].DefenseDeltaRatio);
                }
            }
            return Math.Max(0.1f, mult);
        }

        public ActiveStatusInstance GetActiveStatus(string statusId)
        {
            if (string.IsNullOrWhiteSpace(statusId))
            {
                return null;
            }

            for (int i = 0; i < _activeStatuses.Count; i++)
            {
                ActiveStatusInstance inst = _activeStatuses[i];
                if (!inst.IsExpired && string.Equals(inst.Definition.StatusId, statusId, StringComparison.OrdinalIgnoreCase))
                {
                    return inst;
                }
            }

            return null;
        }

        public void RemoveStatusAt(int index)
        {
            if (index >= 0 && index < _activeStatuses.Count)
            {
                ActiveStatusInstance removed = _activeStatuses[index];
                _activeStatuses.RemoveAt(index);
                if (removed != null && removed.Definition.ShieldAmount > 0)
                {
                    ClearShield();
                }
            }
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }
    }
}
