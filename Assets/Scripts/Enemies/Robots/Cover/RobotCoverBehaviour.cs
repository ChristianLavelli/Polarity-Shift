using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations.Rigging;

// Owns the Inspector's settings and coordinates the smaller cover helpers.
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(RobotMovement))]
[RequireComponent(typeof(EnemyPolarityHealth))]
[RequireComponent(typeof(NavMeshAgent))]
public class RobotCoverBehaviour : MonoBehaviour
{
    [System.Serializable]
    internal class CoverOption
    {
        public Transform hidePosition;
        public Transform peekPosition;
    }

    [SerializeField] private Transform player;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private Rig shootingRig;
    [SerializeField] private CoverOption[] coverOptions;

    [SerializeField] private LayerMask coverObstacleMask;
    [SerializeField, Min(0.1f)] private float coverCheckInterval = 0.5f;
    [SerializeField, Min(0.1f)] private float coverCheckHeight = 0.65f;
    [SerializeField, Min(0f)] private float coverHalfWidth = 0.2f;

    [SerializeField, Min(0.1f)] private float detectionRange = 10f;
    [SerializeField, Range(1f, 360f)] private float detectionAngle = 120f;
    [SerializeField, Min(0.1f)] private float hidingDuration = 1.5f;
    [SerializeField, Min(0.1f)] private float peekingDuration = 2f;
    [SerializeField, Min(0.01f)] private float armRaiseDuration = 0.15f;
    [SerializeField, Min(0.01f)] private float armLowerDuration = 0.2f;

    [Header("Cover approach")]
    [SerializeField, Min(0.1f)] private float maximumCoverTravel = 6f;
    [SerializeField, Min(0.2f)] private float playerRouteClearance = 1.5f;
    [Header("Open combat and pursuit")]
    [SerializeField, Min(0.5f)] private float combatRange = 8f;
    [SerializeField, Min(0.5f)] private float trackingRange = 20f;
    [SerializeField, Min(0.5f)] private float targetMemoryDuration = 8f;
    [SerializeField, Min(0.1f)] private float coverSightGrace = 3f;
    [SerializeField, Min(0.1f)] private float pursuitRepathInterval = 0.35f;


    [Header("Open combat strafing")]
    [SerializeField] private bool enableStrafing = true;
    [SerializeField, Min(0.2f)] private float strafeStepDistance = 1.5f;
    [SerializeField, Min(0.5f)] private float strafeMinimumDistance = 2.5f;
    [SerializeField, Min(0.1f)] private float strafeMoveTimeout = 1.4f;
    [SerializeField, Min(0f)] private float strafePauseMinimum = 0.2f;
    [SerializeField, Min(0f)] private float strafePauseMaximum = 0.6f;

    private RobotMovement movement;
    private EnemyPolarityHealth enemyHealth;
    private NavMeshAgent agent;
    private RobotCoverSelector coverSelector;
    private RobotCoverPose hidingPose;
    private RobotCoverCycle cycle;
    private RobotAwareness awareness;
    private RobotCombatDecision decision;
    private RobotShooting shooting;
    private EnemySightHeightLimit sightHeightLimit;

    public bool IsCoverSliding => cycle != null && cycle.IsSliding;
    public bool IsPeeking => cycle != null && cycle.IsPeeking;
    public bool CanShoot => isActiveAndEnabled && enemyHealth != null &&
        !enemyHealth.IsDefeated && decision != null && decision.CanShoot;
    public bool IsEngaged => awareness != null && awareness.Engaged;

    internal CoverOption CurrentCover => cycle?.CurrentCover;
    internal CoverOption PendingCover => cycle?.PendingCover;
    internal NavMeshAgent Agent => agent;
    internal Transform Player => player;
    internal CoverOption[] CoverOptions => coverOptions;
    internal LayerMask CoverObstacleMask => coverObstacleMask;
    internal float CoverCheckHeight => coverCheckHeight;
    internal float CoverHalfWidth => coverHalfWidth;
    internal Polarity CurrentPolarity => enemyHealth.CurrentPolarity;
    internal bool TargetVisible => awareness != null && awareness.Visible;
    internal bool HasFiringLane => shooting != null && shooting.HasFiringLane();
    internal bool EnableStrafing => enableStrafing;
    internal bool IsPlayerWithinSightHeight => sightHeightLimit == null || sightHeightLimit.Allows(player);
    internal float StrafeStepDistance => strafeStepDistance;
    internal float StrafeMinimumDistance => strafeMinimumDistance;
    internal float StrafeMoveTimeout => strafeMoveTimeout;
    internal float StrafePauseMinimum => strafePauseMinimum;
    internal float StrafePauseMaximum => strafePauseMaximum;
    internal float MaximumCoverTravel => maximumCoverTravel;
    internal float PlayerRouteClearance => playerRouteClearance;
    internal float CombatRange => combatRange;
    internal float DetectionRange => detectionRange;
    internal float DetectionAngle => detectionAngle;
    internal float TrackingRange => trackingRange;
    internal float TargetMemoryDuration => targetMemoryDuration;
    internal float CoverSightGrace => coverSightGrace;
    internal float CoverCheckInterval => coverCheckInterval;
    internal float PursuitRepathInterval => pursuitRepathInterval;
    internal bool HasTargetMemory => awareness != null && awareness.HasKnownPosition;
    internal Vector3 TargetPosition => HasTargetMemory
        ? awareness.LastKnownPosition : transform.position;

    // Keeps the serialized references on this component while creating plain C# helpers.
    private void Awake()
    {
        movement = GetComponent<RobotMovement>();
        enemyHealth = GetComponent<EnemyPolarityHealth>();
        agent = GetComponent<NavMeshAgent>();
        TryGetComponent(out shooting);
        TryGetComponent(out sightHeightLimit);
        coverSelector = new RobotCoverSelector(this, agent);
        hidingPose = new RobotCoverPose(this);
        cycle = new RobotCoverCycle(this, movement, hidingDuration, peekingDuration);
        awareness = new(this);
        decision = new(this, movement, cycle, coverSelector, awareness);
    }

    // Starts with no destination and no shooting pose.
    private void Start()
    {
        StopBehaviour();
        if (shootingRig != null) shootingRig.weight = 0f;
    }

    private void OnEnable()
    {
        RobotCoverReservations.Register(this);
        enemyHealth.Damaged += HandleAlert;
        enemyHealth.ShotBlocked += HandleAlert;
    }

    // Reacts to new hits rather than permanently reusing the health alert flag.
    private void HandleAlert() => awareness.Alert();

    // Runs before RobotMovement, so animation and speed read this frame's state.
    private void Update()
    {
        if (Time.timeScale == 0f) return;

        if (player == null || playerHealth == null || playerHealth.IsDefeated ||
            enemyHealth.IsDefeated || !agent.enabled || !agent.isOnNavMesh)
        {
            StopBehaviour();
            UpdateArmPose(false);
            return;
        }

        decision.Tick();
        UpdateArmPose(CanShoot);
    }

    // Supplies the cover pose for idle, hide and peek slides and edge transfers.
    public bool TryGetCoverAnimationPose(out Vector3 outwardNormal, out bool faceRight, out bool sliding)
    {
        outwardNormal = Vector3.zero;
        faceRight = false;
        sliding = false;
        if (!CanUsePose()) return false;
        if (cycle.IsHiding) return TryGetHidingPose(out outwardNormal, out faceRight);
        if (!cycle.IsSliding) return false;

        outwardNormal = Vector3.ProjectOnPlane(CurrentCover.hidePosition.forward, Vector3.up).normalized;
        if (outwardNormal.sqrMagnitude < 0.001f) return false;
        Vector3 right = Vector3.Cross(Vector3.up, outwardNormal).normalized;
        faceRight = Vector3.Dot(CurrentCover.peekPosition.position - CurrentCover.hidePosition.position, right) > 0f;
        sliding = true;
        return true;
    }

    // Uses the existing nearby wall probes for the stationary hiding pose.
    public bool TryGetHidingPose(out Vector3 outwardNormal, out bool faceRight)
    {
        outwardNormal = Vector3.zero;
        faceRight = false;
        return CanUsePose() && cycle.IsHiding &&
            hidingPose.TryGet(CurrentCover, out outwardNormal, out faceRight);
    }

    private bool CanUsePose() => isActiveAndEnabled && awareness != null &&
        awareness.Engaged && enemyHealth != null &&
        !enemyHealth.IsDefeated && RobotCoverTransfer.IsValid(CurrentCover);

    private void UpdateArmPose(bool raised) =>
        RobotArmPose.Blend(shootingRig, raised, armRaiseDuration, armLowerDuration);

    // Releases both the current pair and any reserved transfer destination.
    private void StopBehaviour()
    {
        decision?.Reset();
    }

    private void OnDisable()
    {
        RobotCoverReservations.Unregister(this);
        if (enemyHealth != null)
        {
            enemyHealth.Damaged -= HandleAlert;
            enemyHealth.ShotBlocked -= HandleAlert;
        }
        if (movement != null) StopBehaviour();
        if (shootingRig != null) shootingRig.weight = 0f;
    }
}