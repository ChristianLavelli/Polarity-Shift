using UnityEngine;

// Tracks visibility, remembered positions and fresh hit alerts.
public partial class EnemyTurretShooting
{
    private readonly RobotVisibility visibility = new();
    private EnemySightHeightLimit sightHeightLimit;
    private bool engaged;
    private bool hasKnownPosition;
    private Vector3 lastKnownPosition;
    private float lastEvidenceTime;
    private bool visualContact;
    private int alarmClearVersion;
    private bool hitPending;
    private bool heightLimitCached;

    // Checks the perception before the aiming changes the barrel's direction.
    private bool UpdateAwareness(
        Transform pivot,
        Transform currentFirePoint,
        Vector3 muzzleForward)
    {
        // Resolves the optional component once without changing the main partial class.
        if (!heightLimitCached)
        {
            TryGetComponent(out sightHeightLimit);
            heightLimitCached = true;
        }

        bool withinHeight =
            sightHeightLimit == null || sightHeightLimit.Allows(player);

        if (alarmClearVersion != GeneralAlarm.ClearVersion)
        {
            alarmClearVersion = GeneralAlarm.ClearVersion;
            engaged = false;
            hasKnownPosition = false;
            visualContact = false;
            hitPending = false;
        }

        Vector3 toPlayer = player.position - pivot.position;
        toPlayer.y = 0f;

        float range = engaged
            ? Mathf.Max(firingRange, trackingRange)
            : firingRange;

        bool withinView = (engaged && (!GeneralAlarm.IsActive || visualContact || hitPending)) || EnemyFieldOfView.Contains(
            muzzleForward,
            toPlayer,
            detectionAngle);

        Vector3 sightTarget = player.position;
        sightTarget.y = currentFirePoint.position.y;

        bool canSeePlayer = withinHeight && withinView &&
            toPlayer.sqrMagnitude <= range * range &&
            visibility.IsClear(
                currentFirePoint.position,
                sightTarget,
                sightObstacleMask,
                enemyHealth.CurrentPolarity);

        // A fresh shot permits a rear acquisition while preserving the visibility checks.
        hitPending = false;
        visualContact = canSeePlayer;
        if (canSeePlayer)
        {
            GeneralAlarm.ReportSighting();
            if (!engaged)
            {
                nextShotTime = Mathf.Max(
                    nextShotTime,
                    Time.time + initialDelay);
            }

            engaged = true;
            hasKnownPosition = true;
            lastKnownPosition = player.position;
            lastEvidenceTime = Time.time;
        }
        else if (engaged &&
            Time.time - lastEvidenceTime >= targetMemoryDuration)
        {
            engaged = false;
            hasKnownPosition = false;
        }

        return canSeePlayer;
    }

    // Turns smoothly towards the last observed position.
    private bool AimAtRememberedPosition(
        Transform pivot,
        Vector3 muzzleForward)
    {
        Vector3 direction = lastKnownPosition - pivot.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return false;

        float turnAngle = Vector3.SignedAngle(
            muzzleForward,
            direction,
            Vector3.up);

        float maximumStep = combatTurnSpeed * Time.deltaTime;
        float appliedTurn = Mathf.Clamp(
            turnAngle,
            -maximumStep,
            maximumStep);

        pivot.rotation =
            Quaternion.AngleAxis(appliedTurn, Vector3.up) * pivot.rotation;

        float remainingAngle = Mathf.Abs(turnAngle - appliedTurn);

        return remainingAngle <= firingAimTolerance;
    }

    // Alerts without supplying the position of an unseen attacker.
    private void HandleAlert()
    {
        if (enemyHealth.IsDefeated) return;

        if (alarmClearVersion != GeneralAlarm.ClearVersion)
        {
            alarmClearVersion = GeneralAlarm.ClearVersion;
            engaged = false;
            hasKnownPosition = false;
            visualContact = false;
        }
        hitPending = true;
        if (!engaged)
        {
            nextShotTime = Mathf.Max(
                nextShotTime,
                Time.time + initialDelay);
        }

        engaged = true;
        lastEvidenceTime = Time.time;
    }
}