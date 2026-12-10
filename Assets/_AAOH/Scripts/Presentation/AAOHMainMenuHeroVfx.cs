using AAOH.Data;
using UnityEngine;

namespace AAOH.Presentation
{
    /// <summary>
    /// Animates per-Guild elemental staff & aura particle effects cleanly around the static
    /// Main Menu Hero Wizard SpriteRenderer (never wobbling or stretching the character sprite).
    /// Supports all 5 canonical guilds: Aqua, Magma, Plasma, HolyTrinity, and Gambit.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AAOHMainMenuHeroVfx : MonoBehaviour
    {
        [SerializeField] private Material additiveDotMat = null;
        [SerializeField] private Material shardMat = null;
        [SerializeField] private Material streakMat = null;
        [SerializeField] private Material mistMat = null;
        [SerializeField] private Light staffGlowLight = null;

        private ParticleSystem _staffCorePs;
        private ParticleSystem _staffSparksPs;
        private ParticleSystem _secondaryPs;
        private float _baseLightIntensity = 1.6f;
        private float _pulseSpeed = 3.0f;
        private float _pulseAmp = 0.35f;
        private GuildType _currentGuild = GuildType.Aqua;
        private bool _hasAppliedOnce;

        private void Awake()
        {
            EnsureSystemsExist();
            if (!_hasAppliedOnce)
            {
                ApplyGuildVfx(_currentGuild);
            }
        }

        private void Update()
        {
            if (staffGlowLight != null && Application.isPlaying)
            {
                float n = Mathf.Sin(Time.time * _pulseSpeed) * 0.65f + Mathf.Sin(Time.time * _pulseSpeed * 2.3f) * 0.35f;
                staffGlowLight.intensity = Mathf.Max(0.2f, _baseLightIntensity + n * _pulseAmp);
            }
        }

        public void ApplyGuildVfx(GuildType guild)
        {
            if (_hasAppliedOnce && _currentGuild == guild)
            {
                return;
            }

            _currentGuild = guild;
            _hasAppliedOnce = true;
            EnsureSystemsExist();

            switch (guild)
            {
                case GuildType.Magma:
                    ConfigureMagma();
                    break;
                case GuildType.Plasma:
                    ConfigurePlasma();
                    break;
                case GuildType.HolyTrinity:
                    ConfigureHoly();
                    break;
                case GuildType.Gambit:
                    ConfigureGambit();
                    break;
                case GuildType.Aqua:
                default:
                    ConfigureAqua();
                    break;
            }
        }

        private void EnsureSystemsExist()
        {
            if (_staffCorePs == null)
            {
                _staffCorePs = CreateEmitter("StaffCoreVfx", additiveDotMat);
            }
            if (_staffSparksPs == null)
            {
                _staffSparksPs = CreateEmitter("StaffSparksVfx", shardMat != null ? shardMat : additiveDotMat);
            }
            if (_secondaryPs == null)
            {
                _secondaryPs = CreateEmitter("HeroSecondaryVfx", mistMat != null ? mistMat : additiveDotMat);
            }
        }

        private ParticleSystem CreateEmitter(string childName, Material mat)
        {
            Transform existing = transform.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName, typeof(ParticleSystem));
            if (existing == null)
            {
                go.transform.SetParent(transform, false);
            }

            var ps = go.GetComponent<ParticleSystem>();
            if (ps == null) ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 96;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            if (mat != null)
            {
                rend.sharedMaterial = mat;
            }
            rend.sortingOrder = 6;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            return ps;
        }

        private void ConfigureMagma()
        {
            // Blaze rising from staff orb (right side of Magma sprite) + embers on casting palm (left side)
            SetupPs(_staffCorePs, additiveDotMat,
                new Vector3(0.51f, 1.38f, -0.05f),
                new Color(1.0f, 0.72f, 0.16f, 0.96f), new Color(1.0f, 0.24f, 0.04f, 0.90f),
                rate: 38f, lifeMin: 0.30f, lifeMax: 0.62f, speedMin: 0.28f, speedMax: 0.72f,
                sizeMin: 0.08f, sizeMax: 0.19f, radius: 0.08f, gravity: -0.35f, vel: new Vector3(0f, 0.42f, 0f),
                stretchBillboard: false);

            SetupPs(_staffSparksPs, streakMat != null ? streakMat : shardMat,
                new Vector3(0.51f, 1.42f, -0.06f),
                new Color(1.0f, 0.92f, 0.48f, 1f), new Color(1.0f, 0.36f, 0.08f, 0.95f),
                rate: 24f, lifeMin: 0.35f, lifeMax: 0.85f, speedMin: 0.35f, speedMax: 0.95f,
                sizeMin: 0.03f, sizeMax: 0.075f, radius: 0.10f, gravity: -0.22f, vel: new Vector3(0f, 0.55f, 0f),
                stretchBillboard: true);

            SetupPs(_secondaryPs, additiveDotMat,
                new Vector3(-0.46f, 0.68f, -0.05f),
                new Color(1.0f, 0.64f, 0.12f, 0.92f), new Color(0.98f, 0.22f, 0.05f, 0.85f),
                rate: 20f, lifeMin: 0.28f, lifeMax: 0.58f, speedMin: 0.18f, speedMax: 0.45f,
                sizeMin: 0.05f, sizeMax: 0.12f, radius: 0.07f, gravity: -0.25f, vel: new Vector3(-0.08f, 0.34f, 0f),
                stretchBillboard: false);

            SetStaffLight(new Vector3(0.51f, 1.40f, -0.22f), new Color(1.0f, 0.52f, 0.16f, 1f), 2.1f, 4.2f, 0.55f);
        }

        private void ConfigureAqua()
        {
            // Shimmering arcane frost vortex around trident orb (left side) + mist curl at right palm
            SetupPs(_staffCorePs, additiveDotMat,
                new Vector3(-0.37f, 1.46f, -0.05f),
                new Color(0.45f, 0.94f, 1.0f, 0.92f), new Color(0.14f, 0.62f, 1.0f, 0.85f),
                rate: 30f, lifeMin: 0.45f, lifeMax: 0.90f, speedMin: 0.12f, speedMax: 0.36f,
                sizeMin: 0.06f, sizeMax: 0.15f, radius: 0.11f, gravity: 0.04f, vel: new Vector3(0f, 0.12f, 0f),
                stretchBillboard: false);

            SetupPs(_staffSparksPs, shardMat != null ? shardMat : additiveDotMat,
                new Vector3(-0.37f, 1.48f, -0.06f),
                new Color(0.86f, 0.98f, 1.0f, 1f), new Color(0.28f, 0.80f, 1.0f, 0.95f),
                rate: 22f, lifeMin: 0.45f, lifeMax: 0.95f, speedMin: 0.22f, speedMax: 0.55f,
                sizeMin: 0.035f, sizeMax: 0.085f, radius: 0.12f, gravity: 0.08f, vel: Vector3.zero,
                stretchBillboard: false);

            SetupPs(_secondaryPs, mistMat != null ? mistMat : additiveDotMat,
                new Vector3(0.36f, 0.86f, -0.05f),
                new Color(0.34f, 0.86f, 1.0f, 0.65f), new Color(0.12f, 0.48f, 0.88f, 0.45f),
                rate: 16f, lifeMin: 0.55f, lifeMax: 1.05f, speedMin: 0.10f, speedMax: 0.28f,
                sizeMin: 0.08f, sizeMax: 0.18f, radius: 0.08f, gravity: 0.02f, vel: new Vector3(0.05f, 0.16f, 0f),
                stretchBillboard: false);

            SetStaffLight(new Vector3(-0.37f, 1.46f, -0.22f), new Color(0.34f, 0.84f, 1.0f, 1f), 1.8f, 3.0f, 0.32f);
        }

        private void ConfigurePlasma()
        {
            // Crackling high-energy cyan & violet lightning arcs around stormcaller coil (right side)
            SetupPs(_staffCorePs, additiveDotMat,
                new Vector3(0.44f, 1.38f, -0.05f),
                new Color(0.45f, 0.94f, 1.0f, 0.95f), new Color(0.66f, 0.42f, 1.0f, 0.92f),
                rate: 32f, lifeMin: 0.18f, lifeMax: 0.40f, speedMin: 0.25f, speedMax: 0.68f,
                sizeMin: 0.06f, sizeMax: 0.14f, radius: 0.10f, gravity: 0f, vel: Vector3.zero,
                stretchBillboard: false);

            SetupPs(_staffSparksPs, streakMat != null ? streakMat : shardMat,
                new Vector3(0.44f, 1.38f, -0.06f),
                new Color(0.84f, 0.98f, 1.0f, 1f), new Color(0.72f, 0.44f, 1.0f, 1f),
                rate: 30f, lifeMin: 0.12f, lifeMax: 0.28f, speedMin: 0.85f, speedMax: 1.75f,
                sizeMin: 0.03f, sizeMax: 0.07f, radius: 0.08f, gravity: 0f, vel: Vector3.zero,
                stretchBillboard: true);

            SetupPs(_secondaryPs, additiveDotMat,
                new Vector3(0.02f, 1.02f, -0.05f),
                new Color(0.40f, 0.88f, 1.0f, 0.72f), new Color(0.58f, 0.34f, 1.0f, 0.64f),
                rate: 16f, lifeMin: 0.22f, lifeMax: 0.45f, speedMin: 0.15f, speedMax: 0.42f,
                sizeMin: 0.04f, sizeMax: 0.09f, radius: 0.26f, gravity: 0f, vel: new Vector3(0f, 0.14f, 0f),
                stretchBillboard: false);

            SetStaffLight(new Vector3(0.44f, 1.38f, -0.22f), new Color(0.55f, 0.78f, 1.0f, 1f), 2.0f, 7.5f, 0.65f);
        }

        private void ConfigureHoly()
        {
            // Ascending golden rays & celestial halo shimmer around chalice (left) and mitre halo (top)
            SetupPs(_staffCorePs, additiveDotMat,
                new Vector3(-0.44f, 1.20f, -0.05f),
                new Color(1.0f, 0.94f, 0.62f, 0.94f), new Color(0.98f, 0.76f, 0.26f, 0.88f),
                rate: 28f, lifeMin: 0.50f, lifeMax: 1.05f, speedMin: 0.14f, speedMax: 0.38f,
                sizeMin: 0.06f, sizeMax: 0.15f, radius: 0.10f, gravity: -0.10f, vel: new Vector3(0f, 0.24f, 0f),
                stretchBillboard: false);

            SetupPs(_staffSparksPs, shardMat != null ? shardMat : additiveDotMat,
                new Vector3(0.02f, 1.54f, -0.06f),
                new Color(1.0f, 0.97f, 0.76f, 1f), new Color(0.48f, 0.94f, 0.62f, 0.90f),
                rate: 22f, lifeMin: 0.55f, lifeMax: 1.15f, speedMin: 0.12f, speedMax: 0.32f,
                sizeMin: 0.035f, sizeMax: 0.08f, radius: 0.22f, gravity: -0.06f, vel: new Vector3(0f, 0.18f, 0f),
                stretchBillboard: false);

            SetupPs(_secondaryPs, additiveDotMat,
                new Vector3(-0.44f, 1.20f, -0.06f),
                new Color(1.0f, 0.96f, 0.72f, 0.78f), new Color(0.64f, 0.96f, 0.68f, 0.68f),
                rate: 14f, lifeMin: 0.45f, lifeMax: 0.90f, speedMin: 0.10f, speedMax: 0.26f,
                sizeMin: 0.07f, sizeMax: 0.16f, radius: 0.08f, gravity: -0.08f, vel: new Vector3(0f, 0.22f, 0f),
                stretchBillboard: false);

            SetStaffLight(new Vector3(-0.22f, 1.38f, -0.22f), new Color(1.0f, 0.88f, 0.52f, 1f), 1.9f, 2.2f, 0.28f);
        }

        private void ConfigureGambit()
        {
            // Spectral violet-crimson shadow flames & trickster embers around crescent moon & card (right side)
            SetupPs(_staffCorePs, additiveDotMat,
                new Vector3(0.45f, 1.36f, -0.05f),
                new Color(1.0f, 0.32f, 0.58f, 0.94f), new Color(0.64f, 0.20f, 0.92f, 0.88f),
                rate: 30f, lifeMin: 0.40f, lifeMax: 0.85f, speedMin: 0.16f, speedMax: 0.45f,
                sizeMin: 0.06f, sizeMax: 0.15f, radius: 0.11f, gravity: -0.14f, vel: new Vector3(0.06f, 0.26f, 0f),
                stretchBillboard: false);

            SetupPs(_staffSparksPs, shardMat != null ? shardMat : additiveDotMat,
                new Vector3(0.48f, 1.38f, -0.06f),
                new Color(1.0f, 0.54f, 0.74f, 1f), new Color(0.76f, 0.30f, 1.0f, 0.95f),
                rate: 22f, lifeMin: 0.40f, lifeMax: 0.85f, speedMin: 0.25f, speedMax: 0.65f,
                sizeMin: 0.03f, sizeMax: 0.075f, radius: 0.12f, gravity: -0.10f, vel: Vector3.zero,
                stretchBillboard: false);

            SetupPs(_secondaryPs, mistMat != null ? mistMat : additiveDotMat,
                new Vector3(-0.08f, 0.68f, -0.05f),
                new Color(0.56f, 0.16f, 0.72f, 0.65f), new Color(0.92f, 0.22f, 0.46f, 0.50f),
                rate: 16f, lifeMin: 0.55f, lifeMax: 1.05f, speedMin: 0.12f, speedMax: 0.32f,
                sizeMin: 0.08f, sizeMax: 0.18f, radius: 0.24f, gravity: -0.05f, vel: new Vector3(0f, 0.16f, 0f),
                stretchBillboard: false);

            SetStaffLight(new Vector3(0.45f, 1.36f, -0.22f), new Color(0.96f, 0.32f, 0.68f, 1f), 1.85f, 4.0f, 0.38f);
        }

        private void SetStaffLight(Vector3 localPos, Color color, float intensity, float pulseSpeed, float pulseAmp)
        {
            _baseLightIntensity = intensity;
            _pulseSpeed = pulseSpeed;
            _pulseAmp = pulseAmp;
            if (staffGlowLight != null)
            {
                staffGlowLight.transform.localPosition = localPos;
                staffGlowLight.color = color;
                staffGlowLight.intensity = intensity;
            }
        }

        private static void SetupPs(
            ParticleSystem ps,
            Material mat,
            Vector3 localPos,
            Color colA,
            Color colB,
            float rate,
            float lifeMin,
            float lifeMax,
            float speedMin,
            float speedMax,
            float sizeMin,
            float sizeMax,
            float radius,
            float gravity,
            Vector3 vel,
            bool stretchBillboard)
        {
            if (ps == null) return;
            ps.transform.localPosition = localPos;

            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = new ParticleSystem.MinMaxGradient(colA, colB);
            main.gravityModifier = gravity;

            var em = ps.emission;
            em.rateOverTime = rate;

            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = radius;

            var vo = ps.velocityOverLifetime;
            vo.enabled = vel.sqrMagnitude > 0.0001f;
            vo.space = ParticleSystemSimulationSpace.Local;
            vo.x = vel.x;
            vo.y = vel.y;
            vo.z = vel.z;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            var curve = new AnimationCurve(
                new Keyframe(0f, 0.55f),
                new Keyframe(0.35f, 1.0f),
                new Keyframe(1f, 0.05f));
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, curve);

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            if (mat != null)
            {
                rend.sharedMaterial = mat;
            }
            rend.renderMode = stretchBillboard ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (stretchBillboard)
            {
                rend.lengthScale = 2.4f;
                rend.velocityScale = 0.08f;
            }

            if (Application.isPlaying)
            {
                ps.Clear(true);
                ps.Play(true);
            }
        }
    }
}
