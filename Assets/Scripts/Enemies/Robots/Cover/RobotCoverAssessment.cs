using UnityEngine;
using CoverOption = RobotCoverBehaviour.CoverOption;

// Checks the wall's orientation, the nearby body protection and the peek visibility.
internal sealed class RobotCoverAssessment
{
    private readonly RobotCoverBehaviour owner;

    internal RobotCoverAssessment(RobotCoverBehaviour owner)
    {
        this.owner = owner;
    }

    // Requires a nearby cover to protect the centre and both sides of the body.
    internal bool IsTacticallyUseful(CoverOption option)
    {
        if (option == null ||
            option.hidePosition == null ||
            option.peekPosition == null ||
            !option.hidePosition.gameObject.activeInHierarchy ||
            !option.peekPosition.gameObject.activeInHierarchy)
        {
            return false;
        }

        Vector3 playerPosition =
            owner.TargetPosition + Vector3.up * owner.CoverCheckHeight;

        Vector3 hidePosition =
            option.hidePosition.position + Vector3.up * owner.CoverCheckHeight;

        Vector3 towardsPlayer = playerPosition - hidePosition;
        towardsPlayer.y = 0f;

        if (towardsPlayer.sqrMagnitude < 0.001f)
        {
            return false;
        }

        Vector3 sideOffset = Vector3.Cross(
            Vector3.up,
            towardsPlayer.normalized) * owner.CoverHalfWidth;

        bool protectedAtCentre =
            IsProtectedAtPosition(hidePosition, playerPosition);

        bool protectedAtLeft =
            IsProtectedAtPosition(hidePosition - sideOffset, playerPosition);

        bool protectedAtRight =
            IsProtectedAtPosition(hidePosition + sideOffset, playerPosition);

        return protectedAtCentre &&
               protectedAtLeft &&
               protectedAtRight;
    }

    // Checks the candidate peek position against the player at the tested height.
    internal bool HasPeekVisibility(CoverOption option)
    {
        if (option == null || option.peekPosition == null)
        {
            return false;
        }

        Vector3 origin =
            option.peekPosition.position + Vector3.up * owner.CoverCheckHeight;

        Vector3 target =
            owner.TargetPosition + Vector3.up * owner.CoverCheckHeight;

        return !IsBlocked(origin, target);
    }

    // Treats solid environment geometry as an obstruction.
    internal bool IsBlocked(Vector3 origin, Vector3 target)
    {
        return Physics.Linecast(
            origin,
            target,
            owner.CoverObstacleMask,
            QueryTriggerInteraction.Ignore);
    }

    // Rejects distant arena walls as substitutes for nearby cover.
    private bool IsProtectedAtPosition(
        Vector3 bodyPosition,
        Vector3 playerPosition)
    {
        Vector3 toPlayer = playerPosition - bodyPosition;

        if (toPlayer.sqrMagnitude < 0.001f)
        {
            return false;
        }

        float distance = toPlayer.magnitude;

        return Physics.Raycast(
            bodyPosition,
            toPlayer / distance,
            out _,
            Mathf.Min(distance, 1f),
            owner.CoverObstacleMask,
            QueryTriggerInteraction.Ignore);
    }

    // Uses the authored HidePosition forward direction to select the defensive face.
    internal bool IsOnDefensiveSide(CoverOption option)
    {
        if (option == null ||
            option.hidePosition == null ||
            owner.Player == null)
        {
            return false;
        }

        Vector3 outwardNormal = Vector3.ProjectOnPlane(
            option.hidePosition.forward,
            Vector3.up).normalized;

        Vector3 toPlayer =
            owner.TargetPosition - option.hidePosition.position;

        toPlayer.y = 0f;

        if (outwardNormal.sqrMagnitude < 0.001f)
        {
            return false;
        }

        // The player must be towards the wall, not in the open space behind.
        return Vector3.Dot(toPlayer, outwardNormal) < 0f;
    }
}