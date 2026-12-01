using UnityEngine;
using CoverOption = RobotCoverBehaviour.CoverOption;

// Advances the hide/peek cycle and preserves cover while changing edges.
internal sealed class RobotCoverCycle
{
    private enum State { Idle, Approaching, Hiding, MovingToPeek, Preparing, Peeking, Returning, Transferring }
    private readonly RobotCoverBehaviour owner;
    private readonly RobotMovement movement;
    private readonly RobotCoverTransfer transfer;
    private readonly float hidingDuration;
    private readonly float peekingDuration;
    private State state;
    private float endTime;
    private bool aimPrepared;

    internal CoverOption CurrentCover { get; private set; }
    internal CoverOption PendingCover { get; private set; }
    internal bool IsHiding => state == State.Hiding;
    internal bool IsPeeking => state == State.Peeking;
    internal bool IsTransferring => PendingCover != null || state == State.Transferring;
    internal bool IsSliding => state == State.Returning || state == State.Transferring ||
        (state == State.MovingToPeek && !aimPrepared);
    internal bool CanShoot => CurrentCover != null && !IsSliding &&
        (state == State.Approaching || state == State.MovingToPeek || state == State.Peeking);

    internal RobotCoverCycle(RobotCoverBehaviour owner, RobotMovement movement,
        float hidingDuration, float peekingDuration)
    {
        this.owner = owner;
        this.movement = movement;
        this.hidingDuration = hidingDuration;
        this.peekingDuration = peekingDuration;
        transfer = new RobotCoverTransfer(owner);
    }

    // Reserves the new edge while returning behind the old edge's hiding point.
    internal void SelectCover(CoverOption selected)
    {
        if (selected == CurrentCover) return;
        if (!RobotCoverTransfer.IsValid(selected)) { Reset(); return; }

        bool alreadyAtCover = state != State.Idle && state != State.Approaching;
        if (alreadyAtCover && transfer.CanSlide(CurrentCover, selected))
        {
            PendingCover = selected;
            if (IsHiding) BeginTransfer();
            else Move(CurrentCover.hidePosition, State.Returning);
            return;
        }

        // Different walls and opposite faces retain normal relocation and shooting.
        PendingCover = null;
        CurrentCover = selected;
        aimPrepared = false;
        Move(selected.hidePosition, State.Approaching);
    }

    // Stops invalid marker references before advancing any movement state.
    internal void Tick()
    {
        if (!RobotCoverTransfer.IsValid(CurrentCover)) { Reset(); return; }

        switch (state)
        {
            case State.Approaching:
            case State.Transferring:
                if (HasReached(CurrentCover.hidePosition)) Hide();
                break;
            case State.Returning:
                if (HasReached(CurrentCover.hidePosition))
                {
                    if (PendingCover != null) BeginTransfer();
                    else Hide();
                }
                break;
            case State.Hiding:
                if (Time.time >= endTime)
                {
                    aimPrepared = false;
                    Move(CurrentCover.peekPosition, State.MovingToPeek);
                }
                break;
            case State.MovingToPeek:
                if (!aimPrepared && HasStartedPeekApproach())
                {
                    Move(null, State.Preparing);
                    endTime = Time.time + 0.15f;
                }
                else if (HasReached(CurrentCover.peekPosition))
                {
                    Move(null, State.Peeking);
                    endTime = Time.time + peekingDuration;
                }
                break;
            case State.Preparing:
                // Finishes blending out of cover before stepping into the firing position.
                if (Time.time >= endTime && movement.IsReadyToLeaveCoverPose())
                {
                    aimPrepared = true;
                    Move(CurrentCover.peekPosition, State.MovingToPeek);
                }
                break;
            case State.Peeking:
                if (Time.time >= endTime) Move(CurrentCover.hidePosition, State.Returning);
                break;
        }
    }

    // Revalidates the reserved destination after the return from the exposed peek.
    private void BeginTransfer()
    {
        CoverOption selected = PendingCover;
        PendingCover = null;
        if (!RobotCoverTransfer.IsValid(selected) ||
            !RobotCoverReservations.IsAvailable(owner, selected) ||
            !transfer.CanSlide(CurrentCover, selected))
        {
            Hide();
            return;
        }
        CurrentCover = selected;
        aimPrepared = false;
        Move(selected.hidePosition, State.Transferring);
    }

    private void Hide()
    {
        Move(null, State.Hiding);
        endTime = Time.time + hidingDuration;
    }

    private void Move(Transform target, State next)
    {
        state = next;
        movement.SetMovementTarget(target);
    }

    // Uses physical arrival, preserving the tested stopping distance tolerance.
    private bool HasReached(Transform target)
    {
        Vector3 offset = target.position - owner.transform.position;
        offset.y = 0f;
        float distance = Mathf.Max(0.25f, owner.Agent.stoppingDistance + 0.05f);
        return !owner.Agent.pathPending && offset.sqrMagnitude <= distance * distance;
    }

    private bool HasStartedPeekApproach()
    {
        Vector3 toPeek = CurrentCover.peekPosition.position - CurrentCover.hidePosition.position;
        Vector3 travelled = owner.transform.position - CurrentCover.hidePosition.position;
        toPeek.y = 0f;
        travelled.y = 0f;
        return toPeek.sqrMagnitude < 0.001f ||
            Vector3.Dot(travelled, toPeek) / toPeek.sqrMagnitude >= 0.35f;
    }

    // Clears all reservations and stops navigation on disable, defeat or invalid cover.
    internal void Reset()
    {
        CurrentCover = null;
        PendingCover = null;
        state = State.Idle;
        aimPrepared = false;
        movement.SetMovementTarget(null);
    }
}