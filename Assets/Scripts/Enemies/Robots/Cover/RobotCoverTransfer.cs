using UnityEngine;
using UnityEngine.AI;
using CoverOption = RobotCoverBehaviour.CoverOption;

// Allows the sliding only along a continuous wall face with a direct navigable route.
internal sealed class RobotCoverTransfer
{
    private readonly RobotCoverBehaviour owner;
    internal RobotCoverTransfer(RobotCoverBehaviour owner) { this.owner = owner; }

    internal static bool IsValid(CoverOption option) => option != null &&
        option.hidePosition != null && option.peekPosition != null &&
        option.hidePosition.gameObject.activeInHierarchy &&
        option.peekPosition.gameObject.activeInHierarchy;

    // Checks the geometry rather than assuming the nearby markers belong to the same wall.
    internal bool CanSlide(CoverOption from, CoverOption to)
    {
        if (!IsValid(from) || !IsValid(to)) return false;
        Vector3 normal = Vector3.ProjectOnPlane(from.hidePosition.forward, Vector3.up).normalized;
        Vector3 targetNormal = Vector3.ProjectOnPlane(to.hidePosition.forward, Vector3.up).normalized;
        if (normal.sqrMagnitude < 0.001f || Vector3.Dot(normal, targetNormal) < 0.95f) return false;
        // The player may have crossed the wall while the robot returned from peeking.
        Vector3 toPlayer = owner.TargetPosition - to.hidePosition.position;
        toPlayer.y = 0f;
        if (Vector3.Dot(toPlayer, targetNormal) >= 0f) return false;

        NavMeshQueryFilter filter = new()
        {
            agentTypeID = owner.Agent.agentTypeID,
            areaMask = owner.Agent.areaMask
        };
        if (!NavMesh.SamplePosition(from.hidePosition.position, out NavMeshHit start, 0.15f, filter) ||
            !NavMesh.SamplePosition(to.hidePosition.position, out NavMeshHit end, 0.15f, filter) ||
            NavMesh.Raycast(start.position, end.position, out _, filter)) return false;

        Vector3 height = Vector3.up * owner.CoverCheckHeight;
        if (Physics.Linecast(start.position + height, end.position + height,
            owner.CoverObstacleMask, QueryTriggerInteraction.Ignore)) return false;

        // Samples every 20 cm; separate colliders may form one continuous wall.
        int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(start.position, end.position) / 0.2f));
        for (int i = 0; i <= steps; i++)
        {
            Vector3 point = Vector3.Lerp(start.position, end.position, (float)i / steps) + height;
            if (!Physics.Raycast(point, -normal, out RaycastHit hit, 1f,
                owner.CoverObstacleMask, QueryTriggerInteraction.Ignore) ||
                Mathf.Abs(hit.normal.y) > 0.2f || Vector3.Dot(hit.normal, normal) < 0.9f)
                return false;
        }
        return true;
    }
}