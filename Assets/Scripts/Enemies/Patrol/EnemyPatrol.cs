using UnityEngine;
using UnityEngine.AI;

// Owns the idle movement while the robot or drone combat is not engaged.
[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(EnemyPolarityHealth))]
public class EnemyPatrol : MonoBehaviour
{
    [SerializeField] private Transform[] waypoints;
    [SerializeField, Min(0f)] private float waypointWaitDuration = 1f;
    [SerializeField, Min(0.1f)] private float arrivalDistance = 0.3f;
    [SerializeField, Min(0.1f)] private float routeCheckInterval = 0.5f;

    [Header("Alarm search")]
    [SerializeField, Min(0.5f)] private float searchRadius = 6f;
    [SerializeField, Min(0.75f)] private float maximumSearchTravel = 10f;
    [SerializeField, Min(0.2f)] private float searchMoveDuration = 3.5f;
    [SerializeField, Min(0f)] private float searchLookPause = 0.5f;
    [SerializeField, Min(1f)] private float searchLookTurnSpeed = 90f;

    private EnemyAlarmSearch alarmSearch;
    private NavMeshAgent agent;
    private EnemyPolarityHealth enemyHealth;
    private RobotCoverBehaviour robotCombat;
    private RobotMovement robotMovement;
    private DroneChase droneCombat;
    private EnemyNavigationPath path;

    private int waypointIndex = -1;
    private Vector3 destination;
    private float waitUntil;
    private float nextRouteCheck;
    private bool controllingMovement;
    private bool waiting;
    public bool IsPatrolling => isActiveAndEnabled && !GeneralAlarm.IsActive &&
        controllingMovement && waypointIndex >= 0 && CombatAllowsPatrol();

    // Initializes the navigation's helpers.
    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        enemyHealth = GetComponent<EnemyPolarityHealth>();
        path = new EnemyNavigationPath();

        TryGetComponent(out robotCombat);
        TryGetComponent(out robotMovement);
        TryGetComponent(out droneCombat);
        alarmSearch = new(transform, agent, robotMovement);
    }

    // Runs after the combat decisions and before RobotMovement applies the navigation.
    private void Update()
    {
        if (Time.timeScale == 0f) return;

        bool searching = GeneralAlarm.IsActive && CombatAllowsSearch();
        if (enemyHealth.IsDefeated ||
            !agent.enabled ||
            !agent.isOnNavMesh ||
            (!searching && !CombatAllowsPatrol()))
        {
            alarmSearch.Release();
            controllingMovement = false;
            waypointIndex = -1;
            waiting = false;
            return;
        }

        if (searching)
        {
            controllingMovement = true;
            waypointIndex = -1;
            waiting = false;
            Vector3 anchor = robotCombat != null
                ? robotCombat.TargetPosition : droneCombat.SearchAnchor;
            bool hasObservedPosition = robotCombat != null
                ? robotCombat.HasTargetMemory : droneCombat.HasSearchMemory;
            alarmSearch.Tick(anchor, searchRadius, maximumSearchTravel,
                searchMoveDuration, searchLookPause, searchLookTurnSpeed,
                hasObservedPosition);
            return;
        }

        if (alarmSearch.IsActive)
        {
            alarmSearch.Release();
            controllingMovement = false;
        }

        if (!controllingMovement)
        {
            controllingMovement = true;
            waypointIndex = -1;
            waiting = false;
            nextRouteCheck = 0f;
        }

        if (robotMovement != null)
            robotMovement.SetLookTarget(null);

        if (waiting)
        {
            StopMovement();

            if (Time.time < waitUntil) return;

            waiting = false;

            if (waypoints != null && waypoints.Length > 0)
                waypointIndex = (waypointIndex + 1) % waypoints.Length;

            nextRouteCheck = 0f;
        }

        if (Time.time >= nextRouteCheck)
        {
            nextRouteCheck = Time.time + routeCheckInterval;

            if (!ChooseDestination())
            {
                StopMovement();
                return;
            }
        }

        if (waypointIndex < 0)
        {
            StopMovement();
            return;
        }

        Vector3 offset = destination - transform.position;
        offset.y = 0f;

        float tolerance = Mathf.Max(
            arrivalDistance,
            agent.stoppingDistance + 0.05f);

        if (offset.sqrMagnitude <= tolerance * tolerance)
        {
            waiting = true;
            waitUntil = Time.time + waypointWaitDuration;
            StopMovement();
            return;
        }

        if (robotMovement != null)
        {
            robotMovement.SetMovementDestination(destination);
        }
        else
        {
            agent.isStopped = false;
            agent.SetDestination(destination);
        }
    }

    // Local sight retains the combat ownership; the global alarm alone supplies no target.
    private bool CombatAllowsSearch()
    {
        if (robotCombat != null)
            return robotCombat.isActiveAndEnabled && robotMovement != null &&
                robotMovement.isActiveAndEnabled && !robotCombat.TargetVisible;
        return droneCombat != null && droneCombat.isActiveAndEnabled && !droneCombat.HasVisualContact;
    }

    // Requires an active combat controller that has released ownership.
    private bool CombatAllowsPatrol()
    {
        if (robotCombat != null)
        {
            return robotCombat.isActiveAndEnabled &&
                robotMovement != null &&
                robotMovement.isActiveAndEnabled &&
                !robotCombat.IsEngaged;
        }

        return droneCombat != null &&
            droneCombat.isActiveAndEnabled &&
            !droneCombat.IsEngaged;
    }

    // Starts at the nearest reachable point, then follows the authored order.
    private bool ChooseDestination()
    {
        if (waypoints == null || waypoints.Length == 0)
        {
            waypointIndex = -1;
            return false;
        }

        NavMeshQueryFilter filter = new()
        {
            agentTypeID = agent.agentTypeID,
            areaMask = agent.areaMask
        };

        int selected = -1;
        Vector3 selectedPosition = transform.position;
        float bestLength = float.PositiveInfinity;

        for (int i = 0; i < waypoints.Length; i++)
        {
            int index = waypointIndex >= 0
                ? (waypointIndex + i) % waypoints.Length
                : i;

            Transform point = waypoints[index];

            if (point == null || !point.gameObject.activeInHierarchy)
                continue;

            if (!NavMesh.SamplePosition(
                    point.position,
                    out NavMeshHit hit,
                    0.3f,
                    filter))
                continue;

            if (!path.Calculate(
                    agent.nextPosition,
                    hit.position,
                    filter,
                    true))
                continue;

            if (waypointIndex >= 0)
            {
                selected = index;
                selectedPosition = hit.position;
                break;
            }

            if (path.Length < bestLength)
            {
                bestLength = path.Length;
                selected = index;
                selectedPosition = hit.position;
            }
        }

        waypointIndex = selected;
        destination = selectedPosition;
        return selected >= 0;
    }

    private void StopMovement()
    {
        if (robotMovement != null)
            robotMovement.SetMovementTarget(null);
        else if (agent.enabled && agent.isOnNavMesh)
            agent.isStopped = true;
    }

    // Stops only the movement still owned by the patrol.
    private void OnDisable()
    {
        if (controllingMovement && agent != null &&
            agent.enabled && agent.isOnNavMesh)
            StopMovement();

        alarmSearch?.Release();
        controllingMovement = false;
        waypointIndex = -1;
        waiting = false;
    }
}