using System;
using UnityEngine;

// Selects one nearby enemy in front and rejects the hits through intervening geometry.
internal sealed class PlayerMeleeHit
{
    private readonly PlayerMelee owner;
    private Collider[] enemies = new Collider[16];
    private Collider[] obstacles = new Collider[16];

    // Keeps the hit settings on the original Inspector component.
    internal PlayerMeleeHit(PlayerMelee owner)
    {
        this.owner = owner;
    }

    // Applies the damage once to the nearest currently accessible enemy.
    internal void Apply()
    {
        Vector3 origin = owner.transform.position +
            Vector3.up * owner.HitHeight;

        int count = FindEnemies(origin);
        EnemyPolarityHealth selected = null;
        float nearestDistance = float.PositiveInfinity;

        for (int i = 0; i < count; i++)
        {
            Collider candidate = enemies[i];

            if (candidate == null)
                continue;

            EnemyPolarityHealth health =
                candidate.GetComponentInParent<EnemyPolarityHealth>();

            if (health == null || !health.isActiveAndEnabled || health.IsDefeated)
                continue;

            if (Mathf.Abs(
                    health.transform.position.y - owner.transform.position.y)
                > owner.MaximumHeightDifference)
            {
                continue;
            }

            Vector3 point = candidate.ClosestPoint(origin);
            float distance = (point - origin).sqrMagnitude;

            if (distance >= nearestDistance)
                continue;

            Vector3 direction = point - origin;
            direction.y = 0f;

            if (direction.sqrMagnitude > 0.0001f &&
                !EnemyFieldOfView.Contains(
                    owner.transform.forward, direction, owner.AttackAngle))
            {
                continue;
            }

            if (!HasClearAccess(origin, point, health.transform))
                continue;

            selected = health;
            nearestDistance = distance;
        }

        if (selected != null)
            selected.TryReceiveMeleeDamage(owner.Damage);
    }

    // Grows the query buffer when needed instead of silently omitting the nearby colliders.
    private int FindEnemies(Vector3 origin)
    {
        while (true)
        {
            int count = Physics.OverlapSphereNonAlloc(
                origin,
                owner.AttackRange,
                enemies,
                owner.EnemyMask,
                QueryTriggerInteraction.Ignore);

            if (count < enemies.Length)
                return count;

            Array.Resize(ref enemies, enemies.Length * 2);
        }
    }

    // Checks a thin capsule so an obstruction at the beginning of the path also blocks.
    private bool HasClearAccess(Vector3 origin, Vector3 point, Transform target)
    {
        int count;

        while (true)
        {
            count = Physics.OverlapCapsuleNonAlloc(
                origin,
                point,
                0.03f,
                obstacles,
                owner.ObstacleMask,
                QueryTriggerInteraction.Ignore);

            if (count < obstacles.Length)
                break;

            Array.Resize(ref obstacles, obstacles.Length * 2);
        }

        for (int i = 0; i < count; i++)
        {
            Collider obstacle = obstacles[i];

            if (obstacle == null ||
                obstacle.transform.IsChildOf(owner.transform) ||
                obstacle.transform.IsChildOf(target))
            {
                continue;
            }

            return false;
        }

        return true;
    }
}