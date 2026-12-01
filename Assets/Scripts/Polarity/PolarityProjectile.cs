using UnityEngine;

// Moves a pooled energy shot and routes the polarity damage and the contact feedback.
public class PolarityProjectile : MonoBehaviour
{
    [SerializeField] private Renderer projectileRenderer;
    [SerializeField, Min(1)] private int damage = 1;

    public Polarity ShotPolarity { get; private set; }

    private PolarityProjectilePool pool;
    private Vector3 direction;
    private float speed;
    private float radius;
    private float remainingLifetime;
    private LayerMask collisionMask;
    private bool targetsPlayer;
    private bool initialized;

    // Records the pool that owns this projectile.
    public void SetPool(PolarityProjectilePool owningPool)
    {
        pool = owningPool;
    }

    // Resets every per shot setting before a reused projectile is activated.
    public void Initialize(
        Polarity polarity,
        Vector3 travelDirection,
        float travelSpeed,
        float collisionRadius,
        float lifetime,
        LayerMask obstacleMask,
        Material material,
        bool isEnemyShot = false)
    {
        ShotPolarity = polarity;
        direction = travelDirection.normalized;
        speed = travelSpeed;
        radius = collisionRadius;
        remainingLifetime = lifetime;
        collisionMask = obstacleMask;
        targetsPlayer = isEnemyShot;

        if (projectileRenderer != null)
            projectileRenderer.sharedMaterial = material;

        initialized = true;
    }

    // Checks the entire movement segment before advancing the projectile.
    private void Update()
    {
        if (!initialized || Time.deltaTime <= 0f) return;

        remainingLifetime -= Time.deltaTime;
        if (remainingLifetime <= 0f)
        {
            Release();
            return;
        }

        // Preserves the existing overlap guard: no reliable contact point here.
        if (Physics.CheckSphere(
            transform.position, radius, collisionMask, QueryTriggerInteraction.Ignore))
        {
            Release();
            return;
        }

        float distance = speed * Time.deltaTime;
        if (Physics.SphereCast(
            transform.position, radius, direction, out RaycastHit hit,
            distance, collisionMask, QueryTriggerInteraction.Ignore))
        {
            HandleImpact(hit);
            return;
        }

        transform.position += direction * distance;
    }

    // Classifies the accepted damage separately from polarity blocking or contact.
    private void HandleImpact(RaycastHit hit)
    {
        ProjectileImpactKind kind = ProjectileImpactKind.Surface;
        Collider hitCollider = hit.collider;

        if (targetsPlayer)
        {
            PlayerHealth health = hitCollider.GetComponentInParent<PlayerHealth>();
            PlayerPolarity polarity = hitCollider.GetComponentInParent<PlayerPolarity>();

            if (health != null && polarity != null && !health.IsDefeated)
            {
                if (polarity.CurrentPolarity == ShotPolarity)
                {
                    kind = ProjectileImpactKind.Blocked;
                }
                else if (health.TryTakeDamage(damage))
                {
                    kind = ProjectileImpactKind.Damage;
                }
            }
        }
        else
        {
            EnemyPolarityHealth enemy =
                hitCollider.GetComponentInParent<EnemyPolarityHealth>();

            if (enemy != null && !enemy.IsDefeated)
            {
                // Captures the outcome before a fatal hit disables the enemy.
                kind = enemy.CurrentPolarity == ShotPolarity
                    ? ProjectileImpactKind.Blocked
                    : ProjectileImpactKind.Damage;
                enemy.ReceiveShot(ShotPolarity, damage);
            }
        }

        if (ProjectileImpactEffects.Instance != null)
            ProjectileImpactEffects.Instance.Play(hit.point, hit.normal, ShotPolarity, kind);

        Release();
    }

    // Lets the encounter cleanup reuse the same guarded pool return path as impacts.
    public void Despawn()
    {
        Release();
    }

    // Returns the projectile without affecting the independent impact visuals.
    private void Release()
    {
        if (!initialized) return;
        initialized = false;
        if (pool != null) pool.Return(this);
        else gameObject.SetActive(false);
    }

    // Prevents a disabled projectile from retaining an active simulation state.
    private void OnDisable()
    {
        initialized = false;
    }
}