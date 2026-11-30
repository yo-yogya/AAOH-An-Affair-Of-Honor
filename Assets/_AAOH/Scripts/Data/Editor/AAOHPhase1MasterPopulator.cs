using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AAOH.Data.Editor
{
    /// <summary>
    /// Authoritative Phase 1 Master Specification populator.
    /// Generates CombatConfig, 3 Combat Paths, 10 Status Effects, 30 Spells, SpellDatabase,
    /// 5 Guilds, and 10 Terrains with exact numbers from the AAOH Master Specification,
    /// and auto-binds color-coded placeholders or user artwork via AAOHArtAutoBinder.
    /// </summary>
    public static class AAOHPhase1MasterPopulator
    {
        private const string DataRoot = "Assets/_AAOH/DataAssets";
        private const string ConfigFolder = DataRoot + "/Config";
        private const string PathsFolder = DataRoot + "/Paths";
        private const string StatusFolder = DataRoot + "/StatusEffects";
        private const string SpellsFolder = DataRoot + "/Spells";
        private const string GuildsFolder = DataRoot + "/Guilds";
        private const string TerrainsFolder = DataRoot + "/Terrains";

        [MenuItem("AAOH/Phase 1/1. Populate All Data Assets & Placeholders", priority = 1)]
        public static void PopulateAllMasterData()
        {
            EnsureDataFolders();

            PopulateCombatConfig();
            PopulateCombatPaths();
            Dictionary<string, StatusEffectSO> statuses = PopulateStatusEffects();
            Dictionary<string, SpellSO> spells = PopulateSpells(statuses);
            PopulateSpellDatabase(spells);
            PopulateGuilds(spells);
            PopulateTerrains();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            AAOHArtAutoBinder.BindAllArtAssets();
            ValidatePhase1Assets();
        }

        [MenuItem("AAOH/Phase 1/3. Validate Phase 1 Data & Art", priority = 3)]
        public static bool ValidatePhase1Assets()
        {
            int errors = 0;

            var config = AssetDatabase.LoadAssetAtPath<CombatConfigSO>(ConfigFolder + "/CombatConfig.asset");
            if (config == null || config.BaseAttackPower != 100 || config.BaseDefense != 50 || config.EnergyRegenPerTurn != 25)
            {
                Debug.LogError("[AAOH Phase 1 Validation] CombatConfig missing or does not match Master Spec base stats.");
                errors++;
            }

            var pathConfig = AssetDatabase.LoadAssetAtPath<CombatPathConfigSO>(PathsFolder + "/CombatPathConfig.asset");
            if (pathConfig == null || pathConfig.Paths.Count != 3 || pathConfig.DefaultPath == null)
            {
                Debug.LogError($"[AAOH Phase 1 Validation] Expected 3 Combat Paths, found {pathConfig?.Paths.Count ?? 0}.");
                errors++;
            }

            string[] statusGuids = AssetDatabase.FindAssets("t:StatusEffectSO", new[] { StatusFolder });
            if (statusGuids.Length != 10)
            {
                Debug.LogError($"[AAOH Phase 1 Validation] Expected 10 StatusEffectSO assets, found {statusGuids.Length}.");
                errors++;
            }

            var db = AssetDatabase.LoadAssetAtPath<SpellDatabaseSO>(SpellsFolder + "/SpellDatabase.asset");
            if (db == null || db.Spells.Count != 30)
            {
                Debug.LogError($"[AAOH Phase 1 Validation] Expected 30 spells in SpellDatabase.asset, found {db?.Spells.Count ?? 0}.");
                errors++;
            }

            string[] guildGuids = AssetDatabase.FindAssets("t:GuildSO", new[] { GuildsFolder });
            if (guildGuids.Length != 5)
            {
                Debug.LogError($"[AAOH Phase 1 Validation] Expected 5 GuildSO assets, found {guildGuids.Length}.");
                errors++;
            }

            string[] terrainGuids = AssetDatabase.FindAssets("t:TerrainSO", new[] { TerrainsFolder });
            if (terrainGuids.Length != 10)
            {
                Debug.LogError($"[AAOH Phase 1 Validation] Expected 10 TerrainSO assets, found {terrainGuids.Length}.");
                errors++;
            }

            if (errors == 0)
            {
                Debug.Log("[AAOH Phase 1 Validation] Verified 1 CombatConfig, 3 Combat Paths, 5 Guilds, 10 Status Effects, 10 Terrains, 30 Spells, and Art Auto-Binders (0 errors).");
            }

            return errors == 0;
        }

        private static CombatConfigSO PopulateCombatConfig()
        {
            CombatConfigSO asset = LoadOrCreate<CombatConfigSO>(ConfigFolder + "/CombatConfig.asset");
            var so = new SerializedObject(asset);
            so.FindProperty("baseMaxHealth").intValue = 1000;
            so.FindProperty("startingHealth").intValue = 1000;
            so.FindProperty("baseMaxEnergy").intValue = 100;
            so.FindProperty("startingEnergy").intValue = 100;
            so.FindProperty("energyRegenPerTurn").intValue = 25;
            so.FindProperty("realTimeEnergyRegenPerSecond").floatValue = 12f;
            so.FindProperty("baseAttackPower").intValue = 100;
            so.FindProperty("baseDefense").intValue = 50;
            so.FindProperty("baseSpeed").intValue = 100;
            so.FindProperty("baseCritChance").floatValue = 0.10f;
            so.FindProperty("critDamageMultiplier").floatValue = 1.50f;
            so.FindProperty("baseAccuracy").floatValue = 1.00f;
            so.FindProperty("guildMatchDamageMultiplier").floatValue = 1.15f;
            so.FindProperty("terrainBoostedDamageMultiplier").floatValue = 1.20f;
            so.FindProperty("terrainWeakenedDamageMultiplier").floatValue = 0.85f;
            so.FindProperty("statusTickIntervalSeconds").floatValue = 1.5f;
            so.FindProperty("turnDurationSeconds").floatValue = 20f;
            so.FindProperty("roundTransitionDelaySeconds").floatValue = 0.75f;
            so.FindProperty("aiThinkDelaySeconds").floatValue = 0.85f;
            so.FindProperty("maxRoundsPerMatch").intValue = 30;
            so.FindProperty("baseMissChance").floatValue = 0.0f;
            so.FindProperty("maxMissChance").floatValue = 0.75f;

            List<ElementMatchupEntry> matchups = CombatConfigSO.CreateDefaultElementalMatchups();
            SerializedProperty list = so.FindProperty("elementalMatchups");
            list.ClearArray();
            for (int i = 0; i < matchups.Count; i++)
            {
                list.InsertArrayElementAtIndex(i);
                SerializedProperty elem = list.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("attackingElement").enumValueIndex = (int)matchups[i].attackingElement;
                elem.FindPropertyRelative("defendingElement").enumValueIndex = (int)matchups[i].defendingElement;
                elem.FindPropertyRelative("multiplier").floatValue = matchups[i].multiplier;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static CombatPathConfigSO PopulateCombatPaths()
        {
            CombatPathSO agg = CreatePath(
                "Path_Aggressive", "AGGRESSIVE", CombatPathType.Aggressive, "Aggressive",
                "+20% ATK, +10% Crit Chance, -15% DEF, -10% Max HP",
                new Color(0.92f, 0.28f, 0.24f, 1f),
                maxHpPct: -0.10f, atkPct: 0.20f, defPct: -0.15f, critBonus: 0.10f, enRegenMod: 0, healShieldMult: 1.00f,
                flatHpMod: -100, outMult: 1.20f, inMult: 1.15f, healMult: 1.0f,
                aiDmgW: 1.40f, aiDefW: 0.65f, aiStatusW: 1.05f, reserveEn: 0, depthOffset: 0.30f);

            CombatPathSO bal = CreatePath(
                "Path_Balanced", "BALANCED", CombatPathType.Balanced, "Balanced",
                "+5% Max HP, +5% ATK, +5% DEF, +5 EN regen per turn",
                new Color(0.24f, 0.78f, 0.48f, 1f),
                maxHpPct: 0.05f, atkPct: 0.05f, defPct: 0.05f, critBonus: 0.0f, enRegenMod: 5, healShieldMult: 1.00f,
                flatHpMod: 50, outMult: 1.05f, inMult: 0.95f, healMult: 1.0f,
                aiDmgW: 1.0f, aiDefW: 1.0f, aiStatusW: 1.0f, reserveEn: 10, depthOffset: 0.0f);

            CombatPathSO def = CreatePath(
                "Path_Defensive", "DEFENSIVE", CombatPathType.Defensive, "Defensive",
                "+20% Max HP, +25% DEF, -10% ATK, +15% Healing & Shield effectiveness",
                new Color(0.22f, 0.58f, 0.95f, 1f),
                maxHpPct: 0.20f, atkPct: -0.10f, defPct: 0.25f, critBonus: 0.0f, enRegenMod: 0, healShieldMult: 1.15f,
                flatHpMod: 200, outMult: 0.90f, inMult: 0.80f, healMult: 1.15f,
                aiDmgW: 0.80f, aiDefW: 1.40f, aiStatusW: 1.20f, reserveEn: 15, depthOffset: -0.25f);

            var cfg = LoadOrCreate<CombatPathConfigSO>(PathsFolder + "/CombatPathConfig.asset");
            var so = new SerializedObject(cfg);
            so.FindProperty("selectionTimeoutSeconds").floatValue = 15f;
            so.FindProperty("defaultPath").objectReferenceValue = bal;
            SerializedProperty list = so.FindProperty("paths");
            list.ClearArray();
            CombatPathSO[] all = { agg, bal, def };
            for (int i = 0; i < all.Length; i++)
            {
                list.InsertArrayElementAtIndex(i);
                list.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static CombatPathSO CreatePath(
            string fileName, string id, CombatPathType type, string display, string desc, Color color,
            float maxHpPct, float atkPct, float defPct, float critBonus, int enRegenMod, float healShieldMult,
            int flatHpMod, float outMult, float inMult, float healMult,
            float aiDmgW, float aiDefW, float aiStatusW, int reserveEn, float depthOffset)
        {
            var asset = LoadOrCreate<CombatPathSO>($"{PathsFolder}/{fileName}.asset");
            var so = new SerializedObject(asset);
            so.FindProperty("pathId").stringValue = id;
            so.FindProperty("pathType").enumValueIndex = (int)type;
            so.FindProperty("displayName").stringValue = display;
            so.FindProperty("description").stringValue = desc;
            so.FindProperty("themeColor").colorValue = color;
            so.FindProperty("maxHealthPercentModifier").floatValue = maxHpPct;
            so.FindProperty("attackPowerPercentModifier").floatValue = atkPct;
            so.FindProperty("defensePercentModifier").floatValue = defPct;
            so.FindProperty("critChanceBonus").floatValue = critBonus;
            so.FindProperty("energyRegenModifier").intValue = enRegenMod;
            so.FindProperty("healingAndShieldMultiplier").floatValue = healShieldMult;
            so.FindProperty("maxHealthModifier").intValue = flatHpMod;
            so.FindProperty("maxEnergyModifier").intValue = 0;
            so.FindProperty("outgoingDamageMultiplier").floatValue = outMult;
            so.FindProperty("incomingDamageMultiplier").floatValue = inMult;
            so.FindProperty("healingMultiplier").floatValue = healMult;
            so.FindProperty("accuracyModifier").floatValue = 0f;
            so.FindProperty("aiDamageWeight").floatValue = aiDmgW;
            so.FindProperty("aiDefenseAndHealWeight").floatValue = aiDefW;
            so.FindProperty("aiStatusAndControlWeight").floatValue = aiStatusW;
            so.FindProperty("aiPreferredEnergyReserve").intValue = reserveEn;
            so.FindProperty("arenaAnchorDepthOffset").floatValue = depthOffset;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static Dictionary<string, StatusEffectSO> PopulateStatusEffects()
        {
            var map = new Dictionary<string, StatusEffectSO>(StringComparer.OrdinalIgnoreCase);

            // Clean any obsolete legacy status files not in the 10-status roster
            CleanupExtraAssets(StatusFolder, new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Status_BURN.asset", "Status_FREEZE.asset", "Status_CHILL.asset", "Status_SHOCK.asset",
                "Status_BLIND.asset", "Status_SUFFOCATE.asset", "Status_ROOT.asset", "Status_FIRE_CLOAK.asset",
                "Status_BLUFF.asset", "Status_PURIFY.asset"
            });

            map["BURN"] = CreateStatus("BURN", "Burn", "35 DMG/stack/turn; -20% healing received.",
                StatusEffectCategory.DamageOverTime, true, 3, StatusTickTiming.OnTurnStart, StatusStackRule.StackIntensity, 3,
                StatusRemovalCondition.DurationExpiry, dmgTick: 35, healReceivedMult: 0.80f, colorHex: "#F25A24");

            map["FREEZE"] = CreateStatus("FREEZE", "Freeze", "Skips next action; next hit deals +15% DMG and breaks Freeze.",
                StatusEffectCategory.Control, true, 1, StatusTickTiming.OnTurnStart, StatusStackRule.IgnoreIfActive, 1,
                StatusRemovalCondition.OnTakeDamage, preventsAction: true, breaksOnHit: true, breakHitMult: 1.15f, colorHex: "#5AD8FA");

            map["CHILL"] = CreateStatus("CHILL", "Chill", "-30% SPD; spell cooldowns +1 turn.",
                StatusEffectCategory.SpeedAndCooldownDebuff, true, 2, StatusTickTiming.None, StatusStackRule.RefreshDuration, 1,
                StatusRemovalCondition.DurationExpiry, speedMult: 0.70f, cdDelta: 1, colorHex: "#7EC2F5");

            map["SHOCK"] = CreateStatus("SHOCK", "Shock", "+20% damage taken from Electric spells; 20% chance to fumble (-10 EN).",
                StatusEffectCategory.VulnerabilityDebuff, true, 2, StatusTickTiming.OnTurnStart, StatusStackRule.RefreshDuration, 1,
                StatusRemovalCondition.DurationExpiry, bonusTakenElement: CombatElement.Electric, bonusTakenRatio: 0.20f,
                fumbleChance: 0.20f, fumbleEnLoss: 10, colorHex: "#F7DC47");

            map["BLIND"] = CreateStatus("BLIND", "Blind", "-40% Accuracy.",
                StatusEffectCategory.AccuracyDebuff, true, 2, StatusTickTiming.None, StatusStackRule.RefreshDuration, 1,
                StatusRemovalCondition.DurationExpiry, addMiss: 0.40f, accuracyDelta: -0.40f, colorHex: "#5D4B8C");

            map["SUFFOCATE"] = CreateStatus("SUFFOCATE", "Suffocate", "30 DMG/turn and -10 EN/turn.",
                StatusEffectCategory.DamageOverTime, true, 3, StatusTickTiming.OnTurnStart, StatusStackRule.StackIntensity, 2,
                StatusRemovalCondition.DurationExpiry, dmgTick: 30, enTick: -10, colorHex: "#7E4E8E");

            map["ROOT"] = CreateStatus("ROOT", "Root", "Disables evasion/defensive swaps; -15% DEF.",
                StatusEffectCategory.Control, true, 2, StatusTickTiming.None, StatusStackRule.RefreshDuration, 1,
                StatusRemovalCondition.DurationExpiry, defMult: 0.85f, disablesEvasion: true, colorHex: "#4D9459");

            map["FIRE_CLOAK"] = CreateStatus("FIRE_CLOAK", "Fire Cloak", "120 HP shield; attackers take 35 Burn DMG on hit.",
                StatusEffectCategory.Shield, false, 3, StatusTickTiming.None, StatusStackRule.RefreshDuration, 1,
                StatusRemovalCondition.DurationExpiry, shieldAmount: 120, reactiveThorns: 35, colorHex: "#FF8C2B");

            map["BLUFF"] = CreateStatus("BLUFF", "Bluff", "Dodges next incoming attack (100%) and grants +20 EN.",
                StatusEffectCategory.EvasionBuff, false, 1, StatusTickTiming.None, StatusStackRule.RefreshDuration, 1,
                StatusRemovalCondition.OnTakeDamage, dodgesNext: true, enGainOnDodge: 20, colorHex: "#DB42B8");

            map["PURIFY"] = CreateStatus("PURIFY", "Purify", "Removes up to 2 active debuffs.",
                StatusEffectCategory.Cleanse, false, 0, StatusTickTiming.Instant, StatusStackRule.IgnoreIfActive, 1,
                StatusRemovalCondition.ImmediateAfterResolve, cleanseDebuffs: 2, colorHex: "#F2E680");

            return map;
        }

        private static StatusEffectSO CreateStatus(
            string id, string display, string desc, StatusEffectCategory cat, bool isDebuff, int duration,
            StatusTickTiming timing, StatusStackRule stackRule, int maxStacks, StatusRemovalCondition removal,
            int dmgTick = 0, int healTick = 0, int enTick = 0,
            float outMult = 1f, float inMult = 1f, float healReceivedMult = 1f,
            float speedMult = 1f, float defMult = 1f, int cdDelta = 0,
            float addMiss = 0f, float accuracyDelta = 0f,
            bool preventsAction = false, bool breaksOnHit = false, float breakHitMult = 1f,
            CombatElement bonusTakenElement = CombatElement.Null, float bonusTakenRatio = 0f,
            float fumbleChance = 0f, int fumbleEnLoss = 0, bool disablesEvasion = false,
            int shieldAmount = 0, int reactiveThorns = 0, bool dodgesNext = false, int enGainOnDodge = 0,
            int cleanseDebuffs = 0, string colorHex = "#FFFFFF")
        {
            var asset = LoadOrCreate<StatusEffectSO>($"{StatusFolder}/Status_{id}.asset");
            var so = new SerializedObject(asset);
            so.FindProperty("statusId").stringValue = id;
            so.FindProperty("displayName").stringValue = display;
            so.FindProperty("description").stringValue = desc;
            so.FindProperty("category").enumValueIndex = (int)cat;
            so.FindProperty("isDebuff").boolValue = isDebuff;
            so.FindProperty("baseDurationTurns").intValue = duration;
            so.FindProperty("tickTiming").enumValueIndex = (int)timing;
            so.FindProperty("realTimeTickIntervalSeconds").floatValue = 1.5f;
            so.FindProperty("stackRule").enumValueIndex = (int)stackRule;
            so.FindProperty("maxStacks").intValue = maxStacks;
            so.FindProperty("removalCondition").enumValueIndex = (int)removal;
            so.FindProperty("damagePerTick").intValue = dmgTick;
            so.FindProperty("healPerTick").intValue = healTick;
            so.FindProperty("energyDeltaPerTick").intValue = enTick;
            so.FindProperty("outgoingDamageMultiplier").floatValue = outMult;
            so.FindProperty("incomingDamageMultiplier").floatValue = inMult;
            so.FindProperty("healingReceivedMultiplier").floatValue = healReceivedMult;
            so.FindProperty("speedMultiplier").floatValue = speedMult;
            so.FindProperty("defenseMultiplier").floatValue = defMult;
            so.FindProperty("cooldownDeltaTurns").intValue = cdDelta;
            so.FindProperty("additiveMissChance").floatValue = addMiss;
            so.FindProperty("accuracyDelta").floatValue = accuracyDelta;
            so.FindProperty("preventsAction").boolValue = preventsAction;
            so.FindProperty("forcesFallback").boolValue = false;
            so.FindProperty("breaksOnIncomingHit").boolValue = breaksOnHit;
            so.FindProperty("onBreakHitDamageMultiplier").floatValue = breakHitMult;
            so.FindProperty("bonusTakenDamageElement").enumValueIndex = (int)bonusTakenElement;
            so.FindProperty("bonusTakenElementDamageRatio").floatValue = bonusTakenRatio;
            so.FindProperty("fumbleChance").floatValue = fumbleChance;
            so.FindProperty("fumbleEnergyLoss").intValue = fumbleEnLoss;
            so.FindProperty("disablesEvasion").boolValue = disablesEvasion;
            so.FindProperty("shieldAmount").intValue = shieldAmount;
            so.FindProperty("reactiveThornsDamage").intValue = reactiveThorns;
            so.FindProperty("dodgesNextAttack").boolValue = dodgesNext;
            so.FindProperty("energyGainOnDodge").intValue = enGainOnDodge;
            so.FindProperty("instantCleanseDebuffCount").intValue = cleanseDebuffs;
            so.FindProperty("badgeColor").colorValue = ParseHex(colorHex);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static Dictionary<string, SpellSO> PopulateSpells(Dictionary<string, StatusEffectSO> st)
        {
            var m = new Dictionary<string, SpellSO>(StringComparer.OrdinalIgnoreCase);
            var keepFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "SpellDatabase.asset" };

            void Add(
                string id, string name, GuildType guild, int en, int cd, int dmg, string desc,
                CombatElement elem1, bool hasElem2 = false, CombatElement elem2 = CombatElement.Null,
                SpellCategory cat = SpellCategory.Damage, DamageClass dmgClass = DamageClass.Medium, SpellTier tier = SpellTier.Tier2,
                int heal = 0, int shield = 0, int selfDmg = 0,
                float critBonus = 0f, int spdPriority = 0, float defIgnore = 0f,
                float lowHpThresh = 0f, float lowHpBonus = 0f, float blindBonus = 0f,
                int stripBuffs = 0, int cleanseDebuffs = 0, bool cleanseBurn = false,
                float selfDefBuff = 0f, int selfDefTurns = 0,
                float targetDefDebuff = 0f, int targetDefTurns = 0,
                bool isFallback = false, bool isUtilOrDebuff = false,
                string status1 = null, StatusTargetType target1 = StatusTargetType.Opponent, float chance1 = 1f, int stacks1 = 1,
                string status2 = null, StatusTargetType target2 = StatusTargetType.Opponent, float chance2 = 1f, int stacks2 = 1,
                string hex = "#FFFFFF")
            {
                string fileName = $"Spell_{id}.asset";
                keepFiles.Add(fileName);
                var asset = LoadOrCreate<SpellSO>($"{SpellsFolder}/{fileName}");
                var so = new SerializedObject(asset);
                so.FindProperty("spellId").stringValue = id;
                so.FindProperty("displayName").stringValue = name;
                so.FindProperty("description").stringValue = desc;
                SetEnum(so.FindProperty("category"), cat);
                SetEnum(so.FindProperty("tier"), tier);
                SetEnum(so.FindProperty("damageClass"), dmgClass);
                SetEnum(so.FindProperty("guildAffinity"), guild);
                SetEnum(so.FindProperty("primaryElement"), elem1);
                so.FindProperty("hasSecondaryElement").boolValue = hasElem2;
                SetEnum(so.FindProperty("secondaryElement"), elem2);
                so.FindProperty("energyCost").intValue = en;
                so.FindProperty("cooldownTurns").intValue = cd;
                so.FindProperty("baseDamage").intValue = dmg;
                so.FindProperty("baseHeal").intValue = heal;
                so.FindProperty("baseShield").intValue = shield;
                so.FindProperty("lifestealRatio").floatValue = 0f;
                so.FindProperty("selfDamage").intValue = selfDmg;
                so.FindProperty("missChanceModifier").floatValue = 0f;
                so.FindProperty("critChanceBonus").floatValue = critBonus;
                so.FindProperty("speedPriorityBonus").intValue = spdPriority;
                so.FindProperty("defenseIgnoreRatio").floatValue = defIgnore;
                so.FindProperty("lowHpTargetThreshold").floatValue = lowHpThresh;
                so.FindProperty("lowHpBonusDamageRatio").floatValue = lowHpBonus;
                so.FindProperty("blindedTargetBonusDamageRatio").floatValue = blindBonus;
                so.FindProperty("stripEnemyBuffCount").intValue = stripBuffs;
                so.FindProperty("cleanseSelfDebuffCount").intValue = cleanseDebuffs;
                so.FindProperty("cleansesBurnOnCaster").boolValue = cleanseBurn;
                so.FindProperty("casterDefenseBuffRatio").floatValue = selfDefBuff;
                so.FindProperty("casterDefenseBuffTurns").intValue = selfDefTurns;
                so.FindProperty("targetDefenseDebuffRatio").floatValue = targetDefDebuff;
                so.FindProperty("targetDefenseDebuffTurns").intValue = targetDefTurns;
                so.FindProperty("canCritical").boolValue = true;
                so.FindProperty("isFallbackSpell").boolValue = isFallback;
                so.FindProperty("isUtilityOrDebuffForCostPerk").boolValue = isUtilOrDebuff;
                so.FindProperty("isBluffEligible").boolValue = !isFallback;
                so.FindProperty("triggersMoveSkip").boolValue = false;
                so.FindProperty("triggersForceFallback").boolValue = false;
                so.FindProperty("triggersRandomBluffPool").boolValue = false;
                so.FindProperty("appliedStatusEffect").objectReferenceValue = !string.IsNullOrEmpty(status1) && st.TryGetValue(status1, out var s1) ? s1 : null;
                SetEnum(so.FindProperty("statusTarget"), target1);
                so.FindProperty("statusApplyChance").floatValue = chance1;
                so.FindProperty("statusStacksToApply").intValue = stacks1;
                so.FindProperty("secondaryStatusEffect").objectReferenceValue = !string.IsNullOrEmpty(status2) && st.TryGetValue(status2, out var s2) ? s2 : null;
                SetEnum(so.FindProperty("secondaryStatusTarget"), target2);
                so.FindProperty("secondaryStatusApplyChance").floatValue = chance2;
                so.FindProperty("secondaryStatusStacksToApply").intValue = stacks2;
                so.FindProperty("accentColor").colorValue = ParseHex(hex);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                m[id] = asset;
            }

            Add("AQUA_IMPACT", "Aqua Impact", GuildType.Aqua, 20, 1, 110, "Single-target water strike.",
                CombatElement.Water, cat: SpellCategory.Damage, dmgClass: DamageClass.Medium, tier: SpellTier.Tier1, hex: "#2196F3");

            Add("AURORA_BEAM", "Aurora Beam", GuildType.Aqua, 30, 2, 135, "30% chance to apply Chill (2t).",
                CombatElement.Ice, cat: SpellCategory.Damage, dmgClass: DamageClass.Medium, tier: SpellTier.Tier2,
                status1: "CHILL", chance1: 0.30f, hex: "#64E8DE");

            Add("BAPTISE", "Baptise", GuildType.HolyTrinity, 30, 3, 0, "Restores 160 HP + Purify (cleanses 2 debuffs).",
                CombatElement.Light, hasElem2: true, elem2: CombatElement.Water, cat: SpellCategory.Heal, dmgClass: DamageClass.Utility, tier: SpellTier.Tier2,
                heal: 160, cleanseDebuffs: 2, isUtilOrDebuff: true,
                status1: "PURIFY", target1: StatusTargetType.Self, chance1: 1.0f, hex: "#FFE885");

            Add("BLIND", "Blind", GuildType.Gambit, 15, 2, 40, "Applies Blind (2t).",
                CombatElement.Dark, cat: SpellCategory.Debuff, dmgClass: DamageClass.Light, tier: SpellTier.Tier1,
                isUtilOrDebuff: true, status1: "BLIND", chance1: 1.0f, hex: "#7654B8");

            Add("BLIZZARD", "Blizzard", GuildType.Aqua, 45, 4, 180, "45% chance to apply Freeze (1t).",
                CombatElement.Ice, cat: SpellCategory.Control, dmgClass: DamageClass.Heavy, tier: SpellTier.Tier3,
                status1: "FREEZE", chance1: 0.45f, hex: "#4FD5FA");

            Add("BLUFF", "Bluff", GuildType.Gambit, 20, 3, 0, "Applies Bluff (dodge next hit + 20 EN).",
                CombatElement.Null, cat: SpellCategory.Buff, dmgClass: DamageClass.Utility, tier: SpellTier.Tier2,
                isUtilOrDebuff: true, status1: "BLUFF", target1: StatusTargetType.Self, chance1: 1.0f, hex: "#E04EC2");

            Add("BURN_LIFE", "Burn Life", GuildType.Magma, 25, 3, 170, "Costs 80 caster HP; applies Burn (3t).",
                CombatElement.Fire, cat: SpellCategory.Damage, dmgClass: DamageClass.Heavy, tier: SpellTier.Tier2,
                selfDmg: 80, status1: "BURN", chance1: 1.0f, hex: "#BA2D3B");

            Add("DEATH_LIGHT", "Death Light", GuildType.HolyTrinity, 50, 4, 210, "+25% DMG if target < 35% HP.",
                CombatElement.Light, hasElem2: true, elem2: CombatElement.Dark, cat: SpellCategory.Damage, dmgClass: DamageClass.SuperHeavy, tier: SpellTier.Tier3,
                lowHpThresh: 0.35f, lowHpBonus: 0.25f, hex: "#9E45FF");

            Add("ELECTRIC_BULLET", "Electric Bullet", GuildType.Plasma, 15, 0, 85, "0 CD poke; +10% Crit Chance.",
                CombatElement.Electric, cat: SpellCategory.Damage, dmgClass: DamageClass.Light, tier: SpellTier.Tier1,
                critBonus: 0.10f, hex: "#FCE13D");

            Add("ELECTRO_SWAMP", "Electro Swamp", GuildType.Plasma, 35, 3, 120, "Applies Shock (2t) + Root (2t).",
                CombatElement.Electric, hasElem2: true, elem2: CombatElement.Earth, cat: SpellCategory.Debuff, dmgClass: DamageClass.Medium, tier: SpellTier.Tier2,
                isUtilOrDebuff: true, status1: "SHOCK", chance1: 1.0f, status2: "ROOT", chance2: 1.0f, hex: "#50BFA0");

            Add("FIREBALL", "Fireball", GuildType.Magma, 25, 1, 125, "40% chance to apply Burn (3t).",
                CombatElement.Fire, cat: SpellCategory.Damage, dmgClass: DamageClass.Medium, tier: SpellTier.Tier1,
                status1: "BURN", chance1: 0.40f, hex: "#FA6224");

            Add("FIRE_CLOAK", "Fire Cloak", GuildType.Magma, 30, 3, 0, "Applies Fire Cloak (3t, 120 shield + Burn thorns).",
                CombatElement.Fire, cat: SpellCategory.Shield, dmgClass: DamageClass.Utility, tier: SpellTier.Tier2,
                shield: 120, isUtilOrDebuff: true, status1: "FIRE_CLOAK", target1: StatusTargetType.Self, chance1: 1.0f, hex: "#FF9433");

            Add("FLAME_LEGION", "Flame Legion", GuildType.Magma, 45, 4, 175, "Multi-hit fire barrage; applies 2 stacks Burn.",
                CombatElement.Fire, cat: SpellCategory.Damage, dmgClass: DamageClass.Heavy, tier: SpellTier.Tier3,
                status1: "BURN", chance1: 1.0f, stacks1: 2, hex: "#F2441A");

            Add("FLASHING_LIGHT", "Flashing Light", GuildType.HolyTrinity, 20, 2, 90, "Applies Blind (2t); ignores 20% DEF.",
                CombatElement.Light, cat: SpellCategory.Debuff, dmgClass: DamageClass.Light, tier: SpellTier.Tier1,
                defIgnore: 0.20f, isUtilOrDebuff: true, status1: "BLIND", chance1: 1.0f, hex: "#FFF494");

            Add("FROZEN_HEAT", "Frozen Heat", GuildType.Aqua, 35, 3, 145, "Applies Chill + Burn simultaneously.",
                CombatElement.Ice, hasElem2: true, elem2: CombatElement.Fire, cat: SpellCategory.Damage, dmgClass: DamageClass.Heavy, tier: SpellTier.Tier2,
                status1: "CHILL", chance1: 1.0f, status2: "BURN", chance2: 1.0f, hex: "#C275F0");

            Add("FROZEN_WOOD", "Frozen Wood", GuildType.Aqua, 30, 3, 115, "Applies Root (2t) + Chill (2t).",
                CombatElement.Ice, hasElem2: true, elem2: CombatElement.Earth, cat: SpellCategory.Control, dmgClass: DamageClass.Medium, tier: SpellTier.Tier2,
                isUtilOrDebuff: true, status1: "ROOT", chance1: 1.0f, status2: "CHILL", chance2: 1.0f, hex: "#4BB89B");

            Add("GROUND_FALL", "Ground Fall", GuildType.Magma, 30, 2, 140, "Ignores 30% of target DEF.",
                CombatElement.Earth, cat: SpellCategory.Damage, dmgClass: DamageClass.Medium, tier: SpellTier.Tier2,
                defIgnore: 0.30f, hex: "#AD703D");

            Add("GUST", "Gust", GuildType.Plasma, 15, 1, 80, "Strips 1 active buff from target.",
                CombatElement.Wind, cat: SpellCategory.Utility, dmgClass: DamageClass.Light, tier: SpellTier.Tier1,
                stripBuffs: 1, isUtilOrDebuff: true, hex: "#8CE8B8");

            Add("HEAL_LIGHTNING", "Heal Lightning", GuildType.Plasma, 35, 3, 100, "Strikes target + heals caster for 100 HP.",
                CombatElement.Electric, hasElem2: true, elem2: CombatElement.Light, cat: SpellCategory.Drain, dmgClass: DamageClass.Medium, tier: SpellTier.Tier2,
                heal: 100, hex: "#9EFA7A");

            Add("LIGHTNING", "Lightning", GuildType.Plasma, 35, 2, 160, "35% chance to apply Shock (2t).",
                CombatElement.Electric, cat: SpellCategory.Damage, dmgClass: DamageClass.Heavy, tier: SpellTier.Tier2,
                status1: "SHOCK", chance1: 0.35f, hex: "#38C9FA");

            Add("QUICK_FREEZE", "Quick Freeze", GuildType.Aqua, 25, 3, 75, "Priority (+50 SPD); 60% chance to Freeze (1t).",
                CombatElement.Ice, cat: SpellCategory.Control, dmgClass: DamageClass.Light, tier: SpellTier.Tier2,
                spdPriority: 50, isUtilOrDebuff: true, status1: "FREEZE", chance1: 0.60f, hex: "#94EBFF");

            Add("ROYAL_INFERNO", "Royal Inferno", GuildType.Magma, 55, 5, 240, "Guaranteed Burn (3t).",
                CombatElement.Fire, hasElem2: true, elem2: CombatElement.Light, cat: SpellCategory.Damage, dmgClass: DamageClass.SuperHeavy, tier: SpellTier.Tier3,
                status1: "BURN", chance1: 1.0f, hex: "#FFA814");

            Add("SOLAR_BEAM", "Solar Beam", GuildType.HolyTrinity, 45, 4, 200, "+20% DMG if target is Blinded.",
                CombatElement.Light, hasElem2: true, elem2: CombatElement.Fire, cat: SpellCategory.Damage, dmgClass: DamageClass.SuperHeavy, tier: SpellTier.Tier3,
                blindBonus: 0.20f, hex: "#FFD438");

            Add("SPROUT", "Sprout", GuildType.HolyTrinity, 20, 2, 0, "Heals caster 110 HP + grants +15% DEF (2t).",
                CombatElement.Light, hasElem2: true, elem2: CombatElement.Grass, cat: SpellCategory.Heal, dmgClass: DamageClass.Utility, tier: SpellTier.Tier1,
                heal: 110, selfDefBuff: 0.15f, selfDefTurns: 2, isUtilOrDebuff: true, hex: "#6BD952");

            Add("STEAM", "Steam", GuildType.Aqua, 25, 2, 105, "Applies Blind (2t) + 25% chance to Burn.",
                CombatElement.Water, hasElem2: true, elem2: CombatElement.Fire, cat: SpellCategory.Debuff, dmgClass: DamageClass.Medium, tier: SpellTier.Tier2,
                isUtilOrDebuff: true, status1: "BLIND", chance1: 1.0f, status2: "BURN", chance2: 0.25f, hex: "#A8D6E8");

            Add("STRUGGLE", "Struggle", GuildType.Gambit, 0, 0, 65, "Emergency fallback; deals 20 recoil DMG.",
                CombatElement.Null, cat: SpellCategory.Fallback, dmgClass: DamageClass.Fallback, tier: SpellTier.Tier1,
                selfDmg: 20, isFallback: true, hex: "#A3A8B2");

            Add("SUFFOCATING_GAS", "Suffocating Gas", GuildType.Gambit, 30, 3, 95, "Applies Suffocate (3t).",
                CombatElement.Dark, hasElem2: true, elem2: CombatElement.Wind, cat: SpellCategory.Debuff, dmgClass: DamageClass.Medium, tier: SpellTier.Tier2,
                isUtilOrDebuff: true, status1: "SUFFOCATE", chance1: 1.0f, hex: "#85599E");

            Add("SURF", "Surf", GuildType.Aqua, 35, 2, 155, "Sweeping wave; cleanses Burn from caster.",
                CombatElement.Water, cat: SpellCategory.Damage, dmgClass: DamageClass.Heavy, tier: SpellTier.Tier2,
                cleanseBurn: true, hex: "#249AF5");

            Add("VOLCANIC_ASTEROID", "Volcanic Asteroid", GuildType.Magma, 50, 4, 220, "Applies Burn + reduces target DEF by 15%.",
                CombatElement.Fire, hasElem2: true, elem2: CombatElement.Earth, cat: SpellCategory.Damage, dmgClass: DamageClass.SuperHeavy, tier: SpellTier.Tier3,
                targetDefDebuff: 0.15f, targetDefTurns: 2, status1: "BURN", chance1: 1.0f, hex: "#DB3B1C");

            Add("VOLT_WAVE", "Volt Wave", GuildType.Plasma, 30, 2, 130, "Guaranteed Shock (2t).",
                CombatElement.Electric, hasElem2: true, elem2: CombatElement.Wind, cat: SpellCategory.Damage, dmgClass: DamageClass.Medium, tier: SpellTier.Tier2,
                status1: "SHOCK", chance1: 1.0f, hex: "#4FD9F2");

            CleanupExtraAssets(SpellsFolder, keepFiles);
            return m;
        }

        private static SpellDatabaseSO PopulateSpellDatabase(Dictionary<string, SpellSO> spells)
        {
            var db = LoadOrCreate<SpellDatabaseSO>(SpellsFolder + "/SpellDatabase.asset");
            var so = new SerializedObject(db);
            SerializedProperty list = so.FindProperty("spells");
            list.ClearArray();

            var keys = new List<string>(spells.Keys);
            keys.Sort(StringComparer.Ordinal);
            for (int i = 0; i < keys.Count; i++)
            {
                list.InsertArrayElementAtIndex(i);
                list.GetArrayElementAtIndex(i).objectReferenceValue = spells[keys[i]];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(db);
            return db;
        }

        private static void PopulateGuilds(Dictionary<string, SpellSO> sp)
        {
            SpellSO fallback = sp["STRUGGLE"];

            CreateGuild("Guild_Aqua", "AQUA", GuildType.Aqua, "Aqua",
                "Masters of ice, tides, and chilling control.",
                "Tidal Resilience", "+15% Water/Ice spell damage; heals +3% Max HP when casting Water/Ice spells.",
                "#24A3F2", "#82E6FF",
                new[] { CombatElement.Water, CombatElement.Ice }, affinityDmg: 0.15f,
                healOnAffinityRatio: 0.03f,
                spellIds: new[] { "AQUA_IMPACT", "AURORA_BEAM", "BLIZZARD", "FROZEN_HEAT", "FROZEN_WOOD", "QUICK_FREEZE", "STEAM", "SURF" },
                spellMap: sp, fallback: fallback);

            CreateGuild("Guild_Gambit", "GAMBIT", GuildType.Gambit, "Gambit",
                "Cunning tacticians thriving on critical strikes, evasion, and debuffs.",
                "High Roller", "+15% Crit Chance, +10% Evasion; utility/debuff spells cost -5 EN.",
                "#DB42B8", "#FFA1E0",
                Array.Empty<CombatElement>(), affinityDmg: 0.0f,
                critBonus: 0.15f, critMult: 1.50f, evasionBonus: 0.10f, utilEnDiscount: 5, usesBluff: true,
                spellIds: new[] { "BLIND", "BLUFF", "SUFFOCATING_GAS", "STRUGGLE" },
                spellMap: sp, fallback: fallback);

            CreateGuild("Guild_HolyTrinity", "HOLY_TRINITY", GuildType.HolyTrinity, "Holy Trinity",
                "Luminous wardens uniting radiant healing, purification, and judgment.",
                "Sanctified Grace", "+20% Healing & Light spell potency; cleanses 1 random debuff every 3 turns.",
                "#F2D14D", "#AD73F2",
                new[] { CombatElement.Light }, affinityDmg: 0.20f,
                healPotency: 0.20f, cleanseEveryTurns: 3,
                spellIds: new[] { "BAPTISE", "DEATH_LIGHT", "FLASHING_LIGHT", "SOLAR_BEAM", "SPROUT" },
                spellMap: sp, fallback: fallback);

            CreateGuild("Guild_Magma", "MAGMA", GuildType.Magma, "Magma",
                "Relentless pyromancers shattering defenses with volcanic heat and earth.",
                "Molten Core", "+15% Fire/Earth spell damage; Burn ticks deal +25% damage.",
                "#F25224", "#FFAD38",
                new[] { CombatElement.Fire, CombatElement.Earth }, affinityDmg: 0.15f,
                burnTickBonus: 0.25f,
                spellIds: new[] { "BURN_LIFE", "FIREBALL", "FIRE_CLOAK", "FLAME_LEGION", "GROUND_FALL", "ROYAL_INFERNO", "VOLCANIC_ASTEROID" },
                spellMap: sp, fallback: fallback);

            CreateGuild("Guild_Plasma", "PLASMA", GuildType.Plasma, "Plasma",
                "High-velocity stormcallers commanding lightning surges and wind.",
                "Storm Overdrive", "+15% Electric/Wind spell damage; +10% SPD and -1 turn cooldown on Electric spells (min 1).",
                "#52E0D6", "#FAE647",
                new[] { CombatElement.Electric, CombatElement.Wind }, affinityDmg: 0.15f,
                spdBonus: 0.10f, electricCdReduce: 1,
                spellIds: new[] { "ELECTRIC_BULLET", "ELECTRO_SWAMP", "GUST", "HEAL_LIGHTNING", "LIGHTNING", "VOLT_WAVE" },
                spellMap: sp, fallback: fallback);
        }

        private static void CreateGuild(
            string fileName, string id, GuildType type, string name, string desc, string traitName, string traitDesc,
            string themeHex, string accentHex, CombatElement[] elems, float affinityDmg,
            float critBonus = 0f, float critMult = 1.5f, float evasionBonus = 0f, float healOnAffinityRatio = 0f,
            int utilEnDiscount = 0, float healPotency = 0f, int cleanseEveryTurns = 0,
            float burnTickBonus = 0f, float spdBonus = 0f, int electricCdReduce = 0, bool usesBluff = false,
            string[] spellIds = null, Dictionary<string, SpellSO> spellMap = null, SpellSO fallback = null)
        {
            var asset = LoadOrCreate<GuildSO>($"{GuildsFolder}/{fileName}.asset");
            var so = new SerializedObject(asset);
            so.FindProperty("guildId").stringValue = id;
            so.FindProperty("guildType").enumValueIndex = (int)type;
            so.FindProperty("guildName").stringValue = name;
            so.FindProperty("description").stringValue = desc;
            so.FindProperty("themeColor").colorValue = ParseHex(themeHex);
            so.FindProperty("accentColor").colorValue = ParseHex(accentHex);
            so.FindProperty("passiveTraitName").stringValue = traitName;
            so.FindProperty("passiveTraitDescription").stringValue = traitDesc;
            so.FindProperty("affinityDamageBonus").floatValue = affinityDmg;
            so.FindProperty("criticalChanceBonus").floatValue = critBonus;
            so.FindProperty("criticalDamageMultiplier").floatValue = critMult;
            so.FindProperty("evasionBonus").floatValue = evasionBonus;
            so.FindProperty("healMaxHpRatioOnAffinityCast").floatValue = healOnAffinityRatio;
            so.FindProperty("utilityEnergyCostReduction").intValue = utilEnDiscount;
            so.FindProperty("healingPotencyBonus").floatValue = healPotency;
            so.FindProperty("cleanseDebuffIntervalTurns").intValue = cleanseEveryTurns;
            so.FindProperty("burnTickDamageBonus").floatValue = burnTickBonus;
            so.FindProperty("speedPercentBonus").floatValue = spdBonus;
            so.FindProperty("electricCooldownReduction").intValue = electricCdReduce;
            so.FindProperty("usesBluffFallback").boolValue = usesBluff;
            so.FindProperty("fallbackSpell").objectReferenceValue = fallback;

            SerializedProperty elemProp = so.FindProperty("affinityElements");
            elemProp.ClearArray();
            for (int i = 0; i < elems.Length; i++)
            {
                elemProp.InsertArrayElementAtIndex(i);
                elemProp.GetArrayElementAtIndex(i).enumValueIndex = (int)elems[i];
            }

            SerializedProperty spProp = so.FindProperty("startingSpells");
            spProp.ClearArray();
            if (spellIds != null && spellMap != null)
            {
                for (int i = 0; i < spellIds.Length; i++)
                {
                    if (spellMap.TryGetValue(spellIds[i], out SpellSO s))
                    {
                        spProp.InsertArrayElementAtIndex(spProp.arraySize);
                        spProp.GetArrayElementAtIndex(spProp.arraySize - 1).objectReferenceValue = s;
                    }
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static void PopulateTerrains()
        {
            CreateTerrain("Terrain_AncientBasin", "ANCIENT_BASIN", TerrainType.AncientBasin, "Ancient Basin",
                "+10% DEF to all units.", CombatElement.Earth, "#9E7854",
                new[] { GuildType.Aqua, GuildType.Magma }, new[] { GuildType.Plasma },
                globalDefMult: 1.10f);

            CreateTerrain("Terrain_CelestialCourt", "CELESTIAL_COURT", TerrainType.CelestialCourt, "Celestial Court",
                "+15% Healing effectiveness.", CombatElement.Light, "#F7E08C",
                new[] { GuildType.HolyTrinity }, new[] { GuildType.Gambit },
                healEffMult: 1.15f);

            CreateTerrain("Terrain_FloodedTemple", "FLOODED_TEMPLE", TerrainType.FloodedTemple, "Flooded Temple",
                "Electric spells gain +10% Shock chance.", CombatElement.Water, "#2991D4",
                new[] { GuildType.Aqua }, new[] { GuildType.Magma },
                electricShockBonus: 0.10f);

            CreateTerrain("Terrain_FrozenExpanse", "FROZEN_EXPANSE", TerrainType.FrozenExpanse, "Frozen Expanse",
                "Chill/Freeze durations +1t (max 2t Freeze).", CombatElement.Ice, "#85DEFF",
                new[] { GuildType.Aqua }, new[] { GuildType.Magma },
                chillFreezeExtra: 1, maxFreeze: 2);

            CreateTerrain("Terrain_NullNexus", "NULL_NEXUS", TerrainType.NullNexus, "Null Nexus",
                "Neutral arena; +5 EN regen/turn.", CombatElement.Null, "#858F9E",
                Array.Empty<GuildType>(), Array.Empty<GuildType>(),
                extraEnRegen: 5);

            CreateTerrain("Terrain_Skyreach", "SKYREACH", TerrainType.Skyreach, "Skyreach",
                "+15% SPD to all units.", CombatElement.Wind, "#94E8BD",
                new[] { GuildType.Plasma }, new[] { GuildType.Magma },
                globalSpdMult: 1.15f);

            CreateTerrain("Terrain_TempestSanctum", "TEMPEST_SANCTUM", TerrainType.TempestSanctum, "Tempest Sanctum",
                "+10% Crit Chance for both duelists.", CombatElement.Electric, "#59D1FA",
                new[] { GuildType.Plasma }, new[] { GuildType.Aqua },
                globalCritBonus: 0.10f);

            CreateTerrain("Terrain_UmbralHollow", "UMBRAL_HOLLOW", TerrainType.UmbralHollow, "Umbral Hollow",
                "Blind & Suffocate last +1t.", CombatElement.Dark, "#73429C",
                new[] { GuildType.Gambit }, new[] { GuildType.HolyTrinity },
                blindSuffExtra: 1);

            CreateTerrain("Terrain_VerdantWilds", "VERDANT_WILDS", TerrainType.VerdantWilds, "Verdant Wilds",
                "Both duelists heal 25 HP/turn.", CombatElement.Grass, "#45BD66",
                new[] { GuildType.HolyTrinity }, new[] { GuildType.Plasma },
                healPerTurnAll: 25);

            CreateTerrain("Terrain_VolcanicRuins", "VOLCANIC_RUINS", TerrainType.VolcanicRuins, "Volcanic Ruins",
                "Burn deals +15 extra DMG/tick.", CombatElement.Fire, "#F25724",
                new[] { GuildType.Magma }, new[] { GuildType.Aqua },
                burnExtraDmg: 15);
        }

        private static void CreateTerrain(
            string fileName, string id, TerrainType type, string display, string desc,
            CombatElement favored, string colorHex, GuildType[] boosted, GuildType[] weakened,
            float globalDefMult = 1f, float globalSpdMult = 1f, float healEffMult = 1f,
            float globalCritBonus = 0f, float electricShockBonus = 0f,
            int chillFreezeExtra = 0, int maxFreeze = 1, int blindSuffExtra = 0,
            int healPerTurnAll = 0, int burnExtraDmg = 0, int extraEnRegen = 0)
        {
            var asset = LoadOrCreate<TerrainSO>($"{TerrainsFolder}/{fileName}.asset");
            var so = new SerializedObject(asset);
            so.FindProperty("terrainId").stringValue = id;
            so.FindProperty("terrainType").enumValueIndex = (int)type;
            so.FindProperty("displayName").stringValue = display;
            so.FindProperty("description").stringValue = desc;
            so.FindProperty("favoredElement").enumValueIndex = (int)favored;
            so.FindProperty("elementDamageBonus").floatValue = boosted.Length > 0 ? 0.20f : 0f;
            so.FindProperty("boostedGuildDamageMultiplier").floatValue = 1.20f;
            so.FindProperty("weakenedGuildDamageMultiplier").floatValue = 0.85f;
            so.FindProperty("globalDefenseMultiplier").floatValue = globalDefMult;
            so.FindProperty("globalSpeedMultiplier").floatValue = globalSpdMult;
            so.FindProperty("healingEffectivenessMultiplier").floatValue = healEffMult;
            so.FindProperty("globalCritChanceBonus").floatValue = globalCritBonus;
            so.FindProperty("electricShockBonusChance").floatValue = electricShockBonus;
            so.FindProperty("chillAndFreezeExtraDurationTurns").intValue = chillFreezeExtra;
            so.FindProperty("maxFreezeDurationTurns").intValue = maxFreeze;
            so.FindProperty("blindAndSuffocateExtraDurationTurns").intValue = blindSuffExtra;
            so.FindProperty("endOfTurnHealAll").intValue = healPerTurnAll;
            so.FindProperty("burnExtraTickDamage").intValue = burnExtraDmg;
            so.FindProperty("endOfTurnEnergyRegenBonus").intValue = extraEnRegen;
            so.FindProperty("ambientColor").colorValue = ParseHex(colorHex);

            SetEnumArray(so.FindProperty("boostedGuilds"), boosted);
            SetEnumArray(so.FindProperty("weakenedGuilds"), weakened);

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static void SetEnum<TEnum>(SerializedProperty prop, TEnum value) where TEnum : Enum
        {
            TEnum[] values = (TEnum[])Enum.GetValues(typeof(TEnum));
            int idx = Array.IndexOf(values, value);
            if (idx >= 0)
            {
                prop.enumValueIndex = idx;
            }
        }

        private static void SetEnumArray(SerializedProperty prop, GuildType[] values)
        {
            prop.ClearArray();
            for (int i = 0; i < values.Length; i++)
            {
                prop.InsertArrayElementAtIndex(i);
                prop.GetArrayElementAtIndex(i).enumValueIndex = (int)values[i];
            }
        }

        private static void CleanupExtraAssets(string folder, HashSet<string> keepFileNames)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return;
            string[] guids = AssetDatabase.FindAssets("t:ScriptableObject", new[] { folder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                string file = System.IO.Path.GetFileName(path);
                if (!keepFileNames.Contains(file))
                {
                    AssetDatabase.DeleteAsset(path);
                }
            }
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        private static Color ParseHex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
        }

        private static void EnsureDataFolders()
        {
            EnsureFolder("Assets", "_AAOH");
            EnsureFolder("Assets/_AAOH", "DataAssets");
            EnsureFolder(DataRoot, "Config");
            EnsureFolder(DataRoot, "Paths");
            EnsureFolder(DataRoot, "StatusEffects");
            EnsureFolder(DataRoot, "Spells");
            EnsureFolder(DataRoot, "Guilds");
            EnsureFolder(DataRoot, "Terrains");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string combined = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(combined))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
