using UnityEngine;

// Handles rotation and aiming readiness without owning a Unity update callback.
internal sealed class RobotFacing
{
    private readonly Transform root;
    internal RobotFacing(Transform root) { this.root = root; }

    // Measures the actual rotation for the stationary turning blend tree.
    internal float Tick(bool useCover, Vector3 coverFacing, Transform lookTarget,
        Vector3 velocity, float rotationSpeed, Vector3? lookPosition = null)
    {
        Vector3 previous = root.forward;
        Vector3 direction = useCover ? coverFacing :
            lookPosition.HasValue ? lookPosition.Value - root.position :
            lookTarget != null ? lookTarget.position - root.position : velocity;
        direction.y = 0f;
        if (direction.sqrMagnitude >= 0.001f)
            root.rotation = Quaternion.RotateTowards(root.rotation,
                Quaternion.LookRotation(direction), rotationSpeed * Time.deltaTime);

        return Time.deltaTime > 0f ?
            Vector3.SignedAngle(previous, root.forward, Vector3.up) / Time.deltaTime : 0f;
    }

    // Preserves the existing ten degree shooting preparation tolerance.
    internal bool IsAimedAt(Transform target)
    {
        if (target == null) return false;
        return IsAimedAt(target.position);
    }

    internal bool IsAimedAt(Vector3 targetPosition)
    {
        Vector3 direction = targetPosition - root.position;
        direction.y = 0f;
        return direction.sqrMagnitude <= 0.001f || Vector3.Angle(root.forward, direction) <= 10f;
    }
}