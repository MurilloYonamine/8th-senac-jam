/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Serializa e valida os DTOs de persistência.
 */
using System;
using System.Collections.Generic;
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
            data.openingSequence ??= new OpeningSequenceSaveState();
            if (!IsValidRobot(data.robotA) || !IsValidRobot(data.robotV))
            {
                error = "Posição de robô inválida.";
                return false;
            }
            if (!ValidateUniqueIds(data.collectedPartIds, "peças", out error) ||
                !ValidateUniqueIds(data.activatedLeverIds, "alavancas", out error) ||
                !ValidateUniqueIds(data.permanentlyOpenedDoorIds, "portas", out error) ||
                !ValidateUniqueIds(data.pressedPressureButtonIds, "botões", out error))
                return false;

            var cargoIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (CargoSaveState cargo in data.magneticCargo)
            {
                if (cargo == null || string.IsNullOrWhiteSpace(cargo.identity) ||
                    !cargoIds.Add(cargo.identity) || !IsValidCargo(cargo))
                {
                    error = "Carga magnética inválida.";
                    return false;
                }
                if (cargo.accepted && string.IsNullOrWhiteSpace(cargo.socketId))
                {
                    error = "Carga aceita sem socket.";
                    return false;
                }
            }

            return true;
        }

        private static bool ValidateUniqueIds(List<string> ids, string label, out string error)
        {
            error = null;
            var unique = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in ids)
                if (string.IsNullOrWhiteSpace(id) || !unique.Add(id))
                {
                    error = $"IDs duplicados ou vazios em {label}.";
                    return false;
                }
            return true;
        }

        private static bool IsValidRobot(RobotSaveState robot)
        {
            return robot != null && (!robot.valid ||
                (robot.position.IsFinite && IsValidRotation(robot.rotation) &&
                 robot.position.ToVector3().sqrMagnitude <= 100000000f));
        }

        private static bool IsValidRotation(QuaternionData rotation)
        {
            if (!rotation.IsFinite) return false;
            float magnitude = rotation.x * rotation.x + rotation.y * rotation.y +
                rotation.z * rotation.z + rotation.w * rotation.w;
            return magnitude > 0.0001f && magnitude < 1.21f;
        }

        private static bool IsValidCargo(CargoSaveState cargo)
        {
            return cargo.valid && cargo.position.IsFinite &&
                   cargo.rotation.IsFinite && IsValidRotation(cargo.rotation);
        }
    }
}
