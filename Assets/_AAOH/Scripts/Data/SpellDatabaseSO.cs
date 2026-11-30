using System;
using System.Collections.Generic;
using UnityEngine;

namespace AAOH.Data
{
    /// <summary>
    /// Immutable catalog of all SpellSO definitions in the project.
    /// Provides read-only lookup and query helpers without mutating asset state.
    /// </summary>
    [CreateAssetMenu(fileName = "SpellDatabase", menuName = "AAOH/Data/Spell Database", order = 3)]
    public sealed class SpellDatabaseSO : ScriptableObject
    {
        [SerializeField] private List<SpellSO> spells = new List<SpellSO>();

        [NonSerialized] private Dictionary<string, SpellSO> _spellsById;
        [NonSerialized] private int _cachedCount = -1;

        public IReadOnlyList<SpellSO> Spells => spells;

        private void OnEnable()
        {
            InvalidateIndex();
        }

        private void OnValidate()
        {
            InvalidateIndex();
        }

        private void InvalidateIndex()
        {
            _spellsById = null;
            _cachedCount = -1;
        }

        private void EnsureIndex()
        {
            int count = spells != null ? spells.Count : 0;
            if (_spellsById != null && _cachedCount == count)
            {
                return;
            }

            _spellsById = new Dictionary<string, SpellSO>(StringComparer.OrdinalIgnoreCase);
            _cachedCount = count;

            if (spells == null)
            {
                return;
            }

            for (int i = 0; i < spells.Count; i++)
            {
                SpellSO spell = spells[i];
                if (spell != null && !string.IsNullOrWhiteSpace(spell.SpellId))
                {
                    _spellsById[spell.SpellId.Trim()] = spell;
                }
            }
        }

        /// <summary>
        /// Looks up a spell by its SpellId (case-insensitive).
        /// </summary>
        public bool TryGetSpell(string spellId, out SpellSO spell)
        {
            if (string.IsNullOrWhiteSpace(spellId))
            {
                spell = null;
                return false;
            }

            EnsureIndex();
            return _spellsById.TryGetValue(spellId.Trim(), out spell);
        }

        /// <summary>
        /// Returns the matching spell or null if not registered.
        /// </summary>
        public SpellSO GetSpellById(string spellId)
        {
            return TryGetSpell(spellId, out SpellSO spell) ? spell : null;
        }

        /// <summary>
        /// Returns all spells matching a guild's primary guild tag or elemental affinity.
        /// </summary>
        public List<SpellSO> GetSpellsForGuild(GuildSO guild)
        {
            var results = new List<SpellSO>();
            if (spells == null || guild == null)
            {
                return results;
            }

            for (int i = 0; i < spells.Count; i++)
            {
                SpellSO spell = spells[i];
                if (spell == null)
                {
                    continue;
                }

                if (spell.GuildAffinity == guild.GuildType || guild.HasSpellAffinity(spell))
                {
                    results.Add(spell);
                }
            }

            return results;
        }

        /// <summary>
        /// Returns all spells carrying the specified elemental affinity.
        /// </summary>
        public List<SpellSO> GetSpellsByElement(CombatElement element)
        {
            var results = new List<SpellSO>();
            if (spells == null)
            {
                return results;
            }

            for (int i = 0; i < spells.Count; i++)
            {
                SpellSO spell = spells[i];
                if (spell != null && spell.HasElement(element))
                {
                    results.Add(spell);
                }
            }

            return results;
        }

        /// <summary>
        /// Returns all non-fallback spells eligible to be drawn by Gambit's Bluff ability.
        /// </summary>
        public List<SpellSO> GetBluffEligibleSpells()
        {
            var pool = new List<SpellSO>();
            if (spells == null)
            {
                return pool;
            }

            for (int i = 0; i < spells.Count; i++)
            {
                SpellSO spell = spells[i];
                if (spell != null && spell.IsBluffEligible && !spell.IsFallbackSpell)
                {
                    pool.Add(spell);
                }
            }

            return pool;
        }

        /// <summary>
        /// Creates a non-persisted transient database for headless tests without mutating project assets.
        /// </summary>
        public static SpellDatabaseSO CreateTransient(IEnumerable<SpellSO> initialSpells)
        {
            var instance = CreateInstance<SpellDatabaseSO>();
            if (initialSpells != null)
            {
                instance.spells.AddRange(initialSpells);
            }
            instance.InvalidateIndex();
            return instance;
        }
    }
}
