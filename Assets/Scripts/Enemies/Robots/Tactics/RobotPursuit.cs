using UnityEngine;
using UnityEngine.AI;

// Pursues the last observed position using the robot's polarity filtered paths.
internal sealed class RobotPursuit
{
    private readonly RobotCoverBehaviour owner;
    private readonly RobotMovement movement;
    private readonly EnemyNavigationPath path = new();
    private float nextQueryTime;
    private bool closingDistance;

    internal RobotPursuit(RobotCoverBehaviour owner, RobotMovement movement)
    {
        this.owner = owner;
        this.movement = movement;
    }

    internal void Tick(bool targetVisible, bool hasFiringLane, float repathInterval)
    {
        if (!owner.HasTargetMemory)
        {
            movement.SetMovementTarget(null);
            return;
        }

        Vector3 offset = owner.TargetPosition - owner.transform.position;
        offset.y = 0f;
        float distance = offset.magnitude;

        if (!targetVisible || !hasFiringLane || distance > owner.CombatRange) closingDistance = true;
        else if (distance <= owner.CombatRange * 0.85f) closingDistance = false;

        // Fights in place once in range.
        if (targetVisible && hasFiringLane && !closingDistance)
        {
            movement.SetMovementTarget(null);
            return;
        }

        if (Time.time < nextQueryTime) return;
        nextQueryTime = Time.time + repathInterval;
        NavMeshQueryFilter filter = new()
        {
            agentTypeID = owner.Agent.agentTypeID,
            areaMask = owner.Agent.areaMask
        };

        // A partial path is usable only up to its actual reachable endpoint.
        if (!path.Calculate(owner.Agent.nextPosition, owner.TargetPosition, filter, false))
        {
            movement.SetMovementTarget(null);
            return;
        }

        Vector3 remaining = path.End - owner.transform.position;
        remaining.y = 0f;
        float tolerance = Mathf.Max(0.25f, owner.Agent.stoppingDistance + 0.05f);
        if (remaining.sqrMagnitude <= tolerance * tolerance)
            movement.SetMovementTarget(null);
        else
            movement.SetMovementDestination(path.End);
    }

    internal void Reset()
    {
        nextQueryTime = 0f;
        closingDistance = false;
    }
}