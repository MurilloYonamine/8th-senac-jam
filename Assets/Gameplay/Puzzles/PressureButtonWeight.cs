using SenacJam.Gameplay.Magnetic;
using UnityEngine;

namespace SenacJam.Gameplay.Puzzles
{
    /// <summary>Marks a body (for example a box) as a colored, valid pressure-button occupant.</summary>
    public sealed class PressureButtonWeight : MonoBehaviour
    {
        [SerializeField] private MagneticColor color = MagneticColor.Blue;
        public MagneticColor Color => color;
    }
}
