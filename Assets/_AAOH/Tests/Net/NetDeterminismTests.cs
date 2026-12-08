using System;
using System.Collections.Generic;
using AAOH.Core;
using AAOH.Data;
using AAOH.Net;
using NUnit.Framework;
using UnityEditor;

namespace AAOH.Tests.Net
{
    public sealed class NetDeterminismTests
    {
        private CombatConfigSO _combatConfig;
        private CombatPathConfigSO _pathConfig;
        private SpellDatabaseSO _spellDatabase;
        private List<GuildSO> _guilds;
        private List<TerrainSO> _terrains;

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            _combatConfig = AssetDatabase.LoadAssetAtPath<CombatConfigSO>("Assets/_AAOH/DataAssets/Config/CombatConfig.asset");
            _pathConfig = AssetDatabase.LoadAssetAtPath<CombatPathConfigSO>("Assets/_AAOH/DataAssets/Paths/CombatPathConfig.asset");
            _spellDatabase = AssetDatabase.LoadAssetAtPath<SpellDatabaseSO>("Assets/_AAOH/DataAssets/Spells/SpellDatabase.asset");
            _guilds = LoadSortedAssets<GuildSO>("Assets/_AAOH/DataAssets/Guilds", g => g.GuildId);
            _terrains = LoadSortedAssets<TerrainSO>("Assets/_AAOH/DataAssets/Terrains", t => t.TerrainId);

            Assert.IsNotNull(_combatConfig);
            Assert.IsNotNull(_pathConfig);
            Assert.IsNotNull(_spellDatabase);
            Assert.AreEqual(5, _guilds.Count);
            Assert.AreEqual(10, _terrains.Count);
        }

        private static List<T> LoadSortedAssets<T>(string folder, Func<T, string> keySelector) where T : UnityEngine.Object
        {
            var list = new List<T>();
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { folder });
            for (int i = 0; i < guids.Length; i++)
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (asset != null) list.Add(asset);
            }
            list.Sort((a, b) => string.CompareOrdinal(keySelector(a), keySelector(b)));
            return list;
        }

        [Test]
        public void MirroredMatches_WithProjectAssetsAndDeferredCallbacks_AgreeInNetChecksum()
        {
            const int MatchCount = 250;
            CombatPathType[] pathTypes = { CombatPathType.Aggressive, CombatPathType.Balanced, CombatPathType.Defensive };
            var legalBuffer = new List<SpellSO>(12);

            for (int m = 0; m < MatchCount; m++)
            {
                int seed = 10000 + (m * 7919);
                bool hostFirst = (m & 1) == 0;

                GuildSO hostGuild = _guilds[m % _guilds.Count];
                GuildSO guestGuild = _guilds[(m / _guilds.Count + 1) % _guilds.Count];
                CombatPathSO hostPath = _pathConfig.GetPath(pathTypes[m % pathTypes.Length]);
                CombatPathSO guestPath = _pathConfig.GetPath(pathTypes[(m + 1) % pathTypes.Length]);
                TerrainSO terrain = _terrains[m % _terrains.Count];

                var hostRng = new CountingRandom(seed);
                var guestRng = new CountingRandom(seed);

                var hostSetup = new MatchSetup(
                    _combatConfig,
                    terrain,
                    _spellDatabase,
                    hostGuild,
                    hostPath,
                    guestGuild,
                    guestPath,
                    startingCombatant: hostFirst ? CombatantId.Player : CombatantId.Opponent,
                    customRandom: hostRng,
                    pacingMode: CombatPacingMode.TurnBased);

                var guestSetup = new MatchSetup(
                    _combatConfig,
                    terrain,
                    _spellDatabase,
                    guestGuild,
                    guestPath,
                    hostGuild,
                    hostPath,
                    startingCombatant: hostFirst ? CombatantId.Opponent : CombatantId.Player,
                    customRandom: guestRng,
                    pacingMode: CombatPacingMode.TurnBased);

                var hostCm = new CombatManager();
                var guestCm = new CombatManager();

                // Plan v2 §1-2: Simulate deferred presentation callbacks on Host only (asymmetric animation timing).
                Action pendingHostCallback = null;
                hostCm.OnActionPresentationPending = (_, done) =>
                {
                    pendingHostCallback = done;
                    return true;
                };
                hostCm.OnPhaseTransitionPresentationPending = (_, done) =>
                {
                    pendingHostCallback = done;
                    return true;
                };

                hostCm.StartMatch(hostSetup);
                guestCm.StartMatch(guestSetup);

                // Verify starting checksum parity cleanly
                Assert.AreEqual(hostRng.Draws, guestRng.Draws, $"Initial draw mismatch on match {m}");
                Assert.AreEqual(
                    NetChecksum.Compute(hostCm.State, amHost: true, hostRng.Draws),
                    NetChecksum.Compute(guestCm.State, amHost: false, guestRng.Draws),
                    $"Initial checksum mismatch on match {m}");

                var chooser = new System.Random(seed ^ 0x5A5A);
                int steps = 0;

                while (hostCm.IsMatchActive && guestCm.IsMatchActive && steps < 180)
                {
                    steps++;
                    bool actAsHost = hostCm.State.ActiveCombatantId == CombatantId.Player;
                    CombatantId hostActor = actAsHost ? CombatantId.Player : CombatantId.Opponent;
                    CombatantId guestActor = actAsHost ? CombatantId.Opponent : CombatantId.Player;

                    // Periodically inject deterministic timeouts cleanly alongside spell casts
                    if (chooser.Next(10) == 0)
                    {
                        hostCm.Tick(hostCm.State.RemainingTurnSeconds + 1f);
                        DrainDeferredCallbacks(ref pendingHostCallback);
                        guestCm.Tick(guestCm.State.RemainingTurnSeconds + 1f);
                    }
                    else
                    {
                        hostCm.GetLegalSpells(hostActor, legalBuffer);
                        Assert.IsNotEmpty(legalBuffer, $"No legal spells for {hostActor} on match {m} step {steps}");
                        SpellSO picked = legalBuffer[chooser.Next(legalBuffer.Count)];

                        TurnActionResult hostRes = hostCm.TryExecuteAction(hostActor, picked);
                        Assert.IsTrue(hostRes.Accepted, $"Host rejected legal spell {picked.SpellId} on match {m}: {hostRes.FailureReason}");
                        DrainDeferredCallbacks(ref pendingHostCallback);

                        TurnActionResult guestRes = guestCm.TryExecuteAction(guestActor, picked);
                        Assert.IsTrue(guestRes.Accepted, $"Guest rejected legal spell {picked.SpellId} on match {m}: {guestRes.FailureReason}");
                    }

                    uint hostSum = NetChecksum.Compute(hostCm.State, amHost: true, hostRng.Draws);
                    uint guestSum = NetChecksum.Compute(guestCm.State, amHost: false, guestRng.Draws);
                    Assert.AreEqual(hostRng.Draws, guestRng.Draws, $"RNG draw count diverged on match {m} step {steps}");
                    Assert.AreEqual(hostSum, guestSum, $"NetChecksum diverged on match {m} step {steps}");
                }

                Assert.AreEqual(hostCm.IsMatchActive, guestCm.IsMatchActive, $"Active state mismatch at end of match {m}");
                if (!hostCm.IsMatchActive)
                {
                    if (hostCm.State.Outcome == BattleOutcome.PlayerVictory)
                        Assert.AreEqual(BattleOutcome.OpponentVictory, guestCm.State.Outcome);
                    else if (hostCm.State.Outcome == BattleOutcome.OpponentVictory)
                        Assert.AreEqual(BattleOutcome.PlayerVictory, guestCm.State.Outcome);
                    else
                        Assert.AreEqual(hostCm.State.Outcome, guestCm.State.Outcome);
                }
            }
        }

        [Test]
        public void MisSeededCopy_DivergesInNetChecksum()
        {
            GuildSO magma = _guilds.Find(g => g.GuildId == "MAGMA");
            GuildSO aqua = _guilds.Find(g => g.GuildId == "AQUA");
            CombatPathSO balanced = _pathConfig.GetPath(CombatPathType.Balanced);
            TerrainSO terrain = _terrains[0];

            var rngA = new CountingRandom(1001);
            var rngB = new CountingRandom(9999);

            var cmA = new CombatManager();
            var cmB = new CombatManager();

            cmA.StartMatch(new MatchSetup(_combatConfig, terrain, _spellDatabase, magma, balanced, aqua, balanced,
                startingCombatant: CombatantId.Player, customRandom: rngA, pacingMode: CombatPacingMode.TurnBased));
            cmB.StartMatch(new MatchSetup(_combatConfig, terrain, _spellDatabase, aqua, balanced, magma, balanced,
                startingCombatant: CombatantId.Opponent, customRandom: rngB, pacingMode: CombatPacingMode.TurnBased));

            Assert.IsTrue(_spellDatabase.TryGetSpell("FIREBALL", out SpellSO fireball));
            Assert.IsTrue(_spellDatabase.TryGetSpell("BLIZZARD", out SpellSO blizzard));

            // Cast RNG-sensitive spells (crits/status chance) with differing seeds until divergence is observed
            bool diverged = false;
            for (int i = 0; i < 6 && cmA.IsMatchActive && cmB.IsMatchActive; i++)
            {
                SpellSO sp = (i & 1) == 0 ? fireball : blizzard;
                CombatantId aActor = (i & 1) == 0 ? CombatantId.Player : CombatantId.Opponent;
                CombatantId bActor = (i & 1) == 0 ? CombatantId.Opponent : CombatantId.Player;
                cmA.TryExecuteAction(aActor, sp);
                cmB.TryExecuteAction(bActor, sp);
                if (NetChecksum.Compute(cmA.State, true, rngA.Draws) != NetChecksum.Compute(cmB.State, false, rngB.Draws))
                {
                    diverged = true;
                    break;
                }
            }

            Assert.IsTrue(diverged, "Deliberately mis-seeded match should diverge in NetChecksum.");
        }

        private static void DrainDeferredCallbacks(ref Action pendingCallback)
        {
            int guard = 0;
            while (pendingCallback != null && guard++ < 8)
            {
                Action cb = pendingCallback;
                pendingCallback = null;
                cb();
            }
        }
    }
}
