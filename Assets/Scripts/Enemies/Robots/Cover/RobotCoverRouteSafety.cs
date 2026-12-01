using UnityEngine;

// Rejects routes that take the robot through the player's exposed nearby space.
internal sealed class RobotCoverRouteSafety
{
    private readonly RobotCoverBehaviour owner;

    internal RobotCoverRouteSafety(RobotCoverBehaviour owner)
    {
        this.owner = owner;
    }

    internal bool IsSafe(Vector3[] corners, int count)
    {
        if (count == 0) return false;
        Vector3 player = owner.TargetPosition;
        float clearance = owner.PlayerRouteClearance + owner.Agent.radius;
        float previousDistance = FlatDistance(corners[0], player);
        bool canRetreatFromInitialDanger = previousDistance < clearance;
        Vector3 height = Vector3.up * owner.CoverCheckHeight;

        for (int segment = 1; segment < count; segment++)
        {
            Vector3 from = corners[segment - 1];
            Vector3 to = corners[segment];
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(from, to) / 0.2f));
            for (int i = 1; i <= steps; i++)
            {
                Vector3 point = Vector3.Lerp(from, to, (float)i / steps);
                float distance = FlatDistance(point, player);
                if (distance < clearance)
                {
                    bool protectedByWall = Physics.Linecast(
                        point + height, player + height,
                        owner.CoverObstacleMask, QueryTriggerInteraction.Ignore);

                    // A robot already near the player may retreat outward.
                    if (!protectedByWall &&
                        (!canRetreatFromInitialDanger || distance < previousDistance - 0.01f))
                        return false;
                }
                else
                {
                    canRetreatFromInitialDanger = false;
                }
                previousDistance = distance;
            }
        }
        return true;
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        Vector3 offset = a - b;
        offset.y = 0f;
        return offset.magnitude;
    }
}
