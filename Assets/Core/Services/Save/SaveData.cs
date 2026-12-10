/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: DTO versionado que representa um snapshot completo do mundo.
 */
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SenacJam.Core.Services.Save
{
    [Serializable]
    public sealed class SaveData
    {
        public int saveVersion = 1;
        public string gameVersion = "0.1.0";
        public string sceneId;
        public string lastSavedAtUtc;
        public bool isGameCompleted;
        public bool creditsSeen;
        public RobotSaveState robotA = new RobotSaveState();
        public RobotSaveState robotV = new RobotSaveState();
        public List<string> collectedPartIds = new List<string>();
        public List<string> activatedLeverIds = new List<string>();
        public List<string> permanentlyOpenedDoorIds = new List<string>();
        public List<string> pressedPressureButtonIds = new List<string>();
        public List<CargoSaveState> magneticCargo = new List<CargoSaveState>();
        public bool objectiveCompleted;
        public bool finalButtonsActivated;
        public OpeningSequenceSaveState openingSequence = new OpeningSequenceSaveState();

        public static SaveData CreateInitial(string sceneId)
        {
            return new SaveData
            {
                sceneId = sceneId,
                lastSavedAtUtc = DateTime.UtcNow.ToString("O")
            };
        }
    }

    [Serializable]
    public sealed class OpeningSequenceSaveState
    {
        public string sequenceId;
        public int currentStageIndex;
        public List<string> completedStageIds = new List<string>();
        public List<string> satisfiedConditions = new List<string>();
        public float distanceA;
        public float distanceV;
        public bool isCompleted;
    }

    [Serializable]
    public sealed class RobotSaveState
    {
        public string identity;
        public Vector3Data position;
        public QuaternionData rotation;
        public bool valid;
    }

    [Serializable]
    public sealed class CargoSaveState
    {
        public string identity;
        public Vector3Data position;
        public QuaternionData rotation;
        public string socketId;
        public int routeIndex;
        public bool accepted;
        public bool valid;
    }

    [Serializable]
    public struct Vector3Data
    {
        public float x;
        public float y;
        public float z;

        public Vector3Data(Vector3 value)
        {
            x = value.x;
            y = value.y;
            z = value.z;
        }

        public Vector3 ToVector3() => new Vector3(x, y, z);
        public bool IsFinite => IsFiniteValue(x) && IsFiniteValue(y) && IsFiniteValue(z);

        private static bool IsFiniteValue(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }

    [Serializable]
    public struct QuaternionData
    {
        public float x;
        public float y;
        public float z;
        public float w;

        public QuaternionData(Quaternion value)
        {
            x = value.x;
            y = value.y;
            z = value.z;
            w = value.w;
        }

        public Quaternion ToQuaternion() => new Quaternion(x, y, z, w);
        public bool IsFinite => IsFiniteValue(x) && IsFiniteValue(y)
            && IsFiniteValue(z) && IsFiniteValue(w);

        private static bool IsFiniteValue(float value) =>
            !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
