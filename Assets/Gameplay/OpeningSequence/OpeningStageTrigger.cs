/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Detecta a entrada dos robôs em uma região de progressão.
 */
using System.Collections.Generic;
using SenacJam.Gameplay.CameraSystem;
using SenacJam.Gameplay.Robots;
using UnityEngine;

namespace SenacJam.Gameplay.OpeningSequence
{
    [RequireComponent(typeof(Collider))]
    public sealed class OpeningStageTrigger : MonoBehaviour
    {
        [SerializeField] private string regionId;
        [SerializeField] private OpeningSequenceController controller;
        [SerializeField] private OpeningRegionRequirement requirement =
            OpeningRegionRequirement.AnyRobot;

        private readonly HashSet<RobotMovement> _robots = new HashSet<RobotMovement>();
        private Collider _collider;

        public string RegionId => regionId;
        public OpeningRegionRequirement Requirement => requirement;

        private void Awake()
        {
            _collider = GetComponent<Collider>();
            _collider.isTrigger = true;
            controller ??= FindFirstObjectByType<OpeningSequenceController>();
        }

        private void OnTriggerEnter(Collider other)
        {
            RobotMovement robot = other.GetComponentInParent<RobotMovement>();
            if (robot != null)
                _robots.Add(robot);
            Evaluate();
        }

        private void OnTriggerStay(Collider other)
        {
            RobotMovement robot = other.GetComponentInParent<RobotMovement>();
            if (robot != null)
                _robots.Add(robot);
            Evaluate();
        }

        private void OnTriggerExit(Collider other)
        {
            RobotMovement robot = other.GetComponentInParent<RobotMovement>();
            if (robot != null)
                _robots.Remove(robot);
        }

        private void Evaluate()
        {
            if (controller == null || !IsSatisfied())
                return;

            controller.NotifyRegionEntered(regionId, requirement);
        }

        private bool IsSatisfied()
        {
            bool hasA = false;
            bool hasV = false;
            foreach (RobotMovement robot in _robots)
            {
                if (robot == null) continue;
                if (robot.Slot == CameraRobotSlot.A) hasA = true;
                if (robot.Slot == CameraRobotSlot.V) hasV = true;
            }

            switch (requirement)
            {
                case OpeningRegionRequirement.RobotA:
                    return hasA;
                case OpeningRegionRequirement.RobotV:
                    return hasV;
                case OpeningRegionRequirement.BothRobots:
                    return hasA && hasV;
                case OpeningRegionRequirement.CombinedAV:
                    return controller.IsCombined;
                default:
                    return hasA || hasV;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Collider trigger = _collider != null ? _collider : GetComponent<Collider>();
            if (trigger == null) return;
            Gizmos.color = new Color(0.7f, 0.2f, 0.9f, 0.3f);
            Gizmos.matrix = transform.localToWorldMatrix;
            if (trigger is BoxCollider box)
                Gizmos.DrawCube(box.center, box.size);
            else
                Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
        }
    }
}
