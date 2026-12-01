using UnityEngine;

// Supplies barrel based sight to the wreck observer without changing the combat aiming.
public partial class EnemyTurretShooting
{
    internal bool TryGetWreckView(out Vector3 origin, out Vector3 forward,
        out float range, out float angle, out LayerMask mask)
    {
        Transform muzzle = firePoint;
        origin = muzzle != null ? muzzle.position : transform.position;
        forward = muzzle != null ? muzzle.forward : transform.forward;
        range = firingRange;
        angle = detectionAngle;
        mask = sightObstacleMask;
        return muzzle != null;
    }
}
