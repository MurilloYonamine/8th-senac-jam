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
        private LineRenderer _availabilityRing;
        private LineRenderer _pulseRing;
        private ParticleSystem _fieldParticles;
        private ParticleSystem _orbitParticles;
        private Light _flashLight;
        private Material _runtimeMaterial;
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
            _source = source != null ? source : transform;
            _propertyBlock = new MaterialPropertyBlock();
            _magneticColor = MagneticColor.None;
            CreateVisualObjects();

            if (interactor != null)
                interactor.InteractionSucceeded += OnInteractionSucceeded;
        }

        private void OnDestroy()
        {
            if (interactor != null)
                interactor.InteractionSucceeded -= OnInteractionSucceeded;

            if (_runtimeMaterial != null)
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
            if (_state == VisualState.Active || _state == VisualState.Dissolving)
                return;

            _availableTarget = target;
            _target = target != null ? target.transform : null;
            _magneticColor = target != null ? target.RequiredColor : MagneticColor.None;
            _state = target != null && target.IsAvailable ? VisualState.Available : VisualState.Hidden;
            _availabilityRing.enabled = _state == VisualState.Available;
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
            SetVisualColor(GetColor(magneticColor));
            SetFieldEnabled(true);
            SetParticlesPlaying(true);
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
            _pulseRing.enabled = true;
            _flashLight.enabled = true;
            _flashLight.intensity = emissionIntensity;
        }

        private void OnInteractionSucceeded(MagneticInteractionTarget target)
        {
            Begin(_source, target.transform, target.RequiredColor);
        }

        private void UpdateAvailability()
        {
            if (_availableTarget == null || !_availableTarget.IsAvailable)
            {
                SetAvailableTarget(null);
                return;
            }

            UpdateRing(_availabilityRing, _availableTarget.transform.position, 0.65f, 0.8f, 0f);
        }

        private void UpdateField()
        {
            Vector3 start = _source.position;
            Vector3 end = _target.position;
            Vector3 direction = end - start;
            float distance = direction.magnitude;
            if (distance <= Mathf.Epsilon)
                return;

            direction /= distance;
            Vector3 side = Vector3.Cross(direction, Vector3.up);
            if (side.sqrMagnitude < 0.001f)
                side = Vector3.Cross(direction, Vector3.right);
            side.Normalize();
            Vector3 binormal = Vector3.Cross(direction, side).normalized;
            float phase = Time.time * waveSpeed;

            for (int lineIndex = 0; lineIndex < _fieldLines.Length; lineIndex++)
            {
                float angle = (lineIndex / (float)_fieldLines.Length) * Mathf.PI * 2f;
                Vector3 radial = side * Mathf.Cos(angle) + binormal * Mathf.Sin(angle);

                for (int pointIndex = 0; pointIndex < linePointCount; pointIndex++)
                {
                    float normalized = pointIndex / (float)(linePointCount - 1);
                    float envelope = Mathf.Sin(normalized * Mathf.PI);
                    float wave = Mathf.Sin(normalized * waveFrequency * Mathf.PI * 2f + phase + lineIndex);
                    Vector3 point = Vector3.Lerp(start, end, normalized);
                    point += radial * envelope * (curvature / _fieldLines.Length);
                    point += binormal * wave * envelope * waveAmplitude;
                    _fieldLinePoints[lineIndex][pointIndex] = point;
                }

                _fieldLines[lineIndex].SetPositions(_fieldLinePoints[lineIndex]);
            }

            _fieldParticles.transform.SetPositionAndRotation(start, Quaternion.LookRotation(direction));
            _orbitParticles.transform.position = end;
            UpdatePulse();
        }

        private void UpdatePulse()
        {
            if (_pulseTimer < 0f)
                return;

            _pulseTimer += Time.deltaTime;
            float normalized = Mathf.Clamp01(_pulseTimer / activationPulseDuration);
            UpdateRing(_pulseRing, _source.position, Mathf.Lerp(0.1f, 1.4f, normalized), 1f - normalized, 0f);

            _flashLight.transform.position = _source.position;
            _flashLight.intensity = Mathf.Lerp(emissionIntensity, 0f, normalized);
            if (normalized >= 1f)
            {
                _pulseTimer = -1f;
                _pulseRing.enabled = false;
                _flashLight.enabled = false;
            }
        }

        private void BeginDissolve()
        {
            if (_state == VisualState.Hidden || _state == VisualState.Dissolving)
                return;

            _state = VisualState.Dissolving;
            _dissolveTimer = 0f;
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
                SetLineAlpha(1f);
            }
        }

        private void CreateVisualObjects()
        {
            fieldLineCount = Mathf.Clamp(fieldLineCount, 4, 6);
            linePointCount = Mathf.Max(linePointCount, 8);
            _fieldLines = new LineRenderer[fieldLineCount];
            _fieldLinePoints = new Vector3[fieldLineCount][];
            _runtimeMaterial = lineMaterial != null ? lineMaterial : CreateRuntimeMaterial();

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
            ConfigureParticleRenderer(particles);
            var main = particles.main;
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
            ConfigureParticleRenderer(particles);
            var main = particles.main;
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
                _fieldParticles.Play();
                _orbitParticles.Play();
            }
            else
            {
                _fieldParticles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                _orbitParticles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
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

        private void UpdateRing(LineRenderer ring, Vector3 center, float radius, float alpha, float yOffset)
        {
            ring.enabled = alpha > 0f;
            for (int i = 0; i < RingPointCount; i++)
            {
                float angle = i / (float)RingPointCount * Mathf.PI * 2f;
                ring.SetPosition(i, center + new Vector3(Mathf.Cos(angle) * radius, yOffset, Mathf.Sin(angle) * radius));
            }

            Color color = GetColor(_magneticColor) * emissionIntensity;
            color.a = alpha;
            _propertyBlock.SetColor("_BaseColor", color);
            _propertyBlock.SetColor("_Color", color);
            ring.SetPropertyBlock(_propertyBlock);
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
