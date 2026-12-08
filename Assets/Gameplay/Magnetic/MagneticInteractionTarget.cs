/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Representa um objeto que pode responder a um magnetismo de cor.
 */
using System;
using UnityEngine;
using UnityEngine.Events;

namespace SenacJam.Gameplay.Magnetic
{
    public sealed class MagneticInteractionTarget : MonoBehaviour
    {
        [SerializeField] private MagneticColor requiredColor = MagneticColor.Red;
        [SerializeField] private bool consumeOnInteraction;
        [SerializeField] private UnityEvent onInteracted = new UnityEvent();

        public MagneticColor RequiredColor => requiredColor;
        public bool IsAvailable => isActiveAndEnabled && (!_consumed || !consumeOnInteraction);

        public event Action<MagneticInteractionTarget> Interacted;

        private bool _consumed;

        public bool TryInteract(MagneticColor sourceColor)
        {
            if (!IsAvailable || !MagneticColorRules.CanInteract(sourceColor, requiredColor))
                return false;

            if (consumeOnInteraction)
                _consumed = true;

            onInteracted.Invoke();
            Interacted?.Invoke(this);
            return true;
        }

        public void ResetInteraction()
        {
            _consumed = false;
        }
    }
}
