/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Liga uma etapa aos textos ambientais posicionados na cena.
 */
using SenacJam.UI.EnvironmentalText;
using UnityEngine;

namespace SenacJam.Gameplay.OpeningSequence
{
    public sealed class OpeningStagePresentation : MonoBehaviour
    {
        [SerializeField] private string stageId;
        [SerializeField] private EnvironmentalCredit credit;
        [SerializeField] private EnvironmentalTutorial tutorial;

        public string StageId => stageId;

        public void Show(OpeningStage stage)
        {
            if (credit != null)
            {
                credit.Configure(stage.CreditRole, stage.CreditName);
                credit.Show();
            }
            if (tutorial != null)
            {
                tutorial.Configure(stage.TutorialCommand, stage.TutorialText);
                tutorial.Show();
            }
        }

        public void Hide()
        {
            credit?.Hide();
            tutorial?.Hide();
        }

        public void SetPaused(bool paused)
        {
            credit?.SetPaused(paused);
            tutorial?.SetPaused(paused);
        }
    }
}
