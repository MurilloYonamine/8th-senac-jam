/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Instrução curta de tutorial integrada ao ambiente.
 */
using TMPro;
using UnityEngine;

namespace SenacJam.UI.EnvironmentalText
{
    [RequireComponent(typeof(EnvironmentalTextAnimator))]
    public sealed class EnvironmentalTutorial : MonoBehaviour
    {
        [SerializeField] private TMP_Text command;
        [SerializeField] private TMP_Text instruction;
        [SerializeField] private EnvironmentalTextStyle style;
        [SerializeField] private string commandText;
        [TextArea(1, 3)] [SerializeField] private string instructionText;
        [SerializeField] private bool useColorOverride;
        [SerializeField] private Color tutorialColor = new Color(0.75f, 0.85f, 1f, 1f);
        [SerializeField] private Color fallbackColor = new Color(0.75f, 0.85f, 1f, 1f);

        public EnvironmentalTextAnimator Animator { get; private set; }

        private void Awake()
        {
            Animator = GetComponent<EnvironmentalTextAnimator>();
            Apply();
        }

        public void Configure(string commandValue, string instructionValue)
        {
            commandText = commandValue;
            instructionText = instructionValue;
            Apply();
        }

        public void Show()
        {
            if (Animator != null) Animator.Show();
        }

        public void Hide(bool deactivate = false)
        {
            if (Animator != null) Animator.Hide(deactivate);
        }

        public void SetPaused(bool paused)
        {
            if (Animator != null) Animator.SetPaused(paused);
        }

        private void Apply()
        {
            if (command == null || instruction == null)
            {
                TMP_Text[] texts = GetComponentsInChildren<TMP_Text>(true);
                if (texts.Length > 0) command ??= texts[0];
                if (texts.Length > 1) instruction ??= texts[1];
            }

            Color color = useColorOverride
                ? tutorialColor
                : style != null ? style.Color : fallbackColor;
            if (command != null)
            {
                command.text = commandText;
                command.color = color;
                if (style != null)
                {
                    command.fontSize = style.TutorialSize;
                    command.characterSpacing = style.CharacterSpacing;
                }
            }
            if (instruction != null)
            {
                instruction.text = instructionText;
                instruction.color = color;
                if (style != null)
                {
                    instruction.fontSize = style.TutorialSize;
                    instruction.characterSpacing = style.CharacterSpacing;
                }
            }
        }
    }
}
