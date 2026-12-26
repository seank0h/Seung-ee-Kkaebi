using UnityEngine;

namespace SeungeeKkaebi.Network
{
    /// <summary>Hides the gap between network updates by easing towards the newest received pose.</summary>
    public struct SmoothedPose
    {
        private const float Sharpness = 18f;
        private const float SnapDistance = 3f;

        private Vector3 targetPosition;
        private Quaternion targetRotation;

        public bool HasValue { get; private set; }
        public Vector3 Position { get; private set; }
        public Quaternion Rotation { get; private set; }

        public void SetTarget(Vector3 position, Quaternion rotation)
        {
            targetPosition = position;
            targetRotation = rotation;
            // Teleports and the first update must not slide across the map.
            if (!HasValue || (position - Position).sqrMagnitude > SnapDistance * SnapDistance)
            {
                Position = position;
                Rotation = rotation;
                HasValue = true;
            }
        }

        public void Advance(float deltaTime)
        {
            if (!HasValue)
                return;
            float t = 1f - Mathf.Exp(-Sharpness * deltaTime);
            Position = Vector3.Lerp(Position, targetPosition, t);
            Rotation = Quaternion.Slerp(Rotation, targetRotation, t);
        }

        public void ApplyTo(Transform target)
        {
            if (HasValue)
                target.SetPositionAndRotation(Position, Rotation);
        }
    }
}