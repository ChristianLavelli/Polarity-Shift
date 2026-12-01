using UnityEngine;
using UnityEngine.AI;

// Chooses short sideways steps while the existing movement helper keeps aiming.
internal sealed class RobotCombatStrafe
{
    private readonly RobotCoverBehaviour owner;
    private readonly RobotMovement movement;
    private readonly EnemyNavigationPath path = new();
    private bool moving;
    private Vector3 destination;
    private float deadline;
    private float nextStepTime;
    private float side = 1f;

    internal RobotCombatStrafe(RobotCoverBehaviour owner, RobotMovement movement)
    {
        this.owner = owner;
        this.movement = movement;
    }

    // Scaled time pauses both steps and waiting when the encounter is frozen.
    internal void Tick()
    {
        if (moving)
        {
            float tolerance = Mathf.Max(0.25f, owner.Agent.stoppingDistance + 0.05f);
            bool arrived = FlatDistanceSquared(owner.transform.position, destination) <= tolerance * tolerance;
            if (!arrived && Time.time < deadline && IsSafeStep(destination)) return;
            moving = false;
            movement.SetMovementTarget(null);
            float minimum = Mathf.Max(0f, owner.StrafePauseMinimum);
            nextStepTime = Time.time + Random.Range(minimum, Mathf.Max(minimum, owner.StrafePauseMaximum));
            return;
        }

        movement.SetMovementTarget(null);
        if (Time.time < nextStepTime) return;
        if (TryChooseStep(out destination))
        {
            moving = true;
            deadline = Time.time + Mathf.Max(0.1f, owner.StrafeMoveTimeout);
            movement.SetMovementDestination(destination);
        }
        else
        {
            // Retry later rather than forcing movement through an unsafe passage.
            nextStepTime = Time.time + 0.4f;
        }
    }

    // Favors alternating sides, with occasional repeats and shallow depth changes.
    private bool TryChooseStep(out Vector3 result)
    {
        result = owner.transform.position;
        Vector3 forward = owner.TargetPosition - result;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) return false;
        forward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        if (Random.value < 0.75f) side = -side;
        NavMeshQueryFilter filter = new()
        {
            agentTypeID = owner.Agent.agentTypeID,
            areaMask = owner.Agent.areaMask
        };

        for (int i = 0; i < 6; i++)
        {
            float trialSide = i < 3 ? side : -side;
            Vector3 heading = right * trialSide + forward * Random.Range(-0.35f, 0.35f);
            float distance = Mathf.Max(0.2f, owner.StrafeStepDistance) * Random.Range(0.55f, 1f);
            Vector3 candidate = owner.transform.position + heading.normalized * distance;
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 0.2f, filter)) continue;
            if (Mathf.Abs(hit.position.y - owner.Agent.nextPosition.y) > 0.3f) continue;
            if (NavMesh.Raycast(owner.Agent.nextPosition, hit.position, out _, filter)) continue;
            if (!path.Calculate(owner.Agent.nextPosition, hit.position, filter, true)) continue;
            if (path.Length > Mathf.Max(0.2f, owner.StrafeStepDistance) * 1.5f) continue;
            if (FlatDistanceSquared(owner.transform.position, hit.position) < 0.09f) continue;
            if (!IsSafeStep(hit.position)) continue;
            result = hit.position;
            side = trialSide;
            return true;
        }
        return false;
    }

    // Checks the whole short segment, not just its endpoint, against the player.
    private bool IsSafeStep(Vector3 target)
    {
        Vector3 start = owner.transform.position;
        float minimum = Mathf.Min(owner.StrafeMinimumDistance,
            Mathf.Sqrt(FlatDistanceSquared(start, owner.TargetPosition)));
        if (!ClearsPlayer(start, target, owner.TargetPosition, minimum)) return false;
        if (FlatDistanceSquared(target, owner.TargetPosition) > owner.CombatRange * owner.CombatRange)
            return false;

        Vector3 height = Vector3.up * owner.CoverCheckHeight;
        Vector3 travel = target - start;
        travel.y = 0f;
        float length = travel.magnitude;
        if (length > 0.001f && Physics.SphereCast(start + height,
            Mathf.Max(0.05f, owner.Agent.radius), travel / length, out _, length,
            owner.CoverObstacleMask, QueryTriggerInteraction.Ignore)) return false;
        return !Physics.Linecast(target + height, owner.TargetPosition + height,
            owner.CoverObstacleMask, QueryTriggerInteraction.Ignore);
    }

    // Computes closest approach along a horizontal segment, including endpoints.
    private static bool ClearsPlayer(Vector3 start, Vector3 end, Vector3 player, float minimum)
    {
        Vector3 segment = end - start;
        segment.y = 0f;
        Vector3 toPlayer = player - start;
        toPlayer.y = 0f;
        float t = segment.sqrMagnitude > 0.0001f
            ? Mathf.Clamp01(Vector3.Dot(toPlayer, segment) / segment.sqrMagnitude) : 0f;
        Vector3 closest = start + segment * t;
        return FlatDistanceSquared(closest, player) + 0.0001f >= minimum * minimum;
    }

    private static float FlatDistanceSquared(Vector3 a, Vector3 b)
    {
        Vector3 offset = a - b;
        offset.y = 0f;
        return offset.sqrMagnitude;
    }

    // The coordinator immediately supplies the next cover or pursuit command.
    internal void Reset()
    {
        moving = false;
        nextStepTime = 0f;
        deadline = 0f;
    }
}
