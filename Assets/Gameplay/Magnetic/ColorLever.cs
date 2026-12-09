/*
 * Description: Alavanca magnética de ativação permanente com feedback visual.
 */
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace SenacJam.Gameplay.Magnetic
{
    [RequireComponent(typeof(MagneticInteractionTarget))]
    public sealed class ColorLever : MonoBehaviour
    {
        [Header("Feedback")]
        [SerializeField] private Transform leverHandle;
        [SerializeField] private Vector3 activatedLocalEulerAngles = new Vector3(-35f, 0f, 0f);
        [SerializeField, Min(0f)] private float animationDuration = 0.35f;
        [SerializeField] private Light confirmationLight;
        [SerializeField] private Color confirmationColor = Color.green;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip activationClip;

        [Header("Integração")]
        [SerializeField] private UnityEvent onActivated = new UnityEvent();

        private MagneticInteractionTarget _target;
        private Coroutine _animation;
        private bool _activated;

        public bool IsActivated => _activated;
        public event System.Action Activated;

        /// <summary>
        /// Restaura o estado sem emitir eventos, áudio ou autosave.
        /// </summary>
        public void RestoreActivated()
        {
            _activated = true;
            _target ??= GetComponent<MagneticInteractionTarget>();
            _target?.RestoreConsumed();
            if (_animation != null)
                StopCoroutine(_animation);
            if (leverHandle != null)
                leverHandle.localRotation = Quaternion.Euler(activatedLocalEulerAngles);
            if (confirmationLight != null)
            {
                confirmationLight.color = confirmationColor;
                confirmationLight.enabled = true;
            }
        }

        public void RestoreActivated()
        {
            _activated = true;
            if (_animation != null)
                StopCoroutine(_animation);
            if (leverHandle != null)
                leverHandle.localRotation = Quaternion.Euler(activatedLocalEulerAngles);
            if (confirmationLight != null)
            {
                confirmationLight.color = confirmationColor;
                confirmationLight.enabled = true;
            }
            if (_target == null)
                _target = GetComponent<MagneticInteractionTarget>();
            _target?.RestoreConsumed();
        }

        private void Awake()
        {
            _target = GetComponent<MagneticInteractionTarget>();
            _target.ConfigureInstantPermanentInteraction();
        }

        private void OnEnable()
        {
            if (_target == null)
                _target = GetComponent<MagneticInteractionTarget>();
            _target.ConfigureInstantPermanentInteraction();
            _target.Interacted += OnInteracted;
        }

        private void OnDisable()
        {
            if (_target != null)
                _target.Interacted -= OnInteracted;
        }

        private void OnInteracted(MagneticInteractionTarget target)
        {
            if (_activated)
                return;

            _activated = true;
            if (_animation != null)
                StopCoroutine(_animation);
            if (leverHandle != null)
                _animation = StartCoroutine(AnimateHandle());
            if (confirmationLight != null)
            {
                confirmationLight.color = confirmationColor;
                confirmationLight.enabled = true;
            }
            if (audioSource != null && activationClip != null)
                audioSource.PlayOneShot(activationClip);
            onActivated.Invoke();
            Activated?.Invoke();
        }

        private IEnumerator AnimateHandle()
        {
            Quaternion start = leverHandle.localRotation;
            Quaternion end = Quaternion.Euler(activatedLocalEulerAngles);
            if (animationDuration <= 0f)
            {
                leverHandle.localRotation = end;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < animationDuration)
            {
                elapsed += Time.deltaTime;
                leverHandle.localRotation = Quaternion.Slerp(start, end, Mathf.Clamp01(elapsed / animationDuration));
                yield return null;
            }
            leverHandle.localRotation = end;
            _animation = null;
        }
    }
}
