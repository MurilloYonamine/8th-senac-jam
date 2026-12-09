/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Identificador estável de uma entidade persistente da cena.
 */
using System;
using UnityEngine;

namespace SenacJam.Core.Services.Save
{
    [DisallowMultipleComponent]
    public sealed class SaveableEntity : MonoBehaviour
    {
        [SerializeField] private string persistentId;

        public string PersistentId => persistentId;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(persistentId))
                persistentId = Guid.NewGuid().ToString("N");
        }
    }
}
