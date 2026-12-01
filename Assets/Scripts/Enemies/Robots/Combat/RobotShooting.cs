using UnityEngine;
using UnityEngine.Animations.Rigging;

// Fires polarity shots when the combat controller and animated hand permit it.
[RequireComponent(typeof(EnemyPolarityHealth))]
[RequireComponent(typeof(RobotCoverBehaviour))]
public class RobotShooting : MonoBehaviour
{
    [SerializeField] private Transform firePoint;
    [SerializeField] private Transform player;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private Rig shootingRig;
    [SerializeField] private PolarityProjectilePool projectilePool;

    [SerializeField] private Material positiveMaterial;
    [SerializeField] private Material negativeMaterial;
    [SerializeField] private LayerMask collisionMask;

    [SerializeField, Min(0.1f)] private float shotsPerSecond = 1.5f;
    [SerializeField, Min(0.1f)] private float projectileSpeed = 5f;
    [SerializeField, Min(0.01f)] private float projectileRadius = 0.08f;
    [SerializeField, Min(0.1f)] private float projectileLifetime = 5f;
    [SerializeField, Range(0f, 90f)] private float maximumAimAngle = 10f;

    private EnemyPolarityHealth enemyHealth;
    private RobotCoverBehaviour coverBehaviour;
    private float nextShotTime;

    private void Awake()
    {
        enemyHealth = GetComponent<EnemyPolarityHealth>();
        coverBehaviour = GetComponent<RobotCoverBehaviour>();
    }

    private void OnEnable()
    {
        nextShotTime = Time.time;
    }

    // Tests physical firing clearance without requiring the robot to be aimed.
    public bool HasFiringLane()
    {
        return firePoint != null && player != null &&
            playerHealth != null && !playerHealth.IsDefeated &&
            HasClearShot(out _, false);
    }

    private void LateUpdate()
    {
        if (Time.timeScale == 0f ||
            enemyHealth.IsDefeated ||
            !coverBehaviour.isActiveAndEnabled ||
            !coverBehaviour.CanShoot ||
            firePoint == null || player == null ||
            playerHealth == null || playerHealth.IsDefeated ||
            shootingRig == null || shootingRig.weight < 0.999f ||
            projectilePool == null || Time.time < nextShotTime)
            return;

        if (!HasClearShot(out Vector3 shotDirection)) return;
        nextShotTime = Time.time + 1f / shotsPerSecond;
        Fire(shotDirection);
    }

    // Shooting still requires aiming, muzzle clearance and the player as first hit.
    private bool HasClearShot(out Vector3 shotDirection, bool requireAim = true)
    {
        shotDirection = Vector3.zero;
        Vector3 toPlayer = player.position - firePoint.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.0001f) return false;
        shotDirection = toPlayer.normalized;

        Vector3 facing = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
        if (requireAim && Vector3.Angle(facing, shotDirection) > maximumAimAngle)
            return false;

        Vector3 origin = transform.position;
        origin.y = firePoint.position.y;
        if (Physics.CheckSphere(origin, projectileRadius, collisionMask, QueryTriggerInteraction.Ignore) ||
            Physics.CheckSphere(firePoint.position, projectileRadius, collisionMask, QueryTriggerInteraction.Ignore))
            return false;

        Vector3 muzzleOffset = firePoint.position - origin;
        if (muzzleOffset.sqrMagnitude > 0.0001f &&
            Physics.SphereCast(origin, projectileRadius, muzzleOffset.normalized,
                out _, muzzleOffset.magnitude, collisionMask, QueryTriggerInteraction.Ignore))
            return false;

        if (!Physics.SphereCast(firePoint.position, projectileRadius, shotDirection,
            out RaycastHit hit, toPlayer.magnitude, collisionMask, QueryTriggerInteraction.Ignore))
            return false;

        return hit.collider.GetComponentInParent<PlayerHealth>() == playerHealth;
    }

    // Keeps the projectile's direction, polarity, speed and lifetime behaviour unchanged.
    private void Fire(Vector3 shotDirection)
    {
        Polarity polarity = enemyHealth.CurrentPolarity;
        Material material = polarity == Polarity.Positive ? positiveMaterial : negativeMaterial;
        Vector3 toPlayer = player.position - firePoint.position;
        toPlayer.y = 0f;
        float travelTime = toPlayer.magnitude / Mathf.Max(0.1f, projectileSpeed);
        float shotLifetime = Mathf.Max(projectileLifetime, travelTime + 0.5f);

        projectilePool.Spawn(
            firePoint.position, Quaternion.LookRotation(shotDirection, Vector3.up),
            polarity, shotDirection, projectileSpeed, projectileRadius,
            shotLifetime, collisionMask, material, true);
    }
}