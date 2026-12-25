#if UNITY_EDITOR
using System.Collections;
using AAOH.AR;
using AAOH.Core;
using AAOH.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace AAOH.Tests.PlayMode
{
    public sealed class SpellFlightTests
    {
        [UnityTest]
        public IEnumerator Roster_BothDirections_UsesOneMeshAndClearsAfterContact()
        {
            var root = new GameObject("Flight test", typeof(ArenaVisualController));
            var arena = root.GetComponent<ArenaVisualController>();
            float scale = Time.timeScale;
            float capture = Time.captureDeltaTime;
            try
            {
                Time.timeScale = 1;
                Time.captureDeltaTime = .05f;
                yield return null;
                int spells = 0;
                SpellFlightGraphic graphic = null;
                foreach (string guid in AssetDatabase.FindAssets("t:SpellSO", new[] { "Assets/_AAOH/DataAssets/Spells" }))
                {
                    var spell = AssetDatabase.LoadAssetAtPath<SpellSO>(AssetDatabase.GUIDToAssetPath(guid));
                    spells++;
                    foreach (var caster in new[] { CombatantId.Player, CombatantId.Opponent })
                    {
                        var target = caster == CombatantId.Player ? CombatantId.Opponent : CombatantId.Player;
                        arena.PlaySpellVisual(caster, target, spell);
                        yield return null;
                        Assert.IsTrue(arena.IsProjectileTraveling, spell.SpellId);
                        if (graphic == null) graphic = Object.FindAnyObjectByType<SpellFlightGraphic>();
                        Assert.IsNotNull(graphic);
                        Assert.IsFalse(ShaderUtil.ShaderHasError(graphic.material.shader));
                        Canvas.ForceUpdateCanvases();
                        Mesh mesh = graphic.canvasRenderer.GetMesh();
                        Assert.Greater(mesh.vertexCount, 12, spell.SpellId);
                        Assert.Less(mesh.vertexCount, 768, spell.SpellId);
                        arena.CancelFlights();
                    }
                }
                Assert.AreEqual(30, spells);

                var bolt = AssetDatabase.LoadAssetAtPath<SpellSO>("Assets/_AAOH/DataAssets/Spells/Spell_LIGHTNING.asset");
                arena.PlaySpellVisual(CombatantId.Player, CombatantId.Opponent, bolt);
                arena.PlaySpellVisual(CombatantId.Opponent, CombatantId.Player, bolt);
                var hit = new DamageDealtEvent(1, CombatantId.Player, CombatantId.Opponent, bolt, 50, false, 1f, 950, 1000, false, 0);
                int impacts = 0;
                arena.OnDamageArrived += _ => impacts++;
                Assert.IsTrue(arena.DeferDamageUntilContact(hit));
                Assert.IsFalse(arena.DeferDamageUntilContact(hit));
                Assert.That(arena.ProjectileTravelSeconds, Is.InRange(.70f, .85f));
                for (int i=0; i<13; i++) yield return null;
                Assert.Zero(impacts);
                Assert.IsTrue(arena.IsProjectileTraveling);
                for (int i=0; i<5; i++) yield return null;
                Assert.AreEqual(1, impacts);
                Assert.IsFalse(arena.IsProjectileTraveling);
                Canvas.ForceUpdateCanvases();
                Assert.Greater(graphic.canvasRenderer.GetMesh().vertexCount, 32, "Both impacts must outlive the flight.");
                for (int i=0; i<40; i++) yield return null;
                Assert.AreEqual(1, impacts);
                Canvas.ForceUpdateCanvases();
                Mesh cleared = graphic.canvasRenderer.GetMesh();
                Assert.IsTrue(cleared == null || cleared.vertexCount == 0);
                arena.PlaySpellVisual(CombatantId.Player, CombatantId.Opponent, bolt, true);
                Assert.IsFalse(arena.DeferDamageUntilContact(hit));
                Assert.Zero(arena.ContactDuration, "Misses must not create a contact animation.");
                for (int i=0; i<17; i++) yield return null;
                Assert.IsFalse(arena.IsProjectileTraveling);
                Assert.AreEqual(1, impacts);
                arena.PlaySpellVisual(CombatantId.Player, CombatantId.Opponent, bolt, blocked: true);
                Assert.Greater(arena.ContactDuration, 0);
                arena.CancelFlights();
                Assert.IsFalse(arena.IsProjectileTraveling);
            }
            finally
            {
                Time.timeScale = scale;
                Time.captureDeltaTime = capture;
                Object.Destroy(root);
            }
        }
    }
}
#endif
