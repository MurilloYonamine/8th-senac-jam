/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Define as condições de progressão da abertura cinematográfica.
 */
using System;
using UnityEngine;

namespace SenacJam.Gameplay.OpeningSequence
{
    public enum OpeningStageConditionType
    {
        None,
        EnterRegion,
        MoveA,
        MoveV,
        MoveBoth,
        MagneticA,
        MagneticV,
        MagneticAV,
        LeverActivated,
        PressureButtonPressed,
        DoorOpened,
        CombineAV
    }

    public enum OpeningRegionRequirement
    {
        AnyRobot,
        RobotA,
        RobotV,
        BothRobots,
        CombinedAV
    }

    [Serializable]
    public sealed class OpeningStageCondition
    {
        [SerializeField] private OpeningStageConditionType type;
        [SerializeField] private string targetId;
        [SerializeField] private OpeningRegionRequirement regionRequirement =
            OpeningRegionRequirement.AnyRobot;
        [SerializeField, Min(0f)] private float requiredDistance = 2f;

        public OpeningStageConditionType Type => type;
        public string TargetId => targetId;
        public OpeningRegionRequirement RegionRequirement => regionRequirement;
        public float RequiredDistance => requiredDistance;

        public bool IsAutomatic => type == OpeningStageConditionType.None;
    }
}
