using System.Collections.Generic;
using UnityEngine;
using CoverOption = RobotCoverBehaviour.CoverOption;

// Keeps different robots' selected hide and peek positions separated.
internal static class RobotCoverReservations
{
    private static readonly List<RobotCoverBehaviour> activeRobots = new();

    // Tracks active owners; selected cover remains owned by their behaviour.
    internal static void Register(RobotCoverBehaviour owner)
    {
        if (!activeRobots.Contains(owner))
        {
            activeRobots.Add(owner);
        }
    }

    // Removes a robot's reservation when its behaviour is disabled or destroyed.
    internal static void Unregister(RobotCoverBehaviour owner)
    {
        activeRobots.Remove(owner);
    }

    // Rejects pairs whose hiding or peeking positions are reserved by another robot.
    internal static bool IsAvailable(RobotCoverBehaviour owner, CoverOption option)
    {
        foreach (RobotCoverBehaviour other in activeRobots)
        {
            if (other == null ||
                other == owner ||
                !other.isActiveAndEnabled ||
                other.CurrentCover == null ||
                other.Agent == null)
            {
                continue;
            }

            float spacing = owner.Agent.radius + other.Agent.radius + 0.1f;
            if (Conflicts(option, other.CurrentCover, spacing) ||
                Conflicts(option, other.PendingCover, spacing)) return false;
        }

        return true;
    }

    // Protects both the source pair and the queued destination during a return.
    private static bool Conflicts(CoverOption option, CoverOption reserved, float spacing)
    {
        return reserved != null &&
            (ArePositionsTooClose(option.hidePosition, reserved.hidePosition, spacing) ||
             ArePositionsTooClose(option.hidePosition, reserved.peekPosition, spacing) ||
             ArePositionsTooClose(option.peekPosition, reserved.hidePosition, spacing) ||
             ArePositionsTooClose(option.peekPosition, reserved.peekPosition, spacing));
    }

    // Compares the floor's positions, including separate markers placed at the same spot.
    private static bool ArePositionsTooClose(
        Transform first,
        Transform second,
        float spacing)
    {
        if (first == null || second == null)
        {
            return false;
        }

        Vector3 offset = first.position - second.position;
        offset.y = 0f;

        return offset.sqrMagnitude < spacing * spacing;
    }
}