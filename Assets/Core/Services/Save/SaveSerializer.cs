/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Serializa e valida os DTOs de persistência.
 */
using System;
using UnityEngine;

namespace SenacJam.Core.Services.Save
{
    public static class SaveSerializer
    {
        public const int CurrentVersion = 1;

        public static string Serialize(SaveData data)
        {
            if (!Validate(data, out string error))
                throw new InvalidOperationException(error);

            data.lastSavedAtUtc = DateTime.UtcNow.ToString("O");
            return JsonUtility.ToJson(data, true);
        }

        public static bool TryDeserialize(string json, out SaveData data, out string error)
        {
            data = null;
            error = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Save vazio.";
                return false;
            }

            try
            {
                data = JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception exception)
            {
                error = $"JSON inválido: {exception.Message}";
                return false;
            }

            return Validate(data, out error);
        }

        public static SaveData Clone(SaveData source)
        {
            if (source == null)
                return null;
            string json = Serialize(source);
            if (!TryDeserialize(json, out SaveData clone, out string error))
                throw new InvalidOperationException(error);
            return clone;
        }

        public static bool Validate(SaveData data, out string error)
        {
            error = null;
            if (data == null) { error = "Dados ausentes."; return false; }
            if (data.saveVersion != CurrentVersion)
            {
                error = $"Versão de save incompatível: {data.saveVersion}.";
                return false;
            }
            if (string.IsNullOrWhiteSpace(data.sceneId))
            {
                error = "Cena do save ausente.";
                return false;
            }
            data.collectedPartIds ??= new System.Collections.Generic.List<string>();
            data.activatedLeverIds ??= new System.Collections.Generic.List<string>();
            data.permanentlyOpenedDoorIds ??= new System.Collections.Generic.List<string>();
            data.magneticCargo ??= new System.Collections.Generic.List<CargoSaveState>();
            data.pressedPressureButtonIds ??= new System.Collections.Generic.List<string>();
            if (!IsValidRobot(data.robotA) || !IsValidRobot(data.robotV))
            {
                error = "Posição de robô inválida.";
                return false;
            }

            return true;
        }

        private static bool IsValidRobot(RobotSaveState robot)
        {
            return robot != null && (!robot.valid ||
                (robot.position.IsFinite && robot.rotation.IsFinite));
        }
    }
}
