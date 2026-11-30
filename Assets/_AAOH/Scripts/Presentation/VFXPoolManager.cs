using System.Collections.Generic;
using AAOH.Core;
using AAOH.Data;
using UnityEngine;

namespace AAOH.Presentation
{
    /// <summary>
    /// Object-pooled VFX manager subscribed to Phase 2 CombatManager events.
    /// Reuses pre-warmed VFX instances across casts, impacts, heals, and status applications
    /// with zero per-frame coroutine allocations.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VFXPoolManager : MonoBehaviour
    {
        [Header("Anchor References")]
        [SerializeField] private Transform playerAnchor = null;
        [SerializeField] private Transform opponentAnchor = null;
        [SerializeField] private Vector3 anchorHeightOffset = new Vector3(0f, 0.85f, 0f);

        [Header("Prewarm & Pool Settings")]
        [SerializeField] private SpellDatabaseSO spellDatabaseToPrewarm = null;
        [Min(1)] [SerializeField] private int prewarmCountPerPrefab = 2;
        [Min(0.1f)] [SerializeField] private float projectileFlightSeconds = 0.40f;
        [Min(0.2f)] [SerializeField] private float defaultVfxDurationSeconds = 1.25f;

        [Header("Fallback VFX Prefabs (Optional)")]
        [SerializeField] private GameObject defaultCastVfxPrefab = null;
        [SerializeField] private GameObject standardImpactVfxPrefab = null;
        [SerializeField] private GameObject criticalImpactVfxPrefab = null;
        [SerializeField] private GameObject shieldBlockVfxPrefab = null;
        [SerializeField] private GameObject healVfxPrefab = null;
        [SerializeField] private GameObject defaultStatusVfxPrefab = null;

        private readonly Dictionary<GameObject, Queue<GameObject>> _pools = new Dictionary<GameObject, Queue<GameObject>>();
        private readonly Dictionary<GameObject, Renderer[]> _cachedRenderers = new Dictionary<GameObject, Renderer[]>();
        private readonly List<ActiveVfxInstance> _active = new List<ActiveVfxInstance>(16);
        private CombatManager _combatManager;
        private MaterialPropertyBlock _mpb;

        private static readonly int BaseColorShaderId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorShaderId = Shader.PropertyToID("_Color");

        private struct ActiveVfxInstance
        {
            public GameObject PrefabKey;
            public GameObject Instance;
            public Vector3 StartPos;
            public Vector3 EndPos;
            public float Elapsed;
            public float FlightDuration;
            public float TotalDuration;
            public bool IsMoving;
        }

        public int ActiveVfxCount => _active.Count;
        public bool IsBound => _combatManager != null;

        private void Awake()
        {
            PrewarmDefaults();
        }

        private void OnDestroy()
        {
            UnbindCombatManager();
        }

        private void Update()
        {
            if (_active.Count == 0)
            {
                return;
            }

            float dt = Time.deltaTime;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                ActiveVfxInstance entry = _active[i];
                entry.Elapsed += dt;

                if (entry.Instance != null && entry.IsMoving)
                {
                    float t = Mathf.Clamp01(entry.Elapsed / Mathf.Max(0.05f, entry.FlightDuration));
                    Vector3 pos = Vector3.Lerp(entry.StartPos, entry.EndPos, t);
                    pos.y += Mathf.Sin(t * Mathf.PI) * 0.25f;
                    entry.Instance.transform.position = pos;
                }

                if (entry.Elapsed >= entry.TotalDuration)
                {
                    ReturnToPool(entry.PrefabKey, entry.Instance);
                    _active.RemoveAt(i);
                }
                else
                {
                    _active[i] = entry;
                }
            }
        }

        public void SetAnchors(Transform player, Transform opponent)
        {
            playerAnchor = player;
            opponentAnchor = opponent;
        }

        public void BindCombatManager(CombatManager combatManager)
        {
            UnbindCombatManager();
            _combatManager = combatManager;

            if (_combatManager == null)
            {
                return;
            }

            _combatManager.OnBattleStarted += HandleBattleStarted;
            _combatManager.OnSpellCast += HandleSpellCast;
            _combatManager.OnDamageDealt += HandleDamageDealt;
            _combatManager.OnHealApplied += HandleHealApplied;
            _combatManager.OnStatusApplied += HandleStatusApplied;
            _combatManager.OnStatusTicked += HandleStatusTicked;
        }

        public void UnbindCombatManager()
        {
            if (_combatManager == null)
            {
                return;
            }

            _combatManager.OnBattleStarted -= HandleBattleStarted;
            _combatManager.OnSpellCast -= HandleSpellCast;
            _combatManager.OnDamageDealt -= HandleDamageDealt;
            _combatManager.OnHealApplied -= HandleHealApplied;
            _combatManager.OnStatusApplied -= HandleStatusApplied;
            _combatManager.OnStatusTicked -= HandleStatusTicked;
            _combatManager = null;
        }

        public void PrewarmDefaults()
        {
            PrewarmPrefab(defaultCastVfxPrefab, prewarmCountPerPrefab);
            PrewarmPrefab(standardImpactVfxPrefab, prewarmCountPerPrefab);
            PrewarmPrefab(criticalImpactVfxPrefab, prewarmCountPerPrefab);
            PrewarmPrefab(shieldBlockVfxPrefab, prewarmCountPerPrefab);
            PrewarmPrefab(healVfxPrefab, prewarmCountPerPrefab);
            PrewarmPrefab(defaultStatusVfxPrefab, prewarmCountPerPrefab);

            if (spellDatabaseToPrewarm != null)
            {
                PrewarmFromDatabase(spellDatabaseToPrewarm, prewarmCountPerPrefab);
            }
        }

        public void PrewarmFromDatabase(SpellDatabaseSO database, int countPerPrefab = 2)
        {
            if (database == null)
            {
                return;
            }

            IReadOnlyList<SpellSO> spells = database.Spells;
            for (int i = 0; i < spells.Count; i++)
            {
                SpellSO spell = spells[i];
                if (spell != null && spell.VfxPrefab != null)
                {
                    PrewarmPrefab(spell.VfxPrefab, countPerPrefab);
                }
            }
        }

        public void PrewarmPrefab(GameObject prefab, int count)
        {
            if (prefab == null || count <= 0)
            {
                return;
            }

            if (!_pools.TryGetValue(prefab, out Queue<GameObject> queue))
            {
                queue = new Queue<GameObject>(count);
                _pools[prefab] = queue;
            }

            while (queue.Count < count)
            {
                GameObject instance = Instantiate(prefab, transform);
                instance.SetActive(false);
                _cachedRenderers[instance] = instance.GetComponentsInChildren<Renderer>(true);
                queue.Enqueue(instance);
            }
        }

        public GameObject SpawnOneShot(GameObject prefab, Vector3 worldPosition, float durationSeconds = -1f, Color? tintColor = null)
        {
            if (prefab == null)
            {
                return null;
            }

            GameObject instance = RentInstance(prefab, worldPosition);
            if (instance == null)
            {
                return null;
            }

            ApplyTint(instance, tintColor);
            float duration = durationSeconds > 0f ? durationSeconds : defaultVfxDurationSeconds;
            _active.Add(new ActiveVfxInstance
            {
                PrefabKey = prefab,
                Instance = instance,
                StartPos = worldPosition,
                EndPos = worldPosition,
                Elapsed = 0f,
                FlightDuration = 0f,
                TotalDuration = duration,
                IsMoving = false
            });

            return instance;
        }

        public GameObject SpawnTravelingVfx(
            GameObject prefab,
            Vector3 startWorldPos,
            Vector3 endWorldPos,
            float flightSeconds = -1f,
            float totalSeconds = -1f,
            Color? tintColor = null)
        {
            if (prefab == null)
            {
                return null;
            }

            GameObject instance = RentInstance(prefab, startWorldPos);
            if (instance == null)
            {
                return null;
            }

            ApplyTint(instance, tintColor);
            float flight = flightSeconds > 0f ? flightSeconds : projectileFlightSeconds;
            float total = totalSeconds > 0f ? totalSeconds : Mathf.Max(flight + 0.35f, defaultVfxDurationSeconds);

            _active.Add(new ActiveVfxInstance
            {
                PrefabKey = prefab,
                Instance = instance,
                StartPos = startWorldPos,
                EndPos = endWorldPos,
                Elapsed = 0f,
                FlightDuration = flight,
                TotalDuration = total,
                IsMoving = true
            });

            return instance;
        }

        public void ReturnAllActive()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                ReturnToPool(_active[i].PrefabKey, _active[i].Instance);
            }
            _active.Clear();
        }

        public int GetAvailableCount(GameObject prefab)
        {
            if (prefab != null && _pools.TryGetValue(prefab, out Queue<GameObject> queue))
            {
                return queue.Count;
            }
            return 0;
        }

        private void HandleBattleStarted(BattleStartedEvent evt)
        {
            ReturnAllActive();
        }

        private void HandleSpellCast(SpellCastEvent evt)
        {
            bool hasCustomPrefab = evt.ResolvedSpell != null && evt.ResolvedSpell.VfxPrefab != null;
            GameObject prefab = hasCustomPrefab
                ? evt.ResolvedSpell.VfxPrefab
                : defaultCastVfxPrefab;

            if (prefab == null)
            {
                return;
            }

            Vector3 startPos = GetAnchorPosition(evt.Caster);
            Vector3 endPos = GetAnchorPosition(evt.Target);
            if (evt.DidMiss)
            {
                // Offset missed projectile slightly past target
                endPos += new Vector3(0.45f, 0.25f, 0f);
            }

            Color? tint = (!hasCustomPrefab && evt.ResolvedSpell != null)
                ? (Color?)evt.ResolvedSpell.AccentColor
                : null;
            SpawnTravelingVfx(prefab, startPos, endPos, tintColor: tint);
        }

        private void HandleDamageDealt(DamageDealtEvent evt)
        {
            Vector3 pos = GetAnchorPosition(evt.Defender);

            if (evt.ShieldAbsorbed > 0)
            {
                GameObject shieldPrefab = shieldBlockVfxPrefab != null ? shieldBlockVfxPrefab : standardImpactVfxPrefab;
                if (shieldPrefab != null)
                {
                    Color? shieldTint = shieldBlockVfxPrefab == null ? (Color?)new Color(1f, 0.58f, 0.18f, 1f) : null;
                    SpawnOneShot(shieldPrefab, pos, tintColor: shieldTint);
                }
            }

            if (evt.DamageAmount <= 0)
            {
                return;
            }

            GameObject prefab = evt.IsCritical && criticalImpactVfxPrefab != null
                ? criticalImpactVfxPrefab
                : standardImpactVfxPrefab;

            if (prefab != null)
            {
                Color? tint = evt.SourceSpell != null ? (Color?)evt.SourceSpell.AccentColor : null;
                SpawnOneShot(prefab, pos, tintColor: tint);
            }
        }

        private void HandleHealApplied(HealAppliedEvent evt)
        {
            if (evt.HealAmount > 0 && healVfxPrefab != null)
            {
                SpawnOneShot(healVfxPrefab, GetAnchorPosition(evt.Target), tintColor: new Color(0.28f, 0.92f, 0.52f, 1f));
            }
        }

        private void HandleStatusApplied(StatusAppliedEvent evt)
        {
            bool hasCustom = evt.StatusEffect != null && evt.StatusEffect.VfxPrefab != null;
            GameObject prefab = hasCustom
                ? evt.StatusEffect.VfxPrefab
                : defaultStatusVfxPrefab;

            if (prefab != null)
            {
                Color? tint = (!hasCustom && evt.StatusEffect != null) ? (Color?)evt.StatusEffect.BadgeColor : null;
                SpawnOneShot(prefab, GetAnchorPosition(evt.Target), tintColor: tint);
            }
        }

        private void HandleStatusTicked(StatusTickedEvent evt)
        {
            if (evt.DamageDealt <= 0 && evt.HealAmount <= 0)
            {
                return;
            }

            bool hasCustom = evt.StatusEffect != null && evt.StatusEffect.VfxPrefab != null;
            GameObject prefab = hasCustom
                ? evt.StatusEffect.VfxPrefab
                : defaultStatusVfxPrefab;

            if (prefab != null)
            {
                Color? tint = (!hasCustom && evt.StatusEffect != null) ? (Color?)evt.StatusEffect.BadgeColor : null;
                SpawnOneShot(prefab, GetAnchorPosition(evt.Target), 0.7f, tint);
            }
        }

        private Vector3 GetAnchorPosition(CombatantId combatant)
        {
            if (combatant == CombatantId.Player)
            {
                return (playerAnchor != null ? playerAnchor.position : transform.position + Vector3.back * 1.2f) + anchorHeightOffset;
            }

            return (opponentAnchor != null ? opponentAnchor.position : transform.position + Vector3.forward * 1.2f) + anchorHeightOffset;
        }

        private GameObject RentInstance(GameObject prefab, Vector3 worldPos)
        {
            if (!_pools.TryGetValue(prefab, out Queue<GameObject> queue))
            {
                queue = new Queue<GameObject>(4);
                _pools[prefab] = queue;
            }

            GameObject instance = null;
            while (queue.Count > 0 && instance == null)
            {
                instance = queue.Dequeue();
            }

            if (instance == null)
            {
                instance = Instantiate(prefab, worldPos, Quaternion.identity, transform);
                _cachedRenderers[instance] = instance.GetComponentsInChildren<Renderer>(true);
            }
            else
            {
                instance.transform.SetPositionAndRotation(worldPos, Quaternion.identity);
                instance.SetActive(true);
            }

            return instance;
        }

        private void ApplyTint(GameObject instance, Color? tintColor)
        {
            if (instance == null)
            {
                return;
            }

            if (!_cachedRenderers.TryGetValue(instance, out Renderer[] renderers))
            {
                renderers = instance.GetComponentsInChildren<Renderer>(true);
                _cachedRenderers[instance] = renderers;
            }

            if (renderers == null || renderers.Length == 0)
            {
                return;
            }

            if (tintColor.HasValue)
            {
                if (_mpb == null)
                {
                    _mpb = new MaterialPropertyBlock();
                }

                _mpb.Clear();
                _mpb.SetColor(BaseColorShaderId, tintColor.Value);
                _mpb.SetColor(ColorShaderId, tintColor.Value);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null)
                    {
                        renderers[i].SetPropertyBlock(_mpb);
                    }
                }
            }
            else
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null)
                    {
                        renderers[i].SetPropertyBlock(null);
                    }
                }
            }
        }

        private void ReturnToPool(GameObject prefabKey, GameObject instance)
        {
            if (instance == null)
            {
                return;
            }

            instance.SetActive(false);
            if (prefabKey != null && _pools.TryGetValue(prefabKey, out Queue<GameObject> queue))
            {
                queue.Enqueue(instance);
            }
        }
    }
}
