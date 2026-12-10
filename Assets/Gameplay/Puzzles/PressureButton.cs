using System.Collections.Generic;
using System;
using SenacJam.Core.Services.Save;
using SenacJam.Gameplay.Magnetic;
using UnityEngine;
using UnityEngine.Events;

namespace SenacJam.Gameplay.Puzzles
{
    /// <summary>Attach to a trigger collider; one accepted occupant is enough to hold its doors open.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class PressureButton : MonoBehaviour
    {
        [SerializeField] private MagneticColor requiredColor = MagneticColor.Blue;
        [SerializeField] private GameObject requiredOccupant;
        [SerializeField] private PuzzleDoor[] doors;
        [SerializeField] private UnityEvent onPressed;
        [SerializeField] private UnityEvent onReleased;

        private readonly HashSet<GameObject> _occupants = new HashSet<GameObject>();
        private readonly Dictionary<Collider, GameObject> _trackedColliders =
            new Dictionary<Collider, GameObject>();
        private Collider _trigger;
        private bool _isPressed;
        private bool _restoring;

        public bool IsPressed => _isPressed;
        public int OccupantCount => _occupants.Count;
        public string PersistentId => GetComponent<SaveableEntity>()?.PersistentId;
        public event Action Pressed;
        public event Action Released;
        public event Action<PressureButton> PressedWith;
        public event Action<PressureButton> ReleasedWith;

        private void Awake()
        {
            _trigger = GetComponent<Collider>();
            if (_trigger != null)
                _trigger.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            TrackCollider(other);
            ReconcileOccupants();
        }

        private void OnTriggerExit(Collider other)
        {
            _trackedColliders.Remove(other);
            ReconcileOccupants();
        }

        private void OnTriggerStay(Collider other)
        {
            // Track incompatible bodies too, so a later color/fusion change is observed.
            TrackCollider(other);
            ReconcileOccupants();
        }

        private void Update()
        {
            // Trigger exits are not guaranteed when a collider is disabled or destroyed.
            ReconcileOccupants();
        }

        private void TrackCollider(Collider other)
        {
            if (other == null)
                return;

            GameObject weight = ResolveWeight(other);
            if (weight != null && HasWeightIdentity(weight))
                _trackedColliders[other] = weight;
        }

        private static GameObject ResolveWeight(Collider other)
        {
            if (other == null) return null;
            if (other.attachedRigidbody != null) return other.attachedRigidbody.gameObject;
            return other.transform.root.gameObject;
        }

        private static bool HasWeightIdentity(GameObject weight)
        {
            return weight.GetComponentInChildren<PressureButtonWeight>() != null ||
                   weight.GetComponentInParent<MagneticInteractor>() != null;
        }

        private bool Accepts(GameObject weight)
        {
            if (requiredOccupant != null && weight != requiredOccupant)
                return false;
            PressureButtonWeight markedWeight = weight.GetComponentInChildren<PressureButtonWeight>();
            if (markedWeight != null)
                return markedWeight.isActiveAndEnabled &&
                       MagneticColorRules.CanInteract(markedWeight.Color, requiredColor);

            MagneticInteractor interactor = weight.GetComponentInParent<MagneticInteractor>();
            if (interactor == null || !interactor.isActiveAndEnabled)
                return false;

            MagneticColor color = interactor.IsCombined ? MagneticColor.Purple : interactor.SourceColor;
            return MagneticColorRules.CanInteract(color, requiredColor);
        }

        private void ReconcileOccupants()
        {
            List<Collider> staleColliders = null;
            _occupants.Clear();

            foreach (KeyValuePair<Collider, GameObject> entry in _trackedColliders)
            {
                Collider collider = entry.Key;
                GameObject weight = entry.Value;
                if (collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy ||
                    weight == null || !weight.activeInHierarchy)
                {
                    if (staleColliders == null) staleColliders = new List<Collider>();
                    staleColliders.Add(collider);
                    continue;
                }

                if (!Accepts(weight))
                    continue;

                _occupants.Add(weight);
            }

            if (staleColliders != null)
                foreach (Collider collider in staleColliders)
                    _trackedColliders.Remove(collider);

            SetPressed(_occupants.Count > 0);
        }

        private void SetPressed(bool pressed)
        {
            if (_isPressed == pressed)
                return;

            _isPressed = pressed;
            PuzzleDoor[] targets = doors ?? System.Array.Empty<PuzzleDoor>();
            foreach (PuzzleDoor door in targets)
                if (door != null) door.SetPressureSource(this, pressed);

            if (_restoring)
                return;
            if (pressed)
            {
                onPressed?.Invoke();
                Pressed?.Invoke();
                PressedWith?.Invoke(this);
            }
            else
            {
                onReleased?.Invoke();
                Released?.Invoke();
                ReleasedWith?.Invoke(this);
            }
        }

        public void RestorePressed()
        {
            _restoring = true;
            _isPressed = false;
            _trackedColliders.Clear();
            _occupants.Clear();
            if (_trigger == null)
                _trigger = GetComponent<Collider>();
            if (_trigger != null)
            {
                Bounds bounds = _trigger.bounds;
                Collider[] colliders = Physics.OverlapBox(
                    bounds.center, bounds.extents, Quaternion.identity,
                    ~0, QueryTriggerInteraction.Collide);
                foreach (Collider collider in colliders)
                {
                    if (collider == null || collider == _trigger)
                        continue;
                    GameObject weight = ResolveWeight(collider);
                    if (weight != null && HasWeightIdentity(weight))
                        _trackedColliders[collider] = weight;
                }
            }
            ReconcileOccupants();
            _restoring = false;
        }

        private void OnDisable()
        {
            SetPressed(false);
            _trackedColliders.Clear();
            _occupants.Clear();
        }
    }
}
