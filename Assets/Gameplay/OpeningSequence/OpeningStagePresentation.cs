/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Liga uma etapa aos textos ambientais posicionados na cena.
 */
using System;
using SenacJam.UI.EnvironmentalText;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SenacJam.Gameplay.OpeningSequence
{
    public sealed class OpeningStagePresentation : MonoBehaviour
    {
        [SerializeField] private string stageId;
        [SerializeField] private EnvironmentalCredit credit;
        [SerializeField] private EnvironmentalTutorial tutorial;
        [Tooltip("Região opcional que precisa estar ativa antes de iniciar os textos.")]
        [SerializeField] private OpeningStageTrigger activationRegion;

        public string StageId => stageId;
        public bool HasActivationRegion => activationRegion != null;
        public bool IsVisibleForStage { get; private set; }
        public event Action<OpeningStagePresentation> VisibilityChanged;

        private OpeningStage _activeStage;

        private void Awake()
        {
            if (activationRegion == null)
                return;

            activationRegion.RegionEntered += OnActivationRegionEntered;
            activationRegion.RegionExited += OnActivationRegionExited;
        }

        private void OnDestroy()
        {
            if (activationRegion == null)
                return;

            activationRegion.RegionEntered -= OnActivationRegionEntered;
            activationRegion.RegionExited -= OnActivationRegionExited;
        }

        public void Show(OpeningStage stage)
        {
            _activeStage = stage;
            if (!CanShow())
            {
                HideVisuals();
                return;
            }

            ShowVisuals(stage);
        }

        public void Hide()
        {
            _activeStage = null;
            HideVisuals();
        }

        public void SetPaused(bool paused)
        {
            credit?.SetPaused(paused);
            tutorial?.SetPaused(paused);
        }

        private bool CanShow() =>
            activationRegion == null || activationRegion.IsSatisfied;

        private void OnActivationRegionEntered(OpeningStageTrigger trigger)
        {
            if (_activeStage != null)
                ShowVisuals(_activeStage);
        }

        private void OnActivationRegionExited(OpeningStageTrigger trigger)
        {
            if (activationRegion != null)
                HideVisuals();
        }

        private void ShowVisuals(OpeningStage stage)
        {
            if (credit != null)
            {
                credit.Configure(stage.CreditRole, stage.CreditName);
                credit.Show();
            }
            if (tutorial != null)
            {
                tutorial.Configure(
                    stage.GetTutorialCommand(Gamepad.current != null),
                    stage.TutorialText);
                tutorial.Show();
            }

            if (IsVisibleForStage)
                return;

            IsVisibleForStage = true;
            VisibilityChanged?.Invoke(this);
        }

        private void HideVisuals()
        {
            credit?.Hide();
            tutorial?.Hide();

            if (!IsVisibleForStage)
                return;

            IsVisibleForStage = false;
            VisibilityChanged?.Invoke(this);
        }
    }
}
