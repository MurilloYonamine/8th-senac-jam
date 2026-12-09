/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Detecta a entrada dos robôs em uma região de progressão.
 */
using System.Collections.Generic;
using System;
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

        private readonly Dictionary<RobotMovement, HashSet<Collider>> _robotColliders =
            new Dictionary<RobotMovement, HashSet<Collider>>();
        private Collider _collider;
        private bool _wasSatisfied;

        public string RegionId => regionId;
        public OpeningRegionRequirement Requirement => requirement;
        public bool IsSatisfied => IsSatisfiedInternal();
        public event Action<OpeningStageTrigger> RegionEntered;
        public event Action<OpeningStageTrigger> RegionExited;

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
                AddCollider(robot, other);
            Evaluate();
        }

        private void OnTriggerStay(Collider other)
        {
            RobotMovement robot = other.GetComponentInParent<RobotMovement>();
            if (robot != null)
                AddCollider(robot, other);
            Evaluate();
        }

        private void OnTriggerExit(Collider other)
        {
            RobotMovement robot = other.GetComponentInParent<RobotMovement>();
            if (robot != null && _robotColliders.TryGetValue(robot, out HashSet<Collider> colliders))
            {
                colliders.Remove(other);
                if (colliders.Count == 0)
                    _robotColliders.Remove(robot);
            }
            Evaluate();
        }

        private void Evaluate()
        {
            bool satisfied = IsSatisfiedInternal();
            if (!satisfied)
            {
                if (_wasSatisfied)
                    RegionExited?.Invoke(this);
                _wasSatisfied = false;
                return;
            }

            if (!_wasSatisfied)
            {
                _wasSatisfied = true;
                RegionEntered?.Invoke(this);
                controller?.NotifyRegionEntered(regionId, requirement);
            }
        }

        private bool IsSatisfiedInternal()
        {
            bool hasA = false;
            bool hasV = false;
            foreach (RobotMovement robot in _robotColliders.Keys)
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
                    return controller.IsCombined && hasA && hasV;
                default:
                    return hasA || hasV;
            }
        }

        private void AddCollider(RobotMovement robot, Collider collider)
        {
            if (!_robotColliders.TryGetValue(robot, out HashSet<Collider> colliders))
            {
                colliders = new HashSet<Collider>();
                _robotColliders.Add(robot, colliders);
            }
            colliders.Add(collider);
        }

        private void OnDisable()
        {
            _robotColliders.Clear();
            _wasSatisfied = false;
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
