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

        public bool CanCombine(float distance)
        {
            return !IsCombined && distance <= MaxCombineDistance;
        }

        public bool BeginCombine()
        {
            if (IsCombined)
                return false;

            IsCombined = true;
            RemainingTime = Duration;
            return true;
        }

        public bool TryCombine(float distance)
        {
            return CanCombine(distance) && BeginCombine();
        }

        public bool Tick(float deltaTime)
        {
            if (!IsCombined)
                return false;

            RemainingTime = Mathf.Max(0f, RemainingTime - Mathf.Max(0f, deltaTime));
            return RemainingTime <= 0f;
        }

        public void Separate()
        {
            IsCombined = false;
            RemainingTime = 0f;
        }

        public void RestoreCombined(float remainingTime)
        {
            IsCombined = true;
            RemainingTime = Mathf.Clamp(remainingTime, 0f, Duration);
        }
    }
}
