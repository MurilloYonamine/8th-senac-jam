/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Ferramentas de validação e acesso aos arquivos de progresso.
 */
using System.Collections.Generic;
using System.IO;
using SenacJam.Core.Services.Save;
using UnityEditor;
using UnityEngine;

namespace SenacJam.EditorTools
{
    public static class SavePersistenceTools
    {
        [MenuItem("Tools/Senac Jam/Save/Validate Persistent IDs")]
        public static void ValidatePersistentIds()
        {
            SaveableEntity[] entities = Object.FindObjectsByType<SaveableEntity>(
                FindObjectsSortMode.None);
            var ids = new HashSet<string>();
            int errors = 0;
            foreach (SaveableEntity entity in entities)
            {
                if (string.IsNullOrWhiteSpace(entity.PersistentId) || !ids.Add(entity.PersistentId))
                {
                    Debug.LogError($"[SaveService] ID vazio ou duplicado: {entity.name}", entity);
                    errors++;
                }
            }

            Debug.Log($"[SaveService] IDs verificados: {entities.Length}; erros: {errors}.");
        }

        [MenuItem("Tools/Senac Jam/Save/Open Save Folder")]
        public static void OpenSaveFolder()
        {
            string path = Application.persistentDataPath;
            Directory.CreateDirectory(path);
            EditorUtility.RevealInFinder(path);
        }
    }
}
