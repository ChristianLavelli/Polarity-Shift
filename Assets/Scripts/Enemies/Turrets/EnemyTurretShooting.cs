using UnityEngine;

// Aims a stationary turret and fires slow polarity shots at the player.
[RequireComponent(typeof(EnemyPolarityHealth))]
public partial class EnemyTurretShooting : MonoBehaviour
{
    [SerializeField] private Transform firePoint;
    [SerializeField] private Transform[] additionalFirePoints;
    [SerializeField] private Transform player;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PolarityProjectilePool projectilePool;

    [SerializeField] private Material positiveMaterial;
    [SerializeField] private Material negativeMaterial;
    [SerializeField] private LayerMask collisionMask;

    [SerializeField, Min(0.1f)] private float shotsPerSecond = 0.75f;
    [SerializeField, Min(0f)] private float initialDelay = 1f;
    [SerializeField, Min(0.1f)] private float projectileSpeed = 4f;
    [SerializeField, Min(0.01f)] private float projectileRadius = 0.08f;
    [SerializeField, Min(0.1f)] private float projectileLifetime = 5f;
    [SerializeField, Min(0.1f)] private float firingRange = 12f;
    [SerializeField] private Transform aimingPivot;

    [Header("Sight and memory")]
    [SerializeField, Range(1f, 360f)] private float detectionAngle = 120f;
    [SerializeField] private LayerMask sightObstacleMask = 1;
    [SerializeField, Min(0.1f)] private float trackingRange = 20f;
    [SerializeField, Min(0.1f)] private float targetMemoryDuration = 8f;

    [Header("Idle scanning")]
    [SerializeField, Range(0f, 180f)] private float scanHalfAngle = 90f;
    [SerializeField, Min(1f)] private float scanTurnSpeed = 45f;
    [SerializeField, Min(0f)] private float scanHoldMinimum = 1.5f;
    [SerializeField, Min(0f)] private float scanHoldMaximum = 3f;

    [Header("Combat aiming")]
    [SerializeField, Min(1f)] private float combatTurnSpeed = 90f;
    [SerializeField, Range(0.1f, 15f)] private float firingAimTolerance = 2f;

    private EnemyPolarityHealth enemyHealth;

    // Caches the component that defines the turret's health and polarity.
    private void Awake()
    {
        enemyHealth = GetComponent<EnemyPolarityHealth>();
    }

    // Starts idle and listens for fresh hits, including blocked shots from behind.
    private void OnEnable()
    {
        enemyHealth.Damaged += HandleAlert;
        enemyHealth.ShotBlocked += HandleAlert;

        engaged = false;
        hasKnownPosition = false;
        visualContact = false;
        nextShotTime = Time.time + initialDelay;
        nextFirePointIndex = 0;
        // Holds the current heading briefly before scanning or resuming a scan.
        scanHolding = true;
        scanHoldUntil = Time.time + GetScanHoldDuration();
    }

    // Coordinates scanning, perception, aiming and firing in their existing order.
    private void LateUpdate()
    {
        if (Time.timeScale == 0f ||
            firePoint == null ||
            player == null ||
            playerHealth == null ||
            playerHealth.IsDefeated ||
            projectilePool == null ||
            enemyHealth.IsDefeated)
        {
            return;
        }

        Transform currentFirePoint = GetCurrentFirePoint();

        if (currentFirePoint == null)
        {
            AdvanceFirePoint();
            return;
        }

        Transform pivot = aimingPivot != null
            ? aimingPivot
            : transform;

        if (!engaged || (GeneralAlarm.IsActive && !visualContact && !hasKnownPosition))
            UpdateIdleScan(pivot);

        Vector3 muzzleForward = Vector3.ProjectOnPlane(
            currentFirePoint.forward,
            Vector3.up);

        if (muzzleForward.sqrMagnitude < 0.001f)
            return;

        bool canSeePlayer = UpdateAwareness(
            pivot,
            currentFirePoint,
            muzzleForward);

        // A stationary turret keeps aiming at its own last sighting while memory lasts.
        // Actual visibility is still required before firing.

        if (!engaged || !hasKnownPosition)
            return;

        if (!AimAtRememberedPosition(pivot, muzzleForward))
            return;

        if (!canSeePlayer || Time.time < nextShotTime)
            return;

        nextShotTime = Time.time + 1f / shotsPerSecond;

        if (HasClearShot(currentFirePoint))
        {
            Fire(currentFirePoint);
            AdvanceFirePoint();
        }
    }

    // Unsubscribes from hit alerts and clears the turret's combat memory.
    private void OnDisable()
    {
        if (enemyHealth != null)
        {
            enemyHealth.Damaged -= HandleAlert;
            enemyHealth.ShotBlocked -= HandleAlert;
        }

        engaged = false;
        hasKnownPosition = false;
        visualContact = false;
    }
}