using UnityEngine;

namespace SenacJam.Gameplay.Robots
{
    [DisallowMultipleComponent]
    public sealed class RobotPartCollectible : MonoBehaviour
    {
        [SerializeField] private string partId;
        [SerializeField] private RobotObjectiveProgress progress;
        [SerializeField] private Transform robotA;
        [SerializeField] private Transform robotV;

        private bool _collected;

        private void OnTriggerEnter(Collider other)
        {
            if (_collected || progress == null || other == null || !IsRobotCollider(other))
                return;

            if (progress.CollectPart(partId))
            {
                _collected = true;
                gameObject.SetActive(false);
            }
        }

        private bool IsRobotCollider(Collider other)
        {
            Transform entrant = other.attachedRigidbody != null
                ? other.attachedRigidbody.transform
                : other.transform;
            return BelongsTo(entrant, robotA) || BelongsTo(entrant, robotV);
        }

        private static bool BelongsTo(Transform entrant, Transform robot)
        {
            return robot != null && entrant != null
                && (entrant == robot || entrant.IsChildOf(robot));
        }
    }
}
