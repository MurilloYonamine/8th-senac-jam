/*
 * Author: Murillo Gomes Yonamine
 * Date: 08/12/2026
 * Description: Controla a janela de duração da união entre os robôs A e V.
 */
using UnityEngine;

namespace SenacJam.Gameplay.Robots
{
    public sealed class RobotCombinationSession
    {
        public bool IsCombined { get; private set; }
        public float RemainingTime { get; private set; }
        public float Duration { get; }
        public float MaxCombineDistance { get; }

        public RobotCombinationSession(float duration, float maxCombineDistance)
        {
            Duration = Mathf.Max(0f, duration);
            MaxCombineDistance = Mathf.Max(0f, maxCombineDistance);
        }

        public bool TryCombine(float distance)
        {
            if (IsCombined || distance > MaxCombineDistance)
                return false;

            IsCombined = true;
            RemainingTime = Duration;
            return true;
        }

        public bool Tick(float deltaTime)
        {
            if (!IsCombined)
                return false;

            RemainingTime = Mathf.Max(0f, RemainingTime - Mathf.Max(0f, deltaTime));
            if (RemainingTime > 0f)
                return false;

            Separate();
            return true;
        }

        public void Separate()
        {
            IsCombined = false;
            RemainingTime = 0f;
        }
    }
}
