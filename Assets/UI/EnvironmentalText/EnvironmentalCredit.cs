/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Crédito cinematográfico projetado sobre uma superfície do cenário.
 */
using TMPro;
using UnityEngine;

namespace SenacJam.UI.EnvironmentalText
{
    [RequireComponent(typeof(EnvironmentalTextAnimator))]
    public sealed class EnvironmentalCredit : MonoBehaviour
    {
        [SerializeField] private TMP_Text role;
        [SerializeField] private TMP_Text name;
        [SerializeField] private EnvironmentalTextStyle style;
        [SerializeField] private string roleText;
        [SerializeField] private string nameText;
        [SerializeField] private bool useColorOverride;
        [SerializeField] private Color creditColor = Color.white;

        public EnvironmentalTextAnimator Animator { get; private set; }

        private void Awake()
        {
            Animator = GetComponent<EnvironmentalTextAnimator>();
            Apply();
        }

        public void Configure(string roleValue, string nameValue)
        {
            roleText = roleValue;
            nameText = nameValue;
            Apply();
        }

        public void Show()
        {
            if (Animator != null) Animator.Show();
        }

        public void Hide(bool deactivate = false)
        {
            if (Animator != null) Animator.Hide(deactivate);
        }

        public void SetPaused(bool paused)
        {
            if (Animator != null) Animator.SetPaused(paused);
        }

        private void Apply()
        {
            if (role == null || name == null)
            {
                TMP_Text[] texts = GetComponentsInChildren<TMP_Text>(true);
                if (texts.Length > 0) role ??= texts[0];
                if (texts.Length > 1) name ??= texts[1];
            }

            if (role != null)
            {
                role.text = roleText;
                if (style != null)
                {
                    role.color = useColorOverride ? creditColor : style.Color;
                    role.fontSize = style.RoleSize;
                    role.characterSpacing = style.CharacterSpacing;
                }
            }
            if (name != null)
            {
                name.text = nameText;
                if (style != null)
                {
                    name.color = useColorOverride ? creditColor : style.Color;
                    name.fontSize = style.NameSize;
                    name.characterSpacing = style.CharacterSpacing;
                }
            }
        }
    }
}
