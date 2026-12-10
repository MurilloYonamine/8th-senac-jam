/*
 * Description: Área de encaixe para uma carga magnética de cor compatível.
 */
using System;
using SenacJam.Core.Services.Save;
using SenacJam.Gameplay.Puzzles;
using UnityEngine;
using UnityEngine.Events;

namespace SenacJam.Gameplay.Magnetic
{
    [Serializable]
    public sealed class MagneticCargoSocketEvent : UnityEvent<MagneticCargo> { }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class MagneticSocket : MonoBehaviour
    {
        [SerializeField] private MagneticColor acceptedColor = MagneticColor.Red;
        [SerializeField] private Transform snapPoint;
        [SerializeField] private PuzzleDoor[] doorsRequiredForRelease = Array.Empty<PuzzleDoor>();

        [Header("Integração")]
        [SerializeField] private MagneticCargoSocketEvent onCargoAccepted =
            new MagneticCargoSocketEvent();

        public event Action<MagneticCargo> CargoAccepted;
        public MagneticColor AcceptedColor => acceptedColor;
        public Transform SnapPoint => snapPoint != null ? snapPoint : transform;
        public bool CanRelease => Array.TrueForAll(doorsRequiredForRelease, door => door != null && door.IsOpen);

        public string PersistentId
        {
            get
            {
                SaveableEntity entity = GetComponent<SaveableEntity>();
                return entity != null ? entity.PersistentId : null;
            }
        }

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerStay(Collider other)
        {
            MagneticCargo cargo = other.GetComponentInParent<MagneticCargo>();
            if (cargo != null && cargo.TryAcceptDestination(SnapPoint, acceptedColor))
            {
                onCargoAccepted.Invoke(cargo);
                CargoAccepted?.Invoke(cargo);
            }
        }
    }
}
