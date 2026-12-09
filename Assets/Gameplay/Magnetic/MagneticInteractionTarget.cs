/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Representa um objeto que pode responder a um magnetismo de cor.
 */
using System;
using UnityEngine;

namespace SenacJam.Gameplay.Magnetic
{
    public sealed class MagneticInteractionTarget : MonoBehaviour
    {
        [SerializeField] private MagneticColor requiredColor = MagneticColor.Red;
        [SerializeField] private bool consumeOnInteraction;
        private bool _instantPermanentInteraction;

        public MagneticColor RequiredColor => requiredColor;
        public bool IsInstantInteraction => _instantPermanentInteraction;
        public bool IsAvailable => isActiveAndEnabled &&
            (!_consumed || !consumeOnInteraction) &&
            _activeInteractor == null;

        public event Action<MagneticInteractionTarget> Interacted;
        public event Action<MagneticInteractionTarget> InteractionEnded;

        private bool _consumed;
        private MagneticInteractor _activeInteractor;

        public void ConfigureInstantPermanentInteraction()
        {
            _instantPermanentInteraction = true;
            consumeOnInteraction = true;
        }

        public bool TryInteract(MagneticInteractor interactor, MagneticColor sourceColor)
        {
            if (interactor == null || !IsAvailable ||
                !MagneticColorRules.CanInteract(sourceColor, requiredColor))
                return false;

            if (_instantPermanentInteraction)
                _consumed = true;
            else
            {
                if (consumeOnInteraction)
                    _consumed = true;
                _activeInteractor = interactor;
            }
            Interacted?.Invoke(this);
            return true;
        }

        public void EndInteraction(MagneticInteractor interactor)
        {
            if (_activeInteractor != interactor)
                return;

            _activeInteractor = null;
            InteractionEnded?.Invoke(this);
        }

        public void ResetInteraction()
        {
            if (!_instantPermanentInteraction)
                _consumed = false;
        }
    }
}
