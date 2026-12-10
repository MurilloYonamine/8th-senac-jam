/*
 * Autor: Murillo Gomes Yonamine
 * Data: 09/12/2026
 * Descrição: Configura a identidade visual dos textos ambientais.
 */
using UnityEngine;

namespace SenacJam.UI.EnvironmentalText
{
    [CreateAssetMenu(fileName = "EnvironmentalTextStyle",
        menuName = "Senac Jam/Opening Sequence/Environmental Text Style")]
    public sealed class EnvironmentalTextStyle : ScriptableObject
    {
        [SerializeField] private Color color = new Color(0.9f, 0.92f, 0.95f, 1f);
        [SerializeField, Min(0f)] private float characterSpacing = 2f;
        [SerializeField, Min(0f)] private float roleSize = 0.28f;
        [SerializeField, Min(0f)] private float nameSize = 0.42f;
        [SerializeField, Min(0f)] private float tutorialSize = 0.3f;

        public Color Color => color;
        public float CharacterSpacing => characterSpacing;
        public float RoleSize => roleSize;
        public float NameSize => nameSize;
        public float TutorialSize => tutorialSize;
    }
}
