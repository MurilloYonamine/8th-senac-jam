/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Testes de regressão da progressão e restauração da abertura.
 */
using NUnit.Framework;
using SenacJam.Core.Services.Save;
using SenacJam.Gameplay.OpeningSequence;
using UnityEditor;
using UnityEngine;

namespace SenacJam.Tests
{
    public sealed class OpeningSequenceTests
    {
        [Test]
        public void EtapaSemApresentacaoPodeAvancar()
        {
            OpeningSequenceDefinition definition = CreateDefinition("first", "second");
            GameObject owner = CreateController(definition);
            OpeningSequenceController controller =
                owner.GetComponent<OpeningSequenceController>();

            controller.Begin();

            Assert.That(controller.CurrentStageIndex, Is.EqualTo(2));
            Destroy(owner, definition);
        }

        [Test]
        public void ProgressoInvalidoERejeitado()
        {
            OpeningSequenceDefinition definition = CreateDefinition("first", "second");
            GameObject owner = CreateController(definition);
            OpeningSequenceController controller =
                owner.GetComponent<OpeningSequenceController>();
            var invalid = new OpeningSequenceSaveState
            {
                sequenceId = "opening-sequence-v1",
                currentStageIndex = 1,
                completedStageIds = new System.Collections.Generic.List<string>
                {
                    "unknown"
                }
            };

            Assert.That(controller.IsProgressValid(invalid), Is.False);
            Destroy(owner, definition);
        }

        [Test]
        public void RestoreProgressPodeSerExecutadoNovamente()
        {
            OpeningSequenceDefinition definition = CreateDefinition("first", "second");
            GameObject owner = CreateController(definition);
            OpeningSequenceController controller =
                owner.GetComponent<OpeningSequenceController>();
            var first = new OpeningSequenceSaveState
            {
                sequenceId = "opening-sequence-v1",
                currentStageIndex = 0
            };
            var second = new OpeningSequenceSaveState
            {
                sequenceId = "opening-sequence-v1",
                currentStageIndex = 1,
                completedStageIds = new System.Collections.Generic.List<string>
                {
                    "first"
                }
            };

            controller.RestoreProgress(first);
            controller.RestoreProgress(second);

            Assert.That(controller.CurrentStageIndex, Is.EqualTo(1));
            Destroy(owner, definition);
        }

        private static OpeningSequenceDefinition CreateDefinition(params string[] ids)
        {
            OpeningSequenceDefinition definition =
                ScriptableObject.CreateInstance<OpeningSequenceDefinition>();
            SerializedObject serialized = new SerializedObject(definition);
            serialized.FindProperty("sequenceId").stringValue = "opening-sequence-v1";
            SerializedProperty stages = serialized.FindProperty("stages");
            stages.arraySize = ids.Length;
            for (int i = 0; i < ids.Length; i++)
            {
                SerializedProperty stage = stages.GetArrayElementAtIndex(i);
                stage.FindPropertyRelative("id").stringValue = ids[i];
                stage.FindPropertyRelative("condition")
                    .FindPropertyRelative("type").enumValueIndex = 0;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        private static GameObject CreateController(OpeningSequenceDefinition definition)
        {
            GameObject owner = new GameObject("OpeningSequenceTests");
            OpeningSequenceController controller =
                owner.AddComponent<OpeningSequenceController>();
            SerializedObject serialized = new SerializedObject(controller);
            serialized.FindProperty("definition").objectReferenceValue = definition;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return owner;
        }

        private static void Destroy(GameObject owner, Object definition)
        {
            Object.DestroyImmediate(owner);
            Object.DestroyImmediate(definition);
        }
    }
}
