/*
 * Description: Área de encaixe para uma carga magnética de cor compatível.
 */
using System;
using SenacJam.Core.Services.Save;
using UnityEngine;

namespace SenacJam.Gameplay.Magnetic
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider))]
    public sealed class MagneticSocket : MonoBehaviour
    {
        [SerializeField] private MagneticColor acceptedColor = MagneticColor.Red;
        [SerializeField] private Transform snapPoint;

        public event Action<MagneticCargo> CargoAccepted;
        public MagneticColor AcceptedColor => acceptedColor;
        public Transform SnapPoint => snapPoint != null ? snapPoint : transform;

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
                CargoAccepted?.Invoke(cargo);
        }
    }
}
