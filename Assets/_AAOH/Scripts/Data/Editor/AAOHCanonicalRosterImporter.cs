using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AAOH.Data.Editor
{
    /// <summary>
    /// JSON-driven Editor importer and exporter synchronized with the Master Specification
    /// (CombatConfig, 10 Status Effects, 3 Combat Paths, 30 Spells, 5 Guilds, and 10 Terrains).
    /// </summary>
    public static class AAOHCanonicalRosterImporter
    {
        public const string DefaultJsonAssetPath = "Assets/_AAOH/DataAssets/CanonicalRoster.json";
        private const string DataAssetsRoot = "Assets/_AAOH/DataAssets";
        private const string ConfigFolder = DataAssetsRoot + "/Config";
        private const string StatusFolder = DataAssetsRoot + "/StatusEffects";
        private const string SpellsFolder = DataAssetsRoot + "/Spells";
        private const string GuildsFolder = DataAssetsRoot + "/Guilds";
        private const string PathsFolder = DataAssetsRoot + "/Paths";
        private const string TerrainsFolder = DataAssetsRoot + "/Terrains";

        [MenuItem("AAOH/Data/Export Master Assets -> Canonical Roster JSON", priority = 11)]
        public static void ExportCanonicalRosterJson()
        {
            ExportToJsonPath(DefaultJsonAssetPath);
        }

        [MenuItem("AAOH/Data/Import Full Canonical Roster (JSON -> Assets)", priority = 12)]
        public static void ImportCanonicalRosterAssets()
        {
            ImportFromJsonPath(DefaultJsonAssetPath);
        }

        public static void ExportToJsonPath(string jsonAssetPath)
        {
            if (string.IsNullOrWhiteSpace(jsonAssetPath))
            {
                Debug.LogError("[AAOH Exporter] Target JSON path is empty.");
                return;
            }

            var root = new CanonicalRosterRoot
            {
                combatConfig = BuildCombatConfigJson(
                    AssetDatabase.LoadAssetAtPath<CombatConfigSO>(ConfigFolder + "/CombatConfig.asset")),
                statusEffects = BuildStatusEffectJsonList(),
                paths = BuildPathJsonList(),
                spells = BuildSpellJsonList(),
                guilds = BuildGuildJsonList(),
                terrains = BuildTerrainJsonList()
            };

            string directory = Path.GetDirectoryName(jsonAssetPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonUtility.ToJson(root, true);
            File.WriteAllText(jsonAssetPath, json);
            AssetDatabase.Refresh();

            Debug.Log(
                $"[AAOH Exporter] Exported Master Spec roster to '{jsonAssetPath}': " +
                $"{root.guilds.Length} Guilds, {root.paths.Length} Paths, {root.terrains.Length} Terrains, " +
                $"{root.spells.Length} Spells, {root.statusEffects.Length} StatusEffects.");
        }

        public static void ImportFromJsonPath(string jsonAssetPath)
        {
            if (string.IsNullOrWhiteSpace(jsonAssetPath) || !File.Exists(jsonAssetPath))
            {
                Debug.LogError($"[AAOH Importer] Canonical roster JSON not found at '{jsonAssetPath}'.");
                return;
            }

            string json = File.ReadAllText(jsonAssetPath);
            CanonicalRosterRoot roster = JsonUtility.FromJson<CanonicalRosterRoot>(json);
            if (roster == null)
            {
                Debug.LogError("[AAOH Importer] Failed to deserialize CanonicalRoster.json.");
                return;
            }

            EnsureFolderHierarchy();

            ImportCombatConfig(roster.combatConfig);
            Dictionary<string, StatusEffectSO> statusMap = ImportStatusEffects(roster.statusEffects);
            Dictionary<string, SpellSO> spellMap = ImportSpells(roster.spells, statusMap);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            SpellDatabaseSO db = ImportSpellDatabase(roster.spells, spellMap);
            List<GuildSO> guilds = ImportGuilds(roster.guilds, spellMap);
            CombatPathConfigSO pathConfig = ImportPaths(roster.paths);
            List<TerrainSO> terrains = ImportTerrains(roster.terrains);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            AAOHArtAutoBinder.BindAllArtAssets();
            Selection.activeObject = db;

            Debug.Log(
                $"[AAOH Importer] Imported Canonical Roster: " +
                $"{guilds.Count} Guilds, {pathConfig.Paths.Count} Paths, {terrains.Count} Terrains, " +
                $"{spellMap.Count} Spells, {statusMap.Count} StatusEffects.");
        }

        [MenuItem("AAOH/Data/Validate Full Canonical Roster", priority = 13)]
        public static bool ValidateFullCanonicalRoster()
        {
            int errors = 0;

            var config = AssetDatabase.LoadAssetAtPath<CombatConfigSO>(ConfigFolder + "/CombatConfig.asset");
            if (config == null ||
                config.ElementalMatchups.Count == 0 ||
                config.BaseMaxHealth != 1000 ||
                config.BaseMaxEnergy != 100 ||
                config.EnergyRegenPerTurn != 25 ||
                !Mathf.Approximately(config.RealTimeEnergyRegenPerSecond, 12f) ||
                config.BaseAttackPower != 100 ||
                config.BaseDefense != 50 ||
                config.BaseSpeed != 100)
            {
                Debug.LogError("[AAOH Canonical Validation] CombatConfig.asset is missing or does not match Master Spec base stats.");
                errors++;
            }

            string[] statusGuids = AssetDatabase.FindAssets("t:StatusEffectSO", new[] { StatusFolder });
            if (statusGuids.Length != 10)
            {
                Debug.LogError($"[AAOH Canonical Validation] Expected 10 StatusEffectSO assets, found {statusGuids.Length}.");
                errors++;
            }

            var db = AssetDatabase.LoadAssetAtPath<SpellDatabaseSO>(SpellsFolder + "/SpellDatabase.asset");
            if (db == null || db.Spells.Count != 30)
            {
                Debug.LogError($"[AAOH Canonical Validation] Expected 30 spells in SpellDatabase.asset, found {db?.Spells.Count ?? 0}.");
                errors++;
            }
            else
            {
                var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < db.Spells.Count; i++)
                {
                    SpellSO s = db.Spells[i];
                    if (s == null || string.IsNullOrWhiteSpace(s.SpellId) || !ids.Add(s.SpellId))
                    {
                        Debug.LogError($"[AAOH Canonical Validation] Null or duplicate SpellSO at index {i}.");
                        errors++;
                    }
                }
            }

            var pathConfig = AssetDatabase.LoadAssetAtPath<CombatPathConfigSO>(PathsFolder + "/CombatPathConfig.asset");
            if (pathConfig == null || pathConfig.Paths.Count != 3 || pathConfig.DefaultPath == null)
            {
                Debug.LogError($"[AAOH Canonical Validation] Expected 3 CombatPaths in CombatPathConfig.asset, found {pathConfig?.Paths.Count ?? 0}.");
                errors++;
            }

            string[] guildGuids = AssetDatabase.FindAssets("t:GuildSO", new[] { GuildsFolder });
            if (guildGuids.Length != 5)
            {
                Debug.LogError($"[AAOH Canonical Validation] Expected 5 GuildSO assets, found {guildGuids.Length}.");
                errors++;
            }
            else
            {
                foreach (string guid in guildGuids)
                {
                    var g = AssetDatabase.LoadAssetAtPath<GuildSO>(AssetDatabase.GUIDToAssetPath(guid));
                    if (g == null || g.StartingSpells.Count < 4 || g.FallbackSpell == null)
                    {
                        Debug.LogError($"[AAOH Canonical Validation] Guild '{g?.GuildName}' missing starting spells (>= 4) or fallback spell.");
                        errors++;
                    }
                }
            }

            string[] terrainGuids = AssetDatabase.FindAssets("t:TerrainSO", new[] { TerrainsFolder });
            if (terrainGuids.Length != 10)
            {
                Debug.LogError($"[AAOH Canonical Validation] Expected 10 TerrainSO assets, found {terrainGuids.Length}.");
                errors++;
            }

            if (errors == 0)
            {
                Debug.Log("[AAOH Canonical Validation] Full Canonical Roster verified (5 Guilds, 3 Paths, 10 Status Effects, 10 Terrains, 30 Spells, 0 errors).");
            }

            return errors == 0;
        }

        private static CombatConfigJson BuildCombatConfigJson(CombatConfigSO c)
        {
            if (c == null) return new CombatConfigJson();

            return new CombatConfigJson
            {
                baseMaxHealth = c.BaseMaxHealth,
                startingHealth = c.StartingHealth,
                baseMaxEnergy = c.BaseMaxEnergy,
                startingEnergy = c.StartingEnergy,
                energyRegenPerTurn = c.EnergyRegenPerTurn,
                realTimeEnergyRegenPerSecond = c.RealTimeEnergyRegenPerSecond,
                baseAttackPower = c.BaseAttackPower,
                baseDefense = c.BaseDefense,
                baseSpeed = c.BaseSpeed,
                baseCritChance = c.BaseCritChance,
                critDamageMultiplier = c.CritDamageMultiplier,
                baseAccuracy = c.BaseAccuracy,
                guildMatchDamageMultiplier = c.GuildMatchDamageMultiplier,
                terrainBoostedDamageMultiplier = c.TerrainBoostedDamageMultiplier,
                terrainWeakenedDamageMultiplier = c.TerrainWeakenedDamageMultiplier,
                statusTickIntervalSeconds = c.StatusTickIntervalSeconds,
                turnDurationSeconds = c.TurnDurationSeconds,
                roundTransitionDelaySeconds = c.RoundTransitionDelaySeconds,
                aiThinkDelaySeconds = c.aiThinkDelaySecondsValue(),
                maxRoundsPerMatch = c.MaxRoundsPerMatch,
                baseMissChance = c.BaseMissChance,
                maxMissChance = c.MaxMissChance,
                maxOffensiveBonusCap = c.MaxOffensiveBonusCap,
                superEffectiveMultiplier = c.SuperEffectiveMultiplier,
                neutralMultiplier = c.NeutralMultiplier,
                resistedMultiplier = c.ResistedMultiplier,
                bluffDamageScale = c.BluffDamageScale,
                bluffBackfireChance = c.BluffBackfireChance,
                bluffBackfireSelfDamageRatio = c.BluffBackfireSelfDamageRatio
            };
        }

        private static float aiThinkDelaySecondsValue(this CombatConfigSO c) => c.AiThinkDelaySeconds;

        private static StatusEffectJson[] BuildStatusEffectJsonList()
        {
            List<StatusEffectSO> assets = LoadSortedAssets<StatusEffectSO>(StatusFolder, s => s.StatusId);
            var list = new StatusEffectJson[assets.Count];
            for (int i = 0; i < assets.Count; i++)
            {
                StatusEffectSO s = assets[i];
                list[i] = new StatusEffectJson
                {
                    statusId = s.StatusId,
                    displayName = s.DisplayName,
                    description = s.Description,
                    category = s.Category.ToString(),
                    isDebuff = s.IsDebuff,
                    baseDurationTurns = s.BaseDurationTurns,
                    tickTiming = s.TickTiming.ToString(),
                    realTimeTickIntervalSeconds = s.RealTimeTickIntervalSeconds,
                    stackRule = s.StackRule.ToString(),
                    maxStacks = s.MaxStacks,
                    removalCondition = s.RemovalCondition.ToString(),
                    damagePerTick = s.DamagePerTick,
                    healPerTick = s.HealPerTick,
                    energyDeltaPerTick = s.EnergyDeltaPerTick,
                    outgoingDamageMultiplier = s.OutgoingDamageMultiplier,
                    incomingDamageMultiplier = s.IncomingDamageMultiplier,
                    healingReceivedMultiplier = s.HealingReceivedMultiplier,
                    speedMultiplier = s.SpeedMultiplier,
                    defenseMultiplier = s.DefenseMultiplier,
                    cooldownDeltaTurns = s.CooldownDeltaTurns,
                    additiveMissChance = s.AdditiveMissChance,
                    accuracyDelta = s.AccuracyDelta,
                    preventsAction = s.PreventsAction,
                    forcesFallback = s.ForcesFallback,
                    breaksOnIncomingHit = s.BreaksOnIncomingHit,
                    onBreakHitDamageMultiplier = s.OnBreakHitDamageMultiplier,
                    bonusTakenDamageElement = s.BonusTakenDamageElement.ToString(),
                    bonusTakenElementDamageRatio = s.BonusTakenElementDamageRatio,
                    fumbleChance = s.FumbleChance,
                    fumbleEnergyLoss = s.FumbleEnergyLoss,
                    disablesEvasion = s.DisablesEvasion,
                    shieldAmount = s.ShieldAmount,
                    reactiveThornsDamage = s.ReactiveThornsDamage,
                    dodgesNextAttack = s.DodgesNextAttack,
                    energyGainOnDodge = s.EnergyGainOnDodge,
                    instantCleanseDebuffCount = s.InstantCleanseDebuffCount,
                    badgeColorHex = "#" + ColorUtility.ToHtmlStringRGBA(s.BadgeColor)
                };
            }

            return list;
        }

        private static CombatPathJson[] BuildPathJsonList()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<CombatPathConfigSO>(PathsFolder + "/CombatPathConfig.asset");
            IReadOnlyList<CombatPathSO> source = cfg != null && cfg.Paths.Count > 0
                ? cfg.Paths
                : LoadSortedAssets<CombatPathSO>(PathsFolder, p => p.PathId);

            var list = new CombatPathJson[source.Count];
            for (int i = 0; i < source.Count; i++)
            {
                CombatPathSO p = source[i];
                list[i] = new CombatPathJson
                {
                    pathId = p.PathId,
                    pathType = p.PathType.ToString(),
                    displayName = p.DisplayName,
                    description = p.Description,
                    themeColorHex = "#" + ColorUtility.ToHtmlStringRGBA(p.ThemeColor),
                    maxHealthPercentModifier = p.MaxHealthPercentModifier,
                    attackPowerPercentModifier = p.AttackPowerPercentModifier,
                    defensePercentModifier = p.DefensePercentModifier,
                    critChanceBonus = p.CritChanceBonus,
                    energyRegenModifier = p.EnergyRegenModifier,
                    healingAndShieldMultiplier = p.HealingAndShieldMultiplier,
                    maxHealthModifier = p.MaxHealthModifier,
                    maxEnergyModifier = p.MaxEnergyModifier,
                    outgoingDamageMultiplier = p.OutgoingDamageMultiplier,
                    incomingDamageMultiplier = p.IncomingDamageMultiplier,
                    healingMultiplier = p.HealingMultiplier,
                    accuracyModifier = p.AccuracyModifier,
                    aiDamageWeight = p.AiDamageWeight,
                    aiDefenseAndHealWeight = p.AiDefenseAndHealWeight,
                    aiStatusAndControlWeight = p.AiStatusAndControlWeight,
                    aiPreferredEnergyReserve = p.AiPreferredEnergyReserve,
                    arenaAnchorDepthOffset = p.ArenaAnchorDepthOffset
                };
            }

            return list;
        }

        private static SpellJson[] BuildSpellJsonList()
        {
            var db = AssetDatabase.LoadAssetAtPath<SpellDatabaseSO>(SpellsFolder + "/SpellDatabase.asset");
            IReadOnlyList<SpellSO> source = db != null && db.Spells.Count > 0
                ? db.Spells
                : LoadSortedAssets<SpellSO>(SpellsFolder, s => s.SpellId);

            var list = new SpellJson[source.Count];
            for (int i = 0; i < source.Count; i++)
            {
                SpellSO s = source[i];
                list[i] = new SpellJson
                {
                    spellId = s.SpellId,
                    displayName = s.DisplayName,
                    description = s.Description,
                    category = s.Category.ToString(),
                    tier = s.Tier.ToString(),
                    damageClass = s.DamageClass.ToString(),
                    guildAffinity = s.GuildAffinity.ToString(),
                    primaryElement = s.PrimaryElement.ToString(),
                    hasSecondaryElement = s.HasSecondaryElement,
                    secondaryElement = s.SecondaryElement.ToString(),
                    energyCost = s.EnergyCost,
                    cooldownTurns = s.CooldownTurns,
                    baseDamage = s.BaseDamage,
                    baseHeal = s.BaseHeal,
                    baseShield = s.BaseShield,
                    lifestealRatio = s.LifestealRatio,
                    selfDamage = s.SelfDamage,
                    missChanceModifier = s.MissChanceModifier,
                    critChanceBonus = s.CritChanceBonus,
                    speedPriorityBonus = s.SpeedPriorityBonus,
                    defenseIgnoreRatio = s.DefenseIgnoreRatio,
                    lowHpTargetThreshold = s.LowHpTargetThreshold,
                    lowHpBonusDamageRatio = s.LowHpBonusDamageRatio,
                    blindedTargetBonusDamageRatio = s.BlindedTargetBonusDamageRatio,
                    stripEnemyBuffCount = s.StripEnemyBuffCount,
                    cleanseSelfDebuffCount = s.CleanseSelfDebuffCount,
                    cleansesBurnOnCaster = s.CleansesBurnOnCaster,
                    casterDefenseBuffRatio = s.CasterDefenseBuffRatio,
                    casterDefenseBuffTurns = s.CasterDefenseBuffTurns,
                    targetDefenseDebuffRatio = s.TargetDefenseDebuffRatio,
                    targetDefenseDebuffTurns = s.TargetDefenseDebuffTurns,
                    canCritical = s.CanCritical,
                    isFallbackSpell = s.IsFallbackSpell,
                    isUtilityOrDebuffForCostPerk = s.IsUtilityOrDebuffForCostPerk,
                    isBluffEligible = s.IsBluffEligible,
                    triggersMoveSkip = s.TriggersMoveSkip,
                    triggersForceFallback = s.TriggersForceFallback,
                    triggersRandomBluffPool = s.TriggersRandomBluffPool,
                    statusId = s.AppliedStatusEffect != null ? s.AppliedStatusEffect.StatusId : string.Empty,
                    statusTarget = s.StatusTarget.ToString(),
                    statusApplyChance = s.StatusApplyChance,
                    statusStacksToApply = s.StatusStacksToApply,
                    secondaryStatusId = s.SecondaryStatusEffect != null ? s.SecondaryStatusEffect.StatusId : string.Empty,
                    secondaryStatusTarget = s.SecondaryStatusTarget.ToString(),
                    secondaryStatusApplyChance = s.SecondaryStatusApplyChance,
                    secondaryStatusStacksToApply = s.SecondaryStatusStacksToApply,
                    accentColorHex = "#" + ColorUtility.ToHtmlStringRGBA(s.AccentColor)
                };
            }

            return list;
        }

        private static GuildJson[] BuildGuildJsonList()
        {
            List<GuildSO> assets = LoadSortedAssets<GuildSO>(GuildsFolder, g => g.GuildId);
            var list = new GuildJson[assets.Count];
            for (int i = 0; i < assets.Count; i++)
            {
                GuildSO g = assets[i];
                var affs = new string[g.AffinityElements.Count];
                for (int a = 0; a < g.AffinityElements.Count; a++)
                {
                    affs[a] = g.AffinityElements[a].ToString();
                }

                var startIds = new string[g.StartingSpells.Count];
                for (int s = 0; s < g.StartingSpells.Count; s++)
                {
                    startIds[s] = g.StartingSpells[s] != null ? g.StartingSpells[s].SpellId : string.Empty;
                }

                list[i] = new GuildJson
                {
                    guildId = g.GuildId,
                    guildType = g.GuildType.ToString(),
                    guildName = g.GuildName,
                    description = g.Description,
                    themeColorHex = "#" + ColorUtility.ToHtmlStringRGBA(g.ThemeColor),
                    accentColorHex = "#" + ColorUtility.ToHtmlStringRGBA(g.AccentColor),
                    passiveTraitName = g.PassiveTraitName,
                    passiveTraitDescription = g.PassiveTraitDescription,
                    affinityElements = affs,
                    affinityDamageBonus = g.AffinityDamageBonus,
                    criticalChanceBonus = g.CriticalChanceBonus,
                    criticalDamageMultiplier = g.CriticalDamageMultiplier,
                    evasionBonus = g.EvasionBonus,
                    healMaxHpRatioOnAffinityCast = g.HealMaxHpRatioOnAffinityCast,
                    utilityEnergyCostReduction = g.UtilityEnergyCostReduction,
                    healingPotencyBonus = g.HealingPotencyBonus,
                    cleanseDebuffIntervalTurns = g.CleanseDebuffIntervalTurns,
                    burnTickDamageBonus = g.BurnTickDamageBonus,
                    speedPercentBonus = g.SpeedPercentBonus,
                    electricCooldownReduction = g.ElectricCooldownReduction,
                    usesBluffFallback = g.UsesBluffFallback,
                    startingSpellIds = startIds,
                    fallbackSpellId = g.FallbackSpell != null ? g.FallbackSpell.SpellId : string.Empty
                };
            }

            return list;
        }

        private static TerrainJson[] BuildTerrainJsonList()
        {
            List<TerrainSO> assets = LoadSortedAssets<TerrainSO>(TerrainsFolder, t => t.TerrainId);
            var list = new TerrainJson[assets.Count];
            for (int i = 0; i < assets.Count; i++)
            {
                TerrainSO t = assets[i];
                list[i] = new TerrainJson
                {
                    terrainId = t.TerrainId,
                    terrainType = t.TerrainType.ToString(),
                    displayName = t.DisplayName,
                    description = t.Description,
                    favoredElement = t.FavoredElement.ToString(),
                    elementDamageBonus = t.ElementDamageBonus,
                    boostedGuilds = ConvertGuildArray(t.BoostedGuilds),
                    weakenedGuilds = ConvertGuildArray(t.WeakenedGuilds),
                    boostedGuildDamageMultiplier = t.BoostedGuildDamageMultiplier,
                    weakenedGuildDamageMultiplier = t.WeakenedGuildDamageMultiplier,
                    globalDefenseMultiplier = t.GlobalDefenseMultiplier,
                    globalSpeedMultiplier = t.GlobalSpeedMultiplier,
                    healingEffectivenessMultiplier = t.HealingEffectivenessMultiplier,
                    globalCritChanceBonus = t.GlobalCritChanceBonus,
                    electricShockBonusChance = t.ElectricShockBonusChance,
                    chillAndFreezeExtraDurationTurns = t.ChillAndFreezeExtraDurationTurns,
                    maxFreezeDurationTurns = t.MaxFreezeDurationTurns,
                    blindAndSuffocateExtraDurationTurns = t.BlindAndSuffocateExtraDurationTurns,
                    endOfTurnHealAll = t.EndOfTurnHealAll,
                    burnExtraTickDamage = t.BurnExtraTickDamage,
                    globalAccuracyModifier = t.GlobalAccuracyModifier,
                    endOfTurnDamageAll = t.EndOfTurnDamageAll,
                    endOfTurnEnergyRegenBonus = t.EndOfTurnEnergyRegenBonus,
                    ambientColorHex = "#" + ColorUtility.ToHtmlStringRGBA(t.AmbientColor)
                };
            }

            return list;
        }

        private static string[] ConvertGuildArray(IReadOnlyList<GuildType> guilds)
        {
            if (guilds == null || guilds.Count == 0) return Array.Empty<string>();
            var arr = new string[guilds.Count];
            for (int i = 0; i < guilds.Count; i++)
            {
                arr[i] = guilds[i].ToString();
            }
            return arr;
        }

        private static List<T> LoadSortedAssets<T>(string folder, Func<T, string> keySelector) where T : ScriptableObject
        {
            var result = new List<T>();
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { folder });
            for (int i = 0; i < guids.Length; i++)
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (asset != null)
                {
                    result.Add(asset);
                }
            }

            result.Sort((a, b) => string.Compare(keySelector(a), keySelector(b), StringComparison.OrdinalIgnoreCase));
            return result;
        }

        private static CombatConfigSO ImportCombatConfig(CombatConfigJson cfg)
        {
            CombatConfigSO asset = LoadOrCreateAsset<CombatConfigSO>(ConfigFolder + "/CombatConfig.asset");
            if (cfg == null)
            {
                return asset;
            }

            var so = new SerializedObject(asset);
            so.FindProperty("baseMaxHealth").intValue = cfg.baseMaxHealth > 0 ? cfg.baseMaxHealth : 1000;
            so.FindProperty("startingHealth").intValue = cfg.startingHealth > 0 ? cfg.startingHealth : 1000;
            so.FindProperty("baseMaxEnergy").intValue = cfg.baseMaxEnergy > 0 ? cfg.baseMaxEnergy : 100;
            so.FindProperty("startingEnergy").intValue = cfg.startingEnergy > 0 ? cfg.startingEnergy : 100;
            so.FindProperty("energyRegenPerTurn").intValue = cfg.energyRegenPerTurn;
            so.FindProperty("realTimeEnergyRegenPerSecond").floatValue = cfg.realTimeEnergyRegenPerSecond > 0f ? cfg.realTimeEnergyRegenPerSecond : 12f;
            so.FindProperty("baseAttackPower").intValue = cfg.baseAttackPower > 0 ? cfg.baseAttackPower : 100;
            so.FindProperty("baseDefense").intValue = cfg.baseDefense >= 0 ? cfg.baseDefense : 50;
            so.FindProperty("baseSpeed").intValue = cfg.baseSpeed > 0 ? cfg.baseSpeed : 100;
            so.FindProperty("baseCritChance").floatValue = cfg.baseCritChance > 0f ? cfg.baseCritChance : 0.10f;
            so.FindProperty("critDamageMultiplier").floatValue = cfg.critDamageMultiplier >= 1f ? cfg.critDamageMultiplier : 1.50f;
            so.FindProperty("baseAccuracy").floatValue = cfg.baseAccuracy > 0f ? cfg.baseAccuracy : 1.00f;
            so.FindProperty("guildMatchDamageMultiplier").floatValue = cfg.guildMatchDamageMultiplier >= 1f ? cfg.guildMatchDamageMultiplier : 1.15f;
            so.FindProperty("terrainBoostedDamageMultiplier").floatValue = cfg.terrainBoostedDamageMultiplier >= 1f ? cfg.terrainBoostedDamageMultiplier : 1.20f;
            so.FindProperty("terrainWeakenedDamageMultiplier").floatValue = cfg.terrainWeakenedDamageMultiplier > 0f ? cfg.terrainWeakenedDamageMultiplier : 0.85f;
            so.FindProperty("statusTickIntervalSeconds").floatValue = cfg.statusTickIntervalSeconds > 0f ? cfg.statusTickIntervalSeconds : 1.5f;
            so.FindProperty("turnDurationSeconds").floatValue = cfg.turnDurationSeconds > 0f ? cfg.turnDurationSeconds : 20f;
            so.FindProperty("roundTransitionDelaySeconds").floatValue = cfg.roundTransitionDelaySeconds;
            so.FindProperty("aiThinkDelaySeconds").floatValue = cfg.aiThinkDelaySeconds > 0f ? cfg.aiThinkDelaySeconds : 0.85f;
            so.FindProperty("maxRoundsPerMatch").intValue = cfg.maxRoundsPerMatch > 0 ? cfg.maxRoundsPerMatch : 30;
            so.FindProperty("baseMissChance").floatValue = cfg.baseMissChance;
            so.FindProperty("maxMissChance").floatValue = cfg.maxMissChance > 0f ? cfg.maxMissChance : 0.75f;
            so.FindProperty("maxOffensiveBonusCap").floatValue = cfg.maxOffensiveBonusCap;
            so.FindProperty("superEffectiveMultiplier").floatValue = cfg.superEffectiveMultiplier > 0f ? cfg.superEffectiveMultiplier : 1.25f;
            so.FindProperty("neutralMultiplier").floatValue = cfg.neutralMultiplier > 0f ? cfg.neutralMultiplier : 1.0f;
            so.FindProperty("resistedMultiplier").floatValue = cfg.resistedMultiplier > 0f ? cfg.resistedMultiplier : 0.80f;
            so.FindProperty("bluffDamageScale").floatValue = cfg.bluffDamageScale > 0f ? cfg.bluffDamageScale : 1.0f;
            so.FindProperty("bluffBackfireChance").floatValue = cfg.bluffBackfireChance;
            so.FindProperty("bluffBackfireSelfDamageRatio").floatValue = cfg.bluffBackfireSelfDamageRatio;

            List<ElementMatchupEntry> matchups = CombatConfigSO.CreateDefaultElementalMatchups(
                cfg.superEffectiveMultiplier > 0f ? cfg.superEffectiveMultiplier : 1.25f,
                cfg.resistedMultiplier > 0f ? cfg.resistedMultiplier : 0.80f);

            SerializedProperty listProp = so.FindProperty("elementalMatchups");
            listProp.ClearArray();
            for (int i = 0; i < matchups.Count; i++)
            {
                listProp.InsertArrayElementAtIndex(i);
                SerializedProperty entry = listProp.GetArrayElementAtIndex(i);
                SetEnum(entry.FindPropertyRelative("attackingElement"), matchups[i].attackingElement);
                SetEnum(entry.FindPropertyRelative("defendingElement"), matchups[i].defendingElement);
                entry.FindPropertyRelative("multiplier").floatValue = matchups[i].multiplier;
            }

            Commit(so, asset);
            return asset;
        }

        private static Dictionary<string, StatusEffectSO> ImportStatusEffects(StatusEffectJson[] items)
        {
            var map = new Dictionary<string, StatusEffectSO>(StringComparer.OrdinalIgnoreCase);
            var keepFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (items == null) return map;

            for (int i = 0; i < items.Length; i++)
            {
                StatusEffectJson s = items[i];
                string fileName = $"Status_{s.statusId}.asset";
                keepFiles.Add(fileName);
                StatusEffectSO asset = LoadOrCreateAsset<StatusEffectSO>($"{StatusFolder}/{fileName}");
                var so = new SerializedObject(asset);

                so.FindProperty("statusId").stringValue = s.statusId;
                so.FindProperty("displayName").stringValue = s.displayName;
                so.FindProperty("description").stringValue = s.description;
                SetEnum(so.FindProperty("category"), ParseEnum(s.category, StatusEffectCategory.DamageOverTime));
                so.FindProperty("isDebuff").boolValue = s.isDebuff;
                so.FindProperty("baseDurationTurns").intValue = Mathf.Max(0, s.baseDurationTurns);
                SetEnum(so.FindProperty("tickTiming"), ParseEnum(s.tickTiming, StatusTickTiming.OnTurnStart));
                so.FindProperty("realTimeTickIntervalSeconds").floatValue = s.realTimeTickIntervalSeconds > 0f ? s.realTimeTickIntervalSeconds : 1.5f;
                SetEnum(so.FindProperty("stackRule"), ParseEnum(s.stackRule, StatusStackRule.RefreshDuration));
                so.FindProperty("maxStacks").intValue = Mathf.Max(1, s.maxStacks);
                SetEnum(so.FindProperty("removalCondition"), ParseEnum(s.removalCondition, StatusRemovalCondition.DurationExpiry));
                so.FindProperty("damagePerTick").intValue = s.damagePerTick;
                so.FindProperty("healPerTick").intValue = s.healPerTick;
                so.FindProperty("energyDeltaPerTick").intValue = s.energyDeltaPerTick;
                so.FindProperty("outgoingDamageMultiplier").floatValue = s.outgoingDamageMultiplier > 0f ? s.outgoingDamageMultiplier : 1.0f;
                so.FindProperty("incomingDamageMultiplier").floatValue = s.incomingDamageMultiplier > 0f ? s.incomingDamageMultiplier : 1.0f;
                so.FindProperty("healingReceivedMultiplier").floatValue = s.healingReceivedMultiplier > 0f ? s.healingReceivedMultiplier : 1.0f;
                so.FindProperty("speedMultiplier").floatValue = s.speedMultiplier > 0f ? s.speedMultiplier : 1.0f;
                so.FindProperty("defenseMultiplier").floatValue = s.defenseMultiplier > 0f ? s.defenseMultiplier : 1.0f;
                so.FindProperty("cooldownDeltaTurns").intValue = s.cooldownDeltaTurns;
                so.FindProperty("additiveMissChance").floatValue = s.additiveMissChance;
                so.FindProperty("accuracyDelta").floatValue = s.accuracyDelta;
                so.FindProperty("preventsAction").boolValue = s.preventsAction;
                so.FindProperty("forcesFallback").boolValue = s.forcesFallback;
                so.FindProperty("breaksOnIncomingHit").boolValue = s.breaksOnIncomingHit;
                so.FindProperty("onBreakHitDamageMultiplier").floatValue = s.onBreakHitDamageMultiplier >= 1f ? s.onBreakHitDamageMultiplier : 1.0f;
                SetEnum(so.FindProperty("bonusTakenDamageElement"), ParseEnum(s.bonusTakenDamageElement, CombatElement.Null));
                so.FindProperty("bonusTakenElementDamageRatio").floatValue = s.bonusTakenElementDamageRatio;
                so.FindProperty("fumbleChance").floatValue = s.fumbleChance;
                so.FindProperty("fumbleEnergyLoss").intValue = s.fumbleEnergyLoss;
                so.FindProperty("disablesEvasion").boolValue = s.disablesEvasion;
                so.FindProperty("shieldAmount").intValue = s.shieldAmount;
                so.FindProperty("reactiveThornsDamage").intValue = s.reactiveThornsDamage;
                so.FindProperty("dodgesNextAttack").boolValue = s.dodgesNextAttack;
                so.FindProperty("energyGainOnDodge").intValue = s.energyGainOnDodge;
                so.FindProperty("instantCleanseDebuffCount").intValue = s.instantCleanseDebuffCount;
                so.FindProperty("badgeColor").colorValue = ParseColor(s.badgeColorHex, Color.white);

                Commit(so, asset);
                map[s.statusId] = asset;
            }

            CleanupExtraAssets(StatusFolder, keepFiles);
            return map;
        }

        private static Dictionary<string, SpellSO> ImportSpells(SpellJson[] items, Dictionary<string, StatusEffectSO> statusMap)
        {
            var map = new Dictionary<string, SpellSO>(StringComparer.OrdinalIgnoreCase);
            var keepFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            keepFiles.Add("SpellDatabase.asset");
            if (items == null) return map;

            for (int i = 0; i < items.Length; i++)
            {
                SpellJson s = items[i];
                string fileName = $"Spell_{s.spellId}.asset";
                keepFiles.Add(fileName);
                SpellSO asset = LoadOrCreateAsset<SpellSO>($"{SpellsFolder}/{fileName}");
                var so = new SerializedObject(asset);

                so.FindProperty("spellId").stringValue = s.spellId;
                so.FindProperty("displayName").stringValue = s.displayName;
                so.FindProperty("description").stringValue = s.description;
                SetEnum(so.FindProperty("category"), ParseEnum(s.category, SpellCategory.Damage));
                SetEnum(so.FindProperty("tier"), ParseEnum(s.tier, SpellTier.Tier1));
                SetEnum(so.FindProperty("damageClass"), ParseEnum(s.damageClass, DamageClass.Light));
                SetEnum(so.FindProperty("guildAffinity"), ParseEnum(s.guildAffinity, GuildType.Magma));
                SetEnum(so.FindProperty("primaryElement"), ParseEnum(s.primaryElement, CombatElement.Null));
                so.FindProperty("hasSecondaryElement").boolValue = s.hasSecondaryElement;
                SetEnum(so.FindProperty("secondaryElement"), ParseEnum(s.secondaryElement, CombatElement.Null));
                so.FindProperty("energyCost").intValue = s.energyCost;
                so.FindProperty("cooldownTurns").intValue = s.cooldownTurns;
                so.FindProperty("baseDamage").intValue = s.baseDamage;
                so.FindProperty("baseHeal").intValue = s.baseHeal;
                so.FindProperty("baseShield").intValue = s.baseShield;
                so.FindProperty("lifestealRatio").floatValue = s.lifestealRatio;
                so.FindProperty("selfDamage").intValue = s.selfDamage;
                so.FindProperty("missChanceModifier").floatValue = s.missChanceModifier;
                so.FindProperty("critChanceBonus").floatValue = s.critChanceBonus;
                so.FindProperty("speedPriorityBonus").intValue = s.speedPriorityBonus;
                so.FindProperty("defenseIgnoreRatio").floatValue = s.defenseIgnoreRatio;
                so.FindProperty("lowHpTargetThreshold").floatValue = s.lowHpTargetThreshold;
                so.FindProperty("lowHpBonusDamageRatio").floatValue = s.lowHpBonusDamageRatio;
                so.FindProperty("blindedTargetBonusDamageRatio").floatValue = s.blindedTargetBonusDamageRatio;
                so.FindProperty("stripEnemyBuffCount").intValue = s.stripEnemyBuffCount;
                so.FindProperty("cleanseSelfDebuffCount").intValue = s.cleanseSelfDebuffCount;
                so.FindProperty("cleansesBurnOnCaster").boolValue = s.cleansesBurnOnCaster;
                so.FindProperty("casterDefenseBuffRatio").floatValue = s.casterDefenseBuffRatio;
                so.FindProperty("casterDefenseBuffTurns").intValue = s.casterDefenseBuffTurns;
                so.FindProperty("targetDefenseDebuffRatio").floatValue = s.targetDefenseDebuffRatio;
                so.FindProperty("targetDefenseDebuffTurns").intValue = s.targetDefenseDebuffTurns;
                so.FindProperty("canCritical").boolValue = s.canCritical;
                so.FindProperty("isFallbackSpell").boolValue = s.isFallbackSpell;
                so.FindProperty("isUtilityOrDebuffForCostPerk").boolValue = s.isUtilityOrDebuffForCostPerk;
                so.FindProperty("isBluffEligible").boolValue = s.isBluffEligible;
                so.FindProperty("triggersMoveSkip").boolValue = s.triggersMoveSkip;
                so.FindProperty("triggersForceFallback").boolValue = s.triggersForceFallback;
                so.FindProperty("triggersRandomBluffPool").boolValue = s.triggersRandomBluffPool;

                StatusEffectSO statusRef = null;
                if (!string.IsNullOrWhiteSpace(s.statusId))
                {
                    statusMap.TryGetValue(s.statusId, out statusRef);
                }

                so.FindProperty("appliedStatusEffect").objectReferenceValue = statusRef;
                SetEnum(so.FindProperty("statusTarget"), ParseEnum(s.statusTarget, StatusTargetType.Opponent));
                so.FindProperty("statusApplyChance").floatValue = s.statusApplyChance;
                so.FindProperty("statusStacksToApply").intValue = Mathf.Max(1, s.statusStacksToApply);

                StatusEffectSO secondaryRef = null;
                if (!string.IsNullOrWhiteSpace(s.secondaryStatusId))
                {
                    statusMap.TryGetValue(s.secondaryStatusId, out secondaryRef);
                }

                so.FindProperty("secondaryStatusEffect").objectReferenceValue = secondaryRef;
                SetEnum(so.FindProperty("secondaryStatusTarget"), ParseEnum(s.secondaryStatusTarget, StatusTargetType.Opponent));
                so.FindProperty("secondaryStatusApplyChance").floatValue = s.secondaryStatusApplyChance;
                so.FindProperty("secondaryStatusStacksToApply").intValue = Mathf.Max(1, s.secondaryStatusStacksToApply);

                so.FindProperty("accentColor").colorValue = ParseColor(s.accentColorHex, Color.white);

                Commit(so, asset);
                map[s.spellId] = asset;
            }

            CleanupExtraAssets(SpellsFolder, keepFiles);
            return map;
        }

        private static SpellDatabaseSO ImportSpellDatabase(SpellJson[] orderedSpells, Dictionary<string, SpellSO> spellMap)
        {
            SpellDatabaseSO asset = LoadOrCreateAsset<SpellDatabaseSO>(SpellsFolder + "/SpellDatabase.asset");
            var so = new SerializedObject(asset);
            SerializedProperty listProp = so.FindProperty("spells");
            listProp.ClearArray();

            int idx = 0;
            if (orderedSpells != null)
            {
                for (int i = 0; i < orderedSpells.Length; i++)
                {
                    if (spellMap.TryGetValue(orderedSpells[i].spellId, out SpellSO spell))
                    {
                        listProp.InsertArrayElementAtIndex(idx);
                        listProp.GetArrayElementAtIndex(idx).objectReferenceValue = spell;
                        idx++;
                    }
                }
            }

            Commit(so, asset);
            return asset;
        }

        private static List<GuildSO> ImportGuilds(GuildJson[] items, Dictionary<string, SpellSO> spellMap)
        {
            var list = new List<GuildSO>();
            var keepFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (items == null) return list;

            for (int i = 0; i < items.Length; i++)
            {
                GuildJson g = items[i];
                string fileName = $"Guild_{ToPascalSlug(g.guildId)}.asset";
                keepFiles.Add(fileName);
                GuildSO asset = LoadOrCreateAsset<GuildSO>($"{GuildsFolder}/{fileName}");
                var so = new SerializedObject(asset);

                so.FindProperty("guildId").stringValue = g.guildId;
                SetEnum(so.FindProperty("guildType"), ParseEnum(g.guildType, GuildType.Magma));
                so.FindProperty("guildName").stringValue = g.guildName;
                so.FindProperty("description").stringValue = g.description;
                so.FindProperty("themeColor").colorValue = ParseColor(g.themeColorHex, Color.white);
                so.FindProperty("accentColor").colorValue = ParseColor(g.accentColorHex, Color.white);
                so.FindProperty("passiveTraitName").stringValue = g.passiveTraitName;
                so.FindProperty("passiveTraitDescription").stringValue = g.passiveTraitDescription;
                so.FindProperty("affinityDamageBonus").floatValue = g.affinityDamageBonus;
                so.FindProperty("criticalChanceBonus").floatValue = g.criticalChanceBonus;
                so.FindProperty("criticalDamageMultiplier").floatValue = g.criticalDamageMultiplier >= 1f ? g.criticalDamageMultiplier : 1.5f;
                so.FindProperty("evasionBonus").floatValue = g.evasionBonus;
                so.FindProperty("healMaxHpRatioOnAffinityCast").floatValue = g.healMaxHpRatioOnAffinityCast;
                so.FindProperty("utilityEnergyCostReduction").intValue = g.utilityEnergyCostReduction;
                so.FindProperty("healingPotencyBonus").floatValue = g.healingPotencyBonus;
                so.FindProperty("cleanseDebuffIntervalTurns").intValue = g.cleanseDebuffIntervalTurns;
                so.FindProperty("burnTickDamageBonus").floatValue = g.burnTickDamageBonus;
                so.FindProperty("speedPercentBonus").floatValue = g.speedPercentBonus;
                so.FindProperty("electricCooldownReduction").intValue = g.electricCooldownReduction;
                so.FindProperty("usesBluffFallback").boolValue = g.usesBluffFallback;

                spellMap.TryGetValue(g.fallbackSpellId ?? string.Empty, out SpellSO fallback);
                so.FindProperty("fallbackSpell").objectReferenceValue = fallback;

                SerializedProperty affProp = so.FindProperty("affinityElements");
                affProp.ClearArray();
                if (g.affinityElements != null)
                {
                    for (int a = 0; a < g.affinityElements.Length; a++)
                    {
                        affProp.InsertArrayElementAtIndex(a);
                        SetEnum(affProp.GetArrayElementAtIndex(a), ParseEnum(g.affinityElements[a], CombatElement.Null));
                    }
                }

                SerializedProperty startProp = so.FindProperty("startingSpells");
                startProp.ClearArray();
                int idx = 0;
                if (g.startingSpellIds != null)
                {
                    for (int s = 0; s < g.startingSpellIds.Length; s++)
                    {
                        if (spellMap.TryGetValue(g.startingSpellIds[s], out SpellSO spell))
                        {
                            startProp.InsertArrayElementAtIndex(idx);
                            startProp.GetArrayElementAtIndex(idx).objectReferenceValue = spell;
                            idx++;
                        }
                    }
                }

                Commit(so, asset);
                list.Add(asset);
            }

            CleanupExtraAssets(GuildsFolder, keepFiles);
            return list;
        }

        private static CombatPathConfigSO ImportPaths(CombatPathJson[] items)
        {
            var created = new List<CombatPathSO>();
            var keepFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            keepFiles.Add("CombatPathConfig.asset");
            CombatPathSO balanced = null;

            if (items != null)
            {
                for (int i = 0; i < items.Length; i++)
                {
                    CombatPathJson p = items[i];
                    string fileName = $"Path_{ToPascalSlug(p.pathId)}.asset";
                    keepFiles.Add(fileName);
                    CombatPathType pathType = ParseEnum(p.pathType, CombatPathType.Balanced);
                    CombatPathSO asset = LoadOrCreateAsset<CombatPathSO>($"{PathsFolder}/{fileName}");
                    var so = new SerializedObject(asset);

                    so.FindProperty("pathId").stringValue = p.pathId;
                    SetEnum(so.FindProperty("pathType"), pathType);
                    so.FindProperty("displayName").stringValue = p.displayName;
                    so.FindProperty("description").stringValue = p.description;
                    so.FindProperty("themeColor").colorValue = ParseColor(p.themeColorHex, Color.white);
                    so.FindProperty("maxHealthPercentModifier").floatValue = p.maxHealthPercentModifier;
                    so.FindProperty("attackPowerPercentModifier").floatValue = p.attackPowerPercentModifier;
                    so.FindProperty("defensePercentModifier").floatValue = p.defensePercentModifier;
                    so.FindProperty("critChanceBonus").floatValue = p.critChanceBonus;
                    so.FindProperty("energyRegenModifier").intValue = p.energyRegenModifier;
                    so.FindProperty("healingAndShieldMultiplier").floatValue = p.healingAndShieldMultiplier > 0f ? p.healingAndShieldMultiplier : 1.0f;
                    so.FindProperty("maxHealthModifier").intValue = p.maxHealthModifier;
                    so.FindProperty("maxEnergyModifier").intValue = p.maxEnergyModifier;
                    so.FindProperty("outgoingDamageMultiplier").floatValue = p.outgoingDamageMultiplier > 0f ? p.outgoingDamageMultiplier : 1.0f;
                    so.FindProperty("incomingDamageMultiplier").floatValue = p.incomingDamageMultiplier > 0f ? p.incomingDamageMultiplier : 1.0f;
                    so.FindProperty("healingMultiplier").floatValue = p.healingMultiplier > 0f ? p.healingMultiplier : 1.0f;
                    so.FindProperty("accuracyModifier").floatValue = p.accuracyModifier;
                    so.FindProperty("aiDamageWeight").floatValue = p.aiDamageWeight;
                    so.FindProperty("aiDefenseAndHealWeight").floatValue = p.aiDefenseAndHealWeight;
                    so.FindProperty("aiStatusAndControlWeight").floatValue = p.aiStatusAndControlWeight;
                    so.FindProperty("aiPreferredEnergyReserve").intValue = p.aiPreferredEnergyReserve;
                    so.FindProperty("arenaAnchorDepthOffset").floatValue = p.arenaAnchorDepthOffset;

                    Commit(so, asset);
                    created.Add(asset);

                    if (pathType == CombatPathType.Balanced)
                    {
                        balanced = asset;
                    }
                }
            }

            CleanupExtraAssets(PathsFolder, keepFiles);

            CombatPathConfigSO config = LoadOrCreateAsset<CombatPathConfigSO>(PathsFolder + "/CombatPathConfig.asset");
            var cfgSo = new SerializedObject(config);
            cfgSo.FindProperty("selectionTimeoutSeconds").floatValue = 15f;
            cfgSo.FindProperty("defaultPath").objectReferenceValue = balanced ?? (created.Count > 0 ? created[0] : null);

            SerializedProperty pathsProp = cfgSo.FindProperty("paths");
            pathsProp.ClearArray();
            for (int i = 0; i < created.Count; i++)
            {
                pathsProp.InsertArrayElementAtIndex(i);
                pathsProp.GetArrayElementAtIndex(i).objectReferenceValue = created[i];
            }

            Commit(cfgSo, config);
            return config;
        }

        private static List<TerrainSO> ImportTerrains(TerrainJson[] items)
        {
            var list = new List<TerrainSO>();
            var keepFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (items == null) return list;

            for (int i = 0; i < items.Length; i++)
            {
                TerrainJson t = items[i];
                string fileName = $"Terrain_{ToPascalSlug(t.terrainId)}.asset";
                keepFiles.Add(fileName);
                TerrainSO asset = LoadOrCreateAsset<TerrainSO>($"{TerrainsFolder}/{fileName}");
                var so = new SerializedObject(asset);

                so.FindProperty("terrainId").stringValue = t.terrainId;
                SetEnum(so.FindProperty("terrainType"), ParseEnum(t.terrainType, TerrainType.VolcanicRuins));
                so.FindProperty("displayName").stringValue = t.displayName;
                so.FindProperty("description").stringValue = t.description;
                SetEnum(so.FindProperty("favoredElement"), ParseEnum(t.favoredElement, CombatElement.Null));
                so.FindProperty("elementDamageBonus").floatValue = t.elementDamageBonus;
                so.FindProperty("boostedGuildDamageMultiplier").floatValue = t.boostedGuildDamageMultiplier > 0f ? t.boostedGuildDamageMultiplier : 1.20f;
                so.FindProperty("weakenedGuildDamageMultiplier").floatValue = t.weakenedGuildDamageMultiplier > 0f ? t.weakenedGuildDamageMultiplier : 0.85f;
                so.FindProperty("globalDefenseMultiplier").floatValue = t.globalDefenseMultiplier > 0f ? t.globalDefenseMultiplier : 1.0f;
                so.FindProperty("globalSpeedMultiplier").floatValue = t.globalSpeedMultiplier > 0f ? t.globalSpeedMultiplier : 1.0f;
                so.FindProperty("healingEffectivenessMultiplier").floatValue = t.healingEffectivenessMultiplier > 0f ? t.healingEffectivenessMultiplier : 1.0f;
                so.FindProperty("globalCritChanceBonus").floatValue = t.globalCritChanceBonus;
                so.FindProperty("electricShockBonusChance").floatValue = t.electricShockBonusChance;
                so.FindProperty("chillAndFreezeExtraDurationTurns").intValue = t.chillAndFreezeExtraDurationTurns;
                so.FindProperty("maxFreezeDurationTurns").intValue = Mathf.Max(1, t.maxFreezeDurationTurns);
                so.FindProperty("blindAndSuffocateExtraDurationTurns").intValue = t.blindAndSuffocateExtraDurationTurns;
                so.FindProperty("endOfTurnHealAll").intValue = t.endOfTurnHealAll;
                so.FindProperty("burnExtraTickDamage").intValue = t.burnExtraTickDamage;
                so.FindProperty("globalAccuracyModifier").floatValue = t.globalAccuracyModifier;
                so.FindProperty("endOfTurnDamageAll").intValue = t.endOfTurnDamageAll;
                so.FindProperty("endOfTurnEnergyRegenBonus").intValue = t.endOfTurnEnergyRegenBonus;
                so.FindProperty("ambientColor").colorValue = ParseColor(t.ambientColorHex, Color.white);

                SetGuildArray(so.FindProperty("boostedGuilds"), t.boostedGuilds);
                SetGuildArray(so.FindProperty("weakenedGuilds"), t.weakenedGuilds);

                Commit(so, asset);
                list.Add(asset);
            }

            CleanupExtraAssets(TerrainsFolder, keepFiles);
            return list;
        }

        private static void CleanupExtraAssets(string folder, HashSet<string> keepFileNames)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return;
            string[] guids = AssetDatabase.FindAssets("t:ScriptableObject", new[] { folder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                string file = Path.GetFileName(path);
                if (!keepFileNames.Contains(file))
                {
                    AssetDatabase.DeleteAsset(path);
                }
            }
        }

        private static void SetGuildArray(SerializedProperty prop, string[] guildNames)
        {
            prop.ClearArray();
            if (guildNames == null) return;

            for (int i = 0; i < guildNames.Length; i++)
            {
                prop.InsertArrayElementAtIndex(i);
                SetEnum(prop.GetArrayElementAtIndex(i), ParseEnum(guildNames[i], GuildType.Magma));
            }
        }

        private static T LoadOrCreateAsset<T>(string assetPath) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            T created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, assetPath);
            return created;
        }

        private static void Commit(SerializedObject so, UnityEngine.Object asset)
        {
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static void EnsureFolderHierarchy()
        {
            EnsureFolder("Assets", "_AAOH");
            EnsureFolder("Assets/_AAOH", "DataAssets");
            EnsureFolder(DataAssetsRoot, "Config");
            EnsureFolder(DataAssetsRoot, "StatusEffects");
            EnsureFolder(DataAssetsRoot, "Spells");
            EnsureFolder(DataAssetsRoot, "Guilds");
            EnsureFolder(DataAssetsRoot, "Paths");
            EnsureFolder(DataAssetsRoot, "Terrains");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string combined = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(combined))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static TEnum ParseEnum<TEnum>(string raw, TEnum fallback) where TEnum : struct, Enum
        {
            if (!string.IsNullOrWhiteSpace(raw) && Enum.TryParse(raw.Trim(), true, out TEnum parsed))
            {
                return parsed;
            }

            return fallback;
        }

        private static Color ParseColor(string hex, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(hex))
            {
                return fallback;
            }

            string normalized = hex.StartsWith("#", StringComparison.Ordinal) ? hex : "#" + hex;
            return ColorUtility.TryParseHtmlString(normalized, out Color c) ? c : fallback;
        }

        private static void SetEnum<TEnum>(SerializedProperty prop, TEnum value) where TEnum : struct, Enum
        {
            var values = (TEnum[])Enum.GetValues(typeof(TEnum));
            int index = Array.IndexOf(values, value);
            prop.enumValueIndex = index >= 0 ? index : 0;
        }

        private static string ToPascalSlug(string screamingSnake)
        {
            if (string.IsNullOrWhiteSpace(screamingSnake))
            {
                return "Asset";
            }

            string[] parts = screamingSnake.Split(new[] { '_' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i].ToLowerInvariant();
                parts[i] = char.ToUpperInvariant(part[0]) + part.Substring(1);
            }

            return string.Concat(parts);
        }

        [Serializable]
        private sealed class CanonicalRosterRoot
        {
            public CombatConfigJson combatConfig;
            public StatusEffectJson[] statusEffects;
            public CombatPathJson[] paths;
            public SpellJson[] spells;
            public GuildJson[] guilds;
            public TerrainJson[] terrains;
        }

        [Serializable]
        private sealed class CombatConfigJson
        {
            public int baseMaxHealth;
            public int startingHealth;
            public int baseMaxEnergy;
            public int startingEnergy;
            public int energyRegenPerTurn;
            public float realTimeEnergyRegenPerSecond;
            public int baseAttackPower;
            public int baseDefense;
            public int baseSpeed;
            public float baseCritChance;
            public float critDamageMultiplier;
            public float baseAccuracy;
            public float guildMatchDamageMultiplier;
            public float terrainBoostedDamageMultiplier;
            public float terrainWeakenedDamageMultiplier;
            public float statusTickIntervalSeconds;
            public float turnDurationSeconds;
            public float roundTransitionDelaySeconds;
            public float aiThinkDelaySeconds;
            public int maxRoundsPerMatch;
            public float baseMissChance;
            public float maxMissChance;
            public float maxOffensiveBonusCap;
            public float superEffectiveMultiplier;
            public float neutralMultiplier;
            public float resistedMultiplier;
            public float bluffDamageScale;
            public float bluffBackfireChance;
            public float bluffBackfireSelfDamageRatio;
        }

        [Serializable]
        private sealed class StatusEffectJson
        {
            public string statusId;
            public string displayName;
            public string description;
            public string category;
            public bool isDebuff;
            public int baseDurationTurns;
            public string tickTiming;
            public float realTimeTickIntervalSeconds;
            public string stackRule;
            public int maxStacks;
            public string removalCondition;
            public int damagePerTick;
            public int healPerTick;
            public int energyDeltaPerTick;
            public float outgoingDamageMultiplier;
            public float incomingDamageMultiplier;
            public float healingReceivedMultiplier;
            public float speedMultiplier;
            public float defenseMultiplier;
            public int cooldownDeltaTurns;
            public float additiveMissChance;
            public float accuracyDelta;
            public bool preventsAction;
            public bool forcesFallback;
            public bool breaksOnIncomingHit;
            public float onBreakHitDamageMultiplier;
            public string bonusTakenDamageElement;
            public float bonusTakenElementDamageRatio;
            public float fumbleChance;
            public int fumbleEnergyLoss;
            public bool disablesEvasion;
            public int shieldAmount;
            public int reactiveThornsDamage;
            public bool dodgesNextAttack;
            public int energyGainOnDodge;
            public int instantCleanseDebuffCount;
            public string badgeColorHex;
        }

        [Serializable]
        private sealed class CombatPathJson
        {
            public string pathId;
            public string pathType;
            public string displayName;
            public string description;
            public string themeColorHex;
            public float maxHealthPercentModifier;
            public float attackPowerPercentModifier;
            public float defensePercentModifier;
            public float critChanceBonus;
            public int energyRegenModifier;
            public float healingAndShieldMultiplier;
            public int maxHealthModifier;
            public int maxEnergyModifier;
            public float outgoingDamageMultiplier;
            public float incomingDamageMultiplier;
            public float healingMultiplier;
            public float accuracyModifier;
            public float aiDamageWeight;
            public float aiDefenseAndHealWeight;
            public float aiStatusAndControlWeight;
            public int aiPreferredEnergyReserve;
            public float arenaAnchorDepthOffset;
        }

        [Serializable]
        private sealed class SpellJson
        {
            public string spellId;
            public string displayName;
            public string description;
            public string category;
            public string tier;
            public string damageClass;
            public string guildAffinity;
            public string primaryElement;
            public bool hasSecondaryElement;
            public string secondaryElement;
            public int energyCost;
            public int cooldownTurns;
            public int baseDamage;
            public int baseHeal;
            public int baseShield;
            public float lifestealRatio;
            public int selfDamage;
            public float missChanceModifier;
            public float critChanceBonus;
            public int speedPriorityBonus;
            public float defenseIgnoreRatio;
            public float lowHpTargetThreshold;
            public float lowHpBonusDamageRatio;
            public float blindedTargetBonusDamageRatio;
            public int stripEnemyBuffCount;
            public int cleanseSelfDebuffCount;
            public bool cleansesBurnOnCaster;
            public float casterDefenseBuffRatio;
            public int casterDefenseBuffTurns;
            public float targetDefenseDebuffRatio;
            public int targetDefenseDebuffTurns;
            public bool canCritical;
            public bool isFallbackSpell;
            public bool isUtilityOrDebuffForCostPerk;
            public bool isBluffEligible;
            public bool triggersMoveSkip;
            public bool triggersForceFallback;
            public bool triggersRandomBluffPool;
            public string statusId;
            public string statusTarget;
            public float statusApplyChance;
            public int statusStacksToApply;
            public string secondaryStatusId;
            public string secondaryStatusTarget;
            public float secondaryStatusApplyChance;
            public int secondaryStatusStacksToApply;
            public string accentColorHex;
        }

        [Serializable]
        private sealed class GuildJson
        {
            public string guildId;
            public string guildType;
            public string guildName;
            public string description;
            public string themeColorHex;
            public string accentColorHex;
            public string passiveTraitName;
            public string passiveTraitDescription;
            public string[] affinityElements;
            public float affinityDamageBonus;
            public float criticalChanceBonus;
            public float criticalDamageMultiplier;
            public float evasionBonus;
            public float healMaxHpRatioOnAffinityCast;
            public int utilityEnergyCostReduction;
            public float healingPotencyBonus;
            public int cleanseDebuffIntervalTurns;
            public float burnTickDamageBonus;
            public float speedPercentBonus;
            public int electricCooldownReduction;
            public bool usesBluffFallback;
            public string[] startingSpellIds;
            public string fallbackSpellId;
        }

        [Serializable]
        private sealed class TerrainJson
        {
            public string terrainId;
            public string terrainType;
            public string displayName;
            public string description;
            public string favoredElement;
            public float elementDamageBonus;
            public string[] boostedGuilds;
            public string[] weakenedGuilds;
            public float boostedGuildDamageMultiplier;
            public float weakenedGuildDamageMultiplier;
            public float globalDefenseMultiplier;
            public float globalSpeedMultiplier;
            public float healingEffectivenessMultiplier;
            public float globalCritChanceBonus;
            public float electricShockBonusChance;
            public int chillAndFreezeExtraDurationTurns;
            public int maxFreezeDurationTurns;
            public int blindAndSuffocateExtraDurationTurns;
            public int endOfTurnHealAll;
            public int burnExtraTickDamage;
            public float globalAccuracyModifier;
            public int endOfTurnDamageAll;
            public int endOfTurnEnergyRegenBonus;
            public string ambientColorHex;
        }
    }
}
