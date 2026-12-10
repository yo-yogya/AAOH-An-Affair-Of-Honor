using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AAOH.Data.Editor
{
    /// <summary>
    /// Lightweight Editor utility to generate and validate starter AAOH ScriptableObject assets
    /// under Assets/_AAOH/DataAssets/ without breaking existing asset GUIDs.
    /// </summary>
    public static class AAOHStarterAssetGenerator
    {
        private const string DataAssetsRoot = "Assets/_AAOH/DataAssets";
        private const string ConfigFolder = DataAssetsRoot + "/Config";
        private const string StatusFolder = DataAssetsRoot + "/StatusEffects";
        private const string SpellsFolder = DataAssetsRoot + "/Spells";
        private const string GuildsFolder = DataAssetsRoot + "/Guilds";
        private const string PathsFolder = DataAssetsRoot + "/Paths";
        private const string TerrainsFolder = DataAssetsRoot + "/Terrains";

        [MenuItem("AAOH/Data/Generate Starter Data Assets", priority = 10)]
        public static void GenerateStarterDataAssets()
        {
            EnsureFolderHierarchy();

            CombatConfigSO combatConfig = GenerateCombatConfig();
            Dictionary<string, StatusEffectSO> statuses = GenerateStarterStatuses();
            Dictionary<string, SpellSO> spells = GenerateStarterSpells(statuses);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            SpellDatabaseSO spellDatabase = GenerateSpellDatabase(spells.Values);
            List<GuildSO> guilds = GenerateStarterGuilds(spells);
            CombatPathConfigSO pathConfig = GenerateStarterPaths();
            List<TerrainSO> terrains = GenerateStarterTerrains();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = spellDatabase;
            Debug.Log(
                $"[AAOH] Starter Data Assets generated under '{DataAssetsRoot}': " +
                $"1 CombatConfig, {statuses.Count} StatusEffects, {spells.Count} Spells (+ SpellDatabase), " +
                $"{guilds.Count} Guilds, {pathConfig.Paths.Count} Paths (+ CombatPathConfig), " +
                $"{terrains.Count} Starter Terrains.");
        }

        [MenuItem("AAOH/Data/Validate Starter Data Assets", priority = 11)]
        public static void ValidateStarterDataAssets()
        {
            int errorCount = 0;

            var combatConfig = AssetDatabase.LoadAssetAtPath<CombatConfigSO>(ConfigFolder + "/CombatConfig.asset");
            if (combatConfig == null)
            {
                Debug.LogError("[AAOH Validation] Missing CombatConfig.asset. Run 'AAOH/Data/Generate Starter Data Assets'.");
                errorCount++;
            }
            else if (combatConfig.ElementalMatchups.Count == 0)
            {
                Debug.LogError("[AAOH Validation] CombatConfig.asset has an empty elemental matchup table.");
                errorCount++;
            }

            var spellDb = AssetDatabase.LoadAssetAtPath<SpellDatabaseSO>(SpellsFolder + "/SpellDatabase.asset");
            if (spellDb == null)
            {
                Debug.LogError("[AAOH Validation] Missing SpellDatabase.asset.");
                errorCount++;
            }
            else
            {
                var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < spellDb.Spells.Count; i++)
                {
                    SpellSO spell = spellDb.Spells[i];
                    if (spell == null)
                    {
                        Debug.LogError($"[AAOH Validation] SpellDatabase contains a null entry at index {i}.");
                        errorCount++;
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(spell.SpellId) || !seenIds.Add(spell.SpellId))
                    {
                        Debug.LogError($"[AAOH Validation] Invalid or duplicate SpellId '{spell.SpellId}' in SpellDatabase.");
                        errorCount++;
                    }
                }
            }

            var pathConfig = AssetDatabase.LoadAssetAtPath<CombatPathConfigSO>(PathsFolder + "/CombatPathConfig.asset");
            if (pathConfig == null || pathConfig.Paths.Count < 3 || pathConfig.DefaultPath == null)
            {
                Debug.LogError("[AAOH Validation] CombatPathConfig.asset is missing or incomplete (requires 3 paths and a default path).");
                errorCount++;
            }

            string[] guildGuids = AssetDatabase.FindAssets("t:GuildSO", new[] { GuildsFolder });
            if (guildGuids.Length < 5)
            {
                Debug.LogError($"[AAOH Validation] Expected 5 GuildSO assets, found {guildGuids.Length}.");
                errorCount++;
            }
            else
            {
                foreach (string guid in guildGuids)
                {
                    var guild = AssetDatabase.LoadAssetAtPath<GuildSO>(AssetDatabase.GUIDToAssetPath(guid));
                    if (guild.StartingSpells.Count == 0 || guild.FallbackSpell == null)
                    {
                        Debug.LogError($"[AAOH Validation] Guild '{guild.GuildName}' is missing starting spells or fallback spell.");
                        errorCount++;
                    }
                }
            }

            string[] terrainGuids = AssetDatabase.FindAssets("t:TerrainSO", new[] { TerrainsFolder });
            if (terrainGuids.Length == 0)
            {
                Debug.LogError("[AAOH Validation] No TerrainSO assets found.");
                errorCount++;
            }

            if (errorCount == 0)
            {
                Debug.Log("[AAOH Validation] All starter data assets passed validation with 0 errors.");
            }
            else
            {
                Debug.LogError($"[AAOH Validation] Completed with {errorCount} error(s).");
            }
        }

        private static CombatConfigSO GenerateCombatConfig()
        {
            CombatConfigSO asset = LoadOrCreateAsset<CombatConfigSO>(ConfigFolder + "/CombatConfig.asset");
            var so = new SerializedObject(asset);

            so.FindProperty("baseMaxHealth").intValue = 1000;
            so.FindProperty("startingHealth").intValue = 1000;
            so.FindProperty("baseMaxEnergy").intValue = 100;
            so.FindProperty("startingEnergy").intValue = 100;
            so.FindProperty("energyRegenPerTurn").intValue = 10;
            so.FindProperty("turnDurationSeconds").floatValue = 20f;
            so.FindProperty("roundTransitionDelaySeconds").floatValue = 0.75f;
            so.FindProperty("aiThinkDelaySeconds").floatValue = 0.85f;
            so.FindProperty("maxRoundsPerMatch").intValue = 30;
            so.FindProperty("baseMissChance").floatValue = 0.075f;
            so.FindProperty("maxMissChance").floatValue = 0.35f;
            so.FindProperty("maxOffensiveBonusCap").floatValue = 0.50f;
            so.FindProperty("superEffectiveMultiplier").floatValue = 1.25f;
            so.FindProperty("neutralMultiplier").floatValue = 1.00f;
            so.FindProperty("resistedMultiplier").floatValue = 0.80f;
            so.FindProperty("bluffDamageScale").floatValue = 0.75f;
            so.FindProperty("bluffBackfireChance").floatValue = 0.08f;
            so.FindProperty("bluffBackfireSelfDamageRatio").floatValue = 0.10f;

            List<ElementMatchupEntry> matchups = CombatConfigSO.CreateDefaultElementalMatchups();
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

        private static Dictionary<string, StatusEffectSO> GenerateStarterStatuses()
        {
            var specs = new[]
            {
                new StatusSpec("BURN", "Burn", "Scorches the target for fire damage at turn start.",
                    StatusEffectCategory.DamageOverTime, true, 3, StatusTickTiming.OnTurnStart,
                    StatusStackRule.RefreshDuration, 1, 35, 0, 0, 1f, 1f, 0f, false, false,
                    new Color(0.95f, 0.38f, 0.15f, 1f)),
                new StatusSpec("FREEZE", "Freeze", "Chills the target, reducing outgoing damage and slowing action.",
                    StatusEffectCategory.Control, true, 1, StatusTickTiming.OnTurnStart,
                    StatusStackRule.IgnoreIfActive, 1, 0, 0, 0, 0.85f, 1f, 0.05f, true, false,
                    new Color(0.35f, 0.82f, 0.98f, 1f)),
                new StatusSpec("BLIND", "Blind", "Obscures vision, increasing miss chance on attacks.",
                    StatusEffectCategory.AccuracyDebuff, true, 2, StatusTickTiming.None,
                    StatusStackRule.RefreshDuration, 1, 0, 0, 0, 1f, 1f, 0.15f, false, false,
                    new Color(0.35f, 0.25f, 0.55f, 1f)),
                new StatusSpec("DAMPENED_SIGHT", "Dampened Sight", "Electrified swamp mist disrupts aim and accuracy.",
                    StatusEffectCategory.AccuracyDebuff, true, 2, StatusTickTiming.None,
                    StatusStackRule.RefreshDuration, 1, 15, 0, 0, 1f, 1f, 0.10f, false, false,
                    new Color(0.25f, 0.65f, 0.58f, 1f)),
                new StatusSpec("EMBER_WARD", "Ember Ward", "Protective flame aura that reduces incoming damage.",
                    StatusEffectCategory.DefensiveBuff, false, 2, StatusTickTiming.None,
                    StatusStackRule.RefreshDuration, 1, 0, 0, 0, 1.05f, 0.85f, 0f, false, false,
                    new Color(1f, 0.62f, 0.20f, 1f))
            };

            var map = new Dictionary<string, StatusEffectSO>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < specs.Length; i++)
            {
                StatusSpec s = specs[i];
                StatusEffectSO asset = LoadOrCreateAsset<StatusEffectSO>($"{StatusFolder}/Status_{s.FileSlug}.asset");
                var so = new SerializedObject(asset);

                so.FindProperty("statusId").stringValue = s.Id;
                so.FindProperty("displayName").stringValue = s.Name;
                so.FindProperty("description").stringValue = s.Description;
                SetEnum(so.FindProperty("category"), s.Category);
                so.FindProperty("isDebuff").boolValue = s.IsDebuff;
                so.FindProperty("baseDurationTurns").intValue = s.Duration;
                SetEnum(so.FindProperty("tickTiming"), s.TickTiming);
                SetEnum(so.FindProperty("stackRule"), s.StackRule);
                so.FindProperty("maxStacks").intValue = s.MaxStacks;
                SetEnum(so.FindProperty("removalCondition"), StatusRemovalCondition.DurationExpiry);
                so.FindProperty("damagePerTick").intValue = s.DamagePerTick;
                so.FindProperty("healPerTick").intValue = s.HealPerTick;
                so.FindProperty("energyDeltaPerTick").intValue = s.EnergyDeltaPerTick;
                so.FindProperty("outgoingDamageMultiplier").floatValue = s.OutgoingMult;
                so.FindProperty("incomingDamageMultiplier").floatValue = s.IncomingMult;
                so.FindProperty("additiveMissChance").floatValue = s.AdditiveMiss;
                so.FindProperty("preventsAction").boolValue = s.PreventsAction;
                so.FindProperty("forcesFallback").boolValue = s.ForcesFallback;
                so.FindProperty("badgeColor").colorValue = s.BadgeColor;

                Commit(so, asset);
                map[s.Id] = asset;
            }

            return map;
        }

        private static Dictionary<string, SpellSO> GenerateStarterSpells(Dictionary<string, StatusEffectSO> statuses)
        {
            statuses.TryGetValue("BURN", out StatusEffectSO burn);
            statuses.TryGetValue("FREEZE", out StatusEffectSO freeze);
            statuses.TryGetValue("BLIND", out StatusEffectSO blind);
            statuses.TryGetValue("DAMPENED_SIGHT", out StatusEffectSO dampenedSight);

            var specs = new[]
            {
                new SpellSpec("FIREBALL", "Fireball", "Hurls a condensed orb of magma fire.",
                    SpellCategory.Damage, SpellTier.Tier1, DamageClass.Light, GuildType.Magma,
                    CombatElement.Fire, false, CombatElement.Null, 12, 0, 60, 0, 0f, 0,
                    burn, StatusTargetType.Opponent, 0.35f, false, true, new Color(0.96f, 0.38f, 0.14f, 1f)),

                new SpellSpec("VOLCANIC_ASTEROID", "Volcanic Asteroid", "Summons a superheated meteor that scorches the target.",
                    SpellCategory.Damage, SpellTier.Tier2, DamageClass.Heavy, GuildType.Magma,
                    CombatElement.Fire, true, CombatElement.Ground, 31, 2, 140, 0, 0f, 0,
                    burn, StatusTargetType.Opponent, 0.65f, false, true, new Color(0.88f, 0.24f, 0.10f, 1f)),

                new SpellSpec("SURF", "Surf", "Sends a crashing tidal wave across the arena.",
                    SpellCategory.Damage, SpellTier.Tier1, DamageClass.Light, GuildType.Aqua,
                    CombatElement.Water, false, CombatElement.Null, 12, 0, 60, 0, 0f, 0,
                    null, StatusTargetType.Opponent, 0f, false, true, new Color(0.16f, 0.62f, 0.96f, 1f)),

                new SpellSpec("BLIZZARD", "Blizzard", "Unleashes a freezing gale that can immobilize the opponent.",
                    SpellCategory.Control, SpellTier.Tier2, DamageClass.Heavy, GuildType.Aqua,
                    CombatElement.Ice, false, CombatElement.Null, 28, 2, 140, 0, 0f, 0,
                    freeze, StatusTargetType.Opponent, 0.35f, false, true, new Color(0.45f, 0.88f, 0.98f, 1f)),

                new SpellSpec("GUST", "Gust", "Slices the foe with pressurized storm winds.",
                    SpellCategory.Damage, SpellTier.Tier2, DamageClass.Medium, GuildType.Plasma,
                    CombatElement.Wind, false, CombatElement.Null, 18, 0, 100, 0, 0f, 0,
                    null, StatusTargetType.Opponent, 0f, false, true, new Color(0.48f, 0.92f, 0.78f, 1f)),

                new SpellSpec("LIGHTNING", "Lightning", "Calls down a focused bolt of arc energy.",
                    SpellCategory.Damage, SpellTier.Tier2, DamageClass.Medium, GuildType.Plasma,
                    CombatElement.Lightning, false, CombatElement.Null, 18, 1, 100, 0, 0f, 0,
                    null, StatusTargetType.Opponent, 0f, false, true, new Color(0.95f, 0.85f, 0.22f, 1f)),

                new SpellSpec("ELECTRO_SWAMP", "Electro Swamp", "Floods the arena with charged mire, dampening opponent aim.",
                    SpellCategory.Debuff, SpellTier.Tier2, DamageClass.Heavy, GuildType.Plasma,
                    CombatElement.Water, true, CombatElement.Dark, 31, 2, 140, 0, 0f, 0,
                    dampenedSight, StatusTargetType.Opponent, 1.0f, false, true, new Color(0.28f, 0.72f, 0.64f, 1f)),

                new SpellSpec("BLIND", "Blind", "Veils the opponent in shadow, sharply reducing hit accuracy.",
                    SpellCategory.Debuff, SpellTier.Tier1, DamageClass.Light, GuildType.HolyTrinity,
                    CombatElement.Dark, false, CombatElement.Null, 18, 1, 60, 0, 0f, 0,
                    blind, StatusTargetType.Opponent, 1.0f, false, true, new Color(0.42f, 0.28f, 0.62f, 1f)),

                new SpellSpec("BAPTISE", "Baptise", "Strikes with purifying light and surging water.",
                    SpellCategory.Damage, SpellTier.Tier2, DamageClass.Medium, GuildType.HolyTrinity,
                    CombatElement.Light, true, CombatElement.Water, 21, 1, 100, 35, 0f, 0,
                    null, StatusTargetType.Opponent, 0f, false, true, new Color(0.96f, 0.92f, 0.62f, 1f)),

                new SpellSpec("BURN_LIFE", "Burn Life", "Consumes dark flame to sear the foe and drain vitality.",
                    SpellCategory.Drain, SpellTier.Tier2, DamageClass.Heavy, GuildType.HolyTrinity,
                    CombatElement.Dark, true, CombatElement.Fire, 37, 2, 140, 0, 0.40f, 0,
                    burn, StatusTargetType.Opponent, 0.30f, false, true, new Color(0.75f, 0.18f, 0.35f, 1f)),

                new SpellSpec("STRUGGLE", "Struggle", "Desperate zero-energy strike usable when energy is depleted.",
                    SpellCategory.Fallback, SpellTier.Tier1, DamageClass.Fallback, GuildType.Magma,
                    CombatElement.Null, false, CombatElement.Null, 0, 0, 40, 0, 0f, 0,
                    null, StatusTargetType.Opponent, 0f, true, false, new Color(0.65f, 0.65f, 0.68f, 1f)),

                new SpellSpec("BLUFF", "Bluff", "Gambit fallback that channels a random eligible spell at 75% power.",
                    SpellCategory.Fallback, SpellTier.Tier1, DamageClass.Fallback, GuildType.Gambit,
                    CombatElement.Null, false, CombatElement.Null, 0, 0, 0, 0, 0f, 0,
                    null, StatusTargetType.Opponent, 0f, true, false, new Color(0.88f, 0.30f, 0.78f, 1f), true)
            };

            var map = new Dictionary<string, SpellSO>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < specs.Length; i++)
            {
                SpellSpec s = specs[i];
                SpellSO asset = LoadOrCreateAsset<SpellSO>($"{SpellsFolder}/Spell_{s.FileSlug}.asset");
                var so = new SerializedObject(asset);

                so.FindProperty("spellId").stringValue = s.Id;
                so.FindProperty("displayName").stringValue = s.Name;
                so.FindProperty("description").stringValue = s.Description;
                SetEnum(so.FindProperty("category"), s.Category);
                SetEnum(so.FindProperty("tier"), s.Tier);
                SetEnum(so.FindProperty("damageClass"), s.DamageClass);
                SetEnum(so.FindProperty("guildAffinity"), s.GuildAffinity);
                SetEnum(so.FindProperty("primaryElement"), s.PrimaryElement);
                so.FindProperty("hasSecondaryElement").boolValue = s.HasSecondary;
                SetEnum(so.FindProperty("secondaryElement"), s.SecondaryElement);
                so.FindProperty("energyCost").intValue = s.EnergyCost;
                so.FindProperty("cooldownTurns").intValue = s.CooldownTurns;
                so.FindProperty("baseDamage").intValue = s.BaseDamage;
                so.FindProperty("baseHeal").intValue = s.BaseHeal;
                so.FindProperty("lifestealRatio").floatValue = s.LifestealRatio;
                so.FindProperty("selfDamage").intValue = s.SelfDamage;
                so.FindProperty("missChanceModifier").floatValue = 0f;
                so.FindProperty("canCritical").boolValue = true;
                so.FindProperty("isFallbackSpell").boolValue = s.IsFallback;
                so.FindProperty("isBluffEligible").boolValue = s.IsBluffEligible;
                so.FindProperty("triggersMoveSkip").boolValue = false;
                so.FindProperty("triggersForceFallback").boolValue = false;
                so.FindProperty("triggersRandomBluffPool").boolValue = s.TriggersBluffPool;
                so.FindProperty("appliedStatusEffect").objectReferenceValue = s.Status;
                SetEnum(so.FindProperty("statusTarget"), s.StatusTarget);
                so.FindProperty("statusApplyChance").floatValue = s.StatusChance;
                so.FindProperty("accentColor").colorValue = s.AccentColor;

                Commit(so, asset);
                map[s.Id] = asset;
            }

            return map;
        }

        private static SpellDatabaseSO GenerateSpellDatabase(IEnumerable<SpellSO> spells)
        {
            SpellDatabaseSO asset = LoadOrCreateAsset<SpellDatabaseSO>(SpellsFolder + "/SpellDatabase.asset");
            var so = new SerializedObject(asset);
            SerializedProperty listProp = so.FindProperty("spells");
            listProp.ClearArray();

            int idx = 0;
            foreach (SpellSO spell in spells)
            {
                listProp.InsertArrayElementAtIndex(idx);
                listProp.GetArrayElementAtIndex(idx).objectReferenceValue = spell;
                idx++;
            }

            Commit(so, asset);
            return asset;
        }

        private static List<GuildSO> GenerateStarterGuilds(Dictionary<string, SpellSO> spells)
        {
            SpellSO struggle = spells["STRUGGLE"];
            SpellSO bluff = spells["BLUFF"];

            var specs = new[]
            {
                new GuildSpec("AQUA", GuildType.Aqua, "Aqua", "Masters of tidal force and glacial control.",
                    new Color(0.15f, 0.65f, 0.95f, 1f), new Color(0.50f, 0.90f, 1.0f, 1f),
                    "Tidal Mastery", "+25% damage with Water and Ice spells.",
                    new[] { CombatElement.Water, CombatElement.Ice }, 0.25f, 0f, 1f, false,
                    new[] { spells["SURF"], spells["BLIZZARD"], spells["BAPTISE"], spells["ELECTRO_SWAMP"] }, struggle),

                new GuildSpec("GAMBIT", GuildType.Gambit, "Gambit", "High-variance duelists relying on critical surges and Bluff.",
                    new Color(0.86f, 0.26f, 0.72f, 1f), new Color(1.0f, 0.62f, 0.88f, 1f),
                    "High Roller", "45% critical chance (1.25x damage) and access to Bluff.",
                    Array.Empty<CombatElement>(), 0f, 0.45f, 1.25f, true,
                    new[] { spells["FIREBALL"], spells["SURF"], spells["LIGHTNING"], spells["BLIZZARD"] }, bluff),

                new GuildSpec("HOLY_TRINITY", GuildType.HolyTrinity, "Holy Trinity", "Keepers of light, shadow, and equilibrium.",
                    new Color(0.95f, 0.82f, 0.30f, 1f), new Color(0.68f, 0.45f, 0.95f, 1f),
                    "Triune Resonance", "+25% damage with Light, Dark, and Null spells.",
                    new[] { CombatElement.Light, CombatElement.Dark, CombatElement.Null }, 0.25f, 0f, 1f, false,
                    new[] { spells["BLIND"], spells["BAPTISE"], spells["BURN_LIFE"] }, struggle),

                new GuildSpec("MAGMA", GuildType.Magma, "Magma", "Relentless pyromancers wielding volcanic heat and stone.",
                    new Color(0.95f, 0.32f, 0.14f, 1f), new Color(1.0f, 0.68f, 0.22f, 1f),
                    "Molten Core", "+25% damage with Fire and Ground spells.",
                    new[] { CombatElement.Fire, CombatElement.Ground }, 0.25f, 0f, 1f, false,
                    new[] { spells["FIREBALL"], spells["VOLCANIC_ASTEROID"], spells["BURN_LIFE"] }, struggle),

                new GuildSpec("PLASMA", GuildType.Plasma, "Plasma", "Swift stormcallers commanding arc lightning and wind.",
                    new Color(0.32f, 0.88f, 0.84f, 1f), new Color(0.98f, 0.90f, 0.28f, 1f),
                    "Storm Conduit", "+25% damage with Lightning and Wind spells.",
                    new[] { CombatElement.Lightning, CombatElement.Wind }, 0.25f, 0f, 1f, false,
                    new[] { spells["GUST"], spells["LIGHTNING"], spells["ELECTRO_SWAMP"] }, struggle)
            };

            var created = new List<GuildSO>(specs.Length);
            for (int i = 0; i < specs.Length; i++)
            {
                GuildSpec g = specs[i];
                GuildSO asset = LoadOrCreateAsset<GuildSO>($"{GuildsFolder}/Guild_{g.FileSlug}.asset");
                var so = new SerializedObject(asset);

                so.FindProperty("guildId").stringValue = g.Id;
                SetEnum(so.FindProperty("guildType"), g.Type);
                so.FindProperty("guildName").stringValue = g.Name;
                so.FindProperty("description").stringValue = g.Description;
                so.FindProperty("themeColor").colorValue = g.ThemeColor;
                so.FindProperty("accentColor").colorValue = g.AccentColor;
                so.FindProperty("passiveTraitName").stringValue = g.TraitName;
                so.FindProperty("passiveTraitDescription").stringValue = g.TraitDescription;
                so.FindProperty("affinityDamageBonus").floatValue = g.AffinityBonus;
                so.FindProperty("criticalChanceBonus").floatValue = g.CritChance;
                so.FindProperty("criticalDamageMultiplier").floatValue = g.CritMultiplier;
                so.FindProperty("usesBluffFallback").boolValue = g.UsesBluff;
                so.FindProperty("fallbackSpell").objectReferenceValue = g.FallbackSpell;

                SerializedProperty affProp = so.FindProperty("affinityElements");
                affProp.ClearArray();
                for (int a = 0; a < g.Affinities.Length; a++)
                {
                    affProp.InsertArrayElementAtIndex(a);
                    SetEnum(affProp.GetArrayElementAtIndex(a), g.Affinities[a]);
                }

                SerializedProperty spellsProp = so.FindProperty("startingSpells");
                spellsProp.ClearArray();
                for (int s = 0; s < g.StartingSpells.Length; s++)
                {
                    spellsProp.InsertArrayElementAtIndex(s);
                    spellsProp.GetArrayElementAtIndex(s).objectReferenceValue = g.StartingSpells[s];
                }

                Commit(so, asset);
                created.Add(asset);
            }

            return created;
        }

        private static CombatPathConfigSO GenerateStarterPaths()
        {
            var specs = new[]
            {
                new PathSpec("AGGRESSIVE", CombatPathType.Aggressive, "Aggressive",
                    "+20% outgoing damage at the cost of -100 Max HP.",
                    new Color(0.95f, 0.25f, 0.22f, 1f), -100, 0, 0, 1.20f, 1.00f, 1.00f, 0f,
                    1.5f, 0.5f, 0.8f, 0, 0.35f),

                new PathSpec("BALANCED", CombatPathType.Balanced, "Balanced",
                    "Equilibrium stance granting +5 bonus energy regeneration per turn.",
                    new Color(0.28f, 0.82f, 0.45f, 1f), 0, 0, 5, 1.00f, 1.00f, 1.00f, 0f,
                    1.0f, 1.0f, 1.1f, 10, 0.0f),

                new PathSpec("DEFENSIVE", CombatPathType.Defensive, "Defensive",
                    "Fortified stance granting +200 Max HP and 15% incoming damage reduction.",
                    new Color(0.22f, 0.60f, 0.95f, 1f), 200, 0, 0, 1.00f, 0.85f, 1.10f, 0f,
                    0.8f, 1.6f, 1.3f, 20, -0.35f)
            };

            var createdPaths = new List<CombatPathSO>(specs.Length);
            CombatPathSO balancedPath = null;

            for (int i = 0; i < specs.Length; i++)
            {
                PathSpec p = specs[i];
                CombatPathSO asset = LoadOrCreateAsset<CombatPathSO>($"{PathsFolder}/Path_{p.FileSlug}.asset");
                var so = new SerializedObject(asset);

                so.FindProperty("pathId").stringValue = p.Id;
                SetEnum(so.FindProperty("pathType"), p.Type);
                so.FindProperty("displayName").stringValue = p.DisplayName;
                so.FindProperty("description").stringValue = p.Description;
                so.FindProperty("themeColor").colorValue = p.ThemeColor;
                so.FindProperty("maxHealthModifier").intValue = p.MaxHpMod;
                so.FindProperty("maxEnergyModifier").intValue = p.MaxEnergyMod;
                so.FindProperty("energyRegenModifier").intValue = p.EnergyRegenMod;
                so.FindProperty("outgoingDamageMultiplier").floatValue = p.OutgoingMult;
                so.FindProperty("incomingDamageMultiplier").floatValue = p.IncomingMult;
                so.FindProperty("healingMultiplier").floatValue = p.HealingMult;
                so.FindProperty("accuracyModifier").floatValue = p.AccuracyMod;
                so.FindProperty("aiDamageWeight").floatValue = p.AiDamageWeight;
                so.FindProperty("aiDefenseAndHealWeight").floatValue = p.AiDefenseWeight;
                so.FindProperty("aiStatusAndControlWeight").floatValue = p.AiStatusWeight;
                so.FindProperty("aiPreferredEnergyReserve").intValue = p.AiEnergyReserve;
                so.FindProperty("arenaAnchorDepthOffset").floatValue = p.AnchorOffset;

                Commit(so, asset);
                createdPaths.Add(asset);

                if (p.Type == CombatPathType.Balanced)
                {
                    balancedPath = asset;
                }
            }

            CombatPathConfigSO config = LoadOrCreateAsset<CombatPathConfigSO>(PathsFolder + "/CombatPathConfig.asset");
            var configSo = new SerializedObject(config);
            configSo.FindProperty("selectionTimeoutSeconds").floatValue = 15f;
            configSo.FindProperty("defaultPath").objectReferenceValue = balancedPath;

            SerializedProperty pathsProp = configSo.FindProperty("paths");
            pathsProp.ClearArray();
            for (int i = 0; i < createdPaths.Count; i++)
            {
                pathsProp.InsertArrayElementAtIndex(i);
                pathsProp.GetArrayElementAtIndex(i).objectReferenceValue = createdPaths[i];
            }

            Commit(configSo, config);
            return config;
        }

        private static List<TerrainSO> GenerateStarterTerrains()
        {
            var specs = new[]
            {
                new TerrainSpec("VOLCANIC_RUINS", TerrainType.VolcanicRuins, "Volcanic Ruins",
                    "Obsidian ridges radiating intense Fire energy.", CombatElement.Fire, 0.25f,
                    new[] { GuildType.Magma }, new[] { GuildType.Aqua },
                    1.15f, 0.85f, 0f, 0, 0, new Color(0.95f, 0.36f, 0.14f, 1f)),

                new TerrainSpec("FLOODED_TEMPLE", TerrainType.FloodedTemple, "Flooded Temple",
                    "Submerged ruins amplifying Water magic and tidal surges.", CombatElement.Water, 0.25f,
                    new[] { GuildType.Aqua }, new[] { GuildType.Magma },
                    1.15f, 0.85f, 0f, 0, 0, new Color(0.15f, 0.65f, 0.92f, 1f)),

                new TerrainSpec("TEMPEST_SANCTUM", TerrainType.TempestSanctum, "Tempest Sanctum",
                    "Storm-charged spire fueling Lightning conduits.", CombatElement.Lightning, 0.25f,
                    new[] { GuildType.Plasma }, Array.Empty<GuildType>(),
                    1.15f, 0.85f, -0.02f, 0, 2, new Color(0.32f, 0.85f, 0.92f, 1f)),

                new TerrainSpec("CELESTIAL_COURT", TerrainType.CelestialCourt, "Celestial Court",
                    "Radiant sanctuary empowering Light and balanced discipline.", CombatElement.Light, 0.25f,
                    new[] { GuildType.HolyTrinity }, Array.Empty<GuildType>(),
                    1.15f, 0.85f, 0f, 0, 0, new Color(0.98f, 0.86f, 0.42f, 1f)),

                new TerrainSpec("NULL_NEXUS", TerrainType.NullNexus, "Null Nexus",
                    "Void-warped convergence favoring Null and unpredictable Gambits.", CombatElement.Null, 0.25f,
                    new[] { GuildType.Gambit, GuildType.HolyTrinity }, Array.Empty<GuildType>(),
                    1.15f, 0.85f, 0f, 0, 0, new Color(0.68f, 0.45f, 0.92f, 1f))
            };

            var created = new List<TerrainSO>(specs.Length);
            for (int i = 0; i < specs.Length; i++)
            {
                TerrainSpec t = specs[i];
                TerrainSO asset = LoadOrCreateAsset<TerrainSO>($"{TerrainsFolder}/Terrain_{t.FileSlug}.asset");
                var so = new SerializedObject(asset);

                so.FindProperty("terrainId").stringValue = t.Id;
                SetEnum(so.FindProperty("terrainType"), t.Type);
                so.FindProperty("displayName").stringValue = t.Name;
                so.FindProperty("description").stringValue = t.Description;
                SetEnum(so.FindProperty("favoredElement"), t.FavoredElement);
                so.FindProperty("elementDamageBonus").floatValue = t.ElementBonus;
                so.FindProperty("boostedGuildDamageMultiplier").floatValue = t.BoostedMult;
                so.FindProperty("weakenedGuildDamageMultiplier").floatValue = t.WeakenedMult;
                so.FindProperty("globalAccuracyModifier").floatValue = t.AccuracyMod;
                so.FindProperty("endOfTurnDamageAll").intValue = t.EndTurnDamage;
                so.FindProperty("endOfTurnEnergyRegenBonus").intValue = t.EndTurnEnergyBonus;
                so.FindProperty("ambientColor").colorValue = t.AmbientColor;

                SetGuildArray(so.FindProperty("boostedGuilds"), t.BoostedGuilds);
                SetGuildArray(so.FindProperty("weakenedGuilds"), t.WeakenedGuilds);

                Commit(so, asset);
                created.Add(asset);
            }

            return created;
        }

        private static void SetGuildArray(SerializedProperty prop, GuildType[] guilds)
        {
            prop.ClearArray();
            for (int i = 0; i < guilds.Length; i++)
            {
                prop.InsertArrayElementAtIndex(i);
                SetEnum(prop.GetArrayElementAtIndex(i), guilds[i]);
            }
        }

        private static void SetEnum<TEnum>(SerializedProperty prop, TEnum value) where TEnum : struct, Enum
        {
            var values = (TEnum[])Enum.GetValues(typeof(TEnum));
            int index = Array.IndexOf(values, value);
            prop.enumValueIndex = index >= 0 ? index : 0;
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
            if (asset != null)
            {
                AssetDatabase.SaveAssetIfDirty(asset);
            }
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

        private readonly struct StatusSpec
        {
            public readonly string Id;
            public readonly string Name;
            public readonly string Description;
            public readonly StatusEffectCategory Category;
            public readonly bool IsDebuff;
            public readonly int Duration;
            public readonly StatusTickTiming TickTiming;
            public readonly StatusStackRule StackRule;
            public readonly int MaxStacks;
            public readonly int DamagePerTick;
            public readonly int HealPerTick;
            public readonly int EnergyDeltaPerTick;
            public readonly float OutgoingMult;
            public readonly float IncomingMult;
            public readonly float AdditiveMiss;
            public readonly bool PreventsAction;
            public readonly bool ForcesFallback;
            public readonly Color BadgeColor;
            public string FileSlug => ToPascalSlug(Id);

            public StatusSpec(
                string id, string name, string description, StatusEffectCategory category, bool isDebuff,
                int duration, StatusTickTiming tickTiming, StatusStackRule stackRule, int maxStacks,
                int damagePerTick, int healPerTick, int energyDeltaPerTick, float outgoingMult,
                float incomingMult, float additiveMiss, bool preventsAction, bool forcesFallback, Color badgeColor)
            {
                Id = id;
                Name = name;
                Description = description;
                Category = category;
                IsDebuff = isDebuff;
                Duration = duration;
                TickTiming = tickTiming;
                StackRule = stackRule;
                MaxStacks = maxStacks;
                DamagePerTick = damagePerTick;
                HealPerTick = healPerTick;
                EnergyDeltaPerTick = energyDeltaPerTick;
                OutgoingMult = outgoingMult;
                IncomingMult = incomingMult;
                AdditiveMiss = additiveMiss;
                PreventsAction = preventsAction;
                ForcesFallback = forcesFallback;
                BadgeColor = badgeColor;
            }
        }

        private readonly struct SpellSpec
        {
            public readonly string Id;
            public readonly string Name;
            public readonly string Description;
            public readonly SpellCategory Category;
            public readonly SpellTier Tier;
            public readonly DamageClass DamageClass;
            public readonly GuildType GuildAffinity;
            public readonly CombatElement PrimaryElement;
            public readonly bool HasSecondary;
            public readonly CombatElement SecondaryElement;
            public readonly int EnergyCost;
            public readonly int CooldownTurns;
            public readonly int BaseDamage;
            public readonly int BaseHeal;
            public readonly float LifestealRatio;
            public readonly int SelfDamage;
            public readonly StatusEffectSO Status;
            public readonly StatusTargetType StatusTarget;
            public readonly float StatusChance;
            public readonly bool IsFallback;
            public readonly bool IsBluffEligible;
            public readonly Color AccentColor;
            public readonly bool TriggersBluffPool;
            public string FileSlug => ToPascalSlug(Id);

            public SpellSpec(
                string id, string name, string description, SpellCategory category, SpellTier tier,
                DamageClass damageClass, GuildType guildAffinity, CombatElement primaryElement,
                bool hasSecondary, CombatElement secondaryElement, int energyCost, int cooldownTurns,
                int baseDamage, int baseHeal, float lifestealRatio, int selfDamage, StatusEffectSO status,
                StatusTargetType statusTarget, float statusChance, bool isFallback, bool isBluffEligible,
                Color accentColor, bool triggersBluffPool = false)
            {
                Id = id;
                Name = name;
                Description = description;
                Category = category;
                Tier = tier;
                DamageClass = damageClass;
                GuildAffinity = guildAffinity;
                PrimaryElement = primaryElement;
                HasSecondary = hasSecondary;
                SecondaryElement = secondaryElement;
                EnergyCost = energyCost;
                CooldownTurns = cooldownTurns;
                BaseDamage = baseDamage;
                BaseHeal = baseHeal;
                LifestealRatio = lifestealRatio;
                SelfDamage = selfDamage;
                Status = status;
                StatusTarget = statusTarget;
                StatusChance = statusChance;
                IsFallback = isFallback;
                IsBluffEligible = isBluffEligible;
                AccentColor = accentColor;
                TriggersBluffPool = triggersBluffPool;
            }
        }

        private readonly struct GuildSpec
        {
            public readonly string Id;
            public readonly GuildType Type;
            public readonly string Name;
            public readonly string Description;
            public readonly Color ThemeColor;
            public readonly Color AccentColor;
            public readonly string TraitName;
            public readonly string TraitDescription;
            public readonly CombatElement[] Affinities;
            public readonly float AffinityBonus;
            public readonly float CritChance;
            public readonly float CritMultiplier;
            public readonly bool UsesBluff;
            public readonly SpellSO[] StartingSpells;
            public readonly SpellSO FallbackSpell;
            public string FileSlug => ToPascalSlug(Id);

            public GuildSpec(
                string id, GuildType type, string name, string description, Color themeColor, Color accentColor,
                string traitName, string traitDescription, CombatElement[] affinities, float affinityBonus,
                float critChance, float critMultiplier, bool usesBluff, SpellSO[] startingSpells, SpellSO fallbackSpell)
            {
                Id = id;
                Type = type;
                Name = name;
                Description = description;
                ThemeColor = themeColor;
                AccentColor = accentColor;
                TraitName = traitName;
                TraitDescription = traitDescription;
                Affinities = affinities;
                AffinityBonus = affinityBonus;
                CritChance = critChance;
                CritMultiplier = critMultiplier;
                UsesBluff = usesBluff;
                StartingSpells = startingSpells;
                FallbackSpell = fallbackSpell;
            }
        }

        private readonly struct PathSpec
        {
            public readonly string Id;
            public readonly CombatPathType Type;
            public readonly string DisplayName;
            public readonly string Description;
            public readonly Color ThemeColor;
            public readonly int MaxHpMod;
            public readonly int MaxEnergyMod;
            public readonly int EnergyRegenMod;
            public readonly float OutgoingMult;
            public readonly float IncomingMult;
            public readonly float HealingMult;
            public readonly float AccuracyMod;
            public readonly float AiDamageWeight;
            public readonly float AiDefenseWeight;
            public readonly float AiStatusWeight;
            public readonly int AiEnergyReserve;
            public readonly float AnchorOffset;
            public string FileSlug => ToPascalSlug(Id);

            public PathSpec(
                string id, CombatPathType type, string displayName, string description, Color themeColor,
                int maxHpMod, int maxEnergyMod, int energyRegenMod, float outgoingMult, float incomingMult,
                float healingMult, float accuracyMod, float aiDamageWeight, float aiDefenseWeight,
                float aiStatusWeight, int aiEnergyReserve, float anchorOffset)
            {
                Id = id;
                Type = type;
                DisplayName = displayName;
                Description = description;
                ThemeColor = themeColor;
                MaxHpMod = maxHpMod;
                MaxEnergyMod = maxEnergyMod;
                EnergyRegenMod = energyRegenMod;
                OutgoingMult = outgoingMult;
                IncomingMult = incomingMult;
                HealingMult = healingMult;
                AccuracyMod = accuracyMod;
                AiDamageWeight = aiDamageWeight;
                AiDefenseWeight = aiDefenseWeight;
                AiStatusWeight = aiStatusWeight;
                AiEnergyReserve = aiEnergyReserve;
                AnchorOffset = anchorOffset;
            }
        }

        private readonly struct TerrainSpec
        {
            public readonly string Id;
            public readonly TerrainType Type;
            public readonly string Name;
            public readonly string Description;
            public readonly CombatElement FavoredElement;
            public readonly float ElementBonus;
            public readonly GuildType[] BoostedGuilds;
            public readonly GuildType[] WeakenedGuilds;
            public readonly float BoostedMult;
            public readonly float WeakenedMult;
            public readonly float AccuracyMod;
            public readonly int EndTurnDamage;
            public readonly int EndTurnEnergyBonus;
            public readonly Color AmbientColor;
            public string FileSlug => ToPascalSlug(Id);

            public TerrainSpec(
                string id, TerrainType type, string name, string description, CombatElement favoredElement,
                float elementBonus, GuildType[] boostedGuilds, GuildType[] weakenedGuilds, float boostedMult,
                float weakenedMult, float accuracyMod, int endTurnDamage, int endTurnEnergyBonus, Color ambientColor)
            {
                Id = id;
                Type = type;
                Name = name;
                Description = description;
                FavoredElement = favoredElement;
                ElementBonus = elementBonus;
                BoostedGuilds = boostedGuilds;
                WeakenedGuilds = weakenedGuilds;
                BoostedMult = boostedMult;
                WeakenedMult = weakenedMult;
                AccuracyMod = accuracyMod;
                EndTurnDamage = endTurnDamage;
                EndTurnEnergyBonus = endTurnEnergyBonus;
                AmbientColor = ambientColor;
            }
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
    }
}
