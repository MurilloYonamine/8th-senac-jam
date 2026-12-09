/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Asset orientado a dados que define a ordem da abertura.
 */
using System.Collections.Generic;
using UnityEngine;

namespace SenacJam.Gameplay.OpeningSequence
{
    [CreateAssetMenu(fileName = "OpeningSequenceDefinition",
        menuName = "Senac Jam/Opening Sequence/Definition")]
    public sealed class OpeningSequenceDefinition : ScriptableObject
    {
        [SerializeField] private string sequenceId = "opening-sequence-v1";
        [SerializeField] private List<OpeningStage> stages = new List<OpeningStage>();

        public string SequenceId => sequenceId;
        public IReadOnlyList<OpeningStage> Stages => stages;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(sequenceId))
                Debug.LogError("Opening sequence ID ausente.", this);

            var ids = new HashSet<string>();
            for (int i = 0; i < stages.Count; i++)
            {
                OpeningStage stage = stages[i];
                if (stage == null)
                {
                    Debug.LogError($"Etapa de abertura ausente no índice {i}.", this);
                    continue;
                }

                if (string.IsNullOrWhiteSpace(stage.Id))
                {
                    Debug.LogError($"ID ausente na etapa de abertura {i}.", this);
                    continue;
                }

                if (!ids.Add(stage.Id))
                    Debug.LogError($"Opening stage ID duplicado: {stage.Id}", this);
            }
        }
    }
}
