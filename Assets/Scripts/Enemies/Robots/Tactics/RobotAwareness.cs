using UnityEngine;

// Stores only the observed target's positions and expires the stale combat memory.
internal sealed class RobotAwareness
{
    private readonly RobotCoverBehaviour owner;
    private readonly RobotVisibility visibility = new();
    private float lastEvidenceTime;
    private float lastSeenTime;
    private int alarmClearVersion;
    private bool hitPending;

    internal bool Engaged { get; private set; }
    internal bool Visible { get; private set; }
    internal bool HasKnownPosition { get; private set; }
    internal Vector3 LastKnownPosition { get; private set; }
    internal float TimeSinceSeen => HasKnownPosition
        ? Time.time - lastSeenTime : float.PositiveInfinity;

    internal RobotAwareness(RobotCoverBehaviour owner)
    {
        this.owner = owner;
    }

    // Fresh hit events alert the robot without revealing an unseen attacker's position.
    internal void Alert()
    {
        // A fresh hit must survive an alarm that cleared since the last AI tick.
        if (alarmClearVersion != GeneralAlarm.ClearVersion)
        {
            alarmClearVersion = GeneralAlarm.ClearVersion;
            Reset();
        }
        hitPending = true;
        Engaged = true;
        lastEvidenceTime = Time.time;
    }

    internal void Tick(float detectionRange, float trackingRange, float memoryDuration)
    {
        if (alarmClearVersion != GeneralAlarm.ClearVersion)
        {
            alarmClearVersion = GeneralAlarm.ClearVersion;
            Reset();
        }
        Vector3 offset = owner.Player.position - owner.transform.position;
        offset.y = 0f;
        float range = Engaged ? Mathf.Max(detectionRange, trackingRange) : detectionRange;
        Vector3 height = Vector3.up * owner.CoverCheckHeight;
        // The initial detection requires facing the player.
        bool withinView = (Engaged && (!GeneralAlarm.IsActive || Visible || hitPending)) || EnemyFieldOfView.Contains(
            owner.transform.forward,
            offset,
            owner.DetectionAngle);

        Visible = owner.IsPlayerWithinSightHeight && withinView &&
            offset.sqrMagnitude <= range * range &&
            visibility.IsClear(
                owner.transform.position + height,
                owner.Player.position + height,
                owner.CoverObstacleMask,
                owner.CurrentPolarity);

        // Hit evidence bypasses the cone for one observation, not walls or range.
        hitPending = false;
        if (Visible)
        {
            GeneralAlarm.ReportSighting();
            Engaged = true;
            HasKnownPosition = true;
            LastKnownPosition = owner.Player.position;
            lastSeenTime = Time.time;
            lastEvidenceTime = Time.time;
        }
        else if (Engaged && Time.time - lastEvidenceTime >= memoryDuration)
        {
            Reset();
        }
    }

    internal void Reset()
    {
        Engaged = false;
        hitPending = false;
        Visible = false;
        HasKnownPosition = false;
        LastKnownPosition = Vector3.zero;
    }
}