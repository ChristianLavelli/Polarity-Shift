using UnityEngine;
using UnityEngine.AI;
using CoverOption = RobotCoverBehaviour.CoverOption;

// Selects a protective nearby cover and can report why a candidate is rejected.
internal sealed class RobotCoverSelector
{
    private readonly RobotCoverBehaviour owner;
    private readonly NavMeshAgent agent;
    private readonly RobotCoverAssessment assessment;
    private readonly RobotCoverNavigation navigation;

    internal RobotCoverSelector(RobotCoverBehaviour owner, NavMeshAgent agent)
    {
        this.owner = owner;
        this.agent = agent;
        assessment = new(owner);
        navigation = new(owner, assessment);
    }

    internal bool ShouldReconsider(CoverOption option)
    {
        return !Evaluate(option, out _, out _);
    }

    internal CoverOption FindBestCover()
    {
        CoverOption best = null;
        float bestLength = float.PositiveInfinity;
        if (owner.CoverOptions == null) return null;
        foreach (CoverOption option in owner.CoverOptions)
        {
            if (Evaluate(option, out float length, out _) && length < bestLength)
            {
                best = option;
                bestLength = length;
            }
        }
        return best;
    }

    private bool Evaluate(CoverOption option, out float length, out string reason)
    {
        length = float.PositiveInfinity;
        reason = "no observed target position";
        if (!owner.HasTargetMemory) return false;
        reason = "missing or inactive hide/peek marker";
        if (!RobotCoverTransfer.IsValid(option)) return false;
        reason = "hide marker faces the wrong side";
        if (!assessment.IsOnDefensiveSide(option)) return false;
        reason = "reserved by another robot";
        if (!RobotCoverReservations.IsAvailable(owner, option)) return false;
        reason = "hide does not protect the centre and both body sides";
        if (!assessment.IsTacticallyUseful(option)) return false;
        reason = "peek line to target is obstructed";
        if (!assessment.HasPeekVisibility(option)) return false;

        Vector3 toTarget = owner.TargetPosition - option.peekPosition.position;
        toTarget.y = 0f;
        reason = "peek is outside Combat Range";
        if (toTarget.sqrMagnitude > owner.CombatRange * owner.CombatRange) return false;

        NavMeshQueryFilter filter = Filter();
        reason = "hide marker is not on this agent's allowed NavMesh";
        if (!NavMesh.SamplePosition(option.hidePosition.position, out NavMeshHit hide, 0.15f, filter))
            return false;
        reason = "peek marker is not on this agent's allowed NavMesh";
        if (!NavMesh.SamplePosition(option.peekPosition.position, out NavMeshHit peek, 0.15f, filter))
            return false;

        if (!navigation.HasSafeApproach(hide.position, filter, out length))
        {
            reason = float.IsPositiveInfinity(length) ? "no complete route to hide" :
                length > owner.MaximumCoverTravel ? "approach exceeds Maximum Cover Travel" :
                "approach enters the player's exposed clearance zone";
            return false;
        }

        reason = "no complete hide-to-peek path";
        if (!navigation.HasCompletePath(hide.position, peek.position, filter)) return false;
        reason = "hide-to-peek step is obstructed or requires a detour";
        if (!navigation.HasDirectPeek(hide.position, peek.position, filter)) return false;
        reason = "eligible";
        return true;
    }

    private NavMeshQueryFilter Filter()
    {
        return new()
        {
            agentTypeID = agent.agentTypeID,
            areaMask = agent.areaMask
        };
    }
}