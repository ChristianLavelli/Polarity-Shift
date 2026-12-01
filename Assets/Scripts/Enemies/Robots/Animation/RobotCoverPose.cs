using UnityEngine;
using CoverOption = RobotCoverBehaviour.CoverOption;

// Calculates the hiding wall normal and the matching mirrored idle pose.
internal sealed class RobotCoverPose
{
    private readonly RobotCoverBehaviour owner;

    internal RobotCoverPose(RobotCoverBehaviour owner)
    {
        this.owner = owner;
    }

    // Preserves the eight nearby wall probes and peek-side calculation.
    internal bool TryGet(
        CoverOption option,
        out Vector3 outwardNormal,
        out bool faceRight)
    {
        outwardNormal = Vector3.zero;
        faceRight = false;

        Vector3 origin = owner.transform.position;
        origin.y += owner.CoverCheckHeight;

        float nearestDistance = float.PositiveInfinity;

        // Checks the nearby geometry instead of assuming that every fallback is real cover.
        for (int i = 0; i < 8; i++)
        {
            Vector3 direction =
                Quaternion.AngleAxis(i * 45f, Vector3.up) *
                Vector3.forward;

            if (!Physics.Raycast(
                    origin,
                    direction,
                    out RaycastHit hit,
                    0.9f,
                    owner.CoverObstacleMask,
                    QueryTriggerInteraction.Ignore))
            {
                continue;
            }

            // Accepts upright wall faces and ignores strongly sloped surfaces.
            if (Mathf.Abs(hit.normal.y) > 0.2f ||
                hit.distance >= nearestDistance)
            {
                continue;
            }

            nearestDistance = hit.distance;

            outwardNormal = Vector3.ProjectOnPlane(
                hit.normal,
                Vector3.up).normalized;
        }

        if (outwardNormal.sqrMagnitude < 0.001f)
        {
            return false;
        }

        Vector3 coverRight = Vector3.Cross(
            Vector3.up,
            outwardNormal).normalized;

        Vector3 toPeek =
            option.peekPosition.position -
            option.hidePosition.position;

        toPeek.y = 0f;

        faceRight = Vector3.Dot(toPeek, coverRight) > 0f;
        return true;
    }
}