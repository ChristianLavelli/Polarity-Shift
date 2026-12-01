using UnityEngine;
using UnityEngine.AI;

// Searches around an enemy's own position or its own last observed target position.
internal sealed class EnemyAlarmSearch
{
    private readonly Transform root;
    private readonly NavMeshAgent agent;
    private readonly RobotMovement movement;
    private readonly EnemyNavigationPath path = new();
    private Vector3 centre;
    private Vector3 destination;
    private Vector3 lookPoint;
    private float moveUntil;
    private float waitUntil;
    private bool moving;
    private bool investigating;
    private Vector3 progressPosition;
    private float progressUntil;
    internal bool IsActive { get; private set; }

    internal EnemyAlarmSearch(Transform root, NavMeshAgent agent, RobotMovement movement)
    {
        this.root = root;
        this.agent = agent;
        this.movement = movement;
    }

    // Uses scaled time, so the movement plans and brief looking pauses freeze with gameplay.
    internal void Tick(Vector3 anchor, float radius, float maximumTravel,
        float moveDuration, float pauseDuration, float lookTurnSpeed,
        bool hasObservedPosition)
    {
        if (!IsActive)
        {
            IsActive = true;
            centre = anchor;
            moving = false;
            waitUntil = 0f;
            // Only a position actually seen by this enemy earns a direct approach.
            investigating = hasObservedPosition && BeginInvestigation(moveDuration);
        }

        if (investigating)
        {
            Vector3 remaining = destination - root.position;
            remaining.y = 0f;
            float tolerance = Mathf.Max(0.3f, agent.stoppingDistance + 0.05f);
            if (remaining.sqrMagnitude > tolerance * tolerance)
            {
                // Moving along a detour must not consume a fixed total travel deadline.
                Vector3 travelled = root.position - progressPosition;
                travelled.y = 0f;
                if (travelled.sqrMagnitude >= 0.01f)
                {
                    progressPosition = root.position;
                    progressUntil = Time.time + Mathf.Max(0.5f, moveDuration);
                }
                if (Time.time < progressUntil)
                {
                    if (movement != null) movement.SetLookPosition(destination);
                    MoveTo(destination);
                    return;
                }
            }
            // Searches locally after arrival, a blocked route or lack of progress.
            investigating = false;
            Stop();
            if (movement != null) movement.SetLookTarget(null);
        }

        if (moving)
        {
            Vector3 offset = destination - root.position;
            offset.y = 0f;
            float tolerance = Mathf.Max(0.3f, agent.stoppingDistance + 0.05f);
            if (offset.sqrMagnitude > tolerance * tolerance && Time.time < moveUntil)
            {
                MoveTo(destination);
                return;
            }
            moving = false;
            Stop();
            waitUntil = Time.time + Random.Range(0f, Mathf.Max(0f, pauseDuration));
            ChooseLookPoint();
        }

        if (Time.time < waitUntil)
        {
            Look(lookTurnSpeed);
            return;
        }

        if (TryChooseDestination(radius, maximumTravel))
        {
            moving = true;
            moveUntil = Time.time + Mathf.Max(0.2f, moveDuration) * Random.Range(0.8f, 1.2f);
            if (movement != null) movement.SetLookTarget(null);
            MoveTo(destination);
        }
        else
        {
            Stop();
            ChooseLookPoint();
            waitUntil = Time.time + 0.5f;
            Look(lookTurnSpeed);
        }
    }

    // Uses the same agent type and polarity restrictions as ordinary searching.
    private bool BeginInvestigation(float moveDuration)
    {
        NavMeshQueryFilter filter = new()
        {
            agentTypeID = agent.agentTypeID,
            areaMask = agent.areaMask
        };
        if (!NavMesh.SamplePosition(centre, out NavMeshHit hit, 0.5f, filter))
            return false;
        if (Mathf.Abs(hit.position.y - agent.nextPosition.y) > 0.75f)
            return false;
        if (!path.Calculate(agent.nextPosition, hit.position, filter, false))
            return false;
        destination = path.End;
        progressPosition = root.position;
        progressUntil = Time.time + Mathf.Max(0.5f, moveDuration);
        return true;
    }

    // Requires a complete route using the existing agent type and polarity mask.
    private bool TryChooseDestination(float radius, float maximumTravel)
    {
        NavMeshQueryFilter filter = new()
        {
            agentTypeID = agent.agentTypeID,
            areaMask = agent.areaMask
        };
        for (int i = 0; i < 8; i++)
        {
            // If a remembered area is inaccessible, safely searches the current area instead.
            Vector3 origin = i < 4 ? centre : root.position;
            Vector2 random = Random.insideUnitCircle * Mathf.Max(0.5f, radius);
            Vector3 candidate = origin + new Vector3(random.x, 0f, random.y);
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 0.5f, filter)) continue;
            if (Mathf.Abs(hit.position.y - agent.nextPosition.y) > 0.75f) continue;
            if (!path.Calculate(agent.nextPosition, hit.position, filter, true)) continue;
            if (path.Length < 0.75f || path.Length > Mathf.Max(0.75f, maximumTravel)) continue;
            destination = hit.position;
            return true;
        }
        return false;
    }

    private void ChooseLookPoint()
    {
        lookPoint = root.position +
            Quaternion.AngleAxis(Random.Range(-160f, 160f), Vector3.up) * root.forward * 3f;
    }

    private void Look(float turnSpeed)
    {
        if (movement != null)
        {
            movement.SetLookPosition(lookPoint);
            return;
        }
        Vector3 direction = lookPoint - root.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f)
            root.rotation = Quaternion.RotateTowards(root.rotation,
                Quaternion.LookRotation(direction, Vector3.up), turnSpeed * Time.deltaTime);
    }

    private void MoveTo(Vector3 point)
    {
        if (movement != null) movement.SetMovementDestination(point);
        else
        {
            agent.isStopped = false;
            agent.SetDestination(point);
        }
    }

    private void Stop()
    {
        if (movement != null) movement.SetMovementTarget(null);
        else if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
    }

    // Releases the ownership without overwriting a combat command issued earlier in this frame.
    internal void Release()
    {
        IsActive = false;
        moving = false;
        investigating = false;
        waitUntil = 0f;
    }
}