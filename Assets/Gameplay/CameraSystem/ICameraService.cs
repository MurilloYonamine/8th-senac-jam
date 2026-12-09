/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Contrato mínimo para integração de gameplay e câmera.
 */
using UnityEngine;

namespace SenacJam.Gameplay.CameraSystem
{
    public interface ICameraService
    {
        CameraViewMode CurrentMode { get; }
        CameraZone CurrentZoneA { get; }
        CameraZone CurrentZoneV { get; }
        bool TryGetMovementBasis(CameraRobotSlot slot, out Vector3 forward, out Vector3 right);
        void SetZoneEvaluationSuspended(bool suspended);
        void RegisterSubject(CameraSubject subject);
        void UnregisterSubject(CameraSubject subject);
        void SetCombined(bool combined);
        void SetSubject(CameraRobotSlot slot, Transform subject);
        void RebuildAfterWorldRestore();
    }
}
