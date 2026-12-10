/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Dados configuráveis de uma etapa da abertura.
 */
using System;
using UnityEngine;

namespace SenacJam.Gameplay.OpeningSequence
{
    [Serializable]
    public sealed class OpeningStage
    {
        [SerializeField] private string id;
        [SerializeField] private string internalName;
        [TextArea(1, 3)] [SerializeField] private string tutorialText;
        [SerializeField] private string tutorialCommand;
        [SerializeField] private string tutorialCommandKeyboard;
        [SerializeField] private string tutorialCommandGamepad;
        [SerializeField] private string creditRole;
        [SerializeField] private string creditName;
        [SerializeField] private OpeningStageCondition condition;
        [SerializeField, Min(0f)] private float minimumPresentationTime = 3f;
        [SerializeField] private bool waitForMinimumPresentation;

        public string Id => id;
        public string InternalName => internalName;
        public string TutorialText => tutorialText;
        public string TutorialCommand => tutorialCommand;
        public string GetTutorialCommand(bool gamepad) =>
            gamepad && !string.IsNullOrWhiteSpace(tutorialCommandGamepad)
                ? tutorialCommandGamepad
                : !gamepad && !string.IsNullOrWhiteSpace(tutorialCommandKeyboard)
                    ? tutorialCommandKeyboard
                    : tutorialCommand;
        public string CreditRole => creditRole;
        public string CreditName => creditName;
        public OpeningStageCondition Condition => condition;
        public float MinimumPresentationTime => minimumPresentationTime;
        public bool WaitForMinimumPresentation => waitForMinimumPresentation;
    }
}
