/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Coordena câmeras fixas, zonas e split-screen contextual.
 */
using System;
using System.Collections.Generic;
using DG.Tweening;
using SenacJam.Core.Events;
using SenacJam.Core.Services.Pause;
using SenacJam.Core.Services.ServiceLocator;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

namespace SenacJam.Gameplay.CameraSystem
{
    [DisallowMultipleComponent]
    public sealed class CameraService : MonoBehaviour, ICameraService, IPausable
    {
        private const float GameplayAspect = 4f / 3f;

        [Header("Saídas")]
        [SerializeField] private Camera outputCameraA;
        [SerializeField] private Camera outputCameraV;
        [SerializeField] private CinemachineBrain brainA;
        [SerializeField] private CinemachineBrain brainV;
        [SerializeField] private AudioListener audioListenerA;
        [SerializeField] private Canvas splitCanvas;
        [SerializeField] private RectTransform splitDivider;

        [Header("Participantes")]
        [SerializeField] private CameraSubject subjectA;
        [SerializeField] private CameraSubject subjectV;
        [SerializeField] private bool startCombined;

        [Header("Transição")]
        [SerializeField, Min(0f)] private float splitTransitionDuration = 0.35f;
        [SerializeField, Min(0f)] private float mergeDelay;
        [SerializeField] private Ease transitionEase = Ease.InOutCubic;
        [SerializeField] private float dividerWidth = 2f;

        [Header("Zonas")]
        [SerializeField] private CameraZone[] zones = Array.Empty<CameraZone>();
        [SerializeField, Min(0.02f)] private float zoneEvaluationInterval = 0.12f;
        [SerializeField, Min(0f)] private float borderGraceDistance = 0.15f;

        private readonly List<CameraSubject> _registeredSubjects = new List<CameraSubject>();
        private CameraZone _lastZoneA;
        private CameraZone _lastZoneV;
        private float _nextZoneEvaluation;
        private bool _combined;
        private bool _paused;
        private bool _zoneEvaluationSuspended;
        private Sequence _viewportTransition;
        private CameraViewMode _currentMode = CameraViewMode.Shared;
        private int _lastScreenWidth;
        private int _lastScreenHeight;
        private Canvas _letterboxCanvas;
        private Image _letterboxLeft;
        private Image _letterboxRight;
        private Image _letterboxTop;
        private Image _letterboxBottom;

        public CameraViewMode CurrentMode => _currentMode;
        public CameraZone CurrentZoneA => _lastZoneA;
        public CameraZone CurrentZoneV => _lastZoneV;

        public bool TryGetMovementBasis(CameraRobotSlot slot, out Vector3 forward, out Vector3 right)
        {
            Camera outputCamera = _currentMode == CameraViewMode.Split && slot == CameraRobotSlot.V
                ? outputCameraV
                : outputCameraA;

            if (outputCamera == null)
            {
                forward = Vector3.zero;
                right = Vector3.zero;
                return false;
            }

            forward = Vector3.ProjectOnPlane(outputCamera.transform.forward, Vector3.up);
            right = Vector3.ProjectOnPlane(outputCamera.transform.right, Vector3.up);
            if (forward.sqrMagnitude < 0.000001f || right.sqrMagnitude < 0.000001f)
            {
                forward = Vector3.zero;
                right = Vector3.zero;
                return false;
            }

            forward.Normalize();
            right.Normalize();
            return true;
        }

        public void SetZoneEvaluationSuspended(bool suspended)
        {
            if (_zoneEvaluationSuspended == suspended)
                return;

            _zoneEvaluationSuspended = suspended;
            if (!suspended && !_paused)
                EvaluateZones(force: true);
        }

        private void Awake()
        {
            ServiceLocator.Register<ICameraService>(this, replaceExisting: true);
            EnsureLetterboxBackground();

            if (zones == null || zones.Length == 0)
                zones = GetComponentsInChildren<CameraZone>(includeInactive: true);

            if (subjectA != null) RegisterSubject(subjectA);
            if (subjectV != null) RegisterSubject(subjectV);

            if (ServiceLocator.TryGet(out IPauseService pauseService))
                pauseService.Register(this);
        }

        private void Start()
        {
            ConfigureBrain(brainA);
            ConfigureBrain(brainV);
            ConfigureOutputCameras();
            UpdateDividerLayout();

            _combined = startCombined;
            EvaluateZones(force: true);
        }

        private void Update()
        {
            if (Screen.width != _lastScreenWidth || Screen.height != _lastScreenHeight)
            {
                ApplyViewportsImmediate(_currentMode == CameraViewMode.Split);
                UpdateDividerLayout();
                UpdateLetterboxLayout();
            }

            if (_paused || _zoneEvaluationSuspended || Time.unscaledTime < _nextZoneEvaluation)
                return;

            _nextZoneEvaluation = Time.unscaledTime + zoneEvaluationInterval;
            EvaluateZones(force: false);
        }

        private void OnDestroy()
        {
            if (ServiceLocator.TryGet(out IPauseService pauseService))
                pauseService.Unregister(this);

            if (ServiceLocator.TryGet(out ICameraService cameraService) && ReferenceEquals(cameraService, this))
                ServiceLocator.Unregister<ICameraService>();

            _viewportTransition?.Kill();

            if (_letterboxCanvas != null)
                Destroy(_letterboxCanvas.gameObject);
        }

        public void RegisterSubject(CameraSubject subject)
        {
            if (subject == null || _registeredSubjects.Contains(subject))
                return;

            _registeredSubjects.Add(subject);
            if (subject.Slot == CameraRobotSlot.A) subjectA = subject;
            else subjectV = subject;
        }

        public void UnregisterSubject(CameraSubject subject)
        {
            if (subject == null) return;
            _registeredSubjects.Remove(subject);
            if (ReferenceEquals(subjectA, subject)) subjectA = null;
            if (ReferenceEquals(subjectV, subject)) subjectV = null;
        }

        public void SetSubject(CameraRobotSlot slot, Transform subject)
        {
            CameraSubject marker = subject != null ? subject.GetComponent<CameraSubject>() : null;
            if (marker == null && subject != null)
                marker = subject.gameObject.AddComponent<CameraSubject>();

            if (marker == null) return;
            marker.SetSlot(slot);
            RegisterSubject(marker);
        }

        public void SetCombined(bool combined)
        {
            if (_combined == combined) return;
            _combined = combined;
            EvaluateZones(force: true);
        }

        public void RebuildAfterWorldRestore()
        {
            ConfigureOutputCameras();
            EvaluateZones(force: true, immediate: true);
        }

        public void OnPause()
        {
            _paused = true;
            _viewportTransition?.Pause();
        }

        public void OnResume()
        {
            _paused = false;
            _viewportTransition?.Play();
        }

        private void EvaluateZones(bool force, bool immediate = false)
        {
            CameraZone resolvedA = ResolveZone(subjectA, _lastZoneA);
            CameraZone resolvedV = ResolveZone(subjectV, _lastZoneV);

            if (!force && resolvedA == _lastZoneA && resolvedV == _lastZoneV)
                return;

            _lastZoneA = resolvedA ?? _lastZoneA;
            _lastZoneV = resolvedV ?? _lastZoneV;
            CameraViewMode nextMode = ResolveMode();
            ApplyComposition(nextMode, immediate);
        }

        private CameraViewMode ResolveMode()
        {
            if (_combined || (subjectA != null && subjectA.IsCombined) || (subjectV != null && subjectV.IsCombined))
                return CameraViewMode.Combined;

            if (_lastZoneA == null || _lastZoneV == null || ReferenceEquals(_lastZoneA, _lastZoneV))
                return CameraViewMode.Shared;

            return CameraViewMode.Split;
        }

        private CameraZone ResolveZone(CameraSubject subject, CameraZone lastZone)
        {
            if (subject == null)
                return lastZone;

            CameraZone best = null;
            for (int i = 0; i < zones.Length; i++)
            {
                CameraZone candidate = zones[i];
                if (candidate == null || !candidate.Contains(subject.transform.position))
                    continue;

                if (best == null || candidate.Priority > best.Priority)
                {
                    best = candidate;
                }
                else if (candidate.Priority == best.Priority && ReferenceEquals(candidate, lastZone))
                {
                    best = candidate;
                }
            }

            if (best != null) return best;

            if (lastZone != null && lastZone.DetectionVolume != null)
            {
                Bounds expanded = lastZone.DetectionVolume.bounds;
                expanded.Expand(borderGraceDistance * 2f);
                if (expanded.Contains(subject.transform.position))
                    return lastZone;
            }

            return lastZone;
        }

        private void ApplyComposition(CameraViewMode nextMode, bool immediate = false)
        {
            CameraViewMode previous = _currentMode;
            _currentMode = nextMode;

            CinemachineCamera activeA = GetCamera(_lastZoneA, nextMode, CameraRobotSlot.A);
            CinemachineCamera activeV = GetCamera(_lastZoneV, nextMode, CameraRobotSlot.V);
            DisableAllZoneCameras();

            if (activeA != null)
            {
                activeA.OutputChannel = nextMode == CameraViewMode.Split
                    ? OutputChannels.Channel01
                    : OutputChannels.Default;
                activeA.Priority = 100;
                activeA.gameObject.SetActive(true);
            }

            if (nextMode == CameraViewMode.Split && activeV != null)
            {
                activeV.OutputChannel = OutputChannels.Channel02;
                activeV.Priority = 100;
                activeV.gameObject.SetActive(true);
            }

            bool split = nextMode == CameraViewMode.Split;
            if (immediate)
                ApplyViewportsImmediate(split);
            else
                AnimateViewports(split);
            PublishModeChanged(previous, nextMode);
        }

        private CinemachineCamera GetCamera(CameraZone zone, CameraViewMode mode, CameraRobotSlot slot)
        {
            if (zone == null) return null;
            if (mode == CameraViewMode.Split)
                return slot == CameraRobotSlot.A ? zone.SplitCameraA : zone.SplitCameraV;
            return zone.SharedCamera;
        }

        private void DisableAllZoneCameras()
        {
            for (int i = 0; i < zones.Length; i++)
            {
                CameraZone zone = zones[i];
                if (zone == null) continue;
                if (zone.SharedCamera != null) zone.SharedCamera.gameObject.SetActive(false);
                if (zone.SplitCameraA != null) zone.SplitCameraA.gameObject.SetActive(false);
                if (zone.SplitCameraV != null) zone.SplitCameraV.gameObject.SetActive(false);
            }
        }

        private void ConfigureBrain(CinemachineBrain brain)
        {
            if (brain == null) return;
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
        }

        private void ConfigureOutputCameras()
        {
            EnsureLetterboxBackground();

            if (outputCameraA != null)
            {
                ConfigureOutputCamera(outputCameraA);
                outputCameraA.rect = GetGameplayViewport();
                if (brainA == null) brainA = outputCameraA.GetComponent<CinemachineBrain>();
                if (audioListenerA == null) audioListenerA = outputCameraA.GetComponent<AudioListener>();
            }

            if (outputCameraV != null)
            {
                ConfigureOutputCamera(outputCameraV);
                outputCameraV.rect = GetSplitViewport(isSecondViewport: true);
                outputCameraV.gameObject.SetActive(false);
                if (brainV == null) brainV = outputCameraV.GetComponent<CinemachineBrain>();
                AudioListener listener = outputCameraV.GetComponent<AudioListener>();
                if (listener != null) listener.enabled = false;
            }

            DisableImportedModelCameras();
        }

        private void DisableImportedModelCameras()
        {
            Camera[] cameras = FindObjectsByType<Camera>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            for (int i = 0; i < cameras.Length; i++)
            {
                Camera camera = cameras[i];
                if (camera == null || camera == outputCameraA || camera == outputCameraV)
                    continue;

                camera.enabled = false;
            }
        }

        private void AnimateViewports(bool split)
        {
            if (outputCameraA == null) return;

            _viewportTransition?.Kill();
            float duration = splitTransitionDuration;
            Rect targetA = GetSplitViewport(false, split);
            Rect targetV = GetSplitViewport(true, split);
            bool shouldShowV = split && outputCameraV != null;

            if (shouldShowV)
                outputCameraV.gameObject.SetActive(true);

            if (splitCanvas != null)
                splitCanvas.gameObject.SetActive(split);

            _viewportTransition = DOTween.Sequence().SetUpdate(true);
            _viewportTransition.Join(DOTween.To(
                () => outputCameraA.rect,
                value => outputCameraA.rect = value,
                targetA,
                duration).SetEase(transitionEase));

            if (shouldShowV)
            {
                _viewportTransition.Join(DOTween.To(
                    () => outputCameraV.rect,
                    value => outputCameraV.rect = value,
                    targetV,
                    duration).SetEase(transitionEase));
            }

            if (splitDivider != null)
            {
                _viewportTransition.Join(DOTween.To(
                    () => splitDivider.sizeDelta.x,
                    value => splitDivider.sizeDelta = new Vector2(value, splitDivider.sizeDelta.y),
                    split ? dividerWidth : 0f,
                    duration).SetEase(transitionEase));
            }

            if (!split && mergeDelay > 0f)
                _viewportTransition.AppendInterval(mergeDelay);

            _viewportTransition.OnComplete(() =>
            {
                if (!shouldShowV && outputCameraV != null)
                    outputCameraV.gameObject.SetActive(false);
            });
        }

        private void ApplyViewportsImmediate(bool split)
        {
            if (outputCameraA == null) return;
            _viewportTransition?.Kill();
            outputCameraA.rect = GetSplitViewport(false, split);
            bool showV = split && outputCameraV != null;
            if (outputCameraV != null)
            {
                outputCameraV.rect = GetSplitViewport(true, split);
                outputCameraV.gameObject.SetActive(showV);
            }
            if (splitCanvas != null)
                splitCanvas.gameObject.SetActive(split);
            UpdateDividerLayout();
            if (splitDivider != null)
                splitDivider.sizeDelta = new Vector2(split ? dividerWidth : 0f,
                    splitDivider.sizeDelta.y);
        }

        private void ConfigureOutputCamera(Camera outputCamera)
        {
            outputCamera.clearFlags = CameraClearFlags.SolidColor;
            outputCamera.backgroundColor = Color.black;
        }

        private void EnsureLetterboxBackground()
        {
            if (_letterboxCanvas != null)
                return;

            GameObject canvasObject = new GameObject(
                "GameplayAreaLetterbox",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, worldPositionStays: false);

            _letterboxCanvas = canvasObject.GetComponent<Canvas>();
            _letterboxCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _letterboxCanvas.sortingOrder = 50;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            _letterboxLeft = CreateLetterboxPanel(canvasObject.transform, "Left");
            _letterboxRight = CreateLetterboxPanel(canvasObject.transform, "Right");
            _letterboxTop = CreateLetterboxPanel(canvasObject.transform, "Top");
            _letterboxBottom = CreateLetterboxPanel(canvasObject.transform, "Bottom");

            UpdateLetterboxLayout();
        }

        private Image CreateLetterboxPanel(Transform parent, string panelName)
        {
            GameObject panel = new GameObject(
                panelName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            panel.transform.SetParent(parent, worldPositionStays: false);

            Image image = panel.GetComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;
            return image;
        }

        private void UpdateLetterboxLayout()
        {
            if (_letterboxCanvas == null)
                return;

            Rect gameplay = GetGameplayViewport();
            SetPanelAnchors(_letterboxLeft, 0f, 0f, gameplay.x, 1f);
            SetPanelAnchors(_letterboxRight, gameplay.xMax, 0f, 1f, 1f);
            SetPanelAnchors(_letterboxTop, gameplay.x, gameplay.yMax, gameplay.xMax, 1f);
            SetPanelAnchors(_letterboxBottom, gameplay.x, 0f, gameplay.xMax, gameplay.y);
        }

        private static void SetPanelAnchors(Image panel, float minX, float minY,
            float maxX, float maxY)
        {
            if (panel == null)
                return;

            RectTransform rect = panel.rectTransform;
            rect.anchorMin = new Vector2(minX, minY);
            rect.anchorMax = new Vector2(maxX, maxY);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private Rect GetGameplayViewport()
        {
            int width = Screen.width;
            int height = Screen.height;
            if (width <= 0 || height <= 0)
                return new Rect(0f, 0f, 1f, 1f);

            float screenAspect = width / (float)height;
            if (screenAspect > GameplayAspect)
            {
                float viewportWidth = GameplayAspect / screenAspect;
                return new Rect((1f - viewportWidth) * 0.5f, 0f, viewportWidth, 1f);
            }

            float viewportHeight = screenAspect / GameplayAspect;
            return new Rect(0f, (1f - viewportHeight) * 0.5f, 1f, viewportHeight);
        }

        private Rect GetSplitViewport(bool isSecondViewport, bool split = true)
        {
            Rect gameplayViewport = GetGameplayViewport();
            if (!split)
                return gameplayViewport;

            float halfWidth = gameplayViewport.width * 0.5f;
            float x = gameplayViewport.x + (isSecondViewport ? halfWidth : 0f);
            return new Rect(x, gameplayViewport.y, halfWidth, gameplayViewport.height);
        }

        private void UpdateDividerLayout()
        {
            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;
            if (splitDivider == null)
                return;

            Rect gameplayViewport = GetGameplayViewport();
            float centerX = gameplayViewport.x + gameplayViewport.width * 0.5f;
            splitDivider.anchorMin = new Vector2(centerX, gameplayViewport.y);
            splitDivider.anchorMax = new Vector2(centerX, gameplayViewport.yMax);
            splitDivider.offsetMin = new Vector2(splitDivider.offsetMin.x, 0f);
            splitDivider.offsetMax = new Vector2(splitDivider.offsetMax.x, 0f);
        }

        private void PublishModeChanged(CameraViewMode previous, CameraViewMode next)
        {
            if (previous == next || !ServiceLocator.TryGet(out IEventBus eventBus))
                return;

            eventBus.Publish(new CameraModeChangedEvent(previous, next));
        }
    }
}
