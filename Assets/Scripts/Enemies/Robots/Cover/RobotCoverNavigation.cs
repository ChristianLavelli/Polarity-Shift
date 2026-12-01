using UnityEngine;
using UnityEngine.AI;

// Checks the local cover routes without permitting unsafe approaches or wrong gates.
internal sealed class RobotCoverNavigation
{
    private readonly RobotCoverBehaviour owner;
    private readonly RobotCoverAssessment assessment;
    private readonly EnemyNavigationPath path = new();
    private readonly RobotCoverRouteSafety routeSafety;

    internal RobotCoverNavigation(RobotCoverBehaviour owner, RobotCoverAssessment assessment)
    {
        this.owner = owner;
        this.assessment = assessment;
        routeSafety = new RobotCoverRouteSafety(owner);
    }

    // Bounds the actual travel length, including navigation detours around walls.
    internal bool HasSafeApproach(Vector3 destination, NavMeshQueryFilter filter, out float length)
    {
        length = float.PositiveInfinity;
        if (!path.Calculate(owner.Agent.nextPosition, destination, filter, true)) return false;
        length = path.Length;
        return length <= owner.MaximumCoverTravel &&
            routeSafety.IsSafe(path.Corners, path.CornerCount);
    }

    internal bool HasDirectPeek(Vector3 hidePosition, Vector3 peekPosition, NavMeshQueryFilter filter)
    {
        if (NavMesh.Raycast(hidePosition, peekPosition, out _, filter)) return false;
        Vector3 height = Vector3.up * owner.CoverCheckHeight;
        return !assessment.IsBlocked(hidePosition + height, peekPosition + height);
    }

    internal bool HasCompletePath(Vector3 start, Vector3 destination, NavMeshQueryFilter filter)
    {
        return path.Calculate(start, destination, filter, true);
    }
}