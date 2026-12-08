/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Movimenta e acopla os robôs A e V por tempo limitado.
 */
using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace SenacJam.Gameplay.Robots
{
    public sealed class RobotCombinationController : MonoBehaviour
    {
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private Transform robotA;
        [SerializeField] private Transform robotV;
        [SerializeField, Min(0f)] private float moveSpeed = 3f;
        [SerializeField, Min(0f)] private float combineDistance = 2f;
        [SerializeField, Min(0f)] private float combineDuration = 15f;
        [SerializeField] private UnityEvent onCombined = new UnityEvent();
        [SerializeField] private UnityEvent onSeparated = new UnityEvent();

        public bool IsCombined => _session != null && _session.IsCombined;
        public float RemainingCombineTime => _session != null ? _session.RemainingTime : 0f;

        public event Action Combined;
        public event Action Separated;

        private InputAction _moveA;
        private InputAction _moveV;
        private InputAction _combine;
        private InputActionMap _playerMap;
        private RobotCombinationSession _session;

        private void Awake()
        {
            _session = new RobotCombinationSession(combineDuration, combineDistance);
            ConfigureInputActions();
        }

        private void OnEnable()
        {
            if (_playerMap != null)
                _playerMap.Enable();
        }

        private void OnDisable()
        {
            if (_playerMap != null)
                _playerMap.Disable();
        }

        private void Update()
        {
            bool shouldSkipUpdate = robotA == null || robotV == null || _session == null;
            if (shouldSkipUpdate)
                return;

            if (_session.IsCombined)
                MoveRobot(robotA, _moveA);
            else
            {
                MoveRobot(robotA, _moveA);
                MoveRobot(robotV, _moveV);
            }

            if (_combine != null && _combine.WasPressedThisFrame())
                ToggleCombination();

            if (_session.Tick(Time.deltaTime))
                SeparateRobots();
        }

        public void Configure(InputActionAsset actions, Transform robotATransform, Transform robotVTransform)
        {
            if (_playerMap != null)
                _playerMap.Disable();

            inputActions = actions;
            robotA = robotATransform;
            robotV = robotVTransform;
            ConfigureInputActions();

            if (isActiveAndEnabled && _playerMap != null)
                _playerMap.Enable();
        }

        public bool TryCombine()
        {
            bool hasRobots = robotA != null && robotV != null && _session != null;
            if (!hasRobots)
                return false;

            float distance = Vector3.Distance(robotA.position, robotV.position);
            if (!_session.TryCombine(distance))
                return false;

            robotV.SetParent(robotA, true);
            onCombined.Invoke();
            Combined?.Invoke();
            return true;
        }

        public void Separate()
        {
            if (_session == null || !_session.IsCombined)
                return;

            _session.Separate();
            SeparateRobots();
        }

        private void ToggleCombination()
        {
            if (_session.IsCombined)
                Separate();
            else
                TryCombine();
        }

        private void SeparateRobots()
        {
            if (robotV != null)
                robotV.SetParent(null, true);

            onSeparated.Invoke();
            Separated?.Invoke();
        }

        private void ConfigureInputActions()
        {
            if (inputActions == null)
                return;

            _playerMap = inputActions.FindActionMap("Player", true);
            _moveA = _playerMap.FindAction("MoveA", true);
            _moveV = _playerMap.FindAction("MoveV", true);
            _combine = _playerMap.FindAction("Combine", true);
        }

        private void MoveRobot(Transform robot, InputAction moveAction)
        {
            if (moveAction == null)
                return;

            Vector3 input = moveAction.ReadValue<Vector3>();
            Vector3 movement = new Vector3(input.x, 0f, input.y + input.z);
            if (movement.sqrMagnitude > 1f)
                movement.Normalize();

            robot.position += movement * moveSpeed * Time.deltaTime;
        }
    }
}
