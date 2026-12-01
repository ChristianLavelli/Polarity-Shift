using UnityEngine;
using UnityEngine.AI;

// Owns the navigation's settings while delegating the facing and the animation to plain helpers.
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(EnemyPolarityHealth))]
public class RobotMovement : MonoBehaviour
{
    [SerializeField] private Animator robotAnimator;
    [SerializeField] private Transform movementTarget;
    [SerializeField] private Transform lookTarget;
    [SerializeField, Min(0.05f)] private float repathInterval = 0.2f;
    [SerializeField, Min(0f)] private float rotationSpeed = 360f;
    [SerializeField, Min(0f)] private float animationDampTime = 0.1f;
    [SerializeField, Min(1f)] private float fullTurnAnimationSpeed = 180f;
    [SerializeField, Min(0.1f)] private float coverSlideSpeed = 1f;

    [SerializeField, Min(0.1f)] private float patrolWalkSpeed = 1.2f;

    private EnemyPatrol patrol;
    private NavMeshAgent agent;
    private EnemyPolarityHealth enemyHealth;
    private RobotCoverBehaviour coverBehaviour;
    private RobotMovementAnimation movementAnimation;
    private RobotFacing facing;
    private float nextRepathTime;
    private float normalMoveSpeed;
    private bool usePositionTarget;
    private Vector3 positionTarget;
    private bool useLookPosition;
    private Vector3 lookPosition;

    // Keeps all the existing serialized fields on the original component.
    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        enemyHealth = GetComponent<EnemyPolarityHealth>();
        TryGetComponent(out coverBehaviour);
        TryGetComponent(out patrol);
        agent.updateRotation = false;
        normalMoveSpeed = agent.speed;
        movementAnimation = new RobotMovementAnimation(robotAnimator, animationDampTime, fullTurnAnimationSpeed);
        facing = new RobotFacing(transform);
    }

    // Allows the floor and only the gates matching this robot's polarity.
    private void Start()
    {
        int walkableArea = NavMesh.GetAreaFromName("Walkable");
        string gateName = enemyHealth.CurrentPolarity == Polarity.Positive ? "PositiveGate" : "NegativeGate";
        int gateArea = NavMesh.GetAreaFromName(gateName);
        if (walkableArea < 0 || gateArea < 0)
        {
            Debug.LogError("Robot navigation areas are missing. Check the area names.", this);
            enabled = false;
            return;
        }
        agent.areaMask = (1 << walkableArea) | (1 << gateArea);
    }

    // Reads the already updated cover cycle before applying speed, facing and animation.
    private void Update()
    {
        if (Time.timeScale == 0f || enemyHealth.IsDefeated || !agent.enabled || !agent.isOnNavMesh) return;
        bool coverActive = coverBehaviour != null && coverBehaviour.isActiveAndEnabled;
        bool patrolWalking = patrol != null && patrol.IsPatrolling;
        agent.speed = coverActive && coverBehaviour.IsCoverSliding
            ? coverSlideSpeed
            : patrolWalking ? patrolWalkSpeed : normalMoveSpeed;
        UpdateNavigation();

        Vector3 coverFacing = Vector3.zero;
        bool coverRight = false;
        bool sliding = false;
        bool useCover = coverActive && coverBehaviour.TryGetCoverAnimationPose(
            out coverFacing, out coverRight, out sliding);

        float turnSpeed = facing.Tick(useCover, coverFacing, lookTarget, agent.velocity, rotationSpeed,
            useLookPosition ? lookPosition : (Vector3?)null);
        movementAnimation.Tick(transform, agent.velocity, agent.speed, turnSpeed,
            useCover, sliding, coverFacing, coverRight, patrolWalking);
    }

    // Repaths at the existing interval; target changes request an immediate refresh.
    private void UpdateNavigation()
    {
        if (!usePositionTarget && movementTarget == null) { agent.isStopped = true; return; }
        agent.isStopped = false;
        if (Time.time < nextRepathTime) return;
        nextRepathTime = Time.time + repathInterval;
        agent.SetDestination(usePositionTarget ? positionTarget : movementTarget.position);
    }

    // Waits for both aiming rotation and the completed exit from the cover animation.
    public bool IsReadyToLeaveCoverPose() =>
        facing != null &&
        (useLookPosition ? facing.IsAimedAt(lookPosition) : facing.IsAimedAt(lookTarget)) &&
        movementAnimation.HasLeftCover();

    public void SetMovementTarget(Transform target)
    {
        if (!usePositionTarget && movementTarget == target) return;
        usePositionTarget = false;
        movementTarget = target;
        nextRepathTime = 0f;
    }

    // Uses a fixed world point so unseen targets need not remain live Transform targets.
    public void SetMovementDestination(Vector3 destination)
    {
        if (usePositionTarget && (positionTarget - destination).sqrMagnitude < 0.0001f) return;
        usePositionTarget = true;
        positionTarget = destination;
        movementTarget = null;
        nextRepathTime = 0f;
    }

    public void SetLookTarget(Transform target)
    {
        useLookPosition = false;
        lookTarget = target;
    }

    public void SetLookPosition(Vector3 position)
    {
        useLookPosition = true;
        lookPosition = position;
        lookTarget = null;
    }

    // Restores the navigation speed even when no Animator is assigned.
    private void OnDisable()
    {
        if (agent != null)
        {
            if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
            agent.speed = normalMoveSpeed;
        }
        movementAnimation?.Reset();
    }
}