/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Centraliza as regras de compatibilidade magnética.
 */
namespace SenacJam.Gameplay.Magnetic
{
    public static class MagneticColorRules
    {
        public static bool CanInteract(MagneticColor sourceColor, MagneticColor targetColor)
        {
            return sourceColor != MagneticColor.None
                && targetColor != MagneticColor.None
                && sourceColor == targetColor;
        }
    }
}
