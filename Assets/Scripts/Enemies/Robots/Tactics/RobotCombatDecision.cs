using UnityEngine;

// Chooses a usable nearby cover before falling back to the open combat and pursuit.
internal sealed class RobotCombatDecision
{
    private readonly RobotCoverBehaviour owner;
    private readonly RobotMovement movement;
    private readonly RobotCoverCycle cycle;
    private readonly RobotCoverSelector selector;
    private readonly RobotAwareness awareness;
    private readonly RobotPursuit pursuit;
    private readonly RobotCombatStrafe strafe;
    private float nextCoverCheck;
    private bool leavingCover;
    private bool alarmSearching;

    internal bool CanShoot { get; private set; }

    internal RobotCombatDecision(
        RobotCoverBehaviour owner, RobotMovement movement, RobotCoverCycle cycle,
        RobotCoverSelector selector, RobotAwareness awareness)
    {
        this.owner = owner;
        this.movement = movement;
        this.cycle = cycle;
        this.selector = selector;
        this.awareness = awareness;
        pursuit = new(owner, movement);
        strafe = new(owner, movement);
    }

    internal void Tick()
    {
        CanShoot = false;
        awareness.Tick(owner.DetectionRange, owner.TrackingRange, owner.TargetMemoryDuration);

        if (GeneralAlarm.IsActive && !awareness.Visible)
        {
            if (!alarmSearching)
            {
                strafe.Reset();
                cycle.Reset();
                pursuit.Reset();
                movement.SetMovementTarget(null);
                movement.SetLookTarget(null);
                leavingCover = false;
                alarmSearching = true;
            }
            return;
        }
        alarmSearching = false;

        if (!awareness.Engaged)
        {
            strafe.Reset();
            cycle.Reset();
            pursuit.Reset();

            // Releases the stale combat movement before EnemyPatrol chooses an idle destination.
            movement.SetMovementTarget(null);
            movement.SetLookTarget(null);

            leavingCover = false;
            return;
        }

        if (!awareness.HasKnownPosition)
        {
            strafe.Reset();
            cycle.Reset();
            pursuit.Reset();

            // Being alerted without a known position must not retain an old destination.
            movement.SetMovementTarget(null);
            movement.SetLookTarget(null);

            leavingCover = false;
            return;
        }

        movement.SetLookPosition(owner.TargetPosition);
        if (cycle.CurrentCover != null && !RobotCoverTransfer.IsValid(cycle.CurrentCover))
            LeaveCover();

        Vector3 offset = owner.TargetPosition - owner.transform.position;
        offset.y = 0f;
        bool inRange = offset.sqrMagnitude <= owner.CombatRange * owner.CombatRange;
        // Briefly allows a cover selection using the last observed player position, even when the robot has not selected a cover yet.
        bool mustSearch = !awareness.Visible && awareness.TimeSinceSeen > owner.CoverSightGrace;

        // The peek position must be in range; the robot doesn't need to already be in range.
        if (!mustSearch && !cycle.IsTransferring && Time.time >= nextCoverCheck)
        {
            nextCoverCheck = Time.time + owner.CoverCheckInterval;
            if (selector.ShouldReconsider(cycle.CurrentCover))
            {
                RobotCoverBehaviour.CoverOption selected = selector.FindBestCover();
                if (selected != null)
                {
                    cycle.SelectCover(selected);
                    leavingCover = false;
                    pursuit.Reset();
                }
                else
                {
                    LeaveCover();
                }
            }
        }

        if (mustSearch) LeaveCover();

        if (RobotCoverTransfer.IsValid(cycle.CurrentCover))
        {
            strafe.Reset();
            cycle.Tick();
            CanShoot = awareness.Visible && inRange && cycle.CanShoot;
            return;
        }

        if (leavingCover)
        {
            movement.SetMovementTarget(null);
            if (!movement.IsReadyToLeaveCoverPose()) return;
            leavingCover = false;
        }

        // Visibility and range alone do not establish an actual firing opportunity.
        bool hasFiringLane = owner.HasFiringLane;
        if (owner.EnableStrafing && awareness.Visible && inRange && hasFiringLane)
        {
            pursuit.Reset();
            strafe.Tick();
        }
        else
        {
            strafe.Reset();
            pursuit.Tick(awareness.Visible, hasFiringLane, owner.PursuitRepathInterval);
        }
        // Keeps the arm raised during open combat, including sideways movement.
        CanShoot = awareness.Visible && inRange;
    }

    private void LeaveCover()
    {
        if (cycle.CurrentCover == null && cycle.PendingCover == null) return;
        cycle.Reset();
        leavingCover = true;
        pursuit.Reset();
    }

    internal void Reset()
    {
        CanShoot = false;
        leavingCover = false;
        nextCoverCheck = 0f;
        alarmSearching = false;
        strafe.Reset();
        awareness.Reset();
        pursuit.Reset();
        cycle.Reset();
        movement.SetMovementTarget(null);
        movement.SetLookTarget(null);
    }
}