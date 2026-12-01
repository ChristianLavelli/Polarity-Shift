using System.Collections.Generic;
using UnityEngine;

// Owns the reusable projectiles for the player's and the enemy's shooting.
public class PolarityProjectilePool : MonoBehaviour
{
    [SerializeField] private PolarityProjectile projectilePrefab;
    [SerializeField, Min(0)] private int initialSize = 24;

    private readonly Queue<PolarityProjectile> available = new();
    private readonly HashSet<PolarityProjectile> active = new();

    // Creates an initial reserve before the gameplay begins.
    private void Awake()
    {
        for (int i = 0; i < initialSize; i++)
        {
            PolarityProjectile projectile = CreateProjectile();

            if (projectile == null)
            {
                break;
            }

            available.Enqueue(projectile);
        }
    }

    // Creates another reusable projectile when the reserve is exhausted.
    private PolarityProjectile CreateProjectile()
    {
        if (projectilePrefab == null)
        {
            return null;
        }

        PolarityProjectile projectile = Instantiate(
            projectilePrefab,
            transform);

        projectile.SetPool(this);
        projectile.gameObject.SetActive(false);

        return projectile;
    }

    // Configures an inactive projectile before making it visible and active.
    public void Spawn(
        Vector3 position,
        Quaternion rotation,
        Polarity polarity,
        Vector3 direction,
        float speed,
        float radius,
        float lifetime,
        LayerMask collisionMask,
        Material material,
        bool isEnemyShot = false)
    {
        PolarityProjectile projectile = null;

        while (available.Count > 0 && projectile == null)
        {
            projectile = available.Dequeue();
        }

        if (projectile == null)
        {
            projectile = CreateProjectile();
        }

        if (projectile == null)
        {
            return;
        }

        projectile.transform.SetPositionAndRotation(position, rotation);

        projectile.Initialize(
            polarity,
            direction,
            speed,
            radius,
            lifetime,
            collisionMask,
            material,
            isEnemyShot);

        active.Add(projectile);
        projectile.gameObject.SetActive(true);
    }

    // Returns a projectile only once, preventing duplicate queue entries.
    public void Return(PolarityProjectile projectile)
    {
        if (projectile == null || !active.Remove(projectile))
        {
            return;
        }

        projectile.gameObject.SetActive(false);
        available.Enqueue(projectile);
    }
}