using System;
using UnityEngine;
using UnityEngine.AI;

// Reuses a filtered path and corner buffer for tactical navigation queries.
internal sealed class EnemyNavigationPath
{
    private readonly NavMeshPath path = new();
    private Vector3[] corners = new Vector3[16];

    internal Vector3[] Corners => corners;
    internal int CornerCount { get; private set; }
    internal float Length { get; private set; }
    internal Vector3 End => corners[CornerCount - 1];

    internal bool Calculate(
        Vector3 start, Vector3 destination,
        NavMeshQueryFilter filter, bool requireComplete)
    {
        CornerCount = 0;
        Length = 0f;
        if (!NavMesh.CalculatePath(start, destination, filter, path) ||
            path.status == NavMeshPathStatus.PathInvalid ||
            (requireComplete && path.status != NavMeshPathStatus.PathComplete))
            return false;

        // A saturated corner buffer must not truncate route length/safety checks.
        while (true)
        {
            CornerCount = path.GetCornersNonAlloc(corners);
            if (CornerCount < corners.Length) break;
            Array.Resize(ref corners, corners.Length * 2);
        }

        if (CornerCount == 0) return false;
        for (int i = 1; i < CornerCount; i++)
            Length += Vector3.Distance(corners[i - 1], corners[i]);
        return true;
    }
}
