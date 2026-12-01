using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Registers an enemy as a possible interaction without replacing its existing AI.
[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyPolarityHealth))]
public class EnemyStealthTarget : MonoBehaviour
{
    [SerializeField] private Transform promptAnchor;
    private static readonly HashSet<EnemyStealthTarget> targets = new();
    private EnemyPolarityHealth health;
    private RobotCoverBehaviour robot;
    private DroneChase drone;
    private EnemyTurretShooting turret;
    private PlayerStealthAnimation reservedBy;
    private NavMeshAgent agent;
    private bool agentWasStopped;
    private bool stoppedAgent;
    private StealthBehaviourLock behaviourLock;

    internal static IEnumerable<EnemyStealthTarget> Targets => targets;
    internal EnemyPolarityHealth Health => health;
    internal Vector3 Forward => turret != null ? turret.StealthForward : transform.forward;

    // Uses the current combat ownership.
    internal bool IsUnaware
    {
        get
        {
            if (GeneralAlarm.IsActive || reservedBy != null || !isActiveAndEnabled || health == null || health.IsDefeated) return false;
            if (robot != null) return robot.isActiveAndEnabled && !robot.IsEngaged;
            if (drone != null) return drone.isActiveAndEnabled && !drone.IsEngaged;
            if (turret != null) return turret.isActiveAndEnabled && !turret.IsEngaged;
            return false;
        }
    }

    internal Vector3 PromptPosition
    {
        get
        {
            if (promptAnchor != null) return promptAnchor.position;
            if (health != null && health.CoreRenderer != null)
            {
                Bounds bounds = health.CoreRenderer.bounds;
                return new Vector3(bounds.center.x, bounds.max.y + 0.3f, bounds.center.z);
            }
            return transform.position + Vector3.up * 1.2f;
        }
    }

    private void Awake()
    {
        health = GetComponent<EnemyPolarityHealth>();
        TryGetComponent(out robot);
        TryGetComponent(out drone);
        TryGetComponent(out turret);
        TryGetComponent(out agent);
        TryGetComponent(out RobotMovement robotMovement);
        TryGetComponent(out RobotShooting robotShooting);
        TryGetComponent(out EnemyPatrol patrol);
        TryGetComponent(out DroneContactDamage contactDamage);
        behaviourLock = new(new Behaviour[]
        {
            robot, drone, turret, patrol, robotMovement, robotShooting, contactDamage
        });
    }

    // Reserves the target and stops its AI so the strike cannot chase a moving victim.
    internal bool TryReserve(PlayerStealthAnimation actor)
    {
        if (actor == null || !IsUnaware) return false;
        reservedBy = actor;
        stoppedAgent = agent != null && agent.enabled && agent.isOnNavMesh;
        if (stoppedAgent) agentWasStopped = agent.isStopped;
        behaviourLock.Lock();
        if (stoppedAgent && agent != null && agent.enabled && agent.isOnNavMesh)
            agent.isStopped = true;
        return true;
    }

    internal bool IsReservedBy(PlayerStealthAnimation actor) =>
        reservedBy == actor && isActiveAndEnabled && health != null && !health.IsDefeated;

    internal void Release(PlayerStealthAnimation actor)
    {
        if (reservedBy != actor) return;
        reservedBy = null;
        bool restore = isActiveAndEnabled && health != null && !health.IsDefeated;
        behaviourLock.Release(restore);
        if (restore && stoppedAgent && agent != null && agent.enabled && agent.isOnNavMesh)
            agent.isStopped = agentWasStopped;
        stoppedAgent = false;
    }

    private void OnEnable() => targets.Add(this);
    private void OnDisable() => targets.Remove(this);
}