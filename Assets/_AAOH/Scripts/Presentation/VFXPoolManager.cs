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

        [Header("Elemental VFX Prefabs (Zero-GC Pooled)")]
        [SerializeField] private GameObject fireVfxPrefab = null;
        [SerializeField] private GameObject waterIceVfxPrefab = null;
        [SerializeField] private GameObject electricWindVfxPrefab = null;
        [SerializeField] private GameObject holyVfxPrefab = null;
        [SerializeField] private GameObject darkGambitVfxPrefab = null;

        [Header("Fallback VFX Prefabs (Optional)")]
        [SerializeField] private GameObject defaultCastVfxPrefab = null;
        [SerializeField] private GameObject standardImpactVfxPrefab = null;
        [SerializeField] private GameObject criticalImpactVfxPrefab = null;
        [SerializeField] private GameObject shieldBlockVfxPrefab = null;
        [SerializeField] private GameObject healVfxPrefab = null;
        [SerializeField] private GameObject defaultStatusVfxPrefab = null;

        private readonly Dictionary<GameObject, Queue<GameObject>> _pools = new Dictionary<GameObject, Queue<GameObject>>();
        private readonly Dictionary<GameObject, Renderer[]> _cachedRenderers = new Dictionary<GameObject, Renderer[]>();
        private readonly Dictionary<GameObject, ParticleSystem[]> _cachedParticles = new Dictionary<GameObject, ParticleSystem[]>();
        private readonly Dictionary<GameObject, TrailRenderer[]> _cachedTrails = new Dictionary<GameObject, TrailRenderer[]>();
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
        public bool DeferTurnBasedVfxToDirector { get; set; }
        // When an arena owns travel it also schedules direct real-time impacts.
        public System.Func<DamageDealtEvent, bool> DeferImpactToArena { get; set; }

        private bool ShouldDeferTurnBasedVfx()
        {
            return DeferTurnBasedVfxToDirector &&
                   _combatManager != null &&
                   _combatManager.PacingMode == CombatPacingMode.TurnBased;
        }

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
            PrewarmPrefab(fireVfxPrefab, prewarmCountPerPrefab);
            PrewarmPrefab(waterIceVfxPrefab, prewarmCountPerPrefab);
            PrewarmPrefab(electricWindVfxPrefab, prewarmCountPerPrefab);
            PrewarmPrefab(holyVfxPrefab, prewarmCountPerPrefab);
            PrewarmPrefab(darkGambitVfxPrefab, prewarmCountPerPrefab);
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
                CacheInstanceComponents(instance);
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

        public GameObject ResolveCastVfxPrefab(SpellSO spell, out bool usesElementalOrCustomPrefab)
        {
            if (spell != null && spell.VfxPrefab != null)
            {
                usesElementalOrCustomPrefab = true;
                return spell.VfxPrefab;
            }

            GameObject elemental = ResolveElementalVfxPrefab(spell);
            if (elemental != null)
            {
                usesElementalOrCustomPrefab = true;
                return elemental;
            }

            usesElementalOrCustomPrefab = false;
            return defaultCastVfxPrefab;
        }

        private GameObject ResolveElementalVfxPrefab(SpellSO spell)
        {
            if (spell == null)
            {
                return null;
            }

            switch (spell.ResolveVisualFamily())
            {
                case ElementalVisualFamily.Fire:
                    return fireVfxPrefab;
                case ElementalVisualFamily.WaterIce:
                    return waterIceVfxPrefab;
                case ElementalVisualFamily.ElectricWind:
                    return electricWindVfxPrefab;
                case ElementalVisualFamily.Holy:
                    return holyVfxPrefab;
                case ElementalVisualFamily.DarkGambit:
                    return darkGambitVfxPrefab;
                default:
                    return null;
            }
        }

        private void HandleSpellCast(SpellCastEvent evt)
        {
            if (ShouldDeferTurnBasedVfx() || DeferImpactToArena != null)
            {
                return;
            }

            PlayCastVisual(evt.Caster, evt.Target, evt.ResolvedSpell, evt.DidMiss);
        }

        public void PlayCastVisual(CombatantId caster, CombatantId target, SpellSO resolvedSpell, bool didMiss)
        {
            // Opponent self-casts (e.g. Bluff) should never leave a projectile orb floating over the Wizard model
            if (caster == CombatantId.Opponent && target == CombatantId.Opponent)
            {
                return;
            }

            GameObject prefab = ResolveCastVfxPrefab(resolvedSpell, out bool hasElementalOrCustomPrefab);

            if (prefab == null)
            {
                return;
            }

            Vector3 startPos = GetAnchorPosition(caster);
            Vector3 endPos = ResolveCastTargetPosition(target, didMiss);

            Color? tint = (!hasElementalOrCustomPrefab && resolvedSpell != null)
                ? (Color?)resolvedSpell.AccentColor
                : null;
            float totalDur = target == CombatantId.Player
                ? projectileFlightSeconds + 0.15f
                : -1f;
            SpawnTravelingVfx(prefab, startPos, endPos, totalSeconds: totalDur, tintColor: tint);
        }

        private Vector3 ResolveCastTargetPosition(CombatantId target, bool didMiss)
        {
            if (target == CombatantId.Player)
            {
                Camera cam = Camera.main;
                if (cam != null)
                {
                    Vector3 sceneTarget = cam.transform.position + cam.transform.forward * 0.55f - cam.transform.up * 0.14f;
                    if (didMiss)
                    {
                        sceneTarget += cam.transform.right * 0.36f + cam.transform.up * 0.14f;
                    }
                    return sceneTarget;
                }
            }

            Vector3 endPos = GetAnchorPosition(target);
            if (didMiss)
            {
                endPos += new Vector3(0.45f, 0.25f, 0f);
            }
            return endPos;
        }

        private void HandleDamageDealt(DamageDealtEvent evt)
        {
            if (ShouldDeferTurnBasedVfx())
            {
                return;
            }

            if (DeferImpactToArena?.Invoke(evt) != true)
                PlayDeferredDamageImpact(evt.Defender, evt.SourceSpell, evt.DamageAmount, evt.ShieldAbsorbed, evt.IsCritical);
        }

        public void PlayDeferredDamageImpact(CombatantId defender, SpellSO sourceSpell, int damageAmount, int shieldAbsorbed, bool isCritical)
        {
            // When the Opponent hits the Player, show only the thrown projectile towards the player view
            if (defender == CombatantId.Player)
            {
                return;
            }

            Vector3 pos = GetAnchorPosition(defender);

            if (shieldAbsorbed > 0)
            {
                GameObject shieldPrefab = shieldBlockVfxPrefab != null ? shieldBlockVfxPrefab : standardImpactVfxPrefab;
                if (shieldPrefab != null)
                {
                    Color? shieldTint = shieldBlockVfxPrefab == null ? (Color?)new Color(1f, 0.58f, 0.18f, 1f) : null;
                    SpawnOneShot(shieldPrefab, pos, tintColor: shieldTint);
                }
            }

            if (damageAmount <= 0)
            {
                return;
            }

            GameObject prefab = isCritical && criticalImpactVfxPrefab != null
                ? criticalImpactVfxPrefab
                : standardImpactVfxPrefab;

            if (prefab != null)
            {
                Color? tint = sourceSpell != null ? (Color?)sourceSpell.AccentColor : null;
                SpawnOneShot(prefab, pos, tintColor: tint);
            }
        }

        private void HandleHealApplied(HealAppliedEvent evt)
        {
            if (ShouldDeferTurnBasedVfx())
            {
                return;
            }

            PlayDeferredHealVfx(evt.Target, evt.HealAmount);
        }

        public void PlayDeferredHealVfx(CombatantId target, int healAmount)
        {
            if (healAmount > 0 && healVfxPrefab != null)
            {
                SpawnOneShot(healVfxPrefab, GetAnchorPosition(target), tintColor: new Color(0.28f, 0.92f, 0.52f, 1f));
            }
        }

        private void HandleStatusApplied(StatusAppliedEvent evt)
        {
            if (ShouldDeferTurnBasedVfx())
            {
                return;
            }

            // Do not display status pulse orbs over the Opponent Wizard during the Wizard's own turn
            if (evt.Target == CombatantId.Opponent &&
                _combatManager?.State != null &&
                _combatManager.State.ActiveCombatantId == CombatantId.Opponent)
            {
                return;
            }

            PlayDeferredStatusVfx(evt.Target, evt.StatusEffect, isTick: false);
        }

        private void HandleStatusTicked(StatusTickedEvent evt)
        {
            if (ShouldDeferTurnBasedVfx())
            {
                return;
            }

            if (evt.DamageDealt <= 0 && evt.HealAmount <= 0)
            {
                return;
            }

            PlayDeferredStatusVfx(evt.Target, evt.StatusEffect, isTick: true);
        }

        public void PlayDeferredStatusVfx(CombatantId target, StatusEffectSO statusEffect, bool isTick = false)
        {
            bool hasCustom = statusEffect != null && statusEffect.VfxPrefab != null;
            GameObject prefab = hasCustom
                ? statusEffect.VfxPrefab
                : defaultStatusVfxPrefab;

            if (prefab != null)
            {
                Color? tint = (!hasCustom && statusEffect != null) ? (Color?)statusEffect.BadgeColor : null;
                SpawnOneShot(prefab, GetAnchorPosition(target), isTick ? 0.7f : defaultVfxDurationSeconds, tint);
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
                CacheInstanceComponents(instance);
            }
            else
            {
                instance.transform.SetPositionAndRotation(worldPos, Quaternion.identity);
                instance.SetActive(true);
            }

            RestartPooledEffects(instance);
            return instance;
        }

        private void CacheInstanceComponents(GameObject instance)
        {
            if (instance == null)
            {
                return;
            }

            _cachedRenderers[instance] = instance.GetComponentsInChildren<Renderer>(true);
            _cachedParticles[instance] = instance.GetComponentsInChildren<ParticleSystem>(true);
            _cachedTrails[instance] = instance.GetComponentsInChildren<TrailRenderer>(true);
        }

        private void RestartPooledEffects(GameObject instance)
        {
            if (instance == null)
            {
                return;
            }

            if (_cachedTrails.TryGetValue(instance, out TrailRenderer[] trails) && trails != null)
            {
                for (int i = 0; i < trails.Length; i++)
                {
                    if (trails[i] != null)
                    {
                        trails[i].Clear();
                    }
                }
            }

            if (_cachedParticles.TryGetValue(instance, out ParticleSystem[] particles) && particles != null)
            {
                for (int i = 0; i < particles.Length; i++)
                {
                    if (particles[i] != null)
                    {
                        particles[i].Clear(true);
                        particles[i].Play(true);
                    }
                }
            }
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
