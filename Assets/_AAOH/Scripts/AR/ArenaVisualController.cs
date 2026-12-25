using System;
using System.Collections.Generic;
using AAOH.AR.Targeting;
using AAOH.Core;
using AAOH.Data;
using UnityEngine;

namespace AAOH.AR
{
    /// <summary>
    /// Spawns the selected TerrainSO visual inside the AR/Tabletop arena and plays
    /// pooled spell VFX projectiles between Player and Opponent anchors on Phase 2 combat events.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArenaVisualController : MonoBehaviour
    {
        private static readonly int BaseColorShaderId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorShaderId = Shader.PropertyToID("_Color");

        [Header("Arena Anchors")]
        [SerializeField] private Transform terrainMountPoint = null;
        [SerializeField] private Transform playerAnchor = null;
        [SerializeField] private Transform opponentAnchor = null;
        [SerializeField] private OpponentHitbox opponentHitbox = null;

        [Header("Fallback Graybox Surface (Used When Terrain Prefab Is Null)")]
        [SerializeField] private Renderer fallbackSurfaceRenderer = null;

        [Header("Elemental Projectile VFX Prefabs")]
        [SerializeField] private GameObject fireVfxPrefab = null;
        [SerializeField] private GameObject waterIceVfxPrefab = null;
        [SerializeField] private GameObject electricWindVfxPrefab = null;
        [SerializeField] private GameObject holyVfxPrefab = null;
        [SerializeField] private GameObject darkGambitVfxPrefab = null;

        [Header("Spell VFX Flight & Pooling")]
        [SerializeField] private GameObject defaultFallbackProjectilePrefab = null;
        [Min(0.1f)] [SerializeField] private float projectileTravelSeconds = 0.74f;
        [Min(0.2f)] [SerializeField] private float impactLingerSeconds = 0.65f;
        [Min(0f)] [SerializeField] private float anchorArcHeightMeters = 0.35f;

        private readonly Dictionary<GameObject, Queue<GameObject>> _vfxPool = new Dictionary<GameObject, Queue<GameObject>>();
        private readonly Dictionary<GameObject, ParticleSystem[]> _cachedParticles = new Dictionary<GameObject, ParticleSystem[]>();
        private readonly Dictionary<GameObject, TrailRenderer[]> _cachedTrails = new Dictionary<GameObject, TrailRenderer[]>();
        private readonly List<ActiveProjectileVfx> _activeVfx = new List<ActiveProjectileVfx>(8);

        private MaterialPropertyBlock _surfacePropBlock;
        private Material _defaultSurfaceMaterial;
        private CombatManager _combatManager;
        private TerrainSO _currentTerrain;
        private GameObject _spawnedTerrainInstance;
        private SpriteOpponentStandInSource _opponentStandInSource;
        private GuildType? _currentOpponentGuildType;
        private Vector3 _basePlayerAnchorLocalPos;
        private Vector3 _baseOpponentAnchorLocalPos;
        private bool _capturedBaseAnchors;
        private bool _isArPassthroughStage;
        private bool _capturedSceneLighting;
        private Color _baseAmbientSky;
        private Color _baseAmbientEquator;
        private Color _baseAmbientGround;

        private struct ActiveProjectileVfx
        {
            public GameObject PrefabKey;
            public GameObject Instance;
            public Vector3 StartWorldPos;
            public Vector3 EndWorldPos;
            public float Elapsed;
            public float TravelDuration;
            public float TotalLifetime;
            public bool TriggeredImpact;
            public CombatantId TargetId;
        }

        public TerrainSO CurrentTerrain => _currentTerrain;
        public GuildType? CurrentOpponentGuildType => _currentOpponentGuildType;
        public Transform PlayerAnchor => playerAnchor;
        public Transform OpponentAnchor => opponentAnchor;
        public bool IsArPassthroughStage => _isArPassthroughStage;
        public float ProjectileTravelSeconds => projectileTravelSeconds;
        public bool DeferTurnBasedSpellVfxToSequencer { get; set; }
        public event Action<CombatantId, SpellSO, bool> OnSpellVisualPlayed;
        private SpellFlightGraphic _flights;
        public bool IsProjectileTraveling => _flights != null && _flights.Traveling;
        public float ContactDuration { get; private set; }
        public Func<bool> ReduceFlashing { get; set; }
        public event Action<DamageDealtEvent> OnDamageArrived;
        public bool DeferDamageUntilContact(DamageDealtEvent damage) =>
            _flights != null && !damage.IsSelfDamage && _flights.DeferDamage(damage);

        public void CancelFlights()
        {
            ContactDuration = 0;
            if (_flights != null) _flights.ClearFlights();
        }

        private void OnDisable() => CancelFlights();

        private void LateUpdate()
        {
            if (_flights != null && _flights.HasFlights)
                _flights.Tick(ResolveAnchorPosition(CombatantId.Opponent),
                    Mathf.Min(Time.deltaTime, .05f * Time.timeScale));
        }

        private void NotifyOpponentContact()
        {
            if (opponentHitbox != null)
                opponentHitbox.NotifyHit(opponentHitbox.GetWorldBounds().center, Vector3.back, "ARENA_VFX");
        }

        private void Awake()
        {
            CaptureBaseAnchorPositions();
            CaptureBaseSceneLighting();
            _surfacePropBlock = new MaterialPropertyBlock();
        }

        private void OnDestroy()
        {
            if (_flights != null) Destroy(_flights.gameObject);
            UnbindCombatManager();
            ClearSpawnedTerrain();
            RestoreBaseSceneLighting();
        }

        private void Update()
        {
            if (_activeVfx.Count == 0)
            {
                return;
            }

            float dt = Time.deltaTime;
            for (int i = _activeVfx.Count - 1; i >= 0; i--)
            {
                ActiveProjectileVfx item = _activeVfx[i];
                item.Elapsed += dt;

                if (item.Instance != null)
                {
                    float travelT = Mathf.Clamp01(item.Elapsed / Mathf.Max(0.05f, item.TravelDuration));
                    Vector3 pos = Vector3.Lerp(item.StartWorldPos, item.EndWorldPos, travelT);
                    pos.y += Mathf.Sin(travelT * Mathf.PI) * anchorArcHeightMeters;
                    item.Instance.transform.position = pos;

                    if (!item.TriggeredImpact && travelT >= 1f)
                    {
                        item.TriggeredImpact = true;
                        if (item.TargetId == CombatantId.Opponent && opponentHitbox != null)
                        {
                            opponentHitbox.NotifyHit(item.EndWorldPos, Vector3.back, "ARENA_VFX");
                        }
                    }
                }

                if (item.Elapsed >= item.TotalLifetime)
                {
                    ReturnVfxToPool(item.PrefabKey, item.Instance);
                    _activeVfx.RemoveAt(i);
                }
                else
                {
                    _activeVfx[i] = item;
                }
            }
        }

        public void BindCombatManager(CombatManager combatManager)
        {
            UnbindCombatManager();
            _combatManager = combatManager;

            if (_combatManager != null)
            {
                _combatManager.OnBattleStarted += HandleBattleStarted;
                _combatManager.OnSpellCast += HandleSpellCast;
            }
        }

        public void UnbindCombatManager()
        {
            if (_combatManager == null)
            {
                return;
            }

            _combatManager.OnBattleStarted -= HandleBattleStarted;
            _combatManager.OnSpellCast -= HandleSpellCast;
            _combatManager = null;
        }

        /// <summary>
        /// Toggles between full 3D tabletop stage visuals (Normal mode) and transparent Pokemon GO-style
        /// AR passthrough (hides opaque floor disc/pillars and near player rune, keeps opponent rune ring).
        /// </summary>
        /// <summary>
        /// Updates AR passthrough state while keeping the full sculpted 3D arena, runes,
        /// and opponent visuals active so the entire dueling stadium renders cleanly over
        /// the live camera feed in AR Mode as well as in Normal Mode.
        /// </summary>
        public void SetArPassthroughStageVisuals(bool arPassthrough)
        {
            _isArPassthroughStage = arPassthrough;

            if (terrainMountPoint != null && !terrainMountPoint.gameObject.activeSelf)
            {
                terrainMountPoint.gameObject.SetActive(true);
            }

            if (fallbackSurfaceRenderer != null)
            {
                fallbackSurfaceRenderer.enabled = _spawnedTerrainInstance == null;
            }

            if (playerAnchor != null)
            {
                Transform playerRune = playerAnchor.Find("PlayerArcaneRune");
                if (playerRune != null && !playerRune.gameObject.activeSelf)
                {
                    playerRune.gameObject.SetActive(true);
                }
            }

            if (opponentAnchor != null)
            {
                Transform opponentRune = opponentAnchor.Find("OpponentArcaneRune");
                if (opponentRune != null && !opponentRune.gameObject.activeSelf)
                {
                    opponentRune.gameObject.SetActive(true);
                }
            }

            if (_spawnedTerrainInstance != null)
            {
                Transform skyDome = _spawnedTerrainInstance.transform.Find("NormalModeBackdropDome");
                if (skyDome != null)
                {
                    bool showSky = !arPassthrough;
                    if (skyDome.gameObject.activeSelf != showSky)
                    {
                        skyDome.gameObject.SetActive(showSky);
                    }
                }
            }

            ApplySceneLightingForTerrain(arPassthrough ? null : _currentTerrain);
        }

        public void ApplyTerrain(TerrainSO terrain)
        {
            if (_currentTerrain == terrain && (_spawnedTerrainInstance != null || terrain == null))
            {
                SetArPassthroughStageVisuals(_isArPassthroughStage);
                return;
            }

            _currentTerrain = terrain;
            ClearSpawnedTerrain();

            if (terrain == null)
            {
                if (fallbackSurfaceRenderer != null)
                {
                    fallbackSurfaceRenderer.enabled = true;
                    if (_defaultSurfaceMaterial != null)
                    {
                        fallbackSurfaceRenderer.sharedMaterial = _defaultSurfaceMaterial;
                    }
                }
                TintFallbackSurface(Color.gray);
                SetArPassthroughStageVisuals(_isArPassthroughStage);
                return;
            }

            if (terrain.ArenaVisualPrefab != null)
            {
                Transform mount = terrainMountPoint != null ? terrainMountPoint : transform;
                _spawnedTerrainInstance = Instantiate(terrain.ArenaVisualPrefab, mount, false);
                if (fallbackSurfaceRenderer != null)
                {
                    fallbackSurfaceRenderer.enabled = false;
                }
            }
            else
            {
                if (fallbackSurfaceRenderer != null)
                {
                    fallbackSurfaceRenderer.enabled = true;
                    if (_defaultSurfaceMaterial == null)
                    {
                        _defaultSurfaceMaterial = fallbackSurfaceRenderer.sharedMaterial;
                    }

                    if (terrain.GroundMaterial != null)
                    {
                        fallbackSurfaceRenderer.sharedMaterial = terrain.GroundMaterial;
                    }
                    else if (_defaultSurfaceMaterial != null)
                    {
                        fallbackSurfaceRenderer.sharedMaterial = _defaultSurfaceMaterial;
                    }
                }

                TintFallbackSurface(terrain.GroundMaterial != null ? Color.white : terrain.AmbientColor);
            }

            SetArPassthroughStageVisuals(_isArPassthroughStage);
        }

        public void ApplyPathOffsets(CombatPathSO playerPath, CombatPathSO opponentPath)
        {
            CaptureBaseAnchorPositions();

            if (playerAnchor != null && playerPath != null)
            {
                Vector3 pos = _basePlayerAnchorLocalPos;
                pos.z += playerPath.ArenaAnchorDepthOffset;
                playerAnchor.localPosition = pos;
            }

            if (opponentAnchor != null && opponentPath != null)
            {
                Vector3 pos = _baseOpponentAnchorLocalPos;
                pos.z -= opponentPath.ArenaAnchorDepthOffset;
                opponentAnchor.localPosition = pos;
            }

            if (opponentHitbox != null && opponentAnchor != null)
            {
                opponentHitbox.transform.position = opponentAnchor.position;
            }
        }

        public void PlaySpellVisual(CombatantId caster, CombatantId target, SpellSO spell,
            bool didMiss = false, bool blocked = false, bool critical = false)
        {
            ContactDuration = 0;
            if (Application.isPlaying && spell != null && isActiveAndEnabled)
            {
                if (_flights == null)
                {
                    Shader shader = Resources.Load<Shader>("AAOH/SpellFlight");
                    if (shader != null && shader.isSupported)
                    {
                        _flights = SpellFlightGraphic.Create(shader);
                        _flights.OpponentContact += NotifyOpponentContact;
                        _flights.DamageArrived += damage => OnDamageArrived?.Invoke(damage);
                    }
                }
                if (_flights != null)
                {
                    ContactDuration = _flights.Launch(spell, caster, didMiss, Mathf.Max(.1f, projectileTravelSeconds),
                        blocked, critical, ReduceFlashing?.Invoke() == true);
                    OnSpellVisualPlayed?.Invoke(caster, spell, didMiss);
                    return;
                }
            }

            if (caster == CombatantId.Opponent && target == CombatantId.Opponent)
            {
                return;
            }

            GameObject prefab = ResolveProjectilePrefab(spell);

            if (prefab == null)
            {
                return;
            }

            Vector3 startPos = ResolveAnchorPosition(caster);
            Vector3 endPos = target == CombatantId.Player
                ? ResolveIncomingPlayerSceneTarget(didMiss)
                : ResolveAnchorPosition(target);

            GameObject instance = RentVfx(prefab, startPos);
            if (instance == null)
            {
                return;
            }

            float lifetime = target == CombatantId.Player
                ? projectileTravelSeconds + 0.15f
                : projectileTravelSeconds + impactLingerSeconds;

            _activeVfx.Add(new ActiveProjectileVfx
            {
                PrefabKey = prefab,
                Instance = instance,
                StartWorldPos = startPos,
                EndWorldPos = endPos,
                Elapsed = 0f,
                TravelDuration = projectileTravelSeconds,
                TotalLifetime = lifetime,
                TriggeredImpact = false,
                TargetId = target
            });

            OnSpellVisualPlayed?.Invoke(caster, spell, didMiss);
        }

        public GameObject ResolveProjectilePrefab(SpellSO spell)
        {
            if (spell != null && spell.VfxPrefab != null)
            {
                return spell.VfxPrefab;
            }

            if (spell != null)
            {
                switch (spell.ResolveVisualFamily())
                {
                    case ElementalVisualFamily.Fire:
                        if (fireVfxPrefab != null) return fireVfxPrefab;
                        break;
                    case ElementalVisualFamily.WaterIce:
                        if (waterIceVfxPrefab != null) return waterIceVfxPrefab;
                        break;
                    case ElementalVisualFamily.ElectricWind:
                        if (electricWindVfxPrefab != null) return electricWindVfxPrefab;
                        break;
                    case ElementalVisualFamily.Holy:
                        if (holyVfxPrefab != null) return holyVfxPrefab;
                        break;
                    case ElementalVisualFamily.DarkGambit:
                        if (darkGambitVfxPrefab != null) return darkGambitVfxPrefab;
                        break;
                }
            }

            return defaultFallbackProjectilePrefab;
        }

        private void HandleBattleStarted(BattleStartedEvent evt)
        {
            CancelFlights();
            ApplyTerrain(evt.Terrain);
            ApplyPathOffsets(evt.PlayerPath, evt.OpponentPath);
            ApplyOpponentGuild(evt.OpponentGuild);
        }

        public void ApplyOpponentGuild(GuildSO opponentGuild, bool updateGlobalSync = true)
        {
            if (opponentGuild == null)
            {
                ApplyOpponentGuild((GuildType?)null, updateGlobalSync);
                return;
            }

            if (updateGlobalSync)
            {
                GuildColorThemes.SetCurrentOpponentGuild(opponentGuild);
            }

            ApplyOpponentGuild(GuildColorThemes.IsDefinedGuildType(opponentGuild.GuildType)
                ? (GuildType?)opponentGuild.GuildType
                : (!string.IsNullOrWhiteSpace(opponentGuild.GuildId) && GuildColorThemes.TryParseGuildType(opponentGuild.GuildId, out GuildType parsed)
                    ? (GuildType?)parsed
                    : opponentGuild.GuildType),
                updateGlobalSync: false);
        }

        public void ApplyOpponentGuild(GuildType? opponentGuildType, bool updateGlobalSync = true)
        {
            _currentOpponentGuildType = opponentGuildType;
            if (updateGlobalSync)
            {
                GuildColorThemes.SetCurrentOpponentGuild(opponentGuildType);
            }

            SpriteOpponentStandInSource standIn = ResolveOpponentStandInSource();
            if (standIn != null)
            {
                if (opponentGuildType.HasValue)
                {
                    standIn.ApplyGuildTheme(opponentGuildType.Value);
                }
                else
                {
                    standIn.ClearGuildTheme();
                }
            }
        }

        private SpriteOpponentStandInSource ResolveOpponentStandInSource()
        {
            if (_opponentStandInSource != null)
            {
                return _opponentStandInSource;
            }

            if (opponentHitbox != null)
            {
                _opponentStandInSource = opponentHitbox.GetComponent<SpriteOpponentStandInSource>();
            }

            if (_opponentStandInSource == null && opponentAnchor != null)
            {
                _opponentStandInSource = opponentAnchor.GetComponentInChildren<SpriteOpponentStandInSource>(true);
            }

            return _opponentStandInSource;
        }

        private void HandleSpellCast(SpellCastEvent evt)
        {
            if (DeferTurnBasedSpellVfxToSequencer &&
                _combatManager != null &&
                _combatManager.PacingMode == CombatPacingMode.TurnBased)
            {
                return;
            }

            PlaySpellVisual(evt.Caster, evt.Target, evt.ResolvedSpell, evt.DidMiss, critical: evt.WasCritical);
        }

        private Vector3 ResolveIncomingPlayerSceneTarget(bool didMiss)
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 targetPos = cam.transform.position + cam.transform.forward * 0.55f - cam.transform.up * 0.14f;
                if (didMiss)
                {
                    targetPos += cam.transform.right * 0.36f + cam.transform.up * 0.14f;
                }
                return targetPos;
            }

            Vector3 fallback = ResolveAnchorPosition(CombatantId.Player);
            return didMiss ? fallback + new Vector3(0.45f, 0.25f, 0f) : fallback;
        }

        private Vector3 ResolveAnchorPosition(CombatantId id)
        {
            if (id == CombatantId.Opponent)
            {
                if (opponentHitbox != null)
                {
                    return opponentHitbox.GetWorldBounds().center;
                }

                if (opponentAnchor != null)
                {
                    return opponentAnchor.position + Vector3.up * 0.85f;
                }

                return transform.position + transform.forward * 1.2f + Vector3.up * 0.85f;
            }

            if (playerAnchor != null)
            {
                return playerAnchor.position + Vector3.up * 0.85f;
            }

            return transform.position - transform.forward * 1.2f + Vector3.up * 0.85f;
        }

        private GameObject RentVfx(GameObject prefab, Vector3 worldPos)
        {
            if (!_vfxPool.TryGetValue(prefab, out Queue<GameObject> queue))
            {
                queue = new Queue<GameObject>(4);
                _vfxPool[prefab] = queue;
            }

            GameObject instance = null;
            while (queue.Count > 0 && instance == null)
            {
                instance = queue.Dequeue();
            }

            if (instance == null)
            {
                instance = Instantiate(prefab, worldPos, Quaternion.identity, transform);
                _cachedParticles[instance] = instance.GetComponentsInChildren<ParticleSystem>(true);
                _cachedTrails[instance] = instance.GetComponentsInChildren<TrailRenderer>(true);
            }
            else
            {
                instance.transform.position = worldPos;
                instance.SetActive(true);
            }

            if (_cachedTrails.TryGetValue(instance, out TrailRenderer[] trails) && trails != null)
            {
                for (int i = 0; i < trails.Length; i++)
                {
                    if (trails[i] != null) trails[i].Clear();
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

            return instance;
        }

        private void ReturnVfxToPool(GameObject prefabKey, GameObject instance)
        {
            if (instance == null)
            {
                return;
            }

            instance.SetActive(false);
            if (prefabKey != null && _vfxPool.TryGetValue(prefabKey, out Queue<GameObject> queue))
            {
                queue.Enqueue(instance);
            }
        }

        private void CaptureBaseAnchorPositions()
        {
            if (_capturedBaseAnchors || (playerAnchor == null && opponentAnchor == null))
            {
                return;
            }

            if (playerAnchor != null)
            {
                _basePlayerAnchorLocalPos = playerAnchor.localPosition;
            }

            if (opponentAnchor != null)
            {
                _baseOpponentAnchorLocalPos = opponentAnchor.localPosition;
            }

            _capturedBaseAnchors = true;
        }

        private void CaptureBaseSceneLighting()
        {
            if (_capturedSceneLighting)
            {
                return;
            }

            _baseAmbientSky = RenderSettings.ambientSkyColor;
            _baseAmbientEquator = RenderSettings.ambientEquatorColor;
            _baseAmbientGround = RenderSettings.ambientGroundColor;
            _capturedSceneLighting = true;
        }

        private void RestoreBaseSceneLighting()
        {
            if (!_capturedSceneLighting)
            {
                return;
            }

            RenderSettings.ambientSkyColor = _baseAmbientSky;
            RenderSettings.ambientEquatorColor = _baseAmbientEquator;
            RenderSettings.ambientGroundColor = _baseAmbientGround;
        }

        private void ApplySceneLightingForTerrain(TerrainSO terrain)
        {
            CaptureBaseSceneLighting();
            if (terrain == null)
            {
                RestoreBaseSceneLighting();
                return;
            }

            Color accent = terrain.AmbientColor;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(_baseAmbientSky, accent, 0.36f);
            RenderSettings.ambientEquatorColor = Color.Lerp(_baseAmbientEquator, accent, 0.30f);
            RenderSettings.ambientGroundColor = Color.Lerp(_baseAmbientGround, accent * 0.45f, 0.35f);
        }

        private void ClearSpawnedTerrain()
        {
            if (_spawnedTerrainInstance != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_spawnedTerrainInstance);
                }
                else
                {
                    DestroyImmediate(_spawnedTerrainInstance);
                }
                _spawnedTerrainInstance = null;
            }
        }

        private void TintFallbackSurface(Color color)
        {
            if (fallbackSurfaceRenderer == null)
            {
                return;
            }

            if (_surfacePropBlock == null)
            {
                _surfacePropBlock = new MaterialPropertyBlock();
            }

            fallbackSurfaceRenderer.GetPropertyBlock(_surfacePropBlock);
            _surfacePropBlock.SetColor(BaseColorShaderId, color);
            _surfacePropBlock.SetColor(LegacyColorShaderId, color);
            fallbackSurfaceRenderer.SetPropertyBlock(_surfacePropBlock);
        }
    }
}
