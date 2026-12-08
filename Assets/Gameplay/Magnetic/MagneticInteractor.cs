/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Encontra e ativa o alvo magnético compatível mais próximo.
 */
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace SenacJam.Gameplay.Magnetic
{
    public sealed class MagneticInteractor : MonoBehaviour
    {
        [SerializeField] private MagneticColor sourceColor = MagneticColor.Red;
        [SerializeField, Min(0f)] private float interactionRadius = 2f;
        [SerializeField] private LayerMask targetLayers = ~0;
        [SerializeField] private Transform interactionOrigin;
        [SerializeField] private UnityEvent onInteractionSucceeded = new UnityEvent();

        public MagneticColor SourceColor => sourceColor;
        public float InteractionRadius => interactionRadius;

        public event Action<MagneticInteractionTarget> InteractionSucceeded;

        public bool TryInteract()
        {
            MagneticInteractionTarget target = FindClosestCompatibleTarget();
            if (target == null || !target.TryInteract(sourceColor))
                return false;

            onInteractionSucceeded.Invoke();
            InteractionSucceeded?.Invoke(target);
            return true;
        }

        public MagneticInteractionTarget FindClosestCompatibleTarget()
        {
            Vector3 origin = interactionOrigin != null ? interactionOrigin.position : transform.position;
            Collider[] colliders = Physics.OverlapSphere(origin, interactionRadius, targetLayers);
            MagneticInteractionTarget closestTarget = null;
            float closestDistance = float.PositiveInfinity;
            var visitedTargets = new HashSet<MagneticInteractionTarget>();

            for (int i = 0; i < colliders.Length; i++)
            {
                MagneticInteractionTarget target =
                    colliders[i].GetComponentInParent<MagneticInteractionTarget>();

                if (target == null
                    || !visitedTargets.Add(target)
                    || !target.IsAvailable
                    || !MagneticColorRules.CanInteract(sourceColor, target.RequiredColor))
                    continue;

                float distance = (target.transform.position - origin).sqrMagnitude;
                if (distance >= closestDistance)
                    continue;

                closestDistance = distance;
                closestTarget = target;
            }

            return closestTarget;
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 origin = interactionOrigin != null ? interactionOrigin.position : transform.position;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(origin, interactionRadius);
        }
    }
}
