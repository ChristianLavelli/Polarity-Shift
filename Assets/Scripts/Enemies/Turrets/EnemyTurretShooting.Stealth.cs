using UnityEngine;

// Exposes the live turret awareness and the barrel direction without changing its AI.
public partial class EnemyTurretShooting
{
    public bool IsEngaged => engaged;

    public Vector3 StealthForward => firePoint != null
        ? firePoint.forward
        : aimingPivot != null ? aimingPivot.forward : transform.forward;
}
