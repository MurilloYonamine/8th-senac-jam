/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Apresenta visualmente o campo magnético sem controlar gameplay.
 */
using UnityEngine;

namespace SenacJam.Gameplay.Magnetic
{
    public sealed class MagneticVFX : MonoBehaviour
    {
        private const int RingPointCount = 32;
        private const int DefaultLinePointCount = 18;
        private const float MinSegmentSqrMagnitude = 0.000000000001f;

        private enum VisualState
        {
            Hidden,
            Available,
            Active,
            Dissolving
        }

        [Header("Integração")]
        [SerializeField] private MagneticInteractor interactor;
        [SerializeField] private Transform source;
        [SerializeField, Tooltip("Deslocamento vertical da origem de todos os efeitos magnéticos.")]
        private float sourceHeightOffset;
        [SerializeField, Tooltip("Deslocamento vertical do destino do raio e dos efeitos no alvo.")]
        private float targetHeightOffset;

        [Header("Campo magnético")]
        [SerializeField, Range(4, 6)] private int fieldLineCount = 5;
        [SerializeField, Min(8)] private int linePointCount = DefaultLinePointCount;
        [SerializeField, Min(0.005f)] private float lineWidth = 0.035f;
        [SerializeField, Min(0f)] private float curvature = 0.55f;
        [SerializeField, Min(0f)] private float waveAmplitude = 0.16f;
        [SerializeField, Min(0f)] private float waveFrequency = 2.4f;
        [SerializeField, Min(0f)] private float waveSpeed = 4.5f;
        [SerializeField, Min(0.1f)] private float emissionIntensity = 4f;

        [Header("Transições")]
        [SerializeField, Min(0.01f)] private float transitionDuration = 0.2f;
        [SerializeField, Min(0.01f)] private float activationPulseDuration = 0.3f;

        [Header("Partículas")]
        [SerializeField, Min(0f)] private float particleSpeed = 3f;
        [SerializeField, Min(0f)] private float particleEmission = 24f;

        [Header("Material")]
        [SerializeField] private Material lineMaterial;

        private LineRenderer[] _fieldLines;
        private Vector3[][] _fieldLinePoints;
        private Vector3[] _availabilityRingPoints;
        private Vector3[] _pulseRingPoints;
        private LineRenderer _availabilityRing;
        private LineRenderer _pulseRing;
        private ParticleSystem _fieldParticles;
        private ParticleSystem _orbitParticles;
        private Light _flashLight;
        private Material _runtimeMaterial;
        private bool _ownsRuntimeMaterial;
        private MaterialPropertyBlock _propertyBlock;
        private MagneticInteractionTarget _availableTarget;
        private Transform _target;
        private Transform _source;
        private MagneticColor _magneticColor;
        private VisualState _state;
        private float _pulseTimer = -1f;
        private float _dissolveTimer;

        private void Awake()
        {
            if (interactor == null)
                interactor = GetComponentInParent<MagneticInteractor>();

            _source = source != null ? source : interactor != null ? interactor.transform : transform;
            _propertyBlock = new MaterialPropertyBlock();
            _magneticColor = MagneticColor.None;
            CreateVisualObjects();

            if (interactor != null)
            {
                interactor.InteractionSucceeded += OnInteractionSucceeded;
                interactor.InteractionEnded += OnInteractionEnded;
            }
            else
                Debug.LogError("MagneticVFX requires a MagneticInteractor on this object or a parent.", this);
        }

        private void OnDestroy()
        {
            if (interactor != null)
            {
                interactor.InteractionSucceeded -= OnInteractionSucceeded;
                interactor.InteractionEnded -= OnInteractionEnded;
            }

            if (_ownsRuntimeMaterial && _runtimeMaterial != null)
                Destroy(_runtimeMaterial);
        }

        private void Update()
        {
            if (_state == VisualState.Available)
            {
                UpdateAvailability();
                return;
            }

            if (_state == VisualState.Active)
            {
                if (_target == null || _source == null)
                {
                    Cancel();
                    return;
                }

                UpdateField();
                return;
            }

            if (_state == VisualState.Dissolving)
                UpdateDissolve();
        }

        public void SetAvailableTarget(MagneticInteractionTarget target)
        {
            if (_state == VisualState.Active)
                return;

            _availableTarget = target;
            _target = target != null ? target.transform : null;
            _magneticColor = target != null ? target.RequiredColor : MagneticColor.None;
            _state = target != null && target.IsAvailable ? VisualState.Available : VisualState.Hidden;
            SetLineAlpha(1f);
            _availabilityRing.enabled = false;
            StopPulse();
            if (_state == VisualState.Available)
                SetVisualColor(GetColor(_magneticColor));
            SetParticlesPlaying(false);
            SetFieldEnabled(false);
        }

        public void Begin(Transform sourceTransform, Transform targetTransform, MagneticColor magneticColor)
        {
            if (sourceTransform == null || targetTransform == null || magneticColor == MagneticColor.None)
                return;

            _source = sourceTransform;
            _target = targetTransform;
            _availableTarget = null;
            _magneticColor = magneticColor;
            _state = VisualState.Active;
            _availabilityRing.enabled = false;
            SetFieldEnabled(false);
            SetParticlesPlaying(false);
            StopPulse();
            SetVisualColor(GetColor(magneticColor));
            SetLineAlpha(1f);
            TriggerPulse();
        }

        public void Complete()
        {
            BeginDissolve();
        }

        public void Cancel()
        {
            BeginDissolve();
        }

        public void TriggerPulse()
        {
            _pulseTimer = 0f;
            _pulseRing.enabled = false;
            _flashLight.enabled = false;
        }

        private void OnInteractionSucceeded(MagneticInteractionTarget target)
        {
            Begin(_source, target.transform, target.RequiredColor);
        }

        private void OnInteractionEnded(MagneticInteractionTarget target)
        {
            if (target != null && _target == target.transform)
                Cancel();
        }

        private void UpdateAvailability()
        {
            if (_availableTarget == null || !_availableTarget.IsAvailable)
            {
                SetAvailableTarget(null);
                return;
            }

            UpdateRing(_availabilityRing, _availabilityRingPoints,
                GetEffectPosition(_availableTarget.transform, targetHeightOffset),
                0.65f, 0.8f, 0f);
        }

        private void UpdateField()
        {
            UpdatePulse();

            if (_source == null || _target == null)
            {
                DisableField();
                return;
            }

            Vector3 start = GetEffectPosition(_source, sourceHeightOffset);
            Vector3 end = GetEffectPosition(_target, targetHeightOffset);
            Vector3 direction = end - start;
            float distanceSqrMagnitude = direction.sqrMagnitude;
            if (!IsFinite(start) || !IsFinite(end) || !IsFinite(direction) ||
                !IsFinite(distanceSqrMagnitude) || distanceSqrMagnitude <= MinSegmentSqrMagnitude)
            {
                DisableField();
                return;
            }

            float distance = Mathf.Sqrt(distanceSqrMagnitude);
            direction /= distance;
            float directionSqrMagnitude = direction.sqrMagnitude;
            if (!IsFinite(direction) || !IsFinite(directionSqrMagnitude) ||
                Mathf.Abs(directionSqrMagnitude - 1f) > 0.0001f)
            {
                DisableField();
                return;
            }

            Vector3 side = Vector3.Cross(direction, Vector3.up);
            float sideSqrMagnitude = side.sqrMagnitude;
            if (!IsFinite(sideSqrMagnitude) || sideSqrMagnitude <= MinSegmentSqrMagnitude)
            {
                side = Vector3.Cross(direction, Vector3.right);
                sideSqrMagnitude = side.sqrMagnitude;
            }

            if (!IsFinite(sideSqrMagnitude) || sideSqrMagnitude <= MinSegmentSqrMagnitude)
            {
                DisableField();
                return;
            }

            side /= Mathf.Sqrt(sideSqrMagnitude);
            Vector3 binormal = Vector3.Cross(direction, side);
            float binormalSqrMagnitude = binormal.sqrMagnitude;
            if (!IsFinite(binormalSqrMagnitude) || binormalSqrMagnitude <= MinSegmentSqrMagnitude)
            {
                DisableField();
                return;
            }

            binormal /= Mathf.Sqrt(binormalSqrMagnitude);
            float phase = Time.time * waveSpeed;

            for (int lineIndex = 0; lineIndex < _fieldLines.Length; lineIndex++)
            {
                float angle = (lineIndex / (float)_fieldLines.Length) * Mathf.PI * 2f;
                Vector3 radial = side * Mathf.Cos(angle) + binormal * Mathf.Sin(angle);
                Vector3 previousPoint = Vector3.zero;

                for (int pointIndex = 0; pointIndex < linePointCount; pointIndex++)
                {
                    float normalized = pointIndex / (float)(linePointCount - 1);
                    float envelope = Mathf.Sin(normalized * Mathf.PI);
                    float wave = Mathf.Sin(normalized * waveFrequency * Mathf.PI * 2f + phase + lineIndex);
                    Vector3 point = Vector3.Lerp(start, end, normalized);
                    point += radial * envelope * (curvature / _fieldLines.Length);
                    point += binormal * wave * envelope * waveAmplitude;
                    if (!IsFinite(point) ||
                        (pointIndex > 0 && !HasValidSegment(previousPoint, point)))
                    {
                        DisableField();
                        return;
                    }

                    _fieldLinePoints[lineIndex][pointIndex] = point;
                    previousPoint = point;
                }
            }

            for (int lineIndex = 0; lineIndex < _fieldLines.Length; lineIndex++)
            {
                _fieldLines[lineIndex].SetPositions(_fieldLinePoints[lineIndex]);
                _fieldLines[lineIndex].enabled = true;
            }

            _fieldParticles.transform.SetPositionAndRotation(start, Quaternion.LookRotation(direction));
            _orbitParticles.transform.position = end;
            SetParticlesPlaying(true);
        }

        private void UpdatePulse()
        {
            if (_pulseTimer < 0f)
                return;

            if (_source == null)
            {
                StopPulse();
                return;
            }

            _pulseTimer += Time.deltaTime;
            float normalized = Mathf.Clamp01(_pulseTimer / activationPulseDuration);
            if (!UpdateRing(_pulseRing, _pulseRingPoints,
                GetEffectPosition(_source, sourceHeightOffset),
                Mathf.Lerp(0.1f, 1.4f, normalized), 1f - normalized, 0f))
            {
                StopPulse();
                return;
            }

            _flashLight.transform.position = GetEffectPosition(_source, sourceHeightOffset);
            _flashLight.intensity = Mathf.Lerp(emissionIntensity, 0f, normalized);
            _flashLight.enabled = normalized < 1f;
            if (normalized >= 1f)
                StopPulse();
        }

        private void StopPulse()
        {
            _pulseTimer = -1f;
            _pulseRing.enabled = false;
            _flashLight.enabled = false;
        }

        private void BeginDissolve()
        {
            if (_state == VisualState.Hidden || _state == VisualState.Dissolving)
                return;

            _state = VisualState.Dissolving;
            _dissolveTimer = 0f;
            _availabilityRing.enabled = false;
            StopPulse();
            SetParticlesPlaying(false);
        }

        private void UpdateDissolve()
        {
            _dissolveTimer += Time.deltaTime;
            float normalized = Mathf.Clamp01(_dissolveTimer / transitionDuration);
            SetLineAlpha(1f - normalized);

            if (normalized >= 1f)
            {
                _state = VisualState.Hidden;
                _target = null;
                _availableTarget = null;
                _pulseRing.enabled = false;
                _availabilityRing.enabled = false;
                SetFieldEnabled(false);
                SetParticlesPlaying(false);
                StopPulse();
                SetLineAlpha(1f);
            }
        }

        private void CreateVisualObjects()
        {
            fieldLineCount = Mathf.Clamp(fieldLineCount, 4, 6);
            linePointCount = Mathf.Max(linePointCount, 8);
            _fieldLines = new LineRenderer[fieldLineCount];
            _fieldLinePoints = new Vector3[fieldLineCount][];
            _availabilityRingPoints = new Vector3[RingPointCount];
            _pulseRingPoints = new Vector3[RingPointCount];
            if (lineMaterial != null)
            {
                _runtimeMaterial = lineMaterial;
            }
            else
            {
                _runtimeMaterial = CreateRuntimeMaterial();
                _ownsRuntimeMaterial = true;
            }

            for (int i = 0; i < fieldLineCount; i++)
            {
                _fieldLinePoints[i] = new Vector3[linePointCount];
                _fieldLines[i] = CreateLine($"MagneticFieldLine_{i}", lineWidth);
                _fieldLines[i].positionCount = linePointCount;
            }

            _availabilityRing = CreateLine("AvailabilityRing", lineWidth * 1.4f);
            _availabilityRing.loop = true;
            _availabilityRing.positionCount = RingPointCount;
            _pulseRing = CreateLine("ActivationPulse", lineWidth * 1.8f);
            _pulseRing.loop = true;
            _pulseRing.positionCount = RingPointCount;
            _pulseRing.enabled = false;

            _fieldParticles = CreateFieldParticles();
            _orbitParticles = CreateOrbitParticles();
            _flashLight = CreateFlashLight();
            SetFieldEnabled(false);
            SetParticlesPlaying(false);
            _availabilityRing.enabled = false;
        }

        private LineRenderer CreateLine(string objectName, float width)
        {
            var lineObject = new GameObject(objectName);
            lineObject.transform.SetParent(transform, false);
            var line = lineObject.AddComponent<LineRenderer>();
            line.enabled = false;
            line.sharedMaterial = _runtimeMaterial;
            line.useWorldSpace = true;
            line.startWidth = width;
            line.endWidth = width * 0.35f;
            line.numCapVertices = 3;
            line.numCornerVertices = 3;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private ParticleSystem CreateFieldParticles()
        {
            var particleObject = new GameObject("MagneticFieldParticles");
            particleObject.transform.SetParent(transform, false);
            var particles = particleObject.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.playOnAwake = false;
            particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            ConfigureParticleRenderer(particles);
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = 0.6f;
            main.startSpeed = particleSpeed;
            main.startSize = 0.035f;
            main.maxParticles = 64;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = particles.emission;
            emission.rateOverTime = particleEmission;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 3f;
            shape.radius = 0.18f;
            return particles;
        }

        private ParticleSystem CreateOrbitParticles()
        {
            var particleObject = new GameObject("MagneticOrbitParticles");
            particleObject.transform.SetParent(transform, false);
            var particles = particleObject.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.playOnAwake = false;
            particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            ConfigureParticleRenderer(particles);
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = 1.1f;
            main.startSpeed = 0.4f;
            main.startSize = 0.03f;
            main.maxParticles = 32;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = particles.emission;
            emission.rateOverTime = 12f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.45f;
            var velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.orbitalY = 0.8f;
            return particles;
        }

        private void ConfigureParticleRenderer(ParticleSystem particles)
        {
            ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _runtimeMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
        }

        private Light CreateFlashLight()
        {
            var lightObject = new GameObject("MagneticActivationFlash");
            lightObject.transform.SetParent(transform, false);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 2.5f;
            light.enabled = false;
            return light;
        }

        private Material CreateRuntimeMaterial()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            var material = new Material(shader) { name = "MagneticVFX_RuntimeMaterial" };
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_ZWrite", 0f);
            material.renderQueue = 3000;
            return material;
        }

        private void SetFieldEnabled(bool enabled)
        {
            for (int i = 0; i < _fieldLines.Length; i++)
                _fieldLines[i].enabled = enabled;
        }

        private void SetParticlesPlaying(bool playing)
        {
            if (playing)
            {
                if (!_fieldParticles.isPlaying)
                    _fieldParticles.Play();
                if (!_orbitParticles.isPlaying)
                    _orbitParticles.Play();
            }
            else
            {
                _fieldParticles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                _orbitParticles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void DisableField()
        {
            SetFieldEnabled(false);
            SetParticlesPlaying(false);
        }

        private void SetVisualColor(Color color)
        {
            _propertyBlock.SetColor("_BaseColor", color * emissionIntensity);
            _propertyBlock.SetColor("_Color", color * emissionIntensity);

            for (int i = 0; i < _fieldLines.Length; i++)
                _fieldLines[i].SetPropertyBlock(_propertyBlock);
            _availabilityRing.SetPropertyBlock(_propertyBlock);
            _pulseRing.SetPropertyBlock(_propertyBlock);

            var main = _fieldParticles.main;
            main.startColor = color * emissionIntensity;
            main = _orbitParticles.main;
            main.startColor = color * emissionIntensity;
            _flashLight.color = color;
        }

        private void SetLineAlpha(float alpha)
        {
            Color color = GetColor(_magneticColor) * emissionIntensity;
            color.a = alpha;
            _propertyBlock.SetColor("_BaseColor", color);
            _propertyBlock.SetColor("_Color", color);

            for (int i = 0; i < _fieldLines.Length; i++)
                _fieldLines[i].SetPropertyBlock(_propertyBlock);
        }

        private bool UpdateRing(LineRenderer ring, Vector3[] points, Vector3 center,
            float radius, float alpha, float yOffset)
        {
            ring.enabled = false;
            if (!IsFinite(center) || !IsFinite(radius) || !IsFinite(alpha) || !IsFinite(yOffset))
                return false;
            if (alpha <= 0f)
                return true;
            if (radius <= 0f || points == null || points.Length != RingPointCount)
                return false;

            for (int i = 0; i < RingPointCount; i++)
            {
                float angle = i / (float)RingPointCount * Mathf.PI * 2f;
                points[i] = center +
                    new Vector3(Mathf.Cos(angle) * radius, yOffset, Mathf.Sin(angle) * radius);
                if (!IsFinite(points[i]) ||
                    (i > 0 && !HasValidSegment(points[i - 1], points[i])))
                    return false;
            }

            if (!HasValidSegment(points[RingPointCount - 1], points[0]))
                return false;

            ring.SetPositions(points);
            Color color = GetColor(_magneticColor) * emissionIntensity;
            color.a = alpha;
            _propertyBlock.SetColor("_BaseColor", color);
            _propertyBlock.SetColor("_Color", color);
            ring.SetPropertyBlock(_propertyBlock);
            ring.enabled = true;
            return true;
        }

        private static bool HasValidSegment(Vector3 start, Vector3 end)
        {
            Vector3 segment = end - start;
            float sqrMagnitude = segment.sqrMagnitude;
            return IsFinite(segment) && IsFinite(sqrMagnitude) &&
                sqrMagnitude > MinSegmentSqrMagnitude;
        }

        private static Vector3 GetEffectPosition(Transform point, float heightOffset)
        {
            if (point == null)
                return Vector3.zero;

            return point.position + Vector3.up * heightOffset;
        }

        private void OnDrawGizmosSelected()
        {
            Transform gizmoSource = source != null
                ? source
                : interactor != null ? interactor.transform : transform;
            if (gizmoSource == null)
                return;

            Vector3 sourcePosition = GetEffectPosition(gizmoSource, sourceHeightOffset);
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.95f);
            Gizmos.DrawLine(gizmoSource.position, sourcePosition);
            Gizmos.DrawWireSphere(sourcePosition, 0.12f);
            Gizmos.DrawWireSphere(sourcePosition, 1.4f);
            Gizmos.DrawRay(sourcePosition, Vector3.up * 0.35f);

            Transform gizmoTarget = _target != null
                ? _target
                : _availableTarget != null ? _availableTarget.transform : null;
            if (gizmoTarget == null)
                return;

            Vector3 targetPosition = GetEffectPosition(gizmoTarget, targetHeightOffset);
            Gizmos.color = new Color(1f, 0.65f, 0.15f, 0.95f);
            Gizmos.DrawLine(gizmoTarget.position, targetPosition);
            Gizmos.DrawWireSphere(targetPosition, 0.16f);
            Gizmos.DrawWireSphere(targetPosition, 0.45f);
            Gizmos.DrawRay(targetPosition, Vector3.up * 0.35f);

            Gizmos.color = new Color(0.7f, 0.95f, 1f, 0.9f);
            Gizmos.DrawLine(sourcePosition, targetPosition);
        }

        private static bool IsFinite(Vector3 value)
        {
            return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static Color GetColor(MagneticColor magneticColor)
        {
            switch (magneticColor)
            {
                case MagneticColor.Blue:
                    return new Color(0.235f, 0.616f, 1f, 1f);
                case MagneticColor.Red:
                    return new Color(1f, 0.255f, 0.294f, 1f);
                case MagneticColor.Purple:
                    return new Color(0.714f, 0.416f, 1f, 1f);
                default:
                    return Color.white;
            }
        }
    }
}
