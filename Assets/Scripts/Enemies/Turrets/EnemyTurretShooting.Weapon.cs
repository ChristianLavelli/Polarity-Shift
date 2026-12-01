using UnityEngine;

// Owns the barrel's selection, firing timing and projectile launch checks.
public partial class EnemyTurretShooting
{
    private float nextShotTime;
    private int nextFirePointIndex;

    // Selects the next barrel, keeping the original fire point as the first.
    private Transform GetCurrentFirePoint()
    {
        if (nextFirePointIndex == 0)
        {
            return firePoint;
        }

        return additionalFirePoints[nextFirePointIndex - 1];
    }

    // Advances only after a shot has actually been fired.
    private void AdvanceFirePoint()
    {
        int additionalCount = additionalFirePoints != null
            ? additionalFirePoints.Length
            : 0;

        nextFirePointIndex =
            (nextFirePointIndex + 1) % (additionalCount + 1);
    }

    // Checks the muzzle path and requires the player to be the first obstruction.
    private bool HasClearShot(Transform firePoint)
    {
        Vector3 origin = transform.position;
        origin.y = firePoint.position.y;

        Vector3 muzzleOffset = firePoint.position - origin;

        if (Physics.CheckSphere(
            firePoint.position,
            projectileRadius,
            collisionMask,
            QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        if (muzzleOffset.sqrMagnitude > 0.0001f &&
            Physics.SphereCast(
                origin,
                projectileRadius,
                muzzleOffset.normalized,
                out _,
                muzzleOffset.magnitude,
                collisionMask,
                QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        Vector3 targetPosition = player.position;
        targetPosition.y = firePoint.position.y;

        Vector3 toPlayer = targetPosition - firePoint.position;

        if (toPlayer.sqrMagnitude < 0.0001f)
        {
            return false;
        }

        if (!Physics.SphereCast(
            firePoint.position,
            projectileRadius,
            toPlayer.normalized,
            out RaycastHit hit,
            toPlayer.magnitude,
            collisionMask,
            QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        return hit.collider.GetComponentInParent<PlayerHealth>()
            == playerHealth;
    }

    // Creates a shot whose direction and polarity remain fixed after firing.
    private void Fire(Transform firePoint)
    {
        Polarity polarity = enemyHealth.CurrentPolarity;

        Material material = polarity == Polarity.Positive
            ? positiveMaterial
            : negativeMaterial;

        // Gives retaliation shots enough travel time to reach a distant player.
        float shotLifetime = projectileLifetime;

        if (engaged)
        {
            Vector3 toPlayer = player.position - firePoint.position;
            toPlayer.y = 0f;

            float travelTime =
                toPlayer.magnitude / Mathf.Max(0.1f, projectileSpeed);

            shotLifetime = Mathf.Max(
                projectileLifetime,
                travelTime + 0.5f);
        }

        projectilePool.Spawn(
        firePoint.position,
        firePoint.rotation,
        polarity,
        firePoint.forward,
        projectileSpeed,
        projectileRadius,
        shotLifetime,
        collisionMask,
        material,
        true);
    }
}