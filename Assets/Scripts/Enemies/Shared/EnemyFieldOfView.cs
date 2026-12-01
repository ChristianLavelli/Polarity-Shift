using UnityEngine;

// Tests a horizontal viewing cone using the observer's actual forward direction.
internal static class EnemyFieldOfView
{
    internal static bool Contains(
        Vector3 forward,
        Vector3 toTarget,
        float fullAngle)
    {
        forward.y = 0f;
        toTarget.y = 0f;

        if (toTarget.sqrMagnitude < 0.000001f)
            return true;

        if (forward.sqrMagnitude < 0.000001f)
            return false;

        float halfAngle =
            Mathf.Clamp(fullAngle, 1f, 360f) * 0.5f;

        float minimumDot =
            Mathf.Cos(halfAngle * Mathf.Deg2Rad);

        return Vector3.Dot(
            forward.normalized,
            toTarget.normalized) >= minimumDot - 0.000001f;
    }
}