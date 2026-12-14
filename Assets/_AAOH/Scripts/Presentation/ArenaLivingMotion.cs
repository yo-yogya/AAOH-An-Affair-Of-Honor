using System;
using UnityEngine;

namespace AAOH.Presentation
{
    /// <summary>
    /// Zero-allocation runtime animator giving sculpted 3D AAOH arenas living royal presence:
    /// counter-rotating gimbal rings, levitating crystals/chunks, swaying lanterns, pulsing rim
    /// point-lights, and dynamic crackling lightning arcs between pylon conductors.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArenaLivingMotion : MonoBehaviour
    {
        [Serializable]
        public struct SpinElement
        {
            public Transform target;
            public Vector3 localAxis;
            public float degreesPerSecond;
        }

        [Serializable]
        public struct BobElement
        {
            public Transform target;
            public Vector3 baseLocalPosition;
            public float amplitudeMeters;
            public float frequencyHz;
            public float phaseOffset;
            public float spinYDegreesPerSecond;
        }

        [Serializable]
        public struct SwingElement
        {
            public Transform target;
            public Vector3 localAxis;
            public float maxAngleDegrees;
            public float frequencyHz;
            public float phaseOffset;
            public Quaternion baseLocalRotation;
        }

        [Serializable]
        public struct PulseLightElement
        {
            public Light target;
            public float baseIntensity;
            public float pulseAmplitude;
            public float frequencyHz;
            public float phaseOffset;
        }

        [Serializable]
        public struct LightningBoltSpec
        {
            public LineRenderer line;
            public Transform startPoint;
            public Transform endPoint;
            public float jagAmplitudeMeters;
            public float retargetIntervalSeconds;
            public float widthMeters;
        }

        [Serializable]
        public struct OrbitElement
        {
            public Transform target;
            public Vector3 orbitCenter;
            public float radiusMeters;
            public float heightAmplitude;
            public float degreesPerSecond;
            public float bobFrequencyHz;
            public float initialAngleDeg;
            public float tiltXDeg;
            public float tiltZDeg;
            public float selfSpinDegPerSec;
        }

        [Serializable]
        public struct PulseScaleElement
        {
            public Transform target;
            public Vector3 baseScale;
            public Vector3 pulseAxisGain;
            public float frequencyHz;
            public float phaseOffset;
        }

        [SerializeField] private SpinElement[] spinners = Array.Empty<SpinElement>();
        [SerializeField] private BobElement[] bobbers = Array.Empty<BobElement>();
        [SerializeField] private SwingElement[] swingers = Array.Empty<SwingElement>();
        [SerializeField] private PulseLightElement[] pulseLights = Array.Empty<PulseLightElement>();
        [SerializeField] private LightningBoltSpec[] lightningBolts = Array.Empty<LightningBoltSpec>();
        [SerializeField] private OrbitElement[] orbiters = Array.Empty<OrbitElement>();
        [SerializeField] private PulseScaleElement[] scalePulsers = Array.Empty<PulseScaleElement>();

        private const int BoltSegmentCount = 22;
        private Vector3[][] _boltPoints;
        private float[] _boltTimers;
        private bool _initialized;

        public void Configure(
            SpinElement[] spinElements,
            BobElement[] bobElements,
            SwingElement[] swingElements,
            PulseLightElement[] lightElements,
            LightningBoltSpec[] boltElements,
            OrbitElement[] orbitElements = null,
            PulseScaleElement[] scalePulseElements = null)
        {
            spinners = spinElements ?? Array.Empty<SpinElement>();
            bobbers = bobElements ?? Array.Empty<BobElement>();
            swingers = swingElements ?? Array.Empty<SwingElement>();
            pulseLights = lightElements ?? Array.Empty<PulseLightElement>();
            lightningBolts = boltElements ?? Array.Empty<LightningBoltSpec>();
            orbiters = orbitElements ?? Array.Empty<OrbitElement>();
            scalePulsers = scalePulseElements ?? Array.Empty<PulseScaleElement>();
            _initialized = false;
            EnsureBoltBuffers();
        }

        private void Awake()
        {
            EnsureBoltBuffers();
        }

        private void OnEnable()
        {
            EnsureBoltBuffers();
        }

        private void Update()
        {
            float t = Time.time;
            float dt = Time.deltaTime;

            for (int i = 0; i < spinners.Length; i++)
            {
                ref readonly SpinElement s = ref spinners[i];
                if (s.target != null && Mathf.Abs(s.degreesPerSecond) > 0.001f)
                {
                    s.target.Rotate(s.localAxis, s.degreesPerSecond * dt, Space.Self);
                }
            }

            for (int i = 0; i < bobbers.Length; i++)
            {
                ref readonly BobElement b = ref bobbers[i];
                if (b.target != null)
                {
                    Vector3 pos = b.baseLocalPosition;
                    pos.y += Mathf.Sin((t * b.frequencyHz * Mathf.PI * 2f) + b.phaseOffset) * b.amplitudeMeters;
                    b.target.localPosition = pos;

                    if (Mathf.Abs(b.spinYDegreesPerSecond) > 0.001f)
                    {
                        b.target.Rotate(Vector3.up, b.spinYDegreesPerSecond * dt, Space.Self);
                    }
                }
            }

            for (int i = 0; i < swingers.Length; i++)
            {
                ref readonly SwingElement sw = ref swingers[i];
                if (sw.target != null)
                {
                    float angle = Mathf.Sin((t * sw.frequencyHz * Mathf.PI * 2f) + sw.phaseOffset) * sw.maxAngleDegrees;
                    sw.target.localRotation = sw.baseLocalRotation * Quaternion.AngleAxis(angle, sw.localAxis);
                }
            }

            for (int i = 0; i < pulseLights.Length; i++)
            {
                ref readonly PulseLightElement pl = ref pulseLights[i];
                if (pl.target != null)
                {
                    float wave = Mathf.Sin((t * pl.frequencyHz * Mathf.PI * 2f) + pl.phaseOffset);
                    pl.target.intensity = Mathf.Max(0.05f, pl.baseIntensity + wave * pl.pulseAmplitude);
                }
            }

            if (orbiters != null)
            {
                for (int i = 0; i < orbiters.Length; i++)
                {
                    ref readonly OrbitElement orb = ref orbiters[i];
                    if (orb.target == null)
                    {
                        continue;
                    }

                    float angRad = (orb.initialAngleDeg + t * orb.degreesPerSecond) * Mathf.Deg2Rad;
                    float yOff = Mathf.Sin((t * orb.bobFrequencyHz * Mathf.PI * 2f) + orb.initialAngleDeg * 0.1f) * orb.heightAmplitude;
                    Vector3 flat = new Vector3(Mathf.Cos(angRad) * orb.radiusMeters, yOff, Mathf.Sin(angRad) * orb.radiusMeters);
                    Quaternion tilt = Quaternion.Euler(orb.tiltXDeg, 0f, orb.tiltZDeg);
                    orb.target.localPosition = orb.orbitCenter + tilt * flat;

                    if (Mathf.Abs(orb.selfSpinDegPerSec) > 0.001f)
                    {
                        orb.target.Rotate(Vector3.up, orb.selfSpinDegPerSec * dt, Space.Self);
                    }
                }
            }

            if (scalePulsers != null)
            {
                for (int i = 0; i < scalePulsers.Length; i++)
                {
                    ref readonly PulseScaleElement sp = ref scalePulsers[i];
                    if (sp.target == null)
                    {
                        continue;
                    }

                    float w = Mathf.Sin((t * sp.frequencyHz * Mathf.PI * 2f) + sp.phaseOffset) * 0.65f
                            + Mathf.Sin((t * sp.frequencyHz * 2.31f * Mathf.PI * 2f) + sp.phaseOffset * 1.7f) * 0.35f;
                    sp.target.localScale = new Vector3(
                        Mathf.Max(0.05f, sp.baseScale.x + sp.pulseAxisGain.x * w),
                        Mathf.Max(0.05f, sp.baseScale.y + sp.pulseAxisGain.y * w),
                        Mathf.Max(0.05f, sp.baseScale.z + sp.pulseAxisGain.z * w));
                }
            }

            UpdateLightningBolts(dt, t);
        }

        private void EnsureBoltBuffers()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            int count = lightningBolts != null ? lightningBolts.Length : 0;
            if (count == 0)
            {
                _boltPoints = Array.Empty<Vector3[]>();
                _boltTimers = Array.Empty<float>();
                return;
            }

            _boltPoints = new Vector3[count][];
            _boltTimers = new float[count];
            for (int i = 0; i < count; i++)
            {
                _boltPoints[i] = new Vector3[BoltSegmentCount];
                _boltTimers[i] = i * 0.037f;
                if (lightningBolts[i].line != null)
                {
                    lightningBolts[i].line.useWorldSpace = true;
                    lightningBolts[i].line.positionCount = BoltSegmentCount;
                    lightningBolts[i].line.widthCurve = new AnimationCurve(
                        new Keyframe(0.0f, 0.25f),
                        new Keyframe(0.18f, 0.95f),
                        new Keyframe(0.50f, 1.15f),
                        new Keyframe(0.82f, 0.95f),
                        new Keyframe(1.0f, 0.25f));
                    RebuildBoltPositions(i, Time.time + i * 1.13f);
                }
            }
        }

        private void UpdateLightningBolts(float dt, float time)
        {
            if (lightningBolts == null || lightningBolts.Length == 0 || _boltPoints == null)
            {
                return;
            }

            for (int i = 0; i < lightningBolts.Length; i++)
            {
                ref readonly LightningBoltSpec spec = ref lightningBolts[i];
                if (spec.line == null || spec.startPoint == null || spec.endPoint == null)
                {
                    continue;
                }

                _boltTimers[i] -= dt;
                if (_boltTimers[i] <= 0f)
                {
                    float interval = Mathf.Max(0.04f, spec.retargetIntervalSeconds);
                    _boltTimers[i] = interval * (0.75f + 0.5f * Mathf.Abs(Mathf.Sin(time * 13.7f + i * 2.3f)));
                    RebuildBoltPositions(i, time * 17.3f + i * 5.91f);
                }
            }
        }

        private void RebuildBoltPositions(int idx, float seed)
        {
            ref readonly LightningBoltSpec spec = ref lightningBolts[idx];
            Vector3 start = spec.startPoint.position;
            Vector3 end = spec.endPoint.position;
            Vector3[] pts = _boltPoints[idx];
            if (pts == null || pts.Length != BoltSegmentCount)
            {
                return;
            }

            Vector3 dir = end - start;
            Vector3 orthoA = Vector3.Cross(dir.normalized, Vector3.up);
            if (orthoA.sqrMagnitude < 0.001f)
            {
                orthoA = Vector3.right;
            }
            orthoA.Normalize();
            Vector3 orthoB = Vector3.Cross(dir.normalized, orthoA).normalized;

            pts[0] = start;
            pts[BoltSegmentCount - 1] = end;

            for (int s = 1; s < BoltSegmentCount - 1; s++)
            {
                float frac = (float)s / (BoltSegmentCount - 1);
                float envelope = Mathf.Sin(frac * Mathf.PI);
                float coarseA = Mathf.Sin(seed * 1.3f + s * 2.17f) * 0.65f;
                float fineA = Mathf.Sin(seed * 3.7f + s * 6.83f) * Mathf.Cos(seed * 0.9f - s * 4.41f) * 0.55f;
                float coarseB = Mathf.Cos(seed * 1.71f + s * 2.61f) * 0.65f;
                float fineB = Mathf.Cos(seed * 2.83f - s * 5.91f) * Mathf.Sin(seed * 0.67f + s * 7.13f) * 0.55f;
                float amp = spec.jagAmplitudeMeters * envelope;
                pts[s] = Vector3.Lerp(start, end, frac) + orthoA * ((coarseA + fineA) * amp) + orthoB * ((coarseB + fineB) * amp);
            }

            float pulseWidth = spec.widthMeters * (0.78f + 0.44f * Mathf.Abs(Mathf.Sin(seed * 0.8f)));
            spec.line.widthMultiplier = pulseWidth;
            spec.line.SetPositions(pts);
        }
    }
}
