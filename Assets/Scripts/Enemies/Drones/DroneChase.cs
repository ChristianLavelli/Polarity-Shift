using UnityEngine;
using UnityEngine.AI;

// Pursues the observed player's positions before releasing the movement back to the patrol.
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(EnemyPolarityHealth))]
public class DroneChase : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField, Min(0.1f)] private float detectionRange = 6f;
    [SerializeField, Min(0.05f)] private float repathInterval = 0.2f;
    [SerializeField, Range(1f, 360f)] private float detectionAngle = 120f;

    [Header("Sight and memory")]
    [SerializeField] private LayerMask sightObstacleMask = 1;
    [SerializeField, Min(0.1f)] private float sightHeight = 0.45f;
    [SerializeField, Min(0.1f)] private float trackingRange = 20f;
    [SerializeField, Min(0.1f)] private float targetMemoryDuration = 8f;

    private NavMeshAgent agent;
    private EnemyPolarityHealth enemyHealth;
    private EnemySightHeightLimit sightHeightLimit;
    private readonly RobotVisibility visibility = new();

    private Vector3 lastKnownPosition;
    private float lastEvidenceTime;
    private float nextRepathTime;
    private bool hasKnownPosition;
    private int alarmClearVersion;
    private bool hitPending;

    public bool HasVisualContact { get; private set; }
    internal float WreckSightHeight => sightHeight;
    internal float WreckSightRange => detectionRange;
    internal float WreckSightAngle => detectionAngle;
    internal LayerMask WreckSightMask => sightObstacleMask;
    internal Vector3 SearchAnchor => hasKnownPosition ? lastKnownPosition : transform.position;
    internal bool HasSearchMemory => hasKnownPosition;

    public bool IsEngaged { get; private set; }

    // Caches the components shared with the patrol and the defeat handling.
    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        enemyHealth = GetComponent<EnemyPolarityHealth>();
        TryGetComponent(out sightHeightLimit);
    }

    private void OnEnable()
    {
        enemyHealth.Damaged += HandleAlert;
        enemyHealth.ShotBlocked += HandleAlert;

        IsEngaged = false;
        hitPending = false;
        HasVisualContact = false;
        hasKnownPosition = false;
        nextRepathTime = 0f;
    }

    // Retains the existing polarity restrictions for the navigation.
    private void Start()
    {
        int walkableArea = NavMesh.GetAreaFromName("Walkable");

        string gateName = enemyHealth.CurrentPolarity == Polarity.Positive
            ? "PositiveGate"
            : "NegativeGate";

        int gateArea = NavMesh.GetAreaFromName(gateName);

        if (walkableArea < 0 || gateArea < 0)
        {
            Debug.LogError(
                "Drone navigation areas are missing. Check the area names.",
                this);

            enabled = false;
            return;
        }

        agent.areaMask = (1 << walkableArea) | (1 << gateArea);
    }

    // A fresh hit interrupts the patrol without revealing an unseen player's position.
    private void HandleAlert()
    {
        if (enemyHealth.IsDefeated) return;

        if (alarmClearVersion != GeneralAlarm.ClearVersion)
        {
            alarmClearVersion = GeneralAlarm.ClearVersion;
            StopPursuit();
        }
        hitPending = true;
        IsEngaged = true;
        lastEvidenceTime = Time.time;
        nextRepathTime = 0f;
    }

    // Observes the player and follows only positions the drone actually saw.
    private void Update()
    {
        if (Time.timeScale == 0f ||
            !agent.enabled ||
            !agent.isOnNavMesh)
            return;

        if (player == null ||
            playerHealth == null ||
            playerHealth.IsDefeated ||
            enemyHealth.IsDefeated)
        {
            StopPursuit();
            return;
        }

        if (alarmClearVersion != GeneralAlarm.ClearVersion)
        {
            alarmClearVersion = GeneralAlarm.ClearVersion;
            StopPursuit();
        }

        Vector3 offset = player.position - transform.position;
        offset.y = 0f;

        float range = IsEngaged
            ? Mathf.Max(detectionRange, trackingRange)
            : detectionRange;

        Vector3 height = Vector3.up * sightHeight;

        // The patrol detection follows the drone root's forward direction.
        bool withinView = (IsEngaged && (!GeneralAlarm.IsActive || HasVisualContact || hitPending)) || EnemyFieldOfView.Contains(
            transform.forward,
            offset,
            detectionAngle);

        bool canSeePlayer = (sightHeightLimit == null || sightHeightLimit.Allows(player)) &&
            withinView &&
            offset.sqrMagnitude <= range * range &&
            visibility.IsClear(
                transform.position + height,
                player.position + height,
                sightObstacleMask,
                enemyHealth.CurrentPolarity);

        // Only a new hit bypasses the search cone; obstruction checks remain intact.
        hitPending = false;
        HasVisualContact = canSeePlayer;
        if (canSeePlayer)
        {
            GeneralAlarm.ReportSighting();
            IsEngaged = true;
            hasKnownPosition = true;
            lastKnownPosition = player.position;
            lastEvidenceTime = Time.time;
        }

        if (!IsEngaged ||
            Time.time - lastEvidenceTime >= targetMemoryDuration)
        {
            StopPursuit();
            return;
        }

        // EnemyPatrol owns random searching while the alarm is active and sight is lost.
        if (GeneralAlarm.IsActive && !canSeePlayer)
        {
            agent.isStopped = true;
            return;
        }

        if (!hasKnownPosition)
        {
            agent.isStopped = true;
            return;
        }

        agent.isStopped = false;

        if (Time.time < nextRepathTime) return;

        nextRepathTime = Time.time + repathInterval;
        agent.SetDestination(lastKnownPosition);
    }

    // Stops chasing so the patrol component can take ownership in this frame.
    private void StopPursuit()
    {
        IsEngaged = false;
        hitPending = false;
        HasVisualContact = false;
        hasKnownPosition = false;

        if (agent.enabled && agent.isOnNavMesh)
            agent.isStopped = true;
    }

    private void OnDisable()
    {
        if (enemyHealth != null)
        {
            enemyHealth.Damaged -= HandleAlert;
            enemyHealth.ShotBlocked -= HandleAlert;
        }

        IsEngaged = false;
        hitPending = false;
        HasVisualContact = false;
        hasKnownPosition = false;

        if (agent != null && agent.enabled && agent.isOnNavMesh)
            agent.isStopped = true;
    }
}